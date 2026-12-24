using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;
using Crest;

#if UNITY_EDITOR
using UnityEditor;
#endif

#if UNITY_EDITOR
[CustomEditor( typeof(PostController) )]
public class PostControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var my = (PostController)target;

        if ( GUILayout.Button( "Fade Out" ) ) {
            my.FadeOut();
        }

        if ( GUILayout.Button( "Fade In" ) ) {
            my.FadeIn();
        }

        if ( GUILayout.Button( "Glitch Hit" ) ) {
            my.GlitchHit();
        }

        if ( GUILayout.Button( "Worm Hole" ) ) {
            my.WormHole();
        }

        if ( GUILayout.Button( "ClearCache" ) ) {
            my.ClearCachedReferences();
        }

        EditorGUILayout.Space();
        DrawDefaultInspector();

        if ( GUI.changed ) {
            my.ForceRefreshWorkingInstanceFromCurrentRef( true );
        }
    }
}
#endif

[ExecuteAlways]
public class PostController : MonoBehaviour
{
    [Header( "Preset References (immutable presets)" )]
    public PostParameters currentPostParameterRef;

    public PostParameters[] postParameters;
    public PostParameters   initialTemplateForRuntime;

    // never saved : a copy saved into the scene got kept over currentPostParameterRef ( stale post )
    [System.NonSerialized]
    public PostParameters workingInstance;

    public bool updateOnValidate = true;

    public PostProcessVolume  volume;
    public PostProcessProfile profile;

    // Post-processing effect refs
    public MainPost             mainPost_Reference;
    public Bloom                bloom_Reference;
    public ColorGrading         colorGrading_Reference;
    public Vignette             vignette_Reference;
    public LensDistortion       lensDistortion_Reference;
    public ChromaticAberration  chromaticAberration_Reference;
    public FogEffect            fogEffect_Reference;
    public DepthOfField         depthOfField_Reference;
    public GlitchEffect         glitchEffect_Reference;
    public AmbientOcclusion     ambientOcclusion_Reference;
    public SpaterPostSettings   spaterPost_Reference;
    public Astigma              astigma_Reference;
    public SketchEffect         sketchEffect_Reference;
    public QuickDither.Dithered dithered_Reference;
    public DistanceFogEffect    distanceFogEffect_Reference;
    public HeatWaveEffect       heatWaveEffect_Reference;
    public LensFlareEffect      lensFlareEffect_Reference;
    public OutlineEffect        outlineEffect_Reference;
    public FrameVignette        frameVignette_Reference;
    PostProcessLayer            layer;
    public WhiteBalanceEffect   whiteBalance_Reference;
    public SplitToningEffect    splitToning_Reference;
    public LutEffect            lut_Reference;
    public HalftoneEffect       halftone_Reference;
    public MemoriesEffect       memories_Reference;
    public CloudsEffect         clouds_Reference;
    public AnamorphicFlareEffect anamorphicFlare_Reference;
    public OpalEffect           opal_Reference;
    public FeedbackEffect       feedback_Reference;


    // Other controllers
    public CustomFog                customFog;
    public UnderwaterRenderer       crestUnderwaterRenderer;
    public PlaceParticlesOnDepthMap placeParticlesOnDepthMap;
    public PushableCloudsPost       pushableCloudsPost;

    public float fadeInSpeed  = 1;
    public float fadeOutSpeed = 1;

    public float   glitchSpeed;
    public float   maxLensDistortion      = -20;
    public float   maxChromaticAberration = 20;
    public float   maxBloomIntensity      = 100;
    public float   maxBloomThreshold      = .1f;
    public Vector2 wormHoleSpeed          = new(.03f , .1f);

    public delegate void EmptyDelegate();

    public EmptyDelegate emptyDelegate;
    public EmptyDelegate emptyDelegate2;

    public void ClearCachedReferences()
    {
        mainPost_Reference = null;
        bloom_Reference = null;
        colorGrading_Reference = null;
        vignette_Reference = null;
        lensDistortion_Reference = null;
        chromaticAberration_Reference = null;
        fogEffect_Reference = null;
        depthOfField_Reference = null;
        glitchEffect_Reference = null;
        ambientOcclusion_Reference = null;
        spaterPost_Reference = null;
        astigma_Reference = null;
        sketchEffect_Reference = null;
        dithered_Reference = null;
        distanceFogEffect_Reference = null;
        heatWaveEffect_Reference = null;
        lensFlareEffect_Reference = null;
        outlineEffect_Reference = null;
        frameVignette_Reference = null;
        whiteBalance_Reference = null;
        splitToning_Reference = null;
        lut_Reference = null;
        halftone_Reference = null;
        memories_Reference = null;
        clouds_Reference = null;
        anamorphicFlare_Reference = null;
        opal_Reference = null;
        feedback_Reference = null;

        // Reset the working instance too (optional)
        DestroyWorkingInstance();

        // Force Unity to flush cached PostProcessing settings
        if ( volume != null ) {
            var originalProfile = volume.sharedProfile;
            volume.sharedProfile = null;
            volume.sharedProfile = originalProfile;
        }

        Debug.Log( "🔄 PostController: Cached references cleared. They will re-bind on next OnEnable()." );
    }

