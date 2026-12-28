using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;

// Plop on the Flame Carrying : it gets dark, and only the torches + the bird light things up
// ( bigger when lit / carrying a flame ). Temple / terrain / skybox / post each have their own darkness
// ( 0 off, 1 pitch black ), all multiplied by `overall`, which fades in and out with the area.
// With an `area`, it fades in over fadeTime when the bird enters and back out when it leaves.
// Makes its own post processing volume ( FlameDarknessEffect ) while enabled, nothing to add to a profile.
// Works in edit mode too : on while the scene camera's in the area ( no bird there ), torches only.
[ExecuteAlways]
public class FlameDarkness : MonoBehaviour
{
    // how dark each one gets when fully on ( 0 off, 1 pitch black away from the flames ).
    // `overall` ( below ) is the one that shifts : fading in / out with the area, it multiplies all of these
    [Header( "Darkness ( each times overall )" )]
    [Range( 0 , 1 ) , UnityEngine.Serialization.FormerlySerializedAs( "materialStrength" ) , UnityEngine.Serialization.FormerlySerializedAs( "strength" )]
    public float templeStrength = 1;  // CanyonTempleShader
    [Range( 0 , 1 )]
    public float terrainStrength = 1; // Canyon terrain shader
    [Range( 0 , 1 )]
    public float skyboxStrength = 1;  // Canyon skybox shader
    [Range( 0 , 1 )]
    public float postStrength = 1;    // full screen post processing on top of everything

    // traced post processing : steps through the air to each pixel and adds up how close it gets to the
    // flames ( the same compute grid ), added on top : glowing air around the torches and the bird
    [Header( "Traced Post Processing ( additive , times overall )" )]
    [Range( 0 , 3 )]
    public float additiveStrength = 0;
    [Range( 0 , 1 ) , Tooltip( "Darkens the whole screen evenly ( 1 = black ) under the traced glow, so the glow lights it back up" )]
    public float darkeningStrength = 0;
    [Range( 1 , 64 )]
    public int   traceSteps       = 16;   // steps along each pixel's ray ( more = smoother, slower )
    public float traceMaxDistance = 200;  // how far out it looks
    public float traceDensity     = .02f; // how thick the glowing air is

    // how each pixel's ray start gets offset so the steps don't band
    public enum TraceJitter { Noise , Dither }
    [Tooltip( "Noise = interleaved gradient noise, Dither = 4x4 ordered ( Bayer ) pattern" )]
    public TraceJitter traceJitter        = TraceJitter.Noise;
    [Tooltip( "Shift the pattern every frame so it doesn't sit still on screen" )]
    public bool        traceJitterAnimate = true;

    // the glowing air comes and goes in drifting puffs instead of being smooth
    [Range( 0 , 1 ) , Tooltip( "0 = smooth glow, 1 = all puffs ( gaps with nothing in them )" )]
    public float   traceNoise      = .5f;
    public float   traceNoiseScale = .1f;                  // puffs per meter ( smaller = bigger puffs )
    public Vector3 traceNoiseSpeed = new( .3f , 1 , .2f ); // how the puffs drift ( meters a second, up like smoke )

    // the fog's falloff : each light's fog radius ( lit / unlit , scaled with the torch ) times the extension,
    // shaped by the same falloffPow / falloffMult as the surfaces
    [Tooltip( "Fog radius of a lit torch ( scales with the torch ). 0 = the torch's lit radius" )]
    public float fogLitFalloff = 0;
    [Tooltip( "Fog radius of an unlit torch ( scales with the torch ). 0 = the torch's unlit radius" )]
    public float fogUnlitFalloff = 0;
    [Tooltip( "How much fog an unlit torch makes ( 0 = none , 1 = as much as a lit one )" )]
    [Range( 0 , 1 )]
    public float fogUnlitStrength = 0;
    [Tooltip( "How much each torch's fog flickers ( size + brightness ), each on its own , out of step with its light" )]
    [Range( 0 , 1 )]
    public float fogFlicker = .3f;
    [Tooltip( "Every light's fog reaches this much further, just the fog ( 2 = twice as far ). Rebake the torch shadows after a big change" )]
    [Range( .1f , 5 ) , UnityEngine.Serialization.FormerlySerializedAs( "fogDistanceMultiplier" )]
    public float fogLightExtension = 1;

