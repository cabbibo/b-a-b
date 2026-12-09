// Master Darkness : the whole screen faded to _Color by _Darkness, except anything that's marked the top stencil
// bit ( 128 ) : add this to a pass to keep it lit
//
//      Stencil { Ref 128 WriteMask 128 Comp Always Pass Replace }
//
// Drawn by MasterDarkness.cs after the transparent things, before post processing
Shader "Hidden/MasterDarkness"
{
    SubShader
    {
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha

            Stencil
            {
                Ref 128
                ReadMask 128
                Comp NotEqual
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float  _Darkness;
            float4 _Color;

            // one triangle over the whole screen
            float4 vert( uint id : SV_VertexID ) : SV_POSITION
            {
                float2 uv = float2( ( id << 1 ) & 2 , id & 2 );
                return float4( uv * 2 - 1 , 0 , 1 );
            }

            float4 frag() : SV_Target
            {
                return float4( _Color.rgb * _Darkness , _Darkness );
            }
            ENDCG
        }
    }
}
