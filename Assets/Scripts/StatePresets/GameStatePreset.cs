using System;
using System.Collections.Generic;
using UnityEngine;

/*

    A full snapshot of the save (PlayerPrefs) that can be written back in one go.

    Apply() wipes PlayerPrefs and writes exactly what this preset describes, so loading
    a preset is deterministic: per-object saves (shards, crystal fillers, activities)
    go back to fresh unless you add them to extraPrefs.

    Use Window > Game State Presets to click-load these (it restarts play mode from BaseScene).

*/
[CreateAssetMenu( menuName = "Wren/Game State Preset" , fileName = "New Game State Preset" )]
public class GameStatePreset : ScriptableObject
{

    // Must match SceneController.scenes on the God prefab in BaseScene
    public enum GameScene
    {
        TheEther                = 0,
        TutorialIsland          = 1,
        Heaven_MountainIsland   = 2,
        Temple_CanyonIsland     = 3,
        Shipwreck_DesertIsland  = 4,
        Treehouse_TreeIsland    = 5,
        Lighthouse_IslandIsland = 6,
        Cave_CaveIsland         = 7,
        CityRuins_ValleyIsland  = 8,
        ActivityPrefabWorkspace = 9,
        BirdPrefabWorkspace     = 10,
        NewBirdsTest            = 11,   // "new birds test" , added by SceneController.OnEnable
    }

    public enum SpawnMode
    {
        SceneStart,     // the scene's baseStartPosition
        AtObjectNamed,  // a transform in the loaded scene with this name (inactive objects included)
        CustomPosition, // an exact world position
        AtPortal,       // a portal's startPoint in the loaded scene, like arriving through it
    }

    // Must match FullState.islandNames in BaseScene. Island i lives in scene i + 2.
    public const int NumIslands = 7;

    public static readonly string[] IslandNames =
        { "Heaven" , "Temple" , "Shipwreck" , "Treehouse" , "Lighthouse" , "Cave" , "City Ruins" };

    public static GameScene SceneForIsland( int islandID ) => (GameScene)(islandID + 2);


    // Read once by WrenUtils.Scene.SetWrenStartPosition on the first load after a preset is applied
    public const string SpawnModeKey   = "_PresetSpawnMode";
    public const string SpawnObjectKey = "_PresetSpawnObject";
    public const string SpawnPortalKey = "_PresetSpawnPortal";


    [Serializable]
    public class Abilities
    {
        [Header( "Can Do" )]
        public bool takeOff;
        public bool hover;
        public bool boost;
        public bool ping;
        public bool disintegrate;
        [UnityEngine.Serialization.FormerlySerializedAs( "call" )] public bool targeting;
        public bool magnetize;
        public bool placeBeacon;
        public bool rewind;
        public bool carry;

        [Header( "Has Learned" )]
        public bool hasLearnedFlight;
        public bool hasLearnedTakeOff;
        public bool hasLearnedHover;
        public bool hasLearnedBoost;
        public bool hasLearnedPing;
        public bool hasLearnedDisintegrate;
        [UnityEngine.Serialization.FormerlySerializedAs( "hasLearnedCall" )] public bool hasLearnedTargeting;
        public bool hasLearnedMagnetize;
        public bool hasLearnedPlaceBeacon;
        public bool hasLearnedRewind;
        public bool hasLearnedCarry;
        public bool hasLearnedWalk;

        // Same keys WrenCanDo uses
        private void Each( Action<string , Func<bool> , Action<bool>> f )
        {
            f( "takeOff" , () => takeOff , v => takeOff = v );
            f( "hover" , () => hover , v => hover = v );
            f( "boost" , () => boost , v => boost = v );
            f( "ping" , () => ping , v => ping = v );
            f( "disintegrate" , () => disintegrate , v => disintegrate = v );
            f( "targeting" , () => targeting , v => targeting = v );
            f( "magnetize" , () => magnetize , v => magnetize = v );
            f( "placeBeacon" , () => placeBeacon , v => placeBeacon = v );
            f( "rewind" , () => rewind , v => rewind = v );
            f( "carry" , () => carry , v => carry = v );

            f( "hasLearnedFlight" , () => hasLearnedFlight , v => hasLearnedFlight = v );
            f( "hasLearnedTakeOff" , () => hasLearnedTakeOff , v => hasLearnedTakeOff = v );
            f( "hasLearnedHover" , () => hasLearnedHover , v => hasLearnedHover = v );
            f( "hasLearnedBoost" , () => hasLearnedBoost , v => hasLearnedBoost = v );
            f( "hasLearnedPing" , () => hasLearnedPing , v => hasLearnedPing = v );
            f( "hasLearnedDisintegrate" , () => hasLearnedDisintegrate , v => hasLearnedDisintegrate = v );
            f( "hasLearnedTargeting" , () => hasLearnedTargeting , v => hasLearnedTargeting = v );
            f( "hasLearnedMagnetize" , () => hasLearnedMagnetize , v => hasLearnedMagnetize = v );
            f( "hasLearnedPlaceBeacon" , () => hasLearnedPlaceBeacon , v => hasLearnedPlaceBeacon = v );
            f( "hasLearnedRewind" , () => hasLearnedRewind , v => hasLearnedRewind = v );
            f( "hasLearnedCarry" , () => hasLearnedCarry , v => hasLearnedCarry = v );
            f( "hasLearnedWalk" , () => hasLearnedWalk , v => hasLearnedWalk = v );
        }

