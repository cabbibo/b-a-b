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

    // the torches ( 16 closest per grid cell, the cave way ) + the bird, globals from FlameDarkness
    // + their shadows ( FlameTorchShadows )
    #define FLAME_SHADOWS
    #include "Assets/Resources/Shaders/Chunks/FlameLightGrid.cginc"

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

        // sky stays dark, only surfaces get lit
        float3 light = Linear01Depth(raw) < .999 ? FlameLightAt(wp, n) : _FlameAmbient;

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

    // pass 2 : the scene, darkened by the blurred light, with the traced glow added on top
    TEXTURE2D_SAMPLER2D(_FlameLightTex, sampler_FlameLightTex);
    TEXTURE2D_SAMPLER2D(_FlameTraceTex, sampler_FlameTraceTex);

    float _Additive;
    float _Darkening; // the whole screen darker, evenly, under the glow

    float4 FragComposite(VaryingsDefault i) : SV_Target
    {
        float4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoord);
        float3 light = SAMPLE_TEXTURE2D(_FlameLightTex, sampler_FlameLightTex, i.texcoord).rgb;
        float3 glow = SAMPLE_TEXTURE2D(_FlameTraceTex, sampler_FlameTraceTex, i.texcoord).rgb;

        float3 lit = lerp(col.rgb, col.rgb * light, _Strength) * (1 - _Darkening);
        return float4(lit + glow * _Additive, col.a);
    }

    // pass 3 : traced. Steps from the camera through the air up to whatever's behind the pixel, and
    // adds up how close each step is to a flame ( the grid's 16 closest + the bird ) : glowing air
    int   _TraceSteps;
    float _TraceMaxDistance;
    float _TraceDensity;

    float  _FlameTraceNoise;            // 0 = smooth, 1 = all puffs
    float4 _FlameTraceNoiseScaleSpeed;  // xyz = drift ( meters a second ), w = puffs per meter
    float4 _FlameTraceJitter;           // x = 0 noise / 1 dither, y = frame ( 0 = still )
    float  _FlameTraceStepGrowth;       // 0 = even steps, higher = short near the camera, long far away
    float  _FlameFogSwapExtra;          // extra where the light swaps between lit and shadowed ( the shafts' edges )

    float TraceHash(float3 p)
    {
        p = frac(p * 0.3183099 + .1);
        p *= 17.0;
        return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
    }

    // smooth 3D value noise, 0 - 1
    float TraceNoise(float3 x)
    {
        float3 i = floor(x);
        float3 f = frac(x);
        f = f * f * (3 - 2 * f);

        return lerp(lerp(lerp(TraceHash(i + float3(0, 0, 0)), TraceHash(i + float3(1, 0, 0)), f.x),
                         lerp(TraceHash(i + float3(0, 1, 0)), TraceHash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(TraceHash(i + float3(0, 0, 1)), TraceHash(i + float3(1, 0, 1)), f.x),
                         lerp(TraceHash(i + float3(0, 1, 1)), TraceHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
    }

    // how thick the glowing air is here : two drifting octaves, faded in by _FlameTraceNoise
    float TraceDensityAt(float3 p)
    {
        float3 q = (p - _FlameTraceNoiseScaleSpeed.xyz * _Time.y) * _FlameTraceNoiseScaleSpeed.w;
        float  n = TraceNoise(q) * .65 + TraceNoise(q * 2.7 + 17.3) * .35;

        // puffier the higher it goes : the low parts of the noise thin right out
        n = saturate((n - .5 * _FlameTraceNoise) / max(1 - .5 * _FlameTraceNoise, .001));
        return lerp(1, n * 2, _FlameTraceNoise);
    }

    float4 FragTrace(VaryingsDefault i) : SV_Target
    {
        float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, i.texcoordStereo);
        float3 end = WorldPosFromDepth(i.texcoord, raw);

        float3 toEnd = end - _CameraPos;
        float  len   = length(toEnd);
        float3 dir   = toEnd / max(len, 1e-4);

        len = min(len, _TraceMaxDistance); // the sky is a long way off : only so far

        int   steps   = max(_TraceSteps, 1);

        // a different start along the ray per pixel, so the steps don't band ( the blur smooths it )
        // x = 0 interleaved gradient noise ( evenly spread, no clumps ) , 1 = 4x4 ordered dither
        // shifted by the golden ratio every frame ( y = frame ) so the pattern never sits still long enough to read
        float pattern;
        if (_FlameTraceJitter.x < .5)
        {
            pattern = frac(52.9829189 * frac(dot(i.vertex.xy, float2(0.06711056, 0.00583715))));
        }
        else
        {
            // 4x4 Bayer built from two 2x2 ones ( 0 2 / 3 1 ), no arrays so it compiles everywhere
            float2 p  = floor(fmod(i.vertex.xy, 4));
            float2 lo = fmod(p, 2);
            float2 hi = floor(p / 2);
            float  b  = 4 * fmod(lo.x * 2 + lo.y * 3, 4) + fmod(hi.x * 2 + hi.y * 3, 4);
            pattern = (b + .5) / 16;
        }
        float jitter = frac(pattern + _FlameTraceJitter.y * 0.61803398875);

        float total = 0;

        // like the main fog : steps grow further out ( short near the camera, long far away ), and wherever the
        // light swaps between lit and shadowed from one step to the next there's extra, so the shafts' edges show
        float grow   = 1 + _FlameTraceStepGrowth;
        float litWas = -1;

        [loop]
        for (int s = 0; s < steps; s++)
        {
            float t0 = pow(max((s + jitter) / steps, 0), grow) * len;
            float t1 = pow(max(min(s + 1 + jitter, steps) / steps, 0), grow) * len;
            float3 p = _CameraPos + dir * t0;

            float open;
            float glow = FlameVolumeAt(p, open);

            float lit  = open > 1e-4 ? glow / open : 1;
            float swap = litWas < 0 ? 0 : abs(lit - litWas);
            litWas = lit;

            total += (glow + _FlameFogSwapExtra * open * swap) * TraceDensityAt(p) * max(t1 - t0, 0);
        }

        return float4(_FlameLightColor.rgb * total * _TraceDensity, 1);
    }

    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0 light
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertDefault
            #pragma fragment FragLight
            ENDHLSL
        }

        Pass // 1 blur
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertDefault
            #pragma fragment FragBlur
            ENDHLSL
        }

        Pass // 2 composite
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            ENDHLSL
        }

        Pass // 3 traced glow
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertDefault
            #pragma fragment FragTrace
            ENDHLSL
        }
    }
}
