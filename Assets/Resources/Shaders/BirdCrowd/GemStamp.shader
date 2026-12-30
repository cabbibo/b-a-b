// The picture BirdFar wears when it is a crystal bird: gliding , from above on the left half , from below on the right.
Shader "Hidden/Birds/GemStamp"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "GemPose.cginc"
            float  _Side;       // 0 = from above , 1 = from below
            float  _Squeeze;
            float4 _Ink;

            struct appdata { float4 vertex : POSITION; float2 which : TEXCOORD1; float4 tint : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 tint : TEXCOORD0; float3 at : TEXCOORD1; };

            v2f vert( appdata v )
            {
                float3 P = GemCorner( GemAt( 24 , (int)( v.which.x + .5 ) ) , v.vertex.xyz );
                v2f o;
                float2 at = P.xz * float2( 1 , _Squeeze ) / 1.15;
                float  up = _Side > .5 ? -P.y : P.y;            // whatever is nearest wins
                o.pos  = float4( at.x * .5 + ( _Side > .5 ? .5 : -.5 ) , at.y , 0 , 1 );
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                #if defined( UNITY_REVERSED_Z )
                o.pos.z = saturate( .5 + up * .45 );
                #else
                o.pos.z = -up * .9;
                #endif
                o.tint = v.tint.rgb;
                o.at   = float3( at.x , P.yz );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                clip( 1 - abs( i.at.x ) );
                // a little of its sides , so it isn't one flat color
                float3 N = normalize( cross( ddx( i.at ) , ddy( i.at ) ) + 1e-12 );
                float  e = abs( N.y ) * .8 + N.x * sign( N.y + 1e-6 ) * .5;
                float3 c = i.tint;
                c = e < .35 ? lerp( c , _Ink.rgb , .19 ) : e > .9 ? lerp( c , float3( 1 , .985 , .92 ) , .42 ) : c;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace( c );
                #endif
                return float4( c , 1 );
            }
            ENDCG
        }
    }
}
