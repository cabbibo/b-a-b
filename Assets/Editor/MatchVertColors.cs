using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Hierarchy right click > Match Vert Colors To Neighbors > Copy To New Mesh Asset / Write To Local Mesh

    For something dropped in among meshes that already have vertex colors ( a new rock in a painted pile ) :
    every vertex of the selected meshes takes the color of the nearest colored vertex on the other meshes
    under the same parent ( in the world, so it lines up with what's around it ).

        - select several : each looks at its own parent's other meshes, never at the selected ones
        - the original's never touched : a colored copy's swapped onto the MeshFilter ( undoable ) , either
            Copy To New Mesh Asset : saved as "<mesh> Colored.asset" beside the original mesh ( or the scene ,
                                     for Unity's built in ones like the Cube )
            Write To Local Mesh    : no file , the mesh lives in the scene
          running it again on one of those copies just updates it
        - the editor can read meshes without Read/Write on , so import settings don't matter

*/
public static class MatchVertColors
{
    // from the hierarchy's right click, Unity calls this once per selected object : only run once, for all of them
    static bool pending;
    static bool toAsset;

    [MenuItem("GameObject/Match Vert Colors To Neighbors/Copy To New Mesh Asset", false, 23)]
    static void MatchToAsset(MenuCommand command) { Match(true); }

    [MenuItem("GameObject/Match Vert Colors To Neighbors/Write To Local Mesh", false, 24)]
    static void MatchToLocal(MenuCommand command) { Match(false); }

    static void Match(bool asset)
    {
        if (pending)
        {
            return;
        }

        pending = true;
        toAsset = asset;

        EditorApplication.delayCall += () =>
        {
            pending = false;
            MatchSelection();
        };
    }

    [MenuItem("GameObject/Match Vert Colors To Neighbors/Copy To New Mesh Asset", true)]
    [MenuItem("GameObject/Match Vert Colors To Neighbors/Write To Local Mesh", true)]
    static bool CanMatch()
    {
        return Selection.gameObjects.Any(g => g.GetComponentsInChildren<MeshFilter>(true).Length > 0);
    }

    static void MatchSelection()
    {
        var selected = Selection.gameObjects;
        var targets = selected.SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true))
                              .Where(f => f.sharedMesh != null).Distinct().ToList();

        // grid of neighbor colors per parent, so several picked from one pile only build it once
        var grids = new Dictionary<Transform, ColorGrid>();

        foreach (var f in targets)
        {
            // the parent of the selected object it came from
            Transform parent = selected.First(s => f.transform.IsChildOf(s.transform)).transform.parent;

            if (parent == null)
            {
                Debug.LogWarning("[Match Vert Colors] " + f.name + " has no parent to match to", f);
                continue;
            }

            if (!grids.TryGetValue(parent, out var grid))
            {
                grid = new ColorGrid(parent.GetComponentsInChildren<MeshFilter>(true)
                    .Where(n => !selected.Any(s => n.transform.IsChildOf(s.transform))));
                grids[parent] = grid;
            }

            if (grid.count == 0)
            {
                Debug.LogWarning("[Match Vert Colors] nothing else under " + parent.name + " has vertex colors", parent);
                continue;
            }

            var verts = f.sharedMesh.vertices;
            var colors = new Color[verts.Length];

            for (int i = 0; i < verts.Length; i++)
            {
                colors[i] = grid.Nearest(f.transform.TransformPoint(verts[i]));
            }

            Save(f, colors);
        }
    }

    static void Save(MeshFilter f, Color[] colors)
    {
        var src = f.sharedMesh;
        string srcPath = AssetDatabase.GetAssetPath(src);

        // already one of ours ( a saved copy , or a local one with no file ) : just update it
        if (srcPath.EndsWith(" Colored.asset") || (string.IsNullOrEmpty(srcPath) && src.name.EndsWith(" Colored")))
        {
            Undo.RecordObject(src, "Match Vert Colors");
            src.colors = colors;
            EditorUtility.SetDirty(src);
            if (!string.IsNullOrEmpty(srcPath)) AssetDatabase.SaveAssets();
            else UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(f.gameObject.scene);
            Debug.Log("[Match Vert Colors] updated " + src.name, src);
            return;
        }

        var mesh = Object.Instantiate(src);
        mesh.name = src.name + " Colored";
        mesh.colors = colors;

        string saved = "in the scene";

        if (toAsset)
        {
            // beside the original , unless it's one of Unity's built in ones ( not in Assets )
            string folder = srcPath.StartsWith("Assets/") ? Path.GetDirectoryName(srcPath)
                          : !string.IsNullOrEmpty(f.gameObject.scene.path) ? Path.GetDirectoryName(f.gameObject.scene.path)
                          : "Assets";

            string safe = string.Join("_", src.name.Split(Path.GetInvalidFileNameChars()));
            saved = AssetDatabase.GenerateUniqueAssetPath(folder.Replace('\\', '/') + "/" + safe + " Colored.asset");
            AssetDatabase.CreateAsset(mesh, saved);
            AssetDatabase.SaveAssets();
        }

        Undo.RecordObject(f, "Match Vert Colors");
        f.sharedMesh = mesh;

        Debug.Log("[Match Vert Colors] " + f.name + " : " + colors.Length + " verts colored , saved " + saved, mesh);
    }


    // every colored vertex of the neighbors in world space, bucketed so the nearest is quick to find
    class ColorGrid
    {
        public int count;

        readonly Dictionary<Vector3Int, List<int>> cells = new Dictionary<Vector3Int, List<int>>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly float size = 1;

        public ColorGrid(IEnumerable<MeshFilter> neighbors)
        {
            var bounds = new Bounds();

            foreach (var n in neighbors)
            {
                var m = n.sharedMesh;
                if (m == null) continue;

                var c = m.colors;
                if (c.Length == 0) continue;

                var v = m.vertices;

                for (int i = 0; i < v.Length; i++)
                {
                    var p = n.transform.TransformPoint(v[i]);
                    if (points.Count == 0) bounds = new Bounds(p, Vector3.zero); else bounds.Encapsulate(p);
                    points.Add(p);
                    colors.Add(c[i]);
                }
            }

            count = points.Count;
            if (count == 0) return;

            // about 8 points a cell if they filled the box
            float volume = Mathf.Max(bounds.size.x, .001f) * Mathf.Max(bounds.size.y, .001f) * Mathf.Max(bounds.size.z, .001f);
            size = Mathf.Max(Mathf.Pow(volume * 8 / count, 1f / 3f), .0001f);

            for (int i = 0; i < count; i++)
            {
                var key = Cell(points[i]);
                if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<int>();
                list.Add(i);
            }
        }

        Vector3Int Cell(Vector3 p)
        {
            return new Vector3Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.y / size), Mathf.FloorToInt(p.z / size));
        }

        // shells of cells outward till one's found and the next shell can't be any closer
        public Color Nearest(Vector3 p)
        {
            var center = Cell(p);
            int best = -1;
            float bestD = float.MaxValue;

            for (int r = 0; r < 24; r++)
            {
                if (best >= 0 && (r - 1) * size * (r - 1) * size > bestD) break;

                for (int x = -r; x <= r; x++)
                    for (int y = -r; y <= r; y++)
                        for (int z = -r; z <= r; z++)
                        {
                            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y), Mathf.Abs(z)) != r) continue;
                            if (!cells.TryGetValue(center + new Vector3Int(x, y, z), out var list)) continue;

                            foreach (int i in list)
                            {
                                float d = (points[i] - p).sqrMagnitude;
                                if (d < bestD) { bestD = d; best = i; }
                            }
                        }
            }

            // far from everything : just check them all
            if (best < 0)
            {
                for (int i = 0; i < count; i++)
                {
                    float d = (points[i] - p).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = i; }
                }
            }

            return colors[best];
        }
    }
}
