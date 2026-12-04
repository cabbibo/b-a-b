using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

// Everything goes dark except what the flames light up. Each pixel's world position comes from the
// depth texture ( normal from its derivatives ), and it's lit by the flames FlameDarkness hands over
// as globals ( _FlameLights / _FlameLightCount ), by distance + which way the surface faces them.
//
// Runs before transparents, so the flame particles themselves ( and the bird on fire ) stay bright.
// Usually not added to a profile by hand : FlameDarkness makes its own volume with one of these.
[Serializable]
[PostProcess( typeof(FlameDarknessRenderer) , PostProcessEvent.BeforeTransparent , "Custom/FlameDarkness" )]
public sealed class FlameDarknessEffect : PostProcessEffectSettings
{
    [Range( 0f , 1f ) , Tooltip( "0 = off, 1 = pitch black away from the flames" )]
    public FloatParameter strength = new() { value = 0f };

    [Tooltip( "Light is worked out at screen size / this, then blurred ( bigger = cheaper + softer )" )]
    public IntParameter downsample = new() { value = 4 };

    [Range( 0 , 8 ) , Tooltip( "Blur passes over the light ( more = softer glow )" )]
    public IntParameter blur = new() { value = 3 };

    // traced : steps through the air to each pixel, adding up how close it gets to the flames, added on top
    [Tooltip( "Traced glow added on top ( 0 = off )" )]
    public FloatParameter additive = new() { value = 0f };

    [Range( 0f , 1f ) , Tooltip( "Darkens the whole screen evenly under the traced glow ( 1 = black )" )]
    public FloatParameter darkening = new() { value = 0f };

    public IntParameter   traceSteps       = new() { value = 16 };
    public FloatParameter traceMaxDistance = new() { value = 200f };
    public FloatParameter traceDensity     = new() { value = .02f };

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && ( strength.value > 0f || additive.value > 0f || darkening.value > 0f );
    }
}

public sealed class FlameDarknessRenderer : PostProcessEffectRenderer<FlameDarknessEffect>
{
    static readonly int LightA   = Shader.PropertyToID( "_FlameLightA" );
    static readonly int LightB   = Shader.PropertyToID( "_FlameLightB" );
    static readonly int LightTex = Shader.PropertyToID( "_FlameLightTex" );
    static readonly int TraceA   = Shader.PropertyToID( "_FlameTraceA" );
    static readonly int TraceB   = Shader.PropertyToID( "_FlameTraceB" );
    static readonly int TraceTex = Shader.PropertyToID( "_FlameTraceTex" );

    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "Hidden/Custom/FlameDarkness" ) );
        var cam = context.camera;

        // camera -> world built by hand : the main camera's transform is scaled, which we don't want in here
        var cameraToWorld = Matrix4x4.TRS( cam.transform.position , cam.transform.rotation , new Vector3( 1 , 1 , -1 ) );

        sheet.properties.SetFloat( "_Strength" , settings.strength.value );
        sheet.properties.SetMatrix( "_InverseProjection" , cam.projectionMatrix.inverse );
        sheet.properties.SetMatrix( "_CameraToWorld" , cameraToWorld );
        sheet.properties.SetVector( "_CameraPos" , cam.transform.position );

        var cmd = context.command;

        // 1. light, small
        int ds = Mathf.Max( 1 , settings.downsample.value );
        int w = Mathf.Max( 1 , context.width / ds );
        int h = Mathf.Max( 1 , context.height / ds );

        cmd.GetTemporaryRT( LightA , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
        cmd.GetTemporaryRT( LightB , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );

        cmd.BlitFullscreenTriangle( context.source , LightA , sheet , 0 );

        // 2. blur it back and forth, spreading a bit further each pass
        // ( globals on the command buffer, so each pass gets its own offset )
        cmd.SetGlobalVector( "_BlurTexel" , new Vector4( 1f / w , 1f / h , 0 , 0 ) );

        int src = LightA;
        int dst = LightB;

        for ( int k = 0; k < settings.blur.value; k++ ) {
            cmd.SetGlobalFloat( "_BlurOffset" , k );
            cmd.BlitFullscreenTriangle( src , dst , sheet , 1 );
            ( src , dst ) = ( dst , src );
        }

        cmd.SetGlobalTexture( LightTex , src );

        // traced glow : small too, blurred the same way, added on in the composite
        float additive = settings.additive.value;
        sheet.properties.SetFloat( "_Additive" , additive );
        sheet.properties.SetFloat( "_Darkening" , settings.darkening.value );

        if ( additive > 0 ) {
            sheet.properties.SetInteger( "_TraceSteps" , Mathf.Max( 1 , settings.traceSteps.value ) );
            sheet.properties.SetFloat( "_TraceMaxDistance" , settings.traceMaxDistance.value );
            sheet.properties.SetFloat( "_TraceDensity" , settings.traceDensity.value );

            cmd.GetTemporaryRT( TraceA , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
            cmd.GetTemporaryRT( TraceB , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );

            cmd.BlitFullscreenTriangle( context.source , TraceA , sheet , 3 );

            int tSrc = TraceA;
            int tDst = TraceB;

            for ( int k = 0; k < settings.blur.value; k++ ) {
                cmd.SetGlobalFloat( "_BlurOffset" , k );
                cmd.BlitFullscreenTriangle( tSrc , tDst , sheet , 1 );
                ( tSrc , tDst ) = ( tDst , tSrc );
            }

            cmd.SetGlobalTexture( TraceTex , tSrc );
        } else {
            cmd.SetGlobalTexture( TraceTex , Texture2D.blackTexture );
        }

        // 3. darken the scene by the light, add the glow
        cmd.BlitFullscreenTriangle( context.source , context.destination , sheet , 2 );

        cmd.ReleaseTemporaryRT( LightA );
        cmd.ReleaseTemporaryRT( LightB );

        if ( additive > 0 ) {
            cmd.ReleaseTemporaryRT( TraceA );
            cmd.ReleaseTemporaryRT( TraceB );
        }
    }
}
