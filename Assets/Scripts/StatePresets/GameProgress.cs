using System;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

/*

    The save as a list of things done : a row a place, and along it each thing you finish there, in order :

      Tutorial Island   Wiggling  Flying ( from the swoop )  Compass  Collect ( the island done too )
      Ether             Walking
      Mountain ...      Tutorial Done  Crystals Filled ( all in, not yet taken home )  Level Complete ( cut scene played )
      Ending            Game Finished

    On = what comes before it on too ( its row, and the rows it needs ), off = what comes after it off too.
    Works on PlayerPrefs. Drawn by Window > Game State Presets ( GameProgressToggles ) and in game by F11 ( GameStateMenu ).

    An island's Crystals Filled / Level Complete also finishes ( or clears ) what's saved in its own scene ( crystal
    drops, activities ... ) : that's done the next time the island loads ( GameStatePreset.ConsumeSceneStateOverride )

*/
public static class GameProgress
{
    public class Step
    {
        public string       label;
        public Func<bool>   get;
        public Action<bool> set;
    }

    public class Row
    {
        public string     label;
        public List<Step> steps = new List<Step>();
        public int[]      requires = new int[0]; // rows that have to be all done first
        public int        island   = -1;         // an island's row : which ( its details in the presets window )
    }


    // FullState's island order : what we call it, and the ability its tutorial teaches
    static readonly string[] IslandLabels = { "Mountain" , "Temple" , "Shipwreck" , "Forest" , "Lighthouse" , "Cave" , "Valley" };

    static readonly WrenCanDo.Ability[] IslandAbilities =
    {
        WrenCanDo.Ability.Disintegrate , WrenCanDo.Ability.Rewind , WrenCanDo.Ability.Boost , WrenCanDo.Ability.Hover ,
        WrenCanDo.Ability.Magnetize , WrenCanDo.Ability.PlaceBeacon , WrenCanDo.Ability.Targeting
    };

    static List<Row> rows;


    /*
        The save ( PlayerPrefs, same keys as FullState / WrenCanDo )
    */

    static bool Flag( string key ) => PlayerPrefsX.GetBool( key , false );
    static void Flag( string key , bool v ) => PlayerPrefsX.SetBool( key , v );

