using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;

namespace LivingCallGraph
{
    /// <summary>
    /// Window > Analysis > Living Call Graph
    /// Static "possible" call structure laid out by a GPU force simulation. In play mode it records the
    /// profiler frame by frame and lights up the calls that actually happened, in order. Every recorded
    /// frame can be stepped through / replayed in slow motion afterwards. Calls that fire pull their two
    /// methods together, so the layout slowly turns into a map of what your game actually uses.
    /// Node size = lines of code, ring = time this frame, brightness = how often it has fired.
    /// </summary>
    public class LivingCallGraphWindow : EditorWindow
    {
        [MenuItem("Window/Analysis/Living Call Graph")]
        static void Open() => GetWindow<LivingCallGraphWindow>("Living Call Graph");

        [StructLayout(LayoutKind.Sequential)] struct Int2 { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct Int4 { public int x, y, z, w; }

        // ---- settings (serialized so they survive reloads) ----
        [SerializeField] string assemblyNames = "Assembly-CSharp";
        [SerializeField] bool includeProperties = false;
        [SerializeField] bool pruneIsolated = true;
        [SerializeField] bool keepIsolatedMessages = false;
        [SerializeField] float repulsion = 3f;
        [SerializeField] float springK = 1.5f;
        [SerializeField] float springLength = 0.8f;
        [SerializeField] float siblingK = 0.15f;
        [SerializeField] float flow = 0.2f;
        [SerializeField] float gravity = 0.05f;
        [SerializeField] float damping = 0.9f;
        [SerializeField] float flatten = 0f;
        [SerializeField] int substeps = 2;
        [SerializeField] float settleSeconds = 6f;
        [SerializeField] float minEnergy = 1f;
        [SerializeField] int settingsVersion = 0;
        const int SettingsVersion = 2;
        [SerializeField] bool showHulls = true;
        [SerializeField] int reachDepth = 32;
        [SerializeField] float condense = 0f;
        [SerializeField] float hullAlpha = 0.35f;
        [SerializeField] float nodeSize = 0.35f;
        [SerializeField] float edgeWidth = 0.04f;
        [SerializeField] float ghost = 0.2f;
        [SerializeField] float frameDim = 0.05f;
        [SerializeField] float decayRate = 3f;
        [SerializeField] float sweepSeconds = 1.5f;
        [SerializeField] bool orderTime = true;
        [SerializeField] bool live = true;
        [SerializeField] bool loopSweep = true;
        [SerializeField] bool showSettings = false;
        [SerializeField] bool recordEnabled = true;
        [SerializeField] int maxRecordFrames = 1200;
        [SerializeField] float learn = 0.15f;
        [SerializeField] float glow = 2.5f;
        [SerializeField] bool sizeByLines = true;

        // ---- graph + gpu ----
        CallGraphData graph;
        readonly CallGraphProfilerReader reader = new CallGraphProfilerReader();
        readonly List<GpuEvent> frameEvents = new List<GpuEvent>();
        readonly List<Int2> siblingPairs = new List<Int2>();

        ComputeShader sim;
        Material mat;
        int kSim, kDecay, kFire, kClearGroups, kAccumGroups, kRadiusGroups;
        ComputeBuffer posA, posB, vel, nodeInfo, nodeRange, adj;
        ComputeBuffer edges, edgeHeat, edgeHits, nodeHeat, nodeHits, events;
        ComputeBuffer nodeGroup, groupAccum, groupHue, nodeFlags, nodeTime, edgeRan;
        int edgeCapacity, uploadedEdges, eventCapacity, eventCount, runtimeEdges, groupCount;
        RenderTexture rt;
        CommandBuffer cmd;
        Rect viewRect;
        float alpha = 1f;
        int isolatedCount; // layout energy, cools toward minEnergy

        // ---- hover / labels (positions read back from the GPU) ----
        Vector4[] cpuPos;
        AsyncGPUReadbackRequest readback;
        bool readbackPending;
        Matrix4x4 viewM, cpuProjM;
        int hovered = -1;
        Vector2 mouseDownPos;
        GUIStyle labelStyle, panelStyle;

        // ---- camera ----
        float yaw, pitch, dist = 60f;
        Vector3 target;

        // ---- recording / playback ----
        readonly List<FrameRecord> rec = new List<FrameRecord>();
        long recBytes;
        float recMaxMs = 20f;
        int recVersion;
        int viewIndex = -1, lastIngested = -1;
        bool playingBack;           // auto-advancing through the recording
        float playhead;
        bool sweeping;
        double lastTime;
        float[] timeTarget, timeShown; // per-node ms shown as the ring
        bool timeDirty;
        bool suppressClick;
        bool hold;                  // playhead parked inside a frame (scrubbing / stepping call by call)
        double frameShownAt;        // for the "new frame" flash on the HUD
        Rect hudBarRect;
        GUIStyle hudBig, hudSmall;
        Rect graphRect, hotRect;
        readonly List<NodeTime> hotList = new List<NodeTime>();
        FrameRecord hotFor;
        float[] series;             // focused node's ms per recorded frame
        int seriesNode = -2, seriesVersion = -1;
        int seriesRan; float seriesAvg, seriesMax;

        void OnEnable()
        {
            // windows saved with older defaults pick up the tighter, always-heated layout once
            if (settingsVersion < SettingsVersion)
            {
                repulsion = 3f; springK = 1.5f; springLength = 0.8f; minEnergy = 1f;
                settingsVersion = SettingsVersion;
            }
            InitResources();
        }

        void InitResources()
        {
            string[] guids = AssetDatabase.FindAssets("LivingCallGraphSim t:ComputeShader");
            if (guids.Length > 0) sim = AssetDatabase.LoadAssetAtPath<ComputeShader>(AssetDatabase.GUIDToAssetPath(guids[0]));
            var shader = Shader.Find("Hidden/LivingCallGraph/Render");
            if (shader != null) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (sim != null)
            {
                kSim = sim.FindKernel("Simulate");
                kDecay = sim.FindKernel("Decay");
                kFire = sim.FindKernel("Fire");
                kClearGroups = sim.FindKernel("ClearGroups");
                kAccumGroups = sim.FindKernel("AccumGroups");
                kRadiusGroups = sim.FindKernel("RadiusGroups");
            }
            cmd = new CommandBuffer { name = "LivingCallGraph" };
            wantsMouseMove = true;
            Rebuild();
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            ReleaseBuffers();
            if (mat != null) DestroyImmediate(mat);
            if (rt != null) { rt.Release(); DestroyImmediate(rt); }
            cmd?.Release();
        }

        void OnPlayModeChanged(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                reader.ClearCache();
                ClearRecording();
                lastIngested = ProfilerDriver.lastFrameIndex; // ignore frames from earlier sessions
                live = true;
                if (recordEnabled) ProfilerDriver.enabled = true;
            }
        }

        // =====================================================================
        // Build / upload
        // =====================================================================

        void Rebuild()
        {
            ReleaseBuffers();
            graph = CallGraphBuilder.Build(assemblyNames, includeProperties, pruneIsolated, keepIsolatedMessages);
            reader.ClearCache();
            eventCount = 0;
            sweeping = false;
            ClearRecording();

            int n = Mathf.Max(1, graph.NodeCount);

            // seed: methods of the same class start near each other
            var rnd = new System.Random(1234);
            Vector3 RandInSphere()
            {
                Vector3 v;
                do v = new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 2 - 1);
                while (v.sqrMagnitude > 1f);
                return v;
            }
            float radius = Mathf.Pow(repulsion * n / Mathf.Max(gravity, 0.001f), 1f / 3f);
            var centers = new Dictionary<int, Vector3>();
            var groups = new Dictionary<int, List<int>>();
            var pos = new Vector4[n];
            for (int i = 0; i < graph.NodeCount; i++)
            {
                int t = graph.nodeGroup[i];
                if (!centers.TryGetValue(t, out var c)) centers[t] = c = RandInSphere() * radius;
                pos[i] = c + RandInSphere() * 1.5f;
                if (!groups.TryGetValue(t, out var list)) groups[t] = list = new List<int>();
                list.Add(i);
            }

            // light "same file" ring so files stay clustered inside their hull (layout only, not drawn)
            siblingPairs.Clear();
            foreach (var list in groups.Values)
            {
                if (list.Count < 2) continue;
                int links = list.Count == 2 ? 1 : list.Count;
                for (int k = 0; k < links; k++) siblingPairs.Add(new Int2 { x = list[k], y = list[(k + 1) % list.Count] });
            }

            posA = new ComputeBuffer(n, 16); posA.SetData(pos);
            posB = new ComputeBuffer(n, 16); posB.SetData(pos);
            vel = new ComputeBuffer(n, 16); vel.SetData(new Vector4[n]);
            nodeInfo = new ComputeBuffer(n, 16);
            nodeHeat = new ComputeBuffer(n, 4); nodeHeat.SetData(new uint[n]);
            nodeHits = new ComputeBuffer(n, 4); nodeHits.SetData(new uint[n]);
            nodeRange = new ComputeBuffer(n, 8);

            edgeCapacity = graph.EdgeCount + 4096;
            edges = new ComputeBuffer(edgeCapacity, 16);
            edgeHeat = new ComputeBuffer(edgeCapacity, 4); edgeHeat.SetData(new uint[edgeCapacity]);
            edgeHits = new ComputeBuffer(edgeCapacity, 4); edgeHits.SetData(new uint[edgeCapacity]);
            uploadedEdges = 0;
            runtimeEdges = 0;
            UploadEdges();
            UploadTopology();
            EnsureEvents(256);

            groupCount = Mathf.Max(1, graph.groupFiles.Count);
            nodeGroup = new ComputeBuffer(n, 4);
            nodeGroup.SetData(graph.NodeCount > 0 ? graph.nodeGroup.ToArray() : new int[1]);
            groupAccum = new ComputeBuffer(groupCount * 5, 4);
            groupAccum.SetData(new int[groupCount * 5]);
            var hues = new float[groupCount];
            for (int gi = 0; gi < graph.groupFiles.Count; gi++) hues[gi] = HueOf(graph.groupFiles[gi]);
            groupHue = new ComputeBuffer(groupCount, 4);
            groupHue.SetData(hues);
            nodeFlags = new ComputeBuffer(n, 4);
            nodeFlags.SetData(new uint[n]);
            nodeTime = new ComputeBuffer(n, 4);
            nodeTime.SetData(new float[n]);
            timeTarget = new float[n];
            timeShown = new float[n];

            alpha = 1f;
            hovered = -1;
            pins.Clear();
            focusKey = null;
            outAdj = null;
            groupMembers = null;
            cpuPos = null;
            target = Vector3.zero;
            dist = radius * 2.8f + 5f;
        }

        void UploadEdges()
        {
            int count = graph.EdgeCount;
            if (count > edgeCapacity) GrowEdges(count);
            if (count <= uploadedEdges) return;
            var arr = new Int4[count - uploadedEdges];
            for (int e = uploadedEdges; e < count; e++)
            {
                bool rtEdge = graph.edgeRuntime[e];
                if (rtEdge) runtimeEdges++;
                arr[e - uploadedEdges] = new Int4 { x = graph.edgeSrc[e], y = graph.edgeDst[e], z = rtEdge ? 1 : 0 };
            }
            edges.SetData(arr, 0, uploadedEdges, arr.Length);
            uploadedEdges = count;
        }

