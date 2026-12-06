using UnityEngine;

// A CurveOptimizedRenderer's chunks saved out ( its Bake button ), so it loads these instead of
// rebuilding from the curve / Quill strokes every time. The meshes are sub assets of this one.
public class CurveOptimizedBake : ScriptableObject
{
    public int lodCount;

    // chunk c's LOD l is meshes[ c * lodCount + l ]
    public Mesh[] meshes;

    public int fullResTriangles;

    public int ChunkCount => lodCount == 0 || meshes == null ? 0 : meshes.Length / lodCount;
}
