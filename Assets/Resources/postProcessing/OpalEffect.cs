using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/*

    OPAL : the whole picture as opal , traced like the text's ( Opal.cginc ) but with depth .

        1 . the depth , blurred ( more where it's brighter ) into a soft surface ( half size )
        2 . each pixel : that surface is where the stone starts , its slope bends the view in ( refraction ) ,
            then a few steps down into it through the patches ( OpalTrace , same as the text / bird )
        3 . the opal's shaded by the picture's own light , some of its colour kept , mixed in by Amount

    Before the stack , so bloom / dither / the rest still go on top of it. Set from PostParameters ( the Opal section ).

*/
[Serializable]
[PostProcess( typeof( OpalEffectRenderer ) , PostProcessEvent.BeforeStack , "Custom/Opal" )]
public sealed class OpalEffect : PostProcessEffectSettings
{
    [Range( 0f , 1f )] public FloatParameter Amount = new() { value = 0f };

    [Tooltip( "0 Fire ( white ) , 1 Crystal ( clear , streaks + pinfire ) , 2 Black ( big harlequin patches )" )]
    [Range( 0 , 2 )] public IntParameter Version = new() { value = 0 };

    [Header( "Surface" )]
    [Tooltip( "How far the depth's blurred ( screen heights )" )]
    [Range( 0f , .2f )] public FloatParameter DepthBlur = new() { value = .02f };
    [Tooltip( "0 = blurred the same everywhere , 1 = only the bright parts blurred" )]
    [Range( 0f , 1f )] public FloatParameter BlurByBrightness = new() { value = 1f };
    [Tooltip( "How far away the sky's surface is ( metres )" )]
    public FloatParameter SkyDistance = new() { value = 300f };
    [Tooltip( "The opal fades to black in the sky ( 0 = opal sky too )" )]
    [Range( 0f , 1f )] public FloatParameter SkyFade = new() { value = 0f };
    [Tooltip( "Patches grow with distance , so far away isn't all noise ( 0 = the same size everywhere )" )]
    [Range( 0f , 1f )] public FloatParameter GrowWithDistance = new() { value = .05f };

    [Header( "Trace ( like the text )" )]
    [Tooltip( "Patches per metre" )]
    public FloatParameter Scale = new() { value = 3f };
    [Tooltip( "How far down it traces ( metres )" )]
    public FloatParameter Depth = new() { value = 1.5f };
    [Range( 1 , 16 )] public IntParameter Steps = new() { value = 3 };
    [Tooltip( "Each step deeper is shifted this far ( patches ) , so the layers don't line up into one flat sheet" )]
    public Vector3Parameter StepOffset = new() { value = Vector3.zero };
    [Tooltip( "Each step deeper has patches this much bigger ( - smaller ) : layers you can tell apart" )]
    [Range( -.5f , 1f )] public FloatParameter StepGrow = new() { value = 0f };
    [Tooltip( "0 = every pixel samples the middle of each step ( clean ) , 1 = noise per pixel ( smooths the steps , but its pattern shows with few steps )" )]
    [Range( 0f , 1f )] public FloatParameter StepNoise = new() { value = 0f };
    [Tooltip( "Soaks the deep flash up" )]
    [Range( 0f , 20f )] public FloatParameter Milk = new() { value = .6f };
    [Tooltip( "Flash brightness" )]
    [Range( 0f , 8f )] public FloatParameter Fire = new() { value = 4f };
    [Tooltip( "Narrower angle each patch flashes at" )]
    [Range( 1f , 64f )] public FloatParameter Sharpness = new() { value = 5f };
    [Tooltip( "How much the colour shifts with angle" )]
    [Range( 0f , 6f )] public FloatParameter Spacing = new() { value = 2f };
    [Tooltip( "0 = sharp edged patches , 1 = round soft blobs" )]
    [Range( 0f , 1f )] public FloatParameter Roundness = new() { value = .7f };
    [Tooltip( "Contrast : darker stone , brighter flash" )]
    [Range( 0f , 1f )] public FloatParameter Darkness = new() { value = .3f };
    [Tooltip( "The surface's slope bending the trace" )]
    [Range( 0f , 2f )] public FloatParameter Refract = new() { value = .5f };
    [Tooltip( "Drift , so a still picture still plays" )]
    [Range( 0f , 1f )] public FloatParameter Shimmer = new() { value = .3f };
    [Range( 0f , 4f )] public FloatParameter ShimmerSpeed = new() { value = .4f };
    [Tooltip( "The sun off the surface" )]
    [Range( 0f , 4f )] public FloatParameter Gloss = new() { value = .3f };
    [Range( 2f , 256f )] public FloatParameter GlossPower = new() { value = 60f };
    public ColorParameter BodyTint = new() { value = UnityEngine.Color.white };
    [Tooltip( "Multiplies the whole opal , body and fire ( HDR : above 1 brightens )" )]
    [ColorUsage( false , true )] public ColorParameter Color = new() { value = UnityEngine.Color.white };

