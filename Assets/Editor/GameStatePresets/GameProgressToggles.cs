using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WrenUtils;

/*

    The top of Window > Game State Presets : the save as toggles. A row a place, and along it each thing you finish
    there, in order :

      Tutorial Island   Flying  Take Off  Collect  Island Done
      Ether             Walking
      Mountain ...      Tutorial Done  Crystals Filled ( all in, not yet taken home )  Level Complete ( cut scene played )
      Ending            Game Finished

    Edit mode : click one to change the save. On = what comes before it on too ( its row, and the rows it needs ),
    off = what comes after it off too. Playing : they show the game as it goes ( and can't be clicked ).

    Clear All = a brand new save. Fill All = everything done. Play = the game from Start In, as saved.

    An island's Crystals Filled / Level Complete also finishes ( or clears ) what's saved in its own scene ( crystal
    drops, activities ... ) : that's done the next time the island loads ( GameStatePreset.ConsumeSceneStateOverride )

*/
public static class GameProgressToggles
{
    class Step
    {
        public string       label;
        public Func<bool>   get;
        public Action<bool> set;
    }

    class Row
    {
        public string     label;
        public List<Step> steps = new List<Step>();
        public int[]      requires = new int[0]; // rows that have to be all done first
    }


    // FullState's island order : what we call it, and the ability its tutorial teaches
    static readonly string[] IslandLabels = { "Mountain" , "Temple" , "Shipwreck" , "Forest" , "Lighthouse" , "Cave" , "Valley" };

    static readonly WrenCanDo.Ability[] IslandAbilities =
    {
        WrenCanDo.Ability.Disintegrate , WrenCanDo.Ability.Rewind , WrenCanDo.Ability.Boost , WrenCanDo.Ability.Hover ,
        WrenCanDo.Ability.Magnetize , WrenCanDo.Ability.PlaceBeacon , WrenCanDo.Ability.Call
    };

    const string StartInKey = "GameProgressToggles.StartIn";

    static List<Row> rows;
    static double lastFlush;


    /*
        The save ( PlayerPrefs, same keys as FullState / WrenCanDo )
    */

    static bool Flag( string key ) => PlayerPrefsX.GetBool( key , false );
    static void Flag( string key , bool v ) => PlayerPrefsX.SetBool( key , v );

    static bool Int( string key ) => PlayerPrefs.GetInt( key , 0 ) == 1;
    static void Int( string key , bool v ) => PlayerPrefs.SetInt( key , v ? 1 : 0 );

    static string CanKey( WrenCanDo.Ability a ) => char.ToLower( a.ToString()[0] ) + a.ToString().Substring( 1 );
    static string LearnedKey( WrenCanDo.Ability a ) => "hasLearned" + a;

    static int[] Ints( string key )
    {
        var a = PlayerPrefsX.GetIntArray( key );
        if ( a.Length < GameStatePreset.NumIslands ) Array.Resize( ref a , GameStatePreset.NumIslands );
        return a;
    }

    static bool[] Bools( string key )
    {
        var a = PlayerPrefsX.GetBoolArray( key );
        if ( a.Length < GameStatePreset.NumIslands ) Array.Resize( ref a , GameStatePreset.NumIslands );
        return a;
    }

    // how many island i needs : the game's, else as its portal Crystal Drop says, else BaseScene's 1000
    static int Needed( int i )
    {
        if ( EditorApplication.isPlaying && God.instance != null && God.state != null &&
             God.state.crystalsNeededForIslandCompletion != null && i < God.state.crystalsNeededForIslandCompletion.Length ) {
            return God.state.crystalsNeededForIslandCompletion[i];
        }

        var asset = IslandCrystalsNeeded.Load();
        return asset != null && i < asset.needed.Length && asset.needed[i] > 0 ? asset.needed[i] : 1000;
    }

    static void SetIsland( int i , int collected , int tmp , bool completed )
    {
        var c = Ints( "_CrystalsCollectedPerIsland" );
        var t = Ints( "_TMPCrystalsCollectedPerIsland" );
        var done = Bools( "_IslandsCompleted" );
        c[i] = collected;
        t[i] = tmp;
        done[i] = completed;
        PlayerPrefsX.SetIntArray( "_CrystalsCollectedPerIsland" , c );
        PlayerPrefsX.SetIntArray( "_TMPCrystalsCollectedPerIsland" , t );
        PlayerPrefsX.SetBoolArray( "_IslandsCompleted" , done );
    }

