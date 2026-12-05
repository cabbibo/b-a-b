using UnityEngine;

/*
    How a CrystalDrop builds itself ( when it has a Generator Preset ) : its central crystal, points, curves, meta curve.
    A CrystalDrop keeps its own copy ( its Generator section : tune it there ), a CrystalDropGeneratorPreset keeps one to
    share ( the CrystalDrop's Save To Preset / Revert To Preset move it between them ). Its materials + colours are the
    CrystalDrop's Look's, its seed + central crystal override the CrystalDrop's own.
*/
[System.Serializable]
public class CrystalDropGeneratorSettings
{
    [Header( "Central Crystal" )]
    [Tooltip( "One crystal pointing out from the middle toward each point" )]
    public float     centralRadialHeight    = 3;
    public float     centralRadialRadius    = .8f;
    [Range( 0 , 1 ), Tooltip( "How much each arm's length can differ ( .3 = 70% - 130% of Central Radial Height )" )]
    public float     centralArmLengthVariance = .3f;
    [Tooltip( "The cover over the middle, where the arms meet : a prism with a corner along each arm, this far out ..." )]
    public float     centerCoverRadius      = 1.6f;
    [Tooltip( "... rising to a point in the middle of the front and the back, this far past the prism ..." )]
    public float     centerCoverHeight      = 1;
    [Tooltip( "... the prism this thick each side of the middle ( 0 = just the two points, back to back )" )]
    public float     centerCoverDepth       = .3f;
    [Range( 0 , 1 ), Tooltip( "Makes the cover a bit less perfect : each corner its own distance out + thickness, the front + back points their own height, a little off centre" )]
    public float     centerCoverRandomness  = 0;
    public float     centralCrystalCutAngle = .6f;

    [Header( "Points" )]
    [Min( 1 )] public int pointCount = 7;
    [Range( 0 , 1 ), Tooltip( "How far each point can wander from even spacing round the ring ( 1 = half way to its neighbours )" )]
    public float pointAngleRandomness  = .3f;
    [Tooltip( "Meters each point can sit in or out from the ring" )]
    public float pointRadiusRandomness = 0;
    public float pointSphereSize       = .4f;
    public bool  pointCrystals         = true;
    public float pointCrystalHeight    = 1.2f;
    public float pointCrystalRadius    = .5f;
    [Tooltip( "A line from the middle, down the middle of each crystal arm, out to its point : lights with the point" )]
    public bool     armLines       = true;
    public float    armLineWidth   = .06f;


    [Header( "Point Curves ( to the Focus Point )" )]
    [Tooltip( "A curve prefab ( a MagicCurve Curve, ideally with CurvesOnCurve + CurveMaterialController )" )]
    public GameObject curvePrefab;
    public float curveSpread       = 3;
    public float curveTwist        = 0;
    public float curveNoise        = 1;
    public float curveNoiseSize    = 2;
    public float curveWidth        = 1;
    [Tooltip( "Its width along the way ( 0 - 1 ) : 0 at both ends pinches it down to exactly the point and the focus point" )]
    public AnimationCurve curveWidthShape = CrystalDropGeneratorSettings.EndsAtZero();
    public float curveForwardStart = 4; // out from the point ( it faces out from the ring )
    public float curveForwardEnd   = 0;
    public float    curveRadius = 1;

    [Header( "Meta Curve ( to the Drop Parent )" )]
    [Tooltip( "Empty = the point curve prefab" )]
    public GameObject metaCurvePrefab;
    [Min( 2 ), Tooltip( "Control points along the meta curve ( more = the noise can wiggle more )" )]
    public int   metaPointsPerCurve = 12;
    [Tooltip( "How far out it bows / wiggles along the way ( 0 at both ends keeps it on the focus point and the parent )" )]
    public AnimationCurve metaSpreadShape = new( new Keyframe( 0 , 0 ) , new Keyframe( .5f , 1 ) , new Keyframe( 1 , 0 ) );
    public float metaSpread       = 0;
    public float metaNoise        = 3;
    public float metaNoiseSize    = 1;
    public float metaWidth        = 2;
    [Tooltip( "Its width along the way ( 0 - 1 ). The tubes' size + how far they spread follow it, so 0 at both ends pinches it " +
              "down to exactly the focus point and the parent" )]
    public AnimationCurve metaWidthShape = AnimationCurve.Constant( 0 , 1 , 1 ); // ( the ends are Meta End Taper's, in meters )
    [Tooltip( "Meters at each end it pinches down to nothing over, however long it is ( 0 = just the width shape )" )]
    public float metaEndTaper = 6;
    [Range( 0 , .95f ), Tooltip( "Bunches its control points up toward the ends, so a long one is still small + precise where it starts and ends" )]
    public float metaEndResolutionWeight = .8f;
    public float metaForwardStart = 0;
    public float metaForwardEnd   = 0;
    public float    metaCurveRadius = 1;

    [Header( "Rendering" )]
    [Tooltip( "Draw the curves with CurveOptimizedRenderers ( LODs near / far ) instead of their own meshes" )]
    public bool optimizedRenderer = true;

    // 0 at the start, up to full quickly, full most of the way, back to 0 at the end
    public static AnimationCurve EndsAtZero() => new( new Keyframe( 0 , 0 ) , new Keyframe( .15f , 1 ) , new Keyframe( .85f , 1 ) , new Keyframe( 1 , 0 ) );

    // its own copy ( curves and all )
    public CrystalDropGeneratorSettings Clone() => JsonUtility.FromJson<CrystalDropGeneratorSettings>( JsonUtility.ToJson( this ) );
}
