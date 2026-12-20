using UnityEditor;
using UnityEngine;
using WrenUtils;

/*

    The top of Window > Game State Presets : the save as toggles ( GameProgress has the rows and what each does ).

    Edit mode : click one to change the save. Playing : they show the game as it goes ( and can't be clicked :
    F11 in game changes it while playing, GameStateMenu ).

    Clear All = a brand new save. Fill All = everything done. Play = the game from Start In, as saved.

*/
public static class GameProgressToggles
{
    const string StartInKey = "GameProgressToggles.StartIn";
    const string DetailsKey = "GameProgressToggles.Details."; // + island : its details open

    static double lastFlush;


    /*
        Drawing
    */

    public static void Draw()
    {
        bool playing = EditorApplication.isPlaying;

        // playing : the game's state into PlayerPrefs ( what it does when it stops ), now and then, so these follow it
        if ( playing && God.instance != null && God.state != null && EditorApplication.timeSinceStartup - lastFlush > .5 ) {
            lastFlush = EditorApplication.timeSinceStartup;
            God.state.UpdateState();
        }

        EditorGUILayout.LabelField( playing ? "Progress ( playing : as the game goes )" : "Progress ( click to change the save )" , EditorStyles.boldLabel );

        var on = new Color( .55f , 1f , .6f );
        var oldBg = GUI.backgroundColor;

        using ( new EditorGUI.DisabledScope( playing ) ) {
            var all = GameProgress.Rows();

            for ( int r = 0; r < all.Count; r++ ) {
                var row = all[r];
                EditorGUILayout.BeginHorizontal();

                // an island's name : click for its details ( underneath ) , playing too
                bool detailsOpen = row.island >= 0 && EditorPrefs.GetBool( DetailsKey + row.island , false );

                if ( row.island >= 0 ) {
                    bool wasEnabled = GUI.enabled;
                    GUI.enabled = true;

                    if ( GUILayout.Button( ( detailsOpen ? "▼ " : "▶ " ) + row.label , EditorStyles.label , GUILayout.Width( 100 ) ) ) {
                        detailsOpen = !detailsOpen;
                        EditorPrefs.SetBool( DetailsKey + row.island , detailsOpen );
                    }

                    GUI.enabled = wasEnabled;
                } else {
                    GUILayout.Label( row.label , GUILayout.Width( 100 ) );
                }

                for ( int s = 0; s < row.steps.Count; s++ ) {
                    bool was = row.steps[s].get();
                    GUI.backgroundColor = was ? on : oldBg;
                    bool now = GUILayout.Toggle( was , row.steps[s].label , "Button" , GUILayout.Height( 20 ) );
                    GUI.backgroundColor = oldBg;

                    if ( now != was ) {
                        if ( now ) GameProgress.TurnOn( r , s );
                        else GameProgress.TurnOff( r , s );
                        PlayerPrefs.Save();
                    }
                }

                EditorGUILayout.EndHorizontal();

                if ( detailsOpen ) {
                    bool wasEnabled = GUI.enabled;
                    GUI.enabled = true; // ( it disables itself while playing )
                    IslandStateDetails.Draw( row.island );
                    GUI.enabled = wasEnabled;
                }
            }

            GUILayout.Space( 4 );
            EditorGUILayout.BeginHorizontal();

            if ( GUILayout.Button( new GUIContent( "Clear All" , "A brand new save ( the bird's colours kept )" ) ) &&
                 EditorUtility.DisplayDialog( "Clear All?" , "Wipe the save back to a brand new game?" , "Clear" , "Cancel" ) ) {
                GameProgress.ClearAll();
                GameStatePresetLoader.ClearLastLoaded();
            }

            if ( GUILayout.Button( new GUIContent( "Fill All" , "Everything done, every island complete, the game finished" ) ) ) {
                GameProgress.FillAll();
                PlayerPrefs.Save();
                GameStatePresetLoader.ClearLastLoaded();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            var startIn = (GameStatePreset.GameScene)EditorPrefs.GetInt( StartInKey , (int)GameStatePreset.GameScene.TheEther );
            var picked = (GameStatePreset.GameScene)EditorGUILayout.EnumPopup( "Start In" , startIn );
            if ( picked != startIn ) EditorPrefs.SetInt( StartInKey , (int)picked );

            if ( GUILayout.Button( new GUIContent( "Play" , "Start the game here with the save as above" ) , GUILayout.Width( 60 ) ) ) {
                GameProgress.SetStartScene( picked );
                PlayerPrefs.Save();
                GameStatePresetLoader.PlaySave();
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
