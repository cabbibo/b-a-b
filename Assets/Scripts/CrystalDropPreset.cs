using UnityEngine;

/*
    A CrystalDrop preset : everything about how it plays ( sizes, timing, camera, effects ... : its materials are its Look's ) to drop on any
    CrystalDrop ( its Preset slot ). Its scene references ( points, curves, parent, portal ) and saved state stay its own.
    Generated from CrystalDrop's own settings ( same names, defaults + tooltips ) : add a setting there, add it here too.
    How it builds is a CrystalDropGeneratorPreset ( the CrystalDrop's Generator Preset slot ).
*/
[CreateAssetMenu( menuName = "Wren/Crystal Drop Preset" , fileName = "New Crystal Drop Preset" )]
public class CrystalDropPreset : ComponentPreset<CrystalDrop>
{
    [Section( "Crystal Drop" )]
    public float ringRadius = 6;
    [Min( 1 )] public int crystalsToFill = 50;

    [Tooltip( "Off : once it's unlocked, every drop goes straight up to the Drop Parent. On : it fills the ring again each time, " +
              "and only sends them all up once it's full ( the first fill unlocks it either way )" )]
    public bool  quantizeGiving = false;

    [Section( "Dropping" )]
    public float triggerDistance = 20; // how close to the central crystal the bird has to get
    public float armDistance     = 3;  // and how much further than that away to drop again

    [Section( "Crystals" )]
    [Tooltip( "Everything faster ( 2 ) or slower ( .5 ) : the fill, the curves animating, travelling, the waits, the camera" )]
    public float overallSpeed     = 1;
    public float crystalSize      = .5f;
    [Tooltip( "Meters each crystal can sit in or out from the ring's radius" )]
    public float ringRandomness   = 1;
    [Range( 0 , 1 ), Tooltip( "How much each crystal's size can differ ( .3 = 70% - 130% )" )]
    public float scaleRandomness  = .3f;
    public AnimationCurve randomnessWeight = AnimationCurve.Linear( 0 , 1 , 1 , 1 );
    [Range( -1 , 1 )] public float randomnessCenterOffset = 0;
    [Tooltip( "Seconds for a drop to fill in round the ring, from the first to the last" )]
    public float fillTime         = 5;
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
    [Tooltip( "Played when a point lights ( empty = God's small success sound )" )]
    public AudioClip       litSound;
    public float           litVolume         = 1;
    public float           litPitchStep      = .08f; // each point round a little higher
    [Tooltip( "God's particle system that bursts at a point when it lights" )]
    public GodParticleType litParticles      = GodParticleType.SmallSuccess;
    public int             litParticleAmount = 50;

    [Section( "Logo" )]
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
    [Tooltip( "The camera looks from whichever side of the ring the Focus Point is on : this flips it to the other side" )]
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
}
