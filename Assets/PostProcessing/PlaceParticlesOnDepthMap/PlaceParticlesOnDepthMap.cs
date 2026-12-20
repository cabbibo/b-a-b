using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
//using WrenUtils;
using WrenUtils;


[ExecuteAlways]
public class PlaceParticlesOnDepthMap : MonoBehaviour
{
    public bool isActive;

    public int           splatAmount;
    public ComputeBuffer _VertBuffer;
    public ComputeShader shader;
    public int           kernel;

    public Camera camera;

    public Material              material;
    public MaterialPropertyBlock mpb;

    public int structSize = 16;

    public string kernelName;

    public Texture2D splatTexture;
    public int       splatTextureSize;

    // Start is called before the first frame update

    private int  numGroups;
    private uint numThreads;

    private RenderTextureDescriptor textureDescriptor;

    private RenderTexture depthTexture;
    private RenderTexture colorTexture;
    public  Vector2       renderSize = new(1920 , 1080);

    [Tooltip( "On : the scene's rendered once for the splats ( colour + depth together ). Off : the old way , twice ( depth , then colour with no depth test )" )]
    public bool singleRender = true;

    public MeshRenderer debugDepthRenderer;

    public float splatSize;
    public float splatSpeed;
    public float splatMatchAmount;

    public float normalForce;
    public float curlForce;
    public float curlSize;

    public float normalOffset;
    public float centerBias   = 2f;
    public float borderMargin = 0.02f;
    public float fadeMargin   = 0.08f;
    public bool  renderBackground;

    [Tooltip( "On : the splat camera draws the skybox , so splats over nothing take the sky's colours. Off : nothing is clear black ( and the splats there get discarded )" )]
    public bool splatSky = true;

    public float hueRandomness;
    public float saturationRandomness;
    public float lightnessRandomness;
    public float colorMultiplier;

    public Color backgroundColor = Color.black;
    public float backgroundColorMultiplier = 1;

    // render background off + this : the scene is still drawn , but only its outlines show ( over the background colour ),
    // done right before transparents so the splats land on top
    public bool          backgroundOutlineOnly;
    public OutlineEffect outlineSettings;

    // these layers stay as they are , on top of the splats ( render background off / outline only )
    public LayerMask foregroundLayers = ( 1 << 10 ) | ( 1 << 21 );

    private Camera        foregroundCamera;  // renders just the foreground's depth , so we know where it is
    private RenderTexture foregroundDepth;
    private Mesh          fullscreenTriangle;

    private CommandBuffer outlineBuffer;
    private CommandBuffer outlineOverBuffer; // the outlines , drawn after the splats so they sit on top
    private Camera        outlineCamera;
    private Material      outlineMaterial;


    public Color splatDiscardColor  = Color.black;
    public float splatDiscardCutoff = .1f;

    /*
        How the splats get onto the screen :
          Normal   : straight on , as they always were
          Blur     : drawn off to the side , blurred , and laid back over the scene
          Metaball : drawn off to the side as little spheres , blurred ( depth wise too , so they melt into one another ) ,
                     a normal map built from that ( _SplatNormals ) and shaded as one surface
        the post look ( PostParameters , Splat section ) sets Normal / Blur , the blur passes and the alpha map.
        Metaball isn't in the post look yet : it and the values below are set here
    */
    public enum SplatLook { Normal , Blur , Metaball }

    [Header( "Splat Look" )]
    public SplatLook splatLook = SplatLook.Normal;
    public Material  splatLookMaterial;

    [Tooltip( "BasicDebugLook : the splats drawn off to the side ( its own shader , so the normal draw never touches it )" )]
    public Shader splatLookShader;

    [Tooltip( "Blur / Metaball are drawn at screen size / this" )]
    public int lookDownsample = 1;

    [Tooltip( "Each one's a horizontal + vertical blur. More : wider and softer" )]
    public int lookBlurPasses = 2;

