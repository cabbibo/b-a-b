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
    /// Static "possible" call structure laid out by a GPU force simulation. In play mode it reads the
    /// profiler frame by frame and lights up the calls that actually happened, in order.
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
        [SerializeField] float decayRate = 3f;
        [SerializeField] float sweepSeconds = 1.5f;
        [SerializeField] bool orderTime = true;
        [SerializeField] bool live = true;
        [SerializeField] bool loopSweep = true;
        [SerializeField] bool showSettings = false;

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
        ComputeBuffer nodeGroup, groupAccum, groupHue, nodeFlags;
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

        // ---- playback ----
        int viewFrame = -1, lastIngested = -1;
        float playhead;
        bool sweeping;
        double lastTime;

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
                lastIngested = -1;
                viewFrame = -1;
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

            alpha = 1f;
            hovered = -1;
            pins.Clear();
            focusKey = null;
            outAdj = null;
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
            var list = new Int2[Mathf.Max(1, total)];
            void Add(int a, int b, int flags) { var r = range[a]; list[r.x + r.y] = new Int2 { x = b, y = flags }; r.y++; range[a] = r; }
            for (int e = 0; e < graph.EdgeCount; e++)
            {
                Add(graph.edgeSrc[e], graph.edgeDst[e], 1);
                Add(graph.edgeDst[e], graph.edgeSrc[e], 2);
            }
            foreach (var p in siblingPairs) { Add(p.x, p.y, 4); Add(p.y, p.x, 4); }

            nodeRange.SetData(range);
            adj?.Release();
            adj = new ComputeBuffer(list.Length, 8);
            adj.SetData(list);

            isolatedCount = 0;
            for (int i = 0; i < graph.NodeCount; i++) if (callDegree[i] == 0) isolatedCount++;

            var info = new Vector4[n];
            for (int i = 0; i < graph.NodeCount; i++)
                info[i] = new Vector4(HueOf(graph.nodeTypes[i]), graph.nodeIsEntry[i] ? 1 : 0, 0.7f + 0.3f * Mathf.Log(1 + callDegree[i]), 0);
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
            foreach (var b in new[] { posA, posB, vel, nodeInfo, nodeRange, adj, edges, edgeHeat, edgeHits, nodeHeat, nodeHits, events, nodeGroup, groupAccum, groupHue, nodeFlags })
                b?.Release();
            posA = posB = vel = nodeInfo = nodeRange = adj = edges = edgeHeat = edgeHits = nodeHeat = nodeHits = events = null;
            nodeGroup = groupAccum = groupHue = nodeFlags = null;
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
        // Frames / playback
        // =====================================================================

        bool LoadFrame(int frame)
        {
            if (!reader.Read(frame, graph, frameEvents, orderTime, out bool added)) { eventCount = 0; return false; }
            if (added) { UploadEdges(); UploadTopology(); alpha = Mathf.Max(alpha, 0.3f); }
            EnsureEvents(frameEvents.Count);
            if (frameEvents.Count > 0) events.SetData(frameEvents);
            eventCount = frameEvents.Count;
            return true;
        }

        void SelectFrame(int frame)
        {
            viewFrame = frame;
            if (LoadFrame(frame)) { playhead = 0f; sweeping = true; }
        }

        void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Clamp((float)(now - lastTime), 0f, 0.1f);
            lastTime = now;
            if (graph == null || posA == null || sim == null) return;

            // pull new frames from the profiler
            if (EditorApplication.isPlaying && live)
            {
                int last = ProfilerDriver.lastFrameIndex;
                if (last < lastIngested) lastIngested = -1;
                if (last >= 0 && last > lastIngested)
                {
                    if (EditorApplication.isPaused) SelectFrame(last); // stepped: replay the chain slowly
                    else
                    {
                        viewFrame = last;
                        sweeping = false;
                        if (LoadFrame(last)) Fire(-1f, 2f);
                    }
                    lastIngested = last;
                }
            }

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
            if (sweeping)
            {
                float prev = playhead;
                playhead += dt / Mathf.Max(0.05f, sweepSeconds);
                Fire(prev, Mathf.Min(playhead, 1f));
                if (playhead >= 1.35f)
                {
                    if (loopSweep) playhead = 0f;
                    else sweeping = false;
                }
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
                sim.SetBuffer(kSim, "_NodeRange", nodeRange);
                sim.SetBuffer(kSim, "_Adj", adj);
                sim.SetBuffer(kSim, "_Vel", vel);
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

        void Fire(float t0, float t1)
        {
            if (eventCount == 0 || t1 <= t0) return;
            sim.SetInt("_EventCount", eventCount);
            sim.SetFloat("_T0", t0);
            sim.SetFloat("_T1", t1);
            sim.SetBuffer(kFire, "_Events", events);
            sim.SetBuffer(kFire, "_NodeHeat", nodeHeat);
            sim.SetBuffer(kFire, "_EdgeHeat", edgeHeat);
            sim.SetBuffer(kFire, "_NodeHits", nodeHits);
            sim.SetBuffer(kFire, "_EdgeHits", edgeHits);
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
            if (showSettings) DrawSettings();

            Rect view = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            HandleInput(view);
            if (Event.current.type == EventType.Repaint)
            {
                viewRect = view; // rendered in Tick, outside GUI render state
                if (rt != null) GUI.DrawTexture(view, rt, ScaleMode.StretchToFill, false);
                DrawFocusOverlay();
            }

            EditorGUILayout.LabelField(StatusText(), EditorStyles.miniLabel);
        }

        void DrawToolbar()
        {
            var tb = EditorStyles.toolbarButton;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Rebuild", tb, GUILayout.Width(60))) Rebuild();

                bool rec = ProfilerDriver.enabled;
                bool newRec = GUILayout.Toggle(rec, new GUIContent("● Record", "Profiler recording (the data source)"), tb);
                if (newRec != rec) ProfilerDriver.enabled = newRec;

                bool deep = ProfilerDriver.deepProfiling;
                bool newDeep = GUILayout.Toggle(deep, new GUIContent("Deep Profile", "Needed to see every call, not just Unity messages. Takes effect next time you enter Play mode. Slows the game a lot."), tb);
                if (newDeep != deep) ProfilerDriver.deepProfiling = newDeep;

                GUILayout.Space(10);
                live = GUILayout.Toggle(live, new GUIContent("Live", "Follow the newest frame while playing"), tb);

                using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
                {
                    bool paused = EditorApplication.isPaused;
                    bool newPaused = GUILayout.Toggle(paused, "❚❚ Pause", tb);
                    if (newPaused != paused) EditorApplication.isPaused = newPaused;
                    if (GUILayout.Button(new GUIContent("Step ▸|", "Advance the game one frame and replay its calls"), tb))
                    {
                        live = true;
                        EditorApplication.isPaused = true;
                        EditorApplication.Step();
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.Label(new GUIContent("Condense", "Pull methods into tight per-file clumps"), EditorStyles.miniLabel);
                float newCondense = GUILayout.HorizontalSlider(condense, 0f, 3f, GUILayout.Width(80));
                if (!Mathf.Approximately(newCondense, condense)) { condense = newCondense; alpha = Mathf.Max(alpha, 0.5f); }
                GUILayout.Space(6);
                using (new EditorGUI.DisabledScope(pins.Count == 0))
                    if (GUILayout.Button(new GUIContent(pins.Count > 0 ? $"Clear Pins ({pins.Count})" : "Clear Pins", "Unpin everything (Esc)"), tb)) pins.Clear();
                if (GUILayout.Button(new GUIContent("Reheat", "Give the layout energy again so it re-settles"), tb)) alpha = 1f;
                if (GUILayout.Button(new GUIContent("Reset Hits", "Forget which nodes/edges have ever run"), tb)) ClearActivity();
                if (GUILayout.Button(new GUIContent("Frame", "Fit view (F)"), tb)) FrameAll();
                showSettings = GUILayout.Toggle(showSettings, "Settings", tb);
            }

            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            using (new EditorGUI.DisabledScope(last < 0))
            {
                if (GUILayout.Button("◀", tb, GUILayout.Width(24))) { live = false; SelectFrame(Mathf.Clamp(viewFrame - 1, first, last)); }
                EditorGUI.BeginChangeCheck();
                int f = EditorGUILayout.IntSlider(Mathf.Clamp(viewFrame, first, Mathf.Max(first, last)), first, Mathf.Max(first, last));
                if (EditorGUI.EndChangeCheck()) { live = false; SelectFrame(f); }
                if (GUILayout.Button("▶", tb, GUILayout.Width(24))) { live = false; SelectFrame(Mathf.Clamp(viewFrame + 1, first, last)); }
                if (GUILayout.Button(new GUIContent("Replay", "Sweep through this frame's calls again"), tb, GUILayout.Width(50))) SelectFrame(viewFrame);
                loopSweep = GUILayout.Toggle(loopSweep, "Loop", tb, GUILayout.Width(40));
            }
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

                EditorGUILayout.LabelField("Look / Playback", EditorStyles.boldLabel);
                nodeSize = EditorGUILayout.Slider("Node size", nodeSize, 0.05f, 2f);
                edgeWidth = EditorGUILayout.Slider("Edge width", edgeWidth, 0.005f, 0.5f);
                ghost = EditorGUILayout.Slider(new GUIContent("Ghost brightness", "How visible never-run structure is"), ghost, 0f, 1f);
                decayRate = EditorGUILayout.Slider("Glow decay", decayRate, 0.2f, 15f);
                sweepSeconds = EditorGUILayout.Slider(new GUIContent("Frame replay seconds", "How long one frame's call chain takes to play"), sweepSeconds, 0.1f, 10f);
                bool newOrder = EditorGUILayout.Toggle(new GUIContent("Even spacing (call order)", "Off = real timing inside the frame"), orderTime);
                if (newOrder != orderTime) { orderTime = newOrder; if (viewFrame >= 0) SelectFrame(viewFrame); }
            }
        }

        string StatusText()
        {
            if (graph == null) return "";
            string s = $"{graph.NodeCount} methods · {graph.EdgeCount} edges ({runtimeEdges} discovered at runtime)";
            if (isolatedCount > 0) s += $" · {isolatedCount} unconnected";
            if (viewFrame >= 0) s += $" · frame {viewFrame}: {eventCount} calls";
            if (!ProfilerDriver.enabled) s += " · profiler not recording";
            else if (!ProfilerDriver.deepProfiling) s += " · deep profile off (only Unity messages)";
            return s;
        }

        void HandleInput(Rect r)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseMove:
                    if (r.Contains(e.mousePosition)) hovered = Pick(e.mousePosition);
                    break;
                case EventType.MouseDown:
                    if (r.Contains(e.mousePosition)) { GUIUtility.hotControl = id; mouseDownPos = e.mousePosition; e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id)
                    {
                        GUIUtility.hotControl = 0;
                        // a click (not a drag) toggles the pin on the node under the cursor
                        if (e.button == 0 && (e.mousePosition - mouseDownPos).sqrMagnitude < 16f) TogglePin(Pick(e.mousePosition));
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
                    if (e.keyCode == KeyCode.F) { FrameAll(); e.Use(); }
                    if (e.keyCode == KeyCode.Escape) { pins.Clear(); e.Use(); }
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
            public readonly List<int> callers = new List<int>(), callees = new List<int>(), sameFile = new List<int>();
            public int down, up;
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

            string key = string.Join(",", focusNodes) + "|" + graph.EdgeCount + "|" + reachDepth;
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
                foreach (int b in outAdj[f]) { info.callees.Add(b); flags[b] |= 2; }
                foreach (int a in inAdj[f]) { info.callers.Add(a); flags[a] |= 4; }
                info.callers.Sort((a, b) => string.CompareOrdinal(graph.nodeKeys[a], graph.nodeKeys[b]));
                info.callees.Sort((a, b) => string.CompareOrdinal(graph.nodeKeys[a], graph.nodeKeys[b]));
                int group = graph.nodeGroup[f];
                if (!groups.Contains(group)) groups.Add(group);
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
                focusInfo[f] = info;
            }
            foreach (int f in focusNodes) flags[f] |= 1;
            for (int i = 0; i < n; i++)
                flags[i] |= ((uint)Mathf.Min(down[i], 255) << 8) | ((uint)Mathf.Min(up[i], 255) << 16);
            nodeFlags.SetData(flags);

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

        void DrawFocusOverlay()
        {
            if (focusNodes.Count == 0 || cpuPos == null) return;
            if (labelStyle == null) labelStyle = new GUIStyle(EditorStyles.miniLabel) { richText = false };
            if (panelStyle == null) panelStyle = new GUIStyle(EditorStyles.helpBox) { richText = true, fontSize = 10 };

            var calleeCol = new Color(1f, 0.65f, 0.3f);
            var callerCol = new Color(0.45f, 0.85f, 1f);
            var sameFileCol = new Color(0.85f, 0.85f, 0.85f, 0.75f);
            const int maxLabels = 30;

            GUI.BeginClip(viewRect);
            var offset = new Vector2(viewRect.x, viewRect.y);
            void Labels(List<int> list, string prefix, Color col, bool shortName)
            {
                int shown = 0;
                foreach (int c in list)
                    if (shown++ < maxLabels && c < cpuPos.Length && Project(cpuPos[c], out var s))
                        DrawLabel(s - offset, prefix + (shortName ? ShortName(c) : MethodName(c)), col);
            }
            foreach (int f in focusNodes)
            {
                if (!focusInfo.TryGetValue(f, out var info)) continue;
                Labels(info.sameFile, "", sameFileCol, false);
                Labels(info.callers, "← ", callerCol, true);
                Labels(info.callees, "→ ", calleeCol, true);
            }
            foreach (int f in focusNodes)
                if (f < cpuPos.Length && Project(cpuPos[f], out var fs))
                    DrawLabel(fs - offset, (pins.Contains(f) ? "● " : "") + ShortName(f) + "   [" + FileName(f) + "]", Color.white, true);
            GUI.EndClip();

            // side panel: the hovered node, or the most recent pin
            int focus = hovered >= 0 && focusInfo.ContainsKey(hovered) ? hovered : focusNodes[focusNodes.Count - 1];
            if (!focusInfo.TryGetValue(focus, out var fi)) return;
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(graph.nodeKeys[focus]).Append("</b>\n").Append(FileName(focus));
            if (pins.Count > 0) sb.Append($"\n<i>{pins.Count} pinned · click a pin again to unpin</i>");
            sb.Append($"\n<color=#FFA64D>can lead to {fi.down} methods</color> · <color=#73D9FF>reachable from {fi.up}</color>");
            void List(string title, List<int> list, string hex)
            {
                sb.Append($"\n\n<color={hex}><b>{title} ({list.Count})</b></color>");
                for (int i = 0; i < list.Count && i < 25; i++) sb.Append($"\n<color={hex}>  {ShortName(list[i])}</color>");
                if (list.Count > 25) sb.Append($"\n  … {list.Count - 25} more");
            }
            List("Called by", fi.callers, "#73D9FF");
            List("Calls", fi.callees, "#FFA64D");
            List("Also in " + FileName(focus), fi.sameFile, "#D9D9D9");
            var content = new GUIContent(sb.ToString());
            float width = 300;
            float height = panelStyle.CalcHeight(content, width);
            GUI.Label(new Rect(viewRect.x + 6, viewRect.y + 6, width, Mathf.Min(height, viewRect.height - 12)), content, panelStyle);
        }
    }
}