    // the old way , overrides all of the above while it's over 0 : every light's glow is gone this far out, whatever its radius
    [Tooltip( "Override : fog is gone this many meters from a light, the same for every light, its own pow below ( 0 = off , use the falloffs above )" )]
    public float fogFalloffDistance = 0;
    [Tooltip( "Only with the override : higher = the fog hugs the lights tighter ( 1 = straight line down to nothing at the distance )" )]
    public float fogFalloffPow = 2;
    [Tooltip( "The bird's light makes fog too. Off : it's right in front of the camera, so its fog fills the screen" )]
    public bool fogIncludesBird = false;

    // like the main fog ( FOG_EFFECT_POST_FINAL ) : extra where the light swaps between lit and shadowed ( FlameTorchShadows ),
    // so the shafts' edges show , and steps that grow further out so the rays reach further for the same steps
    [Tooltip( "Extra fog where a step goes from lit to shadowed ( or back ) : the edges of the light shafts. 0 = off" )]
    [Range( 0 , 20 ) , UnityEngine.Serialization.FormerlySerializedAs( "fogSwapExtra" )]
    public float fogLightToDarkSwap = 0;
    [Tooltip( "All the fog times this ( on top of additive strength )" )]
    [Range( 0 , 10 )]
    public float fogMultiplier = 1;
    [Tooltip( "0 = even steps , higher = short steps near the camera , long ones far out ( 1 = like the main fog )" )]
    public float traceStepGrowth = 0;

    [Header( "Area" )]
    [Tooltip( "Darkness fades in ( up to strength ) while the bird is inside this, out when it leaves. Empty = everywhere" )]
    public Collider area;
    public float fadeTime = 5;
    [Tooltip( "The camera jumping further than this in one frame ( a cut : a teleport , a cut scene , a shot ) : straight to dark / " +
              "light for wherever the bird is , no fade. 0 = always fades" )]
    public float cutDistance = 20;
    Vector3 lastCameraPosition;
    bool    hadCamera;

    [Range( 0 , 1 )]
    public float fade; // how far faded in right now, linear ( debug )

    [Range( 0 , 1 )]
    public float overall; // the eased fade every darkness gets multiplied by ( debug, it's driven by the area )

    // every extra torch lit ( the bottom ones ) : the lit torches' light spreads out till it fills everything,
    // then the darkness fades away . Lit before ( loaded a save ) : already gone
    [Header( "Clearing ( all the extra torches lit )" )]
    [Tooltip( "On : clears by itself over Clear Time once the last one's lit . Off : Cleared is animated ( the end cut scene's " +
              "timeline , hooked to TempleFlames' On All Extras Lit )" )]
    public bool clearByItself = false;
    [Tooltip( "Clear By Itself : seconds after the last one's lit before it starts ( let the cut scene camera get there )" )]
    public float clearDelay = 1;
    public float clearTime  = 8;
    [Tooltip( "How many times bigger the lit torches' light gets by the end" )]
    public float clearRadiusMultiplier = 20;
    [Range( 0 , 1 ) , Tooltip( "How far through clearing the darkness itself starts fading ( before that it's just the light spreading )" )]
    public float clearFadeStart = .5f;

    // cleared : no darkness , the torches ( same lights , same flicker ) make things brighter instead
    [Tooltip( "Cleared : how much brighter the torches make what they light ( 0 = no light at all once it's cleared )" )]
    public float clearedGlow = 1;
    [Tooltip( "Cleared : the lit torches' light this many times its lit radius ( the spread pulls back to this as the dark goes )" )]
    public float clearedRadiusMultiplier = 1.5f;
    [Range( 0 , 1 ) , Tooltip( "Cleared : how much each torch's light goes its own zucconi hue ( comes in at the very end )" )]
    public float clearedHue = .4f;
    [Tooltip( "How fast the hues drift round ( times round a second )" )]
    public float clearedHueSpeed = .03f;

    [Range( 0 , 1 ) , Tooltip( "How far it's cleared from around the flames : animate this in the cut scene ( or Clear By Itself " +
                               "drives it ) . Edit mode : drag it to see" )]
    public float cleared;

