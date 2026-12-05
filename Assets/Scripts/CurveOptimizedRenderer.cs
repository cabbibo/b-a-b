using System.Collections.Generic;
using MagicCurve;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;
using static Unity.Mathematics.math;

/*
 * Curve Optimized Renderer : draws a curve ( Magic Curve, Curves On Curve, Unity Spline, later
 * Quill strokes ) as tubes or ribbons with lots of triangles near the camera and few far away.
 *
 * How : every curve gets sampled once at the NEAR resolution into strands ( a list of points with
 * a frame + width ). Each strand gets cut into chunks, and each chunk gets a few meshes baked :
 * LOD 0 uses every sample, LOD 1 every 2nd, LOD 2 every 4th ... down to the FAR resolution, with
 * the radial segments going from near to far too. Right before each camera renders, every chunk
 * draws the mesh that fits how far it is from THAT camera ( so the Scene view gets its own LOD ).
 * Chunks off screen get frustum culled for free.
 *
 * Because every LOD keeps the chunk's end rings, neighbours never crack lengthwise. Where two
 * neighbours have different radial counts the finer one pokes a step into the coarser one
 * ( hideSeams ) so you can't see between them.
 */
[ExecuteAlways]
public class CurveOptimizedRenderer : MonoBehaviour
{
    public enum Source { MagicCurve, CurvesOnCurve, UnitySpline }
    public enum Shape { Tube, Ribbon }

    [Header( "Source" )]
    public Source source;
    [Tooltip( "Found on this object if empty" )] public Curve magicCurve;
    [Tooltip( "Found on this object if empty" )] public CurvesOnCurve curvesOnCurve;
    [Tooltip( "Found on this object if empty" )] public SplineContainer spline;
    [Tooltip( "Turn off the source's own MeshRenderer ( TubeAlongCurve etc ) while this is on" )]
    public bool hideSourceRenderer = true;

    [Header( "Shape" )]
    public Shape shape;
    [Tooltip( "Tube radius / ribbon width, times the curve's own width" )]
    public float radius = 1;
    [Tooltip( "Ribbons only : flip which side faces out ( or use a Cull Off material for two sided )" )]
    public bool flipFaces;
    public Material material;
    public ShadowCastingMode shadows = ShadowCastingMode.On;
    public bool receiveShadows = true;

    [Header( "Resolution" )]
    [Tooltip( "Rings per meter along the curve right up close" )]
    [Min( .01f )] public float nearSegmentsPerMeter = 4;
    [Tooltip( "Rings per meter along the curve far away ( each LOD halves it till it gets here )" )]
    [Min( .001f )] public float farSegmentsPerMeter = .25f;
    [Tooltip( "Segments around the tube ( or across the ribbon ) up close" )]
    [Min( 2 )] public int nearRadialSegments = 12;
    [Min( 2 )] public int farRadialSegments = 3;
    [Tooltip( "Closer than this = full resolution" )]
    public float nearDistance = 10;
    [Tooltip( "Further than this = lowest resolution" )]
    public float farDistance = 200;
    [Tooltip( "How it goes from near ( 0 ) to far ( 1 ) in between. Bow it down to keep detail further out" )]
    public AnimationCurve falloff = AnimationCurve.Linear( 0 , 0 , 1 , 1 );
    [Tooltip( "Multiplies the distances : 2 = keeps detail twice as far out" )]
    [Min( .01f )] public float lodBias = 1;
    [Tooltip( "Meters per chunk. Smaller = finer LOD steps + better culling, more draw calls" )]
    [Min( .1f )] public float chunkLength = 20;
    [Tooltip( "Overlap neighbouring chunks a step so different radial counts don't show a gap" )]
    public bool hideSeams = true;

    [Header( "Debug" )]
    public bool showChunks;
    public int lodCount;
    public int chunkCount;
    public int fullResTriangles;
    [Tooltip( "Last camera's triangles ( Scene view if that drew last )" )]
    public int drawnTriangles;


    struct Sample
    {
        public float3 pos, fwd, up;
        public float  width;
        public float  along; // 0 - 1 along its curve
    }

    class Chunk
    {
        public Mesh[] lods;
        public Bounds bounds; // in Space
        public int    lastLod;
    }

    readonly List<List<Sample>> strands = new();
    readonly List<Chunk> chunks = new();

    MeshRenderer hiddenRenderer;
    MaterialPropertyBlock drawMpb;

    // the source's own renderer ( hidden while we draw for it )
    MeshRenderer SourceRenderer
    {
        get
        {
            if ( hiddenRenderer != null ) return hiddenRenderer;

            Component src = source switch {
                Source.MagicCurve => magicCurve,
                Source.CurvesOnCurve => curvesOnCurve,
                _ => null,
            };

            return src != null ? src.GetComponent<MeshRenderer>() : null;
        }
    }
    bool dirty = true;


    // the meshes live in this transform's space ( the spline's own, so moving it just moves them )
    Transform Space => source == Source.UnitySpline && spline != null ? spline.transform : transform;


    void OnEnable()
    {
        FindSources();

        // we draw its tubes : it needn't build its own mesh as well
        if ( source == Source.CurvesOnCurve && curvesOnCurve != null ) curvesOnCurve.externallyRendered = true;

        if ( magicCurve != null ) {
            magicCurve.BakeChanged.RemoveListener( OnCurveBaked );
            magicCurve.BakeChanged.AddListener( OnCurveBaked );
        }

        Spline.Changed -= OnSplineChanged;
        Spline.Changed += OnSplineChanged;

        // draw right before each camera renders : edit mode doesn't run Update every repaint
        Camera.onPreCull -= OnCameraPreCull;
        Camera.onPreCull += OnCameraPreCull;

        dirty = true;
    }

    void OnDisable()
    {
        if ( magicCurve != null ) magicCurve.BakeChanged.RemoveListener( OnCurveBaked );
        Spline.Changed -= OnSplineChanged;
        Camera.onPreCull -= OnCameraPreCull;

        if ( curvesOnCurve != null ) curvesOnCurve.externallyRendered = false;

        ShowSourceRenderer();
        ClearChunks();
    }

    void OnValidate() { dirty = true; }

    void OnCurveBaked( Curve c ) { dirty = true; }

    void OnSplineChanged( Spline s , int knot , SplineModification mod )
    {
        if ( source == Source.UnitySpline && spline != null && spline.Splines != null ) {
            foreach (var sp in spline.Splines) {
                if ( sp == s ) dirty = true;
            }
        }
    }

    [EasyButtons.Button( "Rebuild" )]
    public void Rebuild() { dirty = true; }


    void FindSources()
    {
        if ( magicCurve == null ) magicCurve = GetComponent<Curve>();
        if ( curvesOnCurve == null ) curvesOnCurve = GetComponent<CurvesOnCurve>();
        if ( spline == null ) spline = GetComponent<SplineContainer>();

        // curves on curve rides on its own magic curve
        if ( curvesOnCurve != null && magicCurve == null ) magicCurve = curvesOnCurve.GetComponent<Curve>();
    }


    void OnCameraPreCull( Camera cam )
    {
        if ( this == null || !isActiveAndEnabled ) {
            return;
        }

        if ( dirty ) {
            dirty = false;
            Build();
        }

        Draw( cam );
    }


    /*
        Draw
    */

