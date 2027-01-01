using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;
using Crest;
using FloatParameter = UnityEngine.Rendering.PostProcessing.FloatParameter;


[CreateAssetMenu( fileName = "PostParameters" , menuName = "PostParameters" , order = 1 )]
public class PostParameters : ScriptableObject
{
    public bool mainPost            = false;
    public bool bloom               = false;
    public bool colorGrading        = false;
    public bool vignette            = false;
    public bool lensDistortion      = false;
    public bool chromaticAberration = false;
    public bool fogEffect           = false;
    public bool depthOfField        = false;
    public bool glitchEffect        = false;
    public bool splatEffect         = false;
    public bool ambientOcclusion    = false;
    public bool spaterPost          = false;
    public bool astigma             = false;
    public bool sketchEffect        = false;
    public bool dithered            = false;
    public bool distanceFog         = false;
    public bool heatWaveEffect      = false;
    public bool lensFlareEffect     = false;
    public bool outlineEffect       = false;
    public bool whiteBalance        = false;
    public bool splitToning         = false;
    public bool lut                 = false;
    public bool halftone            = false;
    public bool memories            = false;
    public bool clouds              = false;
    public bool anamorphicFlare     = false;
    public bool opal                = false;
    public bool feedback            = false;


    // the order the sections are in ( dragged in the inspector ) , which is also the order the effects render in
    // ( ApplyEffectOrder ). The custom effects above TransparentMarker render before the transparent objects , then
    // above StackMarker before the stack , the ones below it after.
    // Empty = as declared , each in its own stage
    [HideInInspector]
    public List<string> sectionOrder = new();


    [Section( "Main Post" , nameof( mainPost ) , typeof( MainPost ) )]
    public float mainHue = 0;

    public float mainSaturation = 1;
    public float mainLightness  = 1;
    public float mainBlend      = 1;
    public float mainFade       = 1;

    public Texture2D biomeMap = null; //Texture2D.blackTexture;


    [Section( "Bloom" , nameof( bloom ) , typeof( Bloom ) )]
    public float bloomIntensity = 1;

    public float bloomThreshold     = 1;
    public float bloomDirtIntensity = 1;
    [Tooltip( "How far the glow spreads ( 1 small and tight , 10 wide and hazy )" )]
    [UnityEngine.Range( 1 , 10 )] public float bloomDiffusion = 7;


    [Section( "Color Grading" , nameof( colorGrading ) , typeof( ColorGrading ) )]
    public Color colorFilter = Color.white;

    public float   hueShift     = 0;
    public float   saturation   = 1;
    public float   brightness   = 1;
    public float   contrast     = 1;
    public float   postExposure = 0;
    public Vector4 lift         = new(1f , 1f , 1f , 0f);
    public Vector4 gamma        = new(1f , 1f , 1f , 0f);
    public Vector4 gain         = new(1f , 1f , 1f , 0f);


    [Section( "Vignette" , nameof( vignette ) , typeof( FrameVignette ) )]
    public float vignetteIntensity = 1;

    public float vignetteSmoothness = 1;
    public float vignetteRoundness  = 1;
    public Color vignetteColor      = Color.black;
    public bool  vignetteRounded    = false;

    [Tooltip( "Square fade in from the edges of the screen instead of the round falloff. Intensity = how far in" )]
    public bool vignetteMatchesFrame = false;


    [Section( "Lens Distortion" , nameof( lensDistortion ) , typeof( LensDistortion ) )]
    public float lensDistortionIntensity = 1;

    public float lensDistortionScale = 1;

    [Section( "Chromatic Aberration" , nameof( chromaticAberration ) , typeof( ChromaticAberration ) )]
    public float chromaticAberrationIntensity = 1;


    [Section( "Fog" , nameof( fogEffect ) , typeof( FogEffect ) )]
    public float fogIntensity = 1;

    public float fogHeightPower           = 1;
    public float fogHeightMultiplier      = 30;
    public float fogLightToDarkMultiplier = 2;

    public int   fogSteps       = 50;
    public float fogStepSize    = 10;
    public float maxFog         = 1;
    public Color fogNear        = Color.white;
    public Color fogFar         = Color.white;
    public Color fogDistant     = Color.white;
    public float fogOceanHeight = 1;

    public float fogDensityNear = 1;
    public float fogDensityFar  = 1;

    public float fogLightColorImportance = 1;

    [Tooltip( "How much the clouds ( the Clouds section ) shade the fog : light coming down through the gaps . 0 = not at all" )]
    [UnityEngine.Range( 0 , 1 )] public float fogCloudShadow = 0;

    [Section( "Depth Of Field" , nameof( depthOfField ) , typeof( DepthOfField ) )]
    public float depthOfFieldAperture = 1;

    public float depthOfFieldFocalLength   = 1;
    public float depthOfFieldFocusDistance = 10;
    public bool  focusOnWren               = true;

    // something else saying what's in focus ( a slide : what it's looking at ) : meters from the camera , 0 = nobody
    public static float focusDistanceOverride;

    // ( play stopped mid slide , no domain reload : not left on next time )
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void ResetFocusOverride() => focusDistanceOverride = 0;


    [Section( "Glitch" , nameof( glitchEffect ) , typeof( GlitchEffect ) )]
    public float glitchIntensity = 1;

    public float glitchBlend  = 1;
    public float glitchSize   = 1;
    public float glitchAmount = 1;
    public float glitchSpeed  = 1;
    public float glitchSplit  = 1;


    [Section( "Splat" , nameof( splatEffect ) )]
    public bool renderBackground = true;

    [Tooltip( "With Render Background off : draw the scene as just its outlines ( Outline Effect settings ) over the background colour" )]
    public bool renderBackgroundOutlineOnly = false;

    [Tooltip( "Drawn normally on top of the splats when Render Background is off / outline only ( the bird , crystals ... )" )]
    public LayerMask splatForegroundLayers = ( 1 << 10 ) | ( 1 << 21 ); // Wren , WrenDisintegrated

    public Color splatsBackgroundColor = Color.black;
    public float splatsBackgroundColorMultiplier = 1;

    public int   splatAmount = 1111;
    public float splatSize   = 1;

    public Texture2D splatTexture     = null;
    public int       splatTextureSize = 1;

    public Color splatDiscardColor         = Color.black;
    public float splatDiscardCutoff        = .1f;
    public float splatSpeed                = 1;
    public float splatMatchAmount          = 0;
    public float normalForce               = 0;
    public float curlForce                 = 0;
    public float curlSize                  = 0;
    public float normalOffset              = 0;
    public float splatCenterBias           = 2f;
    public float splatBorderMargin         = 0.02f;
    public float splatFadeMargin           = 0.08f;
    public float splatHueRandomness        = 0;
    public float splatSaturationRandomness = 0;
    public float splatLightnessRandomness  = 0;
    public float splatColorMultiplier      = 2;

    [Tooltip( "0 : the splats as they always were. More : each one's a horizontal + vertical blur , wider and softer" )]
    public int splatBlurPasses = 0;

    [Tooltip( "Softer splats : a round falloff across each one ( softness ) , times the alpha texture ( whole quad )" )]
    public bool splatAlphaMapped = false;

    [UnityEngine.Range( 0 , 1 )]
    public float     splatSoftness     = .5f;
    public Texture2D splatAlphaTexture = null;


    [Section( "Ambient Occlusion" , nameof( ambientOcclusion ) , typeof( AmbientOcclusion ) )]
    public float ambientOcclusionIntensity = 1;

    public Color ambientOcclusionColor = Color.black;


    [Section( "Spater Post" , nameof( spaterPost ) , typeof( SpaterPostSettings ) )]
    public float spaterPostFade = 1;

    public Texture2D spaterFrameTexture          = null; //Texture2D.blackTexture;
    public Texture2D spaterFrameNoiseTexture     = null; //Texture2D.blackTexture;
    public Color     spaterFrameColor            = Color.white;
    public float     spaterFrameNoiseScale       = 1;
    public float     spaterFrameNoiseChangeSpeed = 1;
    public float     spaterFrameNoiseWeight      = 1;
    public float     spaterOverallMultiplier     = 1;
    public float     spaterAudioPower            = 1;
    public float     spaterAudioBase             = 1;
    public float     spaterAudioDistort          = 1;
    public float     spaterAudioLookupSize       = 1;
    public float     spaterFrameNoiseRotation    = 1;


    [Section( "Astigma" , nameof( astigma ) , typeof( Astigma ) )]
    public float astigmaIntensity = 1;

    public float astigmaScale         = 1;
    public float astigmaCutoff        = 1;
    public float astimgaAngle         = 1;
    public float astigmaNumSamples    = 10;
    public float astigmaNumDirections = 6;

    public bool      astigmaUseTexture   = false;
    public Texture2D astigmaBokehTexture = null; //Texture2D.whiteTexture;
    public Color     astigmaColor        = Color.white;


    [Section( "Sketch" , nameof( sketchEffect ) , typeof( SketchEffect ) )]
    public float sketchIntensity = 1;

    public float     sketchScale                     = 1;
    public float     sketchChangeSpeed               = 1;
    public Texture2D sketchPaintMap                  = null; // Texture2D.blackTexture;
    public float     sketchNoiseSpeed                = 6;
    public float     sketchNoiseScale                = 4;
    public float     sketchNoiseSampleRotation       = .5f;
    public float     sketchNoiseSampleRotationSize   = .2f;
    public float     sketchNoiseSampleChromaticSplit = .002f;
    public float     sketchNoiseSampleOffset         = .00f;
    public float     sketchBorderSubtractor          = .95f;
    public float     sketchBorderMultiplier          = 20f;
    public float     sketchBorderNoiseAdder          = .6f;
    public Color     sketchBorderColor               = Color.white;

    [Section( "Dither" , nameof( dithered ) , typeof( QuickDither.Dithered ) )]
    public float ditherIntensity = 1;

    public int       ditherPixelScale     = 1;
    public Texture2D ditherPattern        = null; //Texture2D.whiteTexture;
    public Texture3D ditherPrimary        = null;
    public Texture3D ditherSecondary      = null;
    public float     ditherNoiseIntensity = 0;