    bool  clearSet;     // worked out if it was already cleared ( first frame in play )
    bool  wasAllExtras; // all the extras lit last frame
    float clearStartTime = -1;

    // the Level Looks preview slider stands in for it while it's on ( -1 = off )
    public static float previewCleared = -1;
    float Cleared => previewCleared >= 0 ? previewCleared : cleared;

    float ClearSpread => Mathf.SmoothStep( 0 , 1 , Cleared );                                                  // the light spreading
    float ClearFade   => 1 - Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( clearFadeStart , 1 , Cleared ) ); // the darkness left

    // lit torches' radius : spreads out to Clear Radius Multiplier while there's dark left , pulls back to Cleared
    // Radius Multiplier as it goes ( so the cleared glow pools round the torches )
    float ClearRadiusScale => Mathf.Lerp( Mathf.Lerp( 1 , clearedRadiusMultiplier , ClearSpread ) , clearRadiusMultiplier , ClearSpread * ClearFade );

    void UpdateClearing()
    {
        if ( !Application.isPlaying || flames == null ) return; // ( edit mode : as the slider's set )

        bool all = flames.AllExtrasLit;

        // first frame : already done before , straight to cleared
        if ( !clearSet ) {
            clearSet = true;
            wasAllExtras = all;
            cleared = all ? 1 : 0;
        }

        if ( all && !wasAllExtras ) clearStartTime = Time.time; // just lit the last one
        wasAllExtras = all;

        if ( clearByItself ) {
            if ( clearStartTime >= 0 ) {
                cleared = Mathf.Clamp01( ( Time.time - clearStartTime - clearDelay ) / Mathf.Max( clearTime , .01f ) );
            }
        } else if ( all ) {
            // animated : only ever goes up ( the timeline putting it back when it stops doesn't bring the dark back )
            cleared = Mathf.Max( cleared , clearedMax );
            clearedMax = cleared;
        }
    }

    float clearedMax;

    [Header( "Softness" )]
    public int downsample = 4; // light worked out at screen size / this ( bigger = cheaper + softer )
    [Range( 0 , 8 )]
    public int blur = 3;       // blur passes over the light

    [Header( "Lights" )]
    public TempleFlames flames; // found in children if empty
    [Tooltip( "Every torch lights ( + fogs ) as if it were lit, whatever it really is ( for tuning )" )]
    public bool pretendAllLit;

    // both scale with the torch. Unlit ones still glow a little, so you can find them in the dark
    [UnityEngine.Serialization.FormerlySerializedAs( "torchLightRadius" )]
    public float litRadius   = 30;
    public float unlitRadius = 6;
    // the bird : lit while carrying a flame ( shrinking back to unlit as the flame runs out ),
    // unlit the rest of the time, a little glow so you can see where you are
    [UnityEngine.Serialization.FormerlySerializedAs( "carriedLightRadius" )]
    public float birdLitRadius = 20;
    [UnityEngine.Serialization.FormerlySerializedAs( "birdLightRadius" )]
    public float birdUnlitRadius = 8;
    [Tooltip( "The bird's light is this much bigger on the flame lit materials ( temple, terrain ) than in the post processing" )]
    public float materialBirdScale = 2;

    // how the light falls off from every light ( torches + bird ) : ( 1 - distance * mult / radius ) ^ pow
    [Tooltip( "Higher = the light drops off quicker near the light, a tighter bright middle ( 2 = how it was )" )]
    public float falloffPow  = 2;
    [Tooltip( "Higher = the light reaches less far ( 2 = half the radius ), lower = further ( 1 = the radius )" )]
    public float falloffMult = 1;
    [Tooltip( "The bird's light is this much brighter while on fire" )]
    public float birdLitBrightness = 3;
    [Tooltip( "Seconds for the bird's light to fade back to unlit once the fire goes out / runs down" )]
    public float birdFireFadeTime = 3;

    float birdFire; // the bird's light : jumps up with the fire, fades back slowly

    public Color lightColor         = new( 1 , .6f , .3f );
    public float lightIntensity     = 2;
    public float ambient            = 0;  // how much light everywhere ( 0 = pitch black at full strength )
    public float flicker            = .1f;
    public float flickerSpeed       = 3;

    // the cave way : every torch goes in a buffer, and a grid over the area keeps the 16 closest
    // to each cell, so there can be any number of torches ( FlameLightGrid.cginc reads it )
    [Header( "Lit Model ( the cave way )" )]
    [Tooltip( "Renderers under here using the main island shader get swapped to Canyon/CanyonTempleShader while this is on ( the Temple )" )]
    public Transform     litRoot;
    public Vector3Int    gridResolution = new( 16 , 8 , 16 );
    public ComputeShader gridBakeCompute; // empty = the cave's Resources/Shaders/Debug/BuildShardGrid

    // same layout as the cave's ShardLightData ( 12 floats, position first ) so its grid bake works on it
    struct FlameLightData
    {
        public Vector3 position;
        public float   amount;
        public Vector3 up;
        public float   radius;
        public Vector3 forward;
        public float   extra;
    }

    const int LightStride = 12 * sizeof(float);
    const int CellStride  = 16 * sizeof(uint);

    FlameLightData[] lightData;
    ComputeBuffer    lightBuffer;
    ComputeBuffer    gridBuffer;
    bool             needsBake;
    Vector3          gridMin;
    Vector3          gridCellSize;

    PostProcessVolume   volume;
    FlameDarknessEffect effect;

    private void OnEnable()
    {
        if ( flames == null ) {
            flames = GetComponentInChildren<TempleFlames>();
        }

        effect = ScriptableObject.CreateInstance<FlameDarknessEffect>();
        effect.enabled.Override( true );
        effect.strength.Override( 0 );
        effect.downsample.Override( downsample );
        effect.blur.Override( blur );
        effect.additive.Override( 0 );
        effect.darkening.Override( 0 );
        effect.traceSteps.Override( traceSteps );
        effect.traceMaxDistance.Override( traceMaxDistance );
        effect.traceDensity.Override( traceDensity );

        volume = PostProcessManager.instance.QuickVolume( VolumeLayer() , 100 , effect );

#if UNITY_EDITOR
        Camera.onPreCull += SceneViewOffPreCull;
        Camera.onPostRender += SceneViewOffPostRender;
#endif

        needsBake = true;
        SwapLitMaterials( true );

        // start already dark if we start inside the area ( light if outside ), instead of fading.
        // Loading an island, the bird only gets put in place once it arrives, so wait for that
        fade = 0;

        if ( Application.isPlaying && God.sceneController != null ) {
            God.sceneController.OnSceneLoadEvent.AddListener( SnapFade );

            if ( !God.sceneController.inLoadingTransition ) {
                SnapFade();
            }
        }

#if UNITY_EDITOR
        // the swapped materials are only for now : put the real ones back while the scene saves
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += OnSceneSaved;
        UnityEditor.EditorApplication.update += EditCameraWatch;
#endif
    }

