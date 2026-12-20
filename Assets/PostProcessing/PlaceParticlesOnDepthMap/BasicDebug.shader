Shader "Unlit/BasicDebug"
{
    Properties
    {
        _Size("Size", Range(0.1, 1000)) = 1
        _MainTex("Texture", 2D) = "white" {}
        _ColorMultiplier("Color Multiplier", Range(0, 100)) = 1
        _NormalOffset("Normal Offset", Range(0, 10)) = 0
        _TileSize("Tile Size", Range(1, 100)) = 1

        _SplatTexture("_SplatTexture", 2D)="white"{}
        _SplatTextureSize("_SplatTextureSize",int) = 1
        _DiscardColor("_DiscardColor",Color)=(1,1,1,1)
        _DiscardCutoff("_DiscardCutoff",float)=.1

        // softer particles : a round falloff across the quad , times an alpha map ( whole quad , not the atlas )
        [Header(Soft Alpha)]
        [MaterialToggle] _SoftAlpha("Soft Alpha", float) = 0
        _AlphaTexture("Alpha Texture", 2D) = "white"{}
        _Softness("Softness", Range(0, 1)) = .5
    }

    SubShader
    {

        Cull Off
        //Blend One One
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        //ZTest Always
        Tags
        {
            "Queue" = "Transparent"
        }
        CGINCLUDE
            #include "BasicDebug.cginc"
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            ENDCG
        }

    }

}