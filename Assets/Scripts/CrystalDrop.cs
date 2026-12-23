using System.Collections;
using System.Collections.Generic;
using MagicCurve;
using UnityEngine;
using WrenUtils;

/*
    Crystal Drop : somewhere to bring your crystals. A ring round its Central Crystal fills in, crystal by crystal,
    and as the fill passes each Crystal Point that point lights up and its curve to the Focus Point animates in.

    With a Drop Parent ( a mini dropper ) : the first time the whole ring fills, it's unlocked - the meta curve back to
    the parent's crystal animates in and every crystal in the ring sucks off up it into the parent's ring. After that
    every drop here goes straight up the meta curve ( the camera cuts to the parent to watch them arrive ).

    No Drop Parent ( the root, back to the Ether ) : quantized. Only when the whole ring's full do they all go bright and
    fly off along the point curves down to the Focus Point ( the portal ), then the ring's empty and waits to fill again.
    Counts the full rings. Crystals count toward the island ( God.state ) once they reach the root's ring.

    Saves how many are in the ring, whether it's been filled ( unlocked ) and the full rings, under Save ID. Except the
    root with a portal : its island's crystal count ( God.state, what IslandCrystalCollection shows ) is the one truth,
    its ring worked out from that ( the count less its full rings' worth ), and setting its state sets the island's count.
    The On Fill objects get toggled the first time it fills, and stay that way every time the scene loads after.

    The crystals are simulated here ( CPU, a few physics steps' worth each frame ) and drawn instanced, so it works the
    same in edit mode : Test Drop sends a pretend trail of crystals in, and nothing gets saved.
*/
[ExecuteAlways]
public partial class CrystalDrop : MonoBehaviour, IPersistentState, IUsesPreset
{
    [Section( "Preset" )]
    [Tooltip( "Its settings come from here ( live : edit the preset, every CrystalDrop using it follows ). Its scene references + saved state stay its own" )]
    public CrystalDropPreset preset;
    [Tooltip( "How it builds itself ( its Generator section gets these when it's put here ). Empty = it's put together by hand, no building" )]
    public CrystalDropGeneratorPreset generatorPreset;
    [Tooltip( "Every material it uses ( the ring's crystals, completed rings, cut crystals, spheres, arm lines, curves, logo ), put on all its pieces" )]
    public CrystalDropLook look;

    [Section( "Look" )]
    [Tooltip( "Its own copy of its Look's ( or, built with none, the default look's ) : tune it here, Save To Preset puts it back on the Look" )]
    public CrystalDropLookSettings lookSettings = new();

    [Section( "Crystal Drop" )]
    [Tooltip( "What it saves under. Filled in for you : keep it unique ( duplicating one copies it, press New Save ID )" )]
    public string saveID;
    [Tooltip( "The ring goes round this, in its x / y" )]
    public Transform centralCrystal;
    [Tooltip( "Meters at scale 1 : times the dropper's own scale, like everything it generates" )]
    public float ringRadius = 6;

    // its own scale ( x : keep it even ), and the ring's real radius with it
    public float DropScale  => Mathf.Max( 1e-5f , Mathf.Abs( transform.lossyScale.x ) );
    public float RingRadius => ringRadius * DropScale;

    [Min( 1 )] public int crystalsToFill = 50;
    [Tooltip( "Each one : the point, with its curve to the Focus Point as a child ( animates in when it lights, the root's " +
              "crystals fly down it ). Any other mesh renderers under it turn on while it's lit" )]
    public GameObject[] crystalPoints = new GameObject[7];
    public Transform focusPoint;

    [Tooltip( "Where they go once it's filled. Empty = this is the root : back to the Ether, only sending full rings" )]
    public CrystalDrop dropParent;
    [Tooltip( "From the Focus Point up to the Drop Parent's central crystal : animates in when it unlocks, and the crystals go up it" )]
    public Curve metaCurve;
    [Tooltip( "Off : once it's unlocked, every drop goes straight up to the Drop Parent. On : it fills the ring again each time, " +
              "and only sends them all up once it's full ( the first fill unlocks it either way )" )]
    public bool  quantizeGiving = false;
    [Tooltip( "Quantized , after it's unlocked : a full ring goes off like the portal's - bright , off down the point curves to " +
              "the focus point , and on up the meta curve - and the points empty to fill again ( the meta curve stays ) . " +
              "Off = they go straight up the meta curve from the ring" )]
    public bool  fireWhenFull = true;

    // quantized + firing : the points fill again each ring ( not all lit for good once it's unlocked )
    bool RefillsPoints => !IsRoot && quantizeGiving && fireWhenFull;

    [Section( "Root ( no Drop Parent )" )]
    [Tooltip( "Which island the crystals count toward ( like IslandCrystalCollection )" )]
    public Portal portal;
    public bool   isEther;
    [Tooltip( "Island Crystals To Complete : how many crystals this island needs, all told, to be complete ( the island's portal " +
              "dropper only, not the Ether's ). Written to Resources/IslandCrystalsNeeded as you edit it, which the game state reads. " +
              "The island's count only goes up a whole ring at a time, so a multiple of Crystals To Fill" )]
    public int    islandCrystalsToComplete = 1000;

    [Section( "On Fill ( first time, stays that way )" )]
    public GameObject[] turnOnWhenFilled;
    public GameObject[] turnOffWhenFilled;

    [Section( "Dropping" )]
    public float triggerDistance = 20; // how close to the central crystal the bird has to get
    public float armDistance     = 3;  // and how much further than that away to drop again
    [Tooltip( "On : flying up to it drops nothing. It only fills from an Activity finishing ( one with this as its Crystal Drop, " +
              "giving its reward )" )]
    public bool  onlyFillOnActivityComplete = false;

    [Section( "Crystals" )]
    [Tooltip( "Empty = the bird's shard mesh" )]
    public Mesh     crystalMesh;
    [Tooltip( "Empty = Custom/CrystalDropCrystal ( needs GPU instancing on ). The NewTruth crown's CollectionCrown material works too" )]
    public Material crystalMaterial;
    [Tooltip( "Everything faster ( 2 ) or slower ( .5 ) : the fill, the curves animating, travelling, the waits, the camera" )]
    public float overallSpeed     = 1;
    public float crystalSize      = .5f;
    [Tooltip( "Re-samples the curves every second so moving them shows ( always in edit mode ). Off in play : ~3ms each time, " +
              "and they only get re-sampled when something's changed or the dropper moves. Turn on to move curves while playing" )]
    public bool  watchPathsInPlay = false;
    [Tooltip( "Meters each crystal can sit in or out from the ring's radius" )]
    public float ringRandomness   = 1;
    [Range( 0 , 1 ), Tooltip( "How much each crystal's size can differ ( .3 = 70% - 130% )" )]
    public float scaleRandomness  = .3f;
    [Tooltip( "Randomness Weight : how many crystals land how far from no change, for the ring + scale randomness. Left ( 0 ) = right " +
              "at the ring's radius / their own size, right ( 1 ) = the full randomness. Flat = any amount as likely, high on the " +
              "left = bunched up at the radius, high on the right = mostly out at the edges" )]
    public AnimationCurve randomnessWeight = AnimationCurve.Linear( 0 , 1 , 1 , 1 );
    [Range( -1 , 1 ), Tooltip( "Randomness Center Offset : which way the ring randomness goes from the ring's radius. 0 = in and out " +
              "round it, 1 = only outward ( thickest at the radius, thinning out ), -1 = only inward" )]
    public float randomnessCenterOffset = 0;
    [Tooltip( "Seconds for a whole ring's worth to fill in round the ring, from the first to the last. Fewer take that much " +
              "less ( 2 of a 50 ring : 2 / 50 of it ), down to Min Fill Time" )]
    public float fillTime         = 5;
    [Tooltip( "However few you bring, they take at least this long to fill in" )]
    public float minFillTime      = 1;
    [Tooltip( "Seconds for a point's curve ( or the meta curve ) to animate in" )]
    public float curveAnimateTime = 4;
    [Tooltip( "This close to its spot, a crystal coming in ( off the trail, or a test ) becomes one of ours and counts" )]
    public float arriveDistance   = 1;
    [Tooltip( "How big the trail's shards grow on their way in, so you can see them coming" )]
    public float trailCrystalScale = 3;
    [Tooltip( "Taken over from the trail, a crystal starts this many times as bright ..." )]
    public float arrivalFlashBrightness = 4;
    [Tooltip( "... and this many times as big ..." )]
    public float arrivalFlashSize = 3;
    [Tooltip( "... easing back to normal over this many seconds as it settles into its spot" )]
    public float arrivalFlashTime = 1;
    [Tooltip( "The bird flying through the ring swirls the crystals round it ( the NewTruth crown's vortex ), then they go back. 0 = off" )]
    public float birdVortex      = 1;
    [Tooltip( "Meters past the ring the bird can be and still stir them" )]
    public float birdVortexReach = 20;

    [Section( "Point Lit" )]
    [Tooltip( "Played when a point lights ( empty = Sounds' Crystal Drop On New Point Filled , else God's small success sound )" )]
    public AudioClip       litSound;
    public float           litVolume         = 1;
    public float           litPitchStep      = .08f; // each point round a little higher
    [Tooltip( "God's particle system that bursts at a point when it lights" )]
    public GodParticleType litParticles      = GodParticleType.SmallSuccess;
    public int             litParticleAmount = 50;

    [Section( "Logo" )]
    [Tooltip( "The crystal logo whose crystals light with the points ( Custom/CrystalDropLogo, after Set Up Logo ). Empty = the central crystal's" )]
    public MeshRenderer logo;
    public float        logoLitTime = 1; // seconds for a logo crystal to light / go out
    public float litBrightness    = 1;
    public float brightBrightness = 4;   // going bright before the root fires
    public float travelSpeed      = 25;  // meters a second along the curves
    public float travelStagger    = 1.5f; // seconds between the first and last setting off
    public float brightTime       = 1.5f; // root : seconds bright before they fly
    public float unlockDelay      = 1.5f; // mini : seconds for the meta curve to animate in before they go up it
    public float sendDelay        = .5f;  // unlocked : seconds in the ring before going up the meta curve

    [Section( "Camera" )]
    public float cameraFOV          = 60;
    [Tooltip( "Straight on to the ring, this many times its radius out" )]
    public float cameraDistance     = 3;
    [Tooltip( "Invert Look Side : the camera looks from the side of the ring the curves are on ( the way the Focus Point faces ) - " +
              "this flips it to the other side ( not when it's watching crystals arrive up a meta curve : that's from the side they come in )" )]
    public bool  cameraFromBack     = false;
    [Tooltip( "Meters the camera softly drifts about ( for every 20m it is from what it's looking at, so it feels the same near or far ), " +
              "still looking where it should" )]
    public float cameraNoiseAmount  = .4f;
    public float cameraNoiseSpeed   = .25f;
    [Tooltip( "How far the spot it looks at wanders too ( a gentle sway ), times the drift" )]
    public float cameraLookNoise    = .3f;
    [Tooltip( "Meters the left stick can push the camera about during a shot" )]
    public float cameraNudge        = 2;
    public float cameraNudgeSmoothing = 3;
    [Tooltip( "Seconds after everything's finished before the camera lets go" )]
    public float cameraHoldTime     = 1;
    [Tooltip( "X : Fast Forward shows through the shot : holding X speeds it up ( Fast Forward times ) , and lets go at the end sooner" )]
    public bool  waitForContinue    = true;
    public float fastForward        = 4;
    [Tooltip( "The root firing : seconds for the camera to back out till it sees the ring and the focus point both" )]
    public float pullOutTime        = 4;
    public float pullOutFraming     = 1.3f; // more = further back

    [Section( "Camera : First Fill" )]
    [Tooltip( "The first time it fills : seconds for the crystals ( and the camera riding with them, and the curve turning on ) to go the whole meta curve" )]
    public float firstFillTime   = 8;
    [Tooltip( "The first time it fills, the camera rides along the meta curve with the crystals : this far behind the middle of them ( meters along the curve )" )]
    public float followBehind    = 10;
    public float followHeight    = 4;   // and this far above
    public float followLookAhead = 20;  // looking this far on ahead down the curve
    public float followSmoothing = 3;   // how quickly it catches up ( higher = tighter )

    [Section( "Completed Rings" )]
    [Tooltip( "A white ring round the central crystal for each full ring done : the first this far out ( meters )" )]
    public float completedRingRadius     = 2;
    public float completedRingSpacing    = .5f; // each next one this much further out
    public float completedRingWidth      = .08f;
    public float completedRingBrightness = 2;

    [Section( "Test" )]
    [Min( 1 )] public int testCrystals  = 30;
    public float          testBirdSpeed = 20;

    [Section( "Debug" )]
    public int  count;     // in the ring now ( saved )
    public bool unlocked;  // filled at least once ( saved )
    public int  fullRings; // full rings done ( the root : sent, a mini : its unlock ). A white ring round the crystal for each ( saved )
    public int  incoming;  // on their way here up a meta curve
    public string status;


    /*
        Saving
    */

    static bool testing; // a Test Drop's going : nothing saves, everything reloads after

    string Key( string what ) => "CrystalDrop_" + saveID + "_" + what;

    void LoadState()
    {
        if ( CountsForIsland ) {
            FlushIslandCrystals();
            int total = IslandTotal;
            int fill = Mathf.Max( 1 , crystalsToFill );

            // the island's count only goes up a whole ring at a time ( a quantized add, when one's given ) : that's the
            // full rings. What's in the ring now is its own, saved here ( an old count part way through a ring : that bit )
            fullRings = total / fill;
            count = Mathf.Clamp( Mathf.Max( PlayerPrefs.GetInt( Key( "Count" ) , 0 ) , total % fill ) , 0 , fill );
            unlocked = fullRings > 0;
            return;
        }

        count = PlayerPrefs.GetInt( Key( "Count" ) , 0 );
        unlocked = PlayerPrefs.GetInt( Key( "Unlocked" ) , 0 ) == 1;
        fullRings = PlayerPrefs.GetInt( Key( "FullRings" ) , 0 );
    }

    // the root with a portal : its island's count is its state
    bool CountsForIsland => IsRoot && portal != null;

    // the island's crystals ( collected + not yet consumed ) : the live game state playing, else what's saved
    int IslandTotal
    {
        get
        {
            int id = IslandID;
            if ( Application.isPlaying && God.instance != null && God.state != null && God.state.crystalsCollectedPerIsland != null ) {
                var s = God.state;
                return ( id < s.crystalsCollectedPerIsland.Length ? s.crystalsCollectedPerIsland[id] : 0 ) +
                       ( s.tmpCrystalsCollectedPerIsland != null && id < s.tmpCrystalsCollectedPerIsland.Length ? s.tmpCrystalsCollectedPerIsland[id] : 0 );
            }

            int[] collected = PlayerPrefsX.GetIntArray( "_CrystalsCollectedPerIsland" );
            int[] tmp = PlayerPrefsX.GetIntArray( "_TMPCrystalsCollectedPerIsland" );
            return ( id >= 0 && id < collected.Length ? collected[id] : 0 ) + ( id >= 0 && id < tmp.Length ? tmp[id] : 0 );
        }
        set
        {
            int id = IslandID;
            if ( id < 0 ) return;

            int[] collected = PlayerPrefsX.GetIntArray( "_CrystalsCollectedPerIsland" );
            int[] tmp = PlayerPrefsX.GetIntArray( "_TMPCrystalsCollectedPerIsland" );
            if ( collected.Length <= id ) System.Array.Resize( ref collected , id + 1 );
            if ( tmp.Length <= id ) System.Array.Resize( ref tmp , id + 1 );
            collected[id] = Mathf.Max( 0 , value );
            tmp[id] = 0;
            PlayerPrefsX.SetIntArray( "_CrystalsCollectedPerIsland" , collected );
            PlayerPrefsX.SetIntArray( "_TMPCrystalsCollectedPerIsland" , tmp );

            // playing : the live state too ( it'd write its old numbers back over ours otherwise )
            if ( Application.isPlaying && God.instance != null && God.state != null ) {
                var s = God.state;
                if ( s.crystalsCollectedPerIsland != null && id < s.crystalsCollectedPerIsland.Length ) s.crystalsCollectedPerIsland[id] = collected[id];
                if ( s.tmpCrystalsCollectedPerIsland != null && id < s.tmpCrystalsCollectedPerIsland.Length ) s.tmpCrystalsCollectedPerIsland[id] = 0;
            }
        }
    }

    // how many the island needs ( all of them = complete ), or a ring's worth without the game state to ask
    int IslandNeeded => Mathf.Max( crystalsToFill , islandCrystalsToComplete );

    // ( the ones that just arrived, onto the island's count before it's read )
    void FlushIslandCrystals()
    {
        if ( pendingIslandCrystals > 0 && God.state != null && portal != null ) {
            God.state.AddToTMPCrystalCount( IslandID , pendingIslandCrystals );
            pendingIslandCrystals = 0;
        }
    }