        void GrowEdges(int needed)
        {
            int newCap = needed * 2 + 4096;
            var heat = new uint[newCap];
            var hits = new uint[newCap];
            var oldHeat = new uint[edgeCapacity];
            var oldHits = new uint[edgeCapacity];
            edgeHeat.GetData(oldHeat);
            edgeHits.GetData(oldHits);
            System.Array.Copy(oldHeat, heat, edgeCapacity);
            System.Array.Copy(oldHits, hits, edgeCapacity);
            edges.Release(); edgeHeat.Release(); edgeHits.Release();
            edgeCapacity = newCap;
            edges = new ComputeBuffer(newCap, 16);
            edgeHeat = new ComputeBuffer(newCap, 4); edgeHeat.SetData(heat);
            edgeHits = new ComputeBuffer(newCap, 4); edgeHits.SetData(hits);
            uploadedEdges = 0;
            runtimeEdges = 0;
        }

        // adjacency (CSR) so each node can sum its own spring forces without atomics
        void UploadTopology()
        {
            int n = Mathf.Max(1, graph.NodeCount);
            var count = new int[n];
            var callDegree = new int[n];
            for (int e = 0; e < graph.EdgeCount; e++) { count[graph.edgeSrc[e]]++; count[graph.edgeDst[e]]++; }
            System.Array.Copy(count, callDegree, n);
            foreach (var p in siblingPairs) { count[p.x]++; count[p.y]++; }

            var range = new Int2[n];
            int total = 0;
            for (int i = 0; i < n; i++) { range[i] = new Int2 { x = total, y = 0 }; total += count[i]; }
            var list = new Int4[Mathf.Max(1, total)];
            void Add(int a, int b, int flags, int edge) { var r = range[a]; list[r.x + r.y] = new Int4 { x = b, y = flags, z = edge }; r.y++; range[a] = r; }
            for (int e = 0; e < graph.EdgeCount; e++)
            {
                Add(graph.edgeSrc[e], graph.edgeDst[e], 1, e);
                Add(graph.edgeDst[e], graph.edgeSrc[e], 2, e);
            }
            foreach (var p in siblingPairs) { Add(p.x, p.y, 4, -1); Add(p.y, p.x, 4, -1); }

            nodeRange.SetData(range);
            adj?.Release();
            adj = new ComputeBuffer(list.Length, 16);
            adj.SetData(list);

            isolatedCount = 0;
            for (int i = 0; i < graph.NodeCount; i++) if (callDegree[i] == 0) isolatedCount++;

            var info = new Vector4[n];
            for (int i = 0; i < graph.NodeCount; i++)
            {
                // size: lines of code (sqrt so a 200 line method isn't 200x a one-liner)
                float size = sizeByLines
                    ? Mathf.Min(0.55f + 0.45f * Mathf.Sqrt(graph.nodeLines[i] / 8f), 4f)
                    : 0.7f + 0.3f * Mathf.Log(1 + callDegree[i]);
                info[i] = new Vector4(HueOf(graph.nodeTypes[i]), graph.nodeIsEntry[i] ? 1 : 0, size, 0);
            }
            nodeInfo.SetData(info);
        }

        void EnsureEvents(int needed)
        {
            if (events != null && eventCapacity >= needed) return;
            events?.Release();
            eventCapacity = Mathf.Max(256, Mathf.NextPowerOfTwo(needed));
            events = new ComputeBuffer(eventCapacity, Marshal.SizeOf<GpuEvent>());
        }

        void ReleaseBuffers()
        {
            foreach (var b in new[] { posA, posB, vel, nodeInfo, nodeRange, adj, edges, edgeHeat, edgeHits, nodeHeat, nodeHits, events, nodeGroup, groupAccum, groupHue, nodeFlags, nodeTime, edgeRan })
                b?.Release();
            posA = posB = vel = nodeInfo = nodeRange = adj = edges = edgeHeat = edgeHits = nodeHeat = nodeHits = events = null;
            nodeGroup = groupAccum = groupHue = nodeFlags = nodeTime = edgeRan = null;
            hullGroups?.Release();
            hullGroups = null;
            hullCount = 0;
            focusKey = null;
            readbackPending = false;
            eventCapacity = 0;
        }

        void ClearActivity()
        {
            if (nodeHeat == null) return;
            int n = Mathf.Max(1, graph.NodeCount);
            nodeHeat.SetData(new uint[n]);
            nodeHits.SetData(new uint[n]);
            edgeHeat.SetData(new uint[edgeCapacity]);
            edgeHits.SetData(new uint[edgeCapacity]);
        }

        static float HueOf(string s)
        {
            uint h = 2166136261;
            foreach (char c in s) { h ^= c; h *= 16777619; }
            return (h % 10007) / 10007f;
        }

        // =====================================================================
        // Recording / playback
        // =====================================================================

        bool Recording => EditorApplication.isPlaying && recordEnabled && ProfilerDriver.enabled;

        void ClearRecording()
        {
            rec.Clear();
            recBytes = 0;
            recMaxMs = 20f;
            recVersion++;
            viewIndex = -1;
            playingBack = false;
            sweeping = false;
            eventCount = 0;
            hotFor = null;
            hotList.Clear();
            if (timeTarget != null) System.Array.Clear(timeTarget, 0, timeTarget.Length);
        }

        void Append(FrameRecord r)
        {
            rec.Add(r);
            recBytes += r.Bytes;
            recMaxMs = Mathf.Max(recMaxMs, Mathf.Min(r.frameMs, 100f));
            while (rec.Count > Mathf.Max(10, maxRecordFrames))
            {
                recBytes -= rec[0].Bytes;
                rec.RemoveAt(0);
                if (!live && viewIndex > 0) viewIndex--;
            }
            recVersion++;
        }

        // pull every new profiler frame into our own recording
        void Ingest()
        {
            if (!Recording) return;
            int last = ProfilerDriver.lastFrameIndex;
            if (last < 0) return;
            if (last < lastIngested) lastIngested = -1; // profiler was cleared
            if (last <= lastIngested) return;

            int from = Mathf.Max(lastIngested + 1, ProfilerDriver.firstFrameIndex, last - 30);
            bool added = false;
            int fresh = 0;
            for (int f = from; f <= last; f++)
            {
                if (!reader.Read(f, graph, out var r, out bool a)) continue;
                added |= a;
                Append(r);
                fresh++;
            }
            lastIngested = last;
            if (added) { UploadEdges(); UploadTopology(); alpha = Mathf.Max(alpha, 0.3f); }
            if (fresh == 0 || !live) return;

            if (EditorApplication.isPaused) { ShowFrame(rec.Count - 1, true); return; } // stepped: replay the chain slowly

            // running: show the newest frame's timings, flash every new frame's calls at once
            ShowFrame(rec.Count - 1, false);
            frameEvents.Clear();
            for (int k = rec.Count - fresh; k < rec.Count; k++)
                foreach (var e in rec[k].events) { var x = e; x.t = 0.5f; frameEvents.Add(x); }
            UploadEvents();
            Fire(0f, 1f);
        }

        void UploadEvents()
        {
            EnsureEvents(frameEvents.Count);
            if (frameEvents.Count > 0) events.SetData(frameEvents);
            eventCount = frameEvents.Count;
        }

        // put a recorded frame on the GPU (events for the sweep, timings for the rings)
        void ShowFrame(int index, bool sweep)
        {
            if (rec.Count == 0) { viewIndex = -1; return; }
            viewIndex = Mathf.Clamp(index, 0, rec.Count - 1);
            var r = rec[viewIndex];

            frameEvents.Clear();
            int c = r.events.Length;
            float first = c > 0 ? r.events[0].t : 0, span = c > 0 ? Mathf.Max(r.events[c - 1].t - first, 1e-6f) : 1;
            for (int k = 0; k < c; k++)
            {
                var e = r.events[k];
                e.t = orderTime ? (k + 1f) / (c + 1f) : 0.02f + 0.96f * (e.t - first) / span;
                frameEvents.Add(e);
            }
            UploadEvents();

            if (timeTarget != null)
            {
                System.Array.Clear(timeTarget, 0, timeTarget.Length);
                foreach (var t in r.times) if (t.node < timeTarget.Length) timeTarget[t.node] = t.totalMs;
                timeDirty = true;
            }

            playhead = 0f;
            sweeping = sweep;
            hold = false;
            frameShownAt = EditorApplication.timeSinceStartup;
        }

        void GoTo(int index)
        {
            if (rec.Count == 0) return;
            live = false;
            playingBack = false;
            ShowFrame(index, true);
        }

        // step through the recording; stepping past the newest frame advances the game itself
        void StepView(int dir)
        {
            int i = viewIndex < 0 ? rec.Count - 1 : viewIndex + dir;
            if (dir > 0 && i >= rec.Count && EditorApplication.isPlaying)
            {
                live = true;
                playingBack = false;
                EditorApplication.isPaused = true;
                EditorApplication.Step();
                return;
            }
            GoTo(i);
        }

        void TogglePlayback()
        {
            if (rec.Count == 0) return;
            if (playingBack) { playingBack = false; return; }
            live = false;
            playingBack = true;
            ShowFrame(viewIndex < 0 || viewIndex >= rec.Count - 1 ? 0 : viewIndex, true);
        }

        void GoLive()
        {
            live = true;
            playingBack = false;
            if (rec.Count > 0) ShowFrame(rec.Count - 1, !EditorApplication.isPlaying || EditorApplication.isPaused);
        }

        void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Clamp((float)(now - lastTime), 0f, 0.1f);
            lastTime = now;
            if (graph == null || posA == null || sim == null) return;

            Ingest();

