using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    A strip lookup texture ( 1024 x 32 , 256 x 16 ... width = height * height ). Pass 2 of ColorFinish.shader.
    PostParameters picks it : one of its presets ( Bird Island/Misc/Generate LUTs makes them ) or Custom.
    For your own , start from LUTs/Neutral.png : grade a screenshot with it pasted in , save the LUT back out.
    Import it with sRGB off , no compression , no mipmaps , clamp , bilinear.

    ( the stack's own LUT slots don't work while it grades in HDR , which ours does )

    Set from PostParameters like the other effects. Runs after the stack , in the order PostParameters puts it.

*/
[Serializable]
[PostProcess( typeof( LutEffectRenderer ) , PostProcessEvent.AfterStack , "Custom/LUT" )]
public sealed class LutEffect : PostProcessEffectSettings
{
    [Tooltip( "Strip LUT , width = height * height. sRGB off , no compression , no mipmaps" )]
    public TextureParameter Lut = new() { value = null };

    [Range( 0f , 1f )]
    public FloatParameter Contribution = new() { value = 1f };

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Lut.value != null && Contribution.value > 0f;
    }
}

public sealed class LutEffectRenderer : PostProcessEffectRenderer<LutEffect>
{
    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/ColorFinish" ) );
        var lut = settings.Lut.value;

        sheet.properties.SetTexture( "_Lut" , lut );
        sheet.properties.SetVector( "_LutParams" , new Vector3( 1f / lut.width , 1f / lut.height , lut.height - 1f ) );
        sheet.properties.SetFloat( "_LutContribution" , settings.Contribution.value );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 2 );
    }
}