    void SaveState()
    {
        if ( testing || !Application.isPlaying ) {
            return;
        }

        PlayerPrefs.SetInt( Key( "Count" ) , count );
        PlayerPrefs.SetInt( Key( "Unlocked" ) , unlocked ? 1 : 0 );
        PlayerPrefs.SetInt( Key( "FullRings" ) , fullRings );
    }

    [EasyButtons.Button( "New Save ID" )]
    public void NewSaveID()
    {
        saveID = System.Guid.NewGuid().ToString( "N" ).Substring( 0 , 10 );
    }

    [EasyButtons.Button( "Clear Saved" )]
    public void ClearSaved()
    {
        if ( CountsForIsland ) IslandTotal = 0;
        PlayerPrefs.DeleteKey( Key( "Count" ) );
        PlayerPrefs.DeleteKey( Key( "Unlocked" ) );
        PlayerPrefs.DeleteKey( Key( "FullRings" ) );
        Rebuild();
    }

    /*
        IPersistentState ( Wren > Scene State, IslandStateController ) : saved straight away, edit mode or playing
    */

    public void ResetSavedState() => ClearSaved();

    // filled and gone : unlocked ( a mini passing straight through, the root's sent at least one ring ), the ring empty
    // ( the root : the island all the way, every crystal it needs )
    public void CompleteSavedState()
    {
        if ( CountsForIsland ) {
            IslandTotal = IslandNeeded;
            PlayerPrefs.SetInt( Key( "Count" ) , 0 );
            Refresh();
            return;
        }

        WriteSaved( 0 , true , Mathf.Max( 1 , fullRings ) );
    }

    // part way : some in the ring, maybe unlocked before, maybe some full rings sent
    public void RandomizeSavedState( System.Random random )
    {
        if ( IsRoot ) {
            int rings = random.Next( 0 , 4 );
            WriteSaved( random.Next( 0 , crystalsToFill ) , rings > 0 , rings );
            return;
        }

        bool wasUnlocked = random.NextDouble() < .4;
        WriteSaved( wasUnlocked ? 0 : random.Next( 0 , crystalsToFill ) , wasUnlocked , wasUnlocked ? 1 : 0 );
    }

    // the state presets window ( Window > Game State Presets , an island's details ) : set straight
    public void SetSavedState( int ringCount , bool isUnlocked , int rings ) => WriteSaved( Mathf.Clamp( ringCount , 0 , crystalsToFill ) , isUnlocked , Mathf.Max( 0 , rings ) );

    void WriteSaved( int ringCount , bool isUnlocked , int rings )
    {
        if ( CountsForIsland ) IslandTotal = rings * Mathf.Max( 1 , crystalsToFill ); // ( the ring's own count : below )
        PlayerPrefs.SetInt( Key( "Count" ) , ringCount );
        PlayerPrefs.SetInt( Key( "Unlocked" ) , isUnlocked ? 1 : 0 );
        PlayerPrefs.SetInt( Key( "FullRings" ) , rings );
        Refresh();
    }

    // just how full the ring is ( unlocked + full rings stay as they are ). Saved, edit mode or playing
    [EasyButtons.Button( "Reset Fill Amount" )]
    public void ResetFillAmount() => SetFill( 0 );

    // playing, a full ring does what a full ring does ( unlocks / fires ). Edit mode just shows it full,
    // and a mini shows unlocked ( the meta curve in, every point lit ), as it would be once it had gone
    [EasyButtons.Button( "Fill Completely" )]
    public void FillCompletely()
    {
        if ( !Application.isPlaying && !IsRoot ) PlayerPrefs.SetInt( Key( "Unlocked" ) , 1 );
        SetFill( crystalsToFill );
    }

    void SetFill( int n )
    {
        if ( CountsForIsland ) IslandTotal = fullRings * Mathf.Max( 1 , crystalsToFill ); // ( its full rings kept : the ring's count is its own )
        PlayerPrefs.SetInt( Key( "Count" ) , n );
        Rebuild();
    }

#if UNITY_EDITOR
    void WriteIslandNeeded()
    {
        if ( this != null && CountsForIsland && !isEther ) IslandCrystalsNeeded.Write( IslandID , IslandNeeded );
    }
#endif

    void OnValidate()
    {
        if ( string.IsNullOrEmpty( saveID ) && !IsPrefabAsset ) NewSaveID();

        // a preset just put in its slot : its settings. After that, changes here are yours ( till Save To Preset, or
        // Revert To Preset ) : the preset only pushes again when you edit the preset itself. Then its look's materials
        if ( preset != appliedPreset ) {
            appliedPreset = preset;
            if ( preset != null ) preset.ApplyTo( this );
        }

        if ( generatorPreset != appliedGeneratorPreset ) {
            appliedGeneratorPreset = generatorPreset;
            if ( generatorPreset != null ) TakeGeneratorPreset();
        }

#if UNITY_EDITOR
        GenerationOnValidate();

        // the island's portal dropper : how many the island needs, for everyone ( the Ether too )
        if ( CountsForIsland && !isEther && !Application.isPlaying && !IsPrefabAsset ) {
            UnityEditor.EditorApplication.delayCall -= WriteIslandNeeded;
            UnityEditor.EditorApplication.delayCall += WriteIslandNeeded;
        }
#endif

        if ( Look != null && !IsPrefabAsset ) {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= ApplyLookIfAlive; // ( a moment later : not setting materials inside OnValidate )
            UnityEditor.EditorApplication.delayCall += ApplyLookIfAlive;
#endif
        }

        // a setting changed ( ring randomness, sizes ... ) : step again so it shows, even if everything's still
        Wake();
        pathsBakedAt = double.MinValue;
    }

    bool IsRoot => dropParent == null;

    int IslandID => isEther ? portal.sceneID - 2 : portal.biome;

    // root : they count toward the island once they're here
    int pendingIslandCrystals;

    void CountTowardIsland( int n )
    {
        if ( IsRoot && !testing && Application.isPlaying ) pendingIslandCrystals += n;
    }


    /*
        The crystals
    */

    const int Ring = 0 , Travel = 1;

    // what each crystal's doing, here on the CPU. Where it actually is ( position, velocity, brightness ... ) lives on
    // the GPU ( CrystalDrop.compute ) : this only says ring or travelling, which slot / path, since when
    class Crystal
    {
        public int    index;            // its place in the GPU buffers
        public int    mode;
        public int    slot;             // Ring : its spot ( past crystalsToFill = another time round, a row further out )
        public int    path;             // Travel : crystalPoints index, or -1 = the meta curve
        public float  pathT0;           // Travel : how far along it was when it set off ( below 0 = waiting its turn )
        public double travelStart;      // Travel : sim time it set off
        public float  delay;            // Ring : seconds after getting here before it's pulled in ( filling round in order )
        public float  stagger;          // 0 - 1 ( setting off along a curve )
        public float  targetBrightness;
        public bool   pending;          // Ring : still coming in ( a test ) : counts once it's got there
        public double spawnTime;
        public float  speedScale = 1;   // Travel : times travelSpeed ( the first trip up the meta curve takes firstFillTime )
    }

    readonly List<Crystal> crystals = new();

    // the GPU's copy of what each one's doing ( CrystalDrop.compute's State ). Bumping generation respawns it at spawnPos
    [System.Runtime.InteropServices.StructLayout( System.Runtime.InteropServices.LayoutKind.Sequential )]
    struct GpuState
    {
        public Vector3 spawnPos;
        public Vector3 spawnVel;
        public int     generation;
        public int     mode;
        public int     slot;
        public int     path;
        public float   pathT0;
        public float   travelStart;
        public float   delay;
        public float   targetBrightness;
        public float   sizeSeed;
        public int     flags;
        public float   spawnBrightness;
        public float   speedScale;
        public float   pad1 , pad2;
    }

    const int StateStride = 20 * sizeof(float) , PhysStride = 16 * sizeof(float) , ParticleStride = 16 * sizeof(float);
    const int Alive = 1 , Settled = 2 , NoKick = 4 , Flash = 8; // GpuState.flags

    GpuState[]       states = new GpuState[0];
    int[]            generations = new int[0];
    readonly Stack<int> freeIndices = new();
    int              highWater;     // indices handed out so far ( how many get stepped + drawn )
    bool             statesDirty;

    // the ring as a matrix : its x from the middle to where the fill starts ( the first point ), its y the way the fill
    // goes round, scaled by the ring's radius ( IslandCrystalCollection lays the NewTruth crown out on it )
    public Matrix4x4 RingMatrix
    {
        get
        {
            Vector3 a = FillA , b = FillB;
            Vector3 f = Vector3.Cross( a , b ).normalized;
            var m = Matrix4x4.identity;
            m.SetColumn( 0 , a * RingRadius );
            m.SetColumn( 1 , b * RingRadius );
            m.SetColumn( 2 , f * RingRadius );
            m.SetColumn( 3 , new Vector4( centralCrystal.position.x , centralCrystal.position.y , centralCrystal.position.z , 1 ) );
            return m;
        }
    }

    // how full the ring is ( 0 - 1 )
    public float FillPercent => (float)count / Mathf.Max( 1 , crystalsToFill );

    // the meta curve's the last path on the GPU ( after the points' )
    int GpuPath( int path ) => path < 0 ? crystalPoints.Length : path;

    // the same kick + pull + damping as the trail's crown gather ( ShardTrail ), so the hand over doesn't jump
    const float Push = .02f , PushTime = .6f , PullIn = .5f , Pull = .003f , Damping = .88f;
    const float StepRate = 50;

    // the ring's own flat directions ( the central crystal's x / y )
    Vector3 AxisA => centralCrystal.right;
    Vector3 AxisB => centralCrystal.up;

    // where the fill starts ( the first point ) and which way round it goes ( toward the second ), as two directions
    // in the ring : slot angles go from FillA toward FillB
    float FillStart
    {
        get
        {
            var first = crystalPoints.Length > 0 ? crystalPoints[0] : null;
            return first != null ? RingAngle( first.transform.position ) : 0;
        }
    }

    float FillDirection
    {
        get
        {
            if ( crystalPoints.Length < 2 || crystalPoints[0] == null || crystalPoints[1] == null ) return 1;
            float d = Mathf.DeltaAngle( RingAngle( crystalPoints[0].transform.position ) * Mathf.Rad2Deg , RingAngle( crystalPoints[1].transform.position ) * Mathf.Rad2Deg );
            return d < 0 ? -1 : 1;
        }
    }

    Vector3 FillA => Mathf.Cos( FillStart ) * AxisA + Mathf.Sin( FillStart ) * AxisB;
    Vector3 FillB => FillDirection * ( -Mathf.Sin( FillStart ) * AxisA + Mathf.Cos( FillStart ) * AxisB );

    float RingAngle( Vector3 p )
    {
        Vector3 v = p - centralCrystal.position;
        return Mathf.Atan2( Vector3.Dot( v , AxisB ) , Vector3.Dot( v , AxisA ) );
    }

    // how far round from the first point, the way the fill goes ( 0 - 2 pi )
    float FillAngle( Vector3 p )
    {
        Vector3 v = p - centralCrystal.position;
        float a = Mathf.Atan2( Vector3.Dot( v , FillB ) , Vector3.Dot( v , FillA ) );
        return a < -1e-4f ? a + Mathf.PI * 2 : Mathf.Max( 0 , a );
    }

    // the same spot ShardTrail's crown sends them to
    Vector3 SlotPosition( int slot )
    {
        int   slots = Mathf.Max( 1 , crystalsToFill );
        float angle = (float)slot / slots * Mathf.PI * 2;
        float ringOut = 1 + Mathf.Floor( (float)slot / slots ) * .1f;
        return centralCrystal.position + ( Mathf.Cos( angle ) * FillA + Mathf.Sin( angle ) * FillB ) * RingRadius * ringOut;
    }

    // where it sits in the ring : its spot, in or out a bit ( ring randomness, the same every time for that spot )
    Vector3 RingTarget( int slot )
    {
        Vector3 center = centralCrystal.position;
        Vector3 spot = SlotPosition( slot );
        float spread = Weighted( Offset( Hash( slot * 1.37f ) ) ) * ringRandomness;
        return spot + ( spot - center ).normalized * spread;
    }

    // a random -1 ... 1, spread out like the Randomness Weight curve ( CrystalDrop.compute's Weighted : the same table )
    float Weighted( float u )
    {
        var t = WeightTable;
        float f = Mathf.Clamp01( Mathf.Abs( u ) ) * ( WeightSamples - 1 );
        int i = Mathf.Min( (int)f , WeightSamples - 2 );
        return Mathf.Sign( u ) * Mathf.Lerp( t[i] , t[i + 1] , f - i );
    }

    // the Weight curve as where a random 0 - 1 lands ( 0 - 1 out ) : more of them where the curve's higher. Built again
    // when the curve changes ( and sent to the GPU )
    const int WeightSamples = 64;
    readonly float[] weightTable = new float[WeightSamples];
    int  weightTableKey;
    bool weightTableBuilt , weightBufferStale = true;

    float[] WeightTable
    {
        get
        {
            int key = CurveKey( randomnessWeight );
            if ( weightTableBuilt && key == weightTableKey ) return weightTable;

            weightTableBuilt = true;
            weightTableKey = key;
            weightBufferStale = true;

            // how many land up to each point out, then where each even step of that is reached
            const int steps = 256;
            var sum = new float[steps + 1];
            for ( int i = 1; i <= steps; i++ ) {
                float w = randomnessWeight != null && randomnessWeight.length > 0 ? randomnessWeight.Evaluate( ( i - .5f ) / steps ) : 1;
                sum[i] = sum[i - 1] + Mathf.Max( 0 , w );
            }

            float total = sum[steps];
            int k = 0;

            for ( int j = 0; j < WeightSamples; j++ ) {
                float even = (float)j / ( WeightSamples - 1 );
                if ( total <= 0 ) { weightTable[j] = even; continue; } // ( all zero : flat )

                float target = even * total;
                while ( k < steps - 1 && sum[k + 1] < target ) k++;
                float span = sum[k + 1] - sum[k];
                weightTable[j] = ( k + ( span > 0 ? Mathf.Clamp01( ( target - sum[k] ) / span ) : 0 ) ) / steps;
            }

            return weightTable;
        }
    }

    static int CurveKey( AnimationCurve c )
    {
        if ( c == null ) return 0;
        int h = 17;
        foreach (var k in c.keys) h = h * 31 + ( k.time , k.value , k.inTangent , k.outTangent , k.inWeight , k.outWeight , (int)k.weightedMode ).GetHashCode();
        return h;
    }

    // a random 0 - 1 as somewhere from -1 to 1, shifted by Randomness Center Offset ( 1 : 0 to 1, -1 : -1 to 0 ). 0 stays
    // the ring's radius, so Weighted still bunches them there ( CrystalDrop.compute's Offset : the same )
    float Offset( float r ) => Mathf.Lerp( -Mathf.Min( 1 , 1 - randomnessCenterOffset ) , Mathf.Min( 1 , 1 + randomnessCenterOffset ) , r );

    static float Hash( float n ) => Mathf.Abs( Mathf.Sin( n * 12.9898f + 4.1414f ) * 43758.5453f ) % 1;

    Crystal AddRingCrystal( Vector3 pos , int slot , bool settled ) => Spawn( pos , Vector3.zero , slot , settled ? Settled : 0 , litBrightness );

    // a new one ( in the ring at slot ) : the GPU starts it at pos, going vel
    Crystal Spawn( Vector3 pos , Vector3 vel , int slot , int spawnFlags , float brightness )
    {
        int index = freeIndices.Count > 0 ? freeIndices.Pop() : highWater++;
        EnsureCapacity( index + 1 );

        var c = new Crystal {
            index = index ,
            mode = Ring ,
            slot = slot ,
            stagger = Random.value ,
            targetBrightness = litBrightness ,
            spawnTime = simTime
        };

        crystals.Add( c );

        states[index].spawnPos = pos;
        states[index].spawnVel = vel;
        states[index].generation = ++generations[index];
        states[index].flags = Alive | spawnFlags;
        states[index].spawnBrightness = brightness;
        states[index].sizeSeed = Hash( slot * 7.31f + 2 );

        settleUntil = System.Math.Max( settleUntil , simTime + 3 );
        Sync( c );
        return c;
    }

    // its new orders to the GPU
    void Sync( Crystal c )
    {
        ref var st = ref states[c.index];
        st.mode = c.mode;
        st.slot = c.slot;
        st.path = GpuPath( c.path );
        st.pathT0 = c.pathT0;
        st.travelStart = (float)c.travelStart;
        st.delay = c.delay;
        st.targetBrightness = c.targetBrightness;
        st.speedScale = c.speedScale;

        statesDirty = true;
        Wake();
    }

    // straight to pos ( skipping ahead )
    void Teleport( Crystal c , Vector3 pos )
    {
        states[c.index].spawnPos = pos;
        states[c.index].spawnVel = Vector3.zero;
        states[c.index].generation = ++generations[c.index];
        states[c.index].flags = Alive | Settled;
        states[c.index].spawnBrightness = c.targetBrightness;
        Sync( c );
    }

