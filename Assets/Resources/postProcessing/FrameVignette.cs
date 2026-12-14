using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    Vignette that fades TO its colour ( the built in one multiplies , so it can only darken : white did nothing ).
    Black fades to black , white fades to white , anything else to itself.

    Matches Frame : instead of the round / oval falloff , a straight fade in from all four edges of the screen
    ( same width on every side ). Intensity = how far in it reaches , Smoothness = how soft.

    Set from PostParameters ( the Vignette Settings ) like the other effects. Runs after the stack , so it's on top of everything.

*/
[Serializable]
[PostProcess( typeof( FrameVignetteRenderer ) , PostProcessEvent.AfterStack , "Custom/Frame Vignette" )]
public sealed class FrameVignette : PostProcessEffectSettings
{
    public ColorParameter Color = new() { value = UnityEngine.Color.black };

    [Range( 0f , 1f )]
    public FloatParameter Intensity = new() { value = 1f };

    [Range( 0.01f , 1f )]
    public FloatParameter Smoothness = new() { value = 1f };

    [Range( 0f , 1f )]
    public FloatParameter Roundness = new() { value = 1f };

    [Tooltip( "Perfect circle instead of stretched to the screen" )]
    public BoolParameter Rounded = new() { value = false };

    [Tooltip( "Square fade in from the edges of the screen instead of the round falloff" )]
    public BoolParameter MatchesFrame = new() { value = false };


    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Intensity.value > 0f;
    }
}

public sealed class FrameVignetteRenderer : PostProcessEffectRenderer<FrameVignette>
{
    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/FrameVignette" ) );

        sheet.properties.SetColor( "_VignetteColor" , settings.Color.value );
        sheet.properties.SetFloat( "_Intensity" , settings.Intensity.value );
        sheet.properties.SetFloat( "_Smoothness" , settings.Smoothness.value );
        sheet.properties.SetFloat( "_Roundness" , settings.Roundness.value );
        sheet.properties.SetFloat( "_Rounded" , settings.Rounded.value ? 1 : 0 );
        sheet.properties.SetFloat( "_MatchesFrame" , settings.MatchesFrame.value ? 1 : 0 );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}
