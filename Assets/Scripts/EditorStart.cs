using UnityEngine;
using WrenUtils;

/*

    Where the bird starts when you press play, picked from the toolbar next to the play button
    (Assets/Editor/StartToolbar.cs). Editor only : in a build nothing here does anything.

    Spawn :
        Default      - the game's normal start (last saved position / preset spawn)
        Portal       - the scene's portal startPoint (the current quest's, otherwise the first)
        SceneCamera  - wherever the Scene view camera is

    Scene :
        -1           - use the game state (whatever scene the save is in)
        anything else - that SceneController.scenes index

*/
public static class EditorStart
{
    public enum Spawn { Default , Portal , SceneCamera }

    // the loaded island's ability tutorial : leave the save alone, or force it learned / not
    public enum Tutorial { UseGameState , Learned , NotLearned }

    public const string SpawnKey = "BeABird.EditorStart.Spawn";
    public const string SceneKey = "BeABird.EditorStart.Scene";
    public const string TutorialKey = "BeABird.EditorStart.Tutorial";

    // Default has no fixed spot, so reset goes back to wherever this load put the bird
    static Vector3 defaultStart;

    // the scene was swapped from the toolbar, so the saved position belongs to some other island
    static bool sceneSwapped;


#if UNITY_EDITOR
    public static Spawn spawn
    {
        get => (Spawn)UnityEditor.EditorPrefs.GetInt( SpawnKey , 0 );
        set => UnityEditor.EditorPrefs.SetInt( SpawnKey , (int)value );
    }

    public static int scene
    {
        get => UnityEditor.EditorPrefs.GetInt( SceneKey , -1 );
        set => UnityEditor.EditorPrefs.SetInt( SceneKey , value );
    }

    public static Tutorial tutorial
    {
        get => (Tutorial)UnityEditor.EditorPrefs.GetInt( TutorialKey , 0 );
        set => UnityEditor.EditorPrefs.SetInt( TutorialKey , (int)value );
    }
#else
    public static Spawn    spawn    => Spawn.Default;
    public static int      scene    => -1;
    public static Tutorial tutorial => Tutorial.UseGameState;
#endif


    // SceneController.OnRoomConnection : swap in the toolbar's scene before the first load
    public static void ApplyScene()
    {
        if ( scene < 0 || scene == God.state.currentSceneID ) {
            return;
        }

        sceneSwapped = true;
        God.state.currentSceneID = scene;
    }


    // Toolbar scene picked while playing : go there now
    public static void GoToScene( int id )
    {
        if ( id < 0 || God.sceneController == null || God.sceneController.inLoadingTransition ) {
            return;
        }

        sceneSwapped = true;
        God.sceneController.loadedFromPortal = false;
        God.sceneController.HardLoad( id );
    }


    // Scene.SetWrenStartPosition (hard loads only, portal trips are left alone)
    public static void Apply( WrenUtils.Scene s , ref Vector3 startPos )
    {
        if ( spawn == Spawn.Default && sceneSwapped && s.baseStartPosition != null ) {
            startPos = s.baseStartPosition.position;
        }

        sceneSwapped = false;

        if ( TryGetPosition( s , out var p ) ) {
            startPos = p;
            God.state.SetLastPosition( p );
        }

        defaultStart = startPos;

        // picked a workspace scene from the toolbar : every ability on, to try anything there
        if ( scene == (int)GameStatePreset.GameScene.ActivityPrefabWorkspace ||
             scene == (int)GameStatePreset.GameScene.BirdPrefabWorkspace ) {

            foreach (WrenCanDo.Ability a in System.Enum.GetValues( typeof( WrenCanDo.Ability ) )) {
                God.state.wrenCanDo.SetCan( a , true );
            }
        }

        ApplyTutorial( s );
    }


    /*
        Toolbar Tutorial dropdown : before the island's tutorial manager runs (it runs from the
        island's OnLoadEvent, after the bird is placed), mark the island's ability learned
        (skip the tutorial, ability on) or not learned (the tutorial plays again).
    */
    static void ApplyTutorial( WrenUtils.Scene s )
    {
        if ( tutorial == Tutorial.UseGameState || !TryGetIslandAbility( s , out var ability ) ) {
            return;
        }

        var canDo = God.state.wrenCanDo;
        bool learned = tutorial == Tutorial.Learned;

        canDo.SetLearned( ability , learned );

        if ( learned ) {
            canDo.SetCan( ability , true );
        }

        God.state.UpdateState();
        Debug.Log( $"[EditorStart] {s.gameObject.scene.name} : {ability} tutorial set to {( learned ? "learned" : "not learned" )}" );
    }


    // what this island teaches : its IslandTutorialStateManager's tutorial, or Take Off on the Tutorial Island
    static bool TryGetIslandAbility( WrenUtils.Scene s , out WrenCanDo.Ability ability )
    {
        ability = default;

        var manager = s.GetComponentInChildren<IslandTutorialStateManager>( true );

        if ( manager != null ) {
            // the Lighthouse's manager only fills its tutorial in on Initialize
            var t = manager.tutorial != null ? manager.tutorial : ( manager as IslandIslandTutorialStateManager )?.magnetizeTutorial;

            if ( t is MagnetizeTutorial ) {
                ability = WrenCanDo.Ability.Magnetize;
                return true;
            }

            if ( t != null ) {
                ability = t.ability;
                return true;
            }
        }

        if ( s.GetComponentInChildren<TutorialIslandTutorialStateManager>( true ) != null ) {
            ability = WrenCanDo.Ability.TakeOff;
            return true;
        }

        return false;
    }


    // Toolbar reset button
    public static void ResetBird()
    {
        if ( God.wren == null || God.currentScene == null ) {
            return;
        }

        TryGetPosition( God.currentScene , out var p );
        God.wren.SetFullPosition( p );
    }


    static bool TryGetPosition( WrenUtils.Scene s , out Vector3 position )
    {
        position = defaultStart;

        if ( spawn == Spawn.Portal ) {
            var portals = s.portals;
            int i = God.state.currentQuestID >= 0 && God.state.currentQuestID < portals.Length ? God.state.currentQuestID : 0;

            if ( portals.Length > 0 && portals[i] != null && portals[i].startPoint != null ) {
                position = portals[i].startPoint.position;
                return true;
            }

            Debug.LogWarning( $"[EditorStart] No portal in {s.gameObject.scene.name}, using the default start" );
        }

#if UNITY_EDITOR
        if ( spawn == Spawn.SceneCamera ) {
            var sceneView = UnityEditor.SceneView.lastActiveSceneView;

            if ( sceneView != null && sceneView.camera != null ) {
                position = sceneView.camera.transform.position;
                return true;
            }

            Debug.LogWarning( "[EditorStart] Start at Scene Camera but there's no Scene view open, using the default start" );
        }
#endif

        return false;
    }
}