    // crystals[i]'s gone ( arrived ) : its place is free for the next
    void RemoveCrystal( int i )
    {
        var c = crystals[i];
        states[c.index].flags = 0;
        freeIndices.Push( c.index );

        crystals[i] = crystals[crystals.Count - 1];
        crystals.RemoveAt( crystals.Count - 1 );

        statesDirty = true;
        Wake();
    }

    // Travel : how far along its path it is now ( the GPU works it out the same way )
    float PathT( Crystal c ) => c.pathT0 + (float)( ( simTime - c.travelStart ) * travelSpeed * c.speedScale / Mathf.Max( .001f , CachedPathLength( c.path ) ) );

    // the prefab asset itself ( not a copy in a scene ) : no save ID there, or every copy would share it
    bool IsPrefabAsset
    {
        get
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.IsPersistent( gameObject );
#else
            return false;
#endif
        }
    }


    /*
        Preset : its settings from a CrystalDropPreset ( live : edit the preset and this follows ). Scene references,
        saved state stay its own
    */

    public bool UsesPreset( ScriptableObject p ) => p != null && ( p == preset || p == generatorPreset );

    // which presets have been put on ( so a preset only lands when it's just been put in its slot, not on every edit here )
    [SerializeField, HideInInspector] CrystalDropPreset          appliedPreset;
    [SerializeField, HideInInspector] CrystalDropGeneratorPreset appliedGeneratorPreset;

    // back to the presets' settings, dropping the changes made here
    [EasyButtons.Button( "Revert To Preset" )]
    [ContextMenu( "Revert To Preset" )]
    public void RevertToPreset()
    {
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject( this , "Revert To Preset" );
#endif
        ApplyPreset();
        TakeLook();
    }

    public void ApplyPreset()
    {
        if ( preset != null && preset.ApplyTo( this ) ) AfterPresetApplied();
        if ( generatorPreset != null ) TakeGeneratorPreset();
    }

    // the generator preset's settings into our own copy, and built again with them ( when you let go )
    void TakeGeneratorPreset()
    {
        generator = generatorPreset.settings.Clone();

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty( this );
        if ( regenerateOnChange && generated != null && !Application.isPlaying ) RequestRegenerate();
#endif
    }

    [EasyButtons.Button( "Save To Preset" )]
    [ContextMenu( "Save To Preset" )]
    public void SaveToPreset()
    {
        if ( preset == null ) {
            Debug.LogWarning( "[CrystalDrop] No preset to save to ( New Preset From This makes one )" , this );
            return;
        }

        preset.CaptureFrom( this );

        if ( generatorPreset != null ) {
            generatorPreset.settings = generator.Clone();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty( generatorPreset );
            UnityEditor.AssetDatabase.SaveAssetIfDirty( generatorPreset ); // ( on disk now, not when the project next saves )
#endif
        }

        // ( its own Look only : not the default one everything without a look shares )
        if ( look != null ) {
            look.settings = lookSettings.Clone();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty( look );
            UnityEditor.AssetDatabase.SaveAssetIfDirty( look );
#endif
        }

#if UNITY_EDITOR
        UnityEditor.AssetDatabase.SaveAssetIfDirty( preset );
#endif
    }

#if UNITY_EDITOR
    [EasyButtons.Button( "New Preset From This" )]
    [ContextMenu( "New Preset From This" )] // ( also on the component's right click menu : its buttons are a long way down )
    public void NewPresetFromThis()
    {
        string folder = "Assets/Presets";
        if ( !UnityEditor.AssetDatabase.IsValidFolder( folder ) ) UnityEditor.AssetDatabase.CreateFolder( "Assets" , "Presets" );

        var asset = ScriptableObject.CreateInstance<CrystalDropPreset>();
        asset.CaptureFrom( this );

        // and a generator preset, if it builds itself
        if ( IsGenerated ) {
            var genAsset = ScriptableObject.CreateInstance<CrystalDropGeneratorPreset>();
            genAsset.settings = generator.Clone();
            string genPath = UnityEditor.AssetDatabase.GenerateUniqueAssetPath( folder + "/" + name + " CrystalDropGenerator Preset.asset" );
            UnityEditor.AssetDatabase.CreateAsset( genAsset , genPath );
            UnityEditor.Undo.RecordObject( this , "New Preset" );
            generatorPreset = genAsset;
            appliedGeneratorPreset = genAsset; // ( it's ours already : nothing to take )
        }

        // and a look, if it hasn't its own ( its look settings, as they are )
        if ( look == null && Look != null ) {
            var lookAsset = ScriptableObject.CreateInstance<CrystalDropLook>();
            lookAsset.settings = lookSettings.Clone();
            string lookPath = UnityEditor.AssetDatabase.GenerateUniqueAssetPath( folder + "/" + name + " CrystalDrop Look.asset" );
            UnityEditor.AssetDatabase.CreateAsset( lookAsset , lookPath );
            UnityEditor.Undo.RecordObject( this , "New Preset" );
            look = lookAsset;
            appliedLook = lookAsset; // ( it's ours already : nothing to take )
        }

        string path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath( folder + "/" + name + " CrystalDrop Preset.asset" );
        UnityEditor.AssetDatabase.CreateAsset( asset , path );
        UnityEditor.AssetDatabase.SaveAssets();

        UnityEditor.Undo.RecordObject( this , "New Preset" );
        preset = asset;
        UnityEditor.EditorGUIUtility.PingObject( asset );
        Debug.Log( "[CrystalDrop] Saved its settings to " + path , asset );
    }