        public void Save() => Each( ( key , get , _ ) => PlayerPrefs.SetInt( key , get() ? 1 : 0 ) );
        public void Load() => Each( ( key , _ , set ) => set( PlayerPrefs.GetInt( key , 0 ) == 1 ) );
        public void SetAll( bool v ) => Each( ( _ , __ , set ) => set( v ) );
    }


    public enum PrefType { Int , Float , String }

    [Serializable]
    public class PrefOverride
    {
        public string   key;
        public PrefType type;
        public int      intValue;
        public float    floatValue;
        public string   stringValue;

        public void Write()
        {
            if ( string.IsNullOrEmpty( key ) ) {
                return;
            }

            switch (type) {
                case PrefType.Int:
                    PlayerPrefs.SetInt( key , intValue );
                    break;
                case PrefType.Float:
                    PlayerPrefs.SetFloat( key , floatValue );
                    break;
                case PrefType.String:
                    PlayerPrefs.SetString( key , stringValue ?? "" );
                    break;
            }
        }
    }


    [Tooltip( "Lower numbers show first in the presets window" )]
    public int sortOrder = 100;

    [TextArea( 2 , 5 )]
    public string description;

    [Header( "Where" )]
    public GameScene scene = GameScene.TutorialIsland;

    [Tooltip( "Portal/biome we 'came from'. -1 = none (no portal fly-in)" )]
    public int currentBiomeID = -1;

    public int currentQuestID = -1;

    public SpawnMode spawnMode = SpawnMode.SceneStart;
    public string    spawnObjectName;
    public Vector3   customPosition;

    [Tooltip( "Index into the scene's portals (islands only have one, 0). Set Current Biome ID to the same to get the portal fly-in" )]
    public int portalIndex;

    [Header( "Progress" )]
    public bool gameStarted;
    public bool tutorialFinished;
    public bool tutorialIslandFinished;
    public bool islandDiscovered;
    public bool gameFinished;

    // Drawn as a per-island table by the custom inspector
    public bool[] islandsCompleted              = new bool[NumIslands];
    public int[]  crystalsCollectedPerIsland    = new int[NumIslands];
    public int[]  tmpCrystalsCollectedPerIsland = new int[NumIslands];

    public int newIslandDiscovered = -1;
    public int newIslandCompleted  = -1;

    [Tooltip( "Crystals the bird has. With a full body ( below, or once the tutorial island's done ) : extra ones carried, on top of a full body of feathers" )]
    public int   shards;
    [Tooltip( "A full body of feathers ( always, once the tutorial island's done ) : Shards are then just the extras on top" )]
    public bool  fullBody;
    public float totalTimeInGame;

    [Header( "Bird" )]
    public Abilities abilities = new Abilities();

    [Tooltip( "Keep the bird's current hues instead of rolling new random ones" )]
    public bool keepBirdColors = true;

    [Header( "Anything Else" )]
    [Tooltip( "Raw PlayerPrefs written after everything else, e.g. shard_collected_<id> or Activity_<name>_FullCompleted" )]
    public List<PrefOverride> extraPrefs = new List<PrefOverride>();


    private static T[] Sized<T>( T[] src , int size )
    {
        var result = new T[size];

        if ( src != null ) {
            Array.Copy( src , result , Mathf.Min( src.Length , size ) );
        }

        return result;
    }