    // soft alpha : a round falloff across each splat , times the alpha texture ( whole quad )
    public bool softAlpha = false;
    public float softness = .5f;
    public Texture2D alphaTexture = null;

    // blur + metaball : the blur ( depth sigma / falloff are the metaball's depth wise blur )
    public float blurSize = 1.5f;
    public float depthSigma = 1;
    public float depthFalloff = 0;

    // metaball : where the surface is in the blurred coverage , and how round its edges get
    public float threshold = .35f;
    public float edgeSoftness = .05f;
    public float edgeRound = 1.5f;
    public float edgeRoundWidth = .4f;

    // metaball : shading off its normal map
    public float shading = 1;
    public Color lightColor = Color.white;
    public float lightWrap = .5f;
    public float ambient = .35f;
    public Color specColor = Color.white;
    public float specStrength = .6f;
    public float specPower = 32;
    public Color rimColor = Color.white;
    public float rimStrength = .3f;
    public float rimPower = 4;

    private Material lookSplatMaterial; // the splat material's values , on BasicDebugLook
    private Material lookMaterial; // a copy of splatLookMaterial with the values above on it , so the asset's left alone

    private CommandBuffer          lookBuffer;
    private Camera                 lookCamera;
    private RenderTargetIdentifier[] lookTargets;

    // the look textures , under the names SplatLook reads them by
    private static readonly int s_lookColor       = Shader.PropertyToID( "_SplatLookColor" );
    private static readonly int s_lookDepth       = Shader.PropertyToID( "_SplatLookDepth" );
    private static readonly int s_lookColorTemp   = Shader.PropertyToID( "_SplatLookColorTemp" );
    private static readonly int s_lookDepthTemp   = Shader.PropertyToID( "_SplatLookDepthTemp" );
    private static readonly int s_splatNormals    = Shader.PropertyToID( "_SplatNormals" );
    private static readonly int s_splatTexel      = Shader.PropertyToID( "_SplatTexel" );
    private static readonly int s_blurDir         = Shader.PropertyToID( "_BlurDir" );
    private static readonly int s_splatProj       = Shader.PropertyToID( "_SplatProj" );
    private static readonly int s_splatCamToWorld = Shader.PropertyToID( "_SplatCamToWorld" );
    private static readonly int s_splatLightDir   = Shader.PropertyToID( "_SplatLightDir" );

    private void OnEnable()
    {
        if ( splatAmount < 1 ) {
            splatAmount = 1;
        }

        /*textureDescriptor = new RenderTextureDescriptor((int)renderSize.x, (int)renderSize.y, RenderTextureFormat.Depth, 24);
        texture = RenderTexture.GetTemporary(textureDescriptor);
        texture.filterMode = FilterMode.Trilinear;

        textureDescriptor = new RenderTextureDescriptor((int)renderSize.x, (int)renderSize.y, RenderTextureFormat.ARGBFloat, 0);
        colorTexture = RenderTexture.GetTemporary(textureDescriptor);*/


        // Create a color texture
        colorTexture = new RenderTexture( (int)renderSize.x , (int)renderSize.y , 0 , RenderTextureFormat.ARGB32 );
        colorTexture.Create();

        // Create a depth texture
        depthTexture = new RenderTexture( (int)renderSize.x , (int)renderSize.y , 24 , RenderTextureFormat.Depth );
        depthTexture.Create();


        _VertBuffer = new ComputeBuffer( splatAmount , sizeof(float) * structSize );
        StaggerInitialLife( _VertBuffer );
        kernel = shader.FindKernel( kernelName );
        GetNumThreads();
        GetNumGroups();


    }

    private void OnDisable()
    {
        // give the main camera back everything ( it's only set back in LateUpdate, so turned off mid splat it'd stay
        // rendering just Splats + Wren, and that gets saved into the scene )
        if ( Camera.main != null ) {
            Camera.main.clearFlags = CameraClearFlags.Skybox;
            Camera.main.cullingMask = ~0;
        }

        SetOutlineOnly( null , false );
        SetSplatLook( null );

        if ( lookMaterial != null ) {
            DestroyImmediate( lookMaterial );
        }

        if ( lookSplatMaterial != null ) {
            DestroyImmediate( lookSplatMaterial );
        }

        depthTexture.Release();
        colorTexture.Release();

        if ( _VertBuffer != null ) {
            _VertBuffer.Release();
        }
    }


