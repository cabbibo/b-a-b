using UnityEngine;
using System.Collections;
using UnityEditor;
using MagicCurve;

[CustomEditor(typeof(CurvesOnCurve)), CanEditMultipleObjects]
public class CurvesOnCurveEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        if(GUILayout.Button("Save Mesh"))
        {
            foreach (Object t in targets)
            {
                SaveMesh((CurvesOnCurve)t);
            }
            AssetDatabase.SaveAssets();
        }
    }

    static void SaveMesh(CurvesOnCurve curve)
    {
        MeshFilter filter = curve.GetComponent<MeshFilter>();
        Mesh m = filter != null ? filter.sharedMesh : null;
        if (m == null)
        {
            Debug.LogWarning("CurvesOnCurve: no mesh to save on " + curve.name, curve);
            return;
        }

        Mesh existing = string.IsNullOrEmpty(curve.savedMeshPath)
            ? null
            : AssetDatabase.LoadAssetAtPath<Mesh>(curve.savedMeshPath);

        if (existing != null)
        {
            // Overwrite in place so anything referencing the asset keeps pointing at it.
            if (m != existing)
            {
                string assetName = existing.name;
                EditorUtility.CopySerialized(m, existing);
                existing.name = assetName;
                existing.hideFlags = HideFlags.None;
            }
            EditorUtility.SetDirty(existing);
            Debug.Log("Overwrote " + curve.savedMeshPath, existing);
        }
        else
        {
            // Save a copy: the live mesh is a reused DontSave mesh owned by the component.
            string path = "Assets/Plugins/Curves/SavedMeshes/CurvesOnCurve_" + Random.Range(0, 12141414) + ".asset";
            existing = Object.Instantiate(m);
            existing.name = System.IO.Path.GetFileNameWithoutExtension(path);
            existing.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(existing, path);

            Undo.RecordObject(curve, "Save CurvesOnCurve Mesh");
            curve.savedMeshPath = path;
            EditorUtility.SetDirty(curve);
            Debug.Log("Created " + path, existing);
        }

        // Point the filter at the saved asset so the scene references it.
        Undo.RecordObject(filter, "Save CurvesOnCurve Mesh");
        filter.sharedMesh = existing;
        EditorUtility.SetDirty(filter);
    }
}
