// The things UnderwaterLook.cs draws : the little waves , the light that goes through them , and the specks .
// ( The water itself is UnderwaterLook.hlsl , next to Crest's )
Shader "Hidden/underwaterLook"
{

    SubShader
    {

        ZTest Always
        ZWrite Off
        Cull Off

        CGINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"

        #define WAVES 28
        float4 _Waves[WAVES]; // which way ( whole waves a tile , so it tiles ) , slope , where it's at

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
        };
        ENDCG


        // 0 : how the water slopes
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            v2f vert( uint id : SV_VertexID )
            {
                v2f o;
                o.uv  = float2( ( id << 1 ) & 2 , id & 2 );
                o.pos = float4( o.uv * 2 - 1 , 0 , 1 );
                #if UNITY_UV_STARTS_AT_TOP
                o.uv.y = 1 - o.uv.y;
                #endif
                return o;
            }

            float2 frag( v2f i ) : SV_Target
            {
                float2 slope = 0;
                for ( int w = 0; w < WAVES; w++ )
                {
                    float4 wave = _Waves[w];
                    slope += normalize( wave.xy ) * wave.z * cos( dot( wave.xy , i.uv ) * UNITY_TWO_PI + wave.w );
                }
                return slope;
            }
            ENDCG
        }


        // 1 : a sheet of light going down through them . Where it bunches up it's bright , and it folds over
        // itself , which is what the thin bright lines are
        Pass
        {
            Blend One One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            sampler2D _Ripples;
            float     _Bend;   // how far the light's moved sideways by the time it lands , in tiles
            float     _Size;   // pixels across
            int       _Across; // squares across the sheet

            v2f vert( uint id : SV_VertexID )
            {
                static const float2 corners[6] = { float2( 0 , 0 ) , float2( 1 , 0 ) , float2( 1 , 1 ) , float2( 0 , 0 ) , float2( 1 , 1 ) , float2( 0 , 1 ) };
                uint   square = id / 6;
                float2 at     = float2( square % _Across , square / _Across ) + corners[id % 6];

                v2f o;
                o.uv = at / _Across * 1.24 - .12; // a bit over the edge , for what comes in from next door
                float2 lands = o.uv - tex2Dlod( _Ripples , float4( o.uv , 0 , 0 ) ).rg * _Bend;
                #if UNITY_UV_STARTS_AT_TOP
                lands.y = 1 - lands.y;
                #endif
                o.pos = float4( lands * 2 - 1 , 0 , 1 );
                return o;
            }

            float frag( v2f i ) : SV_Target
            {
                float2 dx = ddx( i.uv ) , dy = ddy( i.uv );
                return min( abs( dx.x * dy.y - dx.y * dy.x ) * _Size * _Size , 24 );
            }
            ENDCG
        }


        // 2 : the specks . They stay where they are in the water and you go past them ; the ones that end up behind
        // you come back in front
        Pass
        {
            Blend One One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4    _Specks;      // how big , how bright , how far , time
            float4    _SpecksDrift;
            float4    _SpecksThick; // how fast the water hides them . w how high the sea is
            float     _SpecksPixel; // how wide a pixel is , a metre away
            float3    _UnderwaterSunWater;
            float3    _UnderwaterSunColor;
            float3    _UnderwaterAbsorb;
            float4    _UnderwaterBeams;
            float4    _CrestAmbientLighting;
            sampler2D _UnderwaterCaustics;
            Texture2D _CrestOceanMaskTexture;
            Texture2D _CameraDepthTexture;

            struct speck
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 color : TEXCOORD1;
                float  far : TEXCOORD2;
            };

            float3 hash( float n )
            {
                float3 p = frac( n * float3( .1031 , .11369 , .13787 ) + float3( .71 , .113 , .419 ) );
                p += dot( p , p.yzx + 19.19 );
                return frac( ( p.xxy + p.yzz ) * p.zyx );
            }

            speck vert( uint id : SV_VertexID )
            {
                static const float2 corners[6] = { float2( -1 , -1 ) , float2( 1 , -1 ) , float2( 1 , 1 ) , float2( -1 , -1 ) , float2( 1 , 1 ) , float2( -1 , 1 ) };
                speck  o;
                uint   which  = id / 6;
                float2 corner = corners[id % 6];
                float3 r      = hash( which + 1 );
                float3 r2     = hash( which + 7919 );
                float  box    = _Specks.z * 2;
                float3 camera = _WorldSpaceCameraPos;

                float3 at = r * box + _SpecksDrift.xyz * _Specks.w * ( .5 + r2.x );
                at += sin( _Specks.w * ( .2 + .5 * r2 ) + r2.yzx * 40 ) * .25;
                at  = camera + ( frac( ( at - camera ) / box + .5 ) - .5 ) * box;

                float3 off  = at - camera;
                float  far  = length( off );
                float  size = _Specks.x * lerp( .35 , 1 , r2.z * r2.z ) * ( r2.y > .985 ? 2.2 : 1 );

                // never thinner than a pixel or so , just dimmer
                float pixel = far * _SpecksPixel;
                float seen  = saturate( size / pixel );
                seen       *= seen;
                size        = max( size , pixel );

                float2 across = corner * size;
                across.y     *= 1 + .8 * r2.x;
                float3 world  = at + UNITY_MATRIX_V[0].xyz * across.x + UNITY_MATRIX_V[1].xyz * across.y;
                o.pos = mul( UNITY_MATRIX_VP , float4( world , 1 ) );
                o.uv  = corner;
                o.far = -dot( off , UNITY_MATRIX_V[2].xyz );

                // they light up when a beam goes over them
                float  depth = _SpecksThick.w - at.y;
                float2 uv    = ( at.xz + _UnderwaterSunWater.xz / _UnderwaterSunWater.y * depth ) / _UnderwaterBeams.y;
                float  beam  = tex2Dlod( _UnderwaterCaustics , float4( uv , 0 , 3 ) ).r;
                float3 light = _CrestAmbientLighting.rgb * .35 + _UnderwaterSunColor * beam * .8;

                o.color  = light * _Specks.y * seen * exp( -_UnderwaterAbsorb * max( depth , 0 ) - _SpecksThick.xyz * far );
                o.color *= smoothstep( 1 , .6 , far / _Specks.z ) * smoothstep( .25 , 1 , far ) * ( .3 + .7 * r.x );
                if ( depth < .02 ) o.pos = float4( 0 , 0 , -9 , 1 );
                return o;
            }

            float4 frag( speck i ) : SV_Target
            {
                int3  pixel = int3( i.pos.xy , 0 );
                if ( _CrestOceanMaskTexture.Load( pixel ).r > -.5 ) discard;
                float solid = LinearEyeDepth( _CameraDepthTexture.Load( pixel ).r );
                float round = saturate( 1 - dot( i.uv , i.uv ) );
                return float4( i.color * round * saturate( ( solid - i.far ) * 8 ) , 0 );
            }
            ENDCG
        }

    }

}
