using UnityEditor;
using UnityEngine;

[CustomEditor( typeof(GameStatePreset) )]
public class GameStatePresetEditor : Editor
{
    private static readonly string[] IslandArrays =
        { "islandsCompleted" , "crystalsCollectedPerIsland" , "tmpCrystalsCollectedPerIsland" };

    private static readonly string[] Excluded =
        { "m_Script" , "islandsCompleted" , "crystalsCollectedPerIsland" , "tmpCrystalsCollectedPerIsland" , "spawnObjectName" , "customPosition" , "portalIndex" };


    public override void OnInspectorGUI()
    {
        var preset = (GameStatePreset)target;

        // Big load button up top
        GUI.backgroundColor = new Color( .6f , 1f , .6f );

        if ( GUILayout.Button( EditorApplication.isPlaying ? "▶ Restart Game In This State" : "▶ Play In This State" , GUILayout.Height( 32 ) ) ) {
            GameStatePresetLoader.Load( preset );
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.BeginHorizontal();

        if ( GUILayout.Button( new GUIContent( "Capture Current Save" , "Overwrite this preset with what's in PlayerPrefs now (flushes the running game first)" ) ) ) {
            if ( EditorUtility.DisplayDialog( "Capture current save?" , $"Overwrite '{preset.name}' with the current save?" , "Overwrite" , "Cancel" ) ) {
                Undo.RecordObject( preset , "Capture Current Save" );
                GameStatePresetsWindow.FlushRunningGame();
                preset.CaptureFromCurrentSave();
                EditorUtility.SetDirty( preset );
            }
        }

        if ( GUILayout.Button( "Open Presets Window" ) ) {
            GameStatePresetsWindow.Open();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        serializedObject.Update();

        // Everything except the bits we draw by hand
        var prop = serializedObject.GetIterator();
        bool enterChildren = true;

        while (prop.NextVisible( enterChildren )) {
            enterChildren = false;

            if ( System.Array.IndexOf( Excluded , prop.name ) >= 0 ) {
                continue;
            }

            EditorGUILayout.PropertyField( prop , true );

            // Spawn details right under the spawn mode
            if ( prop.name == "spawnMode" ) {
                EditorGUI.indentLevel++;

                if ( preset.spawnMode == GameStatePreset.SpawnMode.AtObjectNamed ) {
                    EditorGUILayout.PropertyField( serializedObject.FindProperty( "spawnObjectName" ) , new GUIContent( "Object Name" ) );
                } else if ( preset.spawnMode == GameStatePreset.SpawnMode.CustomPosition ) {
                    EditorGUILayout.PropertyField( serializedObject.FindProperty( "customPosition" ) , new GUIContent( "Position" ) );
                } else if ( preset.spawnMode == GameStatePreset.SpawnMode.AtPortal ) {
                    EditorGUILayout.PropertyField( serializedObject.FindProperty( "portalIndex" ) , new GUIContent( "Portal Index" ) );
                }

                EditorGUI.indentLevel--;
            }

            // Island table right after the progress flags
            if ( prop.name == "gameFinished" ) {
                DrawIslandTable();
            }
        }

        serializedObject.ApplyModifiedProperties();
    }


    private void DrawIslandTable()
    {
        var completed = serializedObject.FindProperty( IslandArrays[0] );
        var crystals = serializedObject.FindProperty( IslandArrays[1] );
        var tmp = serializedObject.FindProperty( IslandArrays[2] );

        foreach (var arr in new[] { completed , crystals , tmp }) {
            if ( arr.arraySize != GameStatePreset.NumIslands ) {
                arr.arraySize = GameStatePreset.NumIslands;
            }
        }

        EditorGUILayout.Space( 4 );
        EditorGUILayout.LabelField( "Islands" , EditorStyles.boldLabel );

        EditorGUILayout.BeginHorizontal();
        GUILayout.Label( "" , GUILayout.Width( 150 ) );
        GUILayout.Label( "Done" , EditorStyles.miniLabel , GUILayout.Width( 34 ) );
        GUILayout.Label( "Crystals" , EditorStyles.miniLabel , GUILayout.Width( 60 ) );
        GUILayout.Label( new GUIContent( "Unbanked" , "tmpCrystalsCollectedPerIsland: carried back to the Ether and added on arrival" ) ,
            EditorStyles.miniLabel , GUILayout.Width( 60 ) );
        EditorGUILayout.EndHorizontal();

        for ( int i = 0; i < GameStatePreset.NumIslands; i++ ) {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label( $"{i}  {GameStatePreset.IslandNames[i]}  ({GameStatePreset.SceneForIsland( i ).ToString().Split( '_' )[1]})" ,
                GUILayout.Width( 150 ) );

            var c = completed.GetArrayElementAtIndex( i );
            c.boolValue = EditorGUILayout.Toggle( c.boolValue , GUILayout.Width( 34 ) );

            var n = crystals.GetArrayElementAtIndex( i );
            n.intValue = EditorGUILayout.IntField( n.intValue , GUILayout.Width( 60 ) );

            var t = tmp.GetArrayElementAtIndex( i );
            t.intValue = EditorGUILayout.IntField( t.intValue , GUILayout.Width( 60 ) );

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space( 4 );
    }
}