    public void Apply()
    {

        // Things worth keeping across presets
        float[] hues = null;

        if ( keepBirdColors && PlayerPrefs.HasKey( "_Hue1" ) ) {
            hues = new[]
            {
                PlayerPrefs.GetFloat( "_Hue1" ) , PlayerPrefs.GetFloat( "_Hue2" ) ,
                PlayerPrefs.GetFloat( "_Hue3" ) , PlayerPrefs.GetFloat( "_Hue4" )
            };
        }

        bool hasUserId = PlayerPrefs.HasKey( "userId" );
        int userId = PlayerPrefs.GetInt( "userId" );


        PlayerPrefs.DeleteAll();


        if ( hues != null ) {
            PlayerPrefs.SetFloat( "_Hue1" , hues[0] );
            PlayerPrefs.SetFloat( "_Hue2" , hues[1] );
            PlayerPrefs.SetFloat( "_Hue3" , hues[2] );
            PlayerPrefs.SetFloat( "_Hue4" , hues[3] );
        }

        if ( hasUserId ) {
            PlayerPrefs.SetInt( "userId" , userId );
        }


        // Same keys as FullState.UpdateState
        PlayerPrefsX.SetBool( "_GameStarted" , gameStarted );
        PlayerPrefsX.SetBool( "_TutorialFinished" , tutorialFinished );
        PlayerPrefsX.SetBool( "_TutorialIslandFinished" , tutorialIslandFinished );
        PlayerPrefsX.SetBool( "_IslandDiscovered" , islandDiscovered );
        PlayerPrefsX.SetBool( "_GameFinished" , gameFinished );

        PlayerPrefs.SetInt( "_CurrentScene" , (int)scene );
        PlayerPrefs.SetInt( "_CurrentBiome" , currentBiomeID );
        PlayerPrefs.SetInt( "_CurrentQuest" , currentQuestID );

        PlayerPrefs.SetInt( "_TotalSecondsInGame" , (int)totalTimeInGame );

        PlayerPrefs.SetInt( "_NewIslandDiscovered" , newIslandDiscovered );
        PlayerPrefs.SetInt( "_NewIslandCompleted" , newIslandCompleted );

        PlayerPrefsX.SetIntArray( "_CrystalsCollectedPerIsland" , Sized( crystalsCollectedPerIsland , NumIslands ) );
        PlayerPrefsX.SetIntArray( "_TMPCrystalsCollectedPerIsland" , Sized( tmpCrystalsCollectedPerIsland , NumIslands ) );
        PlayerPrefsX.SetBoolArray( "_IslandsCompleted" , Sized( islandsCompleted , NumIslands ) );

        // a full body ( past the tutorial island ) : the bird works out how many that is when it loads, Shards on top
        if ( fullBody || tutorialIslandFinished ) {
            PlayerPrefs.DeleteKey( "Shards" );
            PlayerPrefs.SetInt( WrenShardManager.FullBodyPlusKey , shards );
        } else {
            PlayerPrefs.DeleteKey( WrenShardManager.FullBodyPlusKey );
            PlayerPrefs.SetInt( "Shards" , shards );
        }

        abilities.Save();


        // Spawn
        PlayerPrefsX.SetVector3( "_LastPosition" , spawnMode == SpawnMode.CustomPosition ? customPosition : Vector3.zero );

        if ( spawnMode == SpawnMode.SceneStart ) {
            PlayerPrefs.SetInt( SpawnModeKey , (int)SpawnMode.SceneStart );
        } else if ( spawnMode == SpawnMode.AtObjectNamed ) {
            PlayerPrefs.SetInt( SpawnModeKey , (int)SpawnMode.AtObjectNamed );
            PlayerPrefs.SetString( SpawnObjectKey , spawnObjectName ?? "" );
        } else if ( spawnMode == SpawnMode.AtPortal ) {
            PlayerPrefs.SetInt( SpawnModeKey , (int)SpawnMode.AtPortal );
            PlayerPrefs.SetInt( SpawnPortalKey , portalIndex );
        }


        foreach (var pref in extraPrefs) {
            pref.Write();
        }

        PlayerPrefs.Save();

    }


    // Fills this preset from whatever is in PlayerPrefs right now
    public void CaptureFromCurrentSave()
    {
        gameStarted = PlayerPrefsX.GetBool( "_GameStarted" , false );
        tutorialFinished = PlayerPrefsX.GetBool( "_TutorialFinished" , false );
        tutorialIslandFinished = PlayerPrefsX.GetBool( "_TutorialIslandFinished" , false );
        islandDiscovered = PlayerPrefsX.GetBool( "_IslandDiscovered" , false );
        gameFinished = PlayerPrefsX.GetBool( "_GameFinished" , false );

        scene = (GameScene)PlayerPrefs.GetInt( "_CurrentScene" , 1 );
        currentBiomeID = PlayerPrefs.GetInt( "_CurrentBiome" , -1 );
        currentQuestID = PlayerPrefs.GetInt( "_CurrentQuest" , -1 );

        totalTimeInGame = PlayerPrefs.GetInt( "_TotalSecondsInGame" , 0 );

        newIslandDiscovered = PlayerPrefs.GetInt( "_NewIslandDiscovered" , -1 );
        newIslandCompleted = PlayerPrefs.GetInt( "_NewIslandCompleted" , -1 );

        crystalsCollectedPerIsland = Sized( PlayerPrefsX.GetIntArray( "_CrystalsCollectedPerIsland" ) , NumIslands );
        tmpCrystalsCollectedPerIsland = Sized( PlayerPrefsX.GetIntArray( "_TMPCrystalsCollectedPerIsland" ) , NumIslands );
        islandsCompleted = Sized( PlayerPrefsX.GetBoolArray( "_IslandsCompleted" ) , NumIslands );

        shards = PlayerPrefs.GetInt( "Shards" , 0 );

        // playing : the bird knows its body, so just the extras ( and whether the body's full )
        if ( Application.isPlaying && WrenUtils.God.wren != null && WrenUtils.God.wren.shards != null ) {
            var s = WrenUtils.God.wren.shards;
            fullBody = s.numShards >= s.numShardsInBody;
            if ( fullBody ) shards = s.numExtraShards;
        }

        abilities.Load();

        spawnMode = SpawnMode.CustomPosition;
        customPosition = PlayerPrefsX.GetVector3( "_LastPosition" , Vector3.zero );
    }


