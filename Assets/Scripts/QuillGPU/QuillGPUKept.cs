using System.Collections.Generic;
using UnityEngine;

// QuillGPURenderer's meshes , held through a domain reload ( a recompile ) : a hidden object survives it , and meshes do ,
// so each renderer takes its own back after instead of reading + uploading it all again ( the temple blinking out )
public class QuillGPUKept : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public int owner;        // the renderer's instance id ( the same after the reload )
        public QuillGPUBake bake;
        public Mesh mesh, lods;
        public int capacity, rangesAt;
        public long gpuBytes;
    }

    public List<Entry> entries = new();
}
