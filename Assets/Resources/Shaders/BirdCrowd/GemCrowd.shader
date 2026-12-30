// Crystal birds by the thousand , for the painted flocks. The same places as BirdCrowd , the same stones and tones as GemBird.
Shader "Birds/GemCrowd"
{
    Properties
    {
        _Shine ( "Shine" , Range( 0 , 2 ) ) = 1
        _Sky   ( "Light from the sky" , Range( 0 , 2 ) ) = 1
        _Ink   ( "Lines" , Color ) = ( .1 , .1 , .15 , 1 )
        _Drawn ( "0 plain , 1 lead lines , 2 pen , 3 hatched" , Float ) = 0
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "CrowdDraw.cginc"
    #include "GemPose.cginc"

    struct appdata
    {
        float4 vertex : POSITION;       // from the root of its own crystal
        float3 bary   : TEXCOORD0;      // where in its side
        float2 which  : TEXCOORD1;      // which crystal , 1: a small one
        float4 tint   : COLOR;
    };

    float Luck( float n ) { return frac( sin( n * 78.233 + 1.7 ) * 43758.5453 ); }

    float3 Bend( appdata v , CrowdBird k )
    {
        int   c = (int)( v.which.x + .5 );
        float t = frac( k.phase ) * 24.;
        int   f = (int)t;
        // through the beat , more or less of it , and down
        GemHeld g = GemMix( GemAt( f % 24 , c ) , GemAt( ( f + 1 ) % 24 , c ) , t - f );
        g = GemMix( GemAt( 24 , c ) , g , min( k.amp , 1.15 ) );
        g = GemMix( g , GemAt( 25 , c ) , k.sit );
        float3 P = GemCorner( g , v.vertex.xyz );
        // sitting , it looks this way , and then all at once that way
        float  n = _Time.y * .35 + k.seed * 60. , a = ( lerp( Luck( floor( n ) + k.seed ) , Luck( floor( n ) + 1. + k.seed ) , smoothstep( .86 , 1. , frac( n ) ) ) - .5 ) * 1.3 * k.sit , s1 = sin( a ) , c1 = cos( a );
        P = float3( c1 * P.x + s1 * P.z , P.y , c1 * P.z - s1 * P.x );
        float s = k.size * .5 , lift = -cos( 6.2831853 * ( k.phase - .2 ) ) * .045 * k.amp * ( 1 - k.sit );
        return k.pos + mul( CrowdTurn( k , 0 ) , P ) * s + float3( 0 , lift * s , 0 );
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "IgnoreProjector"="True" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            float  _Shine , _Sky , _Drawn;
            float4 _Ink;

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float3 wpos  : TEXCOORD0;
                float3 bary  : TEXCOORD1;
                nointerpolation float4 paint : TEXCOORD2;       // a: a small one
                UNITY_SHADOW_COORDS( 3 )
                UNITY_FOG_COORDS( 4 )
            };

            v2f vert( appdata v , uint id : SV_InstanceID )
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                CrowdBird k = _Placed[_First + id];
                float3 W = Bend( v , k );
                v.vertex = float4( W , 1 );
                o.wpos  = W;
                o.pos   = UnityWorldToClipPos( W );
                o.bary  = v.bary;
                o.paint = float4( saturate( v.tint.rgb * ( 1 + ( k.seed - .5 ) * .16 ) ) , v.which.y );       // no two quite alike
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float3 Lin( float3 c )
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace( c );
                #else
                return c;
                #endif
            }

            // the same five tones as GemBird: change one , change the other
            float4 frag( v2f i ) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION( atten , i , i.wpos );
                float3 V = normalize( _WorldSpaceCameraPos - i.wpos ) , N = normalize( cross( ddx( i.wpos ) , ddy( i.wpos ) ) + 1e-12 );
                if ( dot( N , V ) < 0 ) N = -N;
                float3 sun = normalize( _WorldSpaceLightPos0.xyz + float3( 0 , 1e-5 , 0 ) );
                float  e = dot( N , sun );
                bool   fine = i.paint.a > .5;
                float3 ink = _Ink.rgb , pale = float3( 1 , .985 , .92 ) , c = i.paint.rgb;
                float3 t0 = lerp( c , ink , .44 ) , t1 = lerp( c , ink , .19 ) , t3 = lerp( c , pale , .42 ) , t4 = lerp( c , pale , .74 );
                float3 k = e < -.35 ? t0 : e < .16 ? t1 : e < .62 ? c : e < .88 ? t3 : t4;

                float3 w = fwidth( i.bary ) , d3 = i.bary / max( w , 1e-5 );
                float  edge = min( d3.x , min( d3.y , d3.z ) ) , far = saturate( max( w.x , max( w.y , w.z ) ) * 5 - .5 );       // lines on something this small would be all there is of it
                if ( _Drawn > .5 && _Drawn < 1.5 ) k = lerp( lerp( fine ? t1 : ink , k , smoothstep( fine ? .3 : .8 , fine ? .9 : 1.9 , edge ) ) , k , far );
                if ( _Drawn > 1.5 && _Drawn < 2.5 ) k = lerp( lerp( c , float3( .985 , .96 , .90 ) , smoothstep( .9 , 2.2 , edge ) ) , lerp( c , float3( .985 , .96 , .90 ) , .6 ) , far );
                if ( _Drawn > 2.5 ) {
                    float gap = e < .16 ? 4.5 : e < .62 ? 6.5 : e < .88 ? 9.5 : 0 , l = gap > 0 ? abs( frac( ( i.pos.x + i.pos.y ) / max( gap , 1 ) ) - .5 ) * gap : 9;
                    k = lerp( lerp( c , e < -.35 ? c : lerp( c , pale , smoothstep( .5 , 1.3 , l ) ) , smoothstep( .5 , 1.4 , edge ) ) , k , far );
                }

                float3 sky = max( 0 , ShadeSH9( float4( N , 1 ) ) ) , dome = max( 0 , ShadeSH9( float4( 0 , 1 , 0 , 1 ) ) );
                float3 light = lerp( dome , sky , .5 ) * _Sky + _LightColor0.rgb * atten * ( .62 + .24 * saturate( e ) );
                float3 col = Lin( saturate( k ) ) * light;
                if ( _Drawn < 1.5 ) {
                    float3 H = normalize( sun + V );
                    col += _LightColor0.rgb * atten * pow( saturate( dot( N , H ) ) , 70 ) * .8 * _Shine;
                    col += Lin( t3 ) * sky * pow( 1 - saturate( dot( N , V ) ) , 4 ) * .55 * _Shine;
                }
                UNITY_APPLY_FOG( i.fogCoord , col );
                return float4( col , 1 );
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert( appdata v0 , uint id : SV_InstanceID )
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 W = Bend( v0 , _Placed[_First + id] );
                #if defined( SHADOWS_CUBE ) && !defined( SHADOWS_CUBE_IN_DEPTH_TEX )
                o.vec = W - _LightPositionRange.xyz;
                o.pos = UnityWorldToClipPos( W );
                #else
                o.pos = UnityApplyLinearShadowBias( UnityWorldToClipPos( W ) );
                #endif
                return o;
            }
            float4 frag( v2f i ) : SV_Target { SHADOW_CASTER_FRAGMENT( i ) }
            ENDCG
        }
    }
}