    [Header( "With the picture" )]
    [Tooltip( "How far the picture under the opal is bent by the stone's surface ( screen heights ) : looking through it like glass" )]
    [Range( 0f , .2f )] public FloatParameter PictureRefract = new() { value = 0f };
    [Tooltip( "Red bent less , blue more : rainbow edges on the bent picture" )]
    [Range( 0f , 1f )] public FloatParameter Dispersion = new() { value = .3f };
    [Tooltip( "0 = the opal replaces the picture , 1 = it glows on top of the bent picture ( the crystal still shows )" )]
    [Range( 0f , 1f )] public FloatParameter ShowThrough = new() { value = 0f };
    [Tooltip( "How much the picture's brightness shades the opal ( 0 = flat opal )" )]
    [Range( 0f , 1f )] public FloatParameter FollowLight = new() { value = 1f };
    [Tooltip( "How much of the picture's own colour tints it" )]
    [Range( 0f , 1f )] public FloatParameter KeepColor = new() { value = .4f };


    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Amount.value > 0f;
    }
}

public sealed class OpalEffectRenderer : PostProcessEffectRenderer<OpalEffect>
{
    static readonly int SurfaceId = Shader.PropertyToID( "_OpalSurfaceTex" );
    static readonly string[] Versions = { "_OPAL_FIRE" , "_OPAL_CRYSTAL" , "_OPAL_BLACK" };

    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {
        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/Opal" ) );
        var p = sheet.properties;
        var cam = context.camera;

        // the view ray from the uv : ( uv * 2 - 1 ) * these , z -1 , in the camera's space
        float tanY = Mathf.Tan( cam.fieldOfView * .5f * Mathf.Deg2Rad );
        p.SetVector( "_OpalFrustum" , new Vector4( tanY * cam.aspect , tanY , 0 , 0 ) );
        p.SetMatrix( "_OpalCamToWorld" , cam.cameraToWorldMatrix );

        p.SetFloat( "_Amount" , settings.Amount.value );
        p.SetFloat( "_DepthBlur" , settings.DepthBlur.value );
        p.SetFloat( "_BlurByBrightness" , settings.BlurByBrightness.value );
        p.SetFloat( "_SkyDistance" , settings.SkyDistance.value );
        p.SetFloat( "_SkyFade" , settings.SkyFade.value );
        p.SetFloat( "_GrowWithDistance" , settings.GrowWithDistance.value );
        p.SetFloat( "_FollowLight" , settings.FollowLight.value );
        p.SetFloat( "_KeepColor" , settings.KeepColor.value );
        p.SetFloat( "_PictureRefract" , settings.PictureRefract.value );
        p.SetFloat( "_Dispersion" , settings.Dispersion.value );
        p.SetFloat( "_ShowThrough" , settings.ShowThrough.value );

        // the text's names ( Opal.cginc )
        p.SetFloat( "_OpalScale" , settings.Scale.value );
        p.SetFloat( "_OpalDepth" , settings.Depth.value );
        p.SetFloat( "_OpalSteps" , settings.Steps.value );
        p.SetVector( "_OpalStepOffset" , settings.StepOffset.value );
        p.SetFloat( "_OpalStepGrow" , settings.StepGrow.value );
        p.SetFloat( "_StepNoise" , settings.StepNoise.value );
        p.SetFloat( "_OpalMilk" , settings.Milk.value );
        p.SetFloat( "_OpalFire" , settings.Fire.value );
        p.SetFloat( "_OpalSharpness" , settings.Sharpness.value );
        p.SetFloat( "_OpalSpacing" , settings.Spacing.value );
        p.SetFloat( "_OpalRoundness" , settings.Roundness.value );
        p.SetFloat( "_OpalDarkness" , settings.Darkness.value );
        p.SetFloat( "_OpalRefract" , settings.Refract.value );
        p.SetFloat( "_OpalShimmer" , settings.Shimmer.value );
        p.SetFloat( "_OpalShimmerSpeed" , settings.ShimmerSpeed.value );
        p.SetFloat( "_OpalGloss" , settings.Gloss.value );
        p.SetFloat( "_OpalGlossPower" , settings.GlossPower.value );
        p.SetColor( "_OpalBody" , settings.BodyTint.value );
        p.SetColor( "_OpalColor" , settings.Color.value );

        sheet.ClearKeywords();
        sheet.EnableKeyword( Versions[Mathf.Clamp( settings.Version.value , 0 , 2 )] );

        // 1 . the blurred surface , half size
        var cmd = context.command;
        cmd.GetTemporaryRT( SurfaceId , Mathf.Max( context.width / 2 , 1 ) , Mathf.Max( context.height / 2 , 1 ) , 0 , FilterMode.Bilinear , RenderTextureFormat.RFloat );
        cmd.BlitFullscreenTriangle( context.source , SurfaceId , sheet , 0 );
        cmd.SetGlobalTexture( SurfaceId , SurfaceId );

        // 2 + 3 . traced into it , over the picture
        cmd.BlitFullscreenTriangle( context.source , context.destination , sheet , 1 );
        cmd.ReleaseTemporaryRT( SurfaceId );
    }
}
