using UnityEngine;

/*
    How a crystal drop looks : its colours ( where on the colour map, or a colour map of its own ), its shaders' settings
    and its materials. A CrystalDrop keeps its own copy ( its Look section : tune it there ), a CrystalDropLook keeps one
    to share ( the CrystalDrop's Save To Preset / Revert To Preset move it between them )
*/
[System.Serializable]
public class CrystalDropLookSettings : ISerializationCallbackReceiver
{
    [Header( "Colour" )]
    [Tooltip( "Where on the colour map its colours start ( 0 bright ... 1 dark ) : the logo, the completed rings ( the pieces " +
              "below have their own )" )]
    public float hueStart = 0;
    [Tooltip( "The central crystal's cut crystals ( its arms + cover )" )]
    public float crystalHueStart = float.NaN; // ( set from Hue Start when it loads )
    [Tooltip( "The points : their crystals + spheres" )]
    public float pointHueStart = float.NaN; // ( set from Hue Start when it loads )
    [Tooltip( "The lines : the arm lines, the point curves + the meta curve" )]
    public float lineHueStart = float.NaN; // ( set from Hue Start when it loads )
    [Tooltip( "How much of the colour map its colours spread over ( every piece )" )]
    public float hueSize  = 1;
    [Tooltip( "A colour map of its own ( bright on the left, dark on the right, set to Clamp ) for every piece. Empty = the scene's" )]
    public Texture colorMap;

    [Header( "Central Crystal Shader ( its cut crystals, the point crystals + spheres )" )]
    public float noiseSpeed                 = 10;
    public float noiseSize                  = 13;
    [Range( 1 , 6 )] public float octaves   = 1;
    public float saturation                 = 1;
    public float lightness                  = 1;
    public float contrast                   = 0;
    public float colorMultiplier            = 1;
    public float centerOrbFalloff           = 1.49f;
    public float centerOrbFalloffSharpness  = .2f;
    public float centerOrbImportance        = .3f;
    public float deltaStepSize              = .03f;
    [Tooltip( "Steps marched into it ( more = deeper, slower )" )]
    public int   numSteps                   = 3;
    public float noiseImportance            = 1.03f;
    public float noiseSharpness             = 1;
    public float noiseSubtractor            = .2f;
    public float indexOfRefraction          = .8f;
    [Tooltip( "How far apart the red, green + blue rays bend" )]
    public float colorSplit                 = .05f;
    [Range( 0 , 1 ), Tooltip( "Not lit yet ( their point's not been reached ) : grey, and this bright ( x Lightness )" )]
    public float unlitBrightness            = .35f;
    [Tooltip( "Not lit yet : their Color Multiplier instead ( lower = darker )" )]
    public float offColorMultiplier         = float.NaN; // ( set from Color Multiplier when it loads )
    [Tooltip( "The point crystals + spheres ( lit ) : their Color Multiplier instead of the central crystal's" )]
    public float pointColorMultiplier       = float.NaN; // ( set from Color Multiplier when it loads )

    [Header( "Ring Crystal Shader ( the crystals collected round the ring )" )]
    public CrystalShaderValues ringCrystals = new();

    // the central crystal's, as a set ( like the ring's )
    public CrystalShaderValues CentralCrystal => new() {
        hueStart = crystalHueStart , noiseSpeed = noiseSpeed , noiseSize = noiseSize , octaves = octaves , saturation = saturation ,
        lightness = lightness , contrast = contrast , colorMultiplier = colorMultiplier , centerOrbFalloff = centerOrbFalloff ,
        centerOrbFalloffSharpness = centerOrbFalloffSharpness , centerOrbImportance = centerOrbImportance , deltaStepSize = deltaStepSize ,
        numSteps = numSteps , noiseImportance = noiseImportance , noiseSharpness = noiseSharpness , noiseSubtractor = noiseSubtractor ,
        indexOfRefraction = indexOfRefraction , colorSplit = colorSplit ,
    };

    [Header( "Completed Rings : Their Shader" )]
    public Color   ringsTint = Color.white;

    [Header( "Lines : Their Shader" )]
    public float   lineNoiseSize   = 11;
    [Tooltip( "1 solid across, 0 bright only down its middle" )]
    public float   lineSolidAmount = 0;
    public float   lineIntensity   = 300;
    [Tooltip( "How much it washes toward white" )]
    public float   lineWhiteness   = .05f;
    [Tooltip( "On for quads ( the arm lines ), off for line renderers" )]
    public bool    lineAcrossIsX   = true;