#if UNITY_EDITOR
    void OnSceneSaving( UnityEngine.SceneManagement.Scene scene , string path ) => SwapLitMaterials( false );
    void OnSceneSaved( UnityEngine.SceneManagement.Scene scene ) => SwapLitMaterials( true );

    // edit mode : Update only runs when something changes, not when the scene camera flies about,
    // so watch the camera and nudge an Update when it goes in / out of the area
    bool editWasInside;

    void EditCameraWatch()
    {
        if ( Application.isPlaying || this == null ) {
            return;
        }

        bool inside = EditCameraInside();

        if ( inside != editWasInside ) {
            editWasInside = inside;
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        }
    }
#endif

    // edit mode : the scene view's camera ( the one you're flying about ), or the main camera if there's no scene view
    bool EditCameraInside()
    {
        if ( area == null ) {
            return true;
        }

        Camera cam = null;

#if UNITY_EDITOR
        var sceneView = UnityEditor.SceneView.lastActiveSceneView;
        cam = sceneView != null ? sceneView.camera : null;
#endif

        if ( cam == null ) {
            cam = Camera.main;
        }

        return cam != null && InArea( cam.transform.position );
    }

    // straight to dark / light for wherever the bird is now, no fade
    public void SnapFade()
    {
        fade = area == null || !Application.isPlaying || ( God.wren != null && InArea( God.wren.transform.position ) ) ? 1 : 0;
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= OnSceneSaved;
        UnityEditor.EditorApplication.update -= EditCameraWatch;
        Camera.onPreCull -= SceneViewOffPreCull;
        Camera.onPostRender -= SceneViewOffPostRender;
#endif

        if ( Application.isPlaying && God.sceneController != null ) {
            God.sceneController.OnSceneLoadEvent.RemoveListener( SnapFade );
        }

        if ( volume != null ) {
            RuntimeUtilities.DestroyVolume( volume , true , true );
            volume = null;
        }

        SwapLitMaterials( false );

        lightBuffer?.Release();
        gridBuffer?.Release();
        lightBuffer = null;
        gridBuffer = null;
        lightData = null;

        Shader.SetGlobalInt( "_FlameLightCount" , 0 );
        Shader.SetGlobalFloat( "_FlameDarknessStrength" , 0 );
        Shader.SetGlobalFloat( "_FlameTerrainDarkness" , 0 );
        Shader.SetGlobalFloat( "_FlameSkyboxDarkness" , 0 );
        Shader.SetGlobalFloat( "_FlameGlow" , 0 );
        Shader.SetGlobalFloat( "_FlameGlowHue" , 0 );
    }

    // the layer the camera's PostProcessLayer looks for volumes on
    int VolumeLayer()
    {
        var cam = Application.isPlaying ? God.camera : Camera.main; // no God in edit mode
        var layer = cam != null ? cam.GetComponent<PostProcessLayer>() : null;

        if ( layer != null ) {
            int mask = layer.volumeLayer.value;

            for ( int i = 0; i < 32; i++ ) {
                if ( ( mask & ( 1 << i ) ) != 0 ) {
                    return i;
                }
            }
        }

        return gameObject.layer;
    }

    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "FlameDarkness.Update" , "World" );
