using UnityEngine;

// The strokes out of a Quill export ( Quill.qbin + the Quill.json next to it ), read by
// QuillImporter when the .qbin comes into the project. Drop it into a CurveOptimizedRenderer
// ( source : Quill ) to draw it with near / far LOD.
public class QuillStrokes : ScriptableObject
{
    // Quill's brush numbers ( "capped" brushes are the same, just with 0 width at the ends )
    public enum Brush { Ribbon = 1, Cylinder = 2, Ellipse = 3, Cube = 4 }

    public string[] layerNames;

    // per stroke : which points are its, what brush, what layer
    public int[] strokeStarts;
    public int[] strokeCounts;
    public int[] strokeBrushes;
    public int[] strokeLayers;

    // per point, already in Unity space ( scaled, mirrored, layer transforms applied )
    public Vector3[] positions;
    public Vector3[] normals;
    public Color[]   colors; // rgb + opacity
    public float[]   widths;

    public Bounds bounds;

    public int StrokeCount => strokeStarts == null ? 0 : strokeStarts.Length;
}
