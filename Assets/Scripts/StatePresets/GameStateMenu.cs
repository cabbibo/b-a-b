#if BUILD_CAPTURE || UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using WrenUtils;

/*

    GAME STATE MENU. F11 while playing : the save as toggles ( the same as Window > Game State Presets' ,
    GameProgress ) , changed right in the running game , and a jump to any place in the build.

      Progress   click one : it and what comes before it on , or it and what comes after it off. The game
                 picks it up at once ( FullState , the abilities , the crystals in the body ). An island's
                 Crystals Filled / Level Complete finishes its own scene's saved things the next time it loads
      Go To      a hard load of that place with the save as it is : an island through its portal , the rest
                 at their start ( clicking where you are reloads it )

    Always there in the editor ( play mode ) and in builds with BUILD_CAPTURE ( the capture build and
    the Steam Release build ) , next to BirdCapture's F12 menu.

*/
public class GameStateMenu : MonoBehaviour
{
    bool           open;
    Vector2        scroll;
    CursorLockMode savedLock;
    bool           savedVisible;
    float          lastFlush;


    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Create()
    {
        var go = new GameObject( "Game State Menu" );
        DontDestroyOnLoad( go );
        go.AddComponent<GameStateMenu>();
    }


    void Update()
    {
        var kb = Keyboard.current;
        if ( kb != null && kb.f11Key.wasPressedThisFrame ) Toggle();
    }


    void Toggle()
    {
        open = !open;

        if ( open ) {
            savedLock        = Cursor.lockState;
            savedVisible     = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        } else {
            Cursor.lockState = savedLock;
            Cursor.visible   = savedVisible;
        }
    }


    void OnGUI()
    {
        if ( !open ) return;

        // the same size on a 4K screen as on a 1080p one ( like BirdCapture's , which sits on the right )
        float scale = Mathf.Max( 1f , Screen.height / 1080f );
        GUI.matrix = Matrix4x4.Scale( new Vector3( scale , scale , 1f ) );

        float sh = Screen.height / scale;

        GUILayout.BeginArea( new Rect( 20f , 60f , 640f , Mathf.Min( 900f , sh - 80f ) ) , "Game State  ( F11 closes )" , GUI.skin.window );
        scroll = GUILayout.BeginScrollView( scroll );

        if ( God.instance == null || God.state == null || God.sceneController == null ) {
            GUILayout.Label( "No game yet" );
        } else {
            Draw();
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();

        GUI.matrix = Matrix4x4.identity;
    }


    void Draw()
    {
        // the game's state into PlayerPrefs now and then , so the toggles follow it
        if ( Time.unscaledTime - lastFlush > .5f ) {
            lastFlush = Time.unscaledTime;
            God.state.UpdateState();
        }

        GUILayout.Label( "PROGRESS" );

        var on    = new Color( .55f , 1f , .6f );
        var oldBg = GUI.backgroundColor;
        var rows  = GameProgress.Rows();

        for ( int r = 0; r < rows.Count; r++ ) {
            var row = rows[r];
            GUILayout.BeginHorizontal();
            GUILayout.Label( row.label , GUILayout.Width( 100 ) );

            for ( int s = 0; s < row.steps.Count; s++ ) {
                bool was = row.steps[s].get();
                GUI.backgroundColor = was ? on : oldBg;
                bool now = GUILayout.Toggle( was , row.steps[s].label , "Button" , GUILayout.Height( 24 ) );
                GUI.backgroundColor = oldBg;

                if ( now != was ) {
                    if ( now ) GameProgress.TurnOn( r , s );
                    else GameProgress.TurnOff( r , s );
                    ToGame();
                }
            }

            GUILayout.EndHorizontal();
        }

        GUILayout.Space( 4 );
        GUILayout.BeginHorizontal();

        if ( GUILayout.Button( "Clear All  ( a new save , settings kept )" , GUILayout.Height( 26 ) ) ) {
            God.state.ResetAll();
            ToGame();
        }

        if ( GUILayout.Button( "Fill All" , GUILayout.Height( 26 ) ) ) {
            GameProgress.FillAll();
            ToGame();
        }

        GUILayout.EndHorizontal();


        GUILayout.Space( 12 );
        GUILayout.Label( "GO TO  ( loads it with the save as above )" );

        // the places the build has , three a row
        var scenes = God.sceneController.scenes;
        int inRow  = 0;
        GUILayout.BeginHorizontal();

        for ( int i = 0; i < scenes.Length; i++ ) {
            if ( string.IsNullOrEmpty( scenes[i] ) || !Application.CanStreamedLevelBeLoaded( scenes[i] ) ) continue;

            if ( inRow == 3 ) {
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                inRow = 0;
            }

            string label = ( i == God.state.currentSceneID ? "▶ " : "" ) + scenes[i];
            if ( GUILayout.Button( label , GUILayout.Height( 30 ) , GUILayout.Width( 198 ) ) ) GoTo( i );
            inRow++;
        }

        GUILayout.EndHorizontal();
    }


    // the changed save into the running game
    void ToGame()
    {
        God.state.LoadState();
        if ( God.wren != null && God.wren.shards != null ) God.wren.shards.LoadCount();
        PlayerPrefs.Save();
    }


    void GoTo( int id )
    {
        God.state.UpdateState();
        GameProgress.SetStartScene( (GameStatePreset.GameScene)id );
        God.state.LoadState();
        PlayerPrefs.Save();

        Toggle(); // closed , the cursor back for the game
        God.sceneController.HardLoad( id );
    }
}
#endif
