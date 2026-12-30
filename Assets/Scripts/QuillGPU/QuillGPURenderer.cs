using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/*
 * Quill GPU Renderer : draws a QuillGPUBake with a LOD for every stroke segment , picked on the GPU each
 * frame from how much of the screen it covers ( Trello "Quill GPU 2 / 3" ).
 *
 * Load : makes every LOD of every segment as triangles in one mesh ( vertices only ) and keeps their
 * indices in a GPU buffer. Each camera : QuillGPUCull.compute culls clusters , then segments , picks LODs
 * and copies the chosen triangles into the mesh's own index buffer , then the mesh draws like any other ,
 * so any quill material works ( vertex shaders can still shake it ).
 *
 * The mesh draws limit indices : the GPU says how many it used ( a frame or two late ) and limit follows ,
 * with some room to grow. Strokes that don't fit the first frame ( counted as overflow ) show the next.
 *
 * Bake button : cuts the strokes into the asset ( settings under Bake ). Change those , Bake again.
 */
[ExecuteAlways]
public class QuillGPURenderer : MonoBehaviour
{
    public QuillStrokes quill;
    public QuillGPUBake bake;
    public Material material;
    public ShadowCastingMode shadows = ShadowCastingMode.Off;
    public bool receiveShadows = true;
    [Tooltip("Meters : strokes just out of view still draw when the sun could throw their shadow this far into it. 0 = only what's in view casts")]
    public float shadowReach = 0;
    [Tooltip("Copies of the same strokes keep one set of vertices between them , each with its own list of triangles ( for lots of copies , like the city ruins )")]
    public bool shareMesh = false;

    [Header("LOD ( % of the screen height )")]
    [Tooltip("How far off a LOD may be on screen. Smaller = more detail")]
    [Range(.005f, 5)] public float maxErrorPercent = .15f;
    [Tooltip("Strokes smaller than this on screen aren't drawn at all ( small ones go first )")]
    [Range(0, 10)] public float cullPercent = .2f;
    [Tooltip("Strokes dither in from the cull size to ( 1 + this ) x the cull size , instead of popping. 0 = pop. Needs a material with Shaders/Chunks/QuillGPUFade.cginc ( CanyonTempleShader has it )")]
    [Range(0, 4)] public float fadeBand = 1;
    [Tooltip("LOD switches cross fade ( dithered ) instead of popping : the next coarser LOD fades in over this much of the way to where it takes over. 0 = pop. Both draw while they fade , so more = more triangles")]
    [Range(0, 1)] public float lodFadeBand = .5f;

    [Header("Bake ( press Bake after changing these )")]
    [Tooltip("Long strokes get cut into segments of this many painted points , each LODs + culls on its own")]
    [Range(4, 256)] public int maxSegmentPoints = 32;
    [Range(1, 10)] public int lodCount = 6;
    [Tooltip("Meters LOD 0 may be off by ( points closer than this to the line between their neighbours go ). Each LOD doubles it")]
    public float lod0Error = .0005f;
    [Tooltip("Sides around a tube at LOD 0 -> at the last LOD ( cube brush is always square )")]
    [Range(3, 16)] public int nearRadialSegments = 6;
    [Range(3, 16)] public int farRadialSegments = 3;
    public float radius = 1;
    [Range(.05f, 1)] public float ellipseFlatten = .35f;

    [Header("Collision ( Bake Collision after changing the numbers )")]
    [Tooltip("A MeshCollider on this object , built from the strokes ( kept in the bake )")]
    public bool collision = true;
    [Tooltip("Tubes : boxes / few-sided tubes round each stroke's line ( sides , thickness , simplify below ). " +
             "Drawn : the triangles this renderer draws at the collision LOD , welded + capped. " +
             "Drawn Decimated : those , each stroke piece decimated till it's off by up to the decimate error ( so small strokes lose the most )")]
    public QuillGPUCollision.Mode collisionMode = QuillGPUCollision.Mode.DrawnDecimated;
    [Tooltip("Drawn Decimated + Voxel : how far ( meters ) the collision may stray from the drawn surface ( 0 = no decimating )")]
    public float collisionDecimateError = .1f;
    [Tooltip("Voxel : voxel size in meters , the same for every piece ( the skin's detail )")]
    public float collisionVoxelSize = .5f;
    [Tooltip("Which LOD's points the collision follows : higher = coarser , fewer triangles ( past the last = the last )")]
    [Range(0, 9)] public int collisionLod = 0;
    [Tooltip("Then points within this x the stroke's width of a straight line go too : a straight brick becomes one box")]
    [Range(0, 4)] public float collisionSimplify = 1;
    [Tooltip(".. but never further off the line than this ( meters ) : fat strokes ( the maze ) stay on their line")]
    public float collisionSimplifyMax = .5f;
    [Tooltip("Sides round a round stroke ( cube + ribbon strokes are boxes )")]
    [Range(3, 8)] public int collisionSides = 4;
    [Tooltip("Strokes smaller than this ( meters , as this object is placed when baked ) get no collision")]
    public float collisionMinSize = .25f;
    [Tooltip("Collision width x the painted width")]
    public float collisionThickness = 1;
    [Tooltip("Drawn : each stroke as one piece instead of one per segment ( no seams between them , so Drawn Decimated can simplify further )")]
    public bool collisionWholeStrokes = true;
    public PhysicMaterial collisionMaterial;
    [Tooltip("Use this collision mesh instead of the bake's ( QuillGPUSwap's collision version dropdown sets it )")]
    public Mesh collisionOverride;

    public class CameraStats
    {
        public int indices, segments, clusters, overflow;
        public float ms;   // CPU : setting up + dispatching
        public double time; // when it last drew
    }

    [System.NonSerialized] public readonly Dictionary<Camera, CameraStats> cameraStats = new();
    [System.NonSerialized] public bool hidden; // don't draw , but keep everything loaded ( QuillGPUSwap's compare toggle )
    [System.NonSerialized] public int vertexCount, capacity, limit;
    [System.NonSerialized] public long gpuBytes;
    [System.NonSerialized] public float loadMs;

