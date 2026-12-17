using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*
    The anamorphic ( anisotropic ) lens flare : the bright bits of the picture stretched out sideways into
    long thin streaks , the way a widescreen anamorphic lens does. Any bright thing streaks ( the sun , glints ,
    fire ) , not only the sun like LensFlareEffect.

    the bright parts are pulled out into a short , low texture , then blurred sideways a few times , each pass
    reaching twice as far as the last , then added back over the picture. AnamorphicFlare.shader.
*/
[Serializable]
[PostProcess( typeof(AnamorphicFlareEffectRenderer) , PostProcessEvent.BeforeStack , "Custom/Anamorphic Flare" )]
public sealed class AnamorphicFlareEffect : PostProcessEffectSettings
{
    public FloatParameter Intensity = new() { value = 1f };

    // how bright a pixel has to be to streak
    public FloatParameter Threshold = new() { value = 1f };

    // how softly it comes in around the threshold
    public FloatParameter Knee = new() { value = .5f };

    // how many sideways passes : each one reaches twice as far ( so the streak's length doubles each )
    [Range( 1 , 10 )] public IntParameter Length = new() { value = 6 };

    // how thin the streak is ( the bright parts are squashed this many times shorter before streaking )
    [Range( 1 , 16 )] public FloatParameter Thinness = new() { value = 4f };

    public ColorParameter Tint = new() { value = new Color( .4f , .6f , 1f ) };

    // a zucconi rainbow along the streak , out from the light
    [Range( 0f , 1f )] public FloatParameter Rainbow = new() { value = 0f };

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Intensity.value > 0f;
    }
}

public sealed class AnamorphicFlareEffectRenderer : PostProcessEffectRenderer<AnamorphicFlareEffect>
{
    static readonly int StreakA = Shader.PropertyToID( "_AnamorphicStreakA" );
    static readonly int StreakB = Shader.PropertyToID( "_AnamorphicStreakB" );

    public override void Render( PostProcessRenderContext context )
    {
        var cmd   = context.command;
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/AnamorphicFlare" ) );

        sheet.properties.SetFloat( "_AnamorphicIntensity" , settings.Intensity.value );
        sheet.properties.SetFloat( "_AnamorphicThreshold" , settings.Threshold.value );
        sheet.properties.SetFloat( "_AnamorphicKnee" , settings.Knee.value );
        sheet.properties.SetColor( "_AnamorphicTint" , settings.Tint.value );
        sheet.properties.SetFloat( "_AnamorphicRainbow" , settings.Rainbow.value );

        // half as wide , and Thinness times shorter again
        int w = Mathf.Max( 1 , context.width / 2 );
        int h = Mathf.Max( 1 , Mathf.RoundToInt( context.height / ( 2 * Mathf.Max( 1f , settings.Thinness.value ) ) ) );

        cmd.BeginSample( "AnamorphicFlare" );
        cmd.GetTemporaryRT( StreakA , w , h , 0 , FilterMode.Bilinear , context.sourceFormat );
        cmd.GetTemporaryRT( StreakB , w , h , 0 , FilterMode.Bilinear , context.sourceFormat );

        // the bright parts
        cmd.BlitFullscreenTriangle( context.source , StreakA , sheet , 0 );

        // sideways , further each time ( the step is set per pass on the command buffer , so it's not on the sheet )
        int from = StreakA , to = StreakB;
        for ( int i = 0; i < settings.Length.value; i++ ) {
            cmd.SetGlobalFloat( "_AnamorphicStep" , 1 << i );
            cmd.BlitFullscreenTriangle( from , to , sheet , 1 );
            int t = from; from = to; to = t;
        }

        // back over the picture
        cmd.SetGlobalTexture( "_AnamorphicStreak" , from );
        cmd.BlitFullscreenTriangle( context.source , context.destination , sheet , 2 );

        cmd.ReleaseTemporaryRT( StreakA );
        cmd.ReleaseTemporaryRT( StreakB );
        cmd.EndSample( "AnamorphicFlare" );
    }
}
