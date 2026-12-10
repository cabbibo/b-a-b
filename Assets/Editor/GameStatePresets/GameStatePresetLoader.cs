using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/*

    Loads a GameStatePreset by restarting the whole game:
      1. exit play mode if needed (FullState saves on destroy, so we write AFTER it's gone)
      2. write the preset into PlayerPrefs
      3. make sure BaseScene is open
      4. enter play mode

*/
[InitializeOnLoad]
public static class GameStatePresetLoader
{
    public const string BaseScenePath = "Assets/Scenes/FINAL_SCENES/BaseScene.unity";

    private const string PendingKey  = "GameStatePresets.PendingGuid";
    private const string LastKey     = "GameStatePresets.LastLoaded";

    public static string LastLoadedGuid => SessionState.GetString( LastKey , "" );

    // the save's been changed some other way ( the progress toggles ) : no preset's the last loaded any more
    public static void ClearLastLoaded() => SessionState.EraseString( LastKey );


    static GameStatePresetLoader()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }


    public static void Load( GameStatePreset preset )
    {
        if ( preset == null ) {
            return;
        }

        string guid = AssetDatabase.AssetPathToGUID( AssetDatabase.GetAssetPath( preset ) );

        if ( EditorApplication.isPlayingOrWillChangePlaymode ) {
            SessionState.SetString( PendingKey , guid );
            EditorApplication.ExitPlaymode();
            return;
        }

        ApplyAndPlay( preset );
    }


    // Writes the preset without starting the game
    public static void ApplyOnly( GameStatePreset preset )
    {
        if ( EditorApplication.isPlaying ) {
            Debug.LogWarning( "[GameStatePreset] Stop play mode first, the running game will overwrite the save when it stops." );
            return;
        }

        preset.Apply();
        SessionState.SetString( LastKey , AssetDatabase.AssetPathToGUID( AssetDatabase.GetAssetPath( preset ) ) );
        Debug.Log( $"[GameStatePreset] Applied '{preset.name}' to PlayerPrefs" );
    }


    private static void OnPlayModeStateChanged( PlayModeStateChange change )
    {
        if ( change != PlayModeStateChange.EnteredEditMode ) {
            return;
        }

        string guid = SessionState.GetString( PendingKey , "" );

        if ( string.IsNullOrEmpty( guid ) ) {
            return;
        }

        SessionState.EraseString( PendingKey );

        // Let the editor finish settling before opening scenes / re-entering play mode
        EditorApplication.delayCall += () =>
        {
            var preset = AssetDatabase.LoadAssetAtPath<GameStatePreset>( AssetDatabase.GUIDToAssetPath( guid ) );

            if ( preset != null ) {
                ApplyAndPlay( preset );
            }
        };
    }


    private static void ApplyAndPlay( GameStatePreset preset )
    {
        if ( !EnsureBaseSceneOpen() ) {
            Debug.Log( "[GameStatePreset] Cancelled" );
            return;
        }

        preset.Apply();
        SessionState.SetString( LastKey , AssetDatabase.AssetPathToGUID( AssetDatabase.GetAssetPath( preset ) ) );

        Debug.Log( $"[GameStatePreset] Loading '{preset.name}' -> {preset.scene}" );

        EditorApplication.EnterPlaymode();
    }


    // Starts the game from BaseScene with the save as it is ( the State Presets window's toggles )
    public static void PlaySave()
    {
        if ( EditorApplication.isPlayingOrWillChangePlaymode ) {
            return;
        }

        if ( !EnsureBaseSceneOpen() ) {
            Debug.Log( "[GameStatePreset] Cancelled" );
            return;
        }

        EditorApplication.EnterPlaymode();
    }


    // Keeps whatever is open if BaseScene is already in there, otherwise opens it on its own
    private static bool EnsureBaseSceneOpen()
    {
        for ( int i = 0; i < SceneManager.sceneCount; i++ ) {
            if ( SceneManager.GetSceneAt( i ).path == BaseScenePath ) {
                return true;
            }
        }

        if ( !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) {
            return false;
        }

        EditorSceneManager.OpenScene( BaseScenePath , OpenSceneMode.Single );
        return true;
    }
}