#endif

    void AfterPresetApplied()
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty( this );
#endif
        Refresh();
    }

    // each point's arm line ( built by the generator ) : from the middle out to wherever its point is now, not where it
    // was when it was built ( points moved round the ring, the central crystal moved ... )
    void FitArmLines()
    {
        if ( centralCrystal == null || crystalPoints == null ) return;

        foreach (var p in crystalPoints) {
            if ( p == null ) continue;

            var line = p.transform.Find( "Arm Line" );
            if ( line == null ) continue;

            Vector3 along = p.transform.position - centralCrystal.position;
            if ( along.sqrMagnitude < 1e-8f ) continue;

            Vector3 at = centralCrystal.position + along * .5f;
            var rotation = Quaternion.LookRotation( centralCrystal.forward , along );
            float length = along.magnitude / Mathf.Max( 1e-5f , p.transform.lossyScale.x ); // ( its real length, whatever scale it's in )

            if ( ( line.position - at ).sqrMagnitude < 1e-8f && Quaternion.Angle( line.rotation , rotation ) < .01f &&
                 Mathf.Abs( line.localScale.y - length ) < 1e-4f ) continue;

            line.SetPositionAndRotation( at , rotation );
            line.localScale = new Vector3( line.localScale.x , length , line.localScale.z );
        }
    }

    // its pieces changed ( it just built new ones ) : start over with them
    public void Refresh()
    {
        FitArmLines();
        pieceToPoint = null;
        pointsLit = -1;
        Rebuild();
        ApplyLook();
    }

    /*
        Look : its materials, onto every piece ( found by what they are : the generator's names + components )
    */

    // its look, or ( none set, and built by a generator ) the default one in Resources/Shaders/CrystalDropShaders.
    // ( one put together by hand with no look keeps its own materials )
    public CrystalDropLook EffectiveLook
    {
        get
        {
            if ( look != null ) return look;
            if ( !IsGenerated ) return null;
            if ( defaultLook == null ) defaultLook = Resources.Load<CrystalDropLook>( "Shaders/CrystalDropShaders/Default Crystal Drop Look" );
            return defaultLook;
        }
    }

    static CrystalDropLook defaultLook;

    // which look its Look section was last taken from ( so it's only taken when the look's just been put in its slot,
    // or edited - not over the changes made here )
    [SerializeField, HideInInspector] CrystalDropLook appliedLook;

    // its look settings ( its own copy : taken from the look when that changes ). Always there : with no look asset at
    // all ( put together by hand ) its Look section still drives it ( empty materials leave its own alone )
    CrystalDropLookSettings Look
    {
        get
        {
            var eff = EffectiveLook;

            if ( eff != null && eff != appliedLook ) {
                appliedLook = eff;
                lookSettings = eff.settings.Clone();
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty( this );
#endif
            }

            return lookSettings;
        }
    }

    // its look's settings again ( the look was edited, or Revert To Preset ), over the changes made here
    public void TakeLook()
    {
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject( this , "Take Look" );
#endif
        appliedLook = null;
        if ( Look != null ) ApplyLook();
    }

    public void ApplyLook()
    {
        var look = Look;
        if ( look == null ) return;

        traceMissing = false;

        if ( look.ringCrystalMaterial != null ) crystalMaterial = look.ringCrystalMaterial;
        if ( look.ringCrystalMesh != null ) crystalMesh = look.ringCrystalMesh;
        if ( look.completedRingsMaterial != null ) ringsMaterial = look.completedRingsMaterial;

        // the central crystal's cut crystals ( arms + cover )
        if ( centralCrystal != null ) {
            foreach (var r in centralCrystal.GetComponentsInChildren<MeshRenderer>( true )) {
                if ( IsCutCrystal( r ) ) SetMaterial( r , look.cutCrystalMaterial );
            }
        }

        // each point : its crystal, sphere, arm line, curves
        foreach (var p in crystalPoints) {
            if ( p == null ) continue;

            foreach (var r in p.GetComponentsInChildren<MeshRenderer>( true )) {
                if ( IsCutCrystal( r ) ) SetMaterial( r , look.cutCrystalMaterial );
                else if ( r.name == "Sphere" ) SetMaterial( r , look.pointSphereMaterial );
                else if ( r.name == "Arm Line" ) SetMaterial( r , look.armLineMaterial );
            }

            if ( look.pointCurveMaterial != null ) {
                foreach (var c in p.GetComponentsInChildren<CurveOptimizedRenderer>( true )) c.material = look.pointCurveMaterial;
            }
        }

        if ( metaCurve != null && look.metaCurveMaterial != null ) {
            foreach (var c in metaCurve.GetComponentsInChildren<CurveOptimizedRenderer>( true )) c.material = look.metaCurveMaterial;
        }

        // the logo, every slot ( not a generated central crystal : those are the cut ones above )
        var logoRenderer = Logo;
        if ( logoRenderer != null && look.logoMaterial != null && !IsCutCrystal( logoRenderer ) ) {
            var mats = logoRenderer.sharedMaterials;
            for ( int i = 0; i < mats.Length; i++ ) mats[i] = look.logoMaterial;
            logoRenderer.sharedMaterials = mats;
        }

        // its colour ( where on the scene's colour map ) + shader settings on every piece, on their renderers ( not the
        // materials : those may be shared )
        ApplyHue( centralCrystal , look , false );
        foreach (var p in crystalPoints) ApplyHue( p != null ? p.transform : null , look , true );
        ApplyHue( metaCurve != null ? metaCurve.transform : null , look , false );
        ApplyHue( logoRenderer != null ? logoRenderer.transform : null , look , false );

        tracePending = traceMissing;
        if ( !tracePending ) traceRetries = 0;

        // ( the point crystals still grey : the colour's only theirs once their point's lit )
        ApplyCrystalGrey();

#if UNITY_EDITOR
        // edit mode : show it now, not next time the views happen to redraw
        if ( !Application.isPlaying ) UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
#endif

        if ( logoRenderer != null && logoRenderer.sharedMaterial != null ) {
            hueMpb ??= new MaterialPropertyBlock();
            logoRenderer.GetPropertyBlock( hueMpb );
            SetShaderSettings( hueMpb , logoRenderer.sharedMaterial , look );
            logoRenderer.SetPropertyBlock( hueMpb );
        }

        Wake();
    }

    static MaterialPropertyBlock hueMpb;

    // the hue on everything under root, and the rest of the crystal shader's settings on the crystal ones. All from the
    // look : no ShardShaderValues on any of it ( they'd put their own values on every frame )
    // every renderer a drop's look drives : a ShardShaderValues anywhere ( above the drop, or with them in its extra
    // renderers ) leaves these alone, or it'd put its own values over the look's every frame
    public static readonly HashSet<Renderer> lookRenderers = new();

    void ApplyHue( Transform root , CrystalDropLookSettings look , bool point )
    {
        if ( root == null ) return;

        RemoveShardShaderValues( root );

        var crystal = look.CentralCrystal;

        // the central crystal : every piece ( arms, cover ) the same size of noise as its arms ( the longest one's )
        float sharedReach = 0;
        if ( !point ) {
            foreach (var c in root.GetComponentsInChildren<CrystalCutter>( true )) {
                var f = c.GetComponent<MeshFilter>();
                if ( f != null && f.sharedMesh != null ) sharedReach = Mathf.Max( sharedReach , Reach( f.sharedMesh ) );
            }
        }

        hueMpb ??= new MaterialPropertyBlock();

        foreach (var r in root.GetComponentsInChildren<Renderer>( true )) {
            lookRenderers.Add( r );
            r.GetPropertyBlock( hueMpb );
            SetColorMap( hueMpb , look );
            if ( !SetTraceSpace( r , hueMpb , sharedReach ) ) traceMissing = true;

            // ( drawn by a CurveOptimizedRenderer with its own material : that one's settings )
            var mat = r.sharedMaterial;
            var drawer = r.GetComponentInParent<CurveOptimizedRenderer>( true );
            if ( drawer != null && drawer.material != null ) mat = drawer.material;

            // each kind of piece its own hue : the lines ( arm lines, curves ), the points ( crystal, sphere ), the
            // central crystal, everything else ( the logo )
            bool line = r.name == "Arm Line" || drawer != null || r is LineRenderer || ( mat != null && mat.HasProperty( "_FlowSpeed" ) );
            bool cut = IsCutCrystal( r ) || r.name == "Sphere";
            float hue = line ? look.lineHueStart : cut ? ( point ? look.pointHueStart : look.crystalHueStart ) : look.hueStart;

            hueMpb.SetFloat( "_HueStart" , hue );
            hueMpb.SetFloat( "_HueSize" , look.hueSize );

            if ( mat != null ) SetShaderSettings( hueMpb , mat , look );

            // a crystal shader ( CrystalDropCut, ShardShader ... ) : the rest of its settings too ( keeping its hue )
            if ( mat != null && mat.HasProperty( "_CenterOrbFalloff" ) ) {
                crystal.hueStart = hue;
                crystal.colorMultiplier = point && cut ? look.pointColorMultiplier : look.colorMultiplier;
                SetCrystalShaderSettings( hueMpb , crystal );
            }

            r.SetPropertyBlock( hueMpb );
        }
    }

    // any ShardShaderValues on its pieces ( under root, or above it, still in the drop ) : taken off. Edit mode a moment
    // later ( not in the middle of loading / validating ), undoable
    void RemoveShardShaderValues( Transform root )
    {
        if ( IsPrefabAsset ) return;

        var found = new List<ShardShaderValues>( root.GetComponentsInChildren<ShardShaderValues>( true ) );
        for ( var t = root.parent; t != null && t.IsChildOf( transform ); t = t.parent ) {
            var v = t.GetComponent<ShardShaderValues>();
            if ( v != null ) found.Add( v );
        }

        foreach (var v in found) {
            v.enabled = false; // ( straight away : no more of its values )

            if ( Application.isPlaying ) {
                Destroy( v );
                continue;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => {
                if ( v == null ) return;
                UnityEditor.Undo.DestroyObjectImmediate( v );
                if ( this != null ) ApplyLook(); // ( its values gone : ours back on )
            };
#endif
        }
    }

    // the crystals' size they're marched through at ( so a big piece - the central arms, the cover - glows like a point
    // crystal, not mostly black ) : from the mesh's 0 ( a cut crystal's base : the centre orb glows there, where it grows
    // from ), its farthest tip twice this many mesh units out
    const float TraceSize = .6f;

    // a piece whose mesh wasn't cut yet when its look went on ( they're cut again on load ) : try again in a moment
    static bool traceMissing; // ( while one look goes on )
    [System.NonSerialized] bool tracePending;
    [System.NonSerialized] int  traceRetries;

    // its base + size for the crystal shader ( CrystalDropCut's Trace Center / Scale ) : false = no mesh yet
    // ( reach : a size to use instead of its own, so pieces together share one size of noise. 0 = its own )
    static bool SetTraceSpace( Renderer r , MaterialPropertyBlock mpb , float reach = 0 )
    {
        var mat = r.sharedMaterial;
        if ( mat == null || !mat.HasProperty( "_TraceScale" ) ) return true;

        var filter = r.GetComponent<MeshFilter>();
        var mesh = filter != null ? filter.sharedMesh : null;
        if ( mesh == null ) return false;

        if ( reach <= 0 ) reach = Reach( mesh );

        mpb.SetVector( "_TraceCenter" , Vector3.zero );
        mpb.SetFloat( "_TraceScale" , TraceSize * 2 / Mathf.Max( reach , 1e-3f ) );
        return true;
    }

    // how far a mesh reaches from its 0, any way
    static float Reach( Mesh mesh )
    {
        var b = mesh.bounds;
        Vector3 far = Vector3.Max( new Vector3( Mathf.Abs( b.min.x ) , Mathf.Abs( b.min.y ) , Mathf.Abs( b.min.z ) ) ,
                                   new Vector3( Mathf.Abs( b.max.x ) , Mathf.Abs( b.max.y ) , Mathf.Abs( b.max.z ) ) );
        return Mathf.Max( far.x , Mathf.Max( far.y , far.z ) );
    }

    // ( a few frames' tries, then it gives up )
    void RetryTraceSpace()
    {
        if ( !tracePending || traceRetries > 30 ) return;
        traceRetries++;
        ApplyLook();
    }

    // its own colour map instead of the scene's ( SampleColorMap, ColorMap.cginc ), if it has one
    static void SetColorMap( MaterialPropertyBlock mpb , CrystalDropLookSettings look )
    {
        if ( look.colorMap != null ) mpb.SetTexture( "_LocalColorMap" , look.colorMap );
        mpb.SetFloat( "_UseLocalColorMap" , look.colorMap != null ? 1 : 0 );
    }

    // one set of crystal shader values ( CrystalDropCut, ShardShader : the central crystal ; CrystalDropCrystal : the ring's )
    static void SetCrystalShaderSettings( MaterialPropertyBlock mpb , CrystalShaderValues v )
    {
        mpb.SetFloat( "_HueStart" , v.hueStart );
        mpb.SetFloat( "_NoiseSpeed" , v.noiseSpeed );
        mpb.SetFloat( "_NoiseSize" , v.noiseSize );
        mpb.SetFloat( "_Octaves" , v.octaves );
        mpb.SetFloat( "_Saturation" , v.saturation );
        mpb.SetFloat( "_Lightness" , v.lightness );
        mpb.SetFloat( "_Contrast" , v.contrast );
        mpb.SetFloat( "_ColorMultiplier" , v.colorMultiplier );
        mpb.SetFloat( "_CenterOrbFalloff" , v.centerOrbFalloff );
        mpb.SetFloat( "_CenterOrbFalloffSharpness" , v.centerOrbFalloffSharpness );
        mpb.SetFloat( "_CenterOrbImportance" , v.centerOrbImportance );
        mpb.SetFloat( "_DeltaStepSize" , v.deltaStepSize );
        mpb.SetFloat( "_NumSteps" , Mathf.Max( 1 , v.numSteps ) ); // ( an old-style int property : a float underneath )
        mpb.SetFloat( "_NoiseImportance" , v.noiseImportance );
        mpb.SetFloat( "_NoiseSharpness" , v.noiseSharpness );
        mpb.SetFloat( "_NoiseSubtractor" , v.noiseSubtractor );
        mpb.SetFloat( "_IndexOfRefraction" , v.indexOfRefraction );
        mpb.SetFloat( "_ColorSplit" , v.colorSplit );
    }

    // the look's settings for whichever shader this is ( told apart by what properties it has )
    static void SetShaderSettings( MaterialPropertyBlock mpb , Material mat , CrystalDropLookSettings look )
    {
        if ( mat.HasProperty( "_SolidAmount" ) && mat.HasProperty( "_Whiteness" ) ) { // a line
            mpb.SetFloat( "_NoiseSize" , look.lineNoiseSize );
            mpb.SetFloat( "_SolidAmount" , look.lineSolidAmount );
            mpb.SetFloat( "_Intensity" , look.lineIntensity );
            mpb.SetFloat( "_Whiteness" , look.lineWhiteness );
            mpb.SetFloat( "_AcrossIsX" , look.lineAcrossIsX ? 1 : 0 );
        }

        if ( mat.HasProperty( "_FlowSpeed" ) && mat.HasProperty( "_RepeatSize" ) ) { // a curve
            if ( look.curveTexture != null ) mpb.SetTexture( "_MainTex" , look.curveTexture );
            mpb.SetVector( "_RepeatSize" , look.curveRepeatSize );
            mpb.SetVector( "_FlowSpeed" , look.curveFlowSpeed );
            mpb.SetColor( "_Color" , look.curveColor );
            mpb.SetInt( "_WhichDirection" , look.curveWhichDirection );
        }

        if ( mat.HasProperty( "_UnlitBrightness" ) ) { // the logo
            mpb.SetFloat( "_UnlitBrightness" , look.logoUnlitBrightness );
            mpb.SetFloat( "_UnlitSaturation" , look.logoUnlitSaturation );
        }
    }

    float LookHueStart => Look != null ? Look.hueStart : 0;
    float LookHueSize  => Look != null ? Look.hueSize : 1;

    void ApplyLookIfAlive()
    {
        if ( this != null ) ApplyLook();
    }

    static bool IsCutCrystal( Component r ) => r.GetComponent<CrystalCutter>() != null || r.GetComponent<CrystalCover>() != null;

    static void SetMaterial( Renderer r , Material m )
    {
        if ( m != null && r.sharedMaterial != m ) r.sharedMaterial = m;
    }

    // everything back to the saved state
    void Rebuild()
    {
        // every GPU slot free again
        crystals.Clear();
        freeIndices.Clear();
        for ( int i = 0; i < highWater && i < states.Length; i++ ) states[i].flags = 0;
        highWater = 0;
        statesDirty = true;
        pathsBakedAt = double.MinValue;
        Wake();

        incoming = 0;
        firing = false;
        sending = false;

        if ( centralCrystal == null ) {
            return;
        }

        LoadState();
        EnsureCapacity( Mathf.Max( count , crystalsToFill ) + 64 );

        for ( int i = 0; i < count; i++ ) {
            AddRingCrystal( RingTarget( i ) , i , true );
        }

        UpdatePoints( true );
        SetCurves( metaCurve , unlocked && !IsRoot , true );

        if ( Application.isPlaying && unlocked ) {
            ApplyFill();
        }
    }


    /*
        Each step
    */

    double lastStepTime;
    double stepClock;
    double simTime; // runs at overallSpeed

    float Speed => Mathf.Max( .01f , overallSpeed );

    static float Sq( float x ) => x * x;

    // real seconds for something that takes this many at speed 1
    float Scaled( float seconds ) => seconds / Speed;

    // seconds for n to fill in : their share of a whole ring's Fill Time, but not quicker than Min Fill Time
    float FillTimeFor( int n ) => Mathf.Min( fillTime , Mathf.Max( minFillTime , fillTime * n / Mathf.Max( 1f , crystalsToFill ) ) );

    double Now
    {
        get
        {
#if UNITY_EDITOR
            if ( !Application.isPlaying ) return UnityEditor.EditorApplication.timeSinceStartup;
#endif
            return Time.timeAsDouble;
        }
    }

    void Simulate()
    {
        double now = Now;
        double dt = now - lastStepTime;
        lastStepTime = now;

        if ( dt <= 0 || dt > .5 ) {
            return; // first frame, or came back from a pause : don't jump
        }

        // overall speed : more ( or fewer ) steps a second, and its own clock for the waits
        dt *= Speed;
        stepClock += dt;
        simTime += dt;

        BakePathsIfDue();
        WakeIfMoved();

        // the bird's close enough to swirl them about : keep stepping
        if ( Application.isPlaying && birdVortex > 0 && God.wren != null && centralCrystal != null &&
             ( God.wren.transform.position - centralCrystal.position ).sqrMagnitude < Sq( RingRadius * 2 + birdVortexReach ) ) {
            Wake();
        }

        // arrivals, from the timing ( the GPU's moving them : when one set off and how fast says when it's there )
        int arrivedNow = 0;

        for ( int i = crystals.Count - 1; i >= 0; i-- ) {
            var c = crystals[i];

            if ( c.mode == Travel ) {
                if ( PathT( c ) >= 1 ) {
                    // down a point curve to the focus point ( a mini going off ) : on up the meta curve from there
                    if ( c.path >= 0 && !IsRoot && dropParent != null && metaCurve != null ) {
                        c.path = -1;
                        c.pathT0 = 0;
                        c.travelStart = simTime;
                        Sync( c );
                        continue;
                    }

                    Arrive( c );
                    RemoveCrystal( i );
                }
            } else if ( c.pending && simTime - c.spawnTime >= c.delay + PushTime * PullIn + .6f ) {
                c.pending = false; // a test's one : in, and counts
                arrivedNow++;
            }
        }

        if ( arrivedNow > 0 ) Arrived( arrivedNow );

        // the physics steps, on the GPU ( none at all once everything's settled )
        int steps = 0;
        while ( stepClock >= 1 / StepRate ) {
            stepClock -= 1 / StepRate;
            steps++;
        }

        if ( steps > 0 && ( statesDirty || IsAwake ) ) GpuSteps( Mathf.Min( steps , 4 ) );

        // edit mode : only a test sets things off ( a full ring just sits there full )
        if ( Application.isPlaying || testing ) Evaluate( simTime );

        FadeLogo( (float)dt );

        FlushIslandCrystals();
    }

    // got to the end of a curve : up a meta curve = into the parent's ring, down to the portal = gone
    void Arrive( Crystal c )
    {
        if ( c.path == -1 && dropParent != null ) {
            dropParent.Receive( PathPoint( -1 , 1 ) , brightBrightness );
        }
    }

    // one from somewhere else ( MakeMeshOutOfCrystals : its crystals getting to the end of their curve ) : into the
    // ring from there, like one up a meta curve
    public void ReceiveFrom( Vector3 pos )
    {
        if ( !Application.isPlaying || centralCrystal == null ) return;

        incoming++; // ( Receive takes it off again )
        Receive( pos , litBrightness );
    }

    // one crystal's come up a meta curve into our ring
    void Receive( Vector3 pos , float brightness )
    {
        incoming = Mathf.Max( 0 , incoming - 1 );

        // already full ( waiting to go ) : extras don't start the next ring, they're just gone
        if ( RoomInRing <= 0 ) return;

        Spawn( pos , Vector3.zero , count , NoKick , brightness ); // no kick : straight in
        count++;

        SaveState();
        UpdatePoints( false );
    }


    /*
        Filling up : points lighting, unlocking, sending up the meta curve, the root firing
    */

    bool   firing , sending;
    bool   firstTrip; // the next send up the meta curve is the first ever ( slow, the camera riding along )
    double fireAt , sendAt;
    long   pointsLit = -1;

    void Evaluate( double now )
    {
        if ( IsRoot ) {
            // full ( and nothing still on its way ) : bright, then down the point curves. Always watched : the camera cuts
            // here ( however it filled, wherever the bird is ), so it waits for the camera to be free of slides / loading
            bool live = Application.isPlaying && !testing;
            if ( !firing && count >= crystalsToFill && incoming == 0 && ( !live || anyDropping || CameraFree ) ) {
                firing = true;
                fireAt = now + brightTime;

                if ( live && !anyDropping ) StartCoroutine( WatchFire() ); // ( a drop going : already watching )

                foreach (var c in crystals) {
                    if ( c.mode != Ring || c.slot >= crystalsToFill ) continue;
                    c.targetBrightness = brightBrightness;
                    Sync( c );
                }
            }

            if ( firing && now >= fireAt ) {
                firing = false;
                Fire();
            }

            return;
        }

        // the first time it's full : unlocked, the meta curve animates in, then they all go up it
        if ( !unlocked && count >= crystalsToFill ) {
            unlocked = true;
            fullRings++; // ( a ring round the crystal for it )
            SaveState();
            UpdatePoints( false );
            // the first time : it turns on all the way along as the group goes up it, taking firstFillTime ( the camera rides along )
            firstTrip = true;
            SetCurves( metaCurve , true , false , unlockDelay + firstFillTime );

            if ( Application.isPlaying && !testing ) ApplyFill();

            sending = true;
            sendAt = now + unlockDelay;
        }

        // unlocked , quantized + firing , full again : bright , then off down the point curves ( like the portal's )
        if ( RefillsPoints && unlocked && !sending && !firing && !firstTrip && count >= crystalsToFill ) {
            firing = true;
            fireAt = now + brightTime;

            foreach (var c in crystals) {
                if ( c.mode != Ring || c.slot >= crystalsToFill ) continue;
                c.targetBrightness = brightBrightness;
                Sync( c );
            }
        }

        if ( firing && now >= fireAt ) {
            firing = false;
            FireUp();
        }

        // unlocked with crystals in the ring : up the meta curve they go ( quantized : once it's full again )
        if ( unlocked && !sending && !RefillsPoints && ( quantizeGiving ? count >= crystalsToFill : count > 0 ) ) {
            sending = true;
            sendAt = now + sendDelay;
        }

        if ( sending && now >= sendAt ) {
            sending = false;
            SendUp();
        }
    }

    // no slide or loading using the camera
    static bool CameraFree => ( God.cameraManager == null || God.cameraManager.slideManager == null || !God.cameraManager.slideManager.inSlide ) &&
                              ( God.sceneController == null || !God.sceneController.inLoadingTransition );

    // the full ring going off, filled from somewhere with no drop watching ( crystals up a meta curve, a mesh's crystals,
    // ... ) : cut here, see them go bright, explode off and flow down the curves ( the pull out ), then back to the bird
    IEnumerator WatchFire()
    {
        anyDropping = true;
        armed = false;
        StartCoroutine( FastForwardWhileDropping() );

        FrameShot();
        Shot( shotLookAt , shotFrom , MaxShotTime );

        float giveUp = Time.time + MaxShotTime;
        yield return null; // ( firing's set : Busy from here till they've all gone down )
        while ( NetworkBusy && Time.time < giveUp ) yield return null;

        yield return HoldForContinue();

        God.cameraManager.pointOfInterestManager.ClearPointOfInterest();
        anyDropping = false;
    }

    // all played out : Camera Hold Time ( X lets go sooner )
    IEnumerator HoldForContinue()
    {
        float until = Time.time + cameraHoldTime;
        while ( Time.time < until && !( waitForContinue && XHeld ) ) yield return null;
    }

    static bool XHeld => God.wren != null && God.wren.input != null && God.wren.input.ex > .5f;

    // through the whole shot : X : Fast Forward showing , holding it speeds the game up ( everything here runs on its clock )
    IEnumerator FastForwardWhileDropping()
    {
        if ( !waitForContinue || God.text == null ) yield break;
        God.text.ShowPrompt( "X : Fast Forward" );

        while ( anyDropping ) {
            bool paused = God.menu != null && God.menu.menuOn;
            if ( !paused ) Time.timeScale = XHeld ? fastForward : 1;
            yield return null;
        }

        if ( !( God.menu != null && God.menu.menuOn ) ) Time.timeScale = 1;
        God.text.HidePrompt();
    }

    void SendUp()
    {
        int n = 0;

        foreach (var c in crystals) {
            if ( c.mode != Ring || c.pending ) continue;

            // the first trip up : the whole curve in firstFillTime ( the camera rides along ), the group kept close
            float length = Mathf.Max( 1 , CachedPathLength( -1 ) );
            c.speedScale = firstTrip ? length / Mathf.Max( .01f , firstFillTime * travelSpeed ) : 1;
            float stagger = firstTrip ? c.stagger * .3f : c.stagger;

            c.mode = Travel;
            c.path = -1;
            c.pathT0 = -stagger * travelStagger * travelSpeed * c.speedScale / length;
            c.travelStart = simTime;
            c.targetBrightness = brightBrightness;
            Sync( c );
            n++;
        }

        // quantized : a full ring given = another white ring round the crystal ( the first one's counted when it unlocks )
        if ( quantizeGiving && !firstTrip && n > 0 ) fullRings++;

        count = 0;
        firstTrip = false;
        dropParent.incoming += n;
        SaveState();
    }

    // a mini's full ring going off : down the point curves to the focus point ( then up the meta curve , as they
    // arrive ) , the ring emptied to fill again
    void FireUp()
    {
        int n = 0;

        foreach (var c in crystals) {
            if ( c.mode != Ring || c.pending ) continue;

            if ( c.slot < crystalsToFill ) {
                int k = NextPointFrom( (float)c.slot / crystalsToFill * Mathf.PI * 2 );
                c.mode = Travel;
                c.path = k;
                c.pathT0 = -c.stagger * travelStagger * travelSpeed / Mathf.Max( 1 , CachedPathLength( k ) );
                c.travelStart = simTime;
                c.targetBrightness = brightBrightness;
                n++;
            } else {
                c.slot -= crystalsToFill; // the next ring's start : slide round into place
                settleUntil = System.Math.Max( settleUntil , simTime + 3 );
            }

            Sync( c );
        }

        count = Mathf.Max( 0 , count - crystalsToFill );
        fullRings++; // ( a white ring round the crystal for it )
        if ( dropParent != null && metaCurve != null ) dropParent.incoming += n;

        SaveState();
        UpdatePoints( false );
    }

    void Fire()
    {
        StartPullOut();

        foreach (var c in crystals) {
            if ( c.mode != Ring || c.pending ) continue;

            if ( c.slot < crystalsToFill ) {
                // down the curve of the next point round from it ( the one its part of the fill lit )
                int k = NextPointFrom( (float)c.slot / crystalsToFill * Mathf.PI * 2 );
                c.mode = Travel;
                c.path = k;
                c.pathT0 = -c.stagger * travelStagger * travelSpeed / Mathf.Max( 1 , CachedPathLength( k ) );
                c.travelStart = simTime;
            } else {
                c.slot -= crystalsToFill; // the next ring's start : slide round into place
                settleUntil = System.Math.Max( settleUntil , simTime + 3 );
            }

            Sync( c );
        }

        count -= crystalsToFill;
        fullRings++;
        CountTowardIsland( crystalsToFill ); // the island's only gets a whole ring, given ( a quantized add )

        if ( !unlocked ) {
            unlocked = true;
            if ( Application.isPlaying && !testing ) ApplyFill();
        }

        SaveState();
        UpdatePoints( false );
    }

    // how many crystals the ring needs before point k lights : the fill goes round from the first point at an even
    // rate, so it's however far round point k actually is ( the first lights with the first crystal )
    int PointThreshold( int k )
    {
        var p = crystalPoints[k];
        if ( p == null ) return int.MaxValue;

        float round = FillAngle( p.transform.position ) / ( Mathf.PI * 2 );
        return Mathf.Max( 1 , Mathf.CeilToInt( round * crystalsToFill ) );
    }

    // point k lights once the ring's passed it ( unlocked minis : all of them, for good )
    void UpdatePoints( bool instant )
    {
        int points = crystalPoints.Length;
        long lit = 0;

        for ( int k = 0; k < points && k < 63; k++ ) {
            if ( ( !IsRoot && unlocked && !RefillsPoints ) || count >= PointThreshold( k ) ) lit |= 1L << k;
        }

        if ( lit == pointsLit && !instant ) {
            return;
        }

        // the ones that just lit ( not loading in already lit ) : a sound + a burst at each
        if ( !instant && pointsLit != -1 && Application.isPlaying ) {
            long justLit = lit & ~pointsLit;

            for ( int k = 0; k < points && k < 63; k++ ) {
                if ( ( justLit & ( 1L << k ) ) != 0 && crystalPoints[k] != null ) PointLitEffects( k );
            }

            // the last one : every point full
            long all = points >= 63 ? long.MaxValue : ( 1L << points ) - 1;
            if ( justLit != 0 && lit == all ) PlaySound( God.sounds != null ? God.sounds.crystalDropOnAllPointsFilledClip : null );
        }

        pointsLit = lit;
        SetLogoTargets( lit , points , instant );

        for ( int k = 0; k < points; k++ ) {
            var p = crystalPoints[k];
            if ( p == null ) continue;

            bool on = k < 63 && ( lit & ( 1L << k ) ) != 0;
            // going off : erasing along it at the crystals' pace ( from the point , following them down to the focus point )
            float along = on ? -1 : CachedPathLength( k ) / Mathf.Max( .01f , travelSpeed ) + travelStagger;
            SetCurves( p.transform , on , instant , along , true );

            // the rest of what's under it ( not the curve's own meshes ) : on while it's lit. Its crystals ( + sphere )
            // stay, grey till it's lit ( ApplyCrystalGrey, below )
            foreach (var r in p.GetComponentsInChildren<Renderer>( true )) {
                if ( !( r is MeshRenderer || r is LineRenderer ) ) continue; // ( meshes + lines : not particles etc )

                if ( r.GetComponentInParent<Curve>( true ) == null && r.GetComponent<CurveMaterialController>() == null ) {
                    SetEnabledTracked( r , on || IsGreyable( r ) );
                }
            }
        }

        ApplyCrystalGrey();
    }

    // the crystals that go grey till their point's lit ( rather than vanishing ) : cut crystals + the spheres
    static bool IsGreyable( Renderer r ) => IsCutCrystal( r ) || r.name == "Sphere";

    // every point's crystals ( its own, its sphere, its arm in the central crystal - "Radial k" ) grey + dim till it's
    // lit ( Unlit Brightness ), the look's colour after. On the renderers, so the shared material's left alone
    void ApplyCrystalGrey()
    {
        var look = Look;
        float litSaturation = look != null ? look.saturation : 1;
        float litLightness = look != null ? look.lightness : 1;
        float unlitLightness = litLightness * ( look != null ? look.unlitBrightness : 1 );
        float armMultiplier = look != null ? look.colorMultiplier : 1;
        float pointMultiplier = look != null ? look.pointColorMultiplier : 1;
        float offMultiplier = look != null ? look.offColorMultiplier : 1;
        hueMpb ??= new MaterialPropertyBlock();

        for ( int k = 0; k < crystalPoints.Length; k++ ) {
            bool lit = pointsLit != -1 && k < 63 && ( pointsLit & ( 1L << k ) ) != 0;
            float saturation = lit ? litSaturation : 0;
            float lightness = lit ? litLightness : unlitLightness;

            if ( crystalPoints[k] != null ) {
                foreach (var r in crystalPoints[k].GetComponentsInChildren<Renderer>( true )) {
                    if ( IsGreyable( r ) ) SetUnlit( r , saturation , lightness , lit ? pointMultiplier : offMultiplier );
                }
            }

            var arm = centralCrystal != null ? centralCrystal.Find( "Radial " + k ) : null;
            if ( arm != null ) {
                foreach (var r in arm.GetComponentsInChildren<Renderer>( true )) SetUnlit( r , saturation , lightness , lit ? armMultiplier : offMultiplier );
            }
        }
    }

    static void SetUnlit( Renderer r , float saturation , float lightness , float colorMultiplier )
    {
        if ( r.sharedMaterial == null || !r.sharedMaterial.HasProperty( "_Saturation" ) ) return;

        r.GetPropertyBlock( hueMpb );
        hueMpb.SetFloat( "_Saturation" , saturation );
        if ( r.sharedMaterial.HasProperty( "_Lightness" ) ) hueMpb.SetFloat( "_Lightness" , lightness );
        if ( r.sharedMaterial.HasProperty( "_CenterOrbFalloff" ) ) hueMpb.SetFloat( "_ColorMultiplier" , colorMultiplier ); // ( a crystal )
        r.SetPropertyBlock( hueMpb );
    }

    // the first point at or past this far round the fill ( none past it : back round to the first )
    int NextPointFrom( float fillAngle )
    {
        int best = 0;
        float bestAngle = float.MaxValue;

        for ( int k = 0; k < crystalPoints.Length; k++ ) {
            if ( crystalPoints[k] == null ) continue;

            float a = FillAngle( crystalPoints[k].transform.position );
            if ( a >= fillAngle - 1e-4f && a < bestAngle ) {
                bestAngle = a;
                best = k;
            }
        }

        return best;
    }

    static void PlaySound( AudioClip clip )
    {
        if ( clip != null && God.audio != null ) God.audio.Play( clip , 1 , 1 );
    }

    // God's shared sound + particles, at the point ( a little higher each point round )
    void PointLitEffects( int k )
    {
        Vector3 at = crystalPoints[k].transform.position;

        var clip = litSound;
        if ( clip == null && God.sounds != null ) clip = God.sounds.crystalDropOnNewPointFilledClip != null ? God.sounds.crystalDropOnNewPointFilledClip : God.sounds.smallSuccessSound;
        if ( clip != null && God.audio != null ) God.audio.Play( clip , 1 + k * litPitchStep , litVolume );

        var particles = God.particleSystems != null ? God.particleSystems.Get( litParticles ) : null;
        if ( particles != null ) God.particleSystems.Emit( particles , at , litParticleAmount );
    }

    Curve PointCurve( int k ) => k >= 0 && k < crystalPoints.Length && crystalPoints[k] != null
        ? crystalPoints[k].GetComponentInChildren<Curve>( true )
        : null;


    void ApplyFill()
    {
        if ( turnOnWhenFilled != null ) foreach (var go in turnOnWhenFilled) SetActiveTracked( go , true );
        if ( turnOffWhenFilled != null ) foreach (var go in turnOffWhenFilled) SetActiveTracked( go , false );
    }


    /*
        Curves + objects. In edit mode ( testing ) whatever gets changed is put back after
    */

    static readonly Dictionary<GameObject , bool>              savedActive = new();
    static readonly Dictionary<Renderer , bool>                savedEnabled = new();
    static readonly Dictionary<CurveMaterialController , float> savedAmount = new();

    void SetEnabledTracked( Renderer r , bool on )
    {
        if ( r == null || r.enabled == on ) return;

        // edit mode shows them lit / unlit too ( a test puts them back after )
        if ( testing && !Application.isPlaying && !savedEnabled.ContainsKey( r ) ) savedEnabled[r] = r.enabled;
        r.enabled = on;
    }

    void SetActiveTracked( GameObject go , bool on )
    {
        if ( go == null || go.activeSelf == on ) return;
        if ( !Application.isPlaying && !testing ) return; // edit mode : leave the scene alone

        if ( !Application.isPlaying && !savedActive.ContainsKey( go ) ) savedActive[go] = go.activeSelf;
        go.SetActive( on );
    }

    // the CurveMaterialControllers on / under it animate in / out
    // ( fadeAlong : going off , they erase from where they started on , following along - the point curves , with the
    // crystals going down them - not shrinking back )
    void SetCurves( Component under , bool on , bool instant , float animateTime = -1 , bool fadeAlong = false )
    {
        float time = animateTime > 0 ? animateTime : curveAnimateTime;

        if ( under == null ) return;

        var root = under.gameObject;

        foreach (var c in root.GetComponentsInChildren<CurveMaterialController>( true )) {
            c.fadeFromOtherEnd = fadeAlong && !on && !instant && Application.isPlaying; // ( on : back to growing from its start )

            if ( !Application.isPlaying ) {
                // edit mode shows them in / out too ( a test puts them back after )
                if ( testing && !savedAmount.ContainsKey( c ) ) savedAmount[c] = c.amount;
                if ( c.amount != ( on ? 1 : 0 ) ) c.amount = on ? 1 : 0; // ( its lerp's a coroutine : those don't run in edit mode )
            } else if ( instant ) {
                c.amount = on ? 1 : 0;
            } else if ( on ) {
                c.lerpOnSpeed = Speed / Mathf.Max( .01f , time );
                animatingUntil = Mathf.Max( animatingUntil , Time.time + Scaled( time ) );
                c.LerpOn();
            } else {
                c.lerpOffSpeed = Speed / Mathf.Max( .01f , time );
                animatingUntil = Mathf.Max( animatingUntil , Time.time + Scaled( time ) );
                c.LerpOff();
            }
        }
    }

    static void RestoreTracked()
    {
        foreach (var kv in savedActive) if ( kv.Key != null ) kv.Key.SetActive( kv.Value );
        foreach (var kv in savedEnabled) if ( kv.Key != null ) kv.Key.enabled = kv.Value;
        foreach (var kv in savedAmount) if ( kv.Key != null ) kv.Key.amount = kv.Value;
        savedActive.Clear();
        savedEnabled.Clear();
        savedAmount.Clear();
    }


    /*
        Paths : the point curves ( toward the focus ) and the meta curve ( toward the parent ), whichever way round they were made
    */

    Curve PathCurve( int path ) => path == -1 ? metaCurve : PointCurve( path );

    float PathLength( int path )
    {
        var c = PathCurve( path );
        return c != null ? c.totalCurveLength : 1;
    }

    Vector3 PathPoint( int path , float t )
    {
        var curve = PathCurve( path );
        // the meta curve starts at the focus point ( where the point curves all meet ), the point curves at their points
        Vector3 from = path == -1 ? ( focusPoint != null ? focusPoint.position : centralCrystal.position ) : crystalPoints[path].transform.position;

        // made the other way round : run it backwards
        bool backwards = ( curve.GetPositionFromValueAlongCurve( 1 ) - from ).sqrMagnitude < ( curve.GetPositionFromValueAlongCurve( 0 ) - from ).sqrMagnitude;
        return curve.GetPositionFromValueAlongCurve( backwards ? 1 - t : t );
    }


    /*
        Dropping : fly close with crystals in the trail. The camera takes it in, the trail's shards fly to the ring
        ( ShardTrail's crown gather ), then they're ours
    */

    static bool anyDropping;
    public static bool AnyDropping => anyDropping; // ( a drop's shot going : the camera's busy )
    bool        armed;
    Transform   shotLookAt , shotFrom;

    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "CrystalDrop.Update" , "Crystals" );
    void Update()
    {
        using var _perf = s_perfUpdate.Auto();
        if ( Application.isPlaying ) {
            Simulate();
            TryDrop();
            UpdatePullOut();
            RetryTraceSpace();
        }
    }

    /*
        The root firing : the camera slowly backs out till it takes in the ring and the focus point both,
        so you see them go all the way down
    */

    float   animatingUntil; // curves still animating in / out till then
    bool    pullingOut;
    float   pullOutStart;
    Vector3 pullFromLook , pullFromPos , pullToLook , pullToPos;

    void StartPullOut()
    {
        if ( !Application.isPlaying || shotLookAt == null || focusPoint == null ) return;

        Vector3 ring = centralCrystal.position;
        Vector3 focus = focusPoint.position;
        Vector3 middle = ( ring + focus ) * .5f;

        // far enough back along the way it's looking now to fit them both ( and the ring round the crystal )
        float radius = Vector3.Distance( ring , focus ) * .5f + RingRadius;
        float distance = radius / Mathf.Tan( cameraFOV * .5f * Mathf.Deg2Rad ) * pullOutFraming;

        Vector3 back = shotFromBase - shotLookAt.position;
        back = back.sqrMagnitude > 1e-4f ? back.normalized : centralCrystal.forward;

        pullFromLook = shotLookAt.position;
        pullFromPos = shotFromBase;
        pullToLook = middle;
        pullToPos = middle + back * distance;

        pullOutStart = Time.time;
        pullingOut = true;
    }

    void UpdatePullOut()
    {
        if ( !pullingOut || shotLookAt == null ) return;

        float t = Mathf.Clamp01( ( Time.time - pullOutStart ) / Mathf.Max( .01f , Scaled( pullOutTime ) ) );
        float s = Mathf.SmoothStep( 0 , 1 , t );

        shotLookAt.position = Vector3.Lerp( pullFromLook , pullToLook , s );
        SetShotFrom( Vector3.Lerp( pullFromPos , pullToPos , s ) );

        if ( t >= 1 ) pullingOut = false;
    }

    void TryDrop()
    {
        var wren = God.wren;

        if ( wren == null || centralCrystal == null || testing || onlyFillOnActivityComplete ) {
            return;
        }

        float d = Vector3.Distance( wren.transform.position , centralCrystal.position );

        if ( !armed ) {
            if ( d > triggerDistance + armDistance && wren.canMove &&
                 ( God.sceneController == null || !God.sceneController.inLoadingTransition ) ) {
                armed = true;
            }

            return;
        }

        if ( d < triggerDistance && !anyDropping && wren.canMove && wren.shards.numExtraShards > 0 && RoomInRing > 0 ) {
            StartCoroutine( Drop() );
        }
    }

    // whatever extra crystals the bird's carrying, dropped here from wherever it is ( an Activity with this as its
    // Crystal Drop, when you leave it ) : as soon as it can ( the bird free to move, no other drop going ), for a while
    // ( after at least minDelay : crystals just given time to join the trail )
    public void DropWhenReady( float waitUpTo = 15 , float minDelay = 0 )
    {
        if ( !Application.isPlaying || !isActiveAndEnabled || centralCrystal == null ) return;
        StartCoroutine( DropWhenReadyRoutine( waitUpTo , minDelay ) );
    }

    IEnumerator DropWhenReadyRoutine( float waitUpTo , float minDelay )
    {
        if ( minDelay > 0 ) yield return new WaitForSeconds( minDelay );

        float until = Time.time + waitUpTo;

        while (Time.time < until) {
            var wren = God.wren;
            if ( wren == null || wren.shards.numExtraShards <= 0 || RoomInRing <= 0 ) yield break; // ( nothing to drop, or no room )

            bool inSlide = God.cameraManager != null && God.cameraManager.slideManager != null && God.cameraManager.slideManager.inSlide;

            if ( !anyDropping && !testing && wren.canMove && !inSlide && ( God.sceneController == null || !God.sceneController.inLoadingTransition ) ) {
                yield return Drop();
                yield break;
            }

            yield return null;
        }
    }

    // given straight here from somewhere else ( an Activity with this as its Crystal Drop, giving its reward ) : the
    // camera cuts here, and they fall in from just above the shot ( or come along path, from just out of shot ).
    // Returns how many it's taking ( the room in the ring ) : the rest are the bird's. An unlocked mini ( straight up
    // its meta curve ) takes none : those go the usual way, with the bird
    public int DeliverFromAfar( int n , Curve path = null )
    {
        if ( !Application.isPlaying || !isActiveAndEnabled || centralCrystal == null || PassesThrough ) return 0;

        n = Mathf.Min( n , RoomInRing );
        if ( n > 0 ) StartCoroutine( DeliverRoutine( n , path ) );
        return n;
    }

    IEnumerator DeliverRoutine( int n , Curve path )
    {
        // after any other drop, and once the slides are over ( given mid slides : the shot would take the camera from the
        // next one ). Out of them for a moment, not just between two
        float clearSince = Time.time - 1; // ( clear already : straight away , the same frame , no gap )
        while ( anyDropping || Time.time - clearSince < .3f ) {
            bool inSlide = God.cameraManager != null && God.cameraManager.slideManager != null && God.cameraManager.slideManager.inSlide;
            bool loading = God.sceneController != null && God.sceneController.inLoadingTransition;
            if ( anyDropping || inSlide || loading ) clearSince = Time.time;
            yield return null;
        }

        n = Mathf.Min( n , RoomInRing );
        if ( n <= 0 ) yield break;

        anyDropping = true;
        armed = false;
        StartCoroutine( FastForwardWhileDropping() );

        FrameShot();
        Shot( shotLookAt , shotFrom , MaxShotTime );

        int startSlot = count;
        float fill = Scaled( FillTimeFor( n ) ); // ( fewer, quicker )
        bool goingUp = !IsRoot && count + n >= crystalsToFill;
        bool firstUnlock = goingUp && !unlocked;

        Vector3 ring = centralCrystal.position;
        float seeDistance = RingRadius * cameraDistance;
        float halfHeight = seeDistance * Mathf.Tan( cameraFOV * .5f * Mathf.Deg2Rad ); // ( of the shot, at the ring )

        if ( path == null ) {
            // a row just above the top of the shot, falling in one after another ( counted as they get there )
            for ( int i = 0; i < n; i++ ) {
                float across = ( n > 1 ? (float)i / ( n - 1 ) - .5f : 0 ) * halfHeight;
                Vector3 from = ring + shotFrom.up * halfHeight * 1.3f + shotFrom.right * across + Random.insideUnitSphere * RingRadius * .2f;

                var c = Spawn( from , Vector3.zero , startSlot + i , NoKick , litBrightness );
                c.delay = (float)i / n * fill;
                c.pending = true;
                Sync( c );
            }
        } else {
            // along the path, toward its end nearest the ring, the front one starting just out of shot. Moved along it
            // from here ( held in the ring waiting, delay ), let go at its end to be pulled into their spots
            bool backwards = ( path.GetPositionFromValueAlongCurve( 0 ) - ring ).sqrMagnitude < ( path.GetPositionFromValueAlongCurve( 1 ) - ring ).sqrMagnitude;
            float length = Mathf.Max( 1 , path.totalCurveLength );
            float startT = Mathf.Clamp01( 1 - seeDistance * 1.2f / length );
            float gap = travelSpeed * fill / n / length; // ( arriving across the fill time )

            System.Func<float , Vector3> along = t => path.GetPositionFromValueAlongCurve( backwards ? 1 - t : t );

            var moving = new List<(Crystal c , float t0)>();
            for ( int i = 0; i < n; i++ ) {
                float t0 = startT - i * gap;
                var c = Spawn( along( Mathf.Max( 0 , t0 ) ) , Vector3.zero , startSlot + i , Settled , litBrightness );
                c.delay = 1e6f;
                c.pending = true;
                Sync( c );
                moving.Add( (c , t0) );
            }

            double start = simTime;
            float travelGiveUp = Time.time + MaxShotTime;

            while ( moving.Count > 0 && Time.time < travelGiveUp ) {
                float gone = (float)( ( simTime - start ) * travelSpeed / length );

                for ( int k = moving.Count - 1; k >= 0; k-- ) {
                    var (c , t0) = moving[k];
                    float t = t0 + gone;

                    if ( t >= 1 ) {
                        c.delay = (float)( simTime - c.spawnTime ); // there : pulled in now, counts in a moment
                        moving.RemoveAt( k );
                    }

                    Teleport( c , along( Mathf.Clamp01( t ) ) );
                }

                yield return null;
            }

            foreach (var (c , _) in moving) c.delay = (float)( simTime - c.spawnTime ); // ( never got there : in anyway )
        }

        yield return FinishDrop( goingUp , firstUnlock );
    }

    IEnumerator Drop()
    {
        anyDropping = true;
        armed = false;
        StartCoroutine( FastForwardWhileDropping() );
        PlaySound( God.sounds != null ? God.sounds.crystalDropOnDropOffClip : null );

        var shards = God.wren.shards;
        var trail = shards.shardTrail;
        // only as many as the ring still needs : the rest get dropped ( scatter off the trail, don't count )
        int n = Mathf.Min( shards.numExtraShards , RoomInRing );

        // passing straight through ( an unlocked mini ) : no ring, they fly straight to the start of the meta curve and up it
        bool passThrough = PassesThrough && metaCurve != null;
        int startSlot = passThrough ? 0 : count;

        FrameShot();

        float dropFillTime = Scaled( FillTimeFor( n ) ); // ( fewer, quicker )
        float gatherTime = dropFillTime + trail.crownPushTime + 2; // ( the trail settles at its own pace )
        bool goingUp = !IsRoot && ( PassesThrough || count + n >= crystalsToFill );
        bool firstUnlock = goingUp && !unlocked; // this one fills it for the first time : ride along the meta curve

        // held till everything it sets off has finished ( let go of below )
        Shot( shotLookAt , shotFrom , MaxShotTime );

        // ( all to one spot : the ring's radius 0, round the curve's start )
        if ( passThrough ) {
            trail.StartCrown( n , 0 , crystalsToFill , PathPoint( -1 , 0 ) , FillA , FillB , 0 , dropFillTime ,
                trailCrystalScale , arriveDistance );
        } else {
            trail.StartCrown( n , startSlot , crystalsToFill , centralCrystal.position , FillA , FillB , RingRadius , dropFillTime ,
                trailCrystalScale , arriveDistance );
        }

        // each one, as it gets close to its spot ( the trail flags it ), becomes ours right where it is, and counts
        // ( so the points light just as the fill passes them ). Read back off the GPU, a frame or two behind
        var takenOver = new bool[n];
        int taken = 0;
        bool reading = false;
        float giveUpAt = Time.time + gatherTime + 3;

        while ( taken < n && Time.time < giveUpAt ) {
            if ( !reading && trail.shardBuffer != null ) {
                reading = true;

                UnityEngine.Rendering.AsyncGPUReadback.Request( trail.shardBuffer , n * 16 * sizeof(float) , 0 , request => {
                    reading = false;
                    if ( this == null || request.hasError ) return;

                    var data = request.GetData<float>();
                    int arrivedNow = 0;

                    for ( int i = 0; i < n; i++ ) {
                        if ( takenOver[i] || data[i * 16 + 14] < .5f ) continue; // debug.x : flagged close enough

                        takenOver[i] = true;
                        var c = Spawn( new Vector3( data[i * 16] , data[i * 16 + 1] , data[i * 16 + 2] ) ,
                            new Vector3( data[i * 16 + 3] , data[i * 16 + 4] , data[i * 16 + 5] ) , startSlot + i , Settled | Flash , litBrightness );

                        if ( passThrough ) IntoMetaCurve( c ); // got to the curve : bright, and up it
                        else arrivedNow++;
                    }

                    taken += arrivedNow;
                    if ( arrivedNow > 0 ) Arrived( arrivedNow );
                } );
            }

            yield return null;
        }

        // any that never got close ( took too long ) : straight into their spots ( or onto the curve )
        int late = 0;
        for ( int i = 0; i < n; i++ ) {
            if ( takenOver[i] ) continue;

            if ( passThrough ) {
                IntoMetaCurve( Spawn( PathPoint( -1 , 0 ) , Vector3.zero , 0 , Settled | Flash , litBrightness ) );
                continue;
            }

            Spawn( SlotPosition( startSlot + i ) , Vector3.zero , startSlot + i , Settled | Flash , litBrightness );
            late++;
        }

        if ( late > 0 ) Arrived( late );

        // the trail lets go of them all
        trail.EndCrown();
        shards.SpendExtraShards();

        yield return FinishDrop( goingUp , firstUnlock );
    }

    // the end of a drop : minis going up, the camera after them ; then held till it's all played out, and let go
    IEnumerator FinishDrop( bool goingUp , bool firstUnlock )
    {
        float giveUp = Time.time + MaxShotTime;

        // going up the meta curve : watch them leave ( the ring empties ), a moment more, then cut to the parent
        // to see them arrive
        if ( goingUp && firstUnlock ) {
            // the first time : ride along the meta curve with them, to see what it connects to
            while ( ( sending || HasRingCrystals ) && Time.time < giveUp ) yield return null;
            yield return FollowMetaCurve();
        } else if ( goingUp ) {
            // ( going off down the point curves first : till they're all on the meta curve )
            while ( ( sending || firing || HasRingCrystals || GoingDownPoints ) && Time.time < giveUp ) yield return null;
            yield return new WaitForSeconds( Scaled( 1 ) );

            dropParent.FrameShot( MetaApproach );
            Shot( dropParent.shotLookAt , dropParent.shotFrom , MaxShotTime );

            // no waiting for them to come the whole way : they're just out of shot already
            SkipAheadOnMeta( dropParent.RingRadius * dropParent.cameraDistance * 1.2f );
        }

        // only let go once everything's done : here, and everywhere it sets off up the network
        // ( arriving, unlocking, curves animating in, going up, the root firing down to the portal )
        while ( NetworkBusy && Time.time < giveUp ) yield return null;

        yield return HoldForContinue();

        God.cameraManager.pointOfInterestManager.ClearPointOfInterest();
        anyDropping = false;
    }

    const float MaxShotTime = 90; // ( in case something never settles )

    // the camera rides the meta curve with the group going up it ( a bit behind + above the middle of them, looking on
    // ahead down the curve as it turns on ), then settles onto the parent's own shot once they're all there
    IEnumerator FollowMetaCurve()
    {
        float length = Mathf.Max( 1 , PathLength( -1 ) );
        Vector3 from = shotFromBase , look = shotLookAt.position;
        float giveUp = Time.time + MaxShotTime;

        while ( Time.time < giveUp ) {
            float sum = 0;
            int onIt = 0;

            foreach (var c in crystals) {
                if ( c.mode != Travel || c.path != -1 ) continue;
                sum += Mathf.Clamp01( PathT( c ) );
                onIt++;
            }

            if ( onIt == 0 ) break; // all arrived

            float middle = sum / onIt;
            Vector3 wantFrom = PathPoint( -1 , Mathf.Clamp01( middle - followBehind / length ) ) + Vector3.up * followHeight;
            Vector3 wantLook = PathPoint( -1 , Mathf.Clamp01( middle + followLookAhead / length ) );

            float k = 1 - Mathf.Exp( -Time.deltaTime * followSmoothing );
            from = Vector3.Lerp( from , wantFrom , k );
            look = Vector3.Lerp( look , wantLook , k );

            shotLookAt.position = look;
            SetShotFrom( from );

            yield return null;
        }

        // glide onto the parent's shot, then hand over to it ( the same place by then : no jump )
        dropParent.FrameShot( MetaApproach );
        Vector3 startFrom = shotFromBase , startLook = shotLookAt.position;
        float glide = Mathf.Max( .01f , Scaled( 1.5f ) );

        for ( float t = 0; t < 1; t += Time.deltaTime / glide ) {
            float s = Mathf.SmoothStep( 0 , 1 , t );
            SetShotFrom( Vector3.Lerp( startFrom , dropParent.shotFromBase , s ) , false );
            shotLookAt.position = Vector3.Lerp( startLook , dropParent.shotLookAt.position , s );
            shotFrom.rotation = Quaternion.LookRotation( shotLookAt.position - shotFromBase );
            yield return null;
        }

        Shot( dropParent.shotLookAt , dropParent.shotFrom , MaxShotTime );
    }

    // one off the trail at the start of the meta curve : it goes bright and up it, straight to the parent
    void IntoMetaCurve( Crystal c )
    {
        c.mode = Travel;
        c.path = -1;
        c.pathT0 = 0;
        c.travelStart = simTime;
        c.targetBrightness = brightBrightness;
        Sync( c );
        dropParent.incoming++;
    }

    // everything on its way up the meta curve jumps forward ( keeping its spacing ) till the front one is this far from
    // the end : the camera's just cut to the parent, so they're arriving from just out of shot
    void SkipAheadOnMeta( float distanceFromEnd )
    {
        float length = PathLength( -1 );
        if ( length <= 0 ) return;

        float front = float.MinValue;
        foreach (var c in crystals) {
            if ( c.mode == Travel && c.path == -1 ) front = Mathf.Max( front , PathT( c ) );
        }

        float shift = Mathf.Clamp01( 1 - distanceFromEnd / length ) - front;
        if ( front == float.MinValue || shift <= 0 ) return;

        foreach (var c in crystals) {
            if ( c.mode != Travel || c.path != -1 ) continue;

            c.pathT0 += shift;
            Teleport( c , PathPoint( -1 , Mathf.Max( 0 , PathT( c ) ) ) );
        }
    }

    // how many more the ring takes before it's full ( an unlocked mini isn't filling : everything goes straight through )
    // where the meta curve comes into the parent from ( a way back from its end )
    Vector3 MetaApproach => metaCurve != null && metaCurve.totalCurveLength > 0 ? PathPoint( -1 , .8f ) : focusPoint != null ? focusPoint.position : centralCrystal.position;

    int RoomInRing => PassesThrough ? int.MaxValue : Mathf.Max( 0 , crystalsToFill - count );

    // an unlocked mini that isn't quantized : no ring to fill, every drop goes straight up
    bool PassesThrough => !IsRoot && unlocked && !quantizeGiving;

    bool GoingDownPoints
    {
        get
        {
            foreach (var c in crystals) if ( c.mode == Travel && c.path >= 0 ) return true;
            return false;
        }
    }

    bool HasRingCrystals
    {
        get
        {
            foreach (var c in crystals) if ( c.mode == Ring ) return true;
            return false;
        }
    }

    // still something going on here
    bool Busy
    {
        get
        {
            if ( firing || sending || incoming > 0 || pullingOut ) return true;
            if ( Time.time < animatingUntil ) return true; // curves animating in / out

            if ( simTime < settleUntil ) return true; // still settling into their spots

            foreach (var c in crystals) {
                if ( c.mode == Travel || c.pending ) return true;
            }

            for ( int id = 0; id < MaxPieces; id++ ) {
                if ( pieceLit[id] != pieceTarget[id] ) return true; // logo crystals fading
            }

            return false;
        }
    }

    bool NetworkBusy => Busy || ( dropParent != null && dropParent.NetworkBusy );

    // some made it into the ring : counted, saved, the points they pass light
    void Arrived( int n )
    {
        count += n;
        SaveState();
        UpdatePoints( false );
    }

    float MaxPointPathLength()
    {
        float m = 0;
        for ( int k = 0; k < crystalPoints.Length; k++ ) m = Mathf.Max( m , PathLength( k ) );
        return m;
    }

    void Shot( Transform lookAt , Transform from , float time )
    {
        God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( lookAt , from , time , 100 , cameraFOV , 1f , false , .1f , true );
    }

    void EnsureShotTransforms()
    {
        if ( shotLookAt != null ) return;

        shotLookAt = new GameObject( "CrystalDropLookAt" ).transform;
        shotLookAt.SetParent( transform , false );
        shotLookAt.gameObject.hideFlags = HideFlags.DontSave;
        shotFrom = new GameObject( "CrystalDropShotFrom" ).transform;
        shotFrom.SetParent( transform , false );
        shotFrom.gameObject.hideFlags = HideFlags.DontSave;
    }

    // straight on to the ring, looking right at the central crystal from cameraDistance x its radius out along its forward
    // ( comingFrom : crystals arriving from there, up a meta curve : looks from that side instead, to see them come in )
    void FrameShot( Vector3? comingFrom = null )
    {
        EnsureShotTransforms();

        Vector3 ring = centralCrystal.position;

        // from the side the curves are on : the way the focus point faces ( it's where they come in along ). Facing
        // across the ring, the side it's on instead ( so it's in shot, beyond the ring )
        Vector3 toward = comingFrom ?? ( focusPoint != null ? focusPoint.position : ring + centralCrystal.forward );
        float side = Vector3.Dot( toward - ring , centralCrystal.forward ) < 0 ? -1 : 1;

        if ( comingFrom == null && focusPoint != null ) {
            float facing = Vector3.Dot( focusPoint.forward , centralCrystal.forward );
            if ( Mathf.Abs( facing ) > .1f ) side = facing < 0 ? -1 : 1;
        }

        if ( cameraFromBack && comingFrom == null ) side = -side; // ( watching them arrive : always the side they come from )

        Vector3 from = ring + centralCrystal.forward * side * RingRadius * cameraDistance;

        shotLookAt.position = ring;
        SetShotFrom( from );
    }


    /*
        Test Drop : a pretend trail of crystals near the central crystal flies in ( no bird, no trail needed ),
        and whatever it sets off happens ( points, unlocking, up the meta curve, the root firing ). Works in edit mode.
        Nothing's saved, and every dropper goes back to how it was after
    */

    static readonly List<CrystalDrop> all = new();
    static double testEndTime;

    [EasyButtons.Button( "Test Drop" )]
    public void TestDrop()
    {
        if ( centralCrystal == null ) {
            Debug.LogWarning( "[CrystalDrop] Needs a Central Crystal" , this );
            return;
        }

        if ( !testing ) {
            foreach (var d in all) d.Rebuild();
        }

        testing = true;

        Vector3 outward = Vector3.ProjectOnPlane( centralCrystal.forward , Vector3.up );
        if ( outward.sqrMagnitude < .01f ) outward = Vector3.forward;
        outward.Normalize();

        Vector3 bird = centralCrystal.position + outward * triggerDistance * .8f;
        Vector3 velocity = Vector3.Cross( Vector3.up , outward ) * testBirdSpeed;
        float spacing = testBirdSpeed * Time.fixedDeltaTime;

        int startSlot = PassesThrough ? 0 : count;
        int testCount = Mathf.Min( testCrystals , RoomInRing ); // ( like a real drop : only what the ring needs )

        for ( int i = 0; i < testCount; i++ ) {
            var c = Spawn( bird - velocity.normalized * spacing * i + Random.insideUnitSphere * .5f , velocity * Time.fixedDeltaTime * .5f ,
                startSlot + i , 0 , litBrightness );
            c.delay = (float)i / Mathf.Max( 1 , testCount ) * FillTimeFor( testCount ); // filling round in order, like the real ones ( fewer, quicker )
            c.pending = true;                                           // counts when it gets there
            Sync( c );
        }


        UpdatePoints( false );

        FrameShot();

#if UNITY_EDITOR
        if ( !Application.isPlaying ) {
            var view = UnityEditor.SceneView.lastActiveSceneView;
            if ( view != null ) view.AlignViewToObject( shotFrom );
        }
#endif

        // long enough for anything it sets off to play out
        testEndTime = Now + Scaled( fillTime + PushTime + 2 + Mathf.Max( unlockDelay , brightTime ) + travelStagger * 2 +
                      ( PathLength( -1 ) + MaxPointPathLength() ) / Mathf.Max( 1 , travelSpeed ) + 2 );
    }

    static void EndTest()
    {
        testing = false;
        RestoreTracked();
        foreach (var d in all) d.Rebuild();
    }


    /*
        Setup / edit mode ticking / drawing
    */

    void OnEnable()
    {
        if ( string.IsNullOrEmpty( saveID ) && !IsPrefabAsset ) NewSaveID();

        all.Add( this );
        Camera.onPreCull -= Draw;
        Camera.onPreCull += Draw;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditorTick;
        UnityEditor.EditorApplication.update += EditorTick;
#endif

        armed = false;
        lastStepTime = Now;
        Rebuild();
        ApplyLook();
    }

    void OnDisable()
    {
        all.Remove( this );
        Camera.onPreCull -= Draw;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditorTick;
#endif

        if ( anyDropping ) {
            anyDropping = false;
            if ( Application.isPlaying && Time.timeScale > 1 ) Time.timeScale = 1; // ( cut off fast forwarding )
            if ( Application.isPlaying && God.instance != null && God.text != null ) God.text.HidePrompt();
        }

        ReleaseGpu();
    }

    // the project doesn't reload scripts going into play mode, so these would carry over from last time
    // ( a drop cut off half way would block every drop after )
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void ResetStatics()
    {
        testing = false;
        anyDropping = false;
        savedActive.Clear();
        savedEnabled.Clear();
        savedAmount.Clear();
    }

