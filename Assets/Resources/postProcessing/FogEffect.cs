using System;
using System.Drawing.Printing;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

[Serializable]
[PostProcess( typeof(FogEffectRenderer) , PostProcessEvent.BeforeStack , "Custom/FogEffect" )]
public sealed class FogEffect : PostProcessEffectSettings
{
    [Range( 0f , 1f )]
    [Tooltip( "size" )]
    public FloatParameter intensity = new() { value = 0.5f };

    [Tooltip( "The height map" )]
    public TextureParameter heightMap = new() { value = null };

    [Tooltip( "The size of the map" )]
    public Vector3Parameter mapSize = new() { value = Vector3.zero };


    [Tooltip( "The offset of the map" )]
    public Vector3Parameter mapOffset = new() { value = Vector3.zero };

    [Tooltip( "The inverse projection matrix" )]
    public Vector4Parameter inverseProjection1 = new() { value = Vector4.zero };

    public Vector4Parameter inverseProjection2 = new() { value = Vector4.zero };
    public Vector4Parameter inverseProjection3 = new() { value = Vector4.zero };
    public Vector4Parameter inverseProjection4 = new() { value = Vector4.zero };


    public FloatParameter _LightToDarkMultiplier = new() { value = 2f };
    public FloatParameter _FogMultiplier         = new() { value = 1f };
    public FloatParameter _FogHeightMultiplier   = new() { value = 0.001f };
    public FloatParameter _FogHeightPower        = new() { value = 1f };
    public FloatParameter _FogDensityAtFar       = new() { value = 1f };
    public FloatParameter _FogDensityAtNear      = new() { value = 0f };
    public FloatParameter _FogStepSize           = new() { value = 80f };
    public FloatParameter _MaxFogTotal           = new() { value = 1f };

    public FloatParameter _LightColorImportance = new() { value = 1f };
    public IntParameter   _FogSamples           = new() { value = 50 };

    public FloatParameter _OceanHeight = new() { value = 240f };

    public ColorParameter _FogColorNear    = new() { value = Color.white };
    public ColorParameter _FogColorFar     = new() { value = Color.white };
    public ColorParameter _FogColorDistant = new() { value = Color.white };

    [Range( 0f , 1f )]
    [Tooltip( "How much the clouds ( the Clouds effect ) shade the fog : light coming down through the gaps . 0 = not at all" )]
    public FloatParameter _CloudShadow = new() { value = 0f };

    // Only use if the blend value is greater than 1
    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value
               && intensity.value > 0f;
    }
}

public sealed class FogEffectRenderer : PostProcessEffectRenderer<FogEffect>
{
    public Camera camera;

    // the shader reads _CameraDepthTexture : ask for it ( else it's only there when something else wants it , not in edit mode )
    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {


        var sheet = context.propertySheets.Get( Shader.Find( "PostProcessing/FogEffect" ) );
        sheet.properties.SetFloat( "_Intensity" , settings.intensity );


        // Debug.Log(context.camera.transform.position);
        //  Debug.Log(context.camera.projectionMatrix.inverse);
        //  Debug.Log(context.camera.cameraToWorldMatrix.inverse);

        var projectionInverse = GL.GetGPUProjectionMatrix( context.camera.projectionMatrix , false ).inverse;
        //Matrix4x4 projectionInverse = context.camera.projectionMatrix.inverse;
        var viewInverse = context.camera.cameraToWorldMatrix;

        var inverseViewProjection = projectionInverse * viewInverse;

//        Debug.Log( settings );
        // ( SetTexture throws on null , and a throw here kills the whole post stack for the frame )
        if ( settings.heightMap.value != null ) sheet.properties.SetTexture( "_HeightMap" , settings.heightMap );
        sheet.properties.SetVector( "_MapSize" , settings.mapSize );


        sheet.properties.SetMatrix( "_InverseProjection" , projectionInverse );
        sheet.properties.SetMatrix( "_InverseView" , viewInverse );
        sheet.properties.SetMatrix( "_InverseViewProjection" , inverseViewProjection );

        sheet.properties.SetFloat( "_LightToDarkMultiplier" , settings._LightToDarkMultiplier );
        sheet.properties.SetFloat( "_FogMultiplier" , settings._FogMultiplier );
        sheet.properties.SetFloat( "_FogHeightMultiplier" , settings._FogHeightMultiplier );
        sheet.properties.SetFloat( "_FogHeightPower" , settings._FogHeightPower );
        sheet.properties.SetFloat( "_FogDensityAtFar" , settings._FogDensityAtFar );
        sheet.properties.SetFloat( "_FogDensityAtNear" , settings._FogDensityAtNear );
        sheet.properties.SetFloat( "_FogStepSize" , settings._FogStepSize );
        sheet.properties.SetFloat( "_MaxFogTotal" , settings._MaxFogTotal );
        sheet.properties.SetInt( "_FogSamples" , settings._FogSamples );
        sheet.properties.SetColor( "_FogColorNear" , settings._FogColorNear );
        sheet.properties.SetColor( "_FogColorFar" , settings._FogColorFar );
        sheet.properties.SetColor( "_FogColorDistant" , settings._FogColorDistant );
        sheet.properties.SetFloat( "_OceanHeight" , settings._OceanHeight );
        sheet.properties.SetFloat( "_LightColorImportance" , settings._LightColorImportance );

        if ( settings._CloudShadow > 0 ) CloudShadows.Want( context.camera );
        sheet.properties.SetFloat( "_FogCloudShadow" , CloudShadows.Amount( context.camera , settings._CloudShadow ) );

        context.command.BlitFullscreenTriangle( context.source , context.destination , sheet , 0 );
    }
}