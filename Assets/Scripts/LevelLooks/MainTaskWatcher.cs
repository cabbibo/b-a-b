using UnityEngine;
using UnityEngine.SceneManagement;
using WrenUtils;

// Keeps MainTask up to date : which level this is , whether its main task's done , and the change between them .
// Makes itself when the game starts , nothing to add to a scene .
//
// Arriving on a level ( or loading a save , or back from the menu ) goes straight to how it should be , behind the
// wormhole . Only finishing the task while you're there plays the change .
[DefaultExecutionOrder( -50 )]
public class MainTaskWatcher : MonoBehaviour
{
    static readonly string[] SceneNames =
        { "MountainIsland" , "CanyonIsland" , "DesertIsland" , "TreeIsland" , "IslandIsland" , "CaveIsland" , "ValleyIsland" };

    // the levels' ids in the game are 2 on from here ( 0 Ether , 1 tutorial )
    const int FirstLevelScene = 2;

    // things load their saves over their first few frames : until then whatever they say is how it was , not something you did
    const float SettleTime = 1;

    int     level = MainTask.None;
    float   settledAt;
    float   amount;
    bool    wasDone;
    Vector3 center;
    float   reach = 4000;

    FlameDarkness    temple;
    ShardToggleGroup cave;
    MainTaskSource   source;
    Bounds           caveBounds;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Make()
    {
        var go = new GameObject( "Main Task" );
        DontDestroyOnLoad( go );
        go.AddComponent<MainTaskWatcher>();
    }

    void Update()
    {
        var looks = LevelLooks.Instance;
        int now   = PlayingLevel();

        if ( now != level ) {
            level     = now;
            settledAt = Time.unscaledTime + SettleTime;
            FindTask();
        }

#if UNITY_EDITOR
        // the inspector's slider wins
        if ( LevelLooks.Previewing ) {
            LevelLooks.TickPreview( Time.unscaledDeltaTime );
            Apply( looks , level , LevelLooks.PreviewAmount , LevelLooks.PreviewAmount >= 1 , LevelLooks.PreviewCenter , LevelLooks.PreviewReach );
            return;
        }
#endif

        if ( level == MainTask.None ) {
            Apply( looks , MainTask.None , 0 , false , Vector3.zero , 1 );
            return;
        }

        bool settling = Time.unscaledTime < settledAt || God.sceneController.inLoadingTransition;
        if ( settling && !HasTask() ) FindTask();

        bool done = IsDone();

        if ( settling || !done ) {
            amount = done ? 1 : 0; // arriving , or started over : no show
        } else {
            if ( !wasDone ) {
                center = From();
                reach  = cave != null ? Reach( center , caveBounds ) : Reach( center );
            }

            amount = Mathf.MoveTowards( amount , 1 , Time.deltaTime / Mathf.Max( looks.changeTime , .01f ) );
        }

        // the Temple's change is its own cut scene's : follow that
        if ( temple != null && source == null ) {
            amount = temple.cleared;
        }

        bool flipped = done != wasDone && !settling;
        wasDone = done;

        Apply( looks , level , amount , done , center , reach );
        if ( flipped ) MainTask.TellChanged();
    }

    public static void Apply( LevelLooks looks , int level , float amount , bool done , Vector3 center , float reach )
    {
        // caves are small : the front of it can't be wider than a good part of the level
        MainTask.Set( level , amount , done , center , reach , Mathf.Min( looks.edgeWidth , reach * .25f ) );
        LevelLookDriver.Apply( looks , level );
#if UNITY_EDITOR
        FlameDarkness.previewCleared = LevelLooks.Previewing && level == MainTask.Temple ? amount : -1;
#endif
    }

    // the level you're on , None anywhere else : also at the cube in the loading area , which isn't on the level ,
    // though the level's still the current one
    static int PlayingLevel()
    {
        if ( God.instance == null || God.state == null || God.currentScene == null ) return MainTask.None;

        var area = LoadingArea.instance;
        if ( area != null && area.contents != null && area.contents.activeInHierarchy ) return MainTask.None;

        int i = God.state.currentSceneID - FirstLevelScene;
        return i >= 0 && i < MainTask.Count ? i : MainTask.None;
    }

    // the level that's open , for the editor
    public static int OpenLevel()
    {
        for ( int s = 0; s < SceneManager.sceneCount; s++ ) {
            int i = System.Array.IndexOf( SceneNames , SceneManager.GetSceneAt( s ).name );
            if ( i >= 0 ) return i;
        }

        return MainTask.None;
    }


    /*
        Is it done
    */

    void FindTask()
    {
        bool on = level != MainTask.None;
        source = on ? FindObjectOfType<MainTaskSource>() : null;
        temple = level == MainTask.Temple ? FindObjectOfType<FlameDarkness>() : null;
        cave   = level == MainTask.Cave ? FindObjectOfType<ShardToggleGroup>() : null;

        if ( cave != null ) {
            // ( the land's far bigger than the cave under it )
            caveBounds = cave.GetCombinedRendererBounds();
        }

        if ( temple != null ) {
            center = temple.area != null ? temple.area.bounds.center : temple.transform.position;
            reach  = Reach( center );
        }
    }

    bool HasTask() => source != null || temple != null || cave != null || ( level != MainTask.Temple && level != MainTask.Cave );

    bool IsDone()
    {
        if ( source != null ) return source.Ready && source.Done;
        if ( temple != null ) return temple.flames != null && temple.flames.AllExtrasLit;
        if ( cave != null ) return AllCollected( cave );
        if ( level == MainTask.Temple || level == MainTask.Cave ) return false; // ( theirs is just not there )

        var completed = God.state.islandsCompleted;
        return completed != null && level < completed.Length && completed[level];
    }

    // ( its own allOn is only set as the last one's hit , not when they're loaded already collected )
    static bool AllCollected( ShardToggleGroup group )
    {
        if ( group.shards == null || group.shards.Length == 0 ) return false;

        foreach (var shard in group.shards) {
            if ( shard != null && !shard.collected ) return false;
        }

        return true;
    }


    /*
        Where it spreads from , and how far it has to go
    */

    Vector3 From()
    {
        if ( source != null && source.spreadFrom != null ) return source.spreadFrom.position;
        return God.wren != null ? God.wren.transform.position : center;
    }

    float Reach( Vector3 from , Bounds bounds )
    {
        Vector3 d = new Vector3( Mathf.Abs( from.x - bounds.center.x ) , Mathf.Abs( from.y - bounds.center.y ) , Mathf.Abs( from.z - bounds.center.z ) ) + bounds.extents;
        return d.magnitude;
    }

    // to the furthest corner of the land
    public static float Reach( Vector3 from )
    {
        float far = 0;

        foreach (var terrain in Terrain.activeTerrains) {
            if ( terrain.terrainData == null ) continue;
            Vector3 min = terrain.transform.position;
            Vector3 max = min + terrain.terrainData.size;
            Vector3 d   = new Vector3( Mathf.Max( Mathf.Abs( from.x - min.x ) , Mathf.Abs( from.x - max.x ) ) , 0 ,
                                       Mathf.Max( Mathf.Abs( from.z - min.z ) , Mathf.Abs( from.z - max.z ) ) );
            far = Mathf.Max( far , d.magnitude );
        }

        return far > 0 ? far : 4000;
    }
}