    // OpalEffect : the picture as opal , traced into its ( blurred ) depth like the text
    [Section( "Opal" , nameof( opal ) , typeof( OpalEffect ) )]
    [UnityEngine.Range( 0 , 1 )] public float opalAmount = 1;
    [Tooltip( "0 Fire ( white ) , 1 Crystal ( clear , streaks + pinfire ) , 2 Black ( big harlequin patches )" )]
    [UnityEngine.Range( 0 , 2 )] public int opalVersion = 0;
    [Tooltip( "How far the depth's blurred ( screen heights )" )]
    [UnityEngine.Range( 0 , .2f )] public float opalDepthBlur = .02f;
    [Tooltip( "0 = blurred the same everywhere , 1 = only the bright parts blurred" )]
    [UnityEngine.Range( 0 , 1 )] public float opalBlurByBrightness = 1;
    [Tooltip( "How far away the sky's surface is ( metres )" )]
    public float opalSkyDistance = 300;
    [Tooltip( "The opal fades to black in the sky ( 0 = opal sky too )" )]
    [UnityEngine.Range( 0 , 1 )] public float opalFadeToBlackInSky = 0;
    [Tooltip( "Patches grow with distance , so far away isn't all noise ( 0 = the same size everywhere )" )]
    [UnityEngine.Range( 0 , 1 )] public float opalGrowWithDistance = .05f;
    [Tooltip( "Patches per metre" )]
    public float opalScale = 3;
    [Tooltip( "How far down it traces ( metres )" )]
    public float opalDepth = 1.5f;
    [UnityEngine.Range( 1 , 16 )] public int opalSteps = 3;
    [Tooltip( "Each step deeper is shifted this far ( patches ) , so the layers don't line up into one flat sheet" )]
    public Vector3 opalStepOffset = new Vector3( .37f , .61f , .23f );
    [Tooltip( "Each step deeper has patches this much bigger ( - smaller ) : layers you can tell apart" )]
    [UnityEngine.Range( -.5f , 1 )] public float opalStepGrow = .3f;
    [Tooltip( "0 = every pixel samples the middle of each step ( clean ) , 1 = noise per pixel ( smooths the steps , but its pattern shows with few steps )" )]
    [UnityEngine.Range( 0 , 1 )] public float opalStepNoise = 0;
    [Tooltip( "Soaks the deep flash up" )]
    [UnityEngine.Range( 0 , 20 )] public float opalMilk = .6f;
    [Tooltip( "Flash brightness" )]
    [UnityEngine.Range( 0 , 8 )] public float opalFire = 4;
    [Tooltip( "Narrower angle each patch flashes at" )]
    [UnityEngine.Range( 1 , 64 )] public float opalSharpness = 5;
    [Tooltip( "How much the colour shifts with angle" )]
    [UnityEngine.Range( 0 , 6 )] public float opalSpacing = 2;
    [Tooltip( "0 = sharp edged patches , 1 = round soft blobs" )]
    [UnityEngine.Range( 0 , 1 )] public float opalRoundness = .7f;
    [Tooltip( "Contrast : darker stone , brighter flash" )]
    [UnityEngine.Range( 0 , 1 )] public float opalDarkness = .3f;
    [Tooltip( "The surface's slope bending the trace" )]
    [UnityEngine.Range( 0 , 2 )] public float opalRefract = .5f;
    [Tooltip( "Drift , so a still picture still plays" )]
    [UnityEngine.Range( 0 , 1 )] public float opalShimmer = .3f;
    [UnityEngine.Range( 0 , 4 )] public float opalShimmerSpeed = .4f;
    [Tooltip( "The sun off the surface" )]
    [UnityEngine.Range( 0 , 4 )] public float opalGloss = .3f;
    [UnityEngine.Range( 2 , 256 )] public float opalGlossPower = 60;
    public Color opalBodyTint = Color.white;
    [Tooltip( "Multiplies the whole opal , body and fire ( HDR : above 1 brightens )" )]
    [ColorUsage( false , true )] public Color opalColor = Color.white;
    [Tooltip( "How much the picture's brightness shades the opal ( 0 = flat opal )" )]
    [UnityEngine.Range( 0 , 1 )] public float opalFollowLight = 1;
    [Tooltip( "How much of the picture's own colour tints it" )]
    [UnityEngine.Range( 0 , 1 )] public float opalKeepColor = .4f;
    [Tooltip( "How far the picture under the opal is bent by the stone's surface ( screen heights ) : looking through it like glass" )]
    [UnityEngine.Range( 0 , .2f )] public float opalPictureRefract = .03f;
    [Tooltip( "Red bent less , blue more : rainbow edges on the bent picture" )]
    [UnityEngine.Range( 0 , 1 )] public float opalDispersion = .3f;
    [Tooltip( "0 = the opal replaces the picture , 1 = it glows on top of the bent picture ( the crystal still shows )" )]
    [UnityEngine.Range( 0 , 1 )] public float opalShowThrough = 0;

    // FeedbackEffect : the last frame laid back in behind , faded , tinted , colours pulled apart ( chromatic ghosting )
    [Section( "Feedback" , nameof( feedback ) , typeof( FeedbackEffect ) )]
    [Tooltip( "How strongly the trail shows over the picture" )]
    [UnityEngine.Range( 0 , 1 )] public float feedbackAmount = .6f;
    [Tooltip( "How fast the trail dies away ( per second : small = long ghosts , big = short )" )]
    [UnityEngine.Range( .5f , 30 )] public float feedbackFadeSpeed = 6;
    [Tooltip( "How far red and blue pull apart each time round ( screen fraction )" )]
    [UnityEngine.Range( 0 , .02f )] public float feedbackSpread = .002f;
    [Tooltip( "The ghosts grow out ( + ) or shrink in ( - ) each time round" )]
    [UnityEngine.Range( -.02f , .02f )] public float feedbackZoom = .001f;
    [Tooltip( "The ghosts drift this way each time round ( screen fraction )" )]
    public Vector2 feedbackDrift = Vector2.zero;
    [Tooltip( "Colour the ghosts take on each time round" )]
    public Color feedbackTint = new Color( .9f , .95f , 1f );
    [Tooltip( "1 = ghosts only where brighter than the picture , 0 = mixed in everywhere" )]
    [UnityEngine.Range( 0 , 1 )] public float feedbackLighten = 1;

    [Section( "Distance Fog" , nameof( distanceFog ) , typeof( DistanceFogEffect ) )]
    public float DistanceFogStart = 100;

    public float DistanceFogEnd              = 1000;
    public float DistanceFogAmount           = .9f;
    public Color DistanceFogStartColor       = Color.black;
    public Color DistanceFogEndColor         = Color.white;
    public float DistanceFogSkyboxImportance = 0;

    [Section( "Heat Wave" , nameof( heatWaveEffect ) , typeof( HeatWaveEffect ) )]
    public float HeatWaveIntensity = 1;

    public float HeatWaveSize  = 1;
    public float HeatWaveSpeed = 1;

    public float HeatWaveStart      = 0;
    public float HeatWaveEnd        = 1000;
    public float HeatWaveAberration = .2f;


    [Section( "Lens Flare" , nameof( lensFlareEffect ) , typeof( LensFlareEffect ) )]
    public float LensFlareIntensity = 1f;

    public float LensFlareSpacing = 100f;
    public float SunDogIntensity  = 100f;
    public float SunDogSpacing    = 100f;


    [Section( "Anamorphic Flare" , nameof( anamorphicFlare ) , typeof( AnamorphicFlareEffect ) )]
    public float anamorphicIntensity = 1f;

    [Tooltip( "How bright a pixel has to be to streak" )]
    public float anamorphicThreshold = 1f;

    [Tooltip( "How softly it comes in around the threshold" )]
    public float anamorphicKnee = .5f;

    [Tooltip( "How many sideways passes : the streak's length doubles with each" )]
    [UnityEngine.Range( 1 , 10 )]
    public int anamorphicLength = 6;

    [Tooltip( "How thin the streaks are" )]
    [UnityEngine.Range( 1f , 16f )]
    public float anamorphicThinness = 4f;

    public Color anamorphicTint = new Color( .4f , .6f , 1f );

    [Tooltip( "A zucconi rainbow along the streak , out from the light" )]
    [UnityEngine.Range( 0f , 1f )]
    public float anamorphicRainbow = 0f;


    [Section( "Outline" , nameof( outlineEffect ) , typeof( OutlineEffect ) )]
    public Color OutlineColor = Color.black;

    [Tooltip( "0 = no outline, 1 = full outline colour" )]
    [UnityEngine.Range( 0f , 1f )]
    public float OutlineStrength = 1;

    [Tooltip( "Pixels, at 1080p (scales with the screen)" )]
    public float OutlineThickness = 1;

    [Tooltip( "How big a depth jump (fraction of the distance) makes an edge. Lower = more edges" )]
    public float OutlineDepthThreshold = .05f;

    [Tooltip( "How big a brightness jump makes an edge. Only used if Color Importance > 0" )]
    public float OutlineColorThreshold = .2f;

    [Tooltip( "0 = only depth edges, 1 = colour edges count as much as depth edges" )]
    [UnityEngine.Range( 0f , 1f )]
    public float OutlineColorImportance = 0;

    [Tooltip( "How soft the edges fade in past the thresholds" )]
    public float OutlineSoftness = .05f;

    [Tooltip( "Only outline between these distances (fades over Distance Fade)" )]
    public float OutlineStartDistance = 0;

    public float OutlineEndDistance  = 500;
    public float OutlineDistanceFade = 50;

    [Tooltip( "Outline things against the sky" )]
    public bool OutlineSky = true;

    [Tooltip( "A wider soft line under the sharp one ( depth edges ). 0 = off" )]
    [UnityEngine.Range( 0f , 1f )]
    public float OutlineSoftStrength = 0;

    public Color OutlineSoftColor = Color.black;

    [Tooltip( "How far the soft line spreads , pixels at 1080p" )]
    public float OutlineSoftThickness = 8;

    [Tooltip( "Outline Fade On Frame : fade the outlines off towards the edges of the screen , over this much of the screen height ( .2 = a fifth ). 0 = off" )]
    [UnityEngine.Range( 0f , .5f )]
    public float OutlineFadeOnFrame = 0;

    [Tooltip( "Outline Color As Color Of Background : 0 = Outline Color / Soft Color , 1 = the colour of the scene under the line" )]
    [UnityEngine.Range( 0f , 1f )]
    public float OutlineColorFromBackground = 0;

    [Tooltip( "Times the outline colours ( after the background's colour is mixed in ) : above 1 brighter , below darker" )]
    [UnityEngine.Range( 0 , 8 )] public float OutlineColorMultiplier = 1;

    [Tooltip( "Wobbly lines : noise cells per screen height" )]
    public float OutlineNoiseSize = 20;

    public float OutlineNoiseSpeed = 1;

    [Tooltip( "How far the lines get pushed around , pixels at 1080p. 0 = off" )]
    public float OutlineNoisePower = 0;

    [Tooltip( "0 : moves smoothly. 2 : on twos ( a new step every 2 frames at 24 fps ) , 3 : on threes .." )]
    public int OutlineAnimateOn = 2;


    // WhiteBalanceEffect , SplitToningEffect , LutEffect , HalftoneEffect : on their own , so none of these need Color Grading on
    [Section( "White Balance" , nameof( whiteBalance ) , typeof( WhiteBalanceEffect ) )]
    [Tooltip( "Blue ( - ) to yellow ( + )" )]
    [UnityEngine.Range( -100f , 100f )]
    public float whiteBalanceTemperature = 0;

    [Tooltip( "Green ( - ) to magenta ( + )" )]
    [UnityEngine.Range( -100f , 100f )]
    public float whiteBalanceTint = 0;


    [Section( "Split Toning" , nameof( splitToning ) , typeof( SplitToningEffect ) )]
    [Tooltip( "Pushed into the shadows. Grey = no change" )]
    public Color splitToningShadows = Color.gray;

    [Tooltip( "Pushed into the highlights. Grey = no change" )]
    public Color splitToningHighlights = Color.gray;

    [Tooltip( "Where shadows become highlights. + = more of the picture counts as highlights" )]
    [UnityEngine.Range( -1f , 1f )]
    public float splitToningBalance = 0;


    // made by Bird Island/Misc/Generate LUTs ( LutGenerator ) into Resources/postProcessing/LUTs. Custom = lutTexture
    public enum LutPreset
    {
        Neutral , Warm , Cool , GoldenHour , TealOrange , FadedFilm , BleachBypass ,
        Noir , Sepia , CrossProcess , Pastel , Moonlight , Vivid ,
        Custom
    }

    [Section( "LUT" , nameof( lut ) , typeof( LutEffect ) )]
    [Tooltip( "Custom = your own , in Lut Texture" )]
    public LutPreset lutPreset = LutPreset.Neutral;

    [Tooltip( "Only used when the preset is Custom. Strip LUT , width = height * height ( 1024 x 32 ). Import : sRGB off , no compression , no mipmaps. Start from postProcessing/LUTs/Neutral" )]
    public Texture2D lutTexture = null;

    [UnityEngine.Range( 0f , 1f )]
    public float lutContribution = 1;


