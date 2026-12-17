// AnalogSnowboarding's SNOW/Test2, ported to the built in pipeline for the mountain terrain.
// same shading, triplanar normal, light plane glint and shadow darkening. The carve ray march and the carve glow too
// ( SNOW.cginc's TraceSnowRefinedProjectedOnSlope2 ) : the snow pressed in where the bird flew close or crashed ,
// from SnowCarve ( on the terrain ) , traced into for real so the trench has walls. Off ( _SNOW_CARVE ) without one.
// the landing colour is snowboard gameplay and is left out
Shader "Islands/Mountain/Terrain"
{
    Properties
    {

        _NormalMap ("Normal Map", 2D) = "bump" {}
        _TriplanarMultiplier ("Triplanar Multiplier", Vector) = (.1, .1, .1)
        _TriplanarSharpness ("Triplanar Sharpness", Float) = 0.3
        _TriplanarNormalWeight ("Triplanar Normal Weight", Float) = 4

        _GlintStrength ("Glint Strength", Float) = 5
        _GlintSize ("Glint Size", Float) = 1 // bigger = bigger sparkles

        [Header(Rim)]
        // light along the edges you see side on : ridges , the mountain against the sky , the walls of a trench
        _RimStrength ("Rim Strength", Float) = 1
        // higher = a thinner rim , right at the edge
        _RimPower ("Rim Power", Float) = 4
        _RimColor ("Rim Color", Color) = (1, .85, .95, 1)
        // the rim as a rainbow ( zucconi , across its width )
        _RimZucconi ("Rim Zucconi", Range(0, 1)) = .3
        // 0 = all round , 1 = only on the side the sun's on
        _RimSunSide ("Rim Sun Side", Range(0, 1)) = .5

        [Header(Carve)]
        // metres a full carve goes down ( 0 = the snow depth ) . deeper than the snow is fine : it's traced , not built
        _CarveDepth ("Carve Depth", Float) = 0
        // the warm glow down inside a trench ( bounced sun )
        _CarveGlow ("Carve Glow", Float) = 1
        // darker the further in it's pressed ( 1 = black at the bottom )
        _CarveDarken ("Carve Darken", Range(0, 1)) = .6
        // the depth as a rainbow , to read it
        _CarveRainbow ("Carve Rainbow", Range(0, 1)) = .7
        // how many rainbows from the top of the snow to the bottom of the deepest carve
        _CarveRainbowBands ("Carve Rainbow Bands", Float) = 1
        // metres : how far the trench's edge is broken up , so it isn't a clean stencil
        _CarveEdgeNoise ("Carve Edge Noise", Float) = .5
        // how many carve texels the read is blurred over
        _CarveBlurTexels ("Carve Blur Texels", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }

        Pass
        {
            Tags { "LightMode"="ForwardBase" "TerrainCompatible"="True" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile _ _SNOW_CARVE

            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Assets/Resources/Shaders/Chunks/zucconi.cginc"
            #include "Assets/Resources/Shaders/Chunks/SnowShading.cginc"
            #include "Assets/Resources/Shaders/Chunks/GLINT.cginc"
            #include "Assets/Resources/Shaders/Chunks/Tint.cginc"
            #include "Assets/Resources/Shaders/Chunks/noise.cginc"

            sampler2D _NormalMap;
            float3 _TriplanarMultiplier;
            float _TriplanarSharpness;
            float _TriplanarNormalWeight;
            float _GlintStrength;
            float _GlintSize;

            float  _RimStrength;
            float  _RimPower;
            float4 _RimColor;
            float  _RimZucconi;
            float  _RimSunSide;

            float _CarveDepth;
            float _CarveGlow;
            float _CarveDarken;
            float _CarveRainbow;
            float _CarveRainbowBands;
            float _CarveEdgeNoise;
            float _CarveBlurTexels;

            // SnowCarve's
            sampler2D _SnowCarveTex;
            float4    _SnowCarveTex_TexelSize;
            float4    _SnowCarveRect; // the terrain's corner xz , its size xz

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 nor : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_SHADOW_COORDS(2)
            };

            // SNOW.cginc's own unpack, not UnityCG's
            float3 SnowUnpackNormal(float3 normal)
            {
                return normalize(normal - .5);
            }

            float3 triplanarNormal(float3 p, float3 n, float offset)
            {
                float2 uvX = p.zy * _TriplanarMultiplier + offset;
                float2 uvY = p.xz * _TriplanarMultiplier + offset;
                float2 uvZ = p.xy * _TriplanarMultiplier + offset;

                half3 tnormalX = SnowUnpackNormal(tex2D(_NormalMap, uvX % 1));
                half3 tnormalY = SnowUnpackNormal(tex2D(_NormalMap, uvY % 1));
                half3 tnormalZ = SnowUnpackNormal(tex2D(_NormalMap, uvZ % 1));

                tnormalX = normalize(half3(tnormalX.xy * _TriplanarNormalWeight + n.zy, n.x));
                tnormalY = normalize(half3(tnormalY.xy * _TriplanarNormalWeight + n.xz, n.y));
                tnormalZ = normalize(half3(tnormalZ.xy * _TriplanarNormalWeight + n.xy, n.z));

                half3 blend = pow(abs(n), _TriplanarSharpness);
                blend /= dot(blend, 1.0);

                return normalize(tnormalX.zyx * blend.x + tnormalY.xzy * blend.y + tnormalZ.xyz * blend.z);
            }

            float2 ProjectOntoLightPlane(float3 worldPos, float3 lightDir, float3 upVec)
            {
                float3 tangent = normalize(cross(upVec, lightDir));
                float3 bitangent = normalize(cross(lightDir, tangent));
                return float2(dot(worldPos, tangent), dot(worldPos, bitangent));
            }

            // ---- the carve ( SNOW.cginc's , built in , in this terrain's xz )

            float2 CarveUV(float3 p)
            {
                return (p.xz - _SnowCarveRect.xy) / max(_SnowCarveRect.zw, 1);
            }

            float CarveAt(float2 uv)
            {
                float blur = _SnowCarveTex_TexelSize.x * max(_CarveBlurTexels, .0001);
                float3 eps = float3(blur, 0, 0);

                float uv1 = tex2Dlod(_SnowCarveTex, float4(uv + eps.xy, 0, 0)).r;
                float uv2 = tex2Dlod(_SnowCarveTex, float4(uv - eps.xy, 0, 0)).r;
                float uv3 = tex2Dlod(_SnowCarveTex, float4(uv + eps.yx, 0, 0)).r;
                float uv4 = tex2Dlod(_SnowCarveTex, float4(uv - eps.yx, 0, 0)).r;
                float uv5 = tex2Dlod(_SnowCarveTex, float4(uv, 0, 0)).r;

                float m = .5;
                return clamp(2 * (uv1 * m + uv2 * m + uv3 * m + uv4 * m + uv5) / (1 + 4 * m), 0, 1);
            }

            float CarveAt(float3 pos)
            {
                // the powder edge broken up
                float e = max(_CarveEdgeNoise, .001);
                float3 broken = pos + e * (noise(pos / e) - .5) + (e * 2) * (noise(pos / (e * 10)) - .5);
                return CarveAt(CarveUV(broken));
            }

            float CarveDepth()
            {
                return _CarveDepth;
            }

            float3 CarvedPos(float3 pos)
            {
                pos.y -= CarveAt(pos) * CarveDepth();
                return pos;
            }

            float3 CarveNormal(float3 pos, float3 slopeNormal)
            {
                float3 N = normalize(slopeNormal);

                // across the surface . flat ( straight up ) crossed with up is nothing , and normalizing nothing is NaN :
                // so against forward there instead ( the same pair the flat case always had : x , -z )
                float3 across    = abs(N.y) < .999 ? float3(0, 1, 0) : float3(0, 0, 1);
                float3 tangent   = normalize(cross(N, across));
                float3 bitangent = cross(N, tangent);

                // about a texel across
                float  width = max(_SnowCarveRect.z * _SnowCarveTex_TexelSize.x, .5);
                float3 epsT  = tangent * width;
                float3 epsB  = bitangent * width;

                float3 l = CarvedPos(pos + epsT);
                float3 r = CarvedPos(pos - epsT);
                float3 d = CarvedPos(pos + epsB);
                float3 u = CarvedPos(pos - epsB);
                float3 val = -cross(r - l, d - u);

                if (length(val) < 1e-9 || any(isnan(val))) return float3(0, 1, 0);
                return normalize(val);
            }

            // down into the snow along the ray , to where it meets the carved surface
            bool TraceCarve(float3 ro, float3 rd, float3 slopeNormal, out float3 finalWorldPos, out float3 fNor, out float brokenAt, out float penetrationDepth)
            {
                // nothing carved here : the snow's top , as it was
                if (CarveAt(ro) < 0.001) {
                    finalWorldPos = ro;
                    fNor = slopeNormal;
                    brokenAt = 0.0;
                    penetrationDepth = 0.0;
                    return false;
                }

                const int steps = 12;
                float maxDist = max(30, CarveDepth() * 40);

                float jitter = frac(sin(dot(ro.xz * 23.17, float2(127.1, 311.7))) * 43758.5453) * .1;
                ro += rd * jitter;

                // the sideways walk keeps the ray's own sideways speed ( normalized , straight down wandered off )
                float3 slopeDir = rd - slopeNormal * dot(rd, slopeNormal);

                float tMin = 0.0;
                float tMax = maxDist;
                float hA = CarvedPos(ro + slopeDir * tMin).y - (ro + rd * tMin).y;
                float hB = CarvedPos(ro + slopeDir * tMax).y - (ro + rd * tMax).y;

                if (hA * hB > 0.0) {
                    float3 slopeB = ro + slopeDir * tMax;
                    finalWorldPos = CarvedPos(slopeB);
                    fNor = CarveNormal(slopeB, slopeNormal);
                    brokenAt = tMax;
                    penetrationDepth = max(0.0, -(finalWorldPos.y - (ro + rd * tMax).y));
                    return false;
                }

                for (int i = 0; i < steps; i++) {
                    float tMid = 0.5 * (tMin + tMax);
                    float hMid = CarvedPos(ro + slopeDir * tMid).y - (ro + rd * tMid).y;

                    if (sign(hA) != sign(hMid)) {
                        tMax = tMid;
                        hB = hMid;
                    } else {
                        tMin = tMid;
                        hA = hMid;
                    }
                }

                float  finalT   = 0.5 * (tMin + tMax);
                float3 slopePos = ro + slopeDir * finalT;
                float3 carved   = CarvedPos(slopePos);

                finalWorldPos = carved;
                fNor = CarveNormal(slopePos, slopeNormal);
                brokenAt = finalT;
                penetrationDepth = max(0.0, length(carved - (ro + rd * finalT)));
                return true;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float3 worldPos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                worldPos += float3(0, 1, 0) * _CarveDepth; // ( lift the snow by the carve depth , so 0 = untouched terrain )
                o.worldPos = worldPos;
                o.nor = UnityObjectToWorldNormal(v.normal);
                o.pos = mul(UNITY_MATRIX_VP, float4(worldPos, 1));
                UNITY_TRANSFER_SHADOW(o, worldPos);
                return o;
            }

            float4 frag(v2f i
            #if defined(_SNOW_CARVE)
                , out float depth : SV_Depth
            #endif
                ) : SV_Target
            {
                float shadow = UNITY_SHADOW_ATTENUATION(i, i.worldPos);

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz); // is -_SunDirection
                float3 fNor = normalize(i.nor);
                float3 fWorldPos = i.worldPos;
                float  penetration = 0;
                float  pressed = 0; // how far in it's pushed here , 0 the top of the snow , 1 all of Carve Depth

            #if defined(_SNOW_CARVE)
                // into the snow , where it's been pressed in
                float3 carveNor;
                float  brokenAt;
                TraceCarve(i.worldPos, normalize(i.worldPos - _WorldSpaceCameraPos), fNor, fWorldPos, carveNor, brokenAt, penetration);
                fNor = normalize(lerp(fNor, carveNor, saturate(brokenAt)));
                pressed = CarveAt(fWorldPos);

                float4 clipPos = mul(UNITY_MATRIX_VP, float4(fWorldPos, 1));
                depth = clipPos.z / clipPos.w;
            #endif

                float3 camDir = normalize(_WorldSpaceCameraPos - fWorldPos);
                float3 texturedNormal = triplanarNormal(fWorldPos, fNor, 0);

                float3 tangent = cross(fNor, float3(0, 1, 0));
                if (length(tangent) < 0.00001)
                    tangent = float3(1, 0, 0);
                tangent = normalize(cross(fNor, normalize(tangent)));

                float2 uv = .5 * ProjectOntoLightPlane(fWorldPos, -lightDir, float3(1, 0, 0)) / max(_GlintSize, .0001);
                float glint = GLINT(lightDir, camDir, fNor, tangent, uv);

                float3 col = getShading(lightDir, camDir, normalize(texturedNormal), tangent);
                col -= (1 - shadow) * .2;
                col += glint * _GlintStrength;

                // the warm glow down inside a carve. it is bounced sunlight, so it takes the
                // sun's colour and goes cold with it after dark
                col *= lerp(1, 2 * float3(1, .5, .3) * SunTint(), saturate(penetration / max(CarveDepth(), .01) * 3) * _CarveGlow);

                // the depth as a rainbow ( over the shading , so the walls still read ) , and darker the deeper
                col = lerp(col, col * (zucconi(frac(min(pressed, .999) * _CarveRainbowBands)) * 1.5 + .25), saturate(pressed * 4) * _CarveRainbow);
                col *= 1 - _CarveDarken * pressed;

                // the rim , last : on top of the carve's darkening , so a trench's edges still catch it
                float rim     = pow(1 - saturate(dot(fNor, camDir)), max(_RimPower, .01));
                float sunSide = lerp(1, saturate(dot(fNor, lightDir) * .5 + .5), _RimSunSide);
                col += _RimColor.rgb * lerp(1, zucconi(rim), _RimZucconi) * rim * sunSide * _RimStrength;

                return float4(col, 1);
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