    public void GetNumThreads()
    {
        uint y;
        uint z;
        shader.GetKernelThreadGroupSizes( kernel , out numThreads , out y , out z );
    }

    public void GetNumGroups()
    {
        //numGroups = ((int)splatAmount + ((int)numThreads - 1)) / (int)numThreads;
        numGroups = (int)splatAmount / (int)numThreads;
    }


    // Update is called once per frame
    private static readonly PerfSampler s_perfLateUpdate = Perf.Sampler( "PlaceParticlesOnDepthMap.LateUpdate" , "Rendering" );
    private void LateUpdate()
    {
        using var _perf = s_perfLateUpdate.Auto();

        if ( isActive ) {

            // Set out depth camera properties to be the same as the main camera
            camera.fieldOfView = Camera.main.fieldOfView;
            camera.nearClipPlane = Camera.main.nearClipPlane;
            camera.farClipPlane = Camera.main.farClipPlane;
            camera.aspect = Camera.main.aspect;

            // set our camera to have the same transform as the main camera
            camera.transform.position = Camera.main.transform.position;
            camera.transform.rotation = Camera.main.transform.rotation;

            camera.clearFlags = splatSky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;

            if ( singleRender ) {
                // colour + depth in one go ( the colour depth tested too )
                camera.SetTargetBuffers( colorTexture.colorBuffer , depthTexture.depthBuffer );
                camera.Render();
            } else {
                camera.SetTargetBuffers( depthTexture.colorBuffer , depthTexture.depthBuffer );
                //camera.depthTextureMode = DepthTextureMode.DepthNormals;
                camera.Render();

                camera.targetTexture = colorTexture;
                camera.Render();
            }

            debugDepthRenderer.sharedMaterial.SetTexture( "_MainTex" , depthTexture );

            shader.SetMatrix( "_CameraViewMatrix" , Camera.main.worldToCameraMatrix );
            shader.SetMatrix( "_CameraViewMatrixInverse" , Camera.main.worldToCameraMatrix.inverse );
            shader.SetMatrix( "_CameraProjectionMatrix" , Camera.main.projectionMatrix );
            shader.SetMatrix( "_CameraProjectionMatrixInverse" , Camera.main.projectionMatrix.inverse );
            shader.SetMatrix( "_CameraViewProjectionMatrixInverse" ,
                Camera.main.worldToCameraMatrix.inverse * Camera.main.projectionMatrix.inverse );
            shader.SetVector( "_CameraPosition" , Camera.main.transform.position );
            shader.SetFloat( "_CameraNear" , Camera.main.nearClipPlane );
            shader.SetFloat( "_CameraFar" , Camera.main.farClipPlane );

            God.instance.SetWrenCompute( kernel , shader );

            float x = 1 - Camera.main.farClipPlane / Camera.main.nearClipPlane;
            float y = Camera.main.farClipPlane / Camera.main.nearClipPlane;
            float z = x / Camera.main.farClipPlane;
            float w = y / Camera.main.farClipPlane;

            shader.SetVector( "_ZBufferParams" , new Vector4( x , y , z , w ) );
            shader.SetTexture( kernel , "_DepthTexture" , depthTexture );
            shader.SetTexture( kernel , "_ColorTexture" , colorTexture );

            shader.SetFloat( "_Time" , Time.time );

            shader.SetBuffer( kernel , "_VertBuffer" , _VertBuffer );
            shader.SetInt( "_VertBuffer_COUNT" , splatAmount );
            shader.SetFloat( "_SplatSpeed" , splatSpeed );
            shader.SetFloat( "_NormalForce" , normalForce );
            shader.SetFloat( "_CurlForce" , curlForce );
            shader.SetFloat( "_CurlSize" , curlSize );
            shader.SetFloat( "_NormalOffset" , normalOffset );
            shader.SetFloat( "_CenterBias" , centerBias );
            shader.SetFloat( "_BorderMargin" , borderMargin );
            shader.SetFloat( "_FadeMargin" , fadeMargin );

            shader.Dispatch( kernel , numGroups , 1 , 1 );

            if ( mpb == null ) {
                mpb = new MaterialPropertyBlock();
            }

            mpb.SetBuffer( "_VertBuffer" , _VertBuffer );
            mpb.SetInt( "_Count" , splatAmount );
            mpb.SetFloat( "_Size" , splatSize );
            mpb.SetFloat( "_NormalMatch" , splatMatchAmount );
            mpb.SetFloat( "_HueRandomness" , hueRandomness );
            mpb.SetFloat( "_SaturationRandomness" , saturationRandomness );
            mpb.SetFloat( "_LightnessRandomness" , lightnessRandomness );
            mpb.SetFloat( "_ColorMultiplier" , colorMultiplier );
            mpb.SetTexture( "_SplatTexture" , splatTexture );
            mpb.SetInt( "_SplatTextureSize" , splatTextureSize );
            mpb.SetColor( "_DiscardColor" , splatDiscardColor );
            mpb.SetFloat( "_DiscardCutoff" , splatDiscardCutoff );
            mpb.SetFloat( "_Metaball" , splatLook == SplatLook.Metaball ? 1 : 0 );
            mpb.SetFloat( "_SoftAlpha" , softAlpha ? 1 : 0 );
            mpb.SetFloat( "_Softness" , softness );
            mpb.SetTexture( "_AlphaTexture" , alphaTexture != null ? alphaTexture : Texture2D.whiteTexture );

            bool lookOn = splatLook != SplatLook.Normal && splatLookMaterial != null && splatLookShader != null;

            if ( !lookOn ) {
                Graphics.DrawProcedural( material , new Bounds( transform.position , Vector3.one * 500000 ) , MeshTopology.Triangles ,
                    splatAmount * 3 * 2 , 1 , null , mpb , ShadowCastingMode.Off , true , LayerMask.NameToLayer( "Splats" ) );
            }


            SetOutlineOnly( Camera.main , renderBackground == false && backgroundOutlineOnly );
            SetSplatLook( lookOn ? Camera.main : null ); // after the outline only , so it lands after it on the same camera event

            // turn off main camera if renderBackground is false
            if ( renderBackground == false && !backgroundOutlineOnly ) {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = backgroundColor * backgroundColorMultiplier;

                // turn off all the rendering of all the layers but "Splats" and the foreground ( bird , crystals .. )
                Camera.main.cullingMask = LayerMask.GetMask( "Splats" ) | foregroundLayers;

            } else {
                Camera.main.clearFlags = CameraClearFlags.Skybox;
                Camera.main.cullingMask = ~0;

            }


        } else {
            Camera.main.clearFlags = CameraClearFlags.Skybox;
            Camera.main.cullingMask = ~0;
            SetOutlineOnly( null , false );
            SetSplatLook( null );
        }

    }


