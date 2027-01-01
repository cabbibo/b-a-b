using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;

// The parts of an island that aren't alive yet , without their colors or frozen ( PaintedBiomes.Life.cs ) . Not one to add to a
// profile : it makes its own volume while there's something to show , like LevelLookDriver .
[Serializable]
[PostProcess( typeof(BiomeBeforeRenderer) , PostProcessEvent.BeforeStack , "Custom/BiomeBefore" )]
public sealed class BiomeBeforeEffect : PostProcessEffectSettings
{
    public BoolParameter on = new() { value = false };

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && on.value;
    }

    static PostProcessVolume volume;

    const float Priority = 88; // under the level looks

    public static void Show( bool show )
    {
        if ( show == ( volume != null ) ) return;

        if ( !show ) {
            RuntimeUtilities.DestroyVolume( volume , true , true );
            volume = null;
            return;
        }

        var effect = CreateInstance<BiomeBeforeEffect>();
        effect.enabled.Override( true );
        effect.on.Override( true );
        volume = PostProcessManager.instance.QuickVolume( LevelLookDriver.VolumeLayer() , Priority , effect );
    }
}

public sealed class BiomeBeforeRenderer : PostProcessEffectRenderer<BiomeBeforeEffect>
{
    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {
        var shader = Shader.Find( "Hidden/Custom/BiomeBefore" );

        if ( shader == null ) {
            context.command.BlitFullscreenTriangle( context.source , context.destination );
            return;
        }

        var sheet = context.propertySheets.Get( shader );
        var cam   = context.camera;
        var p     = sheet.properties;

        // camera -> world built by hand : the main camera's transform is scaled ( as in LevelLook )
        p.SetMatrix( "_InverseProjection" , cam.projectionMatrix.inverse );
        p.SetMatrix( "_CameraToWorld" , Matrix4x4.TRS( cam.transform.position , cam.transform.rotation , new Vector3( 1 , 1 , -1 ) ) );

        var bird = Vector4.zero;

        if ( Application.isPlaying && God.instance != null && God.wren != null ) {
            Vector3 at = God.wren.transform.position;
            bird = new Vector4( at.x , at.y , at.z , 3 );
        }

        p.SetVector( "_BeforeBird" , bird );
        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}
