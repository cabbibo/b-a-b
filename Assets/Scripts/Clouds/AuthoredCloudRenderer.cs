using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;

/*

    Draws every AuthoredCloud , for the game's camera and the scene view : after the transparent things and before the post ,
    the same place the heaven clouds go in. Half resolution , furthest cloud first ( AuthoredCloud.shader ).

    It's only there while there's an AuthoredCloud switched on. With none , no camera has anything added to it.

    The heaven clouds ( Clouds.shader ) go in after , and get told where these are ( _AuthoredCloudsOn , _AuthoredCloudDist ,
    _AuthoredCloudTex ) , so the ones behind don't get drawn over them.

*/
public static class AuthoredCloudRenderer
{
    const CameraEvent When  = CameraEvent.AfterForwardAlpha;
    const CameraEvent After = CameraEvent.AfterEverything;

    // 1 = full resolution , 2 = half , 4 = quarter
    public static int downsample = 2;

    class View
    {
        public CommandBuffer draw = new CommandBuffer { name = "Authored Clouds" };
        public CommandBuffer done = new CommandBuffer { name = "Authored Clouds Done" };
        public RenderTexture color , dist;
    }

    static readonly Dictionary<Camera , View> views   = new();
    static readonly List<AuthoredCloud>       sorted  = new();
    static readonly List<Camera>              gone    = new();
    static readonly Plane[]                   planes  = new Plane[ 6 ];
    static readonly RenderTargetIdentifier[]  targets = new RenderTargetIdentifier[ 2 ];

    static Material              material;
    static MaterialPropertyBlock block;
    static bool                  hooked;

    static Light sun;
    static int   lastSunSearch = -999;
    static Vector3 sorting;

    static readonly int SceneDepthId = Shader.PropertyToID( "_ACBufferDepth" );
    static readonly int OnId         = Shader.PropertyToID( "_AuthoredCloudsOn" );
    static readonly int DistId       = Shader.PropertyToID( "_AuthoredCloudDist" );
    static readonly int TexId        = Shader.PropertyToID( "_AuthoredCloudTex" );


    // toward the sun , found the way CloudsEffect does
    public static Vector3 SunDir
    {
        get
        {
            if ( ( sun == null || !sun.isActiveAndEnabled ) && Mathf.Abs( Time.frameCount - lastSunSearch ) > 60 ) {
                lastSunSearch = Time.frameCount;
                sun = RenderSettings.sun;
                if ( sun == null ) {
                    foreach ( var l in Object.FindObjectsOfType<Light>() ) {
                        if ( l.type != LightType.Directional || !l.isActiveAndEnabled ) continue;
                        sun = l;
                        break;
                    }
                }
            }
            return sun != null ? -sun.transform.forward : new Vector3( .3f , .8f , .5f ).normalized;
        }
    }


    // the clouds call this as they come and go
    public static void Refresh()
    {
        bool want = AuthoredCloud.all.Count > 0;
        if ( want == hooked ) return;
        hooked = want;

        if ( want ) {
            Camera.onPreCull += OnPreCull;
            return;
        }

        Camera.onPreCull -= OnPreCull;
        foreach ( var v in views ) Release( v.Key , v.Value );
        views.Clear();
        Shader.SetGlobalFloat( OnId , 0 );

        if ( material != null ) {
            if ( Application.isPlaying ) Object.Destroy( material );
            else Object.DestroyImmediate( material );
            material = null;
        }
    }

    static void Release( Camera cam , View v )
    {
        if ( cam != null ) {
            cam.RemoveCommandBuffer( When , v.draw );
            cam.RemoveCommandBuffer( After , v.done );
        }
        v.draw.Release();
        v.done.Release();
        Release( ref v.color );
        Release( ref v.dist );
    }

    static void Release( ref RenderTexture rt )
    {
        if ( rt == null ) return;
        rt.Release();
        if ( Application.isPlaying ) Object.Destroy( rt );
        else Object.DestroyImmediate( rt );
        rt = null;
    }

    static bool Wants( Camera cam )
    {
        if ( cam.cameraType == CameraType.SceneView ) return true;
        if ( cam.cameraType != CameraType.Game ) return false;
        var main = Application.isPlaying && God.instance != null && God.camera != null ? God.camera : Camera.main;
        return cam == main;
    }