    Mesh mesh;
    Mesh lods; // never drawn : its index buffer is every LOD's triangles , then the ranges ( where each segment's LODs are in them )
    int rangesAt; // bytes
    GraphicsBuffer outIndices, srcIndices, segments, clusters, lodErrors, counters, fades;
    MaterialPropertyBlock props;
    ComputeShader cull;
    int kClear, kCull, kTail;
    QuillGPUBake loaded;
    byte[] loadedData; // its segments when loaded : new ones = it was baked again in place ( a .gpstrokes reimport )
    readonly Vector4[] planes = new Vector4[6];
    readonly Plane[] planeArray = new Plane[6];

    /*
        Share Mesh : copies of one bake draw from one mesh , each has its own stretch of its index buffer ( a submesh )
        for the triangles picked for it. The first copy to load makes it , with room for every copy that's on then
    */

    class Pool
    {
        public QuillGPUBake bake;
        public byte[] data; // the bake's segments it was made from
        public Mesh mesh, lods;
        public QuillGPURenderer[] slots;
        public int capacity, rangesAt;
        public long gpuBytes;
    }

    static readonly List<Pool> pools = new();
    static readonly HashSet<QuillGPURenderer> sharing = new(); // every enabled renderer with Share Mesh on
    Pool pool; // null : the mesh is all ours
    int slot, indexBase; // our submesh , and where its indices start

    bool TakeSlot()
    {
        foreach (var p in pools) {
            if (p.bake != bake || p.data != bake.segmentBytes || p.mesh == null || p.lods == null) continue;
            int at = System.Array.IndexOf(p.slots, null);
            if (at < 0) continue;
            p.slots[at] = this;
            pool = p; slot = at;
            mesh = p.mesh; lods = p.lods;
            capacity = p.capacity; rangesAt = p.rangesAt;
            indexBase = at * p.capacity;
            vertexCount = mesh.vertexCount;
            limit = capacity;
            mesh.SetSubMesh(slot, new SubMeshDescriptor(indexBase, limit) { bounds = bake.bounds }, NoChecks);
            gpuBytes = p.gpuBytes / p.slots.Length;
            return true;
        }
        return false;
    }

    void LeaveSlot()
    {
        if (pool == null) return;
        pool.slots[slot] = null;
        mesh = lods = null; // ( the others still draw them )
        if (System.Array.TrueForAll(pool.slots, r => r == null)) {
            pools.Remove(pool);
            foreach (var m in new[] { pool.mesh, pool.lods }) {
                if (m == null) continue;
                if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
            }
        }
        pool = null;
        slot = indexBase = 0;
    }

    void OnEnable()
    {
        if (shareMesh) sharing.Add(this);
        Camera.onPreCull -= OnCameraPreCull;
        Camera.onPreCull += OnCameraPreCull;
        SyncCollider();
    }

    // our MeshCollider : the bake's collision mesh when collision is on , off otherwise
    public void SyncCollider(bool recook = false)
    {
        var mc = GetComponent<MeshCollider>();
        var target = collisionOverride != null ? collisionOverride : bake != null ? bake.collisionMesh : null;
        bool want = collision && target != null;
        if (want && mc == null) mc = gameObject.AddComponent<MeshCollider>();
        if (mc == null) return;
        if (recook) { mc.sharedMesh = null; QuillGPUCook.Forget(target); } // the mesh was rebuilt in place : PhysX keeps the old one till it's set again
        if (want && !QuillGPUCook.Ready(target, this)) { mc.enabled = false; return; } // cooking on worker threads : back here when it's done

        if (want && mc.sharedMesh != target) mc.sharedMesh = target; // ( re-cooks : only when it changed )
        if (mc.sharedMaterial != collisionMaterial) mc.sharedMaterial = collisionMaterial;
        mc.enabled = want;
    }

    public QuillGPUCollision.Settings CollisionSettings() => new QuillGPUCollision.Settings
    {
        lod = collisionLod,
        sides = collisionSides,
        minStrokeSize = collisionMinSize / Mathf.Max(1e-6f, transform.lossyScale.x),
        thickness = collisionThickness,
        simplify = collisionSimplify,
        simplifyMax = collisionSimplifyMax / Mathf.Max(1e-6f, transform.lossyScale.x),
        mode = collisionMode,
        decimateError = collisionDecimateError / Mathf.Max(1e-6f, transform.lossyScale.x),
        voxelSize = collisionVoxelSize / Mathf.Max(1e-6f, transform.lossyScale.x),
        wholeStrokes = collisionWholeStrokes,
    };

    [EasyButtons.Button("Bake Collision")]
    public void BakeCollision()
    {
#if UNITY_EDITOR
        if (bake == null) { Debug.LogWarning("[QuillGPURenderer] Bake first", this); return; }
        if (GPStrokesImporter.BakeOf(quill) == bake) GPStrokesImporter.Bake(quill, null, true, CollisionSettings()); // ( inside the import : colliders recook after it )
        else { QuillGPUCollision.BakeInto(bake, CollisionSettings()); RecookColliders(bake); }
        var m = bake.collisionMesh;
        Debug.Log($"[QuillGPURenderer] collision : {m.vertexCount:N0} verts , {QuillGPUCollision.Triangles(m):N0} triangles -> {UnityEditor.AssetDatabase.GetAssetPath(bake)}", this);
#endif
    }

