using UnityEngine;
using System.Collections;
using UnityEditor;

[CustomEditor(typeof(CrystalCutter)), CanEditMultipleObjects]
public class CrystalCutterEditor : Editor
{
    public override void OnInspectorGUI()
    {
        CrystalCutter myTarget = (CrystalCutter)target;

        DrawDefaultInspector();

        if(GUILayout.Button("DoPlaneCut"))
        {
            myTarget.DoPlaneCut();
        }

        if(GUILayout.Button("Save To New Mesh And Game Object"))
        {
            SaveToNewMeshAndGameObject(targets);
        }

    }

    /*
        The cut crystal as it is now : a copy of its mesh ( saved with the scene, no asset file ) on a plain
        new game object ( just a mesh filter + a copy of the renderer, same material etc ) in the same spot,
        same parent. The crystal cutter one is left as it was.
        Crystal clusters use it too ( targets : the selected cutters / clusters )
    */
    public static void SaveToNewMeshAndGameObject(Object[] targets)
    {
        var made = new System.Collections.Generic.List<Object>();

        foreach (var t in targets)
        {
            var cutter = (Component)t;
            var filter = cutter.GetComponent<MeshFilter>();
            var renderer = cutter.GetComponent<MeshRenderer>();

            if (filter == null || filter.sharedMesh == null)
            {
                Debug.LogWarning("[Crystal Cutter] " + cutter.name + " has no cut mesh to save", cutter);
                continue;
            }

            // a copy, so it's its own thing ( the cutter's is rebuilt / thrown away, and might be DontSave )
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = cutter.name + " Crystal";
            mesh.hideFlags = HideFlags.None;
            mesh.RecalculateBounds();

            // the new one : where the old one is, nothing but the mesh + renderer
            var src = cutter.gameObject;
            var go = new GameObject(src.name + " (Saved)");
            go.layer = src.layer;
            go.tag = src.tag;
            GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(src));

            go.transform.SetParent(src.transform.parent, false);
            go.transform.localPosition = src.transform.localPosition;
            go.transform.localRotation = src.transform.localRotation;
            go.transform.localScale = src.transform.localScale;
            go.transform.SetSiblingIndex(src.transform.GetSiblingIndex() + 1);

            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            if (renderer != null)
            {
                // materials, shadows, probes etc all as they were
                EditorUtility.CopySerialized(renderer, go.AddComponent<MeshRenderer>());
            }

            Undo.RegisterCreatedObjectUndo(go, "Save Crystal To New Game Object");
            made.Add(go);

            Debug.Log("[Crystal Cutter] Made " + go.name, go);
        }

        if (made.Count > 0)
        {
            Selection.objects = made.ToArray();
        }
    }
}
