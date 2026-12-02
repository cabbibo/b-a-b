Shader "Hidden/Custom/FlameDarkness"
{
    HLSLINCLUDE

    #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"

    TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
    TEXTURE2D_SAMPLER2D(_CameraDepthTexture, sampler_CameraDepthTexture);

    float    _Strength;
    float4x4 _InverseProjection;
    float4x4 _CameraToWorld;
    float3   _CameraPos;

    // globals from FlameDarkness : xyz = flame position, w = light radius
    #define MAX_FLAME_LIGHTS 32
    float4 _FlameLights[MAX_FLAME_LIGHTS];
    int    _FlameLightCount;
    float4 _FlameLightColor;
    float  _FlameAmbient;

    float3 WorldPosFromDepth(float2 uv, float rawDepth)
    {
        // point on the far plane through this pixel, in view space ( looking down -z )
        float4 far = mul(_InverseProjection, float4(uv * 2 - 1, 1, 1));
        far.xyz /= far.w;

        float3 viewPos = far.xyz * (LinearEyeDepth(rawDepth) / -far.z);
        return mul(_CameraToWorld, float4(viewPos, 1)).xyz;
    }

    // pass 0 : how much flame light each pixel gets ( drawn small, blurred after )
    float4 FragLight(VaryingsDefault i) : SV_Target
    {
        float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, i.texcoordStereo);

        float3 wp = WorldPosFromDepth(i.texcoord, raw);

        // surface normal from how the position changes across neighbouring pixels, facing the camera
        float3 n = normalize(cross(ddy(wp), ddx(wp)));
        if (dot(n, _CameraPos - wp) < 0) n = -n;

        float3 light = _FlameAmbient;

        // sky stays dark, only surfaces get lit
        if (Linear01Depth(raw) < .999)
        {
            for (int k = 0; k < _FlameLightCount; k++)
            {
                float3 toFlame = _FlameLights[k].xyz - wp;
                float d = length(toFlame);

                float atten = saturate(1 - d / max(_FlameLights[k].w, .001));
                atten *= atten;

                // wrapped, so the back of things isn't totally black right next to a flame
                float facing = saturate(dot(n, toFlame / max(d, .001)) * .75 + .25);

                light += _FlameLightColor.rgb * atten * facing;
            }
        }

        return float4(light, 1);
    }

    // pass 1 : cheap Kawase blur, 4 diagonal taps, run a few times with the offset growing each time
    float4 _BlurTexel; // 1 / light texture size
    float  _BlurOffset;

    float4 FragBlur(VaryingsDefault i) : SV_Target
    {
        float2 o = _BlurTexel.xy * (_BlurOffset + .5);

        float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + float2( o.x,  o.y));
        c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + float2(-o.x,  o.y));
        c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + float2( o.x, -o.y));
        c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord + float2(-o.x, -o.y));
        return c * .25;
    }

    // pass 2 : the scene, darkened by the blurred light
    TEXTURE2D_SAMPLER2D(_FlameLightTex, sampler_FlameLightTex);

    float4 FragComposite(VaryingsDefault i) : SV_Target
    {
        float4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        float3 light = SAMPLE_TEXTURE2D(_FlameLightTex, sampler_FlameLightTex, i.texcoord).rgb;

        return float4(lerp(col.rgb, col.rgb * light, _Strength), col.a);
    }

    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0 light
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragLight
            ENDHLSL
        }

        Pass // 1 blur
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragBlur
            ENDHLSL
        }

        Pass // 2 composite
        {
            HLSLPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            ENDHLSL
        }
    }
}