    // every renderer drawing this bake ( copies share it ) : set the rebuilt collision mesh again
    static void RecookColliders(QuillGPUBake bake)
    {
        foreach (var r in FindObjectsByType<QuillGPURenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (r.bake == bake) r.SyncCollider(true);
    }

    void OnDisable()
    {
        Camera.onPreCull -= OnCameraPreCull;
        sharing.Remove(this);
        if (reloading && mesh != null && lods != null && pool == null) Keep(); else DropKept();
        Unload();
        cameraStats.Clear();
    }

    /*
        Through a domain reload ( a recompile ) : buffers go , but meshes don't , so the two meshes wait in a hidden
        QuillGPUKept and each renderer takes its own back ( Restore ) and only sends the bake's small tables again
    */

    static bool reloading; // scripts are about to reload
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    static void WatchReload() => UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += () => reloading = true;
#endif

    static QuillGPUKept kept;
    static QuillGPUKept Kept(bool make)
    {
        if (kept == null)
        {
            foreach (var k in Resources.FindObjectsOfTypeAll<QuillGPUKept>()) kept = k;
#if UNITY_EDITOR
            // ( ones whose renderer didn't come back : let them go )
            if (kept != null)
                for (int i = kept.entries.Count - 1; i >= 0; i--)
                    if (UnityEditor.EditorUtility.InstanceIDToObject(kept.entries[i].owner) == null) { Free(kept.entries[i]); kept.entries.RemoveAt(i); }
#endif
        }
        if (kept == null && make)
        {
            kept = ScriptableObject.CreateInstance<QuillGPUKept>();
            kept.hideFlags = HideFlags.HideAndDontSave;
        }
        return kept;
    }

    void Keep()
    {
        Kept(true).entries.Add(new QuillGPUKept.Entry { owner = GetInstanceID(), bake = loaded, mesh = mesh, lods = lods, capacity = capacity, rangesAt = rangesAt, gpuBytes = gpuBytes });
        mesh = lods = null; // ( so Unload leaves them be )
    }

    QuillGPUKept.Entry TakeKept()
    {
        var k = Kept(false);
        if (k == null) return null;
        int at = k.entries.FindIndex(e => e.owner == GetInstanceID());
        if (at < 0) return null;
        var entry = k.entries[at];
        k.entries.RemoveAt(at);
        return entry;
    }

    void DropKept() { var e = TakeKept(); if (e != null) Free(e); }

    static void Free(QuillGPUKept.Entry e)
    {
        if (e.mesh != null) DestroyImmediate(e.mesh);
        if (e.lods != null) DestroyImmediate(e.lods);
    }

    // ours from before the reload : back in use , nothing read or built
    bool Restore()
    {
        var e = TakeKept();
        if (e == null) return false;
        if (e.bake != bake || e.mesh == null || e.lods == null) { Free(e); return false; }
        mesh = e.mesh; lods = e.lods; capacity = e.capacity; rangesAt = e.rangesAt; gpuBytes = e.gpuBytes;
        vertexCount = mesh.vertexCount;
        limit = (int)mesh.GetSubMesh(0).indexCount;
        loadMs = 0;
        if (Bind()) return true;
        Unload(); loaded = bake; loadedData = bake.segmentBytes;
        return false;
    }

    void OnValidate()
    {
        if (loaded != bake) Unload();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) SyncCollider(); }; // ( can't add components in OnValidate )
#endif
    }


    private static readonly PerfSampler s_perfPreCull = Perf.Sampler("QuillGPURenderer.OnCameraPreCull", "Rendering");
    void OnCameraPreCull(Camera cam)
    {
        using var _perf = s_perfPreCull.Auto();
        if (this == null || !isActiveAndEnabled || hidden || bake == null || material == null) return;
        if (!SystemInfo.supportsComputeShaders) return;

        if (loaded != bake || loadedData != bake.segmentBytes) Load();
        if (building != null && !Upload())
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) { UnityEditor.SceneView.RepaintAll(); UnityEditor.EditorApplication.QueuePlayerLoopUpdate(); } // still building : edit mode only draws when asked , so ask
#endif
            return;
        }
        if (mesh == null) return;

        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();

        if (!cameraStats.TryGetValue(cam, out var stats))
        {
            var gone = new List<Camera>();
            foreach (var k in cameraStats.Keys) if (k == null) gone.Add(k);
            foreach (var k in gone) cameraStats.Remove(k);
            cameraStats[cam] = stats = new CameraStats();
        }

        ApplyLimit();
        Dispatch(cam);

        Graphics.DrawMesh(mesh, transform.localToWorldMatrix, material, gameObject.layer, cam, slot, props, shadows, receiveShadows);

        var c = cam;
        AsyncGPUReadback.Request(counters, r => OnCounters(r, c));

        stats.ms = (float)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        stats.time = Time.realtimeSinceStartupAsDouble;
    }

    // the brightest directional light that's on ( looked for again every second )
    static Light sunLight;
    static double sunLooked = -10;
    static Light Sun()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (now - sunLooked < 1) return sunLight;
        sunLooked = now;
        sunLight = null;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && l.isActiveAndEnabled && l.shadows != LightShadows.None && (sunLight == null || l.intensity > sunLight.intensity)) sunLight = l;
        return sunLight;
    }

    void Dispatch(Camera cam)
    {
        GeometryUtility.CalculateFrustumPlanes(cam, planeArray);
        for (int i = 0; i < 6; i++) planes[i] = new Vector4(planeArray[i].normal.x, planeArray[i].normal.y, planeArray[i].normal.z, planeArray[i].distance);

        // a stroke out of view matters if its shadow , up to shadowReach long , crosses into it : let each side of the view out toward the sun
        var sun = shadowReach > 0 && shadows != ShadowCastingMode.Off ? Sun() : null;
        if (sun != null) {
            Vector3 fromSun = sun.transform.forward;
            for (int i = 0; i < 6; i++) planes[i].w += Mathf.Max(0, Vector3.Dot(planeArray[i].normal, fromSun)) * shadowReach;
        }

        cull.SetMatrix("_LocalToWorld", transform.localToWorldMatrix);
        cull.SetFloat("_Scale", transform.lossyScale.x);
        cull.SetVectorArray("_Planes", planes);
        cull.SetVector("_CamPos", cam.transform.position);
        cull.SetFloat("_ViewHeightPerMeter", cam.orthographic ? 0 : 2 * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad));
        cull.SetFloat("_OrthoHeight", cam.orthographicSize * 2);
        cull.SetFloat("_MaxError", maxErrorPercent / 100);
        cull.SetFloat("_CullSize", cullPercent / 100);
        cull.SetFloat("_FadeBand", fadeBand);
        cull.SetFloat("_LodBand", lodFadeBand);
        cull.SetInt("_LodCount", bake.lodCount);
        cull.SetInt("_SegmentCount", bake.segmentCount);
        cull.SetInt("_Limit", limit);
        cull.SetInt("_OutBase", indexBase);

        cull.Dispatch(kClear, 1, 1, 1);
        if (bake.clusterCount > 0) cull.Dispatch(kCull, bake.clusterCount, 1, 1);
        cull.Dispatch(kTail, Mathf.Max(1, (limit + 255) / 256), 1, 1);
    }

