#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

/*
 * .gpstrokes : one Blender Grease Pencil object's strokes , written by Assets/.BlenderFiles/gp_export_strokes.py
 * ( with the Quill normals + brushes gp_to_mesh_lod.py stamped on them ) -> QuillStrokes , for QuillGPURenderer.
 *
 * Points are in the GP object's local space , the same space as its <name>_LOD0 mesh in the FBX ,
 * so put the renderer where that LOD0 mesh is and they line up.
 *
 *   'GPS1' , int strokes , int points
 *   per stroke : int count , int brush
 *   per point  : position 3 , quill normal 3 , rgb 3 , opacity , radius
 *   LOD0 mesh bounds : min 3 , max 3
 *
 * GPU Bake on : the QuillGPUBake ( + its collision mesh ) is made here too , inside the import , so it lives in Library
 * and never in git : pull the strokes ( + this .meta , which keeps the settings ) and Unity bakes them on its own.
 * Changing the bake code : bump QuillGPUBake.Version and every one bakes again.
 * ( in Scripts , not Editor , so QuillGPURenderer's Bake button can reach it )
 */
[ScriptedImporter(2 + QuillGPUBake.Version, "gpstrokes")]
public class GPStrokesImporter : ScriptedImporter
{
    const int PointFloats = 11;

    public bool gpuBake;
    public QuillGPUBake.Settings bakeSettings = new QuillGPUBake.Settings { maxSegmentPoints = 32, lodCount = 6, lod0Error = .0005f, nearRadial = 6, farRadial = 3, radius = 1, ellipseFlatten = .35f };
    public bool collision = true;
    public QuillGPUCollision.Settings collisionSettings = new QuillGPUCollision.Settings { mode = QuillGPUCollision.Mode.DrawnDecimated, sides = 4, thickness = 1 };

    // the bake inside a .gpstrokes import ( null if it's off , or q isn't one )
    public static QuillGPUBake BakeOf(QuillStrokes q) =>
        q == null ? null : AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(q)).OfType<QuillGPUBake>().FirstOrDefault();

    // GPU Bake on with these settings ( null : keep the bake's ) , baked again now : the bake inside , or null if q isn't from a .gpstrokes
    public static QuillGPUBake Bake(QuillStrokes q, QuillGPUBake.Settings? s, bool collision, QuillGPUCollision.Settings cs)
    {
        string path = q == null ? null : AssetDatabase.GetAssetPath(q);
        if (string.IsNullOrEmpty(path) || !(AssetImporter.GetAtPath(path) is GPStrokesImporter imp)) return null;
        imp.gpuBake = true;
        if (s != null) imp.bakeSettings = s.Value;
        imp.collision = collision;
        imp.collisionSettings = cs;
        EditorUtility.SetDirty(imp);
        AssetDatabase.WriteImportSettingsIfDirty(path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return BakeOf(q);
    }

    // baked again ( Bake , a pull , a Version bump ) : the colliders on its bake take the new mesh to PhysX
    class Reimported : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!imported.Any(p => p.EndsWith(".gpstrokes"))) return;
            foreach (var r in Object.FindObjectsByType<QuillGPURenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.quill != null && imported.Contains(AssetDatabase.GetAssetPath(r.quill))) r.SyncCollider(true);
        }
    }

    public override void OnImportAsset(AssetImportContext ctx)
    {
        var strokes = ScriptableObject.CreateInstance<QuillStrokes>();
        ctx.AddObjectToAsset("strokes", strokes);
        ctx.SetMainObject(strokes);

        using var bin = new BinaryReader(File.OpenRead(ctx.assetPath));

        if (new string(bin.ReadChars(4)) != "GPS1")
        {
            ctx.LogImportError("[GPStrokesImporter] " + ctx.assetPath + " isn't a .gpstrokes file");
            return;
        }

        int strokeCount = bin.ReadInt32();
        int pointCount = bin.ReadInt32();

        strokes.layerNames = new[] { Path.GetFileNameWithoutExtension(ctx.assetPath) };
        strokes.strokeStarts = new int[strokeCount];
        strokes.strokeCounts = new int[strokeCount];
        strokes.strokeBrushes = new int[strokeCount];
        strokes.strokeLayers = new int[strokeCount];
        strokes.positions = new Vector3[pointCount];
        strokes.normals = new Vector3[pointCount];
        strokes.colors = new Color[pointCount];
        strokes.widths = new float[pointCount];

        int start = 0;
        for (int s = 0; s < strokeCount; s++)
        {
            strokes.strokeStarts[s] = start;
            strokes.strokeCounts[s] = bin.ReadInt32();
            strokes.strokeBrushes[s] = bin.ReadInt32();
            start += strokes.strokeCounts[s];
        }

        var b = new Bounds();
        for (int i = 0; i < pointCount; i++)
        {
            // Blender ( right handed , z up ) -> Unity , the same way the FBX import turns the LOD meshes
            var p = new Vector3(bin.ReadSingle(), bin.ReadSingle(), bin.ReadSingle());
            var n = new Vector3(bin.ReadSingle(), bin.ReadSingle(), bin.ReadSingle());
            strokes.positions[i] = new Vector3(-p.x, p.z, -p.y);
            strokes.normals[i] = new Vector3(-n.x, n.z, -n.y);
            // Blender's colors are linear , its FBX export writes them sRGB ( which the shaders expect ) : same here
            var c = new Color(bin.ReadSingle(), bin.ReadSingle(), bin.ReadSingle()).gamma;
            c.a = bin.ReadSingle();
            strokes.colors[i] = c;
            strokes.widths[i] = bin.ReadSingle(); // GP radius = Quill's half width

            if (i == 0) b = new Bounds(strokes.positions[0], Vector3.zero); else b.Encapsulate(strokes.positions[i]);
        }
        strokes.bounds = b;

        if (gpuBake) AddBake(ctx, strokes);
    }

    void AddBake(AssetImportContext ctx, QuillStrokes strokes)
    {
        string name = Path.GetFileNameWithoutExtension(ctx.assetPath);
        var bake = ScriptableObject.CreateInstance<QuillGPUBake>();
        bake.name = name + "_gpu"; // ( QuillGPURenderer's cache file is named after it )
        bake.Build(strokes, bakeSettings);
        ctx.AddObjectToAsset("bake", bake);

        if (!collision) return;
        var mesh = QuillGPUCollision.Build(bake, collisionSettings, name + "_gpu collision");
        QuillGPUCollision.Readable(mesh, false); // ( PhysX only : a build keeps no CPU copy )
        bake.collisionMesh = mesh;
        bake.collisionSettings = collisionSettings;
        ctx.AddObjectToAsset("collision", mesh);
    }
}
#endif
