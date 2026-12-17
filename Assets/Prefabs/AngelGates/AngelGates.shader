// AnalogSnowboarding's URP/AngelGates, ported to the built in pipeline , then made glass :
// a shiny iridescent glow you see through , fading out with distance.
// the iridescence is a thin film : the rainbow runs with the angle you see the wing at , and drifts over it
Shader "Objects/AngelGates"
{
    Properties
    {

        _NormalMap ("Normal Map", 2D) = "bump" {}
        _TriplanarMultiplier ("Triplanar Multiplier", Vector) = (1, 1, 1)
        _TriplanarSharpness ("Triplanar Sharpness", Float) = 1.0
        _TriplanarNormalWeight ("Triplanar Normal Weight", Float) = 1.0

        _HighColor ("High Color", Color) = (1, 1, 1, 1)
        _LowColor ("Low Color", Color) = (0.5, 0.5, 0.5, 1)

        [Header(Glass)]
        _Glow ("Glow", Float) = 1
        // how much it glows looking straight at it , and at its edges
        _Core ("Core", Float) = .15
        _EdgeGlow ("Edge Glow", Float) = 1.5
        _Iridescence ("Iridescence", Float) = 1
        // how many rainbows from face on to edge on
        _IridescenceBands ("Iridescence Bands", Float) = 1.5
        _IridescenceDrift ("Iridescence Drift", Float) = .05
        _Shine ("Shine", Float) = 4
        _ShineSharpness ("Shine Sharpness", Float) = 48

        [Header(Distance)]
        // metres : all there up to Fade Start , gone by Fade End
        _FadeStart ("Fade Start", Float) = 100
        _FadeEnd ("Fade End", Float) = 600

        // the gate you are being sent at next. pushed per renderer through a property
        // block by Gate.SetHighlight, so one gate lights while its neighbours stay dark.
        //
        // it starts at a flat 100x white, which is not a look, it is a test. nothing
        // that bright can be mistaken for the gate not lighting up, so if you see
        // nothing at all the fault is somewhere else and not in here. turn the
        // brightness down and the rim up once you know it works
        _NextGate ("Next Gate", Range(0, 1)) = 0
        _NextGateColor ("Next Gate Color", Color) = (1, 1, 1, 1)
        _NextGateBrightness ("Next Gate Brightness", Float) = 100
        _NextGatePulseSpeed ("Next Gate Pulse Speed", Float) = 4

        // 0 blasts the whole gate evenly, 1 shapes it into a breathing rim that keeps
        // the wings readable
        _NextGateRim ("Next Gate Rim", Range(0, 1)) = 0

    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent" "Queue"="Transparent"
        }

        Cull Off
        ZWrite Off
        Blend One One

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

        float  _NextGate;
        float4 _NextGateColor;
        float  _NextGateBrightness;
        float  _NextGatePulseSpeed;
        float  _NextGateRim;

        float _Glow;
        float _Core;
        float _EdgeGlow;
        float _Iridescence;
        float _IridescenceBands;
        float _IridescenceDrift;
        float _Shine;
        float _ShineSharpness;
        float _FadeStart;
        float _FadeEnd;
        ENDCG

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode"="ForwardBase"
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 texcoord : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 worldPos : TEXCOORD2;
                float2 texCoord : TEXCOORD4;
                float3 normalOS : TEXCOORD5;
                float4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 worldPos = mul(unity_ObjectToWorld, float4(input.positionOS.xyz, 1)).xyz;
                o.normalWS = UnityObjectToWorldNormal(input.normalOS);
                o.normalOS = input.normalOS;
                o.positionCS = mul(UNITY_MATRIX_VP, float4(worldPos, 1));
                o.worldPos = worldPos;
                o.texCoord = input.texcoord;
                o.color = input.color;
                return o;
            }


            half4 frag(Varyings v) : SV_Target
            {
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 toCam    = _WorldSpaceCameraPos - v.worldPos;
                float3 viewDir  = normalize(toCam);

                // both sides of the wing are the front ( Cull Off )
                float3 n = normalize(v.normalWS);
                n = dot(n, viewDir) < 0 ? -n : n;

                float ndv     = saturate(dot(n, viewDir));
                float fresnel = 1 - ndv;

                // the film : the rainbow with the angle , drifting slowly over the wing
                float film = fresnel * _IridescenceBands + dot(v.worldPos, float3(.011, .017, .013)) + _Time.y * _IridescenceDrift;
                float3 irid = zucconi(frac(film));

                // glass : faint face on , bright at the edges
                float glow = _Core + _EdgeGlow * fresnel * fresnel;

                // the shine : the sun caught in it , a little of the rainbow in it too
                float3 h     = normalize(lightDir + viewDir);
                float  shine = pow(saturate(dot(n, h)), _ShineSharpness) * _Shine;

                float3 col = irid * glow * _Iridescence + shine * lerp(1, irid, .4);
                col *= _Glow;

                // the next gate, ADDED on top rather than replacing anything, so the
                // wings keep their own shading and the gate still reads as the same
                // object, only lit from inside
                float nextGatePulse = sin(_Time.y * _NextGatePulseSpeed) * .5 + .5;
                float nextGateShape = lerp(1, fresnel * fresnel + nextGatePulse * .35, _NextGateRim);
                col += _NextGate * _NextGateColor.rgb * _NextGateBrightness * nextGateShape;

                // further off , less of it ( added light , so fading it out is just less )
                col *= 1 - saturate((length(toCam) - _FadeStart) / max(_FadeEnd - _FadeStart, .001));

                return float4(col, 1.0);
            }
            ENDCG
        }


        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode"="ShadowCaster"
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f
            {
                V2F_SHADOW_CASTER;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