    void Draw( Camera cam )
    {
        // no material of our own : the source's ( the renderer we're standing in for )
        var sourceRenderer = SourceRenderer;
        var mat = material != null ? material : sourceRenderer != null ? sourceRenderer.sharedMaterial : null;

        if ( mat == null || chunks.Count == 0 ) {
            return;
        }

        // its property block too ( CurveMaterialController animating it in sets it there )
        drawMpb ??= new MaterialPropertyBlock();
        drawMpb.Clear();
        if ( sourceRenderer != null ) sourceRenderer.GetPropertyBlock( drawMpb );

        Transform space = Space;
        Matrix4x4 m = space.localToWorldMatrix;
        Vector3 camLocal = space.InverseTransformPoint( cam.transform.position );
        float scale = space.lossyScale.x;

        float near = nearDistance * lodBias;
        float far = Mathf.Max( near + .001f , farDistance * lodBias );

        drawnTriangles = 0;

        foreach (var c in chunks) {
            float dist = Mathf.Sqrt( c.bounds.SqrDistance( camLocal ) ) * scale;
            float t = falloff.Evaluate( Mathf.InverseLerp( near , far , dist ) );
            int lod = Mathf.Clamp( Mathf.RoundToInt( t * ( c.lods.Length - 1 ) ) , 0 , c.lods.Length - 1 );

            c.lastLod = lod;
            var mesh = c.lods[lod];

            Graphics.DrawMesh( mesh , m , mat , gameObject.layer , cam , 0 , drawMpb , shadows , receiveShadows );
            drawnTriangles += (int)mesh.GetIndexCount( 0 ) / 3;
        }
    }


    /*
        Build
    */

    void Build()
    {
        ClearChunks();
        FindSources();
        HideSourceRenderer();
        SampleSources();

        float far = Mathf.Min( farSegmentsPerMeter , nearSegmentsPerMeter );

        // each LOD halves the rings, till we're at ( or just under ) far
        lodCount = Mathf.Clamp( 1 + Mathf.CeilToInt( Mathf.Log( nearSegmentsPerMeter / far , 2 ) - .001f ) , 1 , 10 );
        int coarsest = 1 << ( lodCount - 1 );

        // chunks a whole number of coarsest steps long, so every LOD lands on the chunk ends
        int chunkSteps = Mathf.Max( 1 , Mathf.RoundToInt( chunkLength * nearSegmentsPerMeter / coarsest ) ) * coarsest;

        fullResTriangles = 0;

        for ( int s = 0; s < strands.Count; s++ ) {
            var strand = strands[s];

            for ( int start = 0; start < strand.Count - 1; start += chunkSteps ) {
                int end = Mathf.Min( start + chunkSteps , strand.Count - 1 );

                var chunk = new Chunk { lods = new Mesh[lodCount] };

                for ( int lod = 0; lod < lodCount; lod++ ) {
                    float l = lodCount == 1 ? 0 : (float)lod / ( lodCount - 1 );
                    int radial = Mathf.Max( 2 , Mathf.RoundToInt( Mathf.Lerp( nearRadialSegments , farRadialSegments , l ) ) );
                    chunk.lods[lod] = BuildChunkMesh( strand , s , start , end , 1 << lod , radial );
                }

                chunk.bounds = chunk.lods[0].bounds;
                fullResTriangles += (int)chunk.lods[0].GetIndexCount( 0 ) / 3;
                chunks.Add( chunk );
            }
        }

        chunkCount = chunks.Count;
    }


    // samples [ start - end ] every 'step', plus the end ( and a step past each end for hideSeams )
    readonly List<int> rows = new();
    readonly List<Vector3> verts = new();
    readonly List<Vector3> norms = new();
    readonly List<Vector4> tans = new();
    readonly List<Vector2> uvs = new();
    readonly List<Vector2> uvs2 = new();
    readonly List<int> tris = new();