#if UNITY_EDITOR
    void EditorTick()
    {
        if ( this == null || Application.isPlaying ) return;

        Simulate();
        GenerationEditorTick();
        RetryTraceSpace();
        FitArmLines(); // ( points dragged about : their lines follow )

        // points moved round the ring ( or the amount changed ) : the right ones lit
        if ( centralCrystal != null ) UpdatePoints( false );

        // the test's done : back to how it was ( once, from whichever dropper gets here first )
        if ( testing && Now > testEndTime ) {
            EndTest();
        }

        if ( testing ) UnityEditor.SceneView.RepaintAll();
    }
#endif

    private static readonly PerfSampler s_perfLateUpdate = Perf.Sampler( "CrystalDrop.LateUpdate" , "Crystals" );
    void LateUpdate()
    {
        using var _perf = s_perfLateUpdate.Auto();
        if ( Application.isPlaying && testing && Now > testEndTime ) {
            EndTest();
        }

        if ( Application.isPlaying ) WobbleShot();
    }

    /*
        The shot camera : every shot sets where it should be ( shotFromBase ), and on top of that it drifts about a little
        and the left stick can push it, always still looking at the same spot
    */

    Vector3 shotFromBase;
    Vector3 nudge;

    void SetShotFrom( Vector3 from , bool turn = true )
    {
        shotFromBase = from;
        shotFrom.position = from;
        if ( turn ) shotFrom.rotation = Quaternion.LookRotation( shotLookAt.position - from , Vector3.up );
    }

    // -1 - 1, smooth : a slow wave and a smaller quicker one ( seed : which wander )
    static float Wander( float t , float seed )
    {
        return ( Mathf.PerlinNoise( t , seed + .5f ) - .5f ) * 2 * .7f + ( Mathf.PerlinNoise( t * 3.1f , seed + 5.5f ) - .5f ) * 2 * .3f;
    }

    void WobbleShot()
    {
        if ( shotFrom == null || shotLookAt == null ) return;

        // only while it's our shot the camera's using
        var poi = God.cameraManager != null ? God.cameraManager.pointOfInterestManager : null;
        if ( poi == null || poi.cameraController != shotFrom ) {
            nudge = Vector3.zero;
            return;
        }

        Vector3 look = shotLookAt.position;
        Vector3 forward = ( look - shotFromBase ).sqrMagnitude > 1e-6f ? ( look - shotFromBase ).normalized : Vector3.forward;
        Vector3 right = Vector3.Cross( Vector3.up , forward ).normalized;
        if ( right.sqrMagnitude < .01f ) right = Vector3.right;
        Vector3 up = Vector3.Cross( forward , right );

        // soft drifting : a slow wander and a smaller quicker one on top ( like holding it ), more the further away it is
        float distance = Vector3.Distance( shotFromBase , look );
        float amount = cameraNoiseAmount * Mathf.Max( 1 , distance / 20 );
        float t = Time.time * cameraNoiseSpeed;

        Vector3 drift = ( right * Wander( t , 0 ) + up * Wander( t , 10 ) + forward * Wander( t , 20 ) * .5f ) * amount;
        look += ( right * Wander( t * .8f , 30 ) + up * Wander( t * .8f , 40 ) ) * amount * cameraLookNoise;

        // pushed about by the left stick ( the bird's held still for the shot, so it's free )
        Vector3 want = Vector3.zero;
        if ( God.wren != null && God.wren.input != null ) want = ( right * God.wren.input.leftX + up * God.wren.input.leftY ) * cameraNudge;
        nudge = Vector3.Lerp( nudge , want , 1 - Mathf.Exp( -Time.deltaTime * cameraNudgeSmoothing ) );

        Vector3 from = shotFromBase + drift + nudge;
        shotFrom.position = from;
        shotFrom.rotation = Quaternion.LookRotation( look - from , Vector3.up );
    }

    /*
        The GPU side : CrystalDrop.compute steps every crystal ( _Phys ) from what we've told it ( _States ), and writes
        _Particles, which the crystal material draws straight from ( no lists of matrices built here each frame ).
        The paths ( point curves + meta curve ) get sampled into a buffer now and then, not evaluated per crystal
    */

    const int PathSamples = 64;

    ComputeShader simShader;
    int           stepKernel;
    ComputeBuffer stateBuffer , physBuffer , particleBuffer , pathBuffer , pathLengthBuffer , argsBuffer;
    ComputeBuffer weightBuffer; // the Randomness Weight table ( WeightTable )
    readonly uint[] args = new uint[5];
    Vector3[]     pathPoints;
    float[]       pathLengths = new float[0];
    double        pathsBakedAt = double.MinValue;
    double        settleUntil;   // ring ones still settling into their spots till then ( sim time )
    double        wakeUntil;     // keep stepping till then, even if nothing seems to be going on

    Material defaultMaterial , formMaterial;
    MaterialPropertyBlock drawMpb;
    Mesh     defaultMesh;

    // something changed : step for a while ( once it's all still, the GPU just leaves them where they are )
    void Wake() => wakeUntil = System.Math.Max( wakeUntil , simTime + 4 );

    bool IsAwake => simTime < wakeUntil || simTime < settleUntil || firing || sending || HasMoving;

    bool HasMoving
    {
        get
        {
            foreach (var c in crystals) if ( c.mode == Travel || c.pending ) return true;
            return false;
        }
    }

    Vector3    wokenCenter;
    Quaternion wokenRotation;

    // the central crystal moved / turned ( dragging it in the editor ) : the ring goes with it
    void WakeIfMoved()
    {
        if ( centralCrystal == null ) return;

        if ( centralCrystal.position != wokenCenter || centralCrystal.rotation != wokenRotation ) {
            wokenCenter = centralCrystal.position;
            wokenRotation = centralCrystal.rotation;
            pathsBakedAt = double.MinValue; // ( the curves moved with it )
            Wake();
        }
    }

    // room for this many ( the GPU buffers are remade bigger : what's on them is respawned where it should be )
    void EnsureCapacity( int n )
    {
        if ( states.Length >= n ) return;

        int size = Mathf.Max( 64 , Mathf.NextPowerOfTwo( n ) );
        System.Array.Resize( ref states , size );
        System.Array.Resize( ref generations , size );

        ReleaseSimBuffers(); // ( remade at the next step, the new size )
    }

    bool EnsureGpu()
    {
        if ( simShader == null ) {
            simShader = Resources.Load<ComputeShader>( "Shaders/CrystalDropShaders/CrystalDrop" );
            if ( simShader == null ) return false;
            stepKernel = simShader.FindKernel( "Step" );
        }

        if ( stateBuffer != null && stateBuffer.count == states.Length ) return true;

        ReleaseSimBuffers();
        int size = Mathf.Max( 1 , states.Length );
        stateBuffer = new ComputeBuffer( size , StateStride );
        physBuffer = new ComputeBuffer( size , PhysStride );
        particleBuffer = new ComputeBuffer( size , ParticleStride );

        // fresh buffers know nothing : everyone respawns where they should be now
        foreach (var c in crystals) {
            Vector3 at = c.mode == Ring ? RingTarget( c.slot ) : PathPoint( c.path , Mathf.Clamp01( PathT( c ) ) );
            states[c.index].spawnPos = at;
            states[c.index].spawnVel = Vector3.zero;
            states[c.index].generation = ++generations[c.index];
            states[c.index].flags = Alive | Settled;
            states[c.index].spawnBrightness = c.targetBrightness;
        }

        // ( the physics starts on a generation nobody has, so everything spawns on the first step )
        var phys = new float[size * 16];
        for ( int i = 0; i < size; i++ ) phys[i * 16 + 14] = System.BitConverter.Int32BitsToSingle( -1 );
        physBuffer.SetData( phys );

        statesDirty = true;
        return true;
    }

    void GpuSteps( int steps )
    {
        if ( centralCrystal == null || highWater == 0 || !EnsureGpu() ) return;

        if ( pathBuffer == null ) BakePaths();

        if ( statesDirty ) {
            stateBuffer.SetData( states , 0 , 0 , highWater );
            statesDirty = false;
        }

        // once a frame, not per crystal
        Vector3 fillA = FillA , fillB = FillB;
        bool form = UsesFormBuffer;

        var cs = simShader;
        cs.SetBuffer( stepKernel , "_States" , stateBuffer );
        cs.SetBuffer( stepKernel , "_Phys" , physBuffer );
        cs.SetBuffer( stepKernel , "_Particles" , particleBuffer );
        cs.SetBuffer( stepKernel , "_PathPoints" , pathBuffer );
        cs.SetBuffer( stepKernel , "_PathLengths" , pathLengthBuffer );
        cs.SetInt( "_Count" , highWater );
        cs.SetFloat( "_SimTime" , (float)simTime );
        cs.SetVector( "_Center" , centralCrystal.position );
        cs.SetVector( "_FillA" , fillA );
        cs.SetVector( "_FillB" , fillB );
        cs.SetVector( "_Forward" , centralCrystal.forward );
        cs.SetVector( "_Right" , centralCrystal.right );
        cs.SetFloat( "_RingRadius" , RingRadius );
        cs.SetInt( "_Slots" , Mathf.Max( 1 , crystalsToFill ) );
        cs.SetFloat( "_RingRandomness" , ringRandomness );
        cs.SetFloat( "_ScaleRandomness" , scaleRandomness );
        var table = WeightTable;
        if ( weightBuffer == null ) {
            weightBuffer = new ComputeBuffer( WeightSamples , sizeof(float) );
            weightBufferStale = true;
        }
        if ( weightBufferStale ) {
            weightBuffer.SetData( table );
            weightBufferStale = false;
        }
        cs.SetBuffer( stepKernel , "_WeightTable" , weightBuffer );
        cs.SetFloat( "_CenterOffset" , randomnessCenterOffset );
        cs.SetFloat( "_Push" , Push );
        cs.SetFloat( "_PushTime" , PushTime );
        cs.SetFloat( "_PullIn" , PullIn );
        cs.SetFloat( "_Pull" , Pull );
        cs.SetFloat( "_Damping" , Damping );
        cs.SetFloat( "_TravelSpeed" , travelSpeed );
        cs.SetInt( "_PathSamples" , PathSamples );
        cs.SetFloat( "_Dt" , 1 / StepRate );
        cs.SetInt( "_FormPacking" , form ? 1 : 0 );
        cs.SetFloat( "_CrystalSize" , crystalSize );
        cs.SetFloat( "_LitBrightness" , litBrightness );
        cs.SetFloat( "_FlashBrightness" , arrivalFlashBrightness );
        cs.SetFloat( "_FlashSize" , arrivalFlashSize );
        cs.SetFloat( "_FlashTime" , arrivalFlashTime );

        bool bird = Application.isPlaying && God.wren != null;
        cs.SetVector( "_WrenPos" , bird ? God.wren.transform.position : Vector3.one * 1e6f );
        cs.SetVector( "_WrenVel" , bird ? God.wren.physics.rb.velocity : Vector3.zero );
        cs.SetFloat( "_BirdVortex" , bird ? birdVortex : 0 );

        if ( form ) {
            var mat = FormMaterial;
            float size = mat != null && mat.HasProperty( "_Size" ) ? mat.GetFloat( "_Size" ) : 1;
            cs.SetFloat( "_FormUVY" , crystalSize / Mathf.Max( .0001f , size * .03f * 1.5f ) );
        }

        int groups = Mathf.CeilToInt( highWater / 64f );
        for ( int i = 0; i < steps; i++ ) cs.Dispatch( stepKernel , groups , 1 , 1 );
    }

    // the curves sampled into the GPU's path buffer ( start to end, whichever way round they were made ) : when asked
    // ( pathsBakedAt reset ), and now and then while watching, so moving them in the editor shows
    void BakePathsIfDue()
    {
        bool watching = !Application.isPlaying || watchPathsInPlay || pathsWaiting;
        if ( pathsBakedAt == double.MinValue || ( watching && simTime - pathsBakedAt > 1 ) ) BakePaths();
    }

    bool pathsWaiting; // a curve wasn't ready last bake

    void BakePaths()
    {
        pathsBakedAt = simTime;
        pathsWaiting = false;
        if ( centralCrystal == null ) return;

        int paths = crystalPoints.Length + 1; // the points', then the meta curve
        if ( pathPoints == null || pathPoints.Length != paths * PathSamples ) pathPoints = new Vector3[paths * PathSamples];
        if ( pathLengths.Length != paths ) pathLengths = new float[paths];

        for ( int p = 0; p < paths; p++ ) {
            int path = p == paths - 1 ? -1 : p;
            var curve = PathCurve( path );
            bool usable = curve != null && curve.totalCurveLength > 0 && curve.bakedPoints != null && curve.bakedPoints.Length > 1;
            if ( curve != null && !usable ) pathsWaiting = true; // ( a curve not baked yet : try again in a bit )

            pathLengths[p] = usable ? curve.totalCurveLength : 1;

            for ( int i = 0; i < PathSamples; i++ ) {
                pathPoints[p * PathSamples + i] = usable ? PathPoint( path , (float)i / ( PathSamples - 1 ) ) : centralCrystal.position;
            }
        }

        if ( pathBuffer == null || pathBuffer.count != pathPoints.Length ) {
            pathBuffer?.Release();
            pathBuffer = new ComputeBuffer( pathPoints.Length , 3 * sizeof(float) );
        }

        if ( pathLengthBuffer == null || pathLengthBuffer.count != paths ) {
            pathLengthBuffer?.Release();
            pathLengthBuffer = new ComputeBuffer( paths , sizeof(float) );
        }

        pathBuffer.SetData( pathPoints );
        pathLengthBuffer.SetData( pathLengths );
    }

    // a path's length as last sampled ( no asking the curve every time )
    float CachedPathLength( int path )
    {
        int p = GpuPath( path );
        return p < pathLengths.Length ? pathLengths[p] : PathLength( path );
    }

    Mesh DrawMesh
    {
        get
        {
            if ( crystalMesh != null ) return crystalMesh;

            if ( defaultMesh == null ) {
                var trail = FindObjectOfType<ShardTrail>( true );
                defaultMesh = trail != null ? trail.shardMesh : null;
            }

            return defaultMesh;
        }
    }

    // the NewTruth crown's own material ( Islands/Ether/CollectionCrown ) : it reads each one from _FormBuffer, laid out
    // like its sim's particles, which _Particles is when _FormPacking's on
    bool UsesFormBuffer => crystalMaterial != null && crystalMaterial.shader != null && crystalMaterial.shader.name.Contains( "CollectionCrown" );

    Material FormMaterial
    {
        get
        {
            if ( formMaterial == null || formMaterial.shader != crystalMaterial.shader ) {
                formMaterial = new Material( crystalMaterial ) { hideFlags = HideFlags.DontSave };
            }

            return formMaterial;
        }
    }

    // ours ( reads _Particles ), unless a material of your own is set
    Material DrawMaterial
    {
        get
        {
            if ( UsesFormBuffer ) return FormMaterial;
            if ( crystalMaterial != null ) return crystalMaterial;

            // the one in Resources/Shaders/CrystalDropShaders ( shared : edit it and every CrystalDrop follows ), or a plain one
            if ( defaultMaterial == null ) defaultMaterial = Resources.Load<Material>( "Shaders/CrystalDropShaders/CrystalDropCrystal" );

            if ( defaultMaterial == null ) {
                var shader = Shader.Find( "Custom/CrystalDropCrystal" );
                if ( shader != null ) defaultMaterial = new Material( shader ) { hideFlags = HideFlags.DontSave };
            }

            return defaultMaterial;
        }
    }

    // drawn right before each camera renders, all in one go, straight from the GPU's buffer
    void Draw( Camera cam )
    {
        if ( this == null || !isActiveAndEnabled || centralCrystal == null ) { // ( mid regenerate : it was just destroyed )
            return;
        }

        DrawCompletedRings( cam );

        var mesh = DrawMesh;
        var mat = DrawMaterial;

        if ( highWater == 0 || particleBuffer == null || mesh == null || mat == null ) {
            return;
        }

        if ( UsesFormBuffer ) {
            // its fill uniforms : every one collected, still the active row ( drawn bright )
            mat.SetBuffer( "_FormBuffer" , particleBuffer );
            mat.SetFloat( "_CrystalPercentage" , ( highWater + .5f ) / ( highWater + 1 ) );
            mat.SetInt( "_CrystalsForComplete" , highWater + 1 );
            mat.SetInt( "_MaxRows" , 1 );
            if ( IsRoot && portal != null ) mat.SetInt( "_IslandID" , IslandID );
        } else {
            // ( on the draw, not the material : it may be shared by every CrystalDrop, each with its own buffer )
            drawMpb ??= new MaterialPropertyBlock();
            drawMpb.SetBuffer( "_Particles" , particleBuffer );
            drawMpb.SetFloat( "_HueStart" , LookHueStart );
            drawMpb.SetFloat( "_HueSize" , LookHueSize );

            var lk = Look;
            if ( lk != null ) {
                SetCrystalShaderSettings( drawMpb , lk.ringCrystals ); // ( their own, hue start too )
                drawMpb.SetFloat( "_OutAxis" , (int)lk.ringCrystalOutAxis );
                SetColorMap( drawMpb , lk );
            }
        }

        argsBuffer ??= new ComputeBuffer( 1 , 5 * sizeof(uint) , ComputeBufferType.IndirectArguments );
        args[0] = mesh.GetIndexCount( 0 );
        args[1] = (uint)highWater;
        args[2] = mesh.GetIndexStart( 0 );
        args[3] = mesh.GetBaseVertex( 0 );
        args[4] = 0;
        argsBuffer.SetData( args );

        var bounds = new Bounds( centralCrystal.position , Vector3.one * ( RingRadius * 4 + 10000 ) );
        Graphics.DrawMeshInstancedIndirect( mesh , 0 , mat , bounds , argsBuffer , 0 , UsesFormBuffer ? null : drawMpb ,
            UnityEngine.Rendering.ShadowCastingMode.On , true , gameObject.layer , cam );
    }

    void ReleaseSimBuffers()
    {
        stateBuffer?.Release();
        stateBuffer = null;
        physBuffer?.Release();
        physBuffer = null;
        particleBuffer?.Release();
        particleBuffer = null;
    }

    void ReleaseGpu()
    {
        ReleaseSimBuffers();
        pathBuffer?.Release();
        pathBuffer = null;
        pathLengthBuffer?.Release();
        pathLengthBuffer = null;
        argsBuffer?.Release();
        argsBuffer = null;
        weightBuffer?.Release();
        weightBuffer = null;
    }

    /*
        A clear bright white ring round the central crystal for every full ring done, each one a bit further out.
        One quad facing the way the ring does, Custom/CrystalDropRings draws them all
    */

    Material ringsMaterial;
    Mesh     quadMesh;
    MaterialPropertyBlock ringsMpb;

    void DrawCompletedRings( Camera cam )
    {
        if ( fullRings <= 0 || centralCrystal == null ) return;

        // the one in Resources/Shaders/CrystalDropShaders ( shared : its ring sizes come per draw ), or a plain one
        if ( ringsMaterial == null ) ringsMaterial = Resources.Load<Material>( "Shaders/CrystalDropShaders/CrystalDropRings" );

        if ( ringsMaterial == null ) {
            var shader = Shader.Find( "Custom/CrystalDropRings" );
            if ( shader == null ) return;
            ringsMaterial = new Material( shader ) { hideFlags = HideFlags.DontSave };
        }

        if ( quadMesh == null ) quadMesh = Resources.GetBuiltinResource<Mesh>( "Quad.fbx" );

        float outer = completedRingRadius + ( fullRings - 1 ) * completedRingSpacing + completedRingWidth * 2;

        ringsMpb ??= new MaterialPropertyBlock();
        ringsMpb.SetFloat( "_RingCount" , fullRings );
        ringsMpb.SetFloat( "_QuadRadius" , outer );
        ringsMpb.SetFloat( "_Inner" , completedRingRadius );
        ringsMpb.SetFloat( "_Spacing" , completedRingSpacing );
        ringsMpb.SetFloat( "_Width" , completedRingWidth );
        ringsMpb.SetFloat( "_Brightness" , completedRingBrightness );
        ringsMpb.SetFloat( "_HueStart" , LookHueStart );
        ringsMpb.SetFloat( "_HueSize" , LookHueSize );
        if ( Look != null ) {
            ringsMpb.SetColor( "_Color" , Look.ringsTint );
            SetColorMap( ringsMpb , Look );
        }

        var m = Matrix4x4.TRS( centralCrystal.position , centralCrystal.rotation , Vector3.one * outer * 2 );
        Graphics.DrawMesh( quadMesh , m , ringsMaterial , gameObject.layer , cam , 0 , ringsMpb , false , false );
    }

    // the ring, the points, where it goes
    void OnDrawGizmosSelected()
    {
        if ( centralCrystal == null ) return;

        Gizmos.color = Color.cyan;
        Vector3 last = SlotPosition( 0 );
        for ( int i = 1; i <= 64; i++ ) {
            float a = i / 64f * Mathf.PI * 2;
            Vector3 p = centralCrystal.position + ( Mathf.Cos( a ) * AxisA + Mathf.Sin( a ) * AxisB ) * RingRadius;
            Gizmos.DrawLine( last , p );
            last = p;
        }

        Gizmos.color = new Color( 1 , 1 , 1 , .3f );
        Gizmos.DrawWireSphere( centralCrystal.position , triggerDistance );

        Gizmos.color = Color.yellow;
        foreach (var p in crystalPoints) {
            if ( p != null && focusPoint != null ) Gizmos.DrawLine( p.transform.position , focusPoint.position );
        }

        if ( dropParent != null && dropParent.centralCrystal != null ) {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine( centralCrystal.position , dropParent.centralCrystal.position );
        }
    }

    [EasyButtons.Button( "Place Points Round Ring" )]
    public void PlacePointsRoundRing()
    {
        if ( centralCrystal == null ) return;

        // evenly round from the first point ( it stays where it is, on the ring ), the way the fill goes
        Vector3 a = FillA , b = FillB;

        for ( int k = 0; k < crystalPoints.Length; k++ ) {
            var p = crystalPoints[k];
            if ( p == null ) continue;

#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject( p.transform , "Place Points Round Ring" );
#endif
            float angle = (float)k / crystalPoints.Length * Mathf.PI * 2;
            p.transform.position = centralCrystal.position + ( Mathf.Cos( angle ) * a + Mathf.Sin( angle ) * b ) * RingRadius;
        }

        FitArmLines();
    }


    /*
        The logo : each crystal in its mesh lights on its own. Set Up Logo works out which triangles make up each crystal
        ( the ones touching ), and bakes that into a copy of the mesh ( uv6 : x = which crystal, y = 1 for the middle ones,
        the first submesh ). Here each crystal follows the point it's nearest, and the middle ones ( the first submesh ) are always lit
    */

    const int MaxPieces = 16; // ( the shader's _PieceLit size )

    readonly float[] pieceLit    = new float[MaxPieces];
    readonly float[] pieceTarget = new float[MaxPieces];
    [System.NonSerialized] int[] pieceToPoint; // -1 = a middle one ( not kept over a script reload : read again )
    MaterialPropertyBlock logoMpb;

    MeshRenderer Logo => logo != null ? logo : centralCrystal != null ? centralCrystal.GetComponent<MeshRenderer>() : null;

    // which crystal is which, and which point each one goes with ( null : the mesh hasn't been set up )
    bool ReadLogoPieces()
    {
        pieceToPoint = null;

        var renderer = Logo;
        var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;
        var mesh = filter != null ? filter.sharedMesh : null;

        if ( mesh == null || !mesh.isReadable ) return false;

        var ids = new List<Vector4>();
        mesh.GetUVs( 6 , ids );
        if ( ids.Count == 0 ) return false;

        var verts = mesh.vertices;
        var sum = new Vector3[MaxPieces];
        var n = new int[MaxPieces];
        var middle = new bool[MaxPieces];

        for ( int i = 0; i < verts.Length; i++ ) {
            int id = Mathf.Clamp( Mathf.RoundToInt( ids[i].x ) , 0 , MaxPieces - 1 );
            sum[id] += verts[i];
            n[id]++;
            middle[id] |= ids[i].y > .5f;
        }

        pieceToPoint = new int[MaxPieces];

        for ( int id = 0; id < MaxPieces; id++ ) {
            pieceToPoint[id] = -1;
            if ( n[id] == 0 || middle[id] ) continue;

            Vector3 at = renderer.transform.TransformPoint( sum[id] / n[id] );
            float best = float.MaxValue;

            for ( int k = 0; k < crystalPoints.Length; k++ ) {
                if ( crystalPoints[k] == null ) continue;

                float d = ( crystalPoints[k].transform.position - at ).sqrMagnitude;
                if ( d < best ) {
                    best = d;
                    pieceToPoint[id] = k;
                }
            }
        }

        return true;
    }

    void SetLogoTargets( long lit , int points , bool instant )
    {
        if ( ( pieceToPoint == null || pieceToPoint.Length != MaxPieces ) && !ReadLogoPieces() ) return;

        for ( int id = 0; id < MaxPieces; id++ ) {
            // the middle ones ( the first submesh ) always lit, the rest with their point
            int k = pieceToPoint[id];
            pieceTarget[id] = k < 0 ? 1 : ( k < 63 && ( lit & ( 1L << k ) ) != 0 ? 1 : 0 );
            if ( instant ) pieceLit[id] = pieceTarget[id];
        }

        PushLogo();
    }

    void FadeLogo( float dt )
    {
        if ( pieceToPoint == null || pieceToPoint.Length != MaxPieces ) return;

        bool changed = false;

        for ( int id = 0; id < MaxPieces; id++ ) {
            float v = Mathf.MoveTowards( pieceLit[id] , pieceTarget[id] , dt / Mathf.Max( .01f , logoLitTime ) );
            changed |= v != pieceLit[id];
            pieceLit[id] = v;
        }

        if ( changed ) PushLogo();
    }

    // ( keeps whatever else is in its property block )
    void PushLogo()
    {
        var renderer = Logo;
        if ( renderer == null ) return;

        logoMpb ??= new MaterialPropertyBlock();
        renderer.GetPropertyBlock( logoMpb );
        logoMpb.SetFloatArray( "_PieceLit" , pieceLit );
        renderer.SetPropertyBlock( logoMpb );
    }

