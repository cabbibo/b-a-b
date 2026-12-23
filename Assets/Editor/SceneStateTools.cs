using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Bird Island > Scene State > Reset Scene State
    Bird Island > Scene State > Complete All In Scene

    Runs on everything in the loaded scene(s) with a saved state ( IPersistentState :
    shards, shard groups, crystal fillers, activities ), inactive objects included.
    Play mode only : the objects need to be live to show their new state and fire their events.

*/
public static class SceneStateTools
{
    [MenuItem( "Bird Island/Scene State/Reset Scene State" )]
    public static void ResetSceneState()
    {
        int n = 0;

        foreach (var s in AllInScene()) {
            s.ResetSavedState();
            n++;
        }

        PlayerPrefs.Save();
        Debug.Log( "[SceneState] Reset " + n + " persistent objects" );
    }

    [MenuItem( "Bird Island/Scene State/Complete All In Scene" )]
    public static void CompleteAllInScene()
    {
        int n = 0;

        foreach (var s in AllInScene()) {
            s.CompleteSavedState();
            n++;
        }

        PlayerPrefs.Save();
        Debug.Log( "[SceneState] Completed " + n + " persistent objects" );
    }

    [MenuItem( "Bird Island/Scene State/Reset Scene State" , true )]
    [MenuItem( "Bird Island/Scene State/Complete All In Scene" , true )]
    private static bool OnlyInPlayMode()
    {
        return Application.isPlaying;
    }

    private static IPersistentState[] AllInScene()
    {
        return Object.FindObjectsOfType<MonoBehaviour>( true ).OfType<IPersistentState>().ToArray();
    }
}
