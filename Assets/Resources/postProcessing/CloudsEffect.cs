using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using RenderTargetIdentifier = UnityEngine.Rendering.RenderTargetIdentifier;

/*

    Volumetric clouds you can fly through : a layer of them between Bottom and Top ( + an optional low fog layer ) ,
    marched from the camera every frame into a smaller buffer and laid over the scene. Clouds.shader says how.

    The noise it marches through is baked by Bird Island/Misc/Generate Cloud Noise ( Resources/postProcessing/Clouds ).
    Lit by the scene's sun ( RenderSettings.sun , or the first directional light ).

    Set from PostParameters like the other effects. Runs before the stack , so bloom and the tonemapper see it.

*/
[Serializable]
[PostProcess( typeof( CloudsEffectRenderer ) , PostProcessEvent.BeforeStack , "Custom/Clouds" )]
public sealed class CloudsEffect : PostProcessEffectSettings
{
    [Header( "Shape" )]
    [Tooltip( "World height the cloud layer starts at" )]
    public FloatParameter Bottom = new() { value = 400f };

    [Tooltip( "World height it ends at" )]
    public FloatParameter Top = new() { value = 1200f };

    [Range( 0f , 1f ) , Tooltip( "How much of the sky's cloud" )]
    public FloatParameter Coverage = new() { value = .5f };

    [Range( 0f , 1f ) , Tooltip( "How much the coverage drifts over the map" )]
    public FloatParameter CoverageVariation = new() { value = .4f };

    [Tooltip( "Metres across one patch of that drift" )]
    public FloatParameter CoverageSize = new() { value = 8000f };

    [Range( 0f , 1f ) , Tooltip( "0 = stratus ( flat ) , .5 = stratocumulus , 1 = cumulus ( tall , round topped )" )]
    public FloatParameter CloudType = new() { value = .7f };

    [Tooltip( "Metres across the base shape's noise" )]
    public FloatParameter ShapeSize = new() { value = 3000f };

    [Tooltip( "Metres across the detail that eats the edges" )]
    public FloatParameter DetailSize = new() { value = 400f };

    [Range( 0f , 1f ) , Tooltip( "How much the detail eats" )]
    public FloatParameter DetailStrength = new() { value = .35f };

    [Tooltip( "How fast they go thick past their edge. 1 = soft and misty , higher = solid , puffy things to fly around" )]
    public FloatParameter Solidity = new() { value = 1f };

    [Range( 0f , .9f ) , Tooltip( "Cuts the faint haze between clouds , so there's clear air between them" )]
    public FloatParameter ClearAir = new() { value = 0f };

    [Range( 1f , 8f ) , Tooltip( "Rows of clouds stacked inside the layer : more = cloud above and below you , not just around" )]
    public FloatParameter Tiers = new() { value = 1f };

    [Range( 0f , 1f ) , Tooltip( "1 = the clouds' shape alone decides where they are at every height : all around you , not in rows" )]
    public FloatParameter Fill = new() { value = 0f };

    [Tooltip( "Metres a second" )]
    public Vector3Parameter Wind = new() { value = new Vector3( 8 , 0 , 3 ) };

    [Header( "Fog Layer" )]
    [Tooltip( "A second , low , flat layer : fog banks to fly over and through" )]
    public BoolParameter FogLayer = new() { value = false };

    public FloatParameter FogBottom = new() { value = 0f };
    public FloatParameter FogTop = new() { value = 120f };

    [Range( 0f , 1f )]
    public FloatParameter FogCoverage = new() { value = .6f };

    [Tooltip( "Its density against the clouds'" )]
    public FloatParameter FogDensity = new() { value = .5f };

    [Header( "Light" )]
    [Tooltip( "How thick they are ( per metre ). Higher = more solid" )]
    public FloatParameter Density = new() { value = .02f };

    [Range( 0f , 1f ) , Tooltip( "How much they shade everything that receives the sun's shadows . 0 = not at all" )]
    public FloatParameter GroundShadow = new() { value = 0f };

    [Tooltip( "Metres from the camera the clouds cast shadows ( on the ground and in the fog ) . Closer = sharper edges" )]
    public FloatParameter ShadowDistance = new() { value = 1500f };

    public ColorParameter SunTint = new() { value = Color.white };

    public FloatParameter SunIntensity = new() { value = 1f };

    [Tooltip( "The ambient at the bottom of the layer" )]
    public ColorParameter AmbientBottom = new() { value = new Color( .25f , .3f , .4f ) };