    // ----------------------------------------------------
    // Clone-proof cache helper
    // ----------------------------------------------------
    private T CachePersistentSetting<T>( ref T field ) where T : PostProcessEffectSettings
    {
        if ( field != null ) {
            return field;
        }

        if ( profile != null && profile.TryGetSettings( out T found ) ) {
            field = found;
            return field;
        }

        return null;
    }

#if UNITY_EDITOR
    // Effects newer than the camera profile (the outline) : add them to it, saved, so nobody
    // has to do it by hand and builds have them too
    private void AddToProfileIfMissing<T>() where T : PostProcessEffectSettings
    {
        if ( profile == null || profile.HasSettings<T>() || !AssetDatabase.Contains( profile ) ) {
            return;
        }

        var effect = (T)profile.AddSettings( typeof( T ) );
        effect.name = typeof( T ).Name;
        effect.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;

        AssetDatabase.AddObjectToAsset( effect , profile );
        EditorUtility.SetDirty( profile );
        AssetDatabase.SaveAssetIfDirty( profile );

        Debug.Log( $"PostController: added {typeof( T ).Name} to {profile.name}" );
    }
#endif

    // ----------------------------------------------------
    // Lifecycle
    // ----------------------------------------------------
    private void OnEnable()
    {
        if ( volume == null ) {
            volume = GetComponent<PostProcessVolume>();
        }

        if ( volume == null || volume.sharedProfile == null ) {
            Debug.LogWarning( "PostController: No PostProcessVolume or Profile found." );
            return;
        }

        profile = volume.sharedProfile;

        // Lock first-found settings only once
        CachePersistentSetting( ref mainPost_Reference );
        CachePersistentSetting( ref bloom_Reference );
        CachePersistentSetting( ref colorGrading_Reference );
        CachePersistentSetting( ref vignette_Reference );
        CachePersistentSetting( ref lensDistortion_Reference );
        CachePersistentSetting( ref chromaticAberration_Reference );
        CachePersistentSetting( ref fogEffect_Reference );
        CachePersistentSetting( ref depthOfField_Reference );
        CachePersistentSetting( ref glitchEffect_Reference );
        CachePersistentSetting( ref ambientOcclusion_Reference );
        CachePersistentSetting( ref spaterPost_Reference );
        CachePersistentSetting( ref astigma_Reference );
        CachePersistentSetting( ref sketchEffect_Reference );
        CachePersistentSetting( ref dithered_Reference );
        CachePersistentSetting( ref distanceFogEffect_Reference );
        CachePersistentSetting( ref heatWaveEffect_Reference );
        CachePersistentSetting( ref lensFlareEffect_Reference );

#if UNITY_EDITOR
        AddToProfileIfMissing<OutlineEffect>();
        AddToProfileIfMissing<FrameVignette>();
        AddToProfileIfMissing<WhiteBalanceEffect>();
        AddToProfileIfMissing<SplitToningEffect>();
        AddToProfileIfMissing<LutEffect>();
        AddToProfileIfMissing<HalftoneEffect>();
        AddToProfileIfMissing<MemoriesEffect>();
        AddToProfileIfMissing<CloudsEffect>();
        AddToProfileIfMissing<AnamorphicFlareEffect>();
        AddToProfileIfMissing<OpalEffect>();
        AddToProfileIfMissing<FeedbackEffect>();
#endif
        CachePersistentSetting( ref outlineEffect_Reference );
        CachePersistentSetting( ref frameVignette_Reference );
        CachePersistentSetting( ref whiteBalance_Reference );
        CachePersistentSetting( ref splitToning_Reference );
        CachePersistentSetting( ref lut_Reference );
        CachePersistentSetting( ref halftone_Reference );
        CachePersistentSetting( ref memories_Reference );
        CachePersistentSetting( ref clouds_Reference );
        CachePersistentSetting( ref anamorphicFlare_Reference );
        CachePersistentSetting( ref opal_Reference );
        CachePersistentSetting( ref feedback_Reference );

        EnsureWorkingInstanceInitialized();
        SafeApplyToPipeline();
    }

    private void OnDisable()
    {
        DestroyWorkingInstance();
    }

    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "PostController.Update" , "Rendering" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();
        SafeApplyToPipeline();
    }

    // ----------------------------------------------------
    // Working-instance management
    // ----------------------------------------------------
    private void EnsureWorkingInstanceInitialized()
    {
        if ( workingInstance != null && !IsAsset( workingInstance ) ) {
            return;
        }

        var seed = currentPostParameterRef != null
            ? currentPostParameterRef
            : initialTemplateForRuntime != null
                ? initialTemplateForRuntime
                : postParameters != null && postParameters.Length > 0
                    ? postParameters[0]
                    : null;

        if ( seed == null ) {
            Debug.LogWarning( "PostController: No PostParameters seed found." );
            workingInstance = ScriptableObject.CreateInstance<PostParameters>();
            return;
        }

        workingInstance = Instantiate( seed );
#if UNITY_EDITOR
        workingInstance.name = "(runtime) " + seed.name;
#endif
    }

    private void DestroyWorkingInstance()
    {
        if ( workingInstance == null ) {
            return;
        }

        if ( Application.isPlaying ) {
            Destroy( workingInstance );
        } else {
            DestroyImmediate( workingInstance );
        }

        workingInstance = null;
    }

    private bool IsAsset( PostParameters p )
    {
#if UNITY_EDITOR
        return p != null && AssetDatabase.Contains( p );
#else
        return false;
#endif
    }

    public void ForceRefreshWorkingInstanceFromCurrentRef( bool editModeOnly = false )
    {
#if UNITY_EDITOR
        if ( editModeOnly && Application.isPlaying ) {
            return;
        }
#endif
        if ( currentPostParameterRef == null ) {
            return;
        }

        EnsureWorkingInstanceInitialized();
        currentPostParameterRef.CopyTo( workingInstance );
    }

    // ----------------------------------------------------
    // Apply parameters
    // ----------------------------------------------------
    private void SafeApplyToPipeline()
    {
        if ( workingInstance == null || profile == null ) {
            return;
        }

        workingInstance.SetValues(
            mainPost_Reference ,
            bloom_Reference ,
            colorGrading_Reference ,
            vignette_Reference ,
            lensDistortion_Reference ,
            chromaticAberration_Reference ,
            fogEffect_Reference ,
            depthOfField_Reference ,
            glitchEffect_Reference ,
            ambientOcclusion_Reference ,
            spaterPost_Reference ,
            astigma_Reference ,
            sketchEffect_Reference ,
            dithered_Reference ,
            distanceFogEffect_Reference ,
            heatWaveEffect_Reference ,
            lensFlareEffect_Reference ,
            outlineEffect_Reference ,
            frameVignette_Reference ,
            whiteBalance_Reference ,
            splitToning_Reference ,
            lut_Reference ,
            halftone_Reference ,
            memories_Reference ,
            clouds_Reference ,
            anamorphicFlare_Reference ,
            opal_Reference ,
            feedback_Reference ,
            placeParticlesOnDepthMap
        );

        // the order the sections are dragged into is the order the effects render in
        if ( layer == null ) layer = GetComponent<PostProcessLayer>();
        workingInstance.ApplyEffectOrder( layer );
    }

    // ----------------------------------------------------
    // Preset selection (instant switch)
    // ----------------------------------------------------
    public void SetPostParameters( string name )
    {
        if ( postParameters == null ) {
            return;
        }

        foreach (var p in postParameters)
            if ( p != null && p.name == name ) {
                SetPostParameters( p );
                return;
            }

        Debug.LogWarning( $"PostController: No PostParameters named '{name}' found." );
    }

    public void SetPostParameters( PostParameters p )
    {
        SetPostParameters( p , true );
    }

    // applySun = false keeps the time of day running (going to / back from the loading area)
    public void SetPostParameters( PostParameters p , bool applySun )
    {
        if ( p == null ) {
            Debug.LogWarning( "PostController: SetPostParameters called with null." );
            return;
        }

        currentPostParameterRef = p;
        EnsureWorkingInstanceInitialized();
        p.CopyTo( workingInstance );

        // switched mid wormhole (loading area) : come back down to THESE settings, stay blown out for now
        if ( whHolding && workingInstance != null ) {
            CaptureWormholeStart();
            SetWormholePeak();
        }

        SafeApplyToPipeline();

        if ( applySun ) {
            ApplySunSettings( p );
        }
    }

    private void ApplySunSettings( PostParameters p )
    {


        if ( p == null ) {
            return;
        }

        var sunManager = God.weatherManager?.sunManager;

        if ( sunManager == null ) {
            return;
        }

        sunManager.auto = p.sunAutoUpdate;
        sunManager.daySpeed = p.daySpeed;
        sunManager.nightSpeed = p.nightSpeed;
        sunManager.dayColor = p.sunGradient;
        sunManager.nightColor = p.moonGradient;
        sunManager.sunAxis = p.sunAxis;

        // Set start position: convert normalized [0,1] to raw time in cycle
        float totalCycleLength = p.daySpeed + p.nightSpeed;

        sunManager.rawTimeInCycle = p.startNormalizedPosition * totalCycleLength;
    }

    // ----------------------------------------------------
    // Validation hook
    // ----------------------------------------------------
    public void OnPostParametersValidate( PostParameters asset )
    {


        if ( !updateOnValidate || asset == null ) {
            return;
        }

        if ( asset != currentPostParameterRef ) {
            return;
        }

        EnsureWorkingInstanceInitialized();
        asset.CopyTo( workingInstance );
        SafeApplyToPipeline();

        // the sun / moon too , so you see them as you tune ( puts the sun back at Start Normalized Position )
        ApplySunSettings( asset );

#if UNITY_EDITOR
        // ( the sun manager only updates in edit mode when something asks it to )
        if ( !Application.isPlaying ) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
    }

    // ----------------------------------------------------
    // Fade / Glitch / Wormhole effects
    // ----------------------------------------------------
    public void SetFade( float f )
    {
        if ( mainPost_Reference != null ) {
            mainPost_Reference._Fade.value = f;
        }

        if ( workingInstance != null ) {
            workingInstance.mainFade = f;
        }
    }

    public void FadeOut()
    {
        StartCoroutine( DoFadeOut() );
    }

    public void FadeIn()
    {
        StartCoroutine( DoFadeIn() );
    }

    private IEnumerator DoFadeOut()
    {
        EnsureWorkingInstanceInitialized();
        float t = workingInstance != null ? workingInstance.mainFade : 0f;

        while (t < 1f) {
            t += .03f * fadeOutSpeed;
            SetFade( t );
            yield return null;
        }

        SetFade( 1f );
    }

    private IEnumerator DoFadeIn()
    {
        EnsureWorkingInstanceInitialized();
        float t = workingInstance != null ? workingInstance.mainFade : 1f;

        while (t > 0f) {
            t -= .03f * fadeInSpeed;
            SetFade( t );
            yield return null;
        }

        SetFade( 0f );
    }

    public void GlitchHit()
    {
        StartCoroutine( DoGlitchHit() );
    }

    private IEnumerator DoGlitchHit()
    {
        EnsureWorkingInstanceInitialized();

        if ( workingInstance == null ) {
            yield break;
        }

        bool tmpGlitch = workingInstance.glitchEffect;
        float startInt = workingInstance.glitchIntensity;

        workingInstance.glitchEffect = true;
        workingInstance.glitchIntensity = 0;

        float t = 0;

        while (t < 1f) {
            t += .03f;
            workingInstance.glitchIntensity = t;
            SafeApplyToPipeline();
            yield return null;
        }

        while (t > 0f) {
            t -= .03f;
            workingInstance.glitchIntensity = t;
            SafeApplyToPipeline();
            yield return null;
        }

        workingInstance.glitchEffect = tmpGlitch;
        workingInstance.glitchIntensity = startInt;
        SafeApplyToPipeline();
    }

    public Vector2 defaultWormholeSpeed = new(.03f , .1f);

    public void WormHole()
    {

        wormHoleSpeed = defaultWormholeSpeed;
        emptyDelegate = null;
        emptyDelegate2 = null;
        StartCoroutine( DoWormHole() );
    }

    public void WormHole( EmptyDelegate ed )
    {
        wormHoleSpeed = defaultWormholeSpeed;
        emptyDelegate = ed;
        emptyDelegate2 = null;
        StartCoroutine( DoWormHole() );
    }

    public void WormHole( EmptyDelegate ed , EmptyDelegate ed2 )
    {
        wormHoleSpeed = defaultWormholeSpeed;
        emptyDelegate = ed;
        emptyDelegate2 = ed2;
        StartCoroutine( DoWormHole() );
    }

    public void WormHole( EmptyDelegate ed , Vector2 speed )
    {
        wormHoleSpeed = speed;
        emptyDelegate = ed;
        emptyDelegate2 = null;
        StartCoroutine( DoWormHole() );
    }

    private IEnumerator DoWormHole()
    {
        yield return WormHoleIn( wormHoleSpeed.x );
        emptyDelegate?.Invoke();
        yield return WormHoleOut( wormHoleSpeed.y );
        emptyDelegate2?.Invoke();
    }


    /*
     * The wormhole in two halves, for when something has to happen at the peak that takes
     * longer than a frame (loading a scene). WormHoleIn returns once the screen is fully
     * blown out and STAYS there until WormHoleOut is run. Speed is per frame, like WormHole().
     */
    public  float wormholeAmount; // 0 = clear, 1 = peak. read it to sync things to the wormhole
    float   whStartCA , whStartLD , whStartBI , whStartBT;
    bool    whHolding;

    // the latest half started owns the post : an older one still running ( two runners overlapping , a menu
    // opened mid load ) stops , instead of an old In climbing back to the peak after a newer Out finished
    int     whRun;

    // what the wormhole comes back down to : whatever the current settings say
    void CaptureWormholeStart()
    {
        whStartCA = workingInstance.chromaticAberration ? workingInstance.chromaticAberrationIntensity : 0f;
        whStartLD = workingInstance.lensDistortion ? workingInstance.lensDistortionIntensity : 0f;
        whStartBI = workingInstance.bloom ? workingInstance.bloomIntensity : 0f;
        whStartBT = workingInstance.bloom ? workingInstance.bloomThreshold : 1f;
    }

    void SetWormholePeak()
    {
        workingInstance.chromaticAberration = true;
        workingInstance.lensDistortion = true;
        workingInstance.bloom = true;
        workingInstance.chromaticAberrationIntensity = maxChromaticAberration;
        workingInstance.lensDistortionIntensity = maxLensDistortion;
        workingInstance.bloomIntensity = maxBloomIntensity;
        workingInstance.bloomThreshold = maxBloomThreshold;
    }

    public IEnumerator WormHoleIn( float speed )
    {
        EnsureWorkingInstanceInitialized();

        if ( workingInstance == null ) {
            yield break;
        }

        // already at the peak (a second In while holding) : the saved start values are the real ones
        if ( whHolding == false ) {
            CaptureWormholeStart();
        }

        workingInstance.chromaticAberration = true;
        workingInstance.lensDistortion = true;
        workingInstance.bloom = true;

        float t = whHolding ? 1f : whStartCA / (maxChromaticAberration != 0f ? maxChromaticAberration : 1f);
        whHolding = true;
        int run = ++whRun;

        while (t < 1f) {
            if ( run != whRun ) {
                yield break;
            }

            t = Mathf.Min( 1f , t + speed );
            wormholeAmount = t;
            float ft = t * t;
            workingInstance.chromaticAberrationIntensity = Mathf.Lerp( 0 , maxChromaticAberration , ft );
            workingInstance.lensDistortionIntensity = Mathf.Lerp( 0 , maxLensDistortion , ft * t );
            workingInstance.bloomIntensity = Mathf.Lerp( whStartBI , maxBloomIntensity , ft * ft * ft );
            workingInstance.bloomThreshold = Mathf.Lerp( whStartBT , maxBloomThreshold , ft * ft );
            SafeApplyToPipeline();
            yield return null;
        }

        wormholeAmount = 1f;
    }

    public IEnumerator WormHoleOut( float speed )
    {
        EnsureWorkingInstanceInitialized();

        if ( workingInstance == null ) {
            yield break;
        }

        float t = 1f;
        int run = ++whRun;

        while (t > 0f) {
            if ( run != whRun ) {
                yield break;
            }

            t = Mathf.Max( 0f , t - speed );
            wormholeAmount = t;
            float ft = t * t;
            workingInstance.chromaticAberrationIntensity = Mathf.Lerp( whStartCA , maxChromaticAberration , ft );
            workingInstance.lensDistortionIntensity = Mathf.Lerp( whStartLD , maxLensDistortion , ft * t );
            workingInstance.bloomIntensity = Mathf.Lerp( whStartBI , maxBloomIntensity , ft * ft * ft );
            workingInstance.bloomThreshold = Mathf.Lerp( whStartBT , maxBloomThreshold , ft * ft );
            SafeApplyToPipeline();
            yield return null;
        }

        wormholeAmount = 0f;
        whHolding = false;
    }


    // ----------------------------------------------------
    public void test()
    {
        Debug.Log( "hiiiiiiiii" );
    }
}