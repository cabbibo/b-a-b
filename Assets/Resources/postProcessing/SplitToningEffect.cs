using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    One colour pushed into the shadows , another into the highlights ( grey = nothing ). URP's split toning.
    Pass 1 of ColorFinish.shader.

    Set from PostParameters like the other effects. Runs after the stack , in the order PostParameters puts it.

*/
[Serializable]
[PostProcess( typeof( SplitToningEffectRenderer ) , PostProcessEvent.AfterStack , "Custom/Split Toning" )]
public sealed class SplitToningEffect : PostProcessEffectSettings
{
    [Tooltip( "Grey = no change" )]
    public ColorParameter Shadows = new() { value = Color.gray };

    [Tooltip( "Grey = no change" )]
    public ColorParameter Highlights = new() { value = Color.gray };

    [Range( -1f , 1f ) , Tooltip( "Where shadows become highlights. + = more of the picture counts as highlights" )]
    public FloatParameter Balance = new() { value = 0f };
}

public sealed class SplitToningEffectRenderer : PostProcessEffectRenderer<SplitToningEffect>
{
    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/ColorFinish" ) );

        // vectors : SetColor would turn them linear , and the shader works on them as picked
        Color s = settings.Shadows.value;
        Color h = settings.Highlights.value;
        sheet.properties.SetVector( "_SplitShadows" , new Vector4( s.r , s.g , s.b , s.a ) );
        sheet.properties.SetVector( "_SplitHighlights" , new Vector4( h.r , h.g , h.b , h.a ) );
        sheet.properties.SetFloat( "_SplitBalance" , settings.Balance.value );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 1 );
    }
}