    [Section( "Halftone" , nameof( halftone ) , typeof( HalftoneEffect ) )]
    [Tooltip( "Dot spacing , pixels at 1080p" )]
    public float halftoneSize = 6;

    [Tooltip( "Degrees , 45 is the classic. In CMYK the black's angle , the other inks sit around it" )]
    public float halftoneAngle = 45;

    [Tooltip( "Four inks ( cyan magenta yellow black ) instead of one" )]
    public bool halftoneCMYK = false;

    [Tooltip( "Mono only" )]
    public Color halftoneInk = Color.black;

    public Color halftonePaper = Color.white;

    [Tooltip( "0 = the picture , 1 = all dots" )]
    [UnityEngine.Range( 0f , 1f )]
    public float halftoneBlend = 1;

    [Tooltip( "0 = crisp dots" )]
    [UnityEngine.Range( 0f , 1f )]
    public float halftoneSoftness = 0;


    [Section( "Memories" , nameof( memories ) , typeof( MemoriesEffect ) )]
    [Tooltip( "The glass the edges are seen through. Empty = the snow normal map" )]
    public Texture memoriesNormalMap;

    [Tooltip( "How far the edges refract. .02 is AnalogSnowboarding's" )]
    public float memoriesRayLength = .02f;

    [Tooltip( "How far in from the edges it reaches. Bigger = a thinner rim" )]
    public float memoriesEdgeWidth = 10;

    public float memoriesEdgeHardness = 1;

    [Tooltip( "How sharply the rim falls off" )]
    public float memoriesEdgePower = 10;

    [Tooltip( "Each colour's refraction ( r , g , b ). Further apart = more split" )]
    public Vector3 memoriesIOR = new Vector3( .9f , .6f , .3f );

    [Tooltip( "The rainbow where the picture moves" )]
    public float memoriesRainbow = 7;

    [Tooltip( "How much of that is white rather than rainbow" )]
    [UnityEngine.Range( 0f , 1f )]
    public float memoriesRainbowBase = .2f;

    [Tooltip( "The glass's tiling" )]
    public float memoriesNormalTiling = 1;

    [Tooltip( "0 = the picture , 1 = all memories" )]
    [UnityEngine.Range( 0f , 1f )]
    public float memoriesBlend = 1;


    public enum CloudPreset { Custom , ToweringCumulus , CottonPuffs , CloudSea , ScatteredIslands , StormWall , Wispy , MistyHaze , IslandsClose , IslandsStacked , IslandsArchipelago , IslandsGiants , IslandsDrifting , IslandsSwarm , IslandsAllAround }

    [Section( "Clouds" , nameof( clouds ) , typeof( CloudsEffect ) )]
    [Tooltip( "Pick one to fill in the clouds' shape , substance and march ( not the heights or shading ) . Tweak freely after . Custom = leave them" )]
    public CloudPreset cloudsPreset = CloudPreset.Custom;

    [SerializeField , HideInInspector] CloudPreset lastCloudPreset = CloudPreset.Custom;

    [Tooltip( "World height the cloud layer starts at" )]
    public float cloudsBottom = 400;

    [Tooltip( "World height it ends at" )]
    public float cloudsTop = 1200;