#if UNITY_EDITOR
    // a Scene view with Post Processing off ( its effects menu ) : no darkness / glow in it either , even though that's
    // in the materials , not the post . Just for its render : put back after , for the Game view
    static readonly string[] sceneViewOffGlobals = { "_FlameDarknessStrength" , "_FlameTerrainDarkness" , "_FlameSkyboxDarkness" , "_FlameGlow" };
    readonly float[] sceneViewOffSaved = new float[4];
    Camera sceneViewOffCamera;

    void SceneViewOffPreCull( Camera cam )
    {
        if ( cam.cameraType != CameraType.SceneView ) return;

        foreach (UnityEditor.SceneView sv in UnityEditor.SceneView.sceneViews) {
            if ( sv.camera != cam || sv.sceneViewState.imageEffectsEnabled ) continue;

            for ( int i = 0; i < sceneViewOffGlobals.Length; i++ ) {
                sceneViewOffSaved[i] = Shader.GetGlobalFloat( sceneViewOffGlobals[i] );
                Shader.SetGlobalFloat( sceneViewOffGlobals[i] , 0 );
            }

            sceneViewOffCamera = cam;
            return;
        }
    }

    void SceneViewOffPostRender( Camera cam )
    {
        if ( cam != sceneViewOffCamera ) return;

        for ( int i = 0; i < sceneViewOffGlobals.Length; i++ ) Shader.SetGlobalFloat( sceneViewOffGlobals[i] , sceneViewOffSaved[i] );
        sceneViewOffCamera = null;
    }
#endif

    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();
        // fade in while the bird is in the area, out when it leaves
        // ( edit mode : on / off straight away with whether the camera's in the area )
        if ( Application.isPlaying ) {
            bool inside = area == null || ( God.wren != null && InArea( God.wren.transform.position ) );
            fade = Mathf.MoveTowards( fade , inside ? 1 : 0 , Time.deltaTime / Mathf.Max( .01f , fadeTime ) );

            // the camera cut : already there
            var cam = God.camera;
            if ( cam != null ) {
                Vector3 p = cam.transform.position;
                if ( hadCamera && cutDistance > 0 && ( p - lastCameraPosition ).sqrMagnitude > cutDistance * cutDistance ) {
                    fade = inside ? 1 : 0;
                }

                lastCameraPosition = p;
                hadCamera = true;
            }
        } else {
            fade = EditCameraInside() ? 1 : 0;
        }

        UpdateClearing();
        float areaFade = Mathf.SmoothStep( 0 , 1 , fade );
        overall = areaFade * ClearFade;

        // cleared : the brighter light instead , hues at the very end ( only in the area too )
        Shader.SetGlobalFloat( "_FlameGlow" , clearedGlow * ClearSpread * areaFade );
        Shader.SetGlobalFloat( "_FlameGlowHue" , clearedHue * Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( .8f , 1 , Cleared ) ) );
        Shader.SetGlobalFloat( "_FlameGlowHueSpeed" , clearedHueSpeed );

        if ( effect != null ) {
            effect.strength.value = postStrength * overall;
            effect.downsample.value = downsample;
            effect.blur.value = blur;
            effect.additive.value = additiveStrength * fogMultiplier * overall;
            effect.darkening.value = darkeningStrength * overall;
            effect.traceSteps.value = traceSteps;
            effect.traceMaxDistance.value = traceMaxDistance;
            effect.traceDensity.value = traceDensity;
        }

        // torches : all of them in the buffer ( lit / unlit radius, flicker ), the grid only when they change
        int count = flames != null ? flames.torches.Count : 0;
        EnsureBuffers( count );

        for ( int i = 0; i < count; i++ ) {
            var d = new FlameLightData { up = Vector3.up };

            if ( flames.torches[i] != null ) {
                bool isLit = pretendAllLit || ( i < flames.lit.Count && flames.lit[i] );

                // edit mode : a flame switched on in the scene counts as lit too ( what you see is what lights )
                if ( !Application.isPlaying && i < flames.flames.Count && flames.flames[i] != null && flames.flames[i].activeInHierarchy ) {
                    isLit = true;
                }

                d.position = flames.TorchCenter( i );
                // ( a First Torch coming in : grows from unlit to lit with it )
                d.radius = ( isLit ? Mathf.Lerp( unlitRadius , litRadius * ClearRadiusScale , flames.TorchLight( i ) ) : unlitRadius ) * flames.TorchScale( i ) * Flicker( i );
                d.amount = Flicker( i + 500 ); // brightness flickers too, out of step with the size

                // its fog radius ( 0 = the light's own radius ) + how much fog ( unlit ones barely any ),
                // each flickering on its own ( fogFlicker ), out of step with the light
                float fogFalloff = isLit ? fogLitFalloff : fogUnlitFalloff;
                d.extra = fogFalloff > 0 ? fogFalloff * flames.TorchScale( i ) * Flicker( i + 1000 , fogFlicker ) : 0;
                d.forward = new Vector3( ( isLit ? 1 : fogUnlitStrength ) * Flicker( i + 1500 , fogFlicker ) , 0 , 0 );
            } else {
                d.position = Vector3.one * 1e6f; // gone : far away and off
            }

            lightData[i] = d;
        }

        lightBuffer.SetData( lightData );

        if ( needsBake ) {
            BakeGrid( count );
        }

        // the bird : one light of its own, it moves too much for the grid
        var bird = Vector4.zero;

        if ( Application.isPlaying && God.wren != null ) {
            float onFire = flames != null && flames.wrenCarryingFlame ? Mathf.Clamp01( flames.fireValue ) : 0;

            // straight up when it catches, slowly back down after
            birdFire = onFire > birdFire ? onFire : Mathf.MoveTowards( birdFire , onFire , Time.deltaTime / Mathf.Max( birdFireFadeTime , .001f ) );

            float radius = Mathf.Lerp( birdUnlitRadius , birdLitRadius , birdFire ) * Flicker( 98 );
            Vector3 p = God.wren.transform.position;
            bird = new Vector4( p.x , p.y , p.z , radius );
        }

        Shader.SetGlobalBuffer( "_FlameLightBuffer" , lightBuffer );
        Shader.SetGlobalBuffer( "_FlameGridBuffer" , gridBuffer );
        Shader.SetGlobalInt( "_FlameLightCount" , count );
        Shader.SetGlobalVector( "_FlameGridMin" , gridMin );
        Shader.SetGlobalVector( "_FlameGridCellSize" , gridCellSize );
        Shader.SetGlobalVector( "_FlameGridResolution" , new Vector4( gridResolution.x , gridResolution.y , gridResolution.z , 0 ) );
        Shader.SetGlobalVector( "_FlameBirdLight" , bird );
        Shader.SetGlobalColor( "_FlameLightColor" , lightColor * lightIntensity );
        Shader.SetGlobalFloat( "_FlameAmbient" , ambient );
        Shader.SetGlobalFloat( "_FlameDarknessStrength" , templeStrength * overall );
        Shader.SetGlobalFloat( "_FlameTerrainDarkness" , terrainStrength * overall );
        Shader.SetGlobalFloat( "_FlameSkyboxDarkness" , skyboxStrength * overall );
        Shader.SetGlobalFloat( "_FlameMaterialBirdScale" , materialBirdScale );
        Shader.SetGlobalFloat( "_FlameBirdBrightness" , Mathf.Lerp( 1 , birdLitBrightness , birdFire ) * Flicker( 598 ) );
        Shader.SetGlobalFloat( "_FlameFalloffPow" , Mathf.Max( falloffPow , .01f ) );
        Shader.SetGlobalFloat( "_FlameFalloffMult" , Mathf.Max( falloffMult , .01f ) );
        Shader.SetGlobalFloat( "_FlameTraceNoise" , traceNoise );
        Shader.SetGlobalVector( "_FlameTraceJitter" , new Vector4( (int)traceJitter , traceJitterAnimate ? Time.frameCount % 1024 : 0 , 0 , 0 ) );
        Shader.SetGlobalFloat( "_FlameFogFalloffDistance" , Mathf.Max( fogFalloffDistance , 0 ) );
        Shader.SetGlobalFloat( "_FlameFogFalloffPow" , fogFalloffPow );
        Shader.SetGlobalFloat( "_FlameFogBird" , fogIncludesBird ? 1 : 0 );
        Shader.SetGlobalFloat( "_FlameFogSwapExtra" , Mathf.Max( fogLightToDarkSwap , 0 ) );
        Shader.SetGlobalFloat( "_FlameFogDistanceMult" , Mathf.Max( fogLightExtension , .01f ) );
        Shader.SetGlobalFloat( "_FlameTraceStepGrowth" , Mathf.Max( traceStepGrowth , 0 ) );
        Shader.SetGlobalVector( "_FlameTraceNoiseScaleSpeed" , new Vector4( traceNoiseSpeed.x , traceNoiseSpeed.y , traceNoiseSpeed.z , traceNoiseScale ) );
    }


    /*
        Light grid ( the cave's ShardToggleGroup way )
    */

    void EnsureBuffers( int count )
    {
        int size = Mathf.Max( 1 , count );

        if ( lightBuffer == null || lightData == null || lightData.Length != size ) {
            lightBuffer?.Release();
            lightBuffer = new ComputeBuffer( size , LightStride );
            lightData = new FlameLightData[size];
            needsBake = true;
        }

        int cells = Mathf.Max( 1 , gridResolution.x * gridResolution.y * gridResolution.z );

        if ( gridBuffer == null || gridBuffer.count != cells ) {
            gridBuffer?.Release();
            gridBuffer = new ComputeBuffer( cells , CellStride );
            needsBake = true;
        }
    }

    // bakes on the next frame ( play mode : the grid lives while this is on )
    [EasyButtons.Button( "Rebake Light Grid" )]
    [ContextMenu( "Rebake Light Grid" )]
    public void RebakeLightGrid()
    {
        needsBake = true;
    }

    // which 16 torches are closest to each cell. Torches don't move, so only when they change
    void BakeGrid( int count )
    {
        needsBake = false;

        if ( count == 0 ) {
            return;
        }

        if ( gridBakeCompute == null ) {
            gridBakeCompute = Resources.Load<ComputeShader>( "Shaders/Debug/BuildShardGrid" );
        }

        // over the lit model + every torch
        var bounds = new Bounds( lightData[0].position , Vector3.one );

        for ( int i = 1; i < count; i++ ) {
            bounds.Encapsulate( lightData[i].position );
        }

        if ( litRoot != null ) {
            foreach (var r in litRoot.GetComponentsInChildren<Renderer>()) {
                bounds.Encapsulate( r.bounds );
            }
        }

        gridResolution = Vector3Int.Max( gridResolution , Vector3Int.one );
        gridMin = bounds.min;
        gridCellSize = new Vector3(
            Mathf.Max( .01f , bounds.size.x ) / gridResolution.x ,
            Mathf.Max( .01f , bounds.size.y ) / gridResolution.y ,
            Mathf.Max( .01f , bounds.size.z ) / gridResolution.z );

        int kernel = gridBakeCompute.FindKernel( "BakeGrid" );

        gridBakeCompute.SetBuffer( kernel , "_ShardBuffer" , lightBuffer );
        gridBakeCompute.SetBuffer( kernel , "_ShardGridBuffer" , gridBuffer );
        gridBakeCompute.SetInt( "_ShardBuffer_COUNT" , count );
        gridBakeCompute.SetInts( "_GridResolution" , gridResolution.x , gridResolution.y , gridResolution.z );
        gridBakeCompute.SetVector( "_GridMin" , gridMin );
        gridBakeCompute.SetVector( "_GridCellSize" , gridCellSize );

        gridBakeCompute.Dispatch( kernel ,
            Mathf.CeilToInt( gridResolution.x / 4f ) ,
            Mathf.CeilToInt( gridResolution.y / 4f ) ,
            Mathf.CeilToInt( gridResolution.z / 4f ) );
    }


    /*
        The temple onto the flame lit shader while we're on ( copies of its materials, put back after )
    */

    const string IslandShaderName = "Quill/quillMainIslandShader";
    const string LitShaderName    = "Canyon/CanyonTempleShader";

    readonly System.Collections.Generic.List<(Renderer renderer, Material[] materials)> swappedRenderers = new();
    readonly System.Collections.Generic.Dictionary<Material , Material> litCopies = new();

    void SwapLitMaterials( bool on )
    {
        if ( on ) {
            if ( litRoot == null ) {
                return;
            }

            var litShader = Shader.Find( LitShaderName );

            if ( litShader == null ) {
                Debug.LogWarning( "[FlameDarkness] Can't find " + LitShaderName , this );
                return;
            }

            foreach (var r in litRoot.GetComponentsInChildren<Renderer>( true )) {
                var mats = r.sharedMaterials;
                bool any = false;

                for ( int i = 0; i < mats.Length; i++ ) {
                    if ( mats[i] == null || mats[i].shader.name != IslandShaderName ) {
                        continue;
                    }

                    if ( !litCopies.TryGetValue( mats[i] , out var copy ) ) {
                        // never saved ( edit mode puts the real ones back before the scene saves )
                        copy = new Material( mats[i] ) { shader = litShader , name = mats[i].name + " (Flame Lit)" , hideFlags = HideFlags.DontSave };
                        litCopies[mats[i]] = copy;
                    }

                    mats[i] = copy;
                    any = true;
                }

                if ( any ) {
                    swappedRenderers.Add( ( r , r.sharedMaterials ) );
                    r.sharedMaterials = mats;
                }
            }
        } else {
            foreach (var (r, original) in swappedRenderers) {
                if ( r != null ) {
                    r.sharedMaterials = original;
                }
            }

            swappedRenderers.Clear();

            foreach (var copy in litCopies.Values) {
                if ( Application.isPlaying ) {
                    Destroy( copy );
                } else {
                    DestroyImmediate( copy );
                }
            }

            litCopies.Clear();
        }
    }

    // inside the area collider ( box / sphere / capsule / convex mesh : ClosestPoint is the point itself when inside )
    bool InArea( Vector3 p )
    {
        return ( area.ClosestPoint( p ) - p ).sqrMagnitude < .0001f;
    }

    // each light its own : its own place in the noise, its own speed ( .7 - 1.3x ), plus a faster
    // second wobble on top, so no two lights pulse together
    float Flicker( int id ) => Flicker( id , flicker );

    float Flicker( int id , float amount )
    {
        float rand  = Mathf.Abs( Mathf.Sin( id * 12.9898f + 1.7f ) * 43758.5453f ) % 1;
        float t     = Time.time * flickerSpeed * ( .7f + .6f * rand ) + id * 31.7f;
        float noise = Mathf.PerlinNoise( t , id * 7.3f ) * .7f + Mathf.PerlinNoise( t * 2.9f , id * 7.3f + 50 ) * .3f;

        return Mathf.Max( 0 , 1 + ( noise - .5f ) * 2 * amount );
    }
}