    /*
        Outline only : right before transparents ( the splats ) , redraw the screen through the outline shader :
          - foreground pixels ( bird , crystals .. : wherever the foreground depth camera saw them in front ) stay as they are
          - everything else becomes background colour + outlines , and its depth is pushed to the far plane
        so the splats always draw over the background , but still go behind the foreground.
    */
    private void SetOutlineOnly( Camera cam , bool on )
    {
        if ( outlineCamera != null && ( !on || outlineCamera != cam ) ) {
            outlineCamera.RemoveCommandBuffer( CameraEvent.BeforeForwardAlpha , outlineBuffer );
            outlineCamera.RemoveCommandBuffer( CameraEvent.AfterForwardAlpha , outlineOverBuffer );
            outlineCamera = null;
            Camera.onPreCull -= RenderForegroundDepth;
        }

        if ( !on || cam == null ) {
            if ( foregroundCamera != null ) {
                DestroyImmediate( foregroundCamera.gameObject );
            }

            if ( foregroundDepth != null ) {
                foregroundDepth.Release();
                foregroundDepth = null;
            }

            if ( lentDepth != null ) {
                lentDepth.Release();
                lentDepth = null;
            }

            return;
        }

        if ( outlineMaterial == null ) {
            outlineMaterial = new Material( Shader.Find( "PostProcessing/OutlineEffect" ) ) { hideFlags = HideFlags.HideAndDontSave };
        }

        EnsureFullscreenTriangle();

        if ( outlineBuffer == null ) {
            outlineBuffer = new CommandBuffer { name = "Splats : background outline only" };
            int tmp = Shader.PropertyToID( "_SplatOutlineTemp" );
            outlineBuffer.GetTemporaryRT( tmp , -1 , -1 , 0 , FilterMode.Point , RenderTextureFormat.DefaultHDR );
            outlineBuffer.Blit( BuiltinRenderTextureType.CameraTarget , tmp );
            outlineBuffer.SetGlobalTexture( "_MainTex" , tmp );

            // back onto the camera's colour AND depth ( pass 2 writes depth too )
            outlineBuffer.SetRenderTarget( BuiltinRenderTextureType.CameraTarget );
            outlineBuffer.DrawMesh( fullscreenTriangle , Matrix4x4.identity , outlineMaterial , 0 , 2 );

            // the scene copy ( tmp ) stays alive till after the splats : the outlines over the top use its colours
            outlineOverBuffer = new CommandBuffer { name = "Splats : outlines over the top" };
            outlineOverBuffer.SetGlobalTexture( "_MainTex" , tmp );
            outlineOverBuffer.DrawMesh( fullscreenTriangle , Matrix4x4.identity , outlineMaterial , 0 , 3 );
            outlineOverBuffer.ReleaseTemporaryRT( tmp );
        }

        if ( outlineCamera == null ) {
            cam.AddCommandBuffer( CameraEvent.BeforeForwardAlpha , outlineBuffer );
            cam.AddCommandBuffer( CameraEvent.AfterForwardAlpha , outlineOverBuffer );
            outlineCamera = cam;
            Camera.onPreCull += RenderForegroundDepth;
        }

        outlineMaterial.SetTexture( "_ForegroundDepth" , foregroundDepth != null ? foregroundDepth : Texture2D.whiteTexture );
        outlineMaterial.SetFloat( "_HasForeground" , foregroundLayers.value != 0 && foregroundDepth != null ? 1 : 0 );

        cam.depthTextureMode |= DepthTextureMode.Depth;

        if ( outlineSettings != null ) {
            outlineSettings.SetOn( outlineMaterial );
        }

        outlineMaterial.SetFloat( "_OnlyOutline" , 1 );
        outlineMaterial.SetColor( "_BackgroundColor" , backgroundColor * backgroundColorMultiplier );
    }