    Mesh BuildChunkMesh( List<Sample> strand , int strandID , int start , int end , int step , int radial )
    {
        rows.Clear(); verts.Clear(); norms.Clear(); tans.Clear(); uvs.Clear(); uvs2.Clear(); tris.Clear();

        int last = strand.Count - 1;
        int from = hideSeams ? Mathf.Max( 0 , start - step ) : start;
        int to = hideSeams ? Mathf.Min( last , end + step ) : end;

        for ( int i = from; i < to; i += step ) rows.Add( i );
        rows.Add( to );

        bool tube = shape == Shape.Tube;
        int across = tube ? radial + 1 : radial; // tube rings repeat their first vert for the uv seam

        foreach (int i in rows) {
            var p = strand[i];
            float3 rit = normalize( cross( p.up , p.fwd ) );
            float3 up = cross( p.fwd , rit );
            float w = p.width * radius;

            for ( int j = 0; j < across; j++ ) {
                float a = (float)j / ( across - 1 );
                float3 pos, normal;

                if ( tube ) {
                    float angle = a * PI * 2;
                    normal = rit * cos( angle ) + up * sin( angle );
                    pos = p.pos + normal * w;
                } else {
                    normal = flipFaces ? -up : up;
                    pos = p.pos + rit * ( a - .5f ) * w;
                }

                verts.Add( pos );
                norms.Add( normal );
                tans.Add( new Vector4( p.fwd.x , p.fwd.y , p.fwd.z , 1 ) );
                uvs.Add( new Vector2( p.along , a ) );
                uvs2.Add( new Vector2( strandID , (float)strandID / strands.Count ) );
            }
        }

        // tube outsides face out with this order, a ribbon's up side needs it the other way
        bool flip = !tube && !flipFaces;

        for ( int r = 0; r < rows.Count - 1; r++ ) {
            for ( int j = 0; j < across - 1; j++ ) {
                int id1 = r * across + j;
                int id2 = id1 + 1;
                int id3 = id1 + across;
                int id4 = id3 + 1;

                if ( !flip ) {
                    tris.Add( id1 ); tris.Add( id2 ); tris.Add( id4 );
                    tris.Add( id1 ); tris.Add( id4 ); tris.Add( id3 );
                } else {
                    tris.Add( id1 ); tris.Add( id4 ); tris.Add( id2 );
                    tris.Add( id1 ); tris.Add( id3 ); tris.Add( id4 );
                }
            }
        }

        var mesh = new Mesh { name = name + " (optimized curve chunk)" , hideFlags = HideFlags.DontSave };
        if ( verts.Count > 65535 ) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices( verts );
        mesh.SetNormals( norms );
        mesh.SetTangents( tans );
        mesh.SetUVs( 0 , uvs );
        mesh.SetUVs( 1 , uvs2 );
        mesh.SetTriangles( tris , 0 );
        mesh.RecalculateBounds();
        return mesh;
    }


    /*
        Sampling : every source becomes strands of evenly spaced samples ( in Space ), at the near
        resolution. Quill strokes will just be another one of these.
    */

    void SampleSources()
    {
        strands.Clear();

        switch ( source ) {
            case Source.MagicCurve: SampleMagicCurve(); break;
            case Source.CurvesOnCurve: SampleCurvesOnCurve(); break;
            case Source.UnitySpline: SampleUnitySpline(); break;
        }
    }

    int SampleCount( float length ) => Mathf.Max( 2 , Mathf.CeilToInt( length * nearSegmentsPerMeter ) + 1 );

    void SampleMagicCurve()
    {
        if ( magicCurve == null || magicCurve.bakedPoints == null || magicCurve.bakedPoints.Length < 2 ) {
            return;
        }

        int n = SampleCount( magicCurve.totalCurveLength );
        var strand = new List<Sample>( n );

        for ( int i = 0; i < n; i++ ) {
            float t = (float)i / ( n - 1 );
            magicCurve.GetDataFromValueAlongCurve( t , out float3 pos , out float3 fwd , out float3 up , out float3 rit , out float scale );
            strand.Add( ToSpace( pos , fwd , up , scale , t ) );
        }

        strands.Add( strand );
    }