    [Tooltip( "The ambient at the top" )]
    public ColorParameter AmbientTop = new() { value = new Color( .6f , .7f , .85f ) };

    [Range( 0f , .99f ) , Tooltip( "How forward the light scatters ( the silver lining toward the sun )" )]
    public FloatParameter PhaseForward = new() { value = .6f };

    [Range( -.99f , 0f ) , Tooltip( "How much bounces back toward the sun" )]
    public FloatParameter PhaseBack = new() { value = -.3f };

    [Range( 0f , 1f ) , Tooltip( "Forward ( 0 ) to back ( 1 )" )]
    public FloatParameter PhaseBlend = new() { value = .3f };

    [Range( 0f , 1f ) , Tooltip( "The dark edges when you look away from the sun" )]
    public FloatParameter Powder = new() { value = .6f };

    [Header( "Quality" )]
    [Range( 1 , 4 ) , Tooltip( "1 = full resolution , 2 = half , 4 = quarter" )]
    public IntParameter Downsample = new() { value = 2 };

    [Range( 16 , 256 ) , Tooltip( "Most steps a ray takes" )]
    public IntParameter Steps = new() { value = 96 };

    [Tooltip( "Metres per step , near the camera ( it doubles further off , so the steps reach Max Distance )" )]
    public FloatParameter StepSize = new() { value = 12f };

    [Range( 1 , 6 ) , Tooltip( "Samples toward the sun" )]
    public IntParameter LightSteps = new() { value = 6 };

    [Tooltip( "Metres between them" )]
    public FloatParameter LightStepSize = new() { value = 40f };

    [Tooltip( "Metres : nothing past this" )]
    public FloatParameter MaxDistance = new() { value = 20000f };

    [Tooltip( "Metres : clouds fade in over this far from the camera , so flying through isn't a white screen . 0 = never fade" )]
    public FloatParameter NearFade = new() { value = 0f };

    [Range( 1f , 8f ) , Tooltip( "This many times finer steps right by you , easing back to normal by Near Detail Distance" )]
    public FloatParameter NearDetail = new() { value = 4f };

    [Tooltip( "Metres : how far the finer near steps reach" )]
    public FloatParameter NearDetailDistance = new() { value = 300f };

    [Range( 0f , 1f ) , Tooltip( "Starts each frame's steps a different fraction in , so Temporal can average them smooth. 1 with Temporal on" )]
    public FloatParameter Jitter = new() { value = 1f };

    [Tooltip( "Blends in the last frames' clouds ( found again where they were ) : smooth , steady clouds as you move" )]
    public BoolParameter Temporal = new() { value = true };

    [Range( 0f , .98f ) , Tooltip( "How much of the last frames to keep. Higher = smoother , but slower to catch up" )]
    public FloatParameter TemporalBlend = new() { value = .9f };

    [Header( "Distant Clouds" )]
    [Tooltip( "The same clouds out past Max Distance , in the sky only : cheap , like a skybox of them" )]
    public BoolParameter Distant = new() { value = false };

    [Tooltip( "Metres : how far the distant clouds go" )]
    public FloatParameter DistantDistance = new() { value = 80000 };

    [Range( 4 , 64 ) , Tooltip( "Samples for them" )]
    public IntParameter DistantSteps = new() { value = 16 };

    [Header( "Snow Lighting" )]
    [Range( 0f , 1f ) , Tooltip( "0 = the physical light , 1 = the mountain snow's lighting ( banded ramp , rim , zucconi ) in your colours" )]
    public FloatParameter SnowLighting = new() { value = 0 };

    [Tooltip( "The shade side" )]
    public ColorParameter ShadeLow = new() { value = new Color( .35f , .2f , .5f ) };

    [Tooltip( "The lit side" )]
    public ColorParameter ShadeHigh = new() { value = new Color( 1f , .8f , .88f ) };

    [Tooltip( "The rim and the sun's reflection" )]
    public ColorParameter RimColor = new() { value = new Color( 1f , .6f , .8f ) };

    public FloatParameter RimStrength = new() { value = 1 };

    [Range( 0f , 1f ) , Tooltip( "Rainbow in the rim and on the thin edges" )]
    public FloatParameter Zucconi = new() { value = .3f };

    [Tooltip( "How fast the rainbow runs through the cloud" )]
    public FloatParameter ZucconiScale = new() { value = 1 };

    [Tooltip( "Bands in the light , like the snow. 0 = smooth" )]
    public FloatParameter ShadeSteps = new() { value = 6 };