#if UNITY_EDITOR
    // for the Scene view : clicking on it + its outline ( Editor/QuillGPUSelection )
    public bool CanDraw => mesh != null && cull != null && bake != null;
    public void PickTriangles(Camera cam) => Dispatch(cam);
    public void DrawWith(CommandBuffer cmd, Material with, int pass, MaterialPropertyBlock block = null) => cmd.DrawMesh(mesh, transform.localToWorldMatrix, with, slot, pass, block);
#endif

    // the GPU's counts , a frame or two late : stats , and how many indices the mesh should draw
    readonly Dictionary<Camera, int> needed = new();

    void OnCounters(AsyncGPUReadbackRequest r, Camera cam)
    {
        if (r.hasError || this == null || cam == null) return;
        if (!cameraStats.TryGetValue(cam, out var s)) return;

        var data = r.GetData<uint>();
        s.indices = (int)data[0];
        s.segments = (int)data[1];
        s.clusters = (int)data[2];
        s.overflow = (int)data[3];
        needed[cam] = s.indices;

#if UNITY_EDITOR
        // the mesh grows next frame : the Scene view only draws when something changes , so ask for that frame
        if ( s.overflow > 0 && !Application.isPlaying ) UnityEditor.SceneView.RepaintAll();
#endif
    }

    // biggest need of any camera that drew lately , plus room : grow at once , shrink when well under
    void ApplyLimit()
    {
        int need = 0;
        double now = Time.realtimeSinceStartupAsDouble;
        foreach (var kv in needed)
        {
            if (kv.Key != null && cameraStats.TryGetValue(kv.Key, out var s) && now - s.time < 2) need = Mathf.Max(need, kv.Value);
        }

        int want = Mathf.Min(capacity, need + need / 4 + 3072);
        want -= want % 3;

        if (want > limit || want < limit / 2)
        {
            limit = want;
            mesh.SetSubMesh(slot, new SubMeshDescriptor(indexBase, limit) { bounds = bake.bounds }, NoChecks);
        }
    }

    const MeshUpdateFlags NoChecks = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices |
                                     MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;


    /*
        Load : every LOD of every segment as triangles , from the strokes. Built once on each computer , then kept
        in a cache file ( editor : Library/QuillGPU , game : persistentDataPath/QuillGPU ) named for what it was
        built from : nothing built goes in git or the download , only the strokes. Rebaking makes a new name ,
        so it builds again and the old one is deleted. Read / built on a worker thread , then sent to the GPU
        ( Upload ) a few renderers a frame , so turning lots on doesn't stop everything
    */

    class Built
    {
        // native , not C# arrays : hundreds of MB of those made the garbage collector stop every thread ( main one too )
        public NativeArray<Vert> verts;
        public NativeArray<int> tris;
        public NativeArray<uint> rangeData;
        public int capacity;
        public float ms;
        public bool cached; // read from the cache , not built

        public void Dispose()
        {
            if (verts.IsCreated) verts.Dispose();
            if (tris.IsCreated) tris.Dispose();
            if (rangeData.IsCreated) rangeData.Dispose();
        }
    }

    // a mesh being read / built , and how many renderers want it ( copies of one bake share it ) : freed when they're all done
    class Job
    {
        public Task<Built> task;
        public string file;
        public int users;
    }

    Job building;
    static readonly Dictionary<string, Job> inFlight = new(); // by cache file

    static void Release(Job job)
    {
        if (--job.users > 0) return;
        if (inFlight.TryGetValue(job.file, out var j) && j == job) inFlight.Remove(job.file); // ( renderers loading later read the cache )
        job.task.ContinueWith(t => { if (!t.IsFaulted) t.Result.Dispose(); });
    }
    static int uploadFrame;
    static float uploadTime, uploadMs;
    const float UploadBudgetMs = 4; // GPU uploads a frame , all renderers together ( one always goes , however big )

    void Load()
    {
        Unload();
        loaded = bake;
        loadedData = bake.segmentBytes;
        if (Restore()) return;
        if (shareMesh && TakeSlot()) {
            if (!Bind()) Unload();
            return;
        }
        if (bake.source == null || bake.segmentCount == 0) return;
        var b = bake;
        var q = bake.source;
        string folder = CacheFolder, name = CacheName(b);
        string file = Path.Combine(folder, name + "_" + Fingerprint(b, q) + ".qgpu");
        if (!inFlight.TryGetValue(file, out building) || building.task.IsFaulted)
            inFlight[file] = building = new Job { file = file, task = Task.Run(() => LoadOrBuild(b, q, folder, name, file)) };
        building.users++;
    }

#if UNITY_EDITOR
    static string CacheFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "QuillGPU"));
#else
    static string CacheFolder => Path.Combine(Application.persistentDataPath, "QuillGPU");
#endif

    static string CacheName(QuillGPUBake b)
    {
        var n = b.name.Replace('_', '-'); // ( _ splits the name from the fingerprint )
        foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '-');
        return n;
    }

    // what the mesh is made from : any change = a new cache file. Bump CacheVersion when Build / AddStroke change what they make
    const int CacheVersion = 1;
    static string Fingerprint(QuillGPUBake b, QuillStrokes q)
    {
        var h = new Hash128();
        h.Append(CacheVersion);
        h.Append(b.lodCount); h.Append(b.segmentCount); h.Append(b.radius); h.Append(b.ellipseFlatten);
        Add(ref h, b.lodRadial); Add(ref h, b.segmentBytes); Add(ref h, b.segmentPointBytes); Add(ref h, b.lodStartBytes); Add(ref h, b.keptBytes);
        Add(ref h, q.strokeStarts); Add(ref h, q.strokeCounts); Add(ref h, q.strokeBrushes);
        Add(ref h, q.positions); Add(ref h, q.normals); Add(ref h, q.colors); Add(ref h, q.widths);
        return h.ToString();
    }

    static void Add<T>(ref Hash128 h, T[] a) where T : unmanaged
    {
        h.Append(a == null ? -1 : a.Length);
        if (a != null && a.Length > 0) h.Append(a);
    }

    // worker thread : the cache file , or build it ( then save it , deleting this bake's older ones )
    static Built LoadOrBuild(QuillGPUBake b, QuillStrokes q, string folder, string name, string file)
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            if (File.Exists(file))
            {
                var c = ReadCache(file);
                c.ms = (float)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
                return c;
            }
        }
        catch (System.Exception e) { Debug.LogWarning($"[QuillGPURenderer] couldn't read {file} , building it again : {e.Message}"); }

        var built = Build(b, q);
        try
        {
            Directory.CreateDirectory(folder);
            foreach (var old in Directory.GetFiles(folder, name + "_*.qgpu"))
            {
                var n = Path.GetFileNameWithoutExtension(old);
                if (old != file && n.Substring(0, n.LastIndexOf('_')) == name) File.Delete(old);
            }
            WriteCache(built, file + ".tmp");
            if (File.Exists(file)) File.Delete(file);
            File.Move(file + ".tmp", file);
        }
        catch (System.Exception e) { Debug.LogWarning($"[QuillGPURenderer] couldn't save {file} : {e.Message}"); }
        return built;
    }

    const int CacheMagic = 0x55504751; // "QGPU"

    static void WriteCache(Built b, string path)
    {
        using var f = new FileStream(path, FileMode.Create, FileAccess.Write);
        using (var w = new BinaryWriter(f, System.Text.Encoding.UTF8, true))
        {
            w.Write(CacheMagic); w.Write(b.verts.Length); w.Write(b.tris.Length); w.Write(b.rangeData.Length); w.Write(b.capacity);
        }
        WriteAll(f, MemoryMarshal.AsBytes(b.verts.AsReadOnlySpan()));
        WriteAll(f, MemoryMarshal.AsBytes(b.tris.AsReadOnlySpan()));
        WriteAll(f, MemoryMarshal.AsBytes(b.rangeData.AsReadOnlySpan()));
    }

    static Built ReadCache(string path)
    {
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1); // ( no buffer of its own : ReadAll has one )
        Built b;
        using (var r = new BinaryReader(f, System.Text.Encoding.UTF8, true))
        {
            if (r.ReadInt32() != CacheMagic) throw new IOException("not a quill gpu cache file");
            int nv = r.ReadInt32(), nt = r.ReadInt32(), nr = r.ReadInt32();
            b = new Built { capacity = r.ReadInt32(), cached = true };
            b.verts = new NativeArray<Vert>(nv, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            b.tris = new NativeArray<int>(nt, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            b.rangeData = new NativeArray<uint>(nr, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        }
        try
        {
            ReadAll(f, MemoryMarshal.AsBytes(b.verts.AsSpan()));
            ReadAll(f, MemoryMarshal.AsBytes(b.tris.AsSpan()));
            ReadAll(f, MemoryMarshal.AsBytes(b.rangeData.AsSpan()));
        }
        catch { b.Dispose(); throw; }
        return b;
    }

    // through one small buffer per thread : Mono's Stream.Read / Write ( Span ) make a C# array as big as the span each call ,
    // hundreds of MB , and the garbage collector that sets off stops every thread for ~.3s
    [System.ThreadStatic] static byte[] ioBuffer;

    static void ReadAll(Stream f, System.Span<byte> into)
    {
        var buf = ioBuffer ??= new byte[1 << 20];
        while (into.Length > 0)
        {
            int n = f.Read(buf, 0, Mathf.Min(buf.Length, into.Length));
            if (n <= 0) throw new EndOfStreamException();
            new System.Span<byte>(buf, 0, n).CopyTo(into);
            into = into.Slice(n);
        }
    }

    static void WriteAll(Stream f, System.ReadOnlySpan<byte> from)
    {
        var buf = ioBuffer ??= new byte[1 << 20];
        while (from.Length > 0)
        {
            int n = Mathf.Min(buf.Length, from.Length);
            from.Slice(0, n).CopyTo(buf);
            f.Write(buf, 0, n);
            from = from.Slice(n);
        }
    }

    // worker thread : nothing of Unity's here but the bake + strokes' arrays
    static Built Build(QuillGPUBake bake, QuillStrokes q)
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        var built = new Built();
        var verts = new List<Vert>();
        var tris = new List<int>();
        var rows = new List<int>();
        int L = bake.lodCount;

        // how far along its stroke each point is ( uv.y : 0 at its start , 1 at its end , uv.x goes round it )
        var along = new float[q.positions.Length];
        for (int st = 0; st < q.StrokeCount; st++)
        {
            int f = q.strokeStarts[st], n = q.strokeCounts[st];
            float len = 0;
            for (int i = 1; i < n; i++) len += Vector3.Distance(q.positions[f + i - 1], q.positions[f + i]);
            float d = 0;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) d += Vector3.Distance(q.positions[f + i - 1], q.positions[f + i]);
                along[f + i] = len > 0 ? d / len : 0;
            }
        }

        var rangeData = new uint[bake.segmentCount * L * 2];
        var segs = bake.Segments();
        var segPoints = bake.SegmentPoints();
        var lodStarts = bake.LodStarts();
        var kept = bake.Kept();
        int lod0Indices = 0;

        for (int s = 0; s < bake.segmentCount; s++)
        {
            int a = segPoints[s * 4], b = segPoints[s * 4 + 1];
            int first = segPoints[s * 4 + 2], last = segPoints[s * 4 + 3];
            int stroke = segs[s].stroke;
            var brush = (QuillStrokes.Brush)q.strokeBrushes[stroke];

            for (int l = 0; l < L; l++)
            {
                int k0 = lodStarts[s * L + l], k1 = lodStarts[s * L + l + 1];

                // keeps the same points as the LOD before ( they nest , so same count = same points ) : reuse its triangles
                if (l > 0 && k1 - k0 == k0 - lodStarts[s * L + l - 1])
                {
                    rangeData[(s * L + l) * 2] = rangeData[(s * L + l - 1) * 2];
                    rangeData[(s * L + l) * 2 + 1] = rangeData[(s * L + l - 1) * 2 + 1];
                    continue;
                }

                int start = tris.Count;

                // one painted point past each cut end , so neighbours at another LOD overlap instead of cracking
                rows.Clear();
                if (a > first) rows.Add(a - 1);
                for (int k = k0; k < k1; k++) rows.Add(kept[k]);
                if (b < last) rows.Add(b + 1);

                AddStroke(bake, verts, tris, q, rows, first, last, brush, bake.lodRadial[l], stroke, s * L + l, along); // ( its fade : each LOD has its own , to cross fade )

                rangeData[(s * L + l) * 2] = (uint)start;
                rangeData[(s * L + l) * 2 + 1] = (uint)(tris.Count - start);
                if (l == 0) lod0Indices += tris.Count - start;
            }
        }

        built.capacity = lod0Indices; // the most one frame can draw : everything at LOD 0
        built.verts = new NativeArray<Vert>(verts.ToArray(), Allocator.Persistent);
        built.tris = new NativeArray<int>(tris.ToArray(), Allocator.Persistent);
        built.rangeData = new NativeArray<uint>(rangeData, Allocator.Persistent);
        built.ms = (float)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        return built;
    }

    // main thread : the built mesh + buffers to the GPU. False = not yet ( still building , or this frame's uploads are done )
    bool Upload()
    {
        if (!building.task.IsCompleted) return false;
        if (Time.frameCount != uploadFrame || Time.realtimeSinceStartup - uploadTime > .1f) { uploadFrame = Time.frameCount; uploadTime = Time.realtimeSinceStartup; uploadMs = 0; }
        if (uploadMs > UploadBudgetMs) return false;

        var job = building;
        building = null;
        if (job.task.IsFaulted) { Debug.LogException(job.task.Exception, this); Release(job); return false; }
        if (shareMesh && TakeSlot()) { // ( another copy got here first )
            Release(job);
            return Bind();
        }
        var built = job.task.Result;
        int copies = 1;
        if (shareMesh) {
            copies = 0;
            foreach (var r in sharing) if (r != null && r.bake == bake && r.pool == null) copies++;
            copies = Mathf.Max(1, copies);
        }
        var verts = built.verts;
        var tris = built.tris;
        var rangeData = built.rangeData;
        int L = bake.lodCount;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();

        vertexCount = verts.Length;
        capacity = Mathf.Max(3, built.capacity - built.capacity % 3);

        mesh = new Mesh { name = name + " (quill gpu)", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
        mesh.indexBufferTarget |= GraphicsBuffer.Target.Raw;
        mesh.SetVertexBufferParams(vertexCount, VertexLayout);
        mesh.SetVertexBufferData(verts, 0, 0, vertexCount, 0, NoChecks);
        mesh.SetIndexBufferParams(capacity * copies, IndexFormat.UInt32);
        mesh.bounds = bake.bounds;
        limit = capacity;
        if (copies > 1) mesh.subMeshCount = copies;
        for (int i = 0; i < copies; i++) mesh.SetSubMesh(i, new SubMeshDescriptor(i * capacity, limit) { bounds = bake.bounds }, NoChecks);
        mesh.UploadMeshData(false);

        // every LOD's triangles then the ranges , in the index buffer of a mesh that's never drawn ( one vertex , so it has a vertex buffer )
        rangesAt = tris.Length * 4;
        lods = new Mesh { name = name + " (quill gpu lods)", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
        lods.indexBufferTarget |= GraphicsBuffer.Target.Raw;
        lods.SetVertexBufferParams(1, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3));
        lods.SetIndexBufferParams(tris.Length + rangeData.Length, IndexFormat.UInt32);
        lods.SetIndexBufferData(tris, 0, 0, tris.Length, NoChecks);
        lods.SetIndexBufferData(rangeData.Reinterpret<int>(4), 0, tris.Length, rangeData.Length, NoChecks);
        lods.SetSubMesh(0, new SubMeshDescriptor(0, 0), NoChecks);
        lods.UploadMeshData(true); // ( no CPU copy )

        gpuBytes = (long)vertexCount * VertexBytes + (long)capacity * copies * 4 + (long)tris.Length * 4 + rangeData.Length * 4L +
                   ( bake.segmentBytes.Length + bake.clusterBytes.Length + bake.segmentCount * 4L * L ) * copies;

        if (shareMesh) {
            pools.Add(new Pool { bake = bake, data = bake.segmentBytes, mesh = mesh, lods = lods, slots = new QuillGPURenderer[copies], capacity = capacity, rangesAt = rangesAt, gpuBytes = gpuBytes });
            TakeSlot();
        }

        if (!Bind()) { Release(job); return false; }

        float ms = (float)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        uploadMs += ms;
        loadMs = built.ms + ms; // ( reading or building on its thread + uploading here )
        Release(job);
        return true;
    }

    // the cull pass : our own copy of the compute shader , the bake's small tables , and our meshes' buffers
    bool Bind()
    {
        var shared = Resources.Load<ComputeShader>("QuillGPU/QuillGPUCull");
        if (shared == null)
        {
            Debug.LogWarning("[QuillGPURenderer] Resources/QuillGPU/QuillGPUCull.compute missing", this);
            return false;
        }
        // our own copy : the buffers + uniforms we set stay ours when other renderers set theirs
        cull = Instantiate(shared);
        cull.hideFlags = HideFlags.HideAndDontSave;

        kClear = cull.FindKernel("Clear");
        kCull = cull.FindKernel("Cull");
        kTail = cull.FindKernel("Tail");

        int L = bake.lodCount;
        outIndices = mesh.GetIndexBuffer();
        srcIndices = lods.GetIndexBuffer();
        segments = new GraphicsBuffer(GraphicsBuffer.Target.Structured, bake.segmentCount, 32);
        segments.SetData(bake.segmentBytes);
        clusters = new GraphicsBuffer(GraphicsBuffer.Target.Structured, bake.clusterCount, 32);
        clusters.SetData(bake.clusterBytes);
        lodErrors = new GraphicsBuffer(GraphicsBuffer.Target.Structured, L, 4);
        lodErrors.SetData(bake.lodError);
        counters = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 4, 4);
        fades = new GraphicsBuffer(GraphicsBuffer.Target.Structured, bake.segmentCount * L, 4);

        props ??= new MaterialPropertyBlock();
        props.SetBuffer("_QuillFade", fades);
        props.SetFloat("_QuillFadeOn", 1);

        cull.SetBuffer(kClear, "_Counters", counters);
        cull.SetBuffer(kTail, "_Counters", counters);
        cull.SetBuffer(kTail, "_OutIndices", outIndices);
        cull.SetBuffer(kCull, "_Counters", counters);
        cull.SetBuffer(kCull, "_OutIndices", outIndices);
        cull.SetBuffer(kCull, "_Segments", segments);
        cull.SetBuffer(kCull, "_Clusters", clusters);
        cull.SetBuffer(kCull, "_LodError", lodErrors);
        cull.SetBuffer(kCull, "_SrcIndices", srcIndices);
        cull.SetBuffer(kCull, "_Fade", fades);
        cull.SetInt("_RangesAt", rangesAt);
        return true;
    }

    // 36 bytes : full float position , the rest packed ( same attributes a CurveOptimizedRenderer mesh has )
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct Vert
    {
        public Vector3 pos;
        public sbyte nx, ny, nz, nw;
        public sbyte tx, ty, tz, tw;
        public Color32 color;
        public ushort u, v;     // half
        public Vector2 uv1;     // stroke , stroke / count ( float : stroke ids go past what a half holds )
        public float segment;   // uv2.x : segment * lods + lod , for its fade ( QuillGPUFade.cginc )
    }

    const int VertexBytes = 40;

    static readonly VertexAttributeDescriptor[] VertexLayout = {
        new( VertexAttribute.Position , VertexAttributeFormat.Float32 , 3 ),
        new( VertexAttribute.Normal , VertexAttributeFormat.SNorm8 , 4 ),
        new( VertexAttribute.Tangent , VertexAttributeFormat.SNorm8 , 4 ),
        new( VertexAttribute.Color , VertexAttributeFormat.UNorm8 , 4 ),
        new( VertexAttribute.TexCoord0 , VertexAttributeFormat.Float16 , 2 ),
        new( VertexAttribute.TexCoord1 , VertexAttributeFormat.Float32 , 2 ),
        new( VertexAttribute.TexCoord2 , VertexAttributeFormat.Float32 , 1 ),
    };

    static sbyte S8(float f) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 127);

    void Unload()
    {
        outIndices?.Dispose(); srcIndices?.Dispose(); segments?.Dispose(); clusters?.Dispose(); // ( the meshes' buffers : just our handles )
        lodErrors?.Dispose(); counters?.Dispose(); fades?.Dispose();
        LeaveSlot();
        outIndices = srcIndices = segments = clusters = lodErrors = counters = fades = null;

        if (mesh != null)
        {
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }
        if (lods != null)
        {
            if (Application.isPlaying) Destroy(lods); else DestroyImmediate(lods);
        }
        lods = null;

        if (cull != null)
        {
            if (Application.isPlaying) Destroy(cull); else DestroyImmediate(cull);
        }

        mesh = null;
        cull = null;
        loaded = null;
        loadedData = null;
        if (building != null) Release(building); // ( one still going finishes on its own , then is freed )
        building = null;
        needed.Clear();
        vertexCount = capacity = limit = 0;
    }

    // rings round the given painted points , same shapes as CurveOptimizedRenderer ( ribbon / tube / ellipse / square )
    static void AddStroke(QuillGPUBake bake, List<Vert> verts, List<int> tris, QuillStrokes q, List<int> pts, int first, int last, QuillStrokes.Brush brush, int radial, int stroke, int segment, float[] along)
    {
        if (pts.Count < 2) return;

        bool ribbon = brush == QuillStrokes.Brush.Ribbon;
        bool square = brush == QuillStrokes.Brush.Cube;
        float flatten = brush == QuillStrokes.Brush.Ellipse ? bake.ellipseFlatten : 1;
        int across = ribbon ? 2 : square ? 8 : radial + 1;
        int baseVert = verts.Count;
        float r = bake.radius;

        foreach (int i in pts)
        {
            Vector3 p = q.positions[i];
            Vector3 fwd = q.positions[Mathf.Min(i + 1, last)] - q.positions[Mathf.Max(i - 1, first)];
            fwd = fwd.sqrMagnitude > 1e-14f ? fwd.normalized : q.positions[last] - q.positions[first];
            fwd = fwd.sqrMagnitude > 1e-14f ? fwd.normalized : Vector3.forward;

            Vector3 up = q.normals[i];
            if (up.sqrMagnitude < 1e-12f || Mathf.Abs(Vector3.Dot(up.normalized, fwd)) > .999f)
            {
                up = Mathf.Abs(fwd.y) > .99f ? Vector3.forward : Vector3.up;
            }

            Vector3 rit = Vector3.Cross(up, fwd).normalized;
            up = Vector3.Cross(fwd, rit);
            float w = q.widths[i] * r * (ribbon ? 2 : 1); // Quill's width is half across : a ribbon here is the whole width

            for (int j = 0; j < across; j++)
            {
                float a = (float)j / (across - 1);
                Vector3 pos, normal;

                if (ribbon)
                {
                    normal = up;
                    pos = p + rit * (a - .5f) * w;
                }
                else if (square)
                {
                    int face = j / 2;
                    float corner = (face + j % 2) * Mathf.PI * .5f + Mathf.PI * .25f;
                    float faceAngle = face * Mathf.PI * .5f + Mathf.PI * .5f;
                    pos = p + (rit * Mathf.Cos(corner) + up * Mathf.Sin(corner)) * w * 1.41421356f;
                    normal = rit * Mathf.Cos(faceAngle) + up * Mathf.Sin(faceAngle);
                }
                else
                {
                    float angle = a * Mathf.PI * 2;
                    pos = p + (rit * Mathf.Cos(angle) + up * Mathf.Sin(angle) * flatten) * w;
                    normal = (rit * Mathf.Cos(angle) * flatten + up * Mathf.Sin(angle)).normalized;
                }

                verts.Add(new Vert
                {
                    pos = pos,
                    nx = S8(normal.x),
                    ny = S8(normal.y),
                    nz = S8(normal.z),
                    nw = 0,
                    tx = S8(fwd.x),
                    ty = S8(fwd.y),
                    tz = S8(fwd.z),
                    tw = 127,
                    color = q.colors[i],
                    u = Mathf.FloatToHalf(a),
                    v = Mathf.FloatToHalf(along[i]),
                    uv1 = new Vector2(stroke, (float)stroke / Mathf.Max(1, q.StrokeCount)),
                    segment = segment,
                });
            }
        }

        // tube outsides face out with this order , a ribbon's up side needs it the other way
        for (int row = 0; row < pts.Count - 1; row++)
        {
            for (int j = 0; j < across - 1; j++)
            {
                if (square && j % 2 == 1) continue; // between two faces : same spot

                int id1 = baseVert + row * across + j;
                int id2 = id1 + 1;
                int id3 = id1 + across;
                int id4 = id3 + 1;

                if (!ribbon)
                {
                    tris.Add(id1); tris.Add(id2); tris.Add(id4);
                    tris.Add(id1); tris.Add(id4); tris.Add(id3);
                }
                else
                {
                    tris.Add(id1); tris.Add(id4); tris.Add(id2);
                    tris.Add(id1); tris.Add(id3); tris.Add(id4);
                }
            }
        }
    }


    // the rings drawn for each segment at one LOD ( same points + overlap as Load ; whole : each stroke's segments as one ) , for drawn-surface
    // collision : onSegment( segment , brush , rings across , starts the stroke , ends the stroke , ring positions row by row )
    public static void DrawnSegments(QuillGPUBake from, int lod, float minStrokeSize, bool whole, System.Action<int, QuillStrokes.Brush, int, bool, bool, List<Vector3>> onSegment)
    {
        var q = from.source;
        int L = from.lodCount;
        int l = Mathf.Clamp(lod, 0, L - 1);
        var segs = from.Segments();
        var segPoints = from.SegmentPoints();
        var lodStarts = from.LodStarts();
        var kept = from.Kept();
        var along = new float[q.positions.Length];
        var pos = new List<Vector3>();
        var rows = new List<int>();
        var verts = new List<Vert>();
        var tris = new List<int>();

        for (int s = 0; s < from.segmentCount; s++)
        {
            if (segs[s].strokeSize < minStrokeSize) continue;
            int a = segPoints[s * 4], b = segPoints[s * 4 + 1];
            int first = segPoints[s * 4 + 2], last = segPoints[s * 4 + 3];
            var brush = (QuillStrokes.Brush)q.strokeBrushes[segs[s].stroke];

            rows.Clear();
            if (whole)
            {
                if (a > first) continue; // its stroke's first segment does the whole stroke
                for (int s2 = s; s2 < from.segmentCount && segs[s2].stroke == segs[s].stroke; s2++)
                    for (int k = lodStarts[s2 * L + l]; k < lodStarts[s2 * L + l + 1]; k++)
                        if (rows.Count == 0 || rows[^1] != kept[k]) rows.Add(kept[k]);
            }
            else
            {
                if (a > first) rows.Add(a - 1);
                for (int k = lodStarts[s * L + l]; k < lodStarts[s * L + l + 1]; k++) rows.Add(kept[k]);
                if (b < last) rows.Add(b + 1);
            }

            verts.Clear(); tris.Clear();
            AddStroke(from, verts, tris, q, rows, first, last, brush, from.lodRadial[l], segs[s].stroke, s, along);
            if (verts.Count == 0) continue;

            pos.Clear();
            foreach (var v in verts) pos.Add(v.pos);
            int across = brush == QuillStrokes.Brush.Ribbon ? 2 : brush == QuillStrokes.Brush.Cube ? 8 : from.lodRadial[l] + 1;
            onSegment(s, brush, across, whole || a == first, whole || b == last, pos);
        }
    }


    /*
        Bake
    */

    [EasyButtons.Button("Bake")]
    public void Bake()
    {
#if UNITY_EDITOR
        if ( quill == null ) {
            Debug.LogWarning( "[QuillGPURenderer] no quill strokes to bake" , this );
            return;
        }

        string path = bake != null ? UnityEditor.AssetDatabase.GetAssetPath( bake ) : null;
        if ( string.IsNullOrEmpty( path ) ) {
            string dir = System.IO.Path.GetDirectoryName( UnityEditor.AssetDatabase.GetAssetPath( quill ) );
            path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath( dir + "/" + name + "_gpu.asset" );
        }

        var t0 = System.Diagnostics.Stopwatch.StartNew();
        var settings = new QuillGPUBake.Settings {
            maxSegmentPoints = maxSegmentPoints , lodCount = lodCount , lod0Error = lod0Error ,
            nearRadial = nearRadialSegments , farRadial = farRadialSegments , radius = radius , ellipseFlatten = ellipseFlatten ,
        };

        // strokes from a .gpstrokes : baked inside its import ( Library , not git : other machines bake it themselves )
        var imported = GPStrokesImporter.Bake( quill , settings , collision , CollisionSettings() );
        if ( imported != null ) {
            bake = imported;
            SyncCollider();
            UnityEditor.EditorUtility.SetDirty( this );
            Debug.Log( $"[QuillGPURenderer] baked {bake.strokeCount:N0} strokes -> {bake.segmentCount:N0} segments in {t0.ElapsedMilliseconds} ms , inside {UnityEditor.AssetDatabase.GetAssetPath( quill )}" , this );
            return;
        }

        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<QuillGPUBake>( path );
        bool isNew = asset == null;
        if ( isNew ) asset = ScriptableObject.CreateInstance<QuillGPUBake>();

        asset.Build( quill , settings );

        if ( isNew ) UnityEditor.AssetDatabase.CreateAsset( asset , path );
        UnityEditor.EditorUtility.SetDirty( asset );
        UnityEditor.AssetDatabase.SaveAssetIfDirty( asset );

        bake = asset;
        if (collision) QuillGPUCollision.BakeInto(asset, CollisionSettings());
        RecookColliders(asset);
        SyncCollider();
        Unload(); // load the new one next frame
        UnityEditor.EditorUtility.SetDirty( this );

        Debug.Log( $"[QuillGPURenderer] baked {asset.strokeCount:N0} strokes -> {asset.segmentCount:N0} segments , {asset.clusterCount:N0} clusters , " +
                   $"{asset.LevelCount} bvh levels , {asset.keptPoints:N0} points over {asset.lodCount} LODs in {t0.ElapsedMilliseconds} ms -> {path}" , this );
#endif
    }
}
