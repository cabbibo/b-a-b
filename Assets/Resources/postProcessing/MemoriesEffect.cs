using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    AnalogSnowboarding's "Memories" : the edges of the screen seen through a normal mapped glass , each colour
    refracted a different amount , with a rainbow where it moves. Memories.shader.

    Set from PostParameters like the other effects. Runs after the stack , in the order PostParameters puts it.

*/
[Serializable]
[PostProcess( typeof( MemoriesEffectRenderer ) , PostProcessEvent.AfterStack , "Custom/Memories" )]
public sealed class MemoriesEffect : PostProcessEffectSettings
{
    [Tooltip( "The glass. Empty = the snow normal map" )]
    public TextureParameter NormalMap = new() { value = null };

    [Tooltip( "How far the edges refract. .02 is AnalogSnowboarding's" )]
    public FloatParameter RayLength = new() { value = .02f };

    [Tooltip( "How far in from the edges it reaches. Bigger = a thinner rim. 10 is AnalogSnowboarding's" )]
    public FloatParameter EdgeWidth = new() { value = 10f };

    [Tooltip( "1 is AnalogSnowboarding's" )]
    public FloatParameter EdgeHardness = new() { value = 1f };

    [Tooltip( "How sharply the rim falls off. 10 is AnalogSnowboarding's" )]
    public FloatParameter EdgePower = new() { value = 10f };

    [Tooltip( "Each colour's refraction ( r , g , b ). Further apart = more split. ( .9 , .6 , .3 ) is AnalogSnowboarding's" )]
    public Vector3Parameter IOR = new() { value = new Vector3( .9f , .6f , .3f ) };

    [Tooltip( "The rainbow where the picture moves. 7 is AnalogSnowboarding's" )]
    public FloatParameter Rainbow = new() { value = 7f };

    [Range( 0f , 1f ) , Tooltip( "How much of that is white rather than rainbow. .2 is AnalogSnowboarding's" )]
    public FloatParameter RainbowBase = new() { value = .2f };

    [Tooltip( "The glass's tiling" )]
    public FloatParameter NormalTiling = new() { value = 1f };

    [Range( 0f , 1f ) , Tooltip( "0 = the picture , 1 = all memories" )]
    public FloatParameter Blend = new() { value = 1f };

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Blend.value > 0f;
    }
}

public sealed class MemoriesEffectRenderer : PostProcessEffectRenderer<MemoriesEffect>
{
    static Texture defaultNormalMap;

    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/Memories" ) );

        if ( defaultNormalMap == null ) defaultNormalMap = Resources.Load<Texture>( "ISLANDS/Mountain/Textures/snowNormalMap" );
        Texture normalMap = settings.NormalMap.value != null ? settings.NormalMap.value : defaultNormalMap;

        sheet.properties.SetTexture( "_NormalMap" , normalMap );
        sheet.properties.SetFloat( "_MemoriesRayLength" , settings.RayLength.value );
        sheet.properties.SetFloat( "_MemoriesBlend" , settings.Blend.value );
        sheet.properties.SetFloat( "_MemoriesEdgeWidth" , settings.EdgeWidth.value );
        sheet.properties.SetFloat( "_MemoriesEdgeHardness" , settings.EdgeHardness.value );
        sheet.properties.SetFloat( "_MemoriesEdgePower" , settings.EdgePower.value );
        sheet.properties.SetVector( "_MemoriesIOR" , settings.IOR.value );
        sheet.properties.SetFloat( "_MemoriesRainbow" , settings.Rainbow.value );
        sheet.properties.SetFloat( "_MemoriesRainbowBase" , settings.RainbowBase.value );
        sheet.properties.SetFloat( "_MemoriesNormalTiling" , settings.NormalTiling.value );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}
