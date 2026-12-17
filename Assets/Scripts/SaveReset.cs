using UnityEngine;

// Wiping the save , without wiping the player's settings ( volume , quality , screen ).
//
// And : every new build starts with no save , so the menu only offers New Game. A build reads the
// save an earlier build left ( same PlayerPrefs ) , so without this a fresh build opened on Continue ,
// on an old island. Not in the Release build ( BUILD_RELEASE ) , where an update must keep
// players' games , or the Capture build ( BUILD_CAPTURE ) , which keeps where you were for shooting.
public static class SaveReset
{
    const string BuildKey = "_SaveBuild";

    // kept through a wipe
    static readonly string[] floatKeys = { "_Audio_Master" , "_Audio_Music" , "_Audio_Effects" };
    static readonly string[] intKeys   = {
        "_PerfLevel" ,
        "Screenmanager Resolution Width" , "Screenmanager Resolution Height" ,
        "Screenmanager Fullscreen mode" , "Screenmanager Resolution Use Native" ,
        "UnitySelectMonitor"
    };

    // PlayerPrefs.DeleteAll , except the settings
    public static void DeleteSave()
    {
        var floats  = new float[floatKeys.Length];
        var hasF    = new bool[floatKeys.Length];
        var ints    = new int[intKeys.Length];
        var hasI    = new bool[intKeys.Length];
        string build = PlayerPrefs.GetString( BuildKey , "" );

        for ( int i = 0; i < floatKeys.Length; i++ ) { hasF[i] = PlayerPrefs.HasKey( floatKeys[i] ); floats[i] = PlayerPrefs.GetFloat( floatKeys[i] ); }
        for ( int i = 0; i < intKeys.Length; i++ )   { hasI[i] = PlayerPrefs.HasKey( intKeys[i] );   ints[i]   = PlayerPrefs.GetInt( intKeys[i] ); }

        PlayerPrefs.DeleteAll();

        for ( int i = 0; i < floatKeys.Length; i++ ) { if ( hasF[i] ) { PlayerPrefs.SetFloat( floatKeys[i] , floats[i] ); } }
        for ( int i = 0; i < intKeys.Length; i++ )   { if ( hasI[i] ) { PlayerPrefs.SetInt( intKeys[i] , ints[i] ); } }
        if ( build != "" ) { PlayerPrefs.SetString( BuildKey , build ); }

        PlayerPrefs.Save();
    }

#if !UNITY_EDITOR && !BUILD_RELEASE && !BUILD_CAPTURE
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.BeforeSceneLoad )]
    static void NewBuildNewSave()
    {
        string build = Application.buildGUID;
        if ( string.IsNullOrEmpty( build ) || PlayerPrefs.GetString( BuildKey , "" ) == build ) { return; }

        Debug.Log( "[SaveReset] new build ( " + build + " ) : starting with no save" );
        DeleteSave();
        PlayerPrefs.SetString( BuildKey , build );
        PlayerPrefs.Save();
    }
#endif
}
