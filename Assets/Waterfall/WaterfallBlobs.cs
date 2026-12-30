using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/*

    Waterfall Blobs : draws a waterfall as drops that flow down its strands and melt into each other , instead of its mesh
    ( Use Particles on the Waterfall )

        drops     : nothing's simulated. Each strand is walked down once with real gravity ( faster as it drops , slower after it hits
                    something ) , and a drop is wherever that puts it at this time. So they can all be placed in the vertex shader
        metaballs : the drops get added up into a half size texture , and wherever there's enough of them there's water
        optics    : then once over the screen : bends what's behind it , reflects the sky , sun , foam where it's hit something

    The strands are read back out of the fall's own mesh , so it's always the same shape , blends + widths too.
    All of the falls share one pass. Further than Until ( and in reflections ) it's the mesh again.

*/
public static class WaterfallBlobs
{
    [System.Serializable]
    public class Settings
    {
        [Tooltip( "Drops in each strand up close. Fewer = bigger ones" )]
        [Range( 20 , 2000 )] public int drops = 600;
        [Tooltip( "How big they are , next to how big they have to be to cover it" )]
        [Range( .3f , 3 )] public float size = 1.1f;
        [Tooltip( "How long they get as they speed up" )]
        [Range( 0 , 3 )] public float stretch = 1;
        [Tooltip( "How much drop it takes to be water. Lower : they melt together more , higher : more separate drops" )]
        [Range( .05f , 2 )] public float melt = .4f;
        [Tooltip( "1 = real gravity" )]
        [Range( .1f , 3 )] public float speed = 1;
        [Tooltip( "How much it bends what's behind it" )]
        [Range( 0 , 4 )] public float refraction = 1;
        [Tooltip( "How much of the sky's in it" )]
        [Range( 0 , 1 )] public float reflection = .5f;
        [Tooltip( "White where it's hit something , and on its edges" )]
        [Range( 0 , 2 )] public float foam = 1;
        [Tooltip( "Steps in the light , like the rest of the paint" )]
        [Range( 1 , 12 )] public int lightSteps = 4;
        public Color color = new Color( .5f , .78f , .95f );
        [Tooltip( "Meters away it goes back to being the mesh" )]
        public float until = 1500;
    }

    const int Samples = 64; // down each strand , the same time apart

    class Flow
    {
        public Mesh mesh; // what it was made from
        public Matrix4x4 matrix;
        public float speed;
        public int strands;
        public ComputeBuffer points; // xyz : where , w : how fast
        public ComputeBuffer sides;  // xyz : side to side , w : foam
        public ComputeBuffer times;  // x : seconds from top to bottom , y : with real gravity
        public MaterialPropertyBlock block;

        public void Release()
        {
            points?.Release(); sides?.Release(); times?.Release();
            points = sides = times = null;
            mesh = null;
        }
    }

    static readonly Dictionary<Waterfall , Flow> falls = new();
    static readonly List<Waterfall> showing = new();
    static readonly Dictionary<Camera , CommandBuffer> attached = new();
    static readonly Stack<CommandBuffer> spare = new();
    static readonly Plane[] planes = new Plane[6];
    static Material material;
    static Light sun;

    const CameraEvent When = CameraEvent.BeforeForwardAlpha; // after the ground + ocean , before the mist


    public static void Add( Waterfall fall )
    {
        if ( falls.Count == 0 ) {
            Camera.onPreCull += PreCull;
            Camera.onPostRender += PostRender;
        }
        if ( !falls.ContainsKey( fall ) ) {
            falls.Add( fall , new Flow() );
        }
    }

    public static void Remove( Waterfall fall )
    {
        if ( !falls.TryGetValue( fall , out var flow ) ) {
            return;
        }

        flow.Release();
        falls.Remove( fall );
        HideMesh( fall , false );

        if ( falls.Count == 0 ) {
            Camera.onPreCull -= PreCull;
            Camera.onPostRender -= PostRender;
            foreach (var kv in attached) {
                if ( kv.Key != null ) kv.Key.RemoveCommandBuffer( When , kv.Value );
                kv.Value.Release();
            }
            attached.Clear();
            while ( spare.Count > 0 ) spare.Pop().Release();
        }
    }

    // ( isn't saved , so there's nothing to put back )
    static void HideMesh( Waterfall fall , bool hide )
    {
        if ( fall == null ) {
            return;
        }
        if ( fall.TryGetComponent<MeshRenderer>( out var r ) && r.forceRenderingOff != hide ) {
            r.forceRenderingOff = hide;
        }
        if ( fall.lodRenderers != null ) {
            foreach (var lod in fall.lodRenderers) {
                if ( lod != null && lod.forceRenderingOff != hide ) lod.forceRenderingOff = hide;
            }
        }
    }


