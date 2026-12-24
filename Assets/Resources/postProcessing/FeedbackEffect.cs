using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    FEEDBACK : the last frame kept and laid back in behind this one , a little faded , tinted , zoomed , and with
    its red / green / blue pulled slightly apart . Every frame it goes round again , so what moves leaves a trail
    of colour fringed ghosts ( a slight chromatic delay ).

    The trail is kept on its own ( not the finished picture ) , so Fade Speed ( how fast it dies away , the same at
    any frame rate ) and Amount ( how strongly it shows ) are separate.
    Lighten 1 = the ghosts only show where they're brighter than the picture ( trails behind bright things ) ,
    0 = mixed in everywhere ( smearier ).

    Before the stack , so bloom / dither go on top and aren't fed back. Each camera keeps its own last frame.
    Set from PostParameters ( the Feedback section ).

*/
[Serializable]
[PostProcess( typeof( FeedbackEffectRenderer ) , PostProcessEvent.BeforeStack , "Custom/Feedback" )]
public sealed class FeedbackEffect : PostProcessEffectSettings
{
    [Tooltip( "How strongly the trail shows over the picture" )]
    [Range( 0f , 1f )] public FloatParameter Amount = new() { value = 0f };

    [Tooltip( "How fast the trail dies away ( per second : small = long ghosts , big = short )" )]
    [Range( .5f , 30f )] public FloatParameter FadeSpeed = new() { value = 6f };

    [Tooltip( "How far red and blue pull apart each time round ( screen fraction )" )]
    [Range( 0f , .02f )] public FloatParameter Spread = new() { value = .002f };

    [Tooltip( "The ghosts grow out ( + ) or shrink in ( - ) each time round" )]
    [Range( -.02f , .02f )] public FloatParameter Zoom = new() { value = .001f };

    [Tooltip( "The ghosts drift this way each time round ( screen fraction )" )]
    public Vector2Parameter Drift = new() { value = Vector2.zero };

    [Tooltip( "Colour the ghosts take on each time round" )]
    public ColorParameter Tint = new() { value = new Color( .9f , .95f , 1f ) };

    [Tooltip( "1 = ghosts only where brighter than the picture , 0 = mixed in everywhere" )]
    [Range( 0f , 1f )] public FloatParameter Lighten = new() { value = 1f };


    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Amount.value > 0f;
    }
}

public sealed class FeedbackEffectRenderer : PostProcessEffectRenderer<FeedbackEffect>
{
    static readonly int TrailId = Shader.PropertyToID( "_FeedbackTrail" );

    RenderTexture history;

    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/Feedback" ) );
        var cmd = context.command;

        // the trail so far ( started from this frame when there's none yet , or the screen changed size )
        if ( history == null || history.width != context.width || history.height != context.height ) {
            Release();
            history = new RenderTexture( context.width , context.height , 0 , RenderTextureFormat.ARGBHalf ) { name = "Feedback History" , hideFlags = HideFlags.DontSave , wrapMode = TextureWrapMode.Clamp };
            history.Create();
            cmd.BlitFullscreenTriangle( context.source , history );
        }

        // how much of the trail's kept this frame , whatever the frame rate
        float dt = Application.isPlaying ? Mathf.Clamp( Time.unscaledDeltaTime , 0 , .1f ) : 1 / 60f;
        float keep = Mathf.Exp( -settings.FadeSpeed.value * dt );

        sheet.properties.SetTexture( "_History" , history );
        sheet.properties.SetFloat( "_Keep" , keep );
        sheet.properties.SetFloat( "_Amount" , settings.Amount.value );
        sheet.properties.SetFloat( "_Spread" , settings.Spread.value );
        sheet.properties.SetFloat( "_Zoom" , settings.Zoom.value );
        sheet.properties.SetVector( "_Drift" , settings.Drift.value );
        sheet.properties.SetColor( "_Tint" , settings.Tint.value );
        sheet.properties.SetFloat( "_Lighten" , settings.Lighten.value );

        // the trail : this frame and the last trail , faded -> kept for next time
        cmd.GetTemporaryRT( TrailId , context.width , context.height , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
        cmd.BlitFullscreenTriangle( context.source , TrailId , sheet , 0 );
        cmd.BlitFullscreenTriangle( TrailId , history );

        // the trail over this frame , by Amount
        cmd.SetGlobalTexture( TrailId , TrailId );
        cmd.BlitFullscreenTriangle( context.source , context.destination , sheet , 1 );
        cmd.ReleaseTemporaryRT( TrailId );
    }

    public override void Release()
    {
        if ( history != null ) {
            history.Release();
            UnityEngine.Object.DestroyImmediate( history );
            history = null;
        }
    }
}