    private static readonly PerfSampler s_perfDraw = Perf.Sampler( "AuthoredCloudRenderer.OnPreCull" , "Rendering" );
    static void OnPreCull( Camera cam )
    {
        using var _perf = s_perfDraw.Auto();

        // cameras that went away
        gone.Clear();
        foreach ( var v in views.Keys ) if ( v == null ) gone.Add( v );
        foreach ( var c in gone ) {
            Release( null , views[ c ] );
            views.Remove( c );
        }

        views.TryGetValue( cam , out var view );
        view?.draw.Clear();
        view?.done.Clear();

        if ( !Wants( cam ) ) return;

        // the ones it can see , furthest first
        GeometryUtility.CalculateFrustumPlanes( cam , planes );
        sorting = cam.transform.position;
        sorted.Clear();
        foreach ( var c in AuthoredCloud.all ) {
            if ( !c.Ready ) continue;
            var b = c.WorldBounds;
            if ( b.SqrDistance( sorting ) > c.maxDistance * c.maxDistance ) continue;
            if ( GeometryUtility.TestPlanesAABB( planes , b ) ) sorted.Add( c );
        }
        if ( sorted.Count == 0 ) return;
        sorted.Sort( FurthestFirst );

        if ( material == null ) {
            var shader = Shader.Find( "Hidden/AuthoredCloud" );
            if ( shader == null || !shader.isSupported ) return;
            material = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
        }
        if ( block == null ) block = new MaterialPropertyBlock();

        if ( view == null ) {
            views[ cam ] = view = new View();
            cam.AddCommandBuffer( When , view.draw );
            cam.AddCommandBuffer( After , view.done );
        }

        cam.depthTextureMode |= DepthTextureMode.Depth;
        cam.forceIntoRenderTexture = true;

        int down = Mathf.Clamp( downsample , 1 , 4 );
        int w    = Mathf.Max( 1 , cam.pixelWidth / down );
        int h    = Mathf.Max( 1 , cam.pixelHeight / down );
        if ( view.color == null || view.color.width != w || view.color.height != h ) {
            Release( ref view.color );
            Release( ref view.dist );
            view.color = Target( w , h , RenderTextureFormat.ARGBHalf , FilterMode.Bilinear , "Authored Clouds" );
            view.dist = Target( w , h , RenderTextureFormat.RFloat , FilterMode.Point , "Authored Cloud Distance" );
        }

        var cmd = view.draw;

        // the scene's depth , at this size
        cmd.GetTemporaryRT( SceneDepthId , w , h , 0 , FilterMode.Point , RenderTextureFormat.RFloat );
        cmd.SetRenderTarget( SceneDepthId );
        cmd.DrawProcedural( Matrix4x4.identity , material , 2 , MeshTopology.Triangles , 3 );

        // nothing there yet
        cmd.SetRenderTarget( view.dist );
        cmd.ClearRenderTarget( false , true , new Color( 1e9f , 0 , 0 , 0 ) );
        cmd.SetRenderTarget( view.color );
        cmd.ClearRenderTarget( false , true , new Color( 0 , 0 , 0 , 1 ) );

        targets[ 0 ] = view.color;
        targets[ 1 ] = view.dist;
        cmd.SetRenderTarget( targets , view.color );
        foreach ( var c in sorted ) cmd.DrawProcedural( Matrix4x4.identity , material , 0 , MeshTopology.Triangles , 3 , 1 , c.Block( cam ) );

        // over the scene
        block.SetTexture( "_ACBuffer" , view.color );
        block.SetVector( "_ACBufferSize" , new Vector4( 1f / w , 1f / h , w , h ) );
        cmd.SetRenderTarget( BuiltinRenderTextureType.CameraTarget );
        cmd.DrawProcedural( Matrix4x4.identity , material , 1 , MeshTopology.Triangles , 3 , 1 , block );
        cmd.ReleaseTemporaryRT( SceneDepthId );

        // for the heaven clouds , till this camera's done
        cmd.SetGlobalTexture( DistId , view.dist );
        cmd.SetGlobalTexture( TexId , view.color );
        cmd.SetGlobalFloat( OnId , 1 );
        view.done.SetGlobalFloat( OnId , 0 );
    }

    static int FurthestFirst( AuthoredCloud a , AuthoredCloud b )
    {
        return b.WorldBounds.SqrDistance( sorting ).CompareTo( a.WorldBounds.SqrDistance( sorting ) );
    }

    static RenderTexture Target( int w , int h , RenderTextureFormat format , FilterMode filter , string label )
    {
        var rt = new RenderTexture( w , h , 0 , format , RenderTextureReadWrite.Linear ) { filterMode = filter , name = label , hideFlags = HideFlags.HideAndDontSave };
        rt.Create();
        return rt;
    }
}