    private void EnsureFullscreenTriangle()
    {
        if ( fullscreenTriangle == null ) {
            fullscreenTriangle = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            fullscreenTriangle.SetVertices( new List<Vector3> { new( -1 , -1 , 0 ) , new( -1 , 3 , 0 ) , new( 3 , -1 , 0 ) } );
            fullscreenTriangle.SetIndices( new[] { 0 , 1 , 2 } , MeshTopology.Triangles , 0 , false );
            fullscreenTriangle.bounds = new Bounds( Vector3.zero , Vector3.one * 100000 );
        }
    }


    /*
        Blur / Metaball : right before transparents ( where the splats would've drawn ) :
          1 ) the splats into their own targets ( BasicDebug pass 1 ) : premultiplied colour , and ( eye depth , coverage )
          2 ) blurred ( metaball : the depth's blurred depth wise )
          3 ) metaball : the normal map from the blurred depth
          4 ) composited over the camera , depth tested , so the foreground still goes in front
        rebuilt every frame ( the size / settings / camera can all change ) , and taken off + put back on so it always
        runs after the outline only background
    */
    private void SetSplatLook( Camera cam )
    {
        if ( lookCamera != null ) {
            lookCamera.RemoveCommandBuffer( CameraEvent.BeforeForwardAlpha , lookBuffer );
            lookCamera = null;
        }

        if ( cam == null ) {
            return;
        }

        if ( lookBuffer == null ) {
            lookBuffer  = new CommandBuffer { name = "Splats : blur / metaball" };
            lookTargets = new RenderTargetIdentifier[] { s_lookColor , s_lookDepth };
        }

        EnsureFullscreenTriangle();

        if ( lookMaterial == null || lookMaterial.shader != splatLookMaterial.shader ) {
            lookMaterial = new Material( splatLookMaterial ) { hideFlags = HideFlags.HideAndDontSave };
        }

        if ( lookSplatMaterial == null ) {
            lookSplatMaterial = new Material( splatLookShader ) { hideFlags = HideFlags.HideAndDontSave };
        }

        lookSplatMaterial.CopyPropertiesFromMaterial( material );

        // blur : no depth test , the foreground's kept in front by looking ( SplatLook _ForegroundMode ).
        // Background drawn : nothing kept , the splats go over all of it
        float foregroundMode = 0;
        if ( renderBackground == false ) {
            foregroundMode = backgroundOutlineOnly ? ( foregroundLayers.value != 0 ? 1 : 0 ) : 2;
        }
        lookMaterial.SetFloat( "_ForegroundMode" , foregroundMode );
        cam.depthTextureMode |= DepthTextureMode.Depth;

        lookMaterial.SetFloat( "_BlurSize" , blurSize );
        lookMaterial.SetFloat( "_DepthSigma" , depthSigma );
        lookMaterial.SetFloat( "_DepthFalloff" , depthFalloff );
        lookMaterial.SetFloat( "_Threshold" , threshold );
        lookMaterial.SetFloat( "_EdgeSoftness" , edgeSoftness );
        lookMaterial.SetFloat( "_EdgeRound" , edgeRound );
        lookMaterial.SetFloat( "_EdgeRoundWidth" , edgeRoundWidth );
        lookMaterial.SetFloat( "_Shading" , shading );
        lookMaterial.SetColor( "_LightColor" , lightColor );
        lookMaterial.SetFloat( "_LightWrap" , lightWrap );
        lookMaterial.SetFloat( "_Ambient" , ambient );
        lookMaterial.SetColor( "_SpecTint" , specColor );
        lookMaterial.SetFloat( "_SpecStrength" , specStrength );
        lookMaterial.SetFloat( "_SpecPower" , specPower );
        lookMaterial.SetColor( "_RimColor" , rimColor );
        lookMaterial.SetFloat( "_RimStrength" , rimStrength );
        lookMaterial.SetFloat( "_RimPower" , rimPower );

        bool metaball = splatLook == SplatLook.Metaball;
        int  w        = Mathf.Max( 1 , cam.pixelWidth / Mathf.Max( 1 , lookDownsample ) );
        int  h        = Mathf.Max( 1 , cam.pixelHeight / Mathf.Max( 1 , lookDownsample ) );

        var cmd = lookBuffer;
        cmd.Clear();

        // the blur doesn't care about depth : just the colour , no depth buffer , nothing extra to blur
        cmd.GetTemporaryRT( s_lookColor , w , h , metaball ? 24 : 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
        cmd.GetTemporaryRT( s_lookColorTemp , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
        if ( metaball ) {
            cmd.GetTemporaryRT( s_lookDepth , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.RGFloat );
            cmd.GetTemporaryRT( s_lookDepthTemp , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.RGFloat );
        }

        // 1 ) metaball : nearest sphere wins ( the colour's depth buffer ) , blur : laid over each other like Normal draws them
        if ( metaball ) {
            cmd.SetRenderTarget( lookTargets , s_lookColor );
        } else {
            cmd.SetRenderTarget( s_lookColor );
        }

        cmd.ClearRenderTarget( metaball , true , Color.clear );
        cmd.SetViewProjectionMatrices( cam.worldToCameraMatrix , cam.projectionMatrix );
        cmd.DrawProcedural( Matrix4x4.identity , lookSplatMaterial , metaball ? 0 : 1 , MeshTopology.Triangles , splatAmount * 3 * 2 , 1 , mpb );

        // 2 )
        cmd.SetGlobalVector( s_splatTexel , new Vector4( 1f / w , 1f / h , w , h ) );
        for ( int i = 0; i < lookBlurPasses; i++ ) {
            BlurLook( cmd , s_lookColor , s_lookColorTemp , 0 );
            if ( metaball ) {
                BlurLook( cmd , s_lookDepth , s_lookDepthTemp , 1 );
            }
        }

        // 3 )
        Matrix4x4 proj = cam.projectionMatrix;
        Light     sun  = RenderSettings.sun;
        cmd.SetGlobalVector( s_splatProj , new Vector4( proj.m00 , proj.m11 , 0 , 0 ) );
        cmd.SetGlobalMatrix( s_splatCamToWorld , cam.cameraToWorldMatrix );
        cmd.SetGlobalVector( s_splatLightDir , sun != null ? -sun.transform.forward : Vector3.up );

        if ( metaball ) {
            cmd.GetTemporaryRT( s_splatNormals , w , h , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
            cmd.Blit( s_lookDepth , s_splatNormals , lookMaterial , 2 );
            cmd.SetGlobalTexture( s_splatNormals , s_splatNormals );
        }

        // bound by hand : an unbound texture reads as white , and the composite would cover the whole screen with it
        cmd.SetGlobalTexture( s_lookColor , s_lookColor );
        if ( metaball ) {
            cmd.SetGlobalTexture( s_lookDepth , s_lookDepth );
        }

        // 4 )
        cmd.SetRenderTarget( BuiltinRenderTextureType.CameraTarget );
        cmd.SetViewProjectionMatrices( cam.worldToCameraMatrix , cam.projectionMatrix );
        cmd.DrawMesh( fullscreenTriangle , Matrix4x4.identity , lookMaterial , 0 , metaball ? 4 : 3 );

        cmd.ReleaseTemporaryRT( s_lookColor );
        cmd.ReleaseTemporaryRT( s_lookColorTemp );
        if ( metaball ) {
            cmd.ReleaseTemporaryRT( s_lookDepth );
            cmd.ReleaseTemporaryRT( s_lookDepthTemp );
            cmd.ReleaseTemporaryRT( s_splatNormals );
        }

        cam.AddCommandBuffer( CameraEvent.BeforeForwardAlpha , lookBuffer );
        lookCamera = cam;
    }

    // horizontal then vertical , back into tex
    private void BlurLook( CommandBuffer cmd , int tex , int temp , int pass )
    {
        cmd.SetGlobalVector( s_blurDir , new Vector4( 1 , 0 , 0 , 0 ) );
        cmd.Blit( tex , temp , lookMaterial , pass );
        cmd.SetGlobalVector( s_blurDir , new Vector4( 0 , 1 , 0 , 0 ) );
        cmd.Blit( temp , tex , lookMaterial , pass );
    }


    // just before the main camera culls ( so it's exactly where the main camera is this frame ) : the foreground's depth
    private void RenderForegroundDepth( Camera cam )
    {
        if ( ( cam != outlineCamera && cam != lentCamera ) || foregroundLayers.value == 0 ) {
            return;
        }

        // a lent camera gets its own , so the main one's isn't resized back and forth
        ref RenderTexture depth = ref ( cam == lentCamera ? ref lentDepth : ref foregroundDepth );

        int w = cam.pixelWidth , h = cam.pixelHeight;
        if ( depth == null || depth.width != w || depth.height != h ) {
            if ( depth != null ) {
                depth.Release();
            }

            depth = new RenderTexture( w , h , 24 , RenderTextureFormat.Depth ) { name = "Splat Foreground Depth" , hideFlags = HideFlags.HideAndDontSave };
            depth.Create();
        }

        outlineMaterial.SetTexture( "_ForegroundDepth" , depth );
        outlineMaterial.SetFloat( "_HasForeground" , 1 );
        Shader.SetGlobalTexture( "_SplatForegroundDepth" , depth ); // the blur look's composite keeps the foreground in front with it

        if ( foregroundCamera == null ) {
            var go = new GameObject( "Splat Foreground Depth Camera" ) { hideFlags = HideFlags.HideAndDontSave };
            foregroundCamera = go.AddComponent<Camera>();
            foregroundCamera.enabled = false;
        }

        foregroundCamera.CopyFrom( cam );
        foregroundCamera.cullingMask = foregroundLayers & ~LayerMask.GetMask( "Splats" );
        foregroundCamera.clearFlags = CameraClearFlags.Depth;
        foregroundCamera.depthTextureMode = DepthTextureMode.None;
        foregroundCamera.allowHDR = false;
        foregroundCamera.allowMSAA = false;

        // a throwaway colour buffer next to the depth : a depth only target has no colour format , and Unity can try
        // to make a target with neither ( "colorFormat & depthStencilFormat cannot both be none" )
        RenderTexture color = RenderTexture.GetTemporary( w , h , 0 , RenderTextureFormat.R8 );
        foregroundCamera.SetTargetBuffers( color.colorBuffer , depth.depthBuffer );
        foregroundCamera.Render();
        foregroundCamera.targetTexture = null;
        RenderTexture.ReleaseTemporary( color );
    }


    /*
        Lend : another camera that should look like the main one ( the capture's lenses ) , for one render. The
        outline only background lives in command buffers on the main camera , and CopyFrom leaves those behind
    */
    private Camera        lentCamera;
    private RenderTexture lentDepth;

    public void Lend( Camera cam , bool on )
    {
        if ( cam == null || outlineCamera == null || cam == outlineCamera ) {
            return;
        }

        cam.RemoveCommandBuffer( CameraEvent.BeforeForwardAlpha , outlineBuffer );
        cam.RemoveCommandBuffer( CameraEvent.AfterForwardAlpha , outlineOverBuffer );
        lentCamera = null;

        if ( on ) {
            cam.AddCommandBuffer( CameraEvent.BeforeForwardAlpha , outlineBuffer );
            cam.AddCommandBuffer( CameraEvent.AfterForwardAlpha , outlineOverBuffer );
            cam.depthTextureMode |= DepthTextureMode.Depth;
            lentCamera = cam;
        } else {
            outlineMaterial.SetTexture( "_ForegroundDepth" , foregroundDepth != null ? foregroundDepth : Texture2D.whiteTexture );
        }
    }

    public void Reset()
    {

        if ( _VertBuffer != null ) {
            _VertBuffer.Release();
        }


        if ( splatAmount < 1 ) {
            splatAmount = 1;
        }

        _VertBuffer = new ComputeBuffer( splatAmount , sizeof(float) * structSize );
        StaggerInitialLife( _VertBuffer );
    }

    // Spread initial life values across [0,1] so particles die and respawn at different
    // times from the start instead of all decaying together in the first frame.
    // Pos.x is parked off-screen (100000) so un-spawned particles don't render.
    private void StaggerInitialLife( ComputeBuffer buf )
    {
        var data = new float[splatAmount * structSize];
        for ( int i = 0; i < splatAmount; i++ ) {
            data[i * structSize + 0]  = 100000f;                        // pos.x — off screen
            data[i * structSize + 14] = (float)i / (float)splatAmount;  // life — evenly staggered
        }
        buf.SetData( data );
    }
}