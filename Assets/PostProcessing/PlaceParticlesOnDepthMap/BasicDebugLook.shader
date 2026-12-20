// the splats drawn off to the side for PlaceParticlesOnDepthMap's blur / metaball looks ( its command buffer picks the pass ).
// Its own shader so the normal draw of BasicDebug never sees these passes
Shader "Hidden/BasicDebugLook"
{
    SubShader
    {
        Cull Off

        CGINCLUDE
            #pragma target 4.5
            #include "UnityCG.cginc"
            #include "BasicDebug.cginc"
        ENDCG

        // pass 0 : metaball , nearest sphere wins
        Pass
        {
            Blend Off
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment fragLook
            ENDCG
        }

        // pass 1 : blur , laid over each other just like BasicDebug draws them ( alpha over , last drawn on top , no depth write )
        // so blurred it's the same picture , only blurred
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment fragLookBlur
            ENDCG
        }
    }
}