    /*

        Window > Game State Presets' toggles set an island Crystals Filled / Level Complete ( or back off ) : what's
        saved in that island's own scene ( crystal drops, activities, shards ... ) can't be set from out here, so it's
        left as this, + the scene's index : 1 = everything in it finished, 0 = fresh. WrenUtils.Scene does it the next
        time that scene loads, once

    */
    public const string SceneStateKey = "_PresetSceneState_";

    public static void ConsumeSceneStateOverride( WrenUtils.Scene sceneRoot , int sceneIndex )
    {
        string key = SceneStateKey + sceneIndex;

        if ( !PlayerPrefs.HasKey( key ) ) {
            return;
        }

        bool finished = PlayerPrefs.GetInt( key ) == 1;
        PlayerPrefs.DeleteKey( key );

        // the island counts are the save's : the crystal drops' own reset / complete set them too, so they go back after
        var state = WrenUtils.God.state;
        int[] collected = state != null ? (int[])state.crystalsCollectedPerIsland.Clone() : null;
        int[] tmp = state != null ? (int[])state.tmpCrystalsCollectedPerIsland.Clone() : null;

        int n = 0;

        foreach (var root in sceneRoot.gameObject.scene.GetRootGameObjects()) {
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>( true )) {
                if ( mb is IPersistentState s ) {
                    if ( finished ) s.CompleteSavedState();
                    else s.ResetSavedState();
                    n++;
                }
            }
        }

        if ( state != null ) {
            Array.Copy( collected , state.crystalsCollectedPerIsland , Mathf.Min( collected.Length , state.crystalsCollectedPerIsland.Length ) );
            Array.Copy( tmp , state.tmpCrystalsCollectedPerIsland , Mathf.Min( tmp.Length , state.tmpCrystalsCollectedPerIsland.Length ) );
            state.UpdateState();
        }

        PlayerPrefs.Save();
        Debug.Log( $"[GameStatePreset] {( finished ? "Finished" : "Cleared" )} {n} saved things in {sceneRoot.gameObject.scene.name}" );
    }


    /*

        Called by WrenUtils.Scene when placing the bird after a hard load.
        Only fires once per applied preset, then the normal last-position saving takes over.

    */
    public static bool TryConsumeSpawnOverride( WrenUtils.Scene sceneRoot , out Vector3 position )
    {
        position = Vector3.zero;

        if ( !PlayerPrefs.HasKey( SpawnModeKey ) ) {
            return false;
        }

        var mode = (SpawnMode)PlayerPrefs.GetInt( SpawnModeKey );
        string objectName = PlayerPrefs.GetString( SpawnObjectKey , "" );
        int portal = PlayerPrefs.GetInt( SpawnPortalKey , 0 );

        PlayerPrefs.DeleteKey( SpawnModeKey );
        PlayerPrefs.DeleteKey( SpawnObjectKey );
        PlayerPrefs.DeleteKey( SpawnPortalKey );

        var baseStartPosition = sceneRoot.baseStartPosition;

        if ( mode == SpawnMode.AtPortal ) {
            var portals = sceneRoot.portals;

            if ( portals != null && portal >= 0 && portal < portals.Length && portals[portal] != null && portals[portal].startPoint != null ) {
                position = portals[portal].startPoint.position;
                return true;
            }

            Debug.LogWarning( $"[GameStatePreset] No portal {portal} in {sceneRoot.gameObject.scene.name}, using scene start" );
        }

        if ( mode == SpawnMode.AtObjectNamed && !string.IsNullOrEmpty( objectName ) ) {

            foreach (var root in sceneRoot.gameObject.scene.GetRootGameObjects()) {
                foreach (var t in root.GetComponentsInChildren<Transform>( true )) {
                    if ( t.name == objectName ) {
                        position = t.position;
                        return true;
                    }
                }
            }

            Debug.LogWarning( $"[GameStatePreset] No object named '{objectName}' in {sceneRoot.gameObject.scene.name}, using scene start" );
        }

        if ( baseStartPosition == null ) {
            return false;
        }

        position = baseStartPosition.position;
        return true;
    }
}
