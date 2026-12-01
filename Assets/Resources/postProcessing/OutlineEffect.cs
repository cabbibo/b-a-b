using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    Outlines on screen : an edge wherever the depth jumps (one thing in front of another),
    and optionally wherever the colour jumps. Set from PostParameters like the other effects.

    Runs before the stack, so bloom, the wormhole's lens distortion / chromatic aberration
    and the fog all happen to the outlines too.

*/
[Serializable]
[PostProcess( typeof(OutlineEffectRenderer) , PostProcessEvent.BeforeStack , "Custom/Outline Effect" )]
public sealed class OutlineEffect : PostProcessEffectSettings
{
    public ColorParameter OutlineColor = new() { value = Color.black };

    [Tooltip( "0 = no outline, 1 = full outline colour" )]
    public FloatParameter Strength = new() { value = 1f };

    [Tooltip( "Pixels, at 1080p (scales with the screen)" )]
    public FloatParameter Thickness = new() { value = 1f };

    [Tooltip( "How big a depth jump (fraction of the distance) makes an edge. Lower = more edges" )]
    public FloatParameter DepthThreshold = new() { value = .05f };

    [Tooltip( "How big a brightness jump makes an edge. Only used if ColorImportance > 0" )]
    public FloatParameter ColorThreshold = new() { value = .2f };

    [Tooltip( "0 = only depth edges, 1 = colour edges count as much as depth edges" )]
    public FloatParameter ColorImportance = new() { value = 0f };

    [Tooltip( "How soft the edges fade in past the thresholds" )]
    public FloatParameter Softness = new() { value = .05f };

    [Tooltip( "Only outline between these distances" )]
    public FloatParameter StartDistance = new() { value = 0f };

    public FloatParameter EndDistance = new() { value = 500f };

    [Tooltip( "Distance the outline fades over at the start and end" )]
    public FloatParameter DistanceFade = new() { value = 50f };

    [Tooltip( "Outline things against the sky" )]
    public BoolParameter OutlineSky = new() { value = true };


    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value
               && Strength.value > 0f;
    }
}

public sealed class OutlineEffectRenderer : PostProcessEffectRenderer<OutlineEffect>
{
    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/OutlineEffect" ) );

        sheet.properties.SetColor( "_OutlineColor" , settings.OutlineColor.value );
        sheet.properties.SetFloat( "_Strength" , settings.Strength.value );
        sheet.properties.SetFloat( "_Thickness" , settings.Thickness.value );
        sheet.properties.SetFloat( "_DepthThreshold" , settings.DepthThreshold.value );
        sheet.properties.SetFloat( "_ColorThreshold" , settings.ColorThreshold.value );
        sheet.properties.SetFloat( "_ColorImportance" , settings.ColorImportance.value );
        sheet.properties.SetFloat( "_Softness" , settings.Softness.value );
        sheet.properties.SetFloat( "_StartDistance" , settings.StartDistance.value );
        sheet.properties.SetFloat( "_EndDistance" , settings.EndDistance.value );
        sheet.properties.SetFloat( "_DistanceFade" , settings.DistanceFade.value );
        sheet.properties.SetFloat( "_OutlineSky" , settings.OutlineSky.value ? 1 : 0 );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}