    [Tooltip( "Metres : the bands ease out past this ( out to twice it ) , so far haze doesn't stripe along the horizon . 0 = bands everywhere" )]
    public FloatParameter ShadeStepsDistance = new() { value = 2000 };

    [Range( 0f , 4f ) , Tooltip( "A fine bump pressed into the clouds' surface from the detail noise , like the snow's normal map . 0 = smooth" )]
    public FloatParameter Texture = new() { value = 0 };

    [Tooltip( "Metres : how big the texture's bumps are" )]
    public FloatParameter TextureSize = new() { value = 60 };
    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Density.value > 0f && SystemInfo.supports3DTextures;
    }
}

public sealed class CloudsEffectRenderer : PostProcessEffectRenderer<CloudsEffect>
{
    static readonly int CloudTexId = Shader.PropertyToID( "_CloudTex" );
    static readonly int CurrentId  = Shader.PropertyToID( "_CloudCurrent" );
    static readonly int DepthId    = Shader.PropertyToID( "_CloudDepth" );

    // each camera its own history ( the scene view's and the game's don't mix )
    class History
    {
        public RenderTexture[] rt = new RenderTexture[ 2 ];
        public int             index;
        public Matrix4x4       prevVP;
        public Vector3         prevCamPos;
        public bool            valid;
        public int             frame;
    }

    readonly System.Collections.Generic.Dictionary<Camera , History> histories = new();

    static Texture3D shapeTex , detailTex;
    static Light     sun;
    static int       lastSunSearch = -999;