    // the island's own scene : everything saved in it finished ( or fresh ), next time it loads
    static void SetIslandScene( int i , bool finished ) =>
        PlayerPrefs.SetInt( GameStatePreset.SceneStateKey + (int)GameStatePreset.SceneForIsland( i ) , finished ? 1 : 0 );


    static List<Row> Rows()
    {
        if ( rows != null ) return rows;

        rows = new List<Row>();

        var tutorial = new Row { label = "Tutorial Island" };
        tutorial.steps.Add( new Step
        {
            label = "Flying" ,
            get = () => Int( "hasLearnedFlight" ) ,
            set = v =>
            {
                Int( "hasLearnedFlight" , v );
                Flag( "_GameStarted" , v );
                Int( "ping" , v );
                Int( "takeOff" , v );
            }
        } );
        tutorial.steps.Add( new Step { label = "Take Off" , get = () => Int( "hasLearnedTakeOff" ) , set = v => Int( "hasLearnedTakeOff" , v ) } );
        tutorial.steps.Add( new Step
        {
            label = "Collect" ,
            get = () => Int( "hasLearnedPing" ) ,
            set = v =>
            {
                Int( "hasLearnedPing" , v );

                // every start crystal collected : a full body
                if ( v && !PlayerPrefs.HasKey( WrenShardManager.FullBodyPlusKey ) ) {
                    PlayerPrefs.DeleteKey( "Shards" );
                    PlayerPrefs.SetInt( WrenShardManager.FullBodyPlusKey , 0 );
                } else if ( !v ) {
                    PlayerPrefs.DeleteKey( WrenShardManager.FullBodyPlusKey );
                    PlayerPrefs.SetInt( "Shards" , 0 );
                }
            }
        } );
        tutorial.steps.Add( new Step
        {
            label = "Island Done" ,
            get = () => Flag( "_TutorialIslandFinished" ) ,
            set = v =>
            {
                Flag( "_TutorialIslandFinished" , v );
                Flag( "_TutorialFinished" , v );
            }
        } );
        rows.Add( tutorial );

        var ether = new Row { label = "Ether" , requires = new[] { 0 } };
        ether.steps.Add( new Step { label = "Walking" , get = () => Int( "hasLearnedWalk" ) , set = v => Int( "hasLearnedWalk" , v ) } );
        rows.Add( ether );

        var islandRows = new List<int>();

        for ( int i = 0; i < GameStatePreset.NumIslands; i++ ) {
            int island = i;
            var ability = IslandAbilities[i];
            var row = new Row { label = IslandLabels[i] , requires = new[] { 0 , 1 } };

            row.steps.Add( new Step
            {
                label = "Tutorial Done" ,
                get = () => Int( LearnedKey( ability ) ) ,
                set = v =>
                {
                    Int( CanKey( ability ) , v );
                    Int( LearnedKey( ability ) , v );
                }
            } );

            // all its crystals in, not yet taken home ( waiting in tmp )
            row.steps.Add( new Step
            {
                label = "Crystals Filled" ,
                get = () => Ints( "_CrystalsCollectedPerIsland" )[island] + Ints( "_TMPCrystalsCollectedPerIsland" )[island] >= Needed( island ) ,
                set = v =>
                {
                    if ( v ) {
                        if ( Ints( "_CrystalsCollectedPerIsland" )[island] + Ints( "_TMPCrystalsCollectedPerIsland" )[island] < Needed( island ) ) {
                            SetIsland( island , 0 , Needed( island ) , false );
                        }
                    } else {
                        SetIsland( island , 0 , 0 , false );
                    }

                    SetIslandScene( island , v );
                }
            } );

            // taken home, its cut scene played
            row.steps.Add( new Step
            {
                label = "Level Complete" ,
                get = () => Bools( "_IslandsCompleted" )[island] ,
                set = v =>
                {
                    if ( v ) SetIsland( island , Needed( island ) , 0 , true );
                    else SetIsland( island , 0 , Needed( island ) , false ); // ( back to filled, not taken home )

                    SetIslandScene( island , true );
                }
            } );

            islandRows.Add( rows.Count );
            rows.Add( row );
        }

        var requiresAll = new List<int> { 0 , 1 };
        requiresAll.AddRange( islandRows );

        var ending = new Row { label = "Ending" , requires = requiresAll.ToArray() };
        ending.steps.Add( new Step
        {
            label = "Game Finished" ,
            get = () => Flag( "_GameFinished" ) ,
            set = v =>
            {
                Flag( "_GameFinished" , v );
                Flag( "_IslandDiscovered" , v || Flag( "_IslandDiscovered" ) );
            }
        } );
        rows.Add( ending );

        return rows;
    }


