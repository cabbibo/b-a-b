// water on the camera ( OceanLens.cs )
Shader "Special/oceanLens"
{
    Properties
    {
        _MainTex ( "" , 2D ) = "white" {}
    }

    CGINCLUDE

    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4    _MainTex_TexelSize;

    float _Aspect;
    float _Seed;

    struct varyings
    {
        float4 pos : SV_POSITION;
        float2 uv  : TEXCOORD0;
    };

    varyings vert( appdata_img v )
    {
        varyings o;
        o.pos = UnityObjectToClipPos( v.vertex );
        o.uv  = v.texcoord;
        return o;
    }

    float hash( float2 p )
    {
        p  = frac( p * float2( 123.34 , 456.21 ) );
        p += dot( p , p + 45.32 );
        return frac( p.x * p.y );
    }

    float noise( float2 p )
    {
        float2 i = floor( p );
        float2 f = frac( p );
        f = f * f * ( 3 - 2 * f );
        return lerp( lerp( hash( i ) , hash( i + float2( 1 , 0 ) ) , f.x ) , lerp( hash( i + float2( 0 , 1 ) ) , hash( i + float2( 1 , 1 ) ) , f.x ) , f.y );
    }

    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        // the film , one step on . r = how thick
        Pass
        {
            CGPROGRAM

            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            float2 _Down;
            float  _Blow;
            float  _Dry;
            float  _Dt;
            float  _Fill;

            float H( float2 p )
            {
                return tex2Dlod( _MainTex , float4( p , 0 , 0 ) ).r;
            }

            // greasy spots on the glass , where it tears first
            float Grain( float2 p )
            {
                return noise( p * float2( 11 , 9 ) ) * .55 + noise( p * float2( 29 , 23 ) + 7 ) * .45;
            }

            float4 frag( varyings v ) : SV_Target
            {
                float2 uv = v.uv;
                float2 a  = float2( _Aspect , 1 );
                float2 px = abs( _MainTex_TexelSize.xy );

                if ( _Fill > .5 ) return float4( .12 + 1.05 * Grain( uv * a * 1.3 + _Seed ) , 0 , 0 , 1 );

                // thick bits run , and pull along what's behind them . Some paths are slippery , some hold on
                float2 dir   = ( uv - .5 ) * a * _Blow + _Down;
                float2 back  = normalize( dir + .00001 ) * px;
                float  ahead = max( H( uv ) , max( H( uv - back * 2 ) , H( uv - back * 4.5 ) ) );
                float2 move  = dir * ahead * ahead * ( .25 + 1.1 * smoothstep( .35 , .7 , noise( float2( uv.x * a.x * 17 + _Seed , uv.y * 2 ) ) ) );

                float2 p = uv - move * _Dt / a;
                float  h = H( p );

                // it pulls itself smooth
                float around = ( H( p + float2( px.x , 0 ) ) + H( p - float2( px.x , 0 ) ) + H( p + float2( 0 , px.y ) ) + H( p - float2( 0 , px.y ) ) ) * .2
                             + ( H( p + px ) + H( p - px ) + H( p + float2( px.x , -px.y ) ) + H( p - float2( px.x , -px.y ) ) ) * .05;
                h += ( around - h ) * .62;

                // and tears : under some thickness it goes to nothing , over it it goes to a drop . Drying raises that
                float tears = _Dry + ( Grain( uv * a + _Seed ) - .5 ) * .42;
                h += _Dt * 26 * h * ( 1 - h ) * ( h - tears );
                h -= _Dt * _Dry * .05;

                return float4( clamp( h , 0 , 1.15 ) , 0 , 0 , 1 );
            }

            ENDCG
        }

        // looking through it
        Pass
        {
            CGPROGRAM

            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Assets/Resources/Shaders/Chunks/ColorMap.cginc"

            sampler2D _Film;
            float4    _Film_TexelSize;
            float     _Wet;
            float     _Air;
            float     _Shine;
            float     _Sway;

            float H( float2 p )
            {
                #if UNITY_UV_STARTS_AT_TOP
                if ( _MainTex_TexelSize.y < 0 ) p.y = 1 - p.y;
                #endif
                return smoothstep( .12 , .95 , tex2Dlod( _Film , float4( p , 0 , 0 ) ).r );
            }

            float3 Picture( float2 p )
            {
                return tex2Dlod( _MainTex , float4( saturate( p ) , 0 , 0 ) ).rgb;
            }

            float4 frag( varyings v ) : SV_Target
            {
                float2 uv = v.uv;
                float  t  = _Time.y;
                float2 p  = uv + float2( sin( uv.y * 17 + t * 2.3 ) + sin( uv.y * 7 - t * 1.7 ) , sin( uv.x * 13 + t * 2 ) ) * .0017 * _Sway;

                float3 col = Picture( p );

                if ( _Wet > .003 ) {
                    float2 e = abs( _Film_TexelSize.xy ) * 1.6;
                    float  h = H( uv );
                    float2 g = float2( H( uv + float2( e.x , 0 ) ) - H( uv - float2( e.x , 0 ) ) , H( uv + float2( 0 , e.y ) ) - H( uv - float2( 0 , e.y ) ) );
                    float  s = length( g );

                    // bends the picture , each colour a little differently
                    float2 off  = -g * float2( 1 / _Aspect , 1 ) * .085 * _Wet * ( _Air > .5 ? -.8 : 1 );
                    float3 bent = float3( Picture( p + off * .86 ).r , Picture( p + off ).g , Picture( p + off * 1.16 ).b );

                    col  = lerp( col , bent , smoothstep( .02 , .2 , h * _Wet + s * _Wet ) );
                    col *= 1 - .22 * smoothstep( .25 , .9 , s ) * saturate( _Wet );

                    // a glint on the edges , in the bright colour of the island , as bright as the picture is
                    #if UNITY_UV_STARTS_AT_TOP
                    if ( _MainTex_TexelSize.y < 0 ) g.y = -g.y;
                    #endif
                    float glint = dot( normalize( float3( g * ( _Air > .5 ? -1 : 1 ) , .35 ) ) , normalize( float3( -.45 , .72 , .5 ) ) );
                    float light = dot( col , float3( .3 , .59 , .11 ) );
                    col += SampleColorMap( .06 ) * ( .12 + light ) * smoothstep( .86 , .99 , glint ) * s * 1.4 * _Shine * saturate( _Wet );
                }

                return float4( col , 1 );
            }

            ENDCG
        }
    }
    Fallback Off
}