    void SampleCurvesOnCurve()
    {
        if ( curvesOnCurve == null || magicCurve == null || magicCurve.bakedPoints == null || magicCurve.bakedPoints.Length < 2 ) {
            return;
        }

        int n = SampleCount( magicCurve.totalCurveLength );

        for ( int tube = 0; tube < curvesOnCurve.numTubes; tube++ ) {
            float3 randoms = curvesOnCurve.GetTubeRandoms( tube );
            var strand = new List<Sample>( n );

            for ( int i = 0; i < n; i++ ) {
                float t = (float)i / ( n - 1 );
                curvesOnCurve.GetTubePoint( randoms , t , out float3 pos , out float tubeRadius , out float3 fwd , out float3 up , out float3 rit );
                strand.Add( ToSpace( pos , fwd , up , tubeRadius , t ) );
            }

            strands.Add( strand );
        }
    }

    void SampleUnitySpline()
    {
        if ( spline == null || spline.Splines == null ) {
            return;
        }

        float scale = spline.transform.lossyScale.x;

        // already in the container's space, which is our Space
        foreach (var sp in spline.Splines) {
            if ( sp == null || sp.Count < 2 ) continue;

            float length = sp.GetLength();
            int n = SampleCount( length * scale );
            var strand = new List<Sample>( n );

            for ( int i = 0; i < n; i++ ) {
                float along = (float)i / ( n - 1 );
                float t = sp.ConvertIndexUnit( along * length , PathIndexUnit.Distance , PathIndexUnit.Normalized );
                sp.Evaluate( t , out float3 pos , out float3 tan , out float3 up );
                strand.Add( MakeSample( pos , tan , up , 1 , along ) );
            }

            strands.Add( strand );
        }
    }

    // world space sample -> Space
    Sample ToSpace( float3 pos , float3 fwd , float3 up , float width , float along )
    {
        Transform space = Space;
        return MakeSample( space.InverseTransformPoint( pos ) , space.InverseTransformDirection( fwd ) , space.InverseTransformDirection( up ) , width / space.lossyScale.x , along );
    }

    static Sample MakeSample( float3 pos , float3 fwd , float3 up , float width , float along )
    {
        fwd = normalizesafe( fwd , float3( 0 , 0 , 1 ) );

        // up straight along the curve ( or missing ) : pick any up that isn't
        if ( abs( dot( normalizesafe( up ) , fwd ) ) > .999f ) {
            up = abs( fwd.y ) > .99f ? float3( 0 , 0 , 1 ) : float3( 0 , 1 , 0 );
        }

        return new Sample { pos = pos , fwd = fwd , up = up , width = width , along = along };
    }


    /*
        Housekeeping
    */

    void HideSourceRenderer()
    {
        ShowSourceRenderer();

        if ( !hideSourceRenderer ) return;

        Component src = source switch {
            Source.MagicCurve => magicCurve,
            Source.CurvesOnCurve => curvesOnCurve,
            _ => null, // a spline has no renderer of its own
        };

        if ( src != null && src.TryGetComponent( out MeshRenderer r ) ) {
            hiddenRenderer = r;
            r.enabled = false;
        }
    }

    void ShowSourceRenderer()
    {
        if ( hiddenRenderer != null ) hiddenRenderer.enabled = true;
        hiddenRenderer = null;
    }

    void ClearChunks()
    {
        foreach (var c in chunks) {
            foreach (var mesh in c.lods) {
                var m = mesh;
                Curve.DestroyMesh( ref m );
            }
        }

        chunks.Clear();
        chunkCount = 0;
    }

    void OnDrawGizmosSelected()
    {
        if ( !showChunks ) return;

        Gizmos.matrix = Space.localToWorldMatrix;

        foreach (var c in chunks) {
            // green = full res -> red = lowest
            float l = lodCount <= 1 ? 0 : (float)c.lastLod / ( lodCount - 1 );
            Gizmos.color = Color.Lerp( Color.green , Color.red , l );
            Gizmos.DrawWireCube( c.bounds.center , c.bounds.size );
        }

        Gizmos.matrix = Matrix4x4.identity;
    }
}