#if UNITY_EDITOR
    // bakes which crystal is which into a copy of the logo's mesh, and puts it on a copy of its material using
    // Custom/CrystalDropLogo ( both saved next to the originals, which are left alone )
    [EasyButtons.Button( "Set Up Logo" )]
    public void SetUpLogo()
    {
        var renderer = Logo;
        var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;

        if ( filter == null || filter.sharedMesh == null ) {
            Debug.LogWarning( "[CrystalDrop] No logo mesh to set up ( Logo, or the central crystal's MeshFilter )" , this );
            return;
        }

        var source = filter.sharedMesh;

        if ( !source.isReadable ) {
            Debug.LogWarning( "[CrystalDrop] " + source.name + " isn't readable ( turn on Read/Write )" , this );
            return;
        }

        var mesh = Instantiate( source );
        mesh.name = source.name.Replace( "_IDs" , "" ) + "_IDs";

        // every triangle joined to the ones it shares a corner with ( by position : its corners aren't shared ) = one crystal
        var verts = mesh.vertices;
        var tris = new List<int>();
        var triSubmesh = new List<int>();

        for ( int s = 0; s < mesh.subMeshCount; s++ ) {
            var t = mesh.GetTriangles( s );
            tris.AddRange( t );
            for ( int i = 0; i < t.Length / 3; i++ ) triSubmesh.Add( s );
        }

        int triCount = tris.Count / 3;
        var parent = new int[triCount];
        for ( int i = 0; i < triCount; i++ ) parent[i] = i;

        int Find( int x )
        {
            while ( parent[x] != x ) x = parent[x] = parent[parent[x]];
            return x;
        }

        var firstAt = new Dictionary<Vector3Int , int>();

        for ( int i = 0; i < tris.Count; i++ ) {
            Vector3 p = verts[tris[i]] * 10000;
            var key = new Vector3Int( Mathf.RoundToInt( p.x ) , Mathf.RoundToInt( p.y ) , Mathf.RoundToInt( p.z ) );

            if ( firstAt.TryGetValue( key , out int other ) ) parent[Find( i / 3 )] = Find( other );
            else firstAt[key] = i / 3;
        }

        // number them, the first submesh's ( the middle ) first
        var idOf = new Dictionary<int , int>();
        var uv6 = new Vector4[verts.Length];

        for ( int t = 0; t < triCount; t++ ) {
            int root = Find( t );
            if ( !idOf.TryGetValue( root , out int id ) ) idOf[root] = id = idOf.Count;

            for ( int c = 0; c < 3; c++ ) uv6[tris[t * 3 + c]] = new Vector4( Mathf.Min( id , MaxPieces - 1 ) , triSubmesh[t] == 0 ? 1 : 0 , 0 , 0 );
        }

        if ( idOf.Count > MaxPieces ) {
            Debug.LogWarning( "[CrystalDrop] " + idOf.Count + " crystals in the logo : only the first " + MaxPieces + " light on their own" , this );
        }

        mesh.SetUVs( 6 , new List<Vector4>( uv6 ) );

        string folder = System.IO.Path.GetDirectoryName( UnityEditor.AssetDatabase.GetAssetPath( source ) );
        if ( string.IsNullOrEmpty( folder ) ) folder = "Assets";

        string meshPath = folder + "/" + mesh.name + ".asset";
        UnityEditor.AssetDatabase.DeleteAsset( meshPath );
        UnityEditor.AssetDatabase.CreateAsset( mesh , meshPath );

        UnityEditor.Undo.RecordObject( filter , "Set Up Logo" );
        filter.sharedMesh = mesh;

        // its materials onto the logo shader ( the same settings carry over )
        var shader = Shader.Find( "Custom/CrystalDropLogo" );
        var mats = renderer.sharedMaterials;

        for ( int i = 0; i < mats.Length; i++ ) {
            if ( mats[i] == null || mats[i].shader == shader ) continue;

            string matPath = System.IO.Path.GetDirectoryName( UnityEditor.AssetDatabase.GetAssetPath( mats[i] ) ) + "/" + mats[i].name + "_Logo.mat";
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>( matPath );

            if ( mat == null ) {
                mat = new Material( mats[i] ) { shader = shader };
                UnityEditor.AssetDatabase.CreateAsset( mat , matPath );
            }

            mats[i] = mat;
        }

        UnityEditor.Undo.RecordObject( renderer , "Set Up Logo" );
        renderer.sharedMaterials = mats;

        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log( "[CrystalDrop] Logo set up : " + idOf.Count + " crystals, saved " + meshPath , this );

        pieceToPoint = null;
        pointsLit = -1;
        UpdatePoints( true );
    }
#endif
}