    Vector3 windOffset;
    int     lastFrame = -1;

    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {
        if ( shapeTex == null ) shapeTex = Resources.Load<Texture3D>( "postProcessing/Clouds/CloudShape" );
        if ( detailTex == null ) detailTex = Resources.Load<Texture3D>( "postProcessing/Clouds/CloudDetail" );
        if ( shapeTex == null || detailTex == null ) {
            context.command.BlitFullscreenTriangle( context.source , context.destination );
            return;
        }

        // the wind adds up , so changing it doesn't jump the clouds
        if ( Time.frameCount != lastFrame ) {
            lastFrame = Time.frameCount;
            windOffset -= settings.Wind.value * Time.deltaTime;
        }

        if ( ( sun == null || !sun.isActiveAndEnabled ) && Time.frameCount - lastSunSearch > 60 ) {
            lastSunSearch = Time.frameCount;
            sun = FindSun();
        }

        // ( from the next frame : the sun's shadows are drawn before this )
        CloudShadows.Set( sun , settings.ShadowDistance.value );
        if ( settings.GroundShadow.value > 0 ) CloudShadows.Want( context.camera , settings.GroundShadow.value );

        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/Clouds" ) );
        var p     = sheet.properties;
        var cam   = context.camera;

        // the clouds' settings go out as globals , so the sky ( Islands/Mountain/Skybox ) is made of the same clouds .
        // ( only what's this camera's own goes on the sheet )
        Shader.SetGlobalTexture( "_CloudShapeTex" , shapeTex );
        Shader.SetGlobalTexture( "_CloudDetailTex" , detailTex );

        // the rays from the frustum and the camera's rotation alone : inverting the whole view projection ( far plane ,
        // world position and all ) loses precision , differently each time the camera moves , and every ray wobbles
        var proj = cam.projectionMatrix;
        p.SetMatrix( "_CloudCamToWorld" , Matrix4x4.Rotate( cam.transform.rotation ) * Matrix4x4.Scale( new Vector3( 1 , 1 , -1 ) ) );
        p.SetVector( "_CloudFrustum" , new Vector4( proj.m00 , proj.m11 , proj.m02 , proj.m12 ) );
        p.SetVector( "_CloudCamPos" , cam.transform.position );
        p.SetVector( "_CloudCamForward" , cam.transform.forward );

        Shader.SetGlobalFloat( "_CloudBottom" , settings.Bottom.value );
        Shader.SetGlobalFloat( "_CloudTop" , Mathf.Max( settings.Top.value , settings.Bottom.value + 1 ) );
        Shader.SetGlobalFloat( "_CloudCoverage" , settings.Coverage.value );
        Shader.SetGlobalFloat( "_CloudCoverageVariation" , settings.CoverageVariation.value );
        Shader.SetGlobalFloat( "_CloudCoverageScale" , 1f / Mathf.Max( 1 , settings.CoverageSize.value ) );
        Shader.SetGlobalFloat( "_CloudType" , settings.CloudType.value );
        Shader.SetGlobalFloat( "_CloudDensity" , settings.Density.value );
        Shader.SetGlobalFloat( "_CloudShapeScale" , Mathf.Max( 1 , settings.ShapeSize.value ) );
        Shader.SetGlobalFloat( "_CloudDetailScale" , Mathf.Max( 1 , settings.DetailSize.value ) );
        Shader.SetGlobalFloat( "_CloudDetailStrength" , settings.DetailStrength.value );
        Shader.SetGlobalVector( "_CloudWindOffset" , windOffset );
        Shader.SetGlobalFloat( "_CloudSolidity" , Mathf.Max( .01f , settings.Solidity.value ) );
        Shader.SetGlobalFloat( "_CloudClearAir" , Mathf.Clamp( settings.ClearAir.value , 0 , .9f ) );
        Shader.SetGlobalFloat( "_CloudTiers" , Mathf.Max( 1 , settings.Tiers.value ) );
        Shader.SetGlobalFloat( "_CloudFill" , settings.Fill.value );

        Shader.SetGlobalFloat( "_CloudFogLayer" , settings.FogLayer.value ? 1 : 0 );
        Shader.SetGlobalFloat( "_CloudFogBottom" , settings.FogBottom.value );
        Shader.SetGlobalFloat( "_CloudFogTop" , Mathf.Max( settings.FogTop.value , settings.FogBottom.value + 1 ) );
        Shader.SetGlobalFloat( "_CloudFogCoverage" , settings.FogCoverage.value );
        Shader.SetGlobalFloat( "_CloudFogDensity" , settings.FogDensity.value );

        Vector3 sunDir   = sun != null ? -sun.transform.forward : new Vector3( .3f , .8f , .5f ).normalized;
        Color   sunColor = ( sun != null ? sun.color.linear * sun.intensity : Color.white ) * settings.SunTint.value.linear * settings.SunIntensity.value;
        Shader.SetGlobalVector( "_CloudSunDir" , sunDir );
        Shader.SetGlobalVector( "_CloudSunColor" , sunColor );
        Shader.SetGlobalVector( "_CloudAmbientBottom" , settings.AmbientBottom.value.linear );
        Shader.SetGlobalVector( "_CloudAmbientTop" , settings.AmbientTop.value.linear );
        Shader.SetGlobalFloat( "_CloudPhaseForward" , settings.PhaseForward.value );
        Shader.SetGlobalFloat( "_CloudPhaseBack" , settings.PhaseBack.value );
        Shader.SetGlobalFloat( "_CloudPhaseBlend" , settings.PhaseBlend.value );
        Shader.SetGlobalFloat( "_CloudPowder" , settings.Powder.value );

        Shader.SetGlobalFloat( "_CloudSteps" , settings.Steps.value );
        Shader.SetGlobalFloat( "_CloudStepSize" , Mathf.Max( .1f , settings.StepSize.value ) );
        Shader.SetGlobalFloat( "_CloudLightSteps" , settings.LightSteps.value );
        Shader.SetGlobalFloat( "_CloudLightStepSize" , Mathf.Max( .1f , settings.LightStepSize.value ) );
        Shader.SetGlobalFloat( "_CloudMaxDistance" , Mathf.Max( 1 , settings.MaxDistance.value ) );
        Shader.SetGlobalFloat( "_CloudNearFade" , settings.NearFade.value );
        Shader.SetGlobalFloat( "_CloudNearDetail" , settings.NearDetail.value );
        Shader.SetGlobalFloat( "_CloudNearDetailDistance" , settings.NearDetailDistance.value );
        Shader.SetGlobalFloat( "_CloudJitter" , settings.Jitter.value );

        Shader.SetGlobalFloat( "_CloudDistant" , settings.Distant.value ? 1 : 0 );
        Shader.SetGlobalFloat( "_CloudDistantDistance" , Mathf.Max( settings.MaxDistance.value + 1 , settings.DistantDistance.value ) );
        Shader.SetGlobalFloat( "_CloudDistantSteps" , settings.DistantSteps.value );
        Shader.SetGlobalFloat( "_CloudSnowLighting" , settings.SnowLighting.value );
        Shader.SetGlobalVector( "_CloudShadeLow" , settings.ShadeLow.value.linear );
        Shader.SetGlobalVector( "_CloudShadeHigh" , settings.ShadeHigh.value.linear );
        Shader.SetGlobalVector( "_CloudRimColor" , settings.RimColor.value.linear );
        Shader.SetGlobalFloat( "_CloudRimStrength" , settings.RimStrength.value );
        Shader.SetGlobalFloat( "_CloudZucconi" , settings.Zucconi.value );
        Shader.SetGlobalFloat( "_CloudZucconiScale" , settings.ZucconiScale.value );
        Shader.SetGlobalFloat( "_CloudShadeSteps" , Mathf.Max( 0 , settings.ShadeSteps.value ) );
        Shader.SetGlobalFloat( "_CloudShadeStepsDistance" , Mathf.Max( 0 , settings.ShadeStepsDistance.value ) );
        Shader.SetGlobalFloat( "_CloudTexture" , Mathf.Max( 0 , settings.Texture.value ) );
        Shader.SetGlobalFloat( "_CloudTextureSize" , settings.TextureSize.value );
        Shader.SetGlobalFloat( "_CloudSunIntensityScale" , settings.SunIntensity.value );

        int down = Mathf.Clamp( settings.Downsample.value , 1 , 4 );
        int w    = Mathf.Max( 1 , context.width / down );
        int h    = Mathf.Max( 1 , context.height / down );
        var cmd  = context.command;

        if ( !histories.TryGetValue( cam , out var hist ) ) histories[ cam ] = hist = new History();
        if ( hist.rt[ 0 ] == null || hist.rt[ 0 ].width != w || hist.rt[ 0 ].height != h ) {
            for ( int i = 0; i < 2; i++ ) {
                if ( hist.rt[ i ] != null ) RuntimeUtilities.Destroy( hist.rt[ i ] );
                hist.rt[ i ] = new RenderTexture( w , h , 0 , RenderTextureFormat.ARGBHalf ) { filterMode = FilterMode.Bilinear , name = "Cloud History" };
            }
            hist.valid = false;
        }

        bool temporal = settings.Temporal.value;
        p.SetFloat( "_CloudFrame" , temporal ? hist.frame++ % 64 : 0 );
        p.SetFloat( "_CloudHistoryValid" , temporal && hist.valid ? 1 : 0 );
        p.SetFloat( "_CloudHistoryBlend" , settings.TemporalBlend.value );
        p.SetMatrix( "_CloudPrevVP" , hist.prevVP );
        p.SetVector( "_CloudCamDelta" , cam.transform.position - hist.prevCamPos );

        // the march : the clouds , and how far off they are
        cmd.GetTemporaryRT( CurrentId , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
        cmd.GetTemporaryRT( DepthId , w , h , 0 , FilterMode.Point , RenderTextureFormat.RFloat );
        cmd.BlitFullscreenTriangle( context.source , new RenderTargetIdentifier[] { CurrentId , DepthId } , CurrentId , sheet , 0 );
        cmd.SetGlobalTexture( CurrentId , CurrentId );
        cmd.SetGlobalTexture( DepthId , DepthId );

        // temporal : last frame's , found again , blended in
        var prev = hist.rt[ hist.index ];
        var next = hist.rt[ 1 - hist.index ];
        cmd.SetGlobalTexture( "_CloudHistory" , prev );
        cmd.BlitFullscreenTriangle( context.source , next , sheet , 2 );

        // over the scene
        cmd.SetGlobalTexture( CloudTexId , next );
        cmd.BlitFullscreenTriangle( context.source , context.destination , sheet , 1 );

        cmd.ReleaseTemporaryRT( CurrentId );
        cmd.ReleaseTemporaryRT( DepthId );

        hist.index  = 1 - hist.index;
        hist.prevVP     = cam.projectionMatrix * Matrix4x4.Scale( new Vector3( 1 , 1 , -1 ) ) * Matrix4x4.Rotate( Quaternion.Inverse( cam.transform.rotation ) ); // ( the view , without the position )
        hist.prevCamPos = cam.transform.position;
        hist.valid  = true;
    }

    public override void Release()
    {
        foreach ( var hist in histories.Values )
            foreach ( var rt in hist.rt )
                if ( rt != null ) RuntimeUtilities.Destroy( rt );
        histories.Clear();
        base.Release();
    }

    static Light FindSun()
    {
        if ( RenderSettings.sun != null ) return RenderSettings.sun;
        foreach ( var l in UnityEngine.Object.FindObjectsOfType<Light>() )
            if ( l.type == LightType.Directional && l.isActiveAndEnabled ) return l;
        return null;
    }
}
