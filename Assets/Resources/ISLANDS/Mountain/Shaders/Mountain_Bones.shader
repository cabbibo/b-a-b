// The bird's bones on the Mountain ( BirdSkeleton , set by ScenePostSettings' Bones Material ) : Islands/Cave/Bones' placing,
// with the mountain snow's look ( MountainSnow.cginc : the terrain's pink ramp , sparkles , rim )
Shader "Islands/Mountain/Bones"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Size ("Size", float) = .01

        // the mountain snow ( MountainSnow.cginc : the terrain's look )
        _GlintStrength ("Glint Strength", Float) = 20
        // metres a sparkle is across , about
        _GlintSize ("Glint Size", Float) = .1
        _RimStrength ("Rim Strength", Float) = 1
        _RimPower ("Rim Power", Float) = 4
        _RimColor ("Rim Color", Color) = (1, .85, .95, 1)
        _RimZucconi ("Rim Zucconi", Range(0, 1)) = .3
        _RimSunSide ("Rim Sun Side", Range(0, 1)) = .5

        // opal ( Chunks/Opal.cginc , as the Bird Opal text ) instead of the snow
        [ToggleUI] _OpalOn ("Opal ( off = the mountain snow )", Float) = 1
        [KeywordEnum(Fire, Crystal, Black)] _Opal ("Opal Version", Float) = 0
        _OpalBody ("Opal Body Tint", Color) = (1,1,1,1)
        _OpalFire ("Opal Fire ( flash brightness )", Range(0,8)) = 2
        _OpalScale ("Opal Patch Scale ( patches per metre )", float) = 12
        _OpalDepth ("Opal Depth ( metres it traces in )", float) = .06
        _OpalSteps ("Opal Trace Steps", Range(1,16)) = 6
        _OpalMilk ("Opal Milkiness", Range(0,100)) = 25
        _OpalSharpness ("Opal Flash Sharpness", Range(1,64)) = 10
        _OpalSpacing ("Opal Colour Spread", Range(0,6)) = 2
        _OpalShimmer ("Opal Shimmer", Range(0,1)) = .3
        _OpalShimmerSpeed ("Opal Shimmer Speed", Range(0,4)) = .4
        _OpalRefract ("Opal Refraction", Range(0,1)) = .5
        _OpalGloss ("Opal Gloss", Range(0,4)) = 1
        _OpalGlossPower ("Opal Gloss Sharpness", Range(2,256)) = 60
        _OpalRoundness ("Opal Roundness", Range(0,1)) = .7
        _OpalDarkness ("Opal Darkness ( contrast )", Range(0,1)) = 0
    }

    SubShader
    {
        Cull Off

        Tags
        {
            "Queue" = "Geometry+8"
        }

        Pass
        {
            LOD 100
            Cull Off
            Tags
            {
                "LightMode" = "ForwardBase"
            }

            CGPROGRAM
            #pragma target 4.5

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_instancing
            #pragma instancing_options procedural:setup

            #include "UnityCG.cginc"
            #include "Assets/Resources/ISLANDS/Mountain/Shaders/MountainSnow.cginc"
            #include "Assets/Resources/Shaders/Chunks/Opal.cginc"
            #pragma shader_feature_local _OPAL_FIRE _OPAL_CRYSTAL _OPAL_BLACK
            float _OpalOn;

            struct FullTransform
            {
                float4x4 fullMatrix;
                float3   pos;
                float3   vel;
                float2   debug;
            };

            StructuredBuffer<FullTransform> _FinalTransformBuffer;

            uniform int   _Count;

            struct varyings
            {
                float4 pos : SV_POSITION;
                float3 nor : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 glintPos : TEXCOORD2; // the bone's own space , in metres : the sparkles stay on it
            };

            varyings vert( appdata_full v , uint instanceID : SV_InstanceID )
            {
                varyings o;

                FullTransform ft = _FinalTransformBuffer[ instanceID ];

                float4x4 worldMat = ft.fullMatrix;

                float3 worldPos = mul( worldMat , float4( v.vertex.xyz , 1 ) ).xyz;
                float3 worldNor = mul( worldMat , float4( v.normal.xyz , 0 ) ).xyz;

                if ( instanceID >= _Count )
                {
                    worldPos = 0;
                    worldNor = float3( 0 , 1 , 0 );
                }

                o.worldPos = worldPos;
                o.nor      = normalize( worldNor );
                o.pos      = mul( UNITY_MATRIX_VP , float4( o.worldPos , 1.0f ) );

                // bone space , each bone its own spot in the sparkles
                o.glintPos = mul( (float3x3)worldMat , v.vertex.xyz ) + MountainSnowOffset( float( instanceID ) );

                return o;
            }

            float4 frag( varyings v ) : COLOR
            {
                float  jitter = frac( 52.9829189 * frac( dot( v.pos.xy , float2( .06711056 , .00583715 ) ) ) );
                float3 col = _OpalOn > .5 ? OpalSurface( v.worldPos , v.nor , v.glintPos , jitter )
                                          : MountainSnow( v.worldPos , v.nor , v.glintPos , 1 );
                return float4( col , 1 );
            }
            ENDCG
        }
    }

    Fallback Off
}