    // ( not saved yet : seen if it's walked , like the Ether does )
    static bool EtherCutScene( string key ) => PlayerPrefs.HasKey( key ) ? Flag( key ) : Int( "hasLearnedWalk" );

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
        if ( Application.isPlaying && God.instance != null && God.state != null &&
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

    /*
        An island's crystals ( collected + not yet taken home ) out of what it needs ( the Ether gate's ) : the presets
        window's number . Setting it leaves what's saved in the island's scene as it is ( no Scene State override ) .
        Under what it needs : not filled , not complete . Enough , and it was complete : still complete ( all taken home )
    */
    public static int IslandNeeded( int i ) => Needed( i );

    public static int IslandCrystals( int i ) => Ints( "_CrystalsCollectedPerIsland" )[i] + Ints( "_TMPCrystalsCollectedPerIsland" )[i];

    public static void SetIslandCrystals( int i , int total )
    {
        total = Mathf.Max( 0 , total );
        bool complete = Bools( "_IslandsCompleted" )[i] && total >= Needed( i );

        if ( complete ) SetIsland( i , total , 0 , true );
        else SetIsland( i , 0 , total , false );
    }

    // the island's own scene : everything saved in it finished ( or fresh ), next time it loads
    static void SetIslandScene( int i , bool finished ) =>
        PlayerPrefs.SetInt( GameStatePreset.SceneStateKey + (int)GameStatePreset.SceneForIsland( i ) , finished ? 1 : 0 );


    public static List<Row> Rows()
    {
        if ( rows != null ) return rows;

        rows = new List<Row>();

        // the tutorial island in its parts : wiggling , flying ( from the swoop ) , the compass , collecting ( the island done )
        var tutorial = new Row { label = "Tutorial Island" };
        tutorial.steps.Add( new Step
        {
            label = "Wiggling" ,
            get = () => Int( FlyingTutorial.WiggleDoneKey ) ,
            set = v =>
            {
                Int( FlyingTutorial.WiggleDoneKey , v );
                Flag( "_GameStarted" , v );
            }
        } );
        tutorial.steps.Add( new Step
        {
            label = "Flying" ,
            get = () => Int( "hasLearnedFlight" ) ,
            set = v =>
            {
                Int( "hasLearnedFlight" , v );
                Int( "ping" , v );
                Int( "takeOff" , v );
            }
        } );
        tutorial.steps.Add( new Step { label = "Compass" , get = () => Int( PingTutorial.CompassDoneKey ) , set = v => Int( PingTutorial.CompassDoneKey , v ) } );
        tutorial.steps.Add( new Step
        {
            // every start crystal in : the tutorial's over , the portal cut scene played , so the island's done too
            label = "Collect" ,
            get = () => Int( "hasLearnedPing" ) ,
            set = v =>
            {
                Int( "hasLearnedPing" , v );
                Int( "hasLearnedTakeOff" , v );
                Flag( "_TutorialIslandFinished" , v );
                Flag( "_TutorialFinished" , v );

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
        rows.Add( tutorial );

        var ether = new Row { label = "Ether" , requires = new[] { 0 } };
        ether.steps.Add( new Step { label = "First Cut Scene" , get = () => EtherCutScene( EtherTutorialStateManager.FirstCutSceneKey ) ,
                                    set = v => Flag( EtherTutorialStateManager.FirstCutSceneKey , v ) } );
        ether.steps.Add( new Step { label = "Walking" , get = () => Int( "hasLearnedWalk" ) , set = v => Int( "hasLearnedWalk" , v ) } );
        ether.steps.Add( new Step { label = "Second Cut Scene" , get = () => EtherCutScene( EtherTutorialStateManager.SecondCutSceneKey ) ,
                                    set = v => Flag( EtherTutorialStateManager.SecondCutSceneKey , v ) } );
        rows.Add( ether );

        var islandRows = new List<int>();

        for ( int i = 0; i < GameStatePreset.NumIslands; i++ ) {
            int island = i;
            var ability = IslandAbilities[i];
            var row = new Row { label = IslandLabels[i] , requires = new[] { 0 , 1 } , island = i };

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

    public static void TurnOn( int r , int s )
    {
        var row = Rows()[r];
        foreach (int need in row.requires) TurnOn( need , Rows()[need].steps.Count - 1 );

        for ( int k = 0; k <= s; k++ ) {
            if ( !row.steps[k].get() ) row.steps[k].set( true );
        }
    }

    public static void TurnOff( int r , int s )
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

    public static void ClearAll()
    {
        // a blank preset : PlayerPrefs wiped ( the bird's colours kept ), a brand new save
        var blank = ScriptableObject.CreateInstance<GameStatePreset>();
        blank.Apply();
        UnityEngine.Object.DestroyImmediate( blank );
    }

    public static void FillAll()
    {
        int last = Rows().Count - 1;
        TurnOn( last , Rows()[last].steps.Count - 1 );

        // and every ability, not just the islands'
        var all = new GameStatePreset.Abilities();
        all.SetAll( true );
        all.Save();
    }

    // where the next hard load starts : an island through its portal, the rest at their start
    public static void SetStartScene( GameStatePreset.GameScene scene )
    {
        bool island = (int)scene >= 2 && (int)scene < 2 + GameStatePreset.NumIslands;

        PlayerPrefs.SetInt( "_CurrentScene" , (int)scene );
        PlayerPrefs.SetInt( "_CurrentBiome" , island ? 0 : -1 );
        PlayerPrefs.SetInt( "_CurrentQuest" , island ? 0 : -1 );
        PlayerPrefs.SetInt( GameStatePreset.SpawnModeKey , (int)( island ? GameStatePreset.SpawnMode.AtPortal : GameStatePreset.SpawnMode.SceneStart ) );
        PlayerPrefs.SetInt( GameStatePreset.SpawnPortalKey , 0 );
    }
}
