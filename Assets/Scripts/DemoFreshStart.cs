using UnityEngine;

/*

    STEAM DEMO : every launch starts from the beginning. All the game's saving is
    PlayerPrefs, so the demo build wipes them before the first scene loads.
    ( only in BUILD_DEMO builds , never in the editor or the full game )

*/

public static class DemoFreshStart
{
#if BUILD_DEMO
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.BeforeSceneLoad )]
    static void Wipe()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
#endif
}
