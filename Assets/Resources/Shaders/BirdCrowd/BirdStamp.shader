// Takes the picture BirdFar wears: the real bird with its wings spread , from above on the left half , from below on the right.
Shader "Hidden/Birds/BirdStamp"
{
    Properties { _MainTex ( "Paint" , 2D ) = "white" {} }
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../BirdBody/BirdBodyCore.cginc"
            sampler2D _MainTex;
            float _Side;        // 0 = from above , 1 = from below

            struct appdata { float4 vertex : POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float4 c : TEXCOORD2; float4 d : TEXCOORD3; float4 tint : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 tint : TEXCOORD1; float edge : TEXCOORD2; float under : TEXCOORD3; };

            v2f vert( appdata v )
            {
                BirdMoment m = (BirdMoment)0;
                m.spread = .5; m.level = 0; BirdLegsAtRest( m , 0 , 0 );
                BirdCorner q;
                q.a = v.a; q.b = v.b; q.c = v.c; q.d = v.d; q.tint = v.tint;
                float3 P , N , T;
                BirdVertex( q , m , P , N , T );
                v2f o;
                float2 at = P.xz / 1.15;
                float  up = _Side > .5 ? -P.y : P.y;            // whatever is nearest wins
                o.edge = at.x;
                o.pos  = float4( at.x * .5 + ( _Side > .5 ? .5 : -.5 ) , at.y , 0 , 1 );
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                #if defined( UNITY_REVERSED_Z )
                o.pos.z = saturate( .5 + up * .45 );
                #else
                o.pos.z = -up * .9;
                #endif
                o.uv    = v.d.xy;
                o.tint  = v.tint.rgb;
                o.under = _Side;
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                clip( 1 - abs( i.edge ) );
                float4 t = tex2D( _MainTex , i.uv );
                clip( t.a - .4 );
                #ifndef UNITY_COLORSPACE_GAMMA
                float3 c = t.rgb * GammaToLinearSpace( i.tint );
                #else
                float3 c = t.rgb * i.tint;
                #endif
                if ( i.under > .5 ) {
                    float lm = dot( c , float3( .3 , .6 , .1 ) );
                    c = lerp( c , _Under.rgb * ( _Under.a > .95 ? 1. : .35 + 1.3 * sqrt( lm ) ) , _Under.a );
                }
                return float4( c , 1 );
            }
            ENDCG
        }
    }
}
