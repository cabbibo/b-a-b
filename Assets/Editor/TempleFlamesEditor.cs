using UnityEditor;
using UnityEngine;

// TempleFlames with a Show All Lit toggle up top : green while on , every torch's fire showing ( just to look at ,
// the lit state's untouched ) . Edit mode only , off once the game starts
[CustomEditor( typeof(TempleFlames) )]
public class TempleFlamesEditor : SectionFoldoutEditor
{
    public override void OnInspectorGUI()
    {
        var flames = (TempleFlames)target;

        using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) {
            var was = GUI.backgroundColor;
            if ( flames.showAllLit ) GUI.backgroundColor = Color.green;

            if ( GUILayout.Button( flames.showAllLit ? "Showing All Lit ( edit mode only )" : "Show All Lit" , GUILayout.Height( 26 ) ) ) {
                flames.SetShowAllLit( !flames.showAllLit );
                EditorApplication.QueuePlayerLoopUpdate(); // FlameDarkness picks the fires up
                SceneView.RepaintAll();
            }

            GUI.backgroundColor = was;
        }

        EditorGUILayout.Space( 4 );
        base.OnInspectorGUI();
    }
}
