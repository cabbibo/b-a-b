using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

/*
    Island State Controller : put one in an island's scene. Its buttons set the saved state of everything in THIS scene
    that keeps one ( IPersistentState : activities, crystal drops, crystal fillers, shards, shard groups, temple flames ),
    inactive ones included :

      Clear Save    - all of it back to fresh, as if never touched
      100%          - all of it finished
      Random State  - each one somewhere in between ( Seed : the same seed gives the same mix )

    Island ID ( 0 - 6 ) set : the island's crystal count goes with it too ( none / all it needs / some ).
    Best pressed in play mode, so everything shows its new state straight away ( in edit mode the saves are written,
    and show next time you play )
*/
public class IslandStateController : MonoBehaviour
{
    [Tooltip( "Which island this is ( 0 Heaven, 1 Temple, 2 Shipwreck, 3 Treehouse, 4 Lighthouse, 5 Cave, 6 City Ruins ). " +
              "-1 = leave the island's crystal count alone" )]
    public int islandID = -1;

    [Tooltip( "Random State uses this : the same seed, the same mix" )]
    public int seed = 1;

    [Header( "Debug" )]
    public string lastResult;


    [EasyButtons.Button( "Clear Save" )]
    public void ClearSave()
    {
        SetIslandCrystals( 0 ); // ( first : the island's root CrystalDrop then sets it to match its own )

        int n = 0;
        foreach (var s in AllInScene()) {
            s.ResetSavedState();
            n++;
        }
        Done( "Cleared " + n );
    }

    [EasyButtons.Button( "100%" )]
    public void Complete()
    {
        SetIslandCrystals( int.MaxValue ); // ( first : the island's root CrystalDrop then sets it to match its own )

        int n = 0;
        foreach (var s in AllInScene()) {
            s.CompleteSavedState();
            n++;
        }
        Done( "Completed " + n );
    }

    [EasyButtons.Button( "Random State" )]
    public void RandomState()
    {
        var random = new System.Random( seed );

        SetIslandCrystals( -1 , random ); // ( first : the island's root CrystalDrop then sets it to match its own )

        int n = 0;
        foreach (var s in AllInScene()) {
            s.RandomizeSavedState( random );
            n++;
        }
        Done( "Randomized " + n + " ( seed " + seed + " )" );
    }

    [EasyButtons.Button( "Random State ( New Seed )" )]
    public void RandomStateNewSeed()
    {
        seed = Random.Range( 1 , 100000 );
        RandomState();
    }


    // everything in this scene with a saved state, inactive included
    List<IPersistentState> AllInScene()
    {
        var found = new List<IPersistentState>();

        foreach (var root in gameObject.scene.GetRootGameObjects()) {
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>( true )) {
                if ( mb is IPersistentState s ) found.Add( s );
            }
        }

        return found;
    }

    // the island's crystal count : amount ( int.MaxValue = all it needs, -1 = some, random )
    void SetIslandCrystals( int amount , System.Random random = null )
    {
        if ( islandID < 0 ) return;

        int[] collected = PlayerPrefsX.GetIntArray( "_CrystalsCollectedPerIsland" );
        int[] tmp = PlayerPrefsX.GetIntArray( "_TMPCrystalsCollectedPerIsland" );
        int needed = NeededForIsland();

        if ( collected.Length <= islandID ) System.Array.Resize( ref collected , islandID + 1 );
        if ( tmp.Length <= islandID ) System.Array.Resize( ref tmp , islandID + 1 );

        int value = amount == int.MaxValue ? needed : amount < 0 ? ( random != null ? random.Next( 0 , needed + 1 ) : 0 ) : amount;

        collected[islandID] = value;
        tmp[islandID] = 0;
        PlayerPrefsX.SetIntArray( "_CrystalsCollectedPerIsland" , collected );
        PlayerPrefsX.SetIntArray( "_TMPCrystalsCollectedPerIsland" , tmp );

        // playing : the live state too ( it'd write its old numbers back over ours otherwise )
        if ( Application.isPlaying && God.instance != null && God.state != null ) {
            if ( God.state.crystalsCollectedPerIsland.Length > islandID ) God.state.crystalsCollectedPerIsland[islandID] = value;
            if ( God.state.tmpCrystalsCollectedPerIsland.Length > islandID ) God.state.tmpCrystalsCollectedPerIsland[islandID] = 0;
        }
    }

    int NeededForIsland()
    {
        if ( God.instance != null && God.state != null && God.state.crystalsNeededForIslandCompletion != null &&
             God.state.crystalsNeededForIslandCompletion.Length > islandID ) {
            return God.state.crystalsNeededForIslandCompletion[islandID];
        }

        return 100; // ( no game state to ask, in edit mode without the base scene )
    }

    void Done( string what )
    {
        PlayerPrefs.Save();
        lastResult = what + " in " + gameObject.scene.name;
        Debug.Log( "[IslandStateController] " + lastResult , this );
    }
}