    [Tooltip( "How much of the sky's cloud" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsCoverage = .5f;

    [Tooltip( "How much the coverage drifts over the map" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsCoverageVariation = .4f;

    [Tooltip( "Metres across one patch of that drift" )]
    public float cloudsCoverageSize = 8000;

    [Tooltip( "0 = stratus ( flat ) , .5 = stratocumulus , 1 = cumulus ( tall , round topped )" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsType = .7f;

    [Tooltip( "Metres across the base shape's noise" )]
    public float cloudsShapeSize = 3000;

    [Tooltip( "Metres across the detail that eats the edges" )]
    public float cloudsDetailSize = 400;

    [Tooltip( "How much the detail eats" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsDetailStrength = .35f;

    [Tooltip( "How fast they go thick past their edge. 1 = soft and misty , higher = solid , puffy things to fly around" )]
    public float cloudsSolidity = 1;

    [Tooltip( "Cuts the faint haze between clouds , so there's clear air between them" )]
    [UnityEngine.Range( 0f , .9f )]
    public float cloudsClearAir = 0;

    [Tooltip( "Rows of clouds stacked inside the layer : more = cloud above and below you , not just around" )]
    [UnityEngine.Range( 1f , 8f )]
    public float cloudsTiers = 1;

    [Tooltip( "1 = the clouds' shape alone decides where they are at every height : all around you , not in rows" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsFill = 0;

    [Tooltip( "Metres a second" )]
    public Vector3 cloudsWind = new Vector3( 8 , 0 , 3 );

    [Tooltip( "How much the clouds shade everything that receives the sun's shadows . 0 = not at all" )]
    [UnityEngine.Range( 0 , 1 )] public float cloudsGroundShadow = 0;

    [Tooltip( "Metres from the camera the clouds cast shadows ( on the ground and in the fog ) . Closer = sharper edges" )]
    public float cloudsShadowDistance = 1500;

    [Tooltip( "A second , low , flat layer : fog banks to fly over and through" )]
    public bool cloudsFogLayer = false;

    public float cloudsFogBottom = 0;

    public float cloudsFogTop = 120;

    [UnityEngine.Range( 0f , 1f )]
    public float cloudsFogCoverage = .6f;

    [Tooltip( "Its density against the clouds'" )]
    public float cloudsFogDensity = .5f;

    [Tooltip( "How thick they are ( per metre ). Higher = more solid" )]
    public float cloudsDensity = .02f;

    public Color cloudsSunTint = Color.white;

    public float cloudsSunIntensity = 1;

    [Tooltip( "The ambient at the bottom of the layer" )]
    public Color cloudsAmbientBottom = new Color( .25f , .3f , .4f );

    [Tooltip( "The ambient at the top" )]
    public Color cloudsAmbientTop = new Color( .6f , .7f , .85f );

    [Tooltip( "How forward the light scatters ( the silver lining toward the sun )" )]
    [UnityEngine.Range( 0f , 0.99f )]
    public float cloudsPhaseForward = .6f;

    [Tooltip( "How much bounces back toward the sun" )]
    [UnityEngine.Range( -0.99f , 0f )]
    public float cloudsPhaseBack = -.3f;

    [Tooltip( "Forward ( 0 ) to back ( 1 )" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsPhaseBlend = .3f;

    [Tooltip( "The dark edges when you look away from the sun" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsPowder = .6f;

    [Tooltip( "1 = full resolution , 2 = half , 4 = quarter" )]
    [UnityEngine.Range( 1 , 4 )]
    public int cloudsDownsample = 2;

    [Tooltip( "Most steps a ray takes" )]
    [UnityEngine.Range( 16 , 256 )]
    public int cloudsSteps = 96;

    [Tooltip( "Metres per step , near the camera ( it doubles further off , so the steps reach Max Distance )" )]
    public float cloudsStepSize = 12;

    [Tooltip( "Samples toward the sun" )]
    [UnityEngine.Range( 1 , 6 )]
    public int cloudsLightSteps = 6;

    [Tooltip( "Metres between them" )]
    public float cloudsLightStepSize = 40;

    [Tooltip( "Metres : nothing past this" )]
    public float cloudsMaxDistance = 20000;

    [Tooltip( "Metres : clouds fade in over this far from the camera , so flying through isn't a white screen . 0 = never fade" )]
    public float cloudsNearFade = 0;

    [Tooltip( "This many times finer steps right by you , easing back to normal by Near Detail Distance" )]
    [UnityEngine.Range( 1f , 8f )]
    public float cloudsNearDetail = 4;

    [Tooltip( "Metres : how far the finer near steps reach" )]
    public float cloudsNearDetailDistance = 300;

    [Tooltip( "Starts each frame's steps a different fraction in , so Temporal can average them smooth. 1 with Temporal on" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsJitter = 1;

    [Tooltip( "Blends in the last frames' clouds ( found again where they were ) : smooth , steady clouds as you move" )]
    public bool cloudsTemporal = true;

    [Tooltip( "How much of the last frames to keep. Higher = smoother , but slower to catch up" )]
    [UnityEngine.Range( 0f , .98f )]
    public float cloudsTemporalBlend = .9f;

    [Tooltip( "The same clouds out past Max Distance , in the sky only : cheap , like a skybox of them" )]
    public bool cloudsDistant = false;

    [Tooltip( "Metres : how far the distant clouds go" )]
    public float cloudsDistantDistance = 80000;

    [Tooltip( "Samples for them" )]
    [UnityEngine.Range( 4 , 64 )]
    public int cloudsDistantSteps = 16;

    [Tooltip( "0 = the physical light , 1 = the mountain snow's lighting ( banded ramp , rim , zucconi ) in your colours" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsSnowLighting = 0;

    [Tooltip( "The shade side" )]
    public Color cloudsShadeLow = new Color( .35f , .2f , .5f );

    [Tooltip( "The lit side" )]
    public Color cloudsShadeHigh = new Color( 1f , .8f , .88f );

    [Tooltip( "The rim and the sun's reflection" )]
    public Color cloudsRimColor = new Color( 1f , .6f , .8f );

    public float cloudsRimStrength = 1;

    [Tooltip( "Rainbow in the rim and on the thin edges" )]
    [UnityEngine.Range( 0f , 1f )]
    public float cloudsZucconi = .3f;

    [Tooltip( "How fast the rainbow runs through the cloud" )]
    public float cloudsZucconiScale = 1;

    [Tooltip( "Bands in the light , like the snow. 0 = smooth" )]
    public float cloudsShadeSteps = 6;

    [Tooltip( "Metres : the bands ease out past this ( out to twice it ) , so far haze doesn't stripe along the horizon . 0 = bands everywhere" )]
    public float cloudsShadeStepsDistance = 2000;

    [Tooltip( "A fine bump pressed into the clouds' surface from the detail noise , like the snow's normal map . 0 = smooth" )]
    [UnityEngine.Range( 0f , 4f )]
    public float cloudsTexture = 0;

    [Tooltip( "Metres : how big the texture's bumps are" )]
    public float cloudsTextureSize = 60;


    [Section( "Sun/Moon Settings" )]
    public bool sunAutoUpdate = true;

    public float daySpeed   = 30f;
    public float nightSpeed = 10f;

    [UnityEngine.Range( 0f , 1f )]
    public float startNormalizedPosition = 0.25f; // 0.25 = midday

    public Vector3 sunAxis;

    public Gradient sunGradient = new()
    {
        colorKeys = new GradientColorKey[]
        {
            new(new Color( 1 , 0 , 0 ) , 0f) ,
            new(new Color( 1 , 1 , 1 ) , 0.5f) ,
            new(new Color( 1 , 0 , 0 ) , 1f)
        } ,
        alphaKeys = new GradientAlphaKey[]
        {
            new(1f , 0f) ,
            new(1f , 1f)
        }
    };

    public Gradient moonGradient = new()
    {
        colorKeys = new GradientColorKey[]
        {
            new(new Color( 0 , 0 , 1 ) , 0f) ,
            new(new Color( 1 , 1 , 1 ) , 0.5f) ,
            new(new Color( 0 , 0 , 1 ) , 1f)
        } ,
        alphaKeys = new GradientAlphaKey[]
        {
            new(1f , 0f) ,
            new(1f , 1f)
        }
    };

    // ticks every override on an effect added from code ( else the stack uses its defaults ).
    // Its parameter list is only made in its OnEnable : OnValidate right after a recompile can get here
    // first, so skip it then ( the next SetValues does it )
    static void OverrideAll( PostProcessEffectSettings effect )
    {
        try {
            effect.SetAllOverridesTo( true , false );
        }
        catch ( System.NullReferenceException ) { }
    }

    public void SetValues(
        MainPost mainPost_Reference ,
        Bloom bloom_Reference ,
        ColorGrading colorGrading_Reference ,
        Vignette vignette_Reference ,
        LensDistortion lensDistortion_Reference ,
        ChromaticAberration chromaticAberration_Reference ,
        FogEffect fogEffect_Reference ,
        DepthOfField depthOfField_Reference ,
        GlitchEffect glitchEffect_Reference ,
        AmbientOcclusion ambientOcclusion_Reference ,
        SpaterPostSettings spaterPost_Reference ,
        Astigma astigma_Reference ,
        SketchEffect sketchEffect_Reference ,
        QuickDither.Dithered dither_Reference ,
        DistanceFogEffect distanceFogEffect_Reference ,
        HeatWaveEffect heatWaveEffect_Reference ,
        LensFlareEffect lensFlareEffect_Reference ,
        OutlineEffect outlineEffect_Reference ,
        FrameVignette frameVignette_Reference ,
        WhiteBalanceEffect whiteBalance_Reference ,
        SplitToningEffect splitToning_Reference ,
        LutEffect lut_Reference ,
        HalftoneEffect halftone_Reference ,
        MemoriesEffect memories_Reference ,
        CloudsEffect clouds_Reference ,
        AnamorphicFlareEffect anamorphicFlare_Reference ,
        OpalEffect opal_Reference ,
        FeedbackEffect feedback_Reference ,
        PlaceParticlesOnDepthMap placeParticlesOnDepthMap
    )
    {

        //Debug.Log("Setting Post Parameters");

        /*if (God.wren != null)
                {
                    CartToPolar(God.wren.transform.position);
                }*/

        mainPost_Reference.enabled.Override( mainPost );
        bloom_Reference.enabled.Override( bloom );
        colorGrading_Reference.enabled.Override( colorGrading );
        // the built in vignette only multiplies ( can't fade to white ) , FrameVignette does it now
        vignette_Reference.enabled.Override( vignette && frameVignette_Reference == null );
        lensDistortion_Reference.enabled.Override( lensDistortion );
        chromaticAberration_Reference.enabled.Override( chromaticAberration );
        fogEffect_Reference.enabled.Override( fogEffect );
        depthOfField_Reference.enabled.Override( depthOfField );
        glitchEffect_Reference.enabled.Override( glitchEffect );
        ambientOcclusion_Reference.enabled.Override( ambientOcclusion );
        spaterPost_Reference.enabled.Override( spaterPost );
        astigma_Reference.enabled.Override( astigma );
        sketchEffect_Reference.enabled.Override( sketchEffect );
        dither_Reference.enabled.Override( dithered );
        distanceFogEffect_Reference.enabled.Override( distanceFog );
        heatWaveEffect_Reference.enabled.Override( heatWaveEffect );
        lensFlareEffect_Reference.enabled.Override( lensFlareEffect );


        ambientOcclusion_Reference.intensity.value = ambientOcclusionIntensity;
        ambientOcclusion_Reference.color.value = ambientOcclusionColor;


        //        print(post);
        mainPost_Reference._Hue.value = mainHue;
        mainPost_Reference._Saturation.value = mainSaturation;
        mainPost_Reference._Lightness.value = mainLightness;
        mainPost_Reference._Blend.value = mainBlend;
        mainPost_Reference._Fade.value = mainFade;

        if ( focusDistanceOverride > 0 ) {
            depthOfFieldFocusDistance = focusDistanceOverride;
        } else if ( God.wren != null && focusOnWren ) {
            depthOfFieldFocusDistance = Vector3.Distance( God.wren.transform.position , God.camera.transform.position );
        }

        // todo if we are focusing on something else make that be the focus object ( even better make them both be in focus)
        depthOfField_Reference.focusDistance.value = depthOfFieldFocusDistance;
        depthOfField_Reference.aperture.value = depthOfFieldAperture;
        depthOfField_Reference.focalLength.value = depthOfFieldFocalLength;


        astigma_Reference.intensity.value = astigmaIntensity;
        astigma_Reference.scale.value = astigmaScale;
        astigma_Reference.cutoff.value = astigmaCutoff;
        astigma_Reference.angle.value = astimgaAngle;
        astigma_Reference.numSamples.value = astigmaNumSamples;
        astigma_Reference.numDirections.value = astigmaNumDirections;
        astigma_Reference.useTexture.value = astigmaUseTexture;
        astigma_Reference.texture.value = astigmaBokehTexture;
        astigma_Reference.color.value = astigmaColor;


        bloom_Reference.intensity.value = bloomIntensity;
        bloom_Reference.threshold.value = bloomThreshold;
        bloom_Reference.diffusion.Override( bloomDiffusion );


        bloom_Reference.dirtIntensity.value = bloomDirtIntensity;


        colorGrading_Reference.colorFilter.value = colorFilter;
        colorGrading_Reference.hueShift.value = hueShift;
        colorGrading_Reference.contrast.value = contrast;
        colorGrading_Reference.postExposure.value = postExposure;
        colorGrading_Reference.saturation.value = saturation;
        colorGrading_Reference.brightness.value = brightness;
        colorGrading_Reference.lift.value = lift;
        colorGrading_Reference.gamma.value = gamma;
        colorGrading_Reference.gain.value = gain;


        vignette_Reference.intensity.value = vignetteIntensity;
        vignette_Reference.smoothness.value = vignetteSmoothness;
        vignette_Reference.roundness.value = vignetteRoundness;
        vignette_Reference.color.value = vignetteColor;
        vignette_Reference.rounded.value = vignetteRounded;

        if ( frameVignette_Reference != null ) {
            frameVignette_Reference.enabled.Override( vignette );
            frameVignette_Reference.Intensity.value = vignetteIntensity;
            frameVignette_Reference.Smoothness.value = vignetteSmoothness;
            frameVignette_Reference.Roundness.value = vignetteRoundness;
            frameVignette_Reference.Color.value = vignetteColor;
            frameVignette_Reference.Rounded.value = vignetteRounded;
            frameVignette_Reference.MatchesFrame.value = vignetteMatchesFrame;
            OverrideAll( frameVignette_Reference ); // same as the outline : make the stack use these
        }

        fogEffect_Reference.intensity.value = fogIntensity;
        fogEffect_Reference._FogMultiplier.value = fogIntensity;
        fogEffect_Reference._LightToDarkMultiplier.value = fogLightToDarkMultiplier;
        fogEffect_Reference._FogHeightMultiplier.value = fogHeightMultiplier;
        fogEffect_Reference._FogHeightPower.value = fogHeightPower;

        fogEffect_Reference._FogDensityAtFar.value = fogDensityFar;
        fogEffect_Reference._FogDensityAtNear.value = fogDensityNear;
        fogEffect_Reference._FogStepSize.value = fogStepSize;
        fogEffect_Reference._MaxFogTotal.value = maxFog;
        fogEffect_Reference._FogSamples.value = fogSteps;
        fogEffect_Reference._FogColorNear.value = fogNear;
        fogEffect_Reference._FogColorFar.value = fogFar;
        fogEffect_Reference._FogColorDistant.value = fogDistant;
        fogEffect_Reference._OceanHeight.value = fogOceanHeight;

        fogEffect_Reference._LightColorImportance.value = fogLightColorImportance;
        fogEffect_Reference._CloudShadow.Override( fogCloudShadow ); // ( newer than the profiles , so not ticked in them )


        lensDistortion_Reference.intensity.value = lensDistortionIntensity;
        lensDistortion_Reference.scale.value = lensDistortionScale;

        chromaticAberration_Reference.intensity.value = chromaticAberrationIntensity;

        glitchEffect_Reference.blend.value = glitchBlend;
        glitchEffect_Reference.size.value = glitchSize;
        glitchEffect_Reference.amount.value = glitchAmount;
        glitchEffect_Reference.speed.value = glitchSpeed;
        glitchEffect_Reference.split.value = glitchSplit;

        spaterPost_Reference.fade.value = spaterPostFade;
        spaterPost_Reference.frameTex.value = spaterFrameTexture;
        spaterPost_Reference.frameNoiseTex.value = spaterFrameNoiseTexture;
        spaterPost_Reference.frameNoiseScale.value = spaterFrameNoiseScale;
        spaterPost_Reference.frameNoiseSpeed.value = spaterFrameNoiseChangeSpeed;
        spaterPost_Reference.color.value = spaterFrameColor;
        spaterPost_Reference.frameNoiseWeight.value = spaterFrameNoiseWeight;
        spaterPost_Reference.overallMultiplier.value = spaterOverallMultiplier;
        spaterPost_Reference.audioPower.value = spaterAudioPower;
        spaterPost_Reference.audioBase.value = spaterAudioBase;
        spaterPost_Reference.audioDistort.value = spaterAudioDistort;
        spaterPost_Reference.audioLookupSize.value = spaterAudioLookupSize;
        spaterPost_Reference.frameNoiseRotation.value = spaterFrameNoiseRotation;


        sketchEffect_Reference.paintMap.value = sketchPaintMap;
        sketchEffect_Reference.intensity.value = sketchIntensity;
        sketchEffect_Reference.scale.value = sketchScale;
        sketchEffect_Reference.changeSpeed.value = sketchChangeSpeed;

        sketchEffect_Reference._NoiseSpeed.value = sketchNoiseSpeed;
        sketchEffect_Reference._NoiseScale.value = sketchNoiseScale;
        sketchEffect_Reference._NoiseSampleRotation.value = sketchNoiseSampleRotation;
        sketchEffect_Reference._NoiseSampleRotationSize.value = sketchNoiseSampleRotationSize;
        sketchEffect_Reference._NoiseSampleChromaticSplit.value = sketchNoiseSampleChromaticSplit;
        sketchEffect_Reference._NoiseSampleOffset.value = sketchNoiseSampleOffset;


        sketchEffect_Reference._BorderSubtractor.value = sketchBorderSubtractor;
        sketchEffect_Reference._BorderMultiplier.value = sketchBorderMultiplier;
        sketchEffect_Reference._BorderNoiseAdder.value = sketchBorderNoiseAdder;
        sketchEffect_Reference._BorderColor.value = sketchBorderColor;


        dither_Reference.intensity.value = ditherIntensity;
        dither_Reference.pixelScale.value = ditherPixelScale;
        dither_Reference.pattern.value = ditherPattern;
        dither_Reference.primary.value = ditherPrimary;
        dither_Reference.secondary.value = ditherSecondary;
        dither_Reference.noiseIntensity.value = ditherNoiseIntensity;

        distanceFogEffect_Reference.FogStart.value = DistanceFogStart;
        distanceFogEffect_Reference.FogEnd.value = DistanceFogEnd;
        distanceFogEffect_Reference.FogAmount.value = DistanceFogAmount;
        distanceFogEffect_Reference.FogStartColor.value = DistanceFogStartColor;
        distanceFogEffect_Reference.FogEndColor.value = DistanceFogEndColor;
        distanceFogEffect_Reference.SkyboxImportance.value = DistanceFogSkyboxImportance;

        heatWaveEffect_Reference.HeatWaveStart.value = HeatWaveStart;
        heatWaveEffect_Reference.HeatWaveEnd.value = HeatWaveEnd;
        heatWaveEffect_Reference.WaveIntensity.value = HeatWaveIntensity;
        heatWaveEffect_Reference.WaveSize.value = HeatWaveSize;
        heatWaveEffect_Reference.WaveSpeed.value = HeatWaveSpeed;
        heatWaveEffect_Reference.HeatWaveAberration.value = HeatWaveAberration;

        lensFlareEffect_Reference.LensFlareIntensity.value = LensFlareIntensity;
        lensFlareEffect_Reference.LensFlareSpacing.value = LensFlareSpacing;
        lensFlareEffect_Reference.SunDogIntensity.value = SunDogIntensity;
        lensFlareEffect_Reference.SunDogSpacing.value = SunDogSpacing;

        // newer than the other effects : skip it rather than break everything if a profile lacks it
        if ( outlineEffect_Reference != null ) {
            outlineEffect_Reference.enabled.Override( outlineEffect );
            outlineEffect_Reference.OutlineColor.value = OutlineColor;
            outlineEffect_Reference.Strength.value = OutlineStrength;
            outlineEffect_Reference.Thickness.value = OutlineThickness;
            outlineEffect_Reference.DepthThreshold.value = OutlineDepthThreshold;
            outlineEffect_Reference.ColorThreshold.value = OutlineColorThreshold;
            outlineEffect_Reference.ColorImportance.value = OutlineColorImportance;
            outlineEffect_Reference.Softness.value = OutlineSoftness;
            outlineEffect_Reference.StartDistance.value = OutlineStartDistance;
            outlineEffect_Reference.EndDistance.value = OutlineEndDistance;
            outlineEffect_Reference.DistanceFade.value = OutlineDistanceFade;
            outlineEffect_Reference.OutlineSky.value = OutlineSky;
            outlineEffect_Reference.SoftStrength.value = OutlineSoftStrength;
            outlineEffect_Reference.SoftColor.value = OutlineSoftColor;
            outlineEffect_Reference.SoftThickness.value = OutlineSoftThickness;
            outlineEffect_Reference.FrameFade.value = OutlineFadeOnFrame;
            outlineEffect_Reference.ColorFromScene.value = OutlineColorFromBackground;
            outlineEffect_Reference.ColorMultiplier.value = OutlineColorMultiplier;
            outlineEffect_Reference.NoiseSize.value = OutlineNoiseSize;
            outlineEffect_Reference.NoiseSpeed.value = OutlineNoiseSpeed;
            outlineEffect_Reference.NoisePower.value = OutlineNoisePower;
            outlineEffect_Reference.AnimateOn.value = OutlineAnimateOn;

            // added to the profile from code , so nothing was ticked as overridden : the stack then used the
            // defaults instead of these values. Tick them all.
            OverrideAll( outlineEffect_Reference );
        }

        // same as the outline : newer than the profiles
        if ( whiteBalance_Reference != null ) {
            whiteBalance_Reference.enabled.Override( whiteBalance );
            whiteBalance_Reference.Temperature.value = whiteBalanceTemperature;
            whiteBalance_Reference.Tint.value = whiteBalanceTint;
            OverrideAll( whiteBalance_Reference );
        }

        if ( splitToning_Reference != null ) {
            splitToning_Reference.enabled.Override( splitToning );
            splitToning_Reference.Shadows.value = splitToningShadows;
            splitToning_Reference.Highlights.value = splitToningHighlights;
            splitToning_Reference.Balance.value = splitToningBalance;
            OverrideAll( splitToning_Reference );
        }

        if ( lut_Reference != null ) {
            lut_Reference.enabled.Override( lut );
            lut_Reference.Lut.value = GetLutTexture();
            lut_Reference.Contribution.value = lutContribution;
            OverrideAll( lut_Reference );
        }

        if ( halftone_Reference != null ) {
            halftone_Reference.enabled.Override( halftone );
            halftone_Reference.Size.value = halftoneSize;
            halftone_Reference.Angle.value = halftoneAngle;
            halftone_Reference.CMYK.value = halftoneCMYK;
            halftone_Reference.Ink.value = halftoneInk;
            halftone_Reference.Paper.value = halftonePaper;
            halftone_Reference.Blend.value = halftoneBlend;
            halftone_Reference.Softness.value = halftoneSoftness;
            OverrideAll( halftone_Reference );
        }

        if ( memories_Reference != null ) {
            memories_Reference.enabled.Override( memories );
            memories_Reference.NormalMap.value = memoriesNormalMap;
            memories_Reference.RayLength.value = memoriesRayLength;
            memories_Reference.EdgeWidth.value = memoriesEdgeWidth;
            memories_Reference.EdgeHardness.value = memoriesEdgeHardness;
            memories_Reference.EdgePower.value = memoriesEdgePower;
            memories_Reference.IOR.value = memoriesIOR;
            memories_Reference.Rainbow.value = memoriesRainbow;
            memories_Reference.RainbowBase.value = memoriesRainbowBase;
            memories_Reference.NormalTiling.value = memoriesNormalTiling;
            memories_Reference.Blend.value = memoriesBlend;
            OverrideAll( memories_Reference );
        }

        if ( anamorphicFlare_Reference != null ) {
            anamorphicFlare_Reference.enabled.Override( anamorphicFlare );
            anamorphicFlare_Reference.Intensity.value = anamorphicIntensity;
            anamorphicFlare_Reference.Threshold.value = anamorphicThreshold;
            anamorphicFlare_Reference.Knee.value = anamorphicKnee;
            anamorphicFlare_Reference.Length.value = anamorphicLength;
            anamorphicFlare_Reference.Thinness.value = anamorphicThinness;
            anamorphicFlare_Reference.Tint.value = anamorphicTint;
            anamorphicFlare_Reference.Rainbow.value = anamorphicRainbow;
            OverrideAll( anamorphicFlare_Reference );
        }

        Shader.SetGlobalFloat( "_CloudsOn" , clouds ? 1 : 0 ); // ( the sky's clouds go with these )
        if ( clouds_Reference != null ) {
            clouds_Reference.enabled.Override( clouds );
            clouds_Reference.Bottom.value = cloudsBottom;
            clouds_Reference.Top.value = cloudsTop;
            clouds_Reference.Coverage.value = cloudsCoverage;
            clouds_Reference.CoverageVariation.value = cloudsCoverageVariation;
            clouds_Reference.CoverageSize.value = cloudsCoverageSize;
            clouds_Reference.CloudType.value = cloudsType;
            clouds_Reference.ShapeSize.value = cloudsShapeSize;
            clouds_Reference.DetailSize.value = cloudsDetailSize;
            clouds_Reference.DetailStrength.value = cloudsDetailStrength;
            clouds_Reference.Wind.value = cloudsWind;
            clouds_Reference.Solidity.value = cloudsSolidity;
            clouds_Reference.ClearAir.value = cloudsClearAir;
            clouds_Reference.Tiers.value = cloudsTiers;
            clouds_Reference.Fill.value = cloudsFill;
            clouds_Reference.GroundShadow.Override( cloudsGroundShadow ); // ( newer than the profiles , so not ticked in them )
            clouds_Reference.ShadowDistance.Override( cloudsShadowDistance );
            clouds_Reference.FogLayer.value = cloudsFogLayer;
            clouds_Reference.FogBottom.value = cloudsFogBottom;
            clouds_Reference.FogTop.value = cloudsFogTop;
            clouds_Reference.FogCoverage.value = cloudsFogCoverage;
            clouds_Reference.FogDensity.value = cloudsFogDensity;
            clouds_Reference.Density.value = cloudsDensity;
            clouds_Reference.SunTint.value = cloudsSunTint;
            clouds_Reference.SunIntensity.value = cloudsSunIntensity;
            clouds_Reference.AmbientBottom.value = cloudsAmbientBottom;
            clouds_Reference.AmbientTop.value = cloudsAmbientTop;
            clouds_Reference.PhaseForward.value = cloudsPhaseForward;
            clouds_Reference.PhaseBack.value = cloudsPhaseBack;
            clouds_Reference.PhaseBlend.value = cloudsPhaseBlend;
            clouds_Reference.Powder.value = cloudsPowder;
            clouds_Reference.Downsample.value = cloudsDownsample;
            clouds_Reference.Steps.value = cloudsSteps;
            clouds_Reference.StepSize.value = cloudsStepSize;
            clouds_Reference.LightSteps.value = cloudsLightSteps;
            clouds_Reference.LightStepSize.value = cloudsLightStepSize;
            clouds_Reference.MaxDistance.value = cloudsMaxDistance;
            clouds_Reference.NearFade.value = cloudsNearFade;
            clouds_Reference.NearDetail.value = cloudsNearDetail;
            clouds_Reference.NearDetailDistance.value = cloudsNearDetailDistance;
            clouds_Reference.Jitter.value = cloudsJitter;
            clouds_Reference.Temporal.value = cloudsTemporal;
            clouds_Reference.TemporalBlend.value = cloudsTemporalBlend;
            clouds_Reference.Distant.value = cloudsDistant;
            clouds_Reference.DistantDistance.value = cloudsDistantDistance;
            clouds_Reference.DistantSteps.value = cloudsDistantSteps;
            clouds_Reference.SnowLighting.value = cloudsSnowLighting;
            clouds_Reference.ShadeLow.value = cloudsShadeLow;
            clouds_Reference.ShadeHigh.value = cloudsShadeHigh;
            clouds_Reference.RimColor.value = cloudsRimColor;
            clouds_Reference.RimStrength.value = cloudsRimStrength;
            clouds_Reference.Zucconi.value = cloudsZucconi;
            clouds_Reference.ZucconiScale.value = cloudsZucconiScale;
            clouds_Reference.ShadeSteps.value = cloudsShadeSteps;
            clouds_Reference.ShadeStepsDistance.value = cloudsShadeStepsDistance;
            clouds_Reference.Texture.value = cloudsTexture;
            clouds_Reference.TextureSize.value = cloudsTextureSize;
            OverrideAll( clouds_Reference );
        }


        if ( opal_Reference != null ) {
            opal_Reference.enabled.Override( opal );
            opal_Reference.Amount.value = opalAmount;
            opal_Reference.Version.value = opalVersion;
            opal_Reference.DepthBlur.value = opalDepthBlur;
            opal_Reference.BlurByBrightness.value = opalBlurByBrightness;
            opal_Reference.SkyDistance.value = opalSkyDistance;
            opal_Reference.SkyFade.value = opalFadeToBlackInSky;
            opal_Reference.GrowWithDistance.value = opalGrowWithDistance;
            opal_Reference.Scale.value = opalScale;
            opal_Reference.Depth.value = opalDepth;
            opal_Reference.Steps.value = opalSteps;
            opal_Reference.StepOffset.value = opalStepOffset;
            opal_Reference.StepGrow.value = opalStepGrow;
            opal_Reference.StepNoise.value = opalStepNoise;
            opal_Reference.Milk.value = opalMilk;
            opal_Reference.Fire.value = opalFire;
            opal_Reference.Sharpness.value = opalSharpness;
            opal_Reference.Spacing.value = opalSpacing;
            opal_Reference.Roundness.value = opalRoundness;
            opal_Reference.Darkness.value = opalDarkness;
            opal_Reference.Refract.value = opalRefract;
            opal_Reference.Shimmer.value = opalShimmer;
            opal_Reference.ShimmerSpeed.value = opalShimmerSpeed;
            opal_Reference.Gloss.value = opalGloss;
            opal_Reference.GlossPower.value = opalGlossPower;
            opal_Reference.BodyTint.value = opalBodyTint;
            opal_Reference.Color.value = opalColor;
            opal_Reference.FollowLight.value = opalFollowLight;
            opal_Reference.KeepColor.value = opalKeepColor;
            opal_Reference.PictureRefract.value = opalPictureRefract;
            opal_Reference.Dispersion.value = opalDispersion;
            opal_Reference.ShowThrough.value = opalShowThrough;
            OverrideAll( opal_Reference );
        }

        if ( feedback_Reference != null ) {
            feedback_Reference.enabled.Override( feedback );
            feedback_Reference.Amount.value = feedbackAmount;
            feedback_Reference.FadeSpeed.value = feedbackFadeSpeed;
            feedback_Reference.Spread.value = feedbackSpread;
            feedback_Reference.Zoom.value = feedbackZoom;
            feedback_Reference.Drift.value = feedbackDrift;
            feedback_Reference.Tint.value = feedbackTint;
            feedback_Reference.Lighten.value = feedbackLighten;
            OverrideAll( feedback_Reference );
        }

        if ( splatAmount < 1 ) {
            splatAmount = 1;
        }

        if ( splatAmount != placeParticlesOnDepthMap.splatAmount ) {
            placeParticlesOnDepthMap.splatAmount = splatAmount;
            placeParticlesOnDepthMap.Reset();
        }

        placeParticlesOnDepthMap.isActive = splatEffect;

        placeParticlesOnDepthMap.backgroundColor = splatsBackgroundColor;
        placeParticlesOnDepthMap.backgroundColorMultiplier = splatsBackgroundColorMultiplier;
        placeParticlesOnDepthMap.renderBackground = renderBackground;
        placeParticlesOnDepthMap.backgroundOutlineOnly = renderBackgroundOutlineOnly;
        placeParticlesOnDepthMap.foregroundLayers = splatForegroundLayers;
        placeParticlesOnDepthMap.outlineSettings = outlineEffect_Reference;
        placeParticlesOnDepthMap.splatAmount = splatAmount;
        placeParticlesOnDepthMap.splatSize = splatSize;
        placeParticlesOnDepthMap.splatSpeed = splatSpeed;
        placeParticlesOnDepthMap.splatMatchAmount = splatMatchAmount;
        placeParticlesOnDepthMap.normalForce = normalForce;
        placeParticlesOnDepthMap.curlForce = curlForce;
        placeParticlesOnDepthMap.curlSize = curlSize;
        placeParticlesOnDepthMap.normalOffset = normalOffset;
        placeParticlesOnDepthMap.centerBias = splatCenterBias;
        placeParticlesOnDepthMap.borderMargin = splatBorderMargin;
        placeParticlesOnDepthMap.fadeMargin = splatFadeMargin;
        placeParticlesOnDepthMap.hueRandomness = splatHueRandomness;
        placeParticlesOnDepthMap.saturationRandomness = splatSaturationRandomness;
        placeParticlesOnDepthMap.lightnessRandomness = splatLightnessRandomness;
        placeParticlesOnDepthMap.colorMultiplier = splatColorMultiplier;

        placeParticlesOnDepthMap.splatTexture = splatTexture;
        placeParticlesOnDepthMap.splatTextureSize = splatTextureSize;

        placeParticlesOnDepthMap.splatDiscardColor = splatDiscardColor;
        placeParticlesOnDepthMap.splatDiscardCutoff = splatDiscardCutoff;

        // ( the metaball look isn't part of the post look yet )
        placeParticlesOnDepthMap.splatLook = splatBlurPasses > 0 ? PlaceParticlesOnDepthMap.SplatLook.Blur : PlaceParticlesOnDepthMap.SplatLook.Normal;
        placeParticlesOnDepthMap.lookBlurPasses = splatBlurPasses;
        placeParticlesOnDepthMap.softAlpha = splatAlphaMapped;
        placeParticlesOnDepthMap.softness = splatSoftness;
        placeParticlesOnDepthMap.alphaTexture = splatAlphaTexture;


    }


    private Vector2 CartToPolar( Vector3 position )
    {

        float angle = Mathf.Atan2( position.x , position.z );
        float radius = new Vector2( position.x , position.z ).magnitude;


        float x = (position.x + 2048) / 4096;
        float y = (position.z + 2048) / 4096;

        var c = biomeMap.GetPixelBilinear( x , y , 0 );

        //        print( c.a);


        float h , s , v;

        Color.RGBToHSV( c , out h , out s , out v );

        mainHue = h;
        mainBlend = c.a;


        /* angle = (angle > 0 ? angle : (2*Mathf.PI + angle));
         angle /= 2 * Mathf.PI;

         _Hue = angle;
         _Hue += angleOffset;
         _Hue %= 1;


         print( _Hue );*/

        return new Vector2( angle , radius );

    }

    public void CopyTo( PostParameters p )
    {

        //print(p);
        p.mainPost = mainPost;
        p.bloom = bloom;
        p.colorGrading = colorGrading;
        p.vignette = vignette;
        p.lensDistortion = lensDistortion;
        p.chromaticAberration = chromaticAberration;
        p.fogEffect = fogEffect;
        p.depthOfField = depthOfField;
        p.glitchEffect = glitchEffect;
        p.splatEffect = splatEffect;
        p.ambientOcclusion = ambientOcclusion;
        p.spaterPost = spaterPost;
        p.astigma = astigma;
        p.sketchEffect = sketchEffect;
        p.distanceFog = distanceFog;
        p.dithered = dithered;
        p.heatWaveEffect = heatWaveEffect;
        p.lensFlareEffect = lensFlareEffect;
        p.outlineEffect = outlineEffect;
        p.whiteBalance = whiteBalance;
        p.splitToning = splitToning;
        p.lut = lut;
        p.halftone = halftone;
        p.memories = memories;
        p.clouds = clouds;
        p.opal = opal;
        p.feedback = feedback;
        p.feedbackAmount = feedbackAmount;
        p.feedbackFadeSpeed = feedbackFadeSpeed;
        p.feedbackSpread = feedbackSpread;
        p.feedbackZoom = feedbackZoom;
        p.feedbackDrift = feedbackDrift;
        p.feedbackTint = feedbackTint;
        p.feedbackLighten = feedbackLighten;
        p.anamorphicFlare = anamorphicFlare;
        p.anamorphicIntensity = anamorphicIntensity;
        p.anamorphicThreshold = anamorphicThreshold;
        p.anamorphicKnee = anamorphicKnee;
        p.anamorphicLength = anamorphicLength;
        p.anamorphicThinness = anamorphicThinness;
        p.anamorphicTint = anamorphicTint;
        p.anamorphicRainbow = anamorphicRainbow;

        p.whiteBalanceTemperature = whiteBalanceTemperature;
        p.whiteBalanceTint = whiteBalanceTint;
        p.splitToningShadows = splitToningShadows;
        p.splitToningHighlights = splitToningHighlights;
        p.splitToningBalance = splitToningBalance;
        p.lutPreset = lutPreset;
        p.sectionOrder.Clear();
        p.sectionOrder.AddRange( sectionOrder );
        p.lutTexture = lutTexture;
        p.lutContribution = lutContribution;
        p.halftoneSize = halftoneSize;
        p.halftoneAngle = halftoneAngle;
        p.halftoneCMYK = halftoneCMYK;
        p.halftoneInk = halftoneInk;
        p.halftonePaper = halftonePaper;
        p.halftoneBlend = halftoneBlend;
        p.halftoneSoftness = halftoneSoftness;
        p.memoriesNormalMap = memoriesNormalMap;
        p.memoriesRayLength = memoriesRayLength;
        p.memoriesEdgeWidth = memoriesEdgeWidth;
        p.memoriesEdgeHardness = memoriesEdgeHardness;
        p.memoriesEdgePower = memoriesEdgePower;
        p.memoriesIOR = memoriesIOR;
        p.memoriesRainbow = memoriesRainbow;
        p.memoriesRainbowBase = memoriesRainbowBase;
        p.memoriesNormalTiling = memoriesNormalTiling;
        p.cloudsBottom = cloudsBottom;
        p.cloudsTop = cloudsTop;
        p.cloudsCoverage = cloudsCoverage;
        p.cloudsCoverageVariation = cloudsCoverageVariation;
        p.cloudsCoverageSize = cloudsCoverageSize;
        p.cloudsType = cloudsType;
        p.cloudsShapeSize = cloudsShapeSize;
        p.cloudsDetailSize = cloudsDetailSize;
        p.cloudsDetailStrength = cloudsDetailStrength;
        p.cloudsWind = cloudsWind;
        p.cloudsPreset = cloudsPreset;
        p.lastCloudPreset = lastCloudPreset;
        p.cloudsSolidity = cloudsSolidity;
        p.cloudsClearAir = cloudsClearAir;
        p.cloudsTiers = cloudsTiers;
        p.cloudsFill = cloudsFill;
        p.cloudsGroundShadow = cloudsGroundShadow;
        p.cloudsShadowDistance = cloudsShadowDistance;
        p.cloudsFogLayer = cloudsFogLayer;
        p.cloudsFogBottom = cloudsFogBottom;
        p.cloudsFogTop = cloudsFogTop;
        p.cloudsFogCoverage = cloudsFogCoverage;
        p.cloudsFogDensity = cloudsFogDensity;
        p.cloudsDensity = cloudsDensity;
        p.cloudsSunTint = cloudsSunTint;
        p.cloudsSunIntensity = cloudsSunIntensity;
        p.cloudsAmbientBottom = cloudsAmbientBottom;
        p.cloudsAmbientTop = cloudsAmbientTop;
        p.cloudsPhaseForward = cloudsPhaseForward;
        p.cloudsPhaseBack = cloudsPhaseBack;
        p.cloudsPhaseBlend = cloudsPhaseBlend;
        p.cloudsPowder = cloudsPowder;
        p.cloudsDownsample = cloudsDownsample;
        p.cloudsSteps = cloudsSteps;
        p.cloudsStepSize = cloudsStepSize;
        p.cloudsLightSteps = cloudsLightSteps;
        p.cloudsLightStepSize = cloudsLightStepSize;
        p.cloudsMaxDistance = cloudsMaxDistance;
        p.cloudsNearFade = cloudsNearFade;
        p.cloudsNearDetail = cloudsNearDetail;
        p.cloudsNearDetailDistance = cloudsNearDetailDistance;
        p.cloudsJitter = cloudsJitter;
        p.cloudsTemporal = cloudsTemporal;
        p.cloudsTemporalBlend = cloudsTemporalBlend;
        p.cloudsDistant = cloudsDistant;
        p.cloudsDistantDistance = cloudsDistantDistance;
        p.cloudsDistantSteps = cloudsDistantSteps;
        p.cloudsSnowLighting = cloudsSnowLighting;
        p.cloudsShadeLow = cloudsShadeLow;
        p.cloudsShadeHigh = cloudsShadeHigh;
        p.cloudsRimColor = cloudsRimColor;
        p.cloudsRimStrength = cloudsRimStrength;
        p.cloudsZucconi = cloudsZucconi;
        p.cloudsZucconiScale = cloudsZucconiScale;
        p.cloudsShadeSteps = cloudsShadeSteps;
        p.cloudsShadeStepsDistance = cloudsShadeStepsDistance;
        p.cloudsTexture = cloudsTexture;
        p.cloudsTextureSize = cloudsTextureSize;
        p.memoriesBlend = memoriesBlend;

        p.mainHue = mainHue;
        p.mainSaturation = mainSaturation;
        p.mainLightness = mainLightness;
        p.mainBlend = mainBlend;
        p.mainFade = mainFade;

        p.biomeMap = biomeMap;

        p.bloomIntensity = bloomIntensity;
        p.bloomThreshold = bloomThreshold;
        p.bloomDirtIntensity = bloomDirtIntensity;
        p.bloomDiffusion = bloomDiffusion;

        p.colorFilter = colorFilter;
        p.hueShift = hueShift;
        p.saturation = saturation;
        p.brightness = brightness;
        p.contrast = contrast;
        p.postExposure = postExposure;
        p.lift = lift;
        p.gamma = gamma;
        p.gain = gain;


        p.vignetteIntensity = vignetteIntensity;
        p.vignetteSmoothness = vignetteSmoothness;
        p.vignetteRoundness = vignetteRoundness;
        p.vignetteColor = vignetteColor;
        p.vignetteRounded = vignetteRounded;
        p.vignetteMatchesFrame = vignetteMatchesFrame;

        p.lensDistortionIntensity = lensDistortionIntensity;
        p.lensDistortionScale = lensDistortionScale;

        p.chromaticAberrationIntensity = chromaticAberrationIntensity;

        p.fogIntensity = fogIntensity;
        p.fogLightToDarkMultiplier = fogLightToDarkMultiplier;
        p.fogHeightPower = fogHeightPower;
        p.fogHeightMultiplier = fogHeightMultiplier;
        p.fogSteps = fogSteps;
        p.fogStepSize = fogStepSize;
        p.maxFog = maxFog;
        p.fogNear = fogNear;
        p.fogFar = fogFar;
        p.fogDistant = fogDistant;
        p.fogOceanHeight = fogOceanHeight;
        p.fogDensityNear = fogDensityNear;
        p.fogDensityFar = fogDensityFar;
        p.fogLightColorImportance = fogLightColorImportance;
        p.fogCloudShadow = fogCloudShadow;


        p.depthOfFieldAperture = depthOfFieldAperture;
        p.depthOfFieldFocalLength = depthOfFieldFocalLength;
        p.depthOfFieldFocusDistance = depthOfFieldFocusDistance;
        p.focusOnWren = focusOnWren;

        p.glitchIntensity = glitchIntensity;
        p.glitchBlend = glitchBlend;
        p.glitchSize = glitchSize;
        p.glitchAmount = glitchAmount;
        p.glitchSpeed = glitchSpeed;
        p.glitchSplit = glitchSplit;

        p.renderBackground = renderBackground;
        p.splatsBackgroundColor = splatsBackgroundColor;
        p.renderBackgroundOutlineOnly = renderBackgroundOutlineOnly;
        p.splatForegroundLayers = splatForegroundLayers;
        p.splatsBackgroundColorMultiplier = splatsBackgroundColorMultiplier;
        p.splatAmount = splatAmount;
        p.splatSize = splatSize;
        p.splatSpeed = splatSpeed;
        p.normalForce = normalForce;
        p.curlForce = curlForce;
        p.curlSize = curlSize;
        p.splatMatchAmount = splatMatchAmount;
        p.normalOffset = normalOffset;
        p.splatCenterBias = splatCenterBias;
        p.splatBorderMargin = splatBorderMargin;
        p.splatFadeMargin = splatFadeMargin;
        p.splatHueRandomness = splatHueRandomness;
        p.splatSaturationRandomness = splatSaturationRandomness;
        p.splatLightnessRandomness = splatLightnessRandomness;
        p.splatColorMultiplier = splatColorMultiplier;
        p.splatTexture = splatTexture;
        p.splatTextureSize = splatTextureSize;
        p.splatDiscardColor = splatDiscardColor;
        p.splatDiscardCutoff = splatDiscardCutoff;
        p.splatBlurPasses = splatBlurPasses;
        p.splatAlphaMapped = splatAlphaMapped;
        p.splatSoftness = splatSoftness;
        p.splatAlphaTexture = splatAlphaTexture;


        p.ambientOcclusionIntensity = ambientOcclusionIntensity;
        p.ambientOcclusionColor = ambientOcclusionColor;

        p.spaterPostFade = spaterPostFade;
        p.spaterFrameTexture = spaterFrameTexture;
        p.spaterFrameNoiseTexture = spaterFrameNoiseTexture;
        p.spaterFrameColor = spaterFrameColor;
        p.spaterFrameNoiseScale = spaterFrameNoiseScale;
        p.spaterFrameNoiseChangeSpeed = spaterFrameNoiseChangeSpeed;
        p.spaterOverallMultiplier = spaterOverallMultiplier;
        p.spaterFrameNoiseWeight = spaterFrameNoiseWeight;
        p.spaterAudioPower = spaterAudioPower;
        p.spaterAudioBase = spaterAudioBase;
        p.spaterAudioDistort = spaterAudioDistort;
        p.spaterAudioLookupSize = spaterAudioLookupSize;
        p.spaterFrameNoiseRotation = spaterFrameNoiseRotation;


        p.astigmaIntensity = astigmaIntensity;
        p.astigmaScale = astigmaScale;
        p.astigmaCutoff = astigmaCutoff;
        p.astimgaAngle = astimgaAngle;
        p.astigmaNumSamples = astigmaNumSamples;
        p.astigmaNumDirections = astigmaNumDirections;
        p.astigmaUseTexture = astigmaUseTexture;
        p.astigmaBokehTexture = astigmaBokehTexture;
        p.astigmaColor = astigmaColor;

        p.sketchIntensity = sketchIntensity;
        p.sketchScale = sketchScale;
        p.sketchChangeSpeed = sketchChangeSpeed;
        p.sketchPaintMap = sketchPaintMap;
        p.sketchNoiseSpeed = sketchNoiseSpeed;
        p.sketchNoiseScale = sketchNoiseScale;
        p.sketchNoiseSampleRotation = sketchNoiseSampleRotation;
        p.sketchNoiseSampleRotationSize = sketchNoiseSampleRotationSize;
        p.sketchNoiseSampleChromaticSplit = sketchNoiseSampleChromaticSplit;
        p.sketchNoiseSampleOffset = sketchNoiseSampleOffset;
        p.sketchBorderSubtractor = sketchBorderSubtractor;
        p.sketchBorderMultiplier = sketchBorderMultiplier;
        p.sketchBorderNoiseAdder = sketchBorderNoiseAdder;
        p.sketchBorderColor = sketchBorderColor;


        p.ditherIntensity = ditherIntensity;
        p.ditherPixelScale = ditherPixelScale;
        p.ditherPattern = ditherPattern;
        p.ditherPrimary = ditherPrimary;
        p.ditherSecondary = ditherSecondary;
        p.ditherNoiseIntensity = ditherNoiseIntensity;
        p.opalAmount = opalAmount;
        p.opalVersion = opalVersion;
        p.opalDepthBlur = opalDepthBlur;
        p.opalBlurByBrightness = opalBlurByBrightness;
        p.opalSkyDistance = opalSkyDistance;
        p.opalFadeToBlackInSky = opalFadeToBlackInSky;
        p.opalGrowWithDistance = opalGrowWithDistance;
        p.opalScale = opalScale;
        p.opalDepth = opalDepth;
        p.opalSteps = opalSteps;
        p.opalStepOffset = opalStepOffset;
        p.opalStepGrow = opalStepGrow;
        p.opalStepNoise = opalStepNoise;
        p.opalMilk = opalMilk;
        p.opalFire = opalFire;
        p.opalSharpness = opalSharpness;
        p.opalSpacing = opalSpacing;
        p.opalRoundness = opalRoundness;
        p.opalDarkness = opalDarkness;
        p.opalRefract = opalRefract;
        p.opalShimmer = opalShimmer;
        p.opalShimmerSpeed = opalShimmerSpeed;
        p.opalGloss = opalGloss;
        p.opalGlossPower = opalGlossPower;
        p.opalBodyTint = opalBodyTint;
        p.opalColor = opalColor;
        p.opalFollowLight = opalFollowLight;
        p.opalKeepColor = opalKeepColor;
        p.opalPictureRefract = opalPictureRefract;
        p.opalDispersion = opalDispersion;
        p.opalShowThrough = opalShowThrough;

        p.DistanceFogStart = DistanceFogStart;
        p.DistanceFogEnd = DistanceFogEnd;
        p.DistanceFogStartColor = DistanceFogStartColor;
        p.DistanceFogEndColor = DistanceFogEndColor;
        p.DistanceFogAmount = DistanceFogAmount;
        p.DistanceFogSkyboxImportance = DistanceFogSkyboxImportance;

        p.HeatWaveIntensity = HeatWaveIntensity;
        p.HeatWaveStart = HeatWaveStart;
        p.HeatWaveEnd = HeatWaveEnd;
        p.HeatWaveSize = HeatWaveSize;
        p.HeatWaveSpeed = HeatWaveSpeed;
        p.HeatWaveAberration = HeatWaveAberration;

        p.LensFlareSpacing = LensFlareSpacing;
        p.LensFlareSpacing = LensFlareSpacing;
        p.SunDogIntensity = SunDogIntensity;
        p.SunDogSpacing = SunDogSpacing;

        p.OutlineColor = OutlineColor;
        p.OutlineStrength = OutlineStrength;
        p.OutlineThickness = OutlineThickness;
        p.OutlineDepthThreshold = OutlineDepthThreshold;
        p.OutlineColorThreshold = OutlineColorThreshold;
        p.OutlineColorImportance = OutlineColorImportance;
        p.OutlineSoftness = OutlineSoftness;
        p.OutlineStartDistance = OutlineStartDistance;
        p.OutlineEndDistance = OutlineEndDistance;
        p.OutlineDistanceFade = OutlineDistanceFade;
        p.OutlineSky = OutlineSky;
        p.OutlineSoftStrength = OutlineSoftStrength;
        p.OutlineSoftColor = OutlineSoftColor;
        p.OutlineSoftThickness = OutlineSoftThickness;
        p.OutlineFadeOnFrame = OutlineFadeOnFrame;
        p.OutlineColorFromBackground = OutlineColorFromBackground;
        p.OutlineColorMultiplier = OutlineColorMultiplier;
        p.OutlineNoiseSize = OutlineNoiseSize;
        p.OutlineNoiseSpeed = OutlineNoiseSpeed;
        p.OutlineNoisePower = OutlineNoisePower;
        p.OutlineAnimateOn = OutlineAnimateOn;


        // Sun/Moon settings
        p.sunAutoUpdate = sunAutoUpdate;
        p.daySpeed = daySpeed;
        p.nightSpeed = nightSpeed;
        p.sunAxis = sunAxis;
        p.startNormalizedPosition = startNormalizedPosition;
        p.sunGradient = sunGradient;
        p.moonGradient = moonGradient;

    }


    // ----------------------------------------------------------------- effect order

    // which stage of the post stack a section's effect renders in. Only the custom stages can be reordered :
    // the stack's own effects ( bloom , color grading ... ) always go in Unity's order
    public enum Stage { BeforeTransparent , BeforeStack , BuiltIn , AfterStack , NotAnEffect }

    public static bool IsCustom( Stage stage ) => stage is Stage.BeforeTransparent or Stage.BeforeStack or Stage.AfterStack;

    // in sectionOrder , where the stack's own effects go
    public const string StackMarker = "( the stack )";

    // in sectionOrder , where the transparent objects draw ( the effects above it render before them : they're drawn
    // over the effect , not through it )
    public const string TransparentMarker = "( transparents )";

    static Dictionary<string , System.Type> sectionEffects;

    // section name -> its effect ( from the [Section]s )
    public static Dictionary<string , System.Type> SectionEffects()
    {
        if ( sectionEffects != null ) return sectionEffects;

        sectionEffects = new Dictionary<string , System.Type>();
        foreach (var f in typeof( PostParameters ).GetFields( System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance )) {
            var section = (SectionAttribute)System.Attribute.GetCustomAttribute( f , typeof( SectionAttribute ) );
            if ( section != null ) sectionEffects[section.name] = section.effect;
        }

        return sectionEffects;
    }

    public static Stage StageOf( string sectionName )
    {
        if ( !SectionEffects().TryGetValue( sectionName , out var effect ) || effect == null ) return Stage.NotAnEffect;
        if ( effect.Assembly == typeof( PostProcessLayer ).Assembly ) return Stage.BuiltIn; // ( its internal builtinEffect flag )

        var attribute = (PostProcessAttribute)System.Attribute.GetCustomAttribute( effect , typeof( PostProcessAttribute ) );
        if ( attribute == null ) return Stage.NotAnEffect;
        return attribute.eventType switch {
            PostProcessEvent.AfterStack        => Stage.AfterStack ,
            PostProcessEvent.BeforeTransparent => Stage.BeforeTransparent ,
            _                                  => Stage.BeforeStack ,
        };
    }

    // the stage it's in for this preset : dragged above the transparents , above or below the stack , else its own
    public Stage StageIn( string sectionName )
    {
        var own = StageOf( sectionName );
        if ( !IsCustom( own ) ) return own;

        int at = sectionOrder.IndexOf( sectionName );
        if ( at < 0 ) return own;

        int transparents = sectionOrder.IndexOf( TransparentMarker );
        if ( transparents < 0 && own == Stage.BeforeTransparent ) return own; // ( saved before there was this stage )
        if ( transparents >= 0 && at < transparents ) return Stage.BeforeTransparent;

        int stack = sectionOrder.IndexOf( StackMarker );
        if ( stack < 0 ) return own == Stage.BeforeTransparent ? Stage.BeforeStack : own;
        return at < stack ? Stage.BeforeStack : Stage.AfterStack;
    }

    static readonly PostProcessEvent[] customEvents = { PostProcessEvent.BeforeTransparent , PostProcessEvent.BeforeStack , PostProcessEvent.AfterStack };

    readonly Dictionary<System.Type , PostProcessEvent> effectEvent = new();
    readonly Dictionary<System.Type , int> effectRank = new();
    readonly List<string> effectRankFor = new();

    // puts the layer's custom effects in sectionOrder's order ( each stage's list is what the layer renders down ).
    // A few swaps when it changes , nothing otherwise
    public void ApplyEffectOrder( PostProcessLayer layer )
    {
        if ( layer == null || layer.sortedBundles == null ) return;

        if ( effectRank.Count == 0 || !SameOrder( sectionOrder , effectRankFor ) ) {
            effectRankFor.Clear();
            effectRankFor.AddRange( sectionOrder );
            effectRank.Clear();
            effectEvent.Clear();

            var effects = SectionEffects();
            foreach (var kv in effects) {
                var stage = StageIn( kv.Key );
                if ( kv.Value == null || !IsCustom( stage ) ) continue;
                effectEvent[kv.Value] = stage switch {
                    Stage.BeforeTransparent => PostProcessEvent.BeforeTransparent ,
                    Stage.AfterStack        => PostProcessEvent.AfterStack ,
                    _                       => PostProcessEvent.BeforeStack ,
                };
            }

            int rank = 0;
            foreach (var name in sectionOrder)
                if ( effects.TryGetValue( name , out var t ) && t != null && !effectRank.ContainsKey( t ) ) effectRank[t] = rank++;
            foreach (var t in effects.Values)
                if ( t != null && !effectRank.ContainsKey( t ) ) effectRank[t] = rank++;
        }

        // into the stage it was dragged to : the layer just renders down each stage's list ( it only sorts them
        // by their own stage when it starts up , and then this puts them back )
        foreach (var stage in customEvents) MoveStage( layer.sortedBundles , stage );

        foreach (var list in layer.sortedBundles.Values) {
            // insertion sort : stable ( effects we don't know keep their places at the end ) , and a no-op when sorted
            for ( int i = 1; i < list.Count; i++ ) {
                var item = list[i];
                int r = Rank( item );
                int j = i - 1;
                while ( j >= 0 && Rank( list[j] ) > r ) {
                    list[j + 1] = list[j];
                    j--;
                }

                list[j + 1] = item;
            }
        }
    }

    // the ones in this stage's list that belong in another : over to it
    void MoveStage( Dictionary<PostProcessEvent , List<PostProcessLayer.SerializedBundleRef>> lists , PostProcessEvent stage )
    {
        var from = lists[stage];
        for ( int i = from.Count - 1; i >= 0; i-- ) {
            var settings = from[i].bundle?.settings;
            if ( settings != null && effectEvent.TryGetValue( settings.GetType() , out var to ) && to != stage ) {
                lists[to].Add( from[i] );
                from.RemoveAt( i );
            }
        }
    }

    static bool SameOrder( List<string> a , List<string> b )
    {
        if ( a.Count != b.Count ) return false;
        for ( int i = 0; i < a.Count; i++ )
            if ( a[i] != b[i] ) return false;
        return true;
    }

    int Rank( PostProcessLayer.SerializedBundleRef b )
    {
        var settings = b.bundle?.settings;
        return settings != null && effectRank.TryGetValue( settings.GetType() , out int r ) ? r : int.MaxValue;
    }


    static readonly Dictionary<LutPreset , Texture2D> lutCache = new();

    // the preset's LUT ( loaded once ) , or lutTexture for Custom
    public Texture2D GetLutTexture()
    {
        if ( lutPreset == LutPreset.Custom ) return lutTexture;

        if ( !lutCache.TryGetValue( lutPreset , out var tex ) || tex == null ) {
            tex = Resources.Load<Texture2D>( "postProcessing/LUTs/" + lutPreset );
            lutCache[lutPreset] = tex;
        }

        return tex;
    }


    // coverage , variation , coverage size , type , shape size , detail size , detail strength , solidity , clear air , density , wind , tiers , fill
    // + the march for them ( leaves the heights and shading alone )
    void ApplyCloudPreset( CloudPreset preset )
    {
        void Set( float cov , float vary , float covSize , float type , float shape , float detail , float detailStrength , float solidity , float clearAir , float density , Vector3 wind , float tiers = 1 , float fill = 0 )
        {
            cloudsTiers = tiers;
            cloudsFill = fill;
            cloudsCoverage = cov;
            cloudsCoverageVariation = vary;
            cloudsCoverageSize = covSize;
            cloudsType = type;
            cloudsShapeSize = shape;
            cloudsDetailSize = detail;
            cloudsDetailStrength = detailStrength;
            cloudsSolidity = solidity;
            cloudsClearAir = clearAir;
            cloudsDensity = density;
            cloudsWind = wind;
        }

        // the march , sized to the clouds : small close ones want small steps , and no reaching further than they show
        void March( int steps , float stepSize , int lightSteps , float lightStepSize , float maxDistance )
        {
            cloudsSteps = steps;
            cloudsStepSize = stepSize;
            cloudsLightSteps = lightSteps;
            cloudsLightStepSize = lightStepSize;
            cloudsMaxDistance = maxDistance;
            cloudsNearFade = 0;
            cloudsNearDetail = 4;
            cloudsNearDetailDistance = 300;
            cloudsJitter = 1;
            cloudsTemporal = true;
        }

        switch ( preset ) {
            // big tall solid ones , room between : to fly around
            case CloudPreset.ToweringCumulus:  Set( .5f , .4f , 8000 , 1f , 2500 , 350 , .35f , 4 , .15f , .08f , new Vector3( 6 , 0 , 2 ) ); March( 144 , 12 , 6 , 60 , 20000 ); break;
            // lots of small round puffs
            case CloudPreset.CottonPuffs:      Set( .38f , .5f , 4000 , .75f , 900 , 150 , .3f , 5 , .2f , .1f , new Vector3( 4 , 0 , 2 ) ); March( 176 , 6 , 6 , 25 , 12000 ); break;
            // a flat , thick deck to skim over and dive through
            case CloudPreset.CloudSea:         Set( .8f , .15f , 12000 , .2f , 3000 , 400 , .25f , 3 , .05f , .06f , new Vector3( 3 , 0 , 1 ) ); March( 144 , 15 , 6 , 60 , 25000 ); break;
            // a few big lone clouds , lots of clear sky
            case CloudPreset.ScatteredIslands: Set( .28f , .6f , 6000 , .9f , 2200 , 300 , .35f , 5 , .25f , .1f , new Vector3( 5 , 0 , 2 ) ); March( 144 , 12 , 6 , 50 , 20000 ); break;
            // dense , towering , barely a gap , fast
            case CloudPreset.StormWall:        Set( .75f , .3f , 10000 , 1f , 4000 , 500 , .45f , 6 , .05f , .15f , new Vector3( 15 , 0 , 5 ) ); March( 176 , 12 , 6 , 80 , 20000 ); break;
            // thin , torn , streaming
            case CloudPreset.Wispy:            Set( .45f , .5f , 6000 , .4f , 1800 , 200 , .7f , 1 , 0 , .03f , new Vector3( 12 , 0 , 4 ) ); March( 112 , 20 , 4 , 40 , 20000 ); break;
            // soft fog through everything ( how they first came )
            // ( scattered islands , but up close and all around : above and below you too )
            // smaller islands , close all around you ( the mountain's )
            case CloudPreset.IslandsClose:       Set( .32f , .4f , 3000 , .9f , 1200 , 200 , .35f , 5 , .15f , .1f , new Vector3( 5 , 0 , 2 ) , 1 , 0 ); March( 176 , 6 , 6 , 30 , 12000 ); break;
            // many rows stacked up : clouds overhead and underfoot wherever you are
            case CloudPreset.IslandsStacked:     Set( .3f , .4f , 3500 , .9f , 1500 , 250 , .35f , 5 , .2f , .1f , new Vector3( 5 , 0 , 2 ) , 5 , .85f ); March( 176 , 8 , 6 , 35 , 14000 ); break;
            // lots of little islands everywhere , to weave between
            case CloudPreset.IslandsArchipelago: Set( .3f , .5f , 2500 , .85f , 800 , 150 , .3f , 6 , .22f , .12f , new Vector3( 4 , 0 , 2 ) , 6 , .85f ); March( 208 , 5 , 6 , 20 , 10000 ); break;
            // a couple rows of huge ones , right up against you
            case CloudPreset.IslandsGiants:      Set( .3f , .5f , 5000 , 1f , 2800 , 350 , .35f , 5 , .2f , .1f , new Vector3( 4 , 0 , 1 ) , 2 , .85f ); March( 160 , 10 , 6 , 60 , 18000 ); break;
            // close stacked islands moving past
            case CloudPreset.IslandsDrifting:    Set( .3f , .45f , 3000 , .9f , 1300 , 200 , .4f , 4 , .2f , .09f , new Vector3( 14 , 0 , 6 ) , 4 , .85f ); March( 176 , 7 , 6 , 30 , 12000 ); break;
            // tiny dense ones , lots of them , all around
            case CloudPreset.IslandsSwarm:       Set( .26f , .4f , 2000 , .8f , 500 , 100 , .3f , 7 , .25f , .14f , new Vector3( 6 , 0 , 3 ) , 8 , .85f ); March( 208 , 4 , 6 , 12 , 8000 ); break;
            // no rows at all : islands at every height , above , below and beside you
            case CloudPreset.IslandsAllAround:   Set( .3f , .4f , 3000 , .9f , 1400 , 220 , .35f , 5 , .2f , .1f , new Vector3( 5 , 0 , 2 ) , 1 , 1 ); March( 176 , 7 , 6 , 30 , 12000 ); break;
            case CloudPreset.MistyHaze:        Set( .6f , .3f , 8000 , .5f , 3000 , 400 , .35f , 1 , 0 , .02f , new Vector3( 8 , 0 , 3 ) ); March( 112 , 20 , 4 , 40 , 15000 ); break;
        }
    }

    public void OnValidate()
    {
        // a new preset picked : fill it in once , then it's yours to tweak
        if ( cloudsPreset != lastCloudPreset ) {
            if ( cloudsPreset != CloudPreset.Custom ) ApplyCloudPreset( cloudsPreset );
            lastCloudPreset = cloudsPreset;
        }

#if UNITY_EDITOR
        if ( UnityEditor.BuildPipeline.isBuildingPlayer ) {
            return;
        }
#endif
        // ( no God yet while Unity's still opening the scenes )
        if ( God.instance == null || God.postController == null ) return;

        God.postController.OnPostParametersValidate( this );
    }
}