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

    [Tooltip( "A wider soft line under the sharp one. 0 = off" )]
    public FloatParameter SoftStrength = new() { value = 0f };

    public ColorParameter SoftColor = new() { value = Color.black };

    [Tooltip( "How far the soft line spreads , pixels at 1080p" )]
    public FloatParameter SoftThickness = new() { value = 8f };

    [Tooltip( "Fade the outlines off towards the edges of the screen , over this much of the screen height. 0 = off" )]
    public FloatParameter FrameFade = new() { value = 0f };

    [Tooltip( "0 = the outline colours , 1 = the colour of what's under the line ( the scene's own colour )" )]
    public FloatParameter ColorFromScene = new() { value = 0f };

    [Tooltip( "Times the outline colours ( after the scene's colour is mixed in ) : above 1 brighter , below darker" )]
    public FloatParameter ColorMultiplier = new() { value = 1f };

    [Tooltip( "Wobbly lines : noise cells per screen height" )]
    public FloatParameter NoiseSize = new() { value = 20f };

    public FloatParameter NoiseSpeed = new() { value = 1f };

    [Tooltip( "How far the lines get pushed around , pixels at 1080p. 0 = off" )]
    public FloatParameter NoisePower = new() { value = 0f };

    [Tooltip( "0 : moves smoothly. 2 : on twos ( a new step every 2 frames at 24 fps ) , 3 : on threes .." )]
    public IntParameter AnimateOn = new() { value = 2 };


    // the same values onto a plain material ( the splats' outline only background uses the shader outside the stack )
    public void SetOn( Material m )
    {
        m.SetColor( "_OutlineColor" , OutlineColor.value );
        m.SetFloat( "_Strength" , Strength.value );
        m.SetFloat( "_Thickness" , Thickness.value );
        m.SetFloat( "_DepthThreshold" , DepthThreshold.value );
        m.SetFloat( "_ColorThreshold" , ColorThreshold.value );
        m.SetFloat( "_ColorImportance" , ColorImportance.value );
        m.SetFloat( "_Softness" , Softness.value );
        m.SetFloat( "_StartDistance" , StartDistance.value );
        m.SetFloat( "_EndDistance" , EndDistance.value );
        m.SetFloat( "_DistanceFade" , DistanceFade.value );
        m.SetFloat( "_OutlineSky" , OutlineSky.value ? 1 : 0 );
        m.SetFloat( "_SoftStrength" , SoftStrength.value );
        m.SetColor( "_SoftColor" , SoftColor.value );
        m.SetFloat( "_SoftThickness" , SoftThickness.value );
        m.SetFloat( "_FrameFade" , FrameFade.value );
        m.SetFloat( "_ColorFromScene" , ColorFromScene.value );
        m.SetFloat( "_NoiseSize" , NoiseSize.value );
        m.SetFloat( "_NoiseSpeed" , NoiseSpeed.value );
        m.SetFloat( "_NoisePower" , NoisePower.value );
        m.SetFloat( "_ColorMultiplier" , ColorMultiplier.value );
        m.SetFloat( "_NoiseAnimateOn" , AnimateOn.value );
    }


    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value
               && ( Strength.value > 0f || SoftStrength.value > 0f );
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
        sheet.properties.SetFloat( "_SoftStrength" , settings.SoftStrength.value );
        sheet.properties.SetColor( "_SoftColor" , settings.SoftColor.value );
        sheet.properties.SetFloat( "_SoftThickness" , settings.SoftThickness.value );
        sheet.properties.SetFloat( "_FrameFade" , settings.FrameFade.value );
        sheet.properties.SetFloat( "_ColorFromScene" , settings.ColorFromScene.value );
        sheet.properties.SetFloat( "_NoiseSize" , settings.NoiseSize.value );
        sheet.properties.SetFloat( "_NoiseSpeed" , settings.NoiseSpeed.value );
        sheet.properties.SetFloat( "_NoisePower" , settings.NoisePower.value );
        sheet.properties.SetFloat( "_ColorMultiplier" , settings.ColorMultiplier.value );
        sheet.properties.SetFloat( "_NoiseAnimateOn" , settings.AnimateOn.value );

        // after the halftone ( dragged there in PostParameters ) : find the edges in the picture from before its dots
        sheet.properties.SetFloat( "_UseHalftoneClean" , HalftoneEffectRenderer.cleanFrame == Time.frameCount ? 1 : 0 );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}