    static void PreCull( Camera cam )
    {
        Detach( cam );
        showing.Clear();

        bool can = ( cam.cameraType == CameraType.Game || cam.cameraType == CameraType.SceneView ) && !cam.orthographic && Setup();
        bool planesMade = false;

        foreach (var (fall , flow) in falls) {
            if ( fall == null ) continue;

            var r = fall.GetComponent<MeshRenderer>();
            bool on = can && fall.useParticles && r != null && r.enabled && ( cam.cullingMask & ( 1 << fall.gameObject.layer ) ) != 0
                && r.bounds.SqrDistance( cam.transform.position ) < fall.particles.until * fall.particles.until
                && Make( fall , flow );
            HideMesh( fall , on );
            if ( !on ) continue;

            if ( !planesMade ) {
                GeometryUtility.CalculateFrustumPlanes( cam , planes );
                planesMade = true;
            }
            var bounds = r.bounds;
            bounds.Expand( 10 );
            if ( GeometryUtility.TestPlanesAABB( planes , bounds ) ) showing.Add( fall );
        }

        if ( showing.Count > 0 ) {
            cam.depthTextureMode |= DepthTextureMode.Depth;
            Draw( cam );
        }
    }

    static void PostRender( Camera cam ) => Detach( cam );

    static void Detach( Camera cam )
    {
        if ( attached.TryGetValue( cam , out var cmd ) ) {
            cam.RemoveCommandBuffer( When , cmd );
            attached.Remove( cam );
            spare.Push( cmd );
        }
    }

    static bool Setup()
    {
        if ( material == null ) {
            var shader = Resources.Load<Shader>( "Shaders/Special/waterfallBlobs" );
            if ( shader == null || !shader.isSupported ) return false;
            material = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
        }
        return true;
    }

    static class ID
    {
        public static readonly int field = Shader.PropertyToID( "_BlobField" ) , look = Shader.PropertyToID( "_BlobLook" ) , behind = Shader.PropertyToID( "_BlobBehind" );
    }

    static readonly RenderTargetIdentifier[] targets = { ID.field , ID.look };

