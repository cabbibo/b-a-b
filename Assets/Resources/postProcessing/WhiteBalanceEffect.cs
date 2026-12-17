using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    Temperature / tint , the same maths as the stack's Color Grading , but on its own so it can be used without
    turning Color Grading ( and all its other settings ) on. Pass 0 of ColorFinish.shader.

    Set from PostParameters like the other effects. Runs after the stack , in the order PostParameters puts it.

*/
[Serializable]
[PostProcess( typeof( WhiteBalanceEffectRenderer ) , PostProcessEvent.AfterStack , "Custom/White Balance" )]
public sealed class WhiteBalanceEffect : PostProcessEffectSettings
{
    [Range( -100f , 100f ) , Tooltip( "Blue ( - ) to yellow ( + )" )]
    public FloatParameter Temperature = new() { value = 0f };

    [Range( -100f , 100f ) , Tooltip( "Green ( - ) to magenta ( + )" )]
    public FloatParameter Tint = new() { value = 0f };

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && ( Temperature.value != 0f || Tint.value != 0f );
    }
}

public sealed class WhiteBalanceEffectRenderer : PostProcessEffectRenderer<WhiteBalanceEffect>
{
    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/ColorFinish" ) );
        sheet.properties.SetVector( "_ColorBalance" , ColorUtilities.ComputeColorBalance( settings.Temperature.value , settings.Tint.value ) );
        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}
