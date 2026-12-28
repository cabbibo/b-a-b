using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

// How the level looks before and after its main task . Not one to add to a profile : LevelLookDriver makes its own
// volume with it , and hands it the settings from LevelLooks .
[Serializable]
[PostProcess( typeof(LevelLookRenderer) , PostProcessEvent.BeforeStack , "Custom/LevelLook" )]
public sealed class LevelLookEffect : PostProcessEffectSettings
{
    public IntParameter level = new() { value = -1 };

    // set by LevelLookDriver , one of these at a time
    [NonSerialized] public static LevelLookValues values = new();

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && level.value >= 0 && ( values.before > 0 || values.after > 0 );
    }
}

public class LevelLookValues
{
    public float     before , after , edge;
    public Vector4[] colors  = new Vector4[8];
    public Vector4[] numbers = new Vector4[2];
    public Vector4   bird;     // where , how far around it
    public float     birdKeep;
    public float     sea = -1e9f;
    public Vector3   sun = Vector3.up;
}

public sealed class LevelLookRenderer : PostProcessEffectRenderer<LevelLookEffect>
{
    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {
        var shader = Shader.Find( "Hidden/Custom/LevelLook" );

        if ( shader == null ) {
            context.command.BlitFullscreenTriangle( context.source , context.destination );
            return;
        }

        var sheet = context.propertySheets.Get( shader );
        var cam   = context.camera;
        var v     = LevelLookEffect.values;
        var p     = sheet.properties;

        // camera -> world built by hand : the main camera's transform is scaled , which we don't want in here
        p.SetMatrix( "_InverseProjection" , cam.projectionMatrix.inverse );
        p.SetMatrix( "_CameraToWorld" , Matrix4x4.TRS( cam.transform.position , cam.transform.rotation , new Vector3( 1 , 1 , -1 ) ) );
        p.SetVector( "_CameraPos" , cam.transform.position );

        p.SetInt( "_LookLevel" , settings.level.value );
        p.SetFloat( "_LookBefore" , v.before );
        p.SetFloat( "_LookAfter" , v.after );
        p.SetFloat( "_LookEdge" , v.edge );
        p.SetVectorArray( "_LookColors" , v.colors );
        p.SetVectorArray( "_LookNumbers" , v.numbers );
        p.SetVector( "_LookBird" , v.bird );
        p.SetFloat( "_LookBirdKeep" , v.birdKeep );
        p.SetFloat( "_LookSea" , v.sea );
        p.SetVector( "_LookSun" , v.sun );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}