    static void Draw( Camera cam )
    {
        var cmd = spare.Count > 0 ? spare.Pop() : new CommandBuffer { name = "Waterfall Blobs" };
        cmd.Clear();
        int w = Mathf.Max( 1 , cam.pixelWidth ) , h = Mathf.Max( 1 , cam.pixelHeight );
        var view = cam.worldToCameraMatrix;
        var proj = cam.projectionMatrix;

        if ( sun == null || !sun.isActiveAndEnabled ) {
            sun = RenderSettings.sun;
            if ( sun == null ) {
                foreach (var l in Object.FindObjectsByType<Light>( FindObjectsSortMode.None )) {
                    if ( l.type == LightType.Directional && ( sun == null || l.intensity > sun.intensity ) ) sun = l;
                }
            }
        }

        cmd.SetGlobalMatrix( "_BlobView" , view );
        cmd.SetGlobalMatrix( "_BlobViewProj" , GL.GetGPUProjectionMatrix( proj , true ) * view );
        cmd.SetGlobalVector( "_BlobLens" , new Vector4( 1 / proj.m00 , 1 / proj.m11 , w , h ) );
        cmd.SetGlobalVector( "_BlobEye" , cam.transform.position );
        cmd.SetGlobalVector( "_BlobSunDir" , sun != null ? -sun.transform.forward : Vector3.up );
        cmd.SetGlobalColor( "_BlobSunColor" , sun != null ? sun.color.linear * sun.intensity : Color.white );

        cmd.GetTemporaryRT( ID.field , ( w + 1 ) / 2 , ( h + 1 ) / 2 , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
        cmd.GetTemporaryRT( ID.look , ( w + 1 ) / 2 , ( h + 1 ) / 2 , 0 , FilterMode.Bilinear , RenderTextureFormat.ARGBHalf );
        cmd.GetTemporaryRT( ID.behind , w , h , 0 , FilterMode.Bilinear , cam.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default );
        cmd.Blit( BuiltinRenderTextureType.CameraTarget , ID.behind );

        // each fall by itself , so they can all have their own settings
        foreach (var fall in showing) {
            var flow = falls[fall];
            var s = fall.particles;
            float away = Mathf.Sqrt( fall.GetComponent<MeshRenderer>().bounds.SqrDistance( cam.transform.position ) );

            // fewer and bigger further away. The last ones shrink away instead of popping
            float drops = Mathf.Max( 12 , s.drops * Mathf.Clamp( 150 / Mathf.Max( away , 1 ) , .15f , 1 ) );
            int count = Mathf.CeilToInt( drops );

            var b = flow.block;
            b.SetBuffer( "_Flow" , flow.points );
            b.SetBuffer( "_FlowSides" , flow.sides );
            b.SetBuffer( "_FlowTimes" , flow.times );
            b.SetInt( "_Samples" , Samples );
            b.SetInt( "_Drops" , count );
            b.SetFloat( "_DropsNow" , drops );
            b.SetVector( "_Shape" , new Vector4( s.size / Mathf.Sqrt( drops ) , s.stretch , s.melt , s.foam ) );
            b.SetVector( "_Optics" , new Vector4( s.refraction , s.reflection , s.lightSteps , 0 ) );
            b.SetColor( "_Water" , s.color );

            cmd.SetRenderTarget( targets , ID.field );
            cmd.ClearRenderTarget( false , true , Color.clear );
            cmd.DrawProcedural( Matrix4x4.identity , material , 0 , MeshTopology.Triangles , flow.strands * count * 6 , 1 , b );

            cmd.SetRenderTarget( BuiltinRenderTextureType.CameraTarget );
            cmd.DrawProcedural( Matrix4x4.identity , material , 1 , MeshTopology.Triangles , 3 , 1 , b );
        }

        cmd.ReleaseTemporaryRT( ID.field );
        cmd.ReleaseTemporaryRT( ID.look );
        cmd.ReleaseTemporaryRT( ID.behind );

        cam.AddCommandBuffer( When , cmd );
        attached[cam] = cmd;
    }


    // The strands , out of the mesh ( two verts across for each point , uv.y goes back to 0 where a new one starts )
    static bool Make( Waterfall fall , Flow flow )
    {
        var mesh = fall.GetComponent<MeshFilter>().sharedMesh;
        var matrix = fall.transform.localToWorldMatrix;
        float speedUp = Mathf.Max( .01f , fall.particles.speed );

        if ( mesh == null || !mesh.isReadable ) return false;
        if ( flow.mesh == mesh && flow.matrix == matrix && flow.speed == speedUp && flow.points != null ) return true;

        flow.Release();

        var verts = mesh.vertices;
        var uvs = mesh.uv;
        if ( verts.Length < 4 || uvs.Length != verts.Length ) return false;

        var points = new List<Vector4>();
        var sides = new List<Vector4>();
        var times = new List<Vector4>();
        var middle = new List<Vector3>();
        var side = new List<Vector3>();

        for ( int v = 0; v + 1 < verts.Length; v += 2 ) {
            if ( v > 0 && uvs[v].y <= uvs[v - 2].y ) {
                AddStrand( middle , side , speedUp , points , sides , times );
                middle.Clear();
                side.Clear();
            }
            Vector3 a = matrix.MultiplyPoint3x4( verts[v] ) , b = matrix.MultiplyPoint3x4( verts[v + 1] );
            middle.Add( ( a + b ) * .5f );
            side.Add( b - a );
        }
        AddStrand( middle , side , speedUp , points , sides , times );

        if ( times.Count == 0 ) return false;

        flow.strands = times.Count;
        flow.points = new ComputeBuffer( points.Count , 16 );
        flow.sides = new ComputeBuffer( sides.Count , 16 );
        flow.times = new ComputeBuffer( times.Count , 16 );
        flow.points.SetData( points );
        flow.sides.SetData( sides );
        flow.times.SetData( times );
        flow.block ??= new MaterialPropertyBlock();
        flow.mesh = mesh;
        flow.matrix = matrix;
        flow.speed = speedUp;
        return true;
    }

    static readonly List<float> at = new() , fast = new() , foamy = new();

    static void AddStrand( List<Vector3> middle , List<Vector3> side , float speedUp , List<Vector4> points , List<Vector4> sides , List<Vector4> times )
    {
        int n = middle.Count;
        if ( n < 2 ) return;

        // when it gets to each point , how fast , and how foamy it is by then
        at.Clear(); fast.Clear(); foamy.Clear();
        at.Add( 0 ); fast.Add( 2 ); foamy.Add( 0 );

        for ( int j = 1; j < n; j++ ) {
            Vector3 step = middle[j] - middle[j - 1];
            float length = Mathf.Max( step.magnitude , .001f );
            float before = fast[j - 1];
            float speed = Mathf.Sqrt( Mathf.Max( 4 , before * before - 2 * 9.81f * step.y ) );
            float seconds = length / ( ( before + speed ) * .5f );
            float foam = foamy[j - 1] * Mathf.Exp( -seconds * 1.2f );

            // turning a corner is hitting something : it only keeps what was already going the new way
            if ( j + 1 < n ) {
                float keeps = Mathf.Clamp( Vector3.Dot( step / length , ( middle[j + 1] - middle[j] ).normalized ) , .25f , 1 );
                foam = Mathf.Clamp01( foam + ( 1 - keeps ) * speed * .05f );
                speed = Mathf.Max( 2 , speed * keeps );
            }

            at.Add( at[j - 1] + seconds ); fast.Add( speed ); foamy.Add( foam );
        }

        float total = at[n - 1];
        int k = 1;
        for ( int i = 0; i < Samples; i++ ) {
            float t = total * i / ( Samples - 1 );
            while ( k < n - 1 && at[k] < t ) k++;
            float f = Mathf.InverseLerp( at[k - 1] , at[k] , t );
            Vector4 p = Vector3.Lerp( middle[k - 1] , middle[k] , f );
            Vector4 s = Vector3.Lerp( side[k - 1] , side[k] , f );
            p.w = Mathf.Lerp( fast[k - 1] , fast[k] , f );
            s.w = Mathf.Lerp( foamy[k - 1] , foamy[k] , f );
            points.Add( p );
            sides.Add( s );
        }
        times.Add( new Vector4( total / speedUp , total , 0 , 0 ) );
    }
}
