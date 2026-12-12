using UnityEngine;
using UnityEditor;

public class AssignMaterialToAllChildren : EditorWindow
{
    private Material material;

    [MenuItem( "Tools/Assign Material To Children" )]
    private static void Init()
    {
        var window = (AssignMaterialToAllChildren)GetWindow( typeof(AssignMaterialToAllChildren) );
        window.Show();
    }

    private void OnGUI()
    {

        material = (Material)EditorGUILayout.ObjectField( "Material" , material , typeof(Material) , false );

        EditorGUILayout.HelpBox( "Meshes only ( mesh + skinned mesh renderers ) : particles, lines, trails, TextMeshPro texts etc are left alone. Undo-able.", MessageType.None );

        if ( GUILayout.Button( "Assign To Children" ) && material ) {
            int n = 0;

            foreach (var go in Selection.gameObjects) {
                foreach (var r in go.GetComponentsInChildren<Renderer>( true )) {
                    // just meshes, not particle systems / line / trail / sprite renderers
                    if ( !( r is MeshRenderer ) && !( r is SkinnedMeshRenderer ) ) {
                        continue;
                    }

                    // text ( TextMeshPro draws with a mesh renderer too ) : keeps its font's material
                    if ( r.GetComponent<TMPro.TMP_Text>() != null || r.GetComponent<TMPro.TMP_SubMesh>() != null ) {
                        continue;
                    }

                    Undo.RecordObject( r , "Assign Material To Children" );
                    r.sharedMaterial = material;
                    n++;
                }
            }

            Debug.Log( "[Assign Material] " + material.name + " on " + n + " mesh renderers" );
        }
    }
}