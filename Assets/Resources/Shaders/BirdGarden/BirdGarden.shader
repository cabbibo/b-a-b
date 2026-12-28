// The stand-in trees and flowers of the bird test garden. Vertex colours , light from both sides , a little wind.
Shader "Birds/BirdGarden"
{
    Properties { _Sway ( "Sway" , Float ) = .06 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off

        CGPROGRAM
        #pragma surface surf Leaf fullforwardshadows addshadow vertex:vert
        #pragma target 3.0

        float _Sway;

        struct Input { float4 color : COLOR; };

        void vert( inout appdata_full v )
        {
            // only things high off their own root move
            float  k = saturate( v.vertex.y * .12 );
            float3 w = mul( unity_ObjectToWorld , v.vertex ).xyz;
            v.vertex.xyz += k * _Sway * float3( sin( _Time.y * 1.1 + w.x * .4 ) , .4 * sin( _Time.y * 1.5 + w.z ) , cos( _Time.y * .9 + w.z * .4 ) );
        }

        half4 LightingLeaf( SurfaceOutput s , half3 dir , half atten )
        {
            half n = dot( s.Normal , dir );
            half wrap = saturate( n * .7 + .3 ) + saturate( -n ) * .25;
            return half4( s.Albedo * _LightColor0.rgb * wrap * atten , 1 );
        }

        void surf( Input i , inout SurfaceOutput o )
        {
            #ifdef UNITY_COLORSPACE_GAMMA
            o.Albedo = i.color.rgb;
            #else
            o.Albedo = GammaToLinearSpace( i.color.rgb );
            #endif
        }
        ENDCG
    }
}
