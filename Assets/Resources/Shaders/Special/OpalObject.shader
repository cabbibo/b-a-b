// Opal on any regular mesh ( the central logo ... ) : Chunks/Opal.cginc's OpalSurface , as the mountain bird / bones .
// The patches are traced in the object's own space ( scaled to metres ) , so they stay stuck on it as it moves
Shader "Bird/Opal Object"
{
    Properties
    {
        [KeywordEnum(Fire, Crystal, Black)] _Opal ("Opal Version", Float) = 0
        _OpalBody ("Opal Body Tint", Color) = (1,1,1,1)
        _OpalFire ("Opal Fire ( flash brightness )", Range(0,8)) = 2
        _OpalScale ("Opal Patch Scale ( patches per metre )", float) = 4
        _OpalDepth ("Opal Depth ( metres it traces in )", float) = .2
        _OpalSteps ("Opal Trace Steps", Range(1,16)) = 8
        _OpalMilk ("Opal Milkiness", Range(0,100)) = 8
        _OpalSharpness ("Opal Flash Sharpness", Range(1,64)) = 10
        _OpalSpacing ("Opal Colour Spread", Range(0,6)) = 2
        _OpalShimmer ("Opal Shimmer", Range(0,1)) = .3
        _OpalShimmerSpeed ("Opal Shimmer Speed", Range(0,4)) = .4
        _OpalRefract ("Opal Refraction", Range(0,1)) = .5
        _OpalGloss ("Opal Gloss", Range(0,4)) = 1
        _OpalGlossPower ("Opal Gloss Sharpness", Range(2,256)) = 60
        _OpalRoundness ("Opal Roundness", Range(0,1)) = .7
        _OpalDarkness ("Opal Darkness ( contrast )", Range(0,1)) = 0
        _ShadowStrength ("Shadow Strength", Range(0,1)) = .4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull [_Cull]

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma shader_feature_local _OPAL_FIRE _OPAL_CRYSTAL _OPAL_BLACK

            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Assets/Resources/Shaders/Chunks/Opal.cginc"

            float _ShadowStrength;

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float3 nor      : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 opalPos  : TEXCOORD2; // object space , in metres : the patches stay on it
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };

            v2f vert( appdata_full v )
            {
                v2f o;
                o.pos      = UnityObjectToClipPos( v.vertex );
                o.worldPos = mul( unity_ObjectToWorld , v.vertex ).xyz;
                o.nor      = UnityObjectToWorldNormal( v.normal );
                o.opalPos  = mul( (float3x3)unity_ObjectToWorld , v.vertex.xyz );
                TRANSFER_SHADOW( o );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f v ) : SV_Target
            {
                float  jitter = frac( 52.9829189 * frac( dot( v.pos.xy , float2( .06711056 , .00583715 ) ) ) );
                float3 col = OpalSurface( v.worldPos , v.nor , v.opalPos , jitter );
                col *= lerp( 1 , SHADOW_ATTENUATION( v ) , _ShadowStrength );
                UNITY_APPLY_FOG( v.fogCoord , col );
                return float4( col , 1 );
            }
            ENDCG
        }
    }

    // its shadow caster
    Fallback "VertexLit"
}