            int n = graph.NodeCount;
            int groupsMax = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(n, graph.EdgeCount) / 256f));

            // decay
            sim.SetInt("_NodeCount", n);
            sim.SetInt("_EdgeCount", graph.EdgeCount);
            sim.SetFloat("_DecayMul", Mathf.Exp(-decayRate * dt));
            sim.SetBuffer(kDecay, "_NodeHeat", nodeHeat);
            sim.SetBuffer(kDecay, "_EdgeHeat", edgeHeat);
            sim.Dispatch(kDecay, groupsMax, 1, 1);

            // sweep the playhead through the frame's events
            if (sweeping && !hold)
            {
                float prev = playhead;
                playhead += dt / Mathf.Max(0.016f, sweepSeconds);
                Fire(prev, Mathf.Min(playhead, 1f));
                if (playingBack)
                {
                    if (playhead >= 1f)
                    {
                        if (viewIndex < rec.Count - 1) ShowFrame(viewIndex + 1, true);
                        else { playingBack = false; sweeping = false; }
                    }
                }
                else if (playhead >= 1.35f)
                {
                    if (loopSweep) playhead = 0f;
                    else sweeping = false;
                }
            }

            // time rings: ease while the game runs live (less flicker), snap when stepping
            if (timeShown != null && timeDirty)
            {
                bool smooth = live && EditorApplication.isPlaying && !EditorApplication.isPaused;
                float k = smooth ? 1f - Mathf.Exp(-8f * dt) : 1f;
                bool moving = false;
                for (int i = 0; i < timeShown.Length; i++)
                {
                    float d = timeTarget[i] - timeShown[i];
                    if (d == 0f) continue;
                    if (Mathf.Abs(d) < 1e-4f) timeShown[i] = timeTarget[i];
                    else { timeShown[i] += d * k; moving = true; }
                }
                nodeTime.SetData(timeShown);
                timeDirty = moving;
            }

            // cool down: energy decays toward minEnergy over ~settleSeconds, then the layout freezes
            alpha = minEnergy + (alpha - minEnergy) * Mathf.Exp(-3f * dt / Mathf.Max(0.1f, settleSeconds));
            bool frozen = alpha < 0.002f;

            // layout
            if (n > 0 && !frozen)
            {
                sim.SetFloat("_Alpha", alpha);
                sim.SetFloat("_Condense", condense);
                sim.SetBuffer(kSim, "_NodeGroup", nodeGroup);
                sim.SetBuffer(kSim, "_GroupAccum", groupAccum); // file centroids from the previous tick
                sim.SetFloat("_Repulsion", repulsion);
                sim.SetFloat("_SpringK", springK);
                sim.SetFloat("_SpringLength", springLength);
                sim.SetFloat("_SiblingK", siblingK);
                sim.SetFloat("_Flow", flow);
                sim.SetVector("_FlowDir", new Vector4(0, -1, 0, 0));
                sim.SetFloat("_Gravity", gravity);
                sim.SetFloat("_Damping", damping);
                sim.SetFloat("_Dt", 0.02f);
                sim.SetFloat("_MaxSpeed", 50f);
                sim.SetFloat("_Flatten", flatten);
                sim.SetFloat("_Learn", learn);
                sim.SetBuffer(kSim, "_NodeRange", nodeRange);
                sim.SetBuffer(kSim, "_Adj", adj);
                sim.SetBuffer(kSim, "_Vel", vel);
                sim.SetBuffer(kSim, "_EdgeHits", edgeHits);
                int groups = Mathf.CeilToInt(n / 256f);
                for (int s = 0; s < substeps; s++)
                {
                    sim.SetBuffer(kSim, "_PosIn", posA);
                    sim.SetBuffer(kSim, "_PosOut", posB);
                    sim.Dispatch(kSim, groups, 1, 1);
                    (posA, posB) = (posB, posA);
                }
            }

            // file hulls: centroid + radius per file, all on the GPU
            if (n > 0 && ((showHulls && AnyFocus) || condense > 0f))
            {
                sim.SetInt("_GroupCount", groupCount);
                sim.SetBuffer(kClearGroups, "_GroupAccum", groupAccum);
                sim.Dispatch(kClearGroups, Mathf.CeilToInt(groupCount * 5 / 256f), 1, 1);
                foreach (int k in new[] { kAccumGroups, kRadiusGroups })
                {
                    sim.SetBuffer(k, "_PosIn", posA);
                    sim.SetBuffer(k, "_NodeGroup", nodeGroup);
                    sim.SetBuffer(k, "_GroupAccum", groupAccum);
                    sim.Dispatch(k, Mathf.CeilToInt(n / 256f), 1, 1);
                }
            }

            // positions back to the CPU (async) for hover picking + labels
            if (readbackPending)
            {
                readback.Update();
                if (readback.done)
                {
                    readbackPending = false;
                    if (!readback.hasError)
                    {
                        var data = readback.GetData<Vector4>();
                        if (cpuPos == null || cpuPos.Length != data.Length) cpuPos = new Vector4[data.Length];
                        data.CopyTo(cpuPos);
                    }
                }
            }
            else if (n > 0 && (!frozen || cpuPos == null))
            {
                readback = AsyncGPUReadback.Request(posA);
                readbackPending = true;
            }

            if (viewRect.width > 1 && viewRect.height > 1) RenderGraph(viewRect);
            Repaint();
        }

        void Fire(float t0, float t1, bool learnFromIt = true)
        {
            if (eventCount == 0 || t1 <= t0) return;
            sim.SetInt("_CountHits", learnFromIt ? 1 : 0);
            sim.SetInt("_EventCount", eventCount);
            sim.SetFloat("_T0", t0);
            sim.SetFloat("_T1", t1);
            sim.SetFloat("_Tug", learn * 0.5f);
            sim.SetFloat("_SpringLength", springLength);
            sim.SetBuffer(kFire, "_Events", events);
            sim.SetBuffer(kFire, "_NodeHeat", nodeHeat);
            sim.SetBuffer(kFire, "_EdgeHeat", edgeHeat);
            sim.SetBuffer(kFire, "_NodeHits", nodeHits);
            sim.SetBuffer(kFire, "_EdgeHits", edgeHits);
            sim.SetBuffer(kFire, "_Edges", edges);
            sim.SetBuffer(kFire, "_PosIn", posA);
            sim.SetBuffer(kFire, "_Vel", vel);
            sim.Dispatch(kFire, Mathf.CeilToInt(eventCount / 64f), 1, 1);
        }

        // =====================================================================
        // GUI
        // =====================================================================

        void OnGUI()
        {
            if (sim == null || mat == null)
            {
                EditorGUILayout.HelpBox("Missing LivingCallGraphSim.compute or LivingCallGraphRender.shader.", MessageType.Error);
                return;
            }

            DrawToolbar();
            DrawTimeline();
            if (showSettings) DrawSettings();

            Rect view = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            UpdateHotList();
            hotRect = hotList.Count > 0 ? new Rect(view.x + 6, view.yMax - 22 - hotList.Count * 16, 330, 18 + hotList.Count * 16) : Rect.zero;
            Rect hud = HudRect(view);
            hudBarRect = new Rect(hud.x + 12, hud.y + 52, hud.width - 24, 16);
            HandleHudInput(viewIndex >= 0 ? hudBarRect : Rect.zero);
            HandleInput(view);
            if (Event.current.type == EventType.Repaint)
            {
                viewRect = view; // rendered in Tick, outside GUI render state
                if (rt != null) GUI.DrawTexture(view, rt, ScaleMode.StretchToFill, false);
                DrawFireLabels();
                DrawFocusOverlay();
                DrawLegend(view);
                DrawEmptyHint(view);
                DrawHud(hud);
            }
            DrawHotList();

            EditorGUILayout.LabelField(StatusText(), EditorStyles.miniLabel);
        }

        void DrawToolbar()
        {
            var tb = EditorStyles.toolbarButton;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                bool newRec = GUILayout.Toggle(recordEnabled && ProfilerDriver.enabled,
                    new GUIContent(recordEnabled && ProfilerDriver.enabled ? "● Recording" : "○ Record", "Record every frame while playing (turns on the Profiler, which is the data source)"), tb, GUILayout.Width(80));
                if (newRec != (recordEnabled && ProfilerDriver.enabled)) { recordEnabled = newRec; ProfilerDriver.enabled = newRec; }

                bool deep = ProfilerDriver.deepProfiling;
                bool newDeep = GUILayout.Toggle(deep, new GUIContent("Deep Profile", "Needed to see every call, not just Unity messages (Update etc). Takes effect next time you enter Play mode. Slows the game a lot."), tb);
                if (newDeep != deep) ProfilerDriver.deepProfiling = newDeep;

                GUILayout.Space(10);
                bool playing = EditorApplication.isPlaying;
                if (GUILayout.Button(new GUIContent(playing ? "■ Stop" : "▶ Play", "Enter / exit Play mode"), tb, GUILayout.Width(56)))
                    EditorApplication.isPlaying = !playing;
                using (new EditorGUI.DisabledScope(!playing))
                {
                    bool paused = EditorApplication.isPaused;
                    bool newPaused = GUILayout.Toggle(paused, new GUIContent("❚❚ Pause", "Pause the game"), tb);
                    if (newPaused != paused) { EditorApplication.isPaused = newPaused; if (!newPaused) GoLive(); }
                    if (GUILayout.Button(new GUIContent("Step ▸|", "Advance the game one frame and replay its calls (→ on the newest frame does the same)"), tb))
                    {
                        live = true;
                        playingBack = false;
                        EditorApplication.isPaused = true;
                        EditorApplication.Step();
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.Label(new GUIContent("Condense", "Pull methods into tight per-file clumps"), EditorStyles.miniLabel);
                float newCondense = GUILayout.HorizontalSlider(condense, 0f, 3f, GUILayout.Width(70));
                if (!Mathf.Approximately(newCondense, condense)) { condense = newCondense; alpha = Mathf.Max(alpha, 0.5f); }
                GUILayout.Space(6);
                using (new EditorGUI.DisabledScope(pins.Count == 0))
                    if (GUILayout.Button(new GUIContent(pins.Count > 0 ? $"Clear Pins ({pins.Count})" : "Clear Pins", "Unpin everything (Esc)"), tb)) pins.Clear();
                if (GUILayout.Button(new GUIContent("Reheat", "Give the layout energy again so it re-settles"), tb)) alpha = 1f;
                if (GUILayout.Button(new GUIContent("Forget", "Forget which calls have fired: resets brightness and the learned structure"), tb)) { ClearActivity(); alpha = 1f; }
                if (GUILayout.Button(new GUIContent("Frame", "Fit view (F)"), tb)) FrameAll();
                if (GUILayout.Button(new GUIContent("Rebuild", "Re-read the code (after big changes)"), tb)) Rebuild();
                showSettings = GUILayout.Toggle(showSettings, "Settings", tb);
            }
        }

        void DrawTimeline()
        {
            var tb = EditorStyles.toolbarButton;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                using (new EditorGUI.DisabledScope(rec.Count == 0))
                {
                    if (GUILayout.Button(new GUIContent("|◀", "First recorded frame (Home)"), tb, GUILayout.Width(26))) GoTo(0);
                    if (GUILayout.Button(new GUIContent("◀", "Previous frame (←)"), tb, GUILayout.Width(24))) StepView(-1);
                    if (GUILayout.Button(new GUIContent(playingBack ? "❚❚" : "▶", "Play the recording back in slow motion (Space)"), tb, GUILayout.Width(26))) TogglePlayback();
                }
                using (new EditorGUI.DisabledScope(rec.Count == 0 && !EditorApplication.isPlaying))
                    if (GUILayout.Button(new GUIContent("▶", "Next frame (→). On the newest frame this steps the game."), tb, GUILayout.Width(24))) StepView(1);
                using (new EditorGUI.DisabledScope(rec.Count == 0))
                {
                    if (GUILayout.Button(new GUIContent("◂ call", "Previous single call inside this frame (,)"), tb, GUILayout.Width(44))) StepCall(-1);
                    if (GUILayout.Button(new GUIContent("call ▸", "Next single call inside this frame (.)"), tb, GUILayout.Width(44))) StepCall(1);
                }
                bool newLive = GUILayout.Toggle(live, new GUIContent(live ? "● Live" : "○ Live", "Follow the newest frame (End)"), tb, GUILayout.Width(52));
                if (newLive != live) { if (newLive) GoLive(); else live = false; }

                GUILayout.Space(8);
                string info;
                if (viewIndex >= 0 && viewIndex < rec.Count)
                {
                    var r = rec[viewIndex];
                    info = $"frame {viewIndex + 1} / {rec.Count}   ·   {Ms(r.frameMs)} total   ·   your code {Ms(r.codeMs)}   ·   {r.events.Length} calls";
                }
                else info = rec.Count > 0 ? $"{rec.Count} frames recorded" : "nothing recorded yet";
                GUILayout.Label(info, EditorStyles.miniLabel);

                GUILayout.FlexibleSpace();
                GUILayout.Label(new GUIContent("Speed", "How long one frame's calls take to play when stepping / replaying. Keys: - slower, = faster"), EditorStyles.miniLabel);
                if (GUILayout.Button(new GUIContent("−", "Slower (-)"), tb, GUILayout.Width(22))) ChangeSpeed(2f);
                float lg = GUILayout.HorizontalSlider(Mathf.Log10(sweepSeconds), Mathf.Log10(MinSweep), Mathf.Log10(MaxSweep), GUILayout.Width(90));
                sweepSeconds = Mathf.Pow(10f, lg);
                if (GUILayout.Button(new GUIContent("+", "Faster (=)"), tb, GUILayout.Width(22))) ChangeSpeed(0.5f);
                GUILayout.Label(SpeedText(), EditorStyles.miniLabel, GUILayout.Width(84));
                loopSweep = GUILayout.Toggle(loopSweep, new GUIContent("Loop", "Keep replaying the selected frame"), tb, GUILayout.Width(40));
                using (new EditorGUI.DisabledScope(rec.Count == 0))
                    if (GUILayout.Button(new GUIContent("Clear", "Throw away the recording"), tb, GUILayout.Width(44))) ClearRecording();
            }

            Rect strip = GUILayoutUtility.GetRect(10, 46, GUILayout.ExpandWidth(true));
            HandleTimelineInput(strip);
            if (Event.current.type == EventType.Repaint) { graphRect = strip; DrawFrameGraph(strip); }
        }

        void HandleTimelineInput(Rect r)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            int IndexAt(float x) => Mathf.Clamp((int)((x - r.x) / r.width * rec.Count), 0, Mathf.Max(0, rec.Count - 1));
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (r.Contains(e.mousePosition) && rec.Count > 0) { GUIUtility.hotControl = id; GoTo(IndexAt(e.mousePosition.x)); e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) { int i = IndexAt(e.mousePosition.x); if (i != viewIndex) GoTo(i); e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
                    break;
            }
        }

        // bar per frame: whole frame (dim), your code (orange), the focused method (cyan)
        void DrawFrameGraph(Rect r)
        {
            EditorGUI.DrawRect(r, new Color(0.07f, 0.07f, 0.09f));
            if (labelStyle == null) labelStyle = new GUIStyle(EditorStyles.miniLabel) { richText = false };
            int count = rec.Count;
            if (count == 0)
            {
                GUI.Label(r, Recording ? "  waiting for frames…" : "  timeline: every frame shows up here while recording in Play mode — click / drag to scrub", EditorStyles.centeredGreyMiniLabel);
                return;
            }
            UpdateSeries();
            float maxMs = recMaxMs * 1.1f;
            float H(float ms) => Mathf.Min(ms / maxMs, 1f) * (r.height - 2);

            foreach (float line in new[] { 16.67f, 33.3f })
                if (line < maxMs) EditorGUI.DrawRect(new Rect(r.x, r.yMax - H(line) - 1, r.width, 1), new Color(1, 1, 1, 0.08f));

            int cols = Mathf.Min(count, Mathf.Max(1, (int)r.width));
            float cw = r.width / cols;
            var frameCol = new Color(0.28f, 0.32f, 0.42f);
            var codeCol = new Color(1f, 0.6f, 0.2f);
            var focusCol = new Color(0.35f, 0.9f, 1f);
            for (int c = 0; c < cols; c++)
            {
                int a = c * count / cols, b = Mathf.Max(a + 1, (c + 1) * count / cols);
                float fm = 0, cm = 0, sm = 0;
                for (int k = a; k < b; k++)
                {
                    fm = Mathf.Max(fm, rec[k].frameMs);
                    cm = Mathf.Max(cm, rec[k].codeMs);
                    if (series != null && k < series.Length) sm = Mathf.Max(sm, series[k]);
                }
                float x = r.x + c * cw, w = Mathf.Max(1f, cw - (cw > 3 ? 1 : 0));
                EditorGUI.DrawRect(new Rect(x, r.yMax - H(fm), w, H(fm)), frameCol);
                EditorGUI.DrawRect(new Rect(x, r.yMax - H(cm), w, H(cm)), codeCol);
                if (sm > 0) EditorGUI.DrawRect(new Rect(x, r.yMax - Mathf.Max(2f, H(sm)), w, Mathf.Max(2f, H(sm))), focusCol);
            }

            if (viewIndex >= 0)
            {
                float x = r.x + (viewIndex + 0.5f) / count * r.width;
                var mk = new Color(1f, 0.95f, 0.4f);
                EditorGUI.DrawRect(new Rect(x - 1.5f, r.y, 3, r.height), mk);
                labelStyle.normal.textColor = mk;
                string num = "▼ " + (viewIndex + 1);
                float nw = labelStyle.CalcSize(new GUIContent(num)).x;
                GUI.Label(new Rect(Mathf.Clamp(x - nw * 0.5f, r.x, r.xMax - nw), r.y + 14, nw + 4, 14), num, labelStyle);
            }

            labelStyle.normal.textColor = new Color(1, 1, 1, 0.45f);
            string legend = "frame ms   ";
            GUI.Label(new Rect(r.x + 4, r.y + 1, 400, 14), legend, labelStyle);
            labelStyle.normal.textColor = codeCol;
            GUI.Label(new Rect(r.x + 4 + labelStyle.CalcSize(new GUIContent(legend)).x, r.y + 1, 200, 14), "your code", labelStyle);
            if (series != null && seriesNode >= 0)
            {
                labelStyle.normal.textColor = focusCol;
                GUI.Label(new Rect(r.x + 120, r.y + 1, 400, 14), ShortName(seriesNode), labelStyle);
            }
        }

        // the focused node's time in every recorded frame (for the timeline + panel)
        int FocusNode => hovered >= 0 ? hovered : pins.Count > 0 ? pins[pins.Count - 1] : -1;

        void UpdateSeries()
        {
            int node = FocusNode;
            if (node == seriesNode && seriesVersion == recVersion) return;
            seriesNode = node;
            seriesVersion = recVersion;
            seriesRan = 0; seriesAvg = 0; seriesMax = 0;
            if (node < 0) { series = null; return; }
            if (series == null || series.Length != rec.Count) series = new float[rec.Count];
            float sum = 0;
            for (int k = 0; k < rec.Count; k++)
            {
                series[k] = rec[k].TryGetTime(node, out var t) ? t.totalMs : 0f;
                if (series[k] > 0 || t.calls > 0) { seriesRan++; sum += series[k]; seriesMax = Mathf.Max(seriesMax, series[k]); }
            }
            seriesAvg = seriesRan > 0 ? sum / seriesRan : 0;
        }

        void DrawSettings()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Structure", EditorStyles.boldLabel);
                assemblyNames = EditorGUILayout.TextField(new GUIContent("Assemblies", "Comma separated, e.g. Assembly-CSharp, Assembly-CSharp-firstpass"), assemblyNames);
                includeProperties = EditorGUILayout.Toggle("Include get/set/add/remove", includeProperties);
                pruneIsolated = EditorGUILayout.Toggle("Hide unconnected methods", pruneIsolated);
                using (new EditorGUI.DisabledScope(!pruneIsolated))
                    keepIsolatedMessages = EditorGUILayout.Toggle(new GUIContent("  ...but keep Unity messages", "Keep Update/Start/etc. even with no static calls. Useful when they call things through events/delegates, which only show up at runtime"), keepIsolatedMessages);
                if (GUILayout.Button("Rebuild with these settings")) Rebuild();

                EditorGUILayout.LabelField("Brain", EditorStyles.boldLabel);
                learn = EditorGUILayout.Slider(new GUIContent("Learning", "Each time a call fires its two methods get pulled together, and often-used calls become stiffer, shorter springs. 0 = static layout"), learn, 0f, 1f);
                glow = EditorGUILayout.Slider(new GUIContent("Fire brightness", "How bright a call flashes when it runs"), glow, 0.2f, 8f);
                decayRate = EditorGUILayout.Slider(new GUIContent("Glow decay", "How fast a flash fades"), decayRate, 0.2f, 15f);
                bool newSize = EditorGUILayout.Toggle(new GUIContent("Size = lines of code", "Off = size by number of connections"), sizeByLines);
                if (newSize != sizeByLines) { sizeByLines = newSize; UploadTopology(); }
                maxRecordFrames = EditorGUILayout.IntSlider(new GUIContent("Max recorded frames", "Oldest frames are dropped past this"), maxRecordFrames, 60, 10000);

                EditorGUILayout.LabelField("Layout (GPU)", EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                repulsion = EditorGUILayout.Slider("Repulsion", repulsion, 0f, 10f);
                springK = EditorGUILayout.Slider("Call spring", springK, 0f, 6f);
                springLength = EditorGUILayout.Slider("Spring length", springLength, 0.1f, 10f);
                siblingK = EditorGUILayout.Slider("Same-file pull", siblingK, 0f, 2f);
                flow = EditorGUILayout.Slider(new GUIContent("Direction flow", "Pushes callees downward and callers upward"), flow, 0f, 2f);
                gravity = EditorGUILayout.Slider("Gravity", gravity, 0f, 1f);
                damping = EditorGUILayout.Slider("Damping", damping, 0.5f, 0.99f);
                flatten = EditorGUILayout.Slider(new GUIContent("Flatten to 2D", "1 = flat, left-drag pans instead of orbiting"), flatten, 0f, 1f);
                substeps = EditorGUILayout.IntSlider("Steps per tick", substeps, 1, 8);
                if (EditorGUI.EndChangeCheck()) alpha = Mathf.Max(alpha, 0.5f); // tweaking re-energizes the layout
                settleSeconds = EditorGUILayout.Slider(new GUIContent("Settle time", "Seconds for the layout to cool down and freeze"), settleSeconds, 0.5f, 60f);
                minEnergy = EditorGUILayout.Slider(new GUIContent("Keep alive energy", "1 = always fully heated, 0 = freeze completely once settled"), minEnergy, 0f, 1f);
                EditorGUILayout.LabelField("Energy", alpha.ToString("0.000"));

                EditorGUILayout.LabelField("Files", EditorStyles.boldLabel);
                showHulls = EditorGUILayout.Toggle("Show file hulls", showHulls);
                EditorGUI.BeginChangeCheck();
                condense = EditorGUILayout.Slider(new GUIContent("Condense files", "Pull every method toward its file's centre so files form tight clumps"), condense, 0f, 3f);
                if (EditorGUI.EndChangeCheck()) alpha = Mathf.Max(alpha, 0.5f);
                EditorGUI.BeginChangeCheck();
                reachDepth = EditorGUILayout.IntSlider(new GUIContent("Hover reach depth", "How many calls deep the hover highlight follows"), reachDepth, 1, 64);
                if (EditorGUI.EndChangeCheck()) focusKey = null;
                hullAlpha = EditorGUILayout.Slider("Hull brightness", hullAlpha, 0f, 2f);

                EditorGUILayout.LabelField("Look", EditorStyles.boldLabel);
                nodeSize = EditorGUILayout.Slider("Node size", nodeSize, 0.05f, 2f);
                edgeWidth = EditorGUILayout.Slider("Edge width", edgeWidth, 0.005f, 0.5f);
                ghost = EditorGUILayout.Slider(new GUIContent("Ghost brightness", "How visible never-run structure is"), ghost, 0f, 1f);
                frameDim = EditorGUILayout.Slider(new GUIContent("Outside-frame brightness", "When a single frame is shown, how visible everything that did NOT run in it stays"), frameDim, 0f, 1f);
                bool newOrder = EditorGUILayout.Toggle(new GUIContent("Even spacing (call order)", "Off = real timing inside the frame"), orderTime);
                if (newOrder != orderTime) { orderTime = newOrder; if (viewIndex >= 0) ShowFrame(viewIndex, true); }
            }
        }

        string StatusText()
        {
            if (graph == null) return "";
            string s = $"{graph.NodeCount} methods · {graph.EdgeCount} calls ({runtimeEdges} found at runtime)";
            if (isolatedCount > 0) s += $" · {isolatedCount} unconnected";
            if (rec.Count > 0) s += $" · recorded {rec.Count} frames ({recBytes / (1024f * 1024f):0.0} MB)";
            if (!ProfilerDriver.enabled) s += " · not recording";
            else if (!ProfilerDriver.deepProfiling) s += " · deep profile off (only Unity messages like Update show up)";
            return s;
        }

        static string Ms(float ms)
        {
            if (ms >= 1f) return ms.ToString("0.0") + " ms";
            if (ms >= 0.01f) return ms.ToString("0.00") + " ms";
            return (ms * 1000f).ToString("0") + " µs";
        }

        // ---- slowest methods in the shown frame (by self time), click to pin ----
        void UpdateHotList()
        {
            FrameRecord r = viewIndex >= 0 && viewIndex < rec.Count ? rec[viewIndex] : null;
            if (r == hotFor) return;
            hotFor = r;
            hotList.Clear();
            if (r == null) return;
            hotList.AddRange(r.times);
            hotList.Sort((a, b) => b.selfMs.CompareTo(a.selfMs));
            if (hotList.Count > 8) hotList.RemoveRange(8, hotList.Count - 8);
            hotList.RemoveAll(t => t.selfMs <= 0f);
        }

        GUIStyle hotStyle;

        void DrawHotList()
        {
            if (hotList.Count == 0 || hotRect.height <= 0) return;
            if (hotStyle == null)
            {
                hotStyle = new GUIStyle(EditorStyles.miniLabel) { richText = true, padding = new RectOffset(6, 4, 1, 1) };
                hotStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
                hotStyle.hover.textColor = Color.white;
            }
            if (Event.current.type == EventType.Repaint)
                EditorGUI.DrawRect(hotRect, new Color(0.05f, 0.05f, 0.07f, 0.85f));
            GUI.Label(new Rect(hotRect.x + 6, hotRect.y + 2, hotRect.width, 16), "<b>Slowest this frame</b>  <color=#888>(own time · click to pin)</color>", hotStyle);
            float total = Mathf.Max(hotList[0].selfMs, 1e-6f);
            for (int i = 0; i < hotList.Count; i++)
            {
                var t = hotList[i];
                var row = new Rect(hotRect.x, hotRect.y + 18 + i * 16, hotRect.width, 16);
                if (Event.current.type == EventType.Repaint)
                    EditorGUI.DrawRect(new Rect(row.x + 2, row.y + 2, (row.width - 4) * t.selfMs / total, row.height - 4), new Color(1f, 0.35f, 0.15f, 0.25f));
                string pin = pins.Contains(t.node) ? "● " : "";
                string text = $"<color=#FFB070>{Ms(t.selfMs),9}</color>  {pin}{ShortName(t.node)}  <color=#888>{LinesText(t.node)}{(t.calls > 1 ? $" · ×{t.calls}" : "")}</color>";
                if (GUI.Button(row, text, hotStyle)) TogglePin(t.node);
            }
        }

        string LinesText(int node) => (graph.nodeLinesExact[node] ? "" : "~") + graph.nodeLines[node] + " lines";

        void DrawLegend(Rect view)
        {
            if (labelStyle == null) labelStyle = new GUIStyle(EditorStyles.miniLabel) { richText = false };
            const string text = "size = lines of code   ·   ring = time this frame   ·   brightness = how often it fires\n" +
                                "click = pin   ·   double-click = open code   ·   ← → frames   ·   , . single calls   ·   − = speed   ·   space = play/pause   ·   F = frame all";
            var content = new GUIContent(text);
            labelStyle.alignment = TextAnchor.LowerRight;
            labelStyle.normal.textColor = new Color(1, 1, 1, 0.35f);
            GUI.Label(new Rect(view.x, view.yMax - 34, view.width - 8, 32), content, labelStyle);
            labelStyle.alignment = TextAnchor.UpperLeft;
        }

        void DrawEmptyHint(Rect view)
        {
            if (rec.Count > 0 || focusNodes.Count > 0) return;
            string msg;
            if (!EditorApplication.isPlaying) msg = recordEnabled ? "Press ▶ Play to start recording.\nTurn on Deep Profile first to see every call, not just Update & friends." : "Turn on ● Record, then press ▶ Play.";
            else if (!ProfilerDriver.enabled) msg = "Turn on ● Record to capture frames.";
            else msg = "Waiting for frames…";
            var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 13, wordWrap = true };
            style.normal.textColor = new Color(1, 1, 1, 0.55f);
            GUI.Label(new Rect(view.x, view.y + view.height * 0.5f - 30, view.width, 60), msg, style);
        }

        void OpenNode(int node)
        {
            if (node < 0) return;
            string path = graph.groupFiles[graph.nodeGroup[node]];
            if (!path.EndsWith(".cs")) return;
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            if (script != null) AssetDatabase.OpenAsset(script, graph.nodeLine[node] > 0 ? graph.nodeLine[node] : -1);
        }

        void HandleInput(Rect r)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            bool overHot = hotRect.Contains(e.mousePosition);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseMove:
                    if (r.Contains(e.mousePosition)) hovered = overHot ? -1 : Pick(e.mousePosition);
                    break;
                case EventType.MouseDown:
                    if (r.Contains(e.mousePosition) && !overHot)
                    {
                        GUIUtility.hotControl = id;
                        mouseDownPos = e.mousePosition;
                        if (e.button == 0 && e.clickCount == 2)
                        {
                            int hit = Pick(e.mousePosition);
                            if (hit >= 0) { OpenNode(hit); if (!pins.Contains(hit)) pins.Add(hit); suppressClick = true; }
                        }
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id)
                    {
                        GUIUtility.hotControl = 0;
                        // a click (not a drag) toggles the pin on the node under the cursor
                        if (e.button == 0 && !suppressClick && (e.mousePosition - mouseDownPos).sqrMagnitude < 16f) TogglePin(Pick(e.mousePosition));
                        suppressClick = false;
                        e.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id)
                    {
                        if (e.button == 0 && flatten < 0.99f)
                        {
                            yaw += e.delta.x * 0.3f;
                            pitch = Mathf.Clamp(pitch + e.delta.y * 0.3f, -89f, 89f);
                        }
                        else
                        {
                            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
                            float k = dist * 0.0015f;
                            target += rot * new Vector3(-e.delta.x * k, e.delta.y * k, 0);
                        }
                        e.Use();
                    }
                    break;
                case EventType.ScrollWheel:
                    if (r.Contains(e.mousePosition))
                    {
                        dist = Mathf.Clamp(dist * (1f + e.delta.y * 0.04f), 0.5f, 5000f);
                        e.Use();
                    }
                    break;
                case EventType.KeyDown:
                    switch (e.keyCode)
                    {
                        case KeyCode.F: FrameAll(); e.Use(); break;
                        case KeyCode.Escape: pins.Clear(); e.Use(); break;
                        case KeyCode.LeftArrow: StepView(-1); e.Use(); break;
                        case KeyCode.RightArrow: StepView(1); e.Use(); break;
                        case KeyCode.Space: if (hold) { hold = false; sweeping = true; } else TogglePlayback(); e.Use(); break;
                        case KeyCode.Comma: StepCall(-1); e.Use(); break;
                        case KeyCode.Period: StepCall(1); e.Use(); break;
                        case KeyCode.Minus: case KeyCode.KeypadMinus: ChangeSpeed(2f); e.Use(); break;
                        case KeyCode.Equals: case KeyCode.Plus: case KeyCode.KeypadPlus: ChangeSpeed(0.5f); e.Use(); break;
                        case KeyCode.Home: GoTo(0); e.Use(); break;
                        case KeyCode.End: GoLive(); e.Use(); break;
                    }
                    break;
            }
        }

        void FrameAll()
        {
            if (posA == null || graph.NodeCount == 0) return;
            var p = new Vector4[graph.NodeCount];
            posA.GetData(p);
            var b = new Bounds(p[0], Vector3.zero);
            foreach (var v in p) b.Encapsulate(v);
            target = b.center;
            dist = b.extents.magnitude * 2.2f + 2f;
            if (flatten >= 0.99f) { yaw = 0; pitch = 0; }
        }

        void RenderGraph(Rect r)
        {
            if (posA == null) return;
            float ppp = EditorGUIUtility.pixelsPerPoint;
            int w = Mathf.Max(1, (int)(r.width * ppp)), h = Mathf.Max(1, (int)(r.height * ppp));
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { rt.Release(); DestroyImmediate(rt); }
                rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf) { hideFlags = HideFlags.HideAndDontSave };
                rt.Create();
            }

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 camPos = target - rot * Vector3.forward * dist;
            viewM = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(camPos, rot, Vector3.one).inverse;
            cpuProjM = Matrix4x4.Perspective(50f, (float)w / h, 0.05f, 20000f);
            Matrix4x4 projM = GL.GetGPUProjectionMatrix(cpuProjM, true);

            UpdateFocus();
            mat.SetInt("_Hover", focusNodes.Count > 0 ? 0 : -1); // >= 0 means "something is focused"
            mat.SetFloat("_HullAlpha", hullAlpha);
            mat.SetBuffer("_NodeFlags", nodeFlags);
            mat.SetBuffer("_HullGroups", hullGroups);
            mat.SetBuffer("_GroupAccum", groupAccum);
            mat.SetBuffer("_GroupHue", groupHue);

            mat.SetMatrix("_View", viewM);
            mat.SetMatrix("_Proj", projM);
            mat.SetFloat("_NodeSize", nodeSize);
            mat.SetFloat("_EdgeWidth", edgeWidth);
            mat.SetFloat("_Ghost", ghost);
            mat.SetInt("_FrameOnly", frameAdjFor != null ? 1 : 0);
            mat.SetFloat("_FrameDim", frameDim);
            mat.SetBuffer("_EdgeRan", edgeRan);
            mat.SetFloat("_Glow", glow);
            mat.SetFloat("_PixelScale", 2f / (cpuProjM.m11 * h)); // world size of one pixel at depth 1
            mat.SetBuffer("_NodeTime", nodeTime);
            mat.SetBuffer("_Pos", posA);
            mat.SetBuffer("_NodeInfo", nodeInfo);
            mat.SetBuffer("_NodeHeat", nodeHeat);
            mat.SetBuffer("_NodeHits", nodeHits);
            mat.SetBuffer("_Edges", edges);
            mat.SetBuffer("_EdgeHeat", edgeHeat);
            mat.SetBuffer("_EdgeHits", edgeHits);

            cmd.Clear();
            cmd.SetRenderTarget(rt);
            cmd.ClearRenderTarget(false, true, new Color(0.015f, 0.015f, 0.025f, 1f));
            if (showHulls && hullCount > 0) cmd.DrawProcedural(Matrix4x4.identity, mat, 2, MeshTopology.Triangles, 6, hullCount);
            if (graph.EdgeCount > 0) cmd.DrawProcedural(Matrix4x4.identity, mat, 1, MeshTopology.Triangles, 6, graph.EdgeCount);
            if (graph.NodeCount > 0) cmd.DrawProcedural(Matrix4x4.identity, mat, 0, MeshTopology.Triangles, 6, graph.NodeCount);
            Graphics.ExecuteCommandBuffer(cmd);
        }

        // =====================================================================
        // Hover / focus
        // =====================================================================

        // focus = every pinned node + the hovered one; all of them are shown fully at once
        class FocusInfo
        {
            // frameMode: callers = the real path that led here this frame, callees = everything it set off this frame
            // otherwise: direct static callers / callees
            public readonly List<int> callers = new List<int>(), callees = new List<int>(), sameFile = new List<int>();
            public readonly List<int> staticCallers = new List<int>(), staticCallees = new List<int>();
            public bool frameMode;
            public int down, up;
        }

        // the calls that actually happened in the frame on screen
        List<int>[] frameOut, frameIn;
        bool[] frameRan;
        FrameRecord frameAdjFor;
        int frameAdjStamp;
        uint[] edgeRanCpu;

        FrameRecord ShownFrame => (sweeping || hold || !live || !EditorApplication.isPlaying || EditorApplication.isPaused) && viewIndex >= 0 && viewIndex < rec.Count ? rec[viewIndex] : null;

        void UpdateFrameAdjacency()
        {
            var r = ShownFrame;
            if (r == frameAdjFor && frameOut != null && frameOut.Length == graph.NodeCount && edgeRan != null && edgeRan.count == Mathf.Max(1, edgeCapacity)) return;
            frameAdjFor = r;
            frameAdjStamp++;
            int n = Mathf.Max(1, graph.NodeCount);
            if (frameOut == null || frameOut.Length != n)
            {
                frameOut = new List<int>[n]; frameIn = new List<int>[n]; frameRan = new bool[n];
                for (int i = 0; i < n; i++) { frameOut[i] = new List<int>(); frameIn[i] = new List<int>(); }
            }
            else
            {
                for (int i = 0; i < n; i++) { frameOut[i].Clear(); frameIn[i].Clear(); }
                System.Array.Clear(frameRan, 0, n);
            }
            int ec = Mathf.Max(1, edgeCapacity);
            if (edgeRanCpu == null || edgeRanCpu.Length != ec) edgeRanCpu = new uint[ec];
            else System.Array.Clear(edgeRanCpu, 0, ec);
            if (r != null)
                foreach (var e in r.events)
                {
                    if (e.node < n) frameRan[e.node] = true;
                    if (e.edge >= 0 && e.edge < ec) edgeRanCpu[e.edge] = 1;
                }
            if (edgeRan == null || edgeRan.count != ec) { edgeRan?.Release(); edgeRan = new ComputeBuffer(ec, 4); }
            edgeRan.SetData(edgeRanCpu);
            if (r == null) return;
            foreach (var e in r.events)
            {
                if (e.edge < 0) continue;
                int a = graph.edgeSrc[e.edge], b = graph.edgeDst[e.edge];
                if (!frameOut[a].Contains(b)) frameOut[a].Add(b);
                if (!frameIn[b].Contains(a)) frameIn[b].Add(a);
            }
        }

        readonly List<int> pins = new List<int>();
        readonly List<int> focusNodes = new List<int>();
        readonly Dictionary<int, FocusInfo> focusInfo = new Dictionary<int, FocusInfo>();
        string focusKey;
        ComputeBuffer hullGroups;
        int hullCount;
        List<int>[] outAdj, inAdj;
        int adjEdgeCount = -1;
        readonly Queue<int> bfs = new Queue<int>();

        bool AnyFocus => pins.Count > 0 || hovered >= 0;

        // recompute lists + per-node highlight flags only when the focus set (or the edge set) changes
        void UpdateFocus()
        {
            focusNodes.Clear();
            foreach (int p in pins) if (p < graph.NodeCount) focusNodes.Add(p);
            if (hovered >= 0 && hovered < graph.NodeCount && !focusNodes.Contains(hovered)) focusNodes.Add(hovered);

            UpdateFrameAdjacency();
            string key = string.Join(",", focusNodes) + "|" + graph.EdgeCount + "|" + reachDepth + "|" + frameAdjStamp;
            if (key == focusKey) return;
            focusKey = key;

            int n = Mathf.Max(1, graph.NodeCount);
            if (outAdj == null || outAdj.Length != n || adjEdgeCount != graph.EdgeCount)
            {
                outAdj = new List<int>[n];
                inAdj = new List<int>[n];
                for (int i = 0; i < n; i++) { outAdj[i] = new List<int>(); inAdj[i] = new List<int>(); }
                for (int e = 0; e < graph.EdgeCount; e++) { outAdj[graph.edgeSrc[e]].Add(graph.edgeDst[e]); inAdj[graph.edgeDst[e]].Add(graph.edgeSrc[e]); }
                adjEdgeCount = graph.EdgeCount;
            }

            var flags = new uint[n];
            var down = new int[n];
            var up = new int[n];
            var groups = new List<int>();
            focusInfo.Clear();
            foreach (int f in focusNodes)
            {
                var info = new FocusInfo();
                info.staticCallees.AddRange(outAdj[f]);
                info.staticCallers.AddRange(inAdj[f]);
                info.staticCallers.Sort((a, b) => string.CompareOrdinal(graph.nodeKeys[a], graph.nodeKeys[b]));
                info.staticCallees.Sort((a, b) => string.CompareOrdinal(graph.nodeKeys[a], graph.nodeKeys[b]));
                int group = graph.nodeGroup[f];
                if (!groups.Contains(group)) groups.Add(group);

                info.frameMode = frameAdjFor != null && frameRan[f];
                if (info.frameMode)
                {
                    // only what really happened this frame: the path into it and everything it set off
                    var d = new int[n]; var u = new int[n];
                    info.down = Reach(f, frameOut, d);
                    info.up = Reach(f, frameIn, u);
                    for (int i = 0; i < n; i++)
                    {
                        if (d[i] > 0) { info.callees.Add(i); down[i] = down[i] == 0 ? d[i] : Mathf.Min(down[i], d[i]); flags[i] |= 2; }
                        if (u[i] > 0) { info.callers.Add(i); up[i] = up[i] == 0 ? u[i] : Mathf.Min(up[i], u[i]); flags[i] |= 4; }
                    }
                    info.callers.Sort((a, b) => u[a].CompareTo(u[b]));
                    info.callees.Sort((a, b) => d[a].CompareTo(d[b]));
                }
                else
                {
                    info.callers.AddRange(info.staticCallers);
                    info.callees.AddRange(info.staticCallees);
                    foreach (int b in info.callees) flags[b] |= 2;
                    foreach (int a in info.callers) flags[a] |= 4;
                    for (int i = 0; i < graph.NodeCount; i++)
                        if (graph.nodeGroup[i] == group && i != f)
                        {
                            flags[i] |= 8;
                            // same-file methods that are also callers/callees already get an arrow label
                            if (!outAdj[f].Contains(i) && !inAdj[f].Contains(i)) info.sameFile.Add(i);
                        }
                    // every path it can take: downstream (what it can lead to) and upstream (what can lead to it)
                    info.down = Reach(f, outAdj, down);
                    info.up = Reach(f, inAdj, up);
                }
                focusInfo[f] = info;
            }
            foreach (int f in focusNodes) flags[f] |= 1;
            if (frameAdjFor != null) for (int i = 0; i < n && i < frameRan.Length; i++) if (frameRan[i]) flags[i] |= 1u << 24;
            for (int i = 0; i < n; i++)
                flags[i] |= ((uint)Mathf.Min(down[i], 255) << 8) | ((uint)Mathf.Min(up[i], 255) << 16);
            nodeFlags.SetData(flags);

            // referenced scripts get a hull too, so you can see where the dotted lines land
            foreach (int f in focusNodes)
            {
                if (graph.nodeRefs != null) foreach (var l in graph.nodeRefs[f]) if (l.group >= 0 && !groups.Contains(l.group)) groups.Add(l.group);
                if (graph.groupRefs.TryGetValue(graph.nodeGroup[f], out var holds)) foreach (var l in holds) if (l.group >= 0 && !groups.Contains(l.group)) groups.Add(l.group);
            }
            hullCount = groups.Count;
            hullGroups?.Release();
            hullGroups = new ComputeBuffer(Mathf.Max(1, hullCount), 4);
            hullGroups.SetData(hullCount > 0 ? groups.ToArray() : new int[1]);
        }

        // BFS from start; merges the smallest depth (1..) into best (0 = unreached); returns how many nodes it reached
        int Reach(int start, List<int>[] adjList, int[] best)
        {
            var depth = new int[best.Length];
            for (int i = 0; i < depth.Length; i++) depth[i] = -1;
            depth[start] = 0;
            int count = 0;
            bfs.Clear();
            bfs.Enqueue(start);
            while (bfs.Count > 0)
            {
                int a = bfs.Dequeue();
                if (depth[a] >= reachDepth) continue;
                foreach (int b in adjList[a])
                {
                    if (depth[b] >= 0) continue;
                    depth[b] = depth[a] + 1;
                    if (best[b] == 0 || depth[b] < best[b]) best[b] = depth[b];
                    count++;
                    bfs.Enqueue(b);
                }
            }
            return count;
        }

        // click toggles: pins an unpinned node, unpins a pinned one
        void TogglePin(int hit)
        {
            if (hit < 0) return;
            if (!pins.Remove(hit)) pins.Add(hit);
        }

        bool Project(Vector3 p, out Vector2 gui)
        {
            Vector4 clip = cpuProjM * (viewM * new Vector4(p.x, p.y, p.z, 1));
            gui = default;
            if (clip.w <= 0.01f) return false;
            gui = new Vector2(viewRect.x + (clip.x / clip.w * 0.5f + 0.5f) * viewRect.width,
                              viewRect.y + (0.5f - clip.y / clip.w * 0.5f) * viewRect.height);
            return true;
        }

        int Pick(Vector2 mouse)
        {
            if (cpuPos == null || graph == null || !viewRect.Contains(mouse)) return -1;
            int best = -1;
            float bestD = 14f * 14f;
            int n = Mathf.Min(cpuPos.Length, graph.NodeCount);
            for (int i = 0; i < n; i++)
            {
                if (!Project(cpuPos[i], out var s)) continue;
                float d = (s - mouse).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // "Ns.Bird.Fly" -> "Bird.Fly"
        string ShortName(int node)
        {
            string k = graph.nodeKeys[node];
            int last = k.LastIndexOf('.');
            int prev = last > 0 ? k.LastIndexOf('.', last - 1) : -1;
            return prev >= 0 ? k.Substring(prev + 1) : k;
        }

        string MethodName(int node)
        {
            string k = graph.nodeKeys[node];
            return k.Substring(k.LastIndexOf('.') + 1);
        }

        string FileName(int node)
        {
            string f = graph.groupFiles[graph.nodeGroup[node]];
            return f.EndsWith(".cs") ? System.IO.Path.GetFileName(f) : f + " (no file found)";
        }

        void DrawLabel(Vector2 at, string text, Color color, bool bold = false)
        {
            labelStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            var content = new GUIContent(text);
            Vector2 size = labelStyle.CalcSize(content);
            var r = new Rect(at.x + 8, at.y - size.y * 0.5f, size.x, size.y);
            labelStyle.normal.textColor = new Color(0, 0, 0, 0.9f);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), content, labelStyle);
            labelStyle.normal.textColor = color;
            GUI.Label(r, content, labelStyle);
        }

        // =====================================================================
        // Frame HUD: which frame, what state, and where we are inside it
        // =====================================================================

        const float MinSweep = 0.016f, MaxSweep = 60f;

        void ChangeSpeed(float mul) => sweepSeconds = Mathf.Clamp(sweepSeconds * mul, MinSweep, MaxSweep);

        string SpeedText() => sweepSeconds < 0.05f ? "real-time" : sweepSeconds < 10f ? $"{sweepSeconds:0.0#} s / frame" : $"{sweepSeconds:0} s / frame";

        Rect HudRect(Rect view)
        {
            float w = Mathf.Min(520f, view.width - 20f);
            float x = view.x + (view.width - w) * 0.5f;
            if (focusNodes.Count > 0 && view.width > 340 + w + 20) x = Mathf.Max(x, view.x + 340); // stay clear of the info panel
            return new Rect(x, view.y + 8, w, 92);
        }

        // last event at or before the playhead
        int CurrentEvent()
        {
            int lo = 0, hi = frameEvents.Count - 1, found = -1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                if (frameEvents[mid].t <= playhead + 1e-6f) { found = mid; lo = mid + 1; } else hi = mid - 1;
            }
            return found;
        }

        // park the playhead somewhere inside the frame
        void SetPlayhead(float p)
        {
            if (viewIndex < 0 || eventCount == 0) return;
            live = false;
            playingBack = false;
            p = Mathf.Clamp01(p);
            if (p >= playhead) Fire(playhead, p, false);
            else
            {
                // going backwards: wipe the glow and re-light the last few calls before the playhead
                int n = Mathf.Max(1, graph.NodeCount);
                nodeHeat.SetData(new uint[n]);
                edgeHeat.SetData(new uint[edgeCapacity]);
                Fire(p - 0.05f, p, false);
            }
            playhead = p;
            sweeping = true;
            hold = true;
        }

        // , and . : one call at a time
        void StepCall(int dir)
        {
            if (viewIndex < 0 && rec.Count > 0) GoTo(rec.Count - 1);
            if (frameEvents.Count == 0 || viewIndex < 0) return;
            if (!hold && !sweeping) playhead = dir > 0 ? 0f : 1f;
            int k = CurrentEvent() + dir;
            if (dir > 0 && k >= frameEvents.Count) { StepView(1); return; } // past the last call: next frame
            if (k < 0) { SetPlayhead(0f); return; }
            SetPlayhead(frameEvents[k].t);
        }

        void HandleHudInput(Rect bar)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            float P(float x) => (x - bar.x) / bar.width;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (bar.width > 0 && bar.Contains(e.mousePosition)) { GUIUtility.hotControl = id; SetPlayhead(P(e.mousePosition.x)); e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) { SetPlayhead(P(e.mousePosition.x)); e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
                    break;
            }
        }

        void DrawHud(Rect r)
        {
            if (viewIndex < 0 || viewIndex >= rec.Count) return;
            var fr = rec[viewIndex];
            if (hudBig == null)
            {
                hudBig = new GUIStyle(EditorStyles.boldLabel) { fontSize = 22 };
                hudSmall = new GUIStyle(EditorStyles.miniLabel) { richText = true };
            }
            double since = EditorApplication.timeSinceStartup - frameShownAt;
            float flash = Mathf.Exp(-(float)since * 4f);
            bool running = EditorApplication.isPlaying && !EditorApplication.isPaused;

            // state chip
            string state; Color stateCol;
            if (live && running) { state = "● LIVE"; stateCol = new Color(1f, 0.3f, 0.3f); flash *= 0.25f; }
            else if (hold) { state = "◼ HOLD  (space to continue)"; stateCol = new Color(0.6f, 0.85f, 1f); }
            else if (playingBack) { state = "▶ REPLAYING"; stateCol = new Color(0.5f, 1f, 0.6f); }
            else if (sweeping) { state = loopSweep ? "⟳ LOOPING THIS FRAME" : "▶ PLAYING THIS FRAME"; stateCol = new Color(0.5f, 1f, 0.6f); }
            else { state = live ? "❚❚ PAUSED  (→ steps the game)" : "❚❚ STOPPED"; stateCol = new Color(1f, 0.85f, 0.4f); }

            EditorGUI.DrawRect(r, new Color(0.04f, 0.04f, 0.06f, 0.88f));
            var edge = Color.Lerp(new Color(1, 1, 1, 0.12f), new Color(1f, 0.95f, 0.4f, 1f), flash);
            EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 2), edge);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - 2, r.width, 2), edge);

            hudBig.normal.textColor = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.4f), flash);
            GUI.Label(new Rect(r.x + 12, r.y + 4, 300, 28), $"FRAME {viewIndex + 1} / {rec.Count}", hudBig);
            hudSmall.alignment = TextAnchor.UpperRight;
            hudSmall.normal.textColor = stateCol;
            hudSmall.fontStyle = FontStyle.Bold;
            GUI.Label(new Rect(r.x + 12, r.y + 8, r.width - 24, 16), state, hudSmall);
            hudSmall.fontStyle = FontStyle.Normal;
            hudSmall.normal.textColor = new Color(1, 1, 1, 0.7f);
            GUI.Label(new Rect(r.x + 12, r.y + 24, r.width - 24, 16), $"{SpeedText()}  ·  game frame #{fr.profilerFrame}", hudSmall);
            hudSmall.alignment = TextAnchor.UpperLeft;
            GUI.Label(new Rect(r.x + 12, r.y + 33, r.width - 24, 16),
                $"{Ms(fr.frameMs)} total  ·  <color=#FFA64D>your code {Ms(fr.codeMs)}</color>  ·  {fr.events.Length} calls", hudSmall);

            // calls inside the frame: ticks, progress, playhead (click / drag to scrub)
            var bar = hudBarRect;
            EditorGUI.DrawRect(bar, new Color(1, 1, 1, 0.06f));
            bool showingFrame = sweeping || hold;
            float ph = showingFrame ? Mathf.Clamp01(playhead) : 1f;
            EditorGUI.DrawRect(new Rect(bar.x, bar.y, bar.width * ph, bar.height), new Color(0.3f, 0.9f, 1f, 0.18f));
            if (showingFrame && frameEvents.Count > 0)
            {
                int cols = Mathf.Max(1, (int)bar.width);
                var counts = new int[cols];
                int maxC = 1;
                foreach (var ev in frameEvents)
                {
                    int c = Mathf.Clamp((int)(ev.t * cols), 0, cols - 1);
                    maxC = Mathf.Max(maxC, ++counts[c]);
                }
                for (int c = 0; c < cols; c++)
                {
                    if (counts[c] == 0) continue;
                    float hgt = bar.height * (0.3f + 0.7f * counts[c] / maxC);
                    bool done = (c + 0.5f) / cols <= ph;
                    EditorGUI.DrawRect(new Rect(bar.x + c, bar.yMax - hgt, 1, hgt), done ? new Color(0.5f, 0.95f, 1f, 0.9f) : new Color(1, 1, 1, 0.25f));
                }
                EditorGUI.DrawRect(new Rect(bar.x + bar.width * ph - 1, bar.y - 3, 2, bar.height + 6), Color.white);
            }

            // the call happening right now
            string now;
            int k = showingFrame ? CurrentEvent() : -1;
            if (k >= 0 && k < frameEvents.Count)
            {
                var ev = frameEvents[k];
                string caller = ev.edge >= 0 ? ShortName(graph.edgeSrc[ev.edge]) : "Unity";
                now = $"<color=#73D9FF>{caller}</color>  →  <b>{ShortName(ev.node)}</b>   <color=#888888>call {k + 1} / {frameEvents.Count}</color>";
            }
            else now = showingFrame ? "<color=#888888>start of frame</color>" : "<color=#888888>← → step frames  ·  , . step single calls  ·  drag the bar to scrub</color>";
            hudSmall.normal.textColor = Color.white;
            GUI.Label(new Rect(r.x + 12, bar.yMax + 3, r.width - 24, 16), now, hudSmall);
        }

        // names pop up on nodes as they get called, fading out behind the playhead
        readonly HashSet<int> fireLabelSeen = new HashSet<int>();

        void DrawFireLabels()
        {
            if (!(sweeping || hold) || frameEvents.Count == 0 || cpuPos == null || viewIndex < 0) return;
            if (labelStyle == null) labelStyle = new GUIStyle(EditorStyles.miniLabel) { richText = false };
            int k = CurrentEvent();
            if (k < 0) return;
            fireLabelSeen.Clear();
            const int trail = 8;
            GUI.BeginClip(viewRect);
            var offset = new Vector2(viewRect.x, viewRect.y);
            for (int i = k, shown = 0; i >= 0 && shown < trail; i--)
            {
                var ev = frameEvents[i];
                if (!fireLabelSeen.Add(ev.node) || ev.node >= cpuPos.Length) continue;
                // if something is hovered / pinned, only name calls on its path
                if (focusNodes.Count > 0 && focusInfo.Count > 0 && !OnFocusPath(ev.node)) continue;
                if (!Project(cpuPos[ev.node], out var s)) { shown++; continue; }
                float a = 1f - shown / (float)trail;
                var col = shown == 0 ? new Color(1f, 1f, 0.7f, 1f) : new Color(1f, 0.9f, 0.6f, a * 0.8f);
                DrawLabel(s - offset + new Vector2(0, -14), (shown == 0 ? "⚡ " : "") + ShortName(ev.node), col, shown == 0);
                shown++;
            }
            GUI.EndClip();
        }

        bool OnFocusPath(int node)
        {
            foreach (var kv in focusInfo)
                if (kv.Key == node || kv.Value.callers.Contains(node) || kv.Value.callees.Contains(node)) return true;
            return false;
        }

        // ---- what actually happened this frame around each focused node ----
        class FrameLinks
        {
            public readonly Dictionary<int, int> callers = new Dictionary<int, int>(), callees = new Dictionary<int, int>();
            public int fromUnity; // calls with no mapped caller (Unity invoked it: Update, events...)
        }
        readonly Dictionary<int, FrameLinks> frameLinks = new Dictionary<int, FrameLinks>();
        FrameRecord frameLinksFor;
        string frameLinksKey;

        void UpdateFrameLinks()
        {
            FrameRecord r = viewIndex >= 0 && viewIndex < rec.Count ? rec[viewIndex] : null;
            if (r == frameLinksFor && focusKey == frameLinksKey) return;
            frameLinksFor = r;
            frameLinksKey = focusKey;
            frameLinks.Clear();
            foreach (int f in focusNodes) frameLinks[f] = new FrameLinks();
            if (r == null) return;
            foreach (var e in r.events)
            {
                if (e.edge < 0)
                {
                    if (frameLinks.TryGetValue(e.node, out var u)) u.fromUnity++;
                    continue;
                }
                int src = graph.edgeSrc[e.edge], dst = graph.edgeDst[e.edge];
                if (frameLinks.TryGetValue(dst, out var a)) { a.callers.TryGetValue(src, out int c); a.callers[src] = c + 1; }
                if (frameLinks.TryGetValue(src, out var b)) { b.callees.TryGetValue(dst, out int c); b.callees[dst] = c + 1; }
            }
        }

        // centre of a file's methods on screen (for reference lines)
        List<int>[] groupMembers;

        bool GroupCenter(int group, out Vector2 gui)
        {
            gui = default;
            if (group < 0 || cpuPos == null) return false;
            if (groupMembers == null || groupMembers.Length != graph.groupFiles.Count)
            {
                groupMembers = new List<int>[graph.groupFiles.Count];
                for (int i = 0; i < groupMembers.Length; i++) groupMembers[i] = new List<int>();
                for (int i = 0; i < graph.NodeCount; i++) groupMembers[graph.nodeGroup[i]].Add(i);
            }
            if (group >= groupMembers.Length || groupMembers[group].Count == 0) return false;
            Vector3 c = Vector3.zero;
            int n = 0;
            foreach (int i in groupMembers[group]) if (i < cpuPos.Length) { c += (Vector3)cpuPos[i]; n++; }
            return n > 0 && Project(c / n, out gui);
        }

        static readonly Color calleeCol = new Color(1f, 0.65f, 0.3f);
        static readonly Color callerCol = new Color(0.45f, 0.85f, 1f);
        static readonly Color usesCol = new Color(0.55f, 1f, 0.55f);
        static readonly Color holdsCol = new Color(0.85f, 0.6f, 1f);

        void DrawFocusOverlay()
        {
            if (focusNodes.Count == 0 || cpuPos == null) return;
            if (labelStyle == null) labelStyle = new GUIStyle(EditorStyles.miniLabel) { richText = false };
            if (panelStyle == null) panelStyle = new GUIStyle(EditorStyles.helpBox) { richText = true, fontSize = 10 };
            UpdateFrameLinks();

            var sameFileCol = new Color(0.85f, 0.85f, 0.85f, 0.75f);
            const int maxLabels = 30;

            GUI.BeginClip(viewRect);
            var offset = new Vector2(viewRect.x, viewRect.y);

            // references: dotted lines to the other script's cluster, labelled with what is touched
            void RefLines(Vector2 from, List<RefLink> refs, Color col, string prefix)
            {
                if (refs == null) return;
                int shown = 0;
                foreach (var l in refs)
                {
                    if (shown >= 20 || !GroupCenter(l.group, out var to)) continue;
                    shown++;
                    Handles.color = new Color(col.r, col.g, col.b, 0.7f);
                    Handles.DrawDottedLine(from - offset, to - offset, 3f);
                    DrawLabel(to - offset + new Vector2(0, 12), prefix + l.file + (l.members.Length > 0 ? "  · " + l.members : ""), col);
                }
            }
            foreach (int f in focusNodes)
            {
                if (f >= cpuPos.Length || !Project(cpuPos[f], out var fs)) continue;
                if (graph.nodeRefs != null) RefLines(fs, graph.nodeRefs[f], usesCol, "uses ");
                if (graph.groupRefs.TryGetValue(graph.nodeGroup[f], out var holds) && GroupCenter(graph.nodeGroup[f], out var own))
                    RefLines(own, holds, holdsCol, "holds ");
            }

            // callers / callees: the ones that actually ran this frame are bright and show how many times
            void Labels(List<int> list, string prefix, Color col, Dictionary<int, int> ran, bool frameMode)
            {
                int shown = 0;
                foreach (int c in list)
                {
                    if (shown++ >= maxLabels || c >= cpuPos.Length || !Project(cpuPos[c], out var s)) continue;
                    int count = 0;
                    bool direct = ran != null && ran.TryGetValue(c, out count);
                    var cc = direct || frameMode || ran == null ? col : new Color(col.r, col.g, col.b, 0.45f);
                    DrawLabel(s - offset, prefix + ShortName(c) + (direct ? $"  ×{count}" : ""), cc, direct);
                }
            }
            foreach (int f in focusNodes)
            {
                if (!focusInfo.TryGetValue(f, out var info)) continue;
                frameLinks.TryGetValue(f, out var fl);
                bool haveFrame = frameLinksFor != null;
                foreach (int c in info.sameFile)
                    if (c < cpuPos.Length && Project(cpuPos[c], out var s)) DrawLabel(s - offset, MethodName(c), sameFileCol);
                Labels(info.callers, "← ", callerCol, haveFrame ? fl?.callers : null, info.frameMode);
                Labels(info.callees, "→ ", calleeCol, haveFrame ? fl?.callees : null, info.frameMode);
            }
            foreach (int f in focusNodes)
                if (f < cpuPos.Length && Project(cpuPos[f], out var fs))
                    DrawLabel(fs - offset, (pins.Contains(f) ? "● " : "") + ShortName(f) + "   [" + FileName(f) + "]   " + LinesText(f)
                        + (timeTarget != null && timeTarget[f] > 0 ? " · " + Ms(timeTarget[f]) : ""), Color.white, true);
            GUI.EndClip();

            // side panel: the hovered node, or the most recent pin
            int focus = hovered >= 0 && focusInfo.ContainsKey(hovered) ? hovered : focusNodes[focusNodes.Count - 1];
            if (!focusInfo.TryGetValue(focus, out var fi)) return;
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(graph.nodeKeys[focus]).Append("</b>\n").Append(FileName(focus));
            sb.Append($" · {LinesText(focus)}{(graph.nodeLine[focus] > 0 ? $" (line {graph.nodeLine[focus]})" : "")}");
            sb.Append(pins.Count > 0 ? $"\n<i>{pins.Count} pinned · double-click opens the code</i>" : "\n<i>click to pin · double-click opens the code</i>");

            // what happened this frame
            if (viewIndex >= 0 && viewIndex < rec.Count)
            {
                if (rec[viewIndex].TryGetTime(focus, out var nt))
                {
                    sb.Append($"\n\n<color=#FF8A5C><b>THIS FRAME  {Ms(nt.totalMs)}</b> ({Ms(nt.selfMs)} own) · ran {nt.calls}×</color>");
                    if (frameLinks.TryGetValue(focus, out var fl))
                    {
                        if (fl.fromUnity > 0) sb.Append($"\n<color=#73D9FF>  ← Unity ×{fl.fromUnity}</color>");
                        foreach (var kv in Top(fl.callers)) sb.Append($"\n<color=#73D9FF>  ← {ShortName(kv.Key)} ×{kv.Value}</color>");
                        foreach (var kv in Top(fl.callees)) sb.Append($"\n<color=#FFA64D>  → {ShortName(kv.Key)} ×{kv.Value}</color>");
                    }
                }
                else sb.Append("\n\n<color=#888888>did not run this frame</color>");
            }
            if (rec.Count > 0)
            {
                UpdateSeries();
                if (seriesNode == focus)
                    sb.Append(seriesRan > 0
                        ? $"\n<color=#5CE6FF>ran in {seriesRan} of {rec.Count} frames · avg {Ms(seriesAvg)} · worst {Ms(seriesMax)}</color>"
                        : $"\n<color=#888888>never ran in the {rec.Count} recorded frames</color>");
            }

            // references
            void Refs(string title, List<RefLink> list, string hex)
            {
                if (list == null || list.Count == 0) return;
                sb.Append($"\n\n<color={hex}><b>{title} ({list.Count})</b></color>");
                for (int i = 0; i < list.Count && i < 15; i++)
                    sb.Append($"\n<color={hex}>  {list[i].file}</color>{(list[i].members.Length > 0 ? $"<color=#999999>  {list[i].members}</color>" : "")}");
                if (list.Count > 15) sb.Append($"\n  … {list.Count - 15} more");
            }
            Refs("Uses (fields, properties, GetComponent…)", graph.nodeRefs?[focus], "#8CFF8C");
            graph.groupRefs.TryGetValue(graph.nodeGroup[focus], out var holdsList);
            Refs("Script holds references to", holdsList, "#D99CFF");

            // static structure: everything that could happen
            if (fi.frameMode)
            {
                sb.Append($"\n\n<color=#73D9FF><b>Path that led here ({fi.callers.Count})</b></color>");
                for (int i = fi.callers.Count - 1, c = 0; i >= 0 && c < 12; i--, c++) sb.Append($"\n<color=#73D9FF>  {ShortName(fi.callers[i])}</color>");
                sb.Append($"\n<color=#FFFFFF>  ▶ {ShortName(focus)}</color>");
                sb.Append($"\n<color=#FFA64D><b>…which set off {fi.callees.Count} methods</b></color>");
                for (int i = 0; i < fi.callees.Count && i < 15; i++) sb.Append($"\n<color=#FFA64D>  {ShortName(fi.callees[i])}</color>");
                if (fi.callees.Count > 15) sb.Append($"\n  … {fi.callees.Count - 15} more");
                sb.Append("\n<color=#888888>(showing only this frame · static structure below)</color>");
            }
            else sb.Append($"\n\n<color=#888888>could lead to {fi.down} methods · reachable from {fi.up}</color>");
            void List(string title, List<int> list, string hex)
            {
                if (list.Count == 0) return;
                sb.Append($"\n<color={hex}><b>{title} ({list.Count})</b></color>");
                for (int i = 0; i < list.Count && i < 20; i++) sb.Append($"\n<color={hex}>  {ShortName(list[i])}</color>");
                if (list.Count > 20) sb.Append($"\n  … {list.Count - 20} more");
            }
            List("Can be called by", fi.staticCallers, "#73D9FF");
            List("Can call", fi.staticCallees, "#FFA64D");
            List("Also in " + FileName(focus), fi.sameFile, "#D9D9D9");
            var content = new GUIContent(sb.ToString());
            float width = 320;
            float height = panelStyle.CalcHeight(content, width);
            float maxH = viewRect.height - 12 - (hotRect.height > 0 ? hotRect.height + 6 : 0);
            GUI.Label(new Rect(viewRect.x + 6, viewRect.y + 6, width, Mathf.Max(40, Mathf.Min(height, maxH))), content, panelStyle);
        }

        static IEnumerable<KeyValuePair<int, int>> Top(Dictionary<int, int> d)
        {
            var l = new List<KeyValuePair<int, int>>(d);
            l.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < l.Count && i < 12; i++) yield return l[i];
        }
    }
}