    /*
        Turning on / off, with what goes with it
    */

    static void TurnOn( int r , int s )
    {
        var row = Rows()[r];
        foreach (int need in row.requires) TurnOn( need , Rows()[need].steps.Count - 1 );

        for ( int k = 0; k <= s; k++ ) {
            if ( !row.steps[k].get() ) row.steps[k].set( true );
        }
    }

    static void TurnOff( int r , int s )
    {
        var row = Rows()[r];

        for ( int k = row.steps.Count - 1; k >= s; k-- ) {
            if ( row.steps[k].get() ) row.steps[k].set( false );
        }

        // the rows that need this one done
        for ( int other = 0; other < Rows().Count; other++ ) {
            if ( Array.IndexOf( Rows()[other].requires , r ) >= 0 ) TurnOff( other , 0 );
        }
    }

    static void ClearAll()
    {
        // a blank preset : PlayerPrefs wiped ( the bird's colours kept ), a brand new save
        var blank = ScriptableObject.CreateInstance<GameStatePreset>();
        blank.Apply();
        UnityEngine.Object.DestroyImmediate( blank );
    }

    static void FillAll()
    {
        int last = Rows().Count - 1;
        TurnOn( last , Rows()[last].steps.Count - 1 );

        // and every ability, not just the islands'
        var all = new GameStatePreset.Abilities();
        all.SetAll( true );
        all.Save();
    }

    // where Play starts : an island through its portal, the rest at their start
    static void SetStartScene( GameStatePreset.GameScene scene )
    {
        bool island = (int)scene >= 2 && (int)scene < 2 + GameStatePreset.NumIslands;

        PlayerPrefs.SetInt( "_CurrentScene" , (int)scene );
        PlayerPrefs.SetInt( "_CurrentBiome" , island ? 0 : -1 );
        PlayerPrefs.SetInt( "_CurrentQuest" , island ? 0 : -1 );
        PlayerPrefs.SetInt( GameStatePreset.SpawnModeKey , (int)( island ? GameStatePreset.SpawnMode.AtPortal : GameStatePreset.SpawnMode.SceneStart ) );
        PlayerPrefs.SetInt( GameStatePreset.SpawnPortalKey , 0 );
    }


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
            var all = Rows();

            for ( int r = 0; r < all.Count; r++ ) {
                var row = all[r];
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label( row.label , GUILayout.Width( 100 ) );

                for ( int s = 0; s < row.steps.Count; s++ ) {
                    bool was = row.steps[s].get();
                    GUI.backgroundColor = was ? on : oldBg;
                    bool now = GUILayout.Toggle( was , row.steps[s].label , "Button" , GUILayout.Height( 20 ) );
                    GUI.backgroundColor = oldBg;

                    if ( now != was ) {
                        if ( now ) TurnOn( r , s );
                        else TurnOff( r , s );
                        PlayerPrefs.Save();
                    }
                }

                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Space( 4 );
            EditorGUILayout.BeginHorizontal();

            if ( GUILayout.Button( new GUIContent( "Clear All" , "A brand new save ( the bird's colours kept )" ) ) &&
                 EditorUtility.DisplayDialog( "Clear All?" , "Wipe the save back to a brand new game?" , "Clear" , "Cancel" ) ) {
                ClearAll();
                GameStatePresetLoader.ClearLastLoaded();
            }

            if ( GUILayout.Button( new GUIContent( "Fill All" , "Everything done, every island complete, the game finished" ) ) ) {
                FillAll();
                PlayerPrefs.Save();
                GameStatePresetLoader.ClearLastLoaded();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            var startIn = (GameStatePreset.GameScene)EditorPrefs.GetInt( StartInKey , (int)GameStatePreset.GameScene.TheEther );
            var picked = (GameStatePreset.GameScene)EditorGUILayout.EnumPopup( "Start In" , startIn );
            if ( picked != startIn ) EditorPrefs.SetInt( StartInKey , (int)picked );

            if ( GUILayout.Button( new GUIContent( "Play" , "Start the game here with the save as above" ) , GUILayout.Width( 60 ) ) ) {
                SetStartScene( picked );
                PlayerPrefs.Save();
                GameStatePresetLoader.PlaySave();
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
