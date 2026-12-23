using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/*

    Window > Game State Presets : click an island's name for its details . What's saved in its scene , each part
    set straight ( edit mode : the save changes , what's in the scene shows it ) :

        Races          : found , times finished , best time
        Crystal Drops  : each one's ring count , unlocked , full rings ( minis under the dropper they go up to )
        Temple Flames  : the activity done ( times ) , every extra lit ( 100% ) , each torch

    Reads the island's scene as it's open in the editor ( a button opens it if it isn't ) . Playing : shows the
    save , can't be changed ( the game's running it )

*/
public static class IslandStateDetails
{
    public static void Draw( int island )
    {
        var scene = IslandScene( island , out string sceneName , out string scenePath );

        EditorGUI.indentLevel++;

        // its crystals , out of what the Ether gate says it needs ( under : not filled , not complete )
        using ( new EditorGUI.DisabledScope( EditorApplication.isPlaying ) ) {
            int had = GameProgress.IslandCrystals( island );
            int needed = GameProgress.IslandNeeded( island );

            EditorGUILayout.BeginHorizontal();
            int now = Mathf.Max( 0 , EditorGUILayout.IntField( new GUIContent( "Crystals" , "Collected + not yet taken home . Under what it needs : " +
                                                                                "not filled , not complete" ) , had ) );
            GUILayout.Label( "/ " + needed , GUILayout.Width( 60 ) );
            EditorGUILayout.EndHorizontal();

            if ( now != had ) SetCrystals( island , now );
        }

        if ( !scene.IsValid() || !scene.isLoaded ) {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField( sceneName + " isn't open" , EditorStyles.miniLabel );

            using ( new EditorGUI.DisabledScope( EditorApplication.isPlaying || string.IsNullOrEmpty( scenePath ) ) ) {
                if ( GUILayout.Button( "Open " + sceneName , GUILayout.Width( 160 ) ) ) {
                    EditorSceneManager.OpenScene( scenePath , OpenSceneMode.Additive );
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUI.indentLevel--;
            return;
        }

        bool changed = false;

        using ( new EditorGUI.DisabledScope( EditorApplication.isPlaying ) ) {
            var drops = All<CrystalDrop>( scene );
            var flames = All<TempleFlames>( scene );
            meshes = All<MakeMeshOutOfCrystals>( scene );

            changed |= DrawRaces( All<Race>( scene ) );
            changed |= DrawDrops( drops , flames );

            // the ones that don't give to a drop here : on their own
            var unlinked = flames.Where( f => DropOf( f ) == null || !drops.Contains( DropOf( f ) ) ).ToList();
            if ( unlinked.Count > 0 ) Header( "Temple Flames" );
            foreach (var f in unlinked) changed |= DrawTempleFlames( f );
        }

        if ( changed ) {
            KeepDetails( island );
            PlayerPrefs.Save();
        }

        EditorGUI.indentLevel--;
        GUILayout.Space( 6 );
    }


    /*
        Races
    */

    static bool DrawRaces( List<Race> races )
    {
        if ( races.Count == 0 ) return false;

        Header( "Races" );
        bool changed = false;

        foreach (var race in races) {
            if ( string.IsNullOrEmpty( race.saveID ) ) {
                NameRow( race , "no Save ID yet ( select it , save the scene )" );
                continue;
            }

            race.LoadState();
            NameRow( race , null );

            EditorGUI.indentLevel++;
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();
            race.discovered = EditorGUILayout.ToggleLeft( "Discovered" , race.discovered , GUILayout.Width( 110 ) );
            race.timesCompleted = Mathf.Max( 0 , EditorGUILayout.IntField( "Times Completed" , race.timesCompleted ) );
            EditorGUILayout.EndHorizontal();

            race.bestTime = Mathf.Max( 0 , EditorGUILayout.FloatField( new GUIContent( "Best Time" , "Seconds , 0 = never finished" ) , race.bestTime ) );

            if ( EditorGUI.EndChangeCheck() ) {
                if ( race.timesCompleted > 0 ) race.discovered = true; // ( finished it : found it )
                race.SaveState();
                changed = true;
            }

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space( EditorGUI.indentLevel * 15 );
            if ( GUILayout.Button( "Reset" ) ) { race.ResetSavedState(); changed = true; }
            if ( GUILayout.Button( "Complete" ) ) { race.CompleteSavedState(); changed = true; }
            EditorGUILayout.EndHorizontal();

            EditorGUI.indentLevel--;
        }

        return changed;
    }


    /*
        Crystal Drops : the roots , each with the minis that go up to it under it
    */

    static bool DrawDrops( List<CrystalDrop> drops , List<TempleFlames> flames )
    {
        if ( drops.Count == 0 ) return false;

        Header( "Crystal Drops" );
        bool changed = false;

        // ( a parent that isn't in this scene : shown at the top too )
        foreach (var d in drops.Where( d => d.dropParent == null || !drops.Contains( d.dropParent ) )) {
            changed |= DrawDrop( d , drops , flames , 0 );
        }

        return changed;
    }

    // the drop a temple's activity gives its crystals to
    static CrystalDrop DropOf( TempleFlames f ) => f.activity != null ? f.activity.crystalDrop : null;

    static bool DrawDrop( CrystalDrop d , List<CrystalDrop> drops , List<TempleFlames> flames , int depth )
    {
        bool changed = false;
        EditorGUI.indentLevel += depth;

        NameRow( d , d.dropParent == null ? ( d.portal != null ? "root : the island's crystals" : "root" ) : null );

        EditorGUI.indentLevel++;
        EditorGUI.BeginChangeCheck();

        int count = EditorGUILayout.IntSlider( "In Ring" , d.count , 0 , d.crystalsToFill );

        EditorGUILayout.BeginHorizontal();
        bool unlocked = EditorGUILayout.ToggleLeft( new GUIContent( "Unlocked" , "Filled at least once" ) , d.unlocked , GUILayout.Width( 110 ) );
        int rings = Mathf.Max( 0 , EditorGUILayout.IntField( "Full Rings" , d.fullRings ) );
        EditorGUILayout.EndHorizontal();

        if ( EditorGUI.EndChangeCheck() ) {
            d.SetSavedState( count , unlocked || rings > 0 , rings );
            changed = true;
        }

        EditorGUILayout.BeginHorizontal();
        GUILayout.Space( EditorGUI.indentLevel * 15 );
        if ( GUILayout.Button( "Clear" ) ) { d.ClearSaved(); changed = true; }
        if ( GUILayout.Button( new GUIContent( "Fill" , "The ring full" ) ) ) { d.FillCompletely(); changed = true; }
        if ( GUILayout.Button( new GUIContent( "Complete" , "Filled and gone ( the root : the island's crystals all in )" ) ) ) {
            d.CompleteSavedState();
            changed = true;
        }
        EditorGUILayout.EndHorizontal();

        // what gives to it : its temple flames ( their activity's award ) , under it
        foreach (var f in flames.Where( f => DropOf( f ) == d )) {
            changed |= DrawTempleFlames( f );
        }

        EditorGUI.indentLevel--;
        EditorGUI.indentLevel -= depth;

        foreach (var child in drops.Where( c => c.dropParent == d )) {
            changed |= DrawDrop( child , drops , flames , depth + 1 );
        }

        return changed;
    }


    /*
        Temple Flames : its activity done or not ( times ) , every extra lit ( 100% ) , each torch
    */

    static readonly Dictionary<TempleFlames , bool> torchesOpen = new();
    static List<MakeMeshOutOfCrystals> meshes = new(); // ( the island's : the ones on a temple's activity show with it )

    static bool DrawTempleFlames( TempleFlames flames )
    {
        bool changed = false;

        {
            var a = flames.activity;
            string note = a == null ? "no activity" :
                          a.crystalDrop != null ? $"{a.name} : gives {a.numCrystalsAward} crystals to {a.crystalDrop.name}" : a.name;
            NameRow( flames , note );
            EditorGUI.indentLevel++;

            // crystals on a mesh its activity has ( gone once it's done , back for a redo ) : as they're set
            foreach (var m in meshes.Where( m => a != null && m.activity == a )) {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space( EditorGUI.indentLevel * 15 );
                if ( GUILayout.Button( m.name , EditorStyles.linkLabel ) ) {
                    Selection.activeObject = m.gameObject;
                    EditorGUIUtility.PingObject( m.gameObject );
                }
                GUILayout.Label( $"crystals on {m.transform.parent?.name} : {m.state}" +
                                 ( m.crystalDrop != null ? $" , to {m.crystalDrop.name}" : "" ) , EditorStyles.miniLabel );
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
            }

            if ( a != null && !string.IsNullOrEmpty( a.uniqueID ) ) {
                int times = PlayerPrefs.GetInt( ActivityKey( a , "NumTimesCompleted" ) , 0 );
                bool discovered = PlayerPrefs.GetInt( ActivityKey( a , "Discovered" ) , 0 ) == 1;

                EditorGUI.BeginChangeCheck();
                EditorGUILayout.BeginHorizontal();
                bool done = EditorGUILayout.ToggleLeft( new GUIContent( "Done" , "Every mandatory torch lit , at least once" ) , times > 0 , GUILayout.Width( 110 ) );
                int newTimes = Mathf.Max( 0 , EditorGUILayout.IntField( "Times Completed" , times ) );
                EditorGUILayout.EndHorizontal();
                bool newDiscovered = EditorGUILayout.ToggleLeft( "Discovered" , discovered );

                if ( EditorGUI.EndChangeCheck() ) {
                    if ( done != times > 0 ) newTimes = done ? Mathf.Max( 1 , times ) : 0;
                    SetActivity( a , newTimes , newDiscovered || newTimes > 0 );

                    // the mandatory torches go with it ( lit once it's done , back out when it isn't )
                    if ( newTimes > 0 ) flames.LightAllMandatory();
                    else flames.ClearAllMandatory();

                    changed = true;
                }
            } else {
                EditorGUILayout.LabelField( "( no activity , or it has no ID : its done state isn't shown )" , EditorStyles.miniLabel );
            }

            // 100% : every extra lit
            int extras = 0 , extrasLit = 0;

            for ( int i = 0; i < flames.lit.Count && i < flames.extra.Count; i++ ) {
                if ( !flames.extra[i] ) continue;
                extras++;
                if ( flames.lit[i] ) extrasLit++;
            }

            if ( extras > 0 ) {
                bool all100 = extrasLit == extras;
                bool now100 = EditorGUILayout.ToggleLeft( $"100% : every extra lit ( {extrasLit} / {extras} )" , all100 );

                if ( now100 != all100 ) {
                    // ( all of it : done too )
                    if ( now100 && a != null && !string.IsNullOrEmpty( a.uniqueID ) && PlayerPrefs.GetInt( ActivityKey( a , "NumTimesCompleted" ) , 0 ) == 0 ) {
                        SetActivity( a , 1 , true );
                        flames.LightAllMandatory();
                    }

                    if ( now100 ) flames.LightAllExtras();
                    else flames.ClearAllExtras();
                    changed = true;
                }
            }

            // each torch
            torchesOpen.TryGetValue( flames , out bool open );
            open = EditorGUILayout.Foldout( open , "Torches" , true );
            torchesOpen[flames] = open;

            if ( open ) {
                EditorGUI.indentLevel++;

                for ( int i = 0; i < flames.torches.Count && i < flames.lit.Count; i++ ) {
                    var t = flames.torches[i];
                    bool isExtra = i < flames.extra.Count && flames.extra[i];
                    string label = ( t != null ? t.name : "( missing )" ) + ( isExtra ? "  ( extra )" : "" );

                    bool was = flames.lit[i];
                    bool now = EditorGUILayout.ToggleLeft( label , was );

                    if ( now != was ) {
                        flames.SetLit( i , now );
                        changed = true;
                    }
                }

                EditorGUI.indentLevel--;
            }

            EditorGUI.indentLevel--;
        }

        return changed;
    }

    static string ActivityKey( Activity a , string what ) => "Activity_" + a.activityName + " " + a.uniqueID + "_" + what;

    // done this many times ( 0 = not done ) : the keys Activity saves under ( it loads them next time it's in )
    static void SetActivity( Activity a , int times , bool discovered )
    {
        PlayerPrefs.SetInt( ActivityKey( a , "NumTimesCompleted" ) , times );
        PlayerPrefs.SetInt( ActivityKey( a , "Discovered" ) , discovered ? 1 : 0 );
        PlayerPrefs.SetInt( ActivityKey( a , "CurrentlyComplete" ) , times > 0 ? 1 : 0 );
        PlayerPrefs.SetFloat( ActivityKey( a , "AmountComplete" ) , times > 0 ? a.amountToComplete : 0 );
        PlayerPrefs.SetInt( ActivityKey( a , "Started" ) , 0 );
        if ( times == 0 ) PlayerPrefs.SetInt( ActivityKey( a , "FullCompleted" ) , 0 );
    }


    /*
        Bits
    */

    // set here : a whole-scene override waiting from the island toggles ( everything reset / completed next time it
    // loads ) would undo it , so it's dropped
    static void KeepDetails( int island ) =>
        PlayerPrefs.DeleteKey( GameStatePreset.SceneStateKey + (int)GameStatePreset.SceneForIsland( island ) );

    // the island's crystals ( the presets window's number , its row and its details ) : saved , and its open scene's
    // drops show it
    public static void SetCrystals( int island , int count )
    {
        GameProgress.SetIslandCrystals( island , count );
        KeepDetails( island );
        PlayerPrefs.Save();

        // the root drops count from the island's : show it
        var scene = IslandScene( island , out _ , out _ );
        if ( scene.IsValid() && scene.isLoaded ) {
            foreach (var d in All<CrystalDrop>( scene )) d.Refresh();
        }
    }

    // the island's scene : as it's open in the editor , else where it is ( to open it )
    static Scene IslandScene( int island , out string sceneName , out string scenePath )
    {
        string full = GameStatePreset.SceneForIsland( island ).ToString();
        sceneName = full.Substring( full.LastIndexOf( '_' ) + 1 ); // Temple_CanyonIsland -> CanyonIsland
        scenePath = null;

        for ( int i = 0; i < SceneManager.sceneCount; i++ ) {
            var s = SceneManager.GetSceneAt( i );
            if ( s.name != sceneName ) continue;
            scenePath = s.path;
            return s;
        }

        string name = sceneName;
        scenePath = AssetDatabase.FindAssets( "t:Scene " + name ).Select( AssetDatabase.GUIDToAssetPath )
                                 .FirstOrDefault( p => System.IO.Path.GetFileNameWithoutExtension( p ) == name );
        return default;
    }

    static List<T> All<T>( Scene scene ) where T : Component
    {
        var list = new List<T>();
        foreach (var root in scene.GetRootGameObjects()) list.AddRange( root.GetComponentsInChildren<T>( true ) );
        return list;
    }

    static void Header( string text )
    {
        GUILayout.Space( 4 );
        EditorGUILayout.LabelField( text , EditorStyles.boldLabel );
    }

    // its name ( click : select it ) , and a note
    static void NameRow( Component c , string note )
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space( EditorGUI.indentLevel * 15 );

        if ( GUILayout.Button( c.name , EditorStyles.linkLabel ) ) {
            Selection.activeObject = c.gameObject;
            EditorGUIUtility.PingObject( c.gameObject );
        }

        if ( !string.IsNullOrEmpty( note ) ) GUILayout.Label( note , EditorStyles.miniLabel );
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
    }
}
