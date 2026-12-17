using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    Print dots. Mono = ink dots on paper , CMYK = four inks on their own angled grids. Pass 3 of ColorFinish.shader.
    It halftones whatever reaches it , so the effects after it in PostParameters' order draw over the dots.
    It keeps a copy of the picture from before its dots ( _HalftoneCleanTex ) : an outline after it finds its
    edges in that , so the lines are the scene's , drawn over the dots , not lines round every dot.

    Set from PostParameters like the other effects. Runs after the stack , in the order PostParameters puts it.

*/
[Serializable]
[PostProcess( typeof( HalftoneEffectRenderer ) , PostProcessEvent.AfterStack , "Custom/Halftone" )]
public sealed class HalftoneEffect : PostProcessEffectSettings
{
    [Tooltip( "Dot spacing , pixels at 1080p ( scales with the screen )" )]
    public FloatParameter Size = new() { value = 6f };

    [Tooltip( "Degrees. 45 is the classic. In CMYK this is the black's angle , the other inks sit around it" )]
    public FloatParameter Angle = new() { value = 45f };

    [Tooltip( "Four inks ( cyan magenta yellow black ) instead of one" )]
    public BoolParameter CMYK = new() { value = false };

    [Tooltip( "Mono only" )]
    public ColorParameter Ink = new() { value = Color.black };

    public ColorParameter Paper = new() { value = Color.white };

    [Range( 0f , 1f ) , Tooltip( "0 = the picture , 1 = all dots" )]
    public FloatParameter Blend = new() { value = 1f };

    [Range( 0f , 1f ) , Tooltip( "0 = crisp dots" )]
    public FloatParameter Softness = new() { value = 0f };

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Blend.value > 0f;
    }
}

public sealed class HalftoneEffectRenderer : PostProcessEffectRenderer<HalftoneEffect>
{
    static readonly int CleanId = Shader.PropertyToID( "_HalftoneCleanTex" );

    // the frame it last kept a clean copy : OutlineEffectRenderer uses it if it's this frame ( it ran after )
    public static int cleanFrame = -1;

    public override void Render( PostProcessRenderContext context )
    {
        // ( released when the camera's done )
        context.command.GetTemporaryRT( CleanId , context.width , context.height , 0 , FilterMode.Bilinear , context.sourceFormat );
        context.command.BlitFullscreenTriangle( context.source , CleanId );
        context.command.SetGlobalTexture( CleanId , CleanId );
        cleanFrame = Time.frameCount;

        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/ColorFinish" ) );

        // vectors : SetColor would turn them linear , and the shader works on them as picked
        Color ink = settings.Ink.value;
        Color paper = settings.Paper.value;

        sheet.properties.SetFloat( "_HalftoneSize" , settings.Size.value );
        sheet.properties.SetFloat( "_HalftoneAngle" , settings.Angle.value );
        sheet.properties.SetFloat( "_HalftoneCMYK" , settings.CMYK.value ? 1 : 0 );
        sheet.properties.SetVector( "_HalftoneInk" , new Vector4( ink.r , ink.g , ink.b , ink.a ) );
        sheet.properties.SetVector( "_HalftonePaper" , new Vector4( paper.r , paper.g , paper.b , paper.a ) );
        sheet.properties.SetFloat( "_HalftoneBlend" , settings.Blend.value );
        sheet.properties.SetFloat( "_HalftoneSoftness" , settings.Softness.value );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 3 );
    }
}
