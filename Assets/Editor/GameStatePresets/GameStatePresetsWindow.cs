using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Window > Game State Presets

    Click a preset to restart the game in that state.
    Every GameStatePreset asset in the project shows up here (make new ones with the buttons
    at the bottom or Create > Wren > Game State Preset).

*/
public class GameStatePresetsWindow : EditorWindow
{
    private List<GameStatePreset> presets = new List<GameStatePreset>();
    private Vector2 scroll;

    private GUIStyle loadStyle;
    private GUIStyle lastLoadedStyle;


    [MenuItem( "Window/Game State Presets" )]
    public static void Open()
    {
        GetWindow<GameStatePresetsWindow>( "State Presets" ).Show();
    }


    private void OnEnable()
    {
        Refresh();

        // First time: build the standard set (deferred so we're not creating assets mid-reload)
        if ( presets.Count == 0 ) {
            EditorApplication.delayCall += () =>
            {
                GameStatePresetDefaults.CreateAll();
                Refresh();
            };
        }
    }

    private void OnFocus() => Refresh();
    private void OnProjectChange() => Refresh();

    // the progress toggles ( and island details ) follow the game , and the save when something else changes it
    private void OnInspectorUpdate()
    {
        Repaint();
    }

    private const string ShowPresetsKey = "GameStatePresets.ShowPresets";


    private void Refresh()
    {
        presets = AssetDatabase.FindAssets( "t:" + nameof(GameStatePreset) )
            .Select( g => AssetDatabase.LoadAssetAtPath<GameStatePreset>( AssetDatabase.GUIDToAssetPath( g ) ) )
            .Where( p => p != null )
            .OrderBy( p => p.sortOrder )
            .ThenBy( p => p.name )
            .ToList();

        Repaint();
    }


    private void BuildStyles()
    {
        if ( loadStyle != null ) {
            return;
        }

        loadStyle = new GUIStyle( GUI.skin.button ) { alignment = TextAnchor.MiddleLeft , fixedHeight = 26 };
        lastLoadedStyle = new GUIStyle( loadStyle ) { fontStyle = FontStyle.Bold };
    }


    private void OnGUI()
    {
        BuildStyles();

        scroll = EditorGUILayout.BeginScrollView( scroll );

        GameProgressToggles.Draw();

        GUILayout.Space( 10 );

        bool showPresets = EditorGUILayout.Foldout( EditorPrefs.GetBool( ShowPresetsKey , false ) , "Presets" , true );
        EditorPrefs.SetBool( ShowPresetsKey , showPresets );

        if ( !showPresets ) {
            EditorGUILayout.EndScrollView();
            DrawReload();
            return;
        }

        EditorGUILayout.HelpBox(
            EditorApplication.isPlaying
                ? "Playing: clicking a preset stops the game, loads the state, and starts again."
                : "Click a preset to load that state and start the game from BaseScene." ,
            MessageType.None );

        string lastGuid = GameStatePresetLoader.LastLoadedGuid;

        int lastGroup = int.MinValue;

        foreach (var preset in presets) {
            if ( preset == null ) {
                continue;
            }

            // little gap between groups of tens (00s, 10s, 20s...)
            int group = preset.sortOrder / 10;

            if ( lastGroup != int.MinValue && group != lastGroup ) {
                GUILayout.Space( 8 );
            }

            lastGroup = group;

            string guid = AssetDatabase.AssetPathToGUID( AssetDatabase.GetAssetPath( preset ) );
            bool isLast = guid == lastGuid;

            EditorGUILayout.BeginHorizontal();

            var label = new GUIContent( (isLast ? "▶ " : "") + preset.name , preset.description );

            if ( GUILayout.Button( label , isLast ? lastLoadedStyle : loadStyle ) ) {
                GameStatePresetLoader.Load( preset );
            }

            using ( new EditorGUI.DisabledScope( EditorApplication.isPlaying ) ) {
                if ( GUILayout.Button( new GUIContent( "Apply" , "Write this state to PlayerPrefs without starting the game" ) ,
                        GUILayout.Width( 50 ) , GUILayout.Height( 26 ) ) ) {
                    GameStatePresetLoader.ApplyOnly( preset );
                }
            }

            if ( GUILayout.Button( new GUIContent( "Edit" , "Select the preset asset" ) , GUILayout.Width( 40 ) , GUILayout.Height( 26 ) ) ) {
                Selection.activeObject = preset;
                EditorGUIUtility.PingObject( preset );
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();

        DrawReload();

        GUILayout.Space( 6 );

        EditorGUILayout.BeginHorizontal();

        if ( GUILayout.Button( new GUIContent( "+ From Current Save" , "New preset capturing the save as it is right now (including bird position)" ) ) ) {
            CreateCustom( true );
        }

        if ( GUILayout.Button( "+ Blank" ) ) {
            CreateCustom( false );
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();

        if ( GUILayout.Button( "Regenerate Defaults" ) ) {
            GameStatePresetDefaults.RegenerateWithPrompt();
            Refresh();
        }

        if ( GUILayout.Button( "Show Folder" ) ) {
            var folder = AssetDatabase.LoadAssetAtPath<Object>( GameStatePresetDefaults.Folder );

            if ( folder != null ) {
                EditorGUIUtility.PingObject( folder );
            }
        }

        EditorGUILayout.EndHorizontal();
    }


    // playing : Reload Into loaded in the running game with the save as it is now ( the toggles above )
    private void DrawReload()
    {
        if ( !EditorApplication.isPlaying ) {
            return;
        }

        GUILayout.Space( 6 );
        var oldBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color( .55f , .8f , 1f );

        if ( GUILayout.Button( new GUIContent( "Reload Game With New State  ->  " + (GameStatePreset.GameScene)GameStatePresetLoader.ReloadScene ,
                                               "Loads Reload Into in the running game ( like F11's Go To ) with the save as it is now : where the bird is " +
                                               "if it's the same scene , else its start" ) , GUILayout.Height( 32 ) ) ) {
            GameStatePresetLoader.ReloadWithSave();
        }

        GUI.backgroundColor = oldBg;
        GUILayout.Space( 4 );
    }


    public static GameStatePreset CreateCustom( bool captureCurrent )
    {
        if ( !AssetDatabase.IsValidFolder( GameStatePresetDefaults.Folder ) ) {
            AssetDatabase.CreateFolder( "Assets" , "GameStatePresets" );
        }

        var preset = CreateInstance<GameStatePreset>();
        preset.sortOrder = 50;

        if ( captureCurrent ) {
            FlushRunningGame();
            preset.CaptureFromCurrentSave();
            preset.description = "Captured " + System.DateTime.Now.ToString( "g" );
        }

        string path = AssetDatabase.GenerateUniqueAssetPath( GameStatePresetDefaults.Folder + "/50 Custom.asset" );
        AssetDatabase.CreateAsset( preset , path );
        AssetDatabase.SaveAssets();

        Selection.activeObject = preset;
        EditorGUIUtility.PingObject( preset );

        return preset;
    }


    // While playing, FullState only writes position every N frames, so push everything first
    public static void FlushRunningGame()
    {
        if ( !EditorApplication.isPlaying ) {
            return;
        }

        var state = Object.FindObjectOfType<FullState>();

        if ( state != null ) {
            state.UpdateLastPosition();
            state.UpdateState();
            PlayerPrefs.Save();
        }
    }
}