    [Header( "Curves : Their Shader" )]
    [Tooltip( "Empty = the material's own" )]
    public Texture curveTexture;
    public Vector2 curveRepeatSize   = new( 10 , 0 );
    public Vector4 curveFlowSpeed    = new( 5 , 1 , 1 , 1 );
    public Color   curveColor        = new( 1 , .12f , 0 , 1 );
    [Tooltip( "Which way it flows along" )]
    public int     curveWhichDirection = 1;

    [Header( "Logo : Its Shader" )]
    public float   logoUnlitBrightness = .15f;
    public float   logoUnlitSaturation = .1f;

    [Header( "The Ring's Crystals" )]
    [Tooltip( "Custom/CrystalDropCrystal, or the NewTruth crown's CollectionCrown" )]
    public Material ringCrystalMaterial;
    public Mesh     ringCrystalMesh;
    [Tooltip( "Axis As Outwards : which way of the mesh points out from the ring ( and along the way it flies )" )]
    public OutAxis  ringCrystalOutAxis = OutAxis.Y;
    [Tooltip( "Custom/CrystalDropRings : the white ring round the crystal for each full ring done" )]
    public Material completedRingsMaterial;

    [Header( "Its Pieces" )]
    [Tooltip( "The cut crystals : the central crystal's arms + cover, the crystal at each point" )]
    public Material cutCrystalMaterial;
    public Material pointSphereMaterial;
    public Material armLineMaterial;
    [Tooltip( "The point curves ( drawn by their CurveOptimizedRenderers )" )]
    public Material pointCurveMaterial;
    public Material metaCurveMaterial;
    [Tooltip( "The logo ( Custom/CrystalDropLogo after Set Up Logo ), every slot of it" )]
    public Material logoMaterial;

    // saved before the pieces had their own hue starts + the ring crystals their own shader ( those come in not set,
    // NaN ) : each starts as it was, the old hue start + crystal shader
    public void OnBeforeSerialize() { }

    public void OnAfterDeserialize()
    {
        if ( float.IsNaN( crystalHueStart ) ) crystalHueStart = hueStart;
        if ( float.IsNaN( pointHueStart ) ) pointHueStart = hueStart;
        if ( float.IsNaN( lineHueStart ) ) lineHueStart = hueStart;
        if ( float.IsNaN( offColorMultiplier ) ) offColorMultiplier = colorMultiplier;
        if ( float.IsNaN( pointColorMultiplier ) ) pointColorMultiplier = colorMultiplier;

        if ( ringCrystals == null || float.IsNaN( ringCrystals.hueStart ) ) {
            ringCrystals = CentralCrystal;
            ringCrystals.hueStart = hueStart;
        }
    }

    public CrystalDropLookSettings Clone() => JsonUtility.FromJson<CrystalDropLookSettings>( JsonUtility.ToJson( this ) );
}


// a mesh's axis ( Custom/CrystalDropCrystal's _OutAxis : the same numbers )
public enum OutAxis { Y = 0 , X = 1 , Z = 2 , MinusX = 3 , MinusY = 4 , MinusZ = 5 }

// one crystal shader's values ( CrystalDropCut / CrystalDropCrystal, the ShardShader's )
[System.Serializable]
public class CrystalShaderValues
{
    [Tooltip( "Where on the colour map its colours start" )]
    public float hueStart                   = float.NaN; // ( the ring's : set from the look's Hue Start when it loads )
    public float noiseSpeed                 = 10;
    public float noiseSize                  = 13;
    [Range( 1 , 6 )] public float octaves   = 1;
    public float saturation                 = 1;
    public float lightness                  = 1;
    public float contrast                   = 0;
    public float colorMultiplier            = 1;
    public float centerOrbFalloff           = 1.49f;
    public float centerOrbFalloffSharpness  = .2f;
    public float centerOrbImportance        = .3f;
    public float deltaStepSize              = .03f;
    [Tooltip( "Steps marched into it ( more = deeper, slower )" )]
    public int   numSteps                   = 3;
    public float noiseImportance            = 1.03f;
    public float noiseSharpness             = 1;
    public float noiseSubtractor            = .2f;
    public float indexOfRefraction          = .8f;
    [Tooltip( "How far apart the red, green + blue rays bend" )]
    public float colorSplit                 = .05f;
}
