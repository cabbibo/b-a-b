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

            Graphics.DrawProcedural( material , new Bounds( transform.position , Vector3.one * 500000 ) , MeshTopology.Triangles ,
                splatAmount * 3 * 2 , 1 , null , mpb , ShadowCastingMode.Off , true , LayerMask.NameToLayer( "Splats" ) );


            SetOutlineOnly( Camera.main , renderBackground == false && backgroundOutlineOnly );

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

        if ( fullscreenTriangle == null ) {
            fullscreenTriangle = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            fullscreenTriangle.SetVertices( new List<Vector3> { new( -1 , -1 , 0 ) , new( -1 , 3 , 0 ) , new( 3 , -1 , 0 ) } );
            fullscreenTriangle.SetIndices( new[] { 0 , 1 , 2 } , MeshTopology.Triangles , 0 , false );
            fullscreenTriangle.bounds = new Bounds( Vector3.zero , Vector3.one * 100000 );
        }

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
        foregroundCamera.targetTexture = depth;
        foregroundCamera.Render();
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