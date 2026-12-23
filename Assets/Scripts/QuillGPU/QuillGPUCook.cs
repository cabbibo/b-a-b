using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

/*

    Cooks collision meshes for PhysX on worker threads ( Physics.BakeMesh ) , so a MeshCollider turned on after
    takes ~1ms instead of freezing the main thread while it cooks ( ~.6ms per 1000 triangles , the Maze ~.5s ).
    QuillGPURenderer.SyncCollider keeps its collider off till its mesh is cooked , then turns it on.

    Editor only : builds have them cooked already ( Player Settings > Prebake Collision Meshes ).
    Cooked data lives on the loaded mesh , so a hidden QuillGPUCooked holds every cooked mesh : Unity can't unload
    them between scenes + play mode , and it lasts through recompiles ( nothing cooks again till the editor restarts or a mesh changes ).

*/
public static class QuillGPUCook
{
#if UNITY_EDITOR
    static QuillGPUCooked kept;
    static readonly List<Mesh> waiting = new();   // next job
    static readonly List<Mesh> cooking = new();   // this job
    static readonly HashSet<QuillGPURenderer> renderers = new(); // to sync when their mesh is cooked
    static NativeArray<int> ids;
    static JobHandle job;

    struct Cook : IJobParallelFor
    {
        [ReadOnly] public NativeArray<int> ids;
        public void Execute(int i) => Physics.BakeMesh(ids[i], false); // ( same cooking options a MeshCollider has by default )
    }

    static QuillGPUCook()
    {
        UnityEditor.EditorApplication.update += Update;
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Finish;
    }

    // the hidden list ( found again after a recompile )
    static List<Mesh> Cooked
    {
        get
        {
            if (kept == null) foreach (var k in Resources.FindObjectsOfTypeAll<QuillGPUCooked>()) kept = k;
            if (kept == null)
            {
                kept = ScriptableObject.CreateInstance<QuillGPUCooked>();
                kept.hideFlags = HideFlags.HideAndDontSave;
            }
            return kept.meshes;
        }
    }

    // cooked ? if not : starts cooking it ( r.SyncCollider() is called again when it's done )
    public static bool Ready(Mesh mesh, QuillGPURenderer r)
    {
        if (Cooked.Contains(mesh)) return true;
        renderers.Add(r);
        if (!waiting.Contains(mesh) && !cooking.Contains(mesh)) waiting.Add(mesh);
        return false;
    }

    // its triangles changed : cook it again
    public static void Forget(Mesh mesh) { if (mesh != null) Cooked.Remove(mesh); }

    static void Update()
    {
        if (ids.IsCreated)
        {
            if (!job.IsCompleted) return;
            Finish();
            var sync = new List<QuillGPURenderer>(renderers);
            renderers.Clear();
            foreach (var r in sync) if (r != null) r.SyncCollider();
        }

        if (waiting.Count == 0) return;
        cooking.AddRange(waiting);
        waiting.Clear();
        ids = new NativeArray<int>(cooking.Count, Allocator.Persistent);
        for (int i = 0; i < cooking.Count; i++) ids[i] = cooking[i].GetInstanceID();
        job = new Cook { ids = ids }.Schedule(cooking.Count, 1); // one mesh per worker at a time
    }

    static void Finish()
    {
        if (!ids.IsCreated) return;
        job.Complete();
        ids.Dispose();
        foreach (var m in cooking) if (m != null && !Cooked.Contains(m)) Cooked.Add(m);
        cooking.Clear();
    }
#else
    public static bool Ready(Mesh mesh, QuillGPURenderer r) => true;
    public static void Forget(Mesh mesh) { }
#endif
}
