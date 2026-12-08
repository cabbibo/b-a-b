Shader "Hidden/LivingCallGraph/Render"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Off

        HLSLINCLUDE
        StructuredBuffer<float4> _Pos;
        StructuredBuffer<float4> _NodeInfo;   // x = hue, y = entry point, z = size
        StructuredBuffer<uint>   _NodeHeat;
        StructuredBuffer<uint>   _NodeHits;
        StructuredBuffer<float>  _NodeTime;   // ms this frame (including callees)
        StructuredBuffer<uint>   _NodeFlags;  // 1 = focused, 2 = focused calls it, 4 = it calls focused, 8 = same file
                                              // bits 8-15 = downstream depth from focus, bits 16-23 = upstream depth (0 = unreached)
                                              // bit 24 = ran in the frame being shown
        StructuredBuffer<int4>   _Edges;      // x = src, y = dst, z = runtime-discovered
        StructuredBuffer<uint>   _EdgeHeat;
        StructuredBuffer<uint>   _EdgeHits;
        StructuredBuffer<uint>   _EdgeRan;    // 1 = this call happened in the frame being shown
        StructuredBuffer<int>    _GroupAccum; // per file: sumX, sumY, sumZ (fixed 64), count, radius bits
        StructuredBuffer<float>  _GroupHue;

        float4x4 _View;
        float4x4 _Proj;
        float _NodeSize;
        float _EdgeWidth;
        float _Ghost;
        float _HullAlpha;
        float _Glow;        // how bright firing is
        float _PixelScale;  // world size of one pixel at view depth 1 (edges never get thinner than ~1.5px)
        int   _Hover;       // focused node or -1
        int   _FrameOnly;   // 1 = a single frame is shown: darken everything that didn't run in it
        float _FrameDim;    // brightness kept by things outside that frame
        StructuredBuffer<int> _HullGroups; // files of all focused nodes (one hull instance each)

        static const float2 corners[6] = { float2(-1,-1), float2(1,-1), float2(1,1), float2(-1,-1), float2(1,1), float2(-1,1) };
        static const float3 calleeTint = float3(1.0, 0.6, 0.2);
        static const float3 callerTint = float3(0.3, 0.8, 1.0);

        float3 Hue(float h)
        {
            return saturate(abs(frac(h + float3(0, 2, 1) / 3.0) * 6.0 - 3.0) - 1.0);
        }

        uint DownDepth(uint f) { return (f >> 8) & 255; }
        uint UpDepth(uint f)   { return (f >> 16) & 255; }
        float DepthFade(uint d) { return max(1.0 / (1.0 + 0.45 * (d - 1.0)), 0.25); }
        // how "worn in" something is: 0 never fired .. 1 fired thousands of times
        float UseLevel(uint hits) { return saturate(log2(1.0 + hits) / 12.0); }
        // 0.02 ms -> ~0.1, 1 ms -> ~0.6, 16 ms -> 1
        float TimeLevel(float ms) { return ms > 0 ? saturate(log(1.0 + ms / 0.02) / log(801.0)) : 0; }

        float3 NodeColor(uint n)
        {
            return lerp(Hue(_NodeInfo[n].x), 1.0, 0.25);
        }

        struct v2f
        {
            float4 pos  : SV_POSITION;
            float2 uv   : TEXCOORD0;
            float4 colA : TEXCOORD1;
            float4 colB : TEXCOORD2;
            float4 data : TEXCOORD3;
        };
        ENDHLSL

        // pass 0: nodes
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            v2f vert(uint vid : SV_VertexID, uint iid : SV_InstanceID)
            {
                v2f o;
                float4 info = _NodeInfo[iid];
                float heat = asfloat(_NodeHeat[iid]);
                float alive = _NodeHits[iid] > 0 ? 1.0 : 0.0;
                uint flags = _NodeFlags[iid];
                uint down = DownDepth(flags), up = UpDepth(flags);
                float focus = 1.0;
                if (_Hover >= 0)
                {
                    if (flags & 1) focus = 2.0;
                    else if (down > 0 || up > 0) focus = 2.0 * DepthFade(down > 0 ? down : up);
                    else if (flags & 8) focus = 1.0;
                    else focus = 0.12;
                }
                float size = _NodeSize * info.z * (1.0 + heat * 0.8) * (info.y > 0.5 ? 1.5 : 1.0) * ((flags & 1) ? 1.6 : 1.0);
                float2 c = corners[vid];
                float4 vp = mul(_View, float4(_Pos[iid].xyz, 1));
                vp.xy += c * size * 3.0;
                o.pos = mul(_Proj, vp);
                o.uv = c * 3.0;
                float3 col = NodeColor(iid);
                if (up > 0) col = callerTint;
                if (down > 0) col = calleeTint;
                if (flags & 1) col = 1.0;
                float ran = (flags >> 24) & 1;
                o.colA = float4(col, (_FrameOnly && !ran) ? _FrameDim : 1.0);
                o.colB = float4(TimeLevel(_NodeTime[iid]), UseLevel(_NodeHits[iid]), 0, 0);
                o.data = float4(heat, alive, info.y, focus);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv);
                if (r > 3.0) discard;
                float heat = i.data.x, alive = i.data.y, entry = i.data.z, focus = i.data.w;
                float timeLvl = i.colB.x, use = i.colB.y;
                float core = smoothstep(1.0, 0.75, r);
                float ring = entry * smoothstep(0.08, 0.0, abs(r - 1.12)) * 0.6;
                float halo = exp(-r * r * 0.6) * heat;
                float base = _Ghost + alive * (0.25 + 0.9 * use);
                float3 rgb = i.colA.rgb * (core * base + ring * (0.3 + alive * 0.5)) * focus
                           + lerp(i.colA.rgb, 1.0, 0.5) * halo * _Glow
                           + core * heat * _Glow;
                // time ring: thicker + redder the longer it took this frame
                if (timeLvl > 0)
                {
                    float inner = 1.3, outer = 1.45 + 1.3 * timeLvl;
                    float band = smoothstep(inner - 0.06, inner + 0.06, r) * smoothstep(outer + 0.06, outer - 0.06, r);
                    float3 tc = lerp(float3(1.0, 0.85, 0.25), float3(1.0, 0.12, 0.08), timeLvl);
                    rgb += tc * band * (0.35 + 0.65 * timeLvl) * min(focus, 1.0);
                }
                return float4(rgb * i.colA.a, 1);
            }
            ENDHLSL
        }

        // pass 1: edges (directed: dim at caller, bright at callee, pulse travels caller -> callee)
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            v2f vert(uint vid : SV_VertexID, uint iid : SV_InstanceID)
            {
                v2f o;
                int4 e = _Edges[iid];
                float heat = asfloat(_EdgeHeat[iid]);
                // every edge inside the reachable chain lights up, fading with distance from the focus
                uint fa = _NodeFlags[e.x], fb = _NodeFlags[e.y];
                bool outgoing = _Hover >= 0 && ((fa & 1) || DownDepth(fa) > 0) && DownDepth(fb) > 0;
                bool incoming = _Hover >= 0 && ((fb & 1) || UpDepth(fb) > 0) && UpDepth(fa) > 0;
                uint depth = outgoing ? DownDepth(fb) : UpDepth(fa);
                float focus = _Hover < 0 ? 1.0 : ((outgoing || incoming) ? 4.0 * DepthFade(depth) : 0.12);
                float3 va = mul(_View, float4(_Pos[e.x].xyz, 1)).xyz;
                float3 vb = mul(_View, float4(_Pos[e.y].xyz, 1)).xyz;
                float2 c = corners[vid];
                float along = c.x * 0.5 + 0.5;
                float3 dir = vb - va;
                float3 perp = cross(dir, float3(0, 0, 1));
                perp *= rsqrt(max(dot(perp, perp), 1e-8));
                float use = UseLevel(_EdgeHits[iid]);
                float w = _EdgeWidth * (1.0 + heat * 2.5 + use * 1.5) * ((outgoing || incoming) ? (depth <= 1 ? 1.8 : 1.3) : 1.0);
                float depth = max(-lerp(va.z, vb.z, along), 0.01);
                w = max(w, 0.8 * _PixelScale * depth);
                float3 vp = lerp(va, vb, along) + perp * c.y * w;
                o.pos = mul(_Proj, float4(vp, 1));
                o.uv = float2(along, c.y);
                float3 runtimeTint = float3(1.0, 0.35, 0.9);
                float3 ca = e.z ? runtimeTint : NodeColor(e.x);
                float3 cb = e.z ? runtimeTint : NodeColor(e.y);
                if (outgoing) ca = cb = calleeTint;
                if (incoming) ca = cb = callerTint;
                o.colA = float4(ca, (_FrameOnly && _EdgeRan[iid] == 0) ? _FrameDim : 1.0);
                o.colB = float4(cb, 0);
                o.data = float4(heat, use, e.z, focus);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float along = i.uv.x;
                float across = 1.0 - abs(i.uv.y);
                float heat = i.data.x, use = i.data.y, focus = i.data.w;
                float alive = use > 0 ? 1.0 : 0.0;
                float grad = lerp(0.35, 1.0, along);
                float base = (_Ghost * 0.6 + alive * (0.15 + 0.7 * use)) * grad * focus;
                float pulsePos = saturate((1.0 - heat) * 1.6);
                float pulse = exp(-pow((along - pulsePos) * 9.0, 2.0)) * heat;
                float3 col = lerp(i.colA.rgb, i.colB.rgb, along);
                float soft = across * across;
                float3 rgb = col * (base + heat * 0.5 * grad * _Glow) * across + lerp(col, 1.0, 0.6) * pulse * _Glow * soft;
                return float4(rgb * i.colA.a, 1);
            }
            ENDHLSL
        }

        // pass 2: file hulls (one soft bubble per .cs file around its methods)
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            // one instance per focused file
            v2f vert(uint vid : SV_VertexID, uint iid : SV_InstanceID)
            {
                v2f o = (v2f)0;
                int grp = _HullGroups[iid];
                int b = grp * 5;
                float cnt = _GroupAccum[b + 3];
                if (cnt < 2) { o.pos = float4(0, 0, -10, 1); return o; } // single-method files: no hull
                float3 center = float3(_GroupAccum[b], _GroupAccum[b + 1], _GroupAccum[b + 2]) / (64.0 * cnt);
                float radius = asfloat(_GroupAccum[b + 4]) + _NodeSize * 3.0;
                float2 c = corners[vid];
                float4 vp = mul(_View, float4(center, 1));
                vp.xy += c * radius;
                o.pos = mul(_Proj, vp);
                o.uv = c;
                o.colA = float4(lerp(Hue(_GroupHue[grp]), 1.0, 0.3), 0);
                o.data = float4(1, 0, 0, 0);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv);
                if (r > 1.0) discard;
                float fill = smoothstep(1.0, 0.2, r) * 0.25;
                float rim = smoothstep(0.88, 0.97, r) * smoothstep(1.0, 0.97, r);
                return float4(i.colA.rgb * (fill + rim) * _HullAlpha * i.data.x, 1);
            }
            ENDHLSL
        }
    }
}
