// FlameTorchShadows bakes with this : how close each caster is to the torch, stored as 1 / distance
// ( so the clear colour , black , means nothing there , never in shadow )
Shader "Hidden/FlameTorchShadowDistance"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _FlameShadowCenter; // the torch

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            v2f vert( appdata_base v )
            {
                v2f o;
                o.world = mul( unity_ObjectToWorld , v.vertex ).xyz;
                o.pos   = UnityObjectToClipPos( v.vertex );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                return 1 / max( length( i.world - _FlameShadowCenter.xyz ) , .001 );
            }
            ENDCG
        }
    }
}
