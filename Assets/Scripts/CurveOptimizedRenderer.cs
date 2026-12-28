using System.Collections.Generic;
using MagicCurve;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;
using static Unity.Mathematics.math;

/*
 * Curve Optimized Renderer : draws a curve ( Magic Curve, Curves On Curve, Unity Spline, Quill
 * strokes ) as tubes or ribbons with lots of triangles near the camera and few far away.
 *
 * How : every curve gets sampled once at the NEAR resolution into strands ( a list of points with
 * a frame + width ). Strands get cut into pieces, the pieces get gathered into chunkLength sized
 * cells ( so a long curve is many chunks, lots of tiny strokes are one ), and each chunk gets a few meshes baked :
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
    public enum Source { MagicCurve, CurvesOnCurve, UnitySpline, Quill }
    public enum Shape { Tube, Ribbon }

    [Header( "Source" )]
    public Source source;
    [Tooltip( "Found on this object if empty" )] public Curve magicCurve;
    [Tooltip( "Found on this object if empty" )] public CurvesOnCurve curvesOnCurve;
    [Tooltip( "Found on this object if empty" )] public SplineContainer spline;
    [Tooltip( "An imported Quill.qbin ( copy the whole export folder, qbin + Quill.json, into Assets )" )]
    public QuillStrokes quill;
    [Tooltip( "Saved chunks ( Bake button ). While set, these get drawn and nothing is rebuilt : change settings, then Bake again" )]
    public CurveOptimizedBake baked;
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
    public enum LodMetric { Distance, ScreenSize }
    [Tooltip( "Distance : near / far distance below. ScreenSize : how much of the screen ( height ) a chunk covers" )]
    public LodMetric lodMetric = LodMetric.Distance;
    [Tooltip( "Distance : closer than this = full resolution" )]
    public float nearDistance = 10;
    [Tooltip( "Distance : further than this = lowest resolution" )]
    public float farDistance = 200;
    [Tooltip( "ScreenSize : a chunk covering this much of the screen height or more = full resolution ( .25 = a quarter )" )]
    [Range( .001f , 2 )] public float fullResScreenSize = .5f;
    [Tooltip( "ScreenSize : this much of the screen or less = lowest resolution" )]
    [Range( .0001f , 1 )] public float lowestScreenSize = .02f;
    [Tooltip( "How it goes from near ( 0 ) to far ( 1 ) in between. Bow it down to keep detail further out" )]
    public AnimationCurve falloff = AnimationCurve.Linear( 0 , 0 , 1 , 1 );
    [Tooltip( "Multiplies the distances ( or screen sizes ) : 2 = keeps detail twice as far out" )]
    [Min( .01f )] public float lodBias = 1;
    [Tooltip( "Meters per chunk. Smaller = finer LOD steps + better culling, more draw calls" )]
    [Min( .1f )] public float chunkLength = 20;
    [Tooltip( "Overlap neighbouring chunks a step so different radial counts don't show a gap" )]
    public bool hideSeams = true;
    [Tooltip( "Strokes shorter than one ring step at a LOD aren't drawn at that LOD ( tiny far away bits )" )]
    public bool dropTinyStrokes = true;

    [Header( "Quill" )]
    [Tooltip( "Shape comes from each stroke's brush ( ribbon / cylinder / ellipse ) instead of Shape above" )]
    public bool useQuillBrushShape = true;
    [Tooltip( "How flat the ellipse brush is ( 1 = round like a cylinder )" )]
    [Range( .05f , 1 )] public float quillEllipseFlatten = .35f;

    [Header( "Debug" )]
    public bool showChunks;
    public int lodCount;
    public int chunkCount;
    public int fullResTriangles;
    [Tooltip( "Last camera's triangles ( Scene view if that drew last )" )]
    public int drawnTriangles;

    // what got drawn for each camera ( every camera picks its own LODs ), for the Quill Debug window
    public class CameraStats
    {
        public int   chunks;
        public int   strokePieces; // -1 = old bake without the counts, bake again
        public int   triangles;
        public int[] perLod = new int[0]; // chunks drawn at each LOD
        public float ms;                  // CPU : picking LODs + submitting, not the GPU
        public double time;               // when it last drew
    }

    [System.NonSerialized] public readonly Dictionary<Camera , CameraStats> cameraStats = new();
    [System.NonSerialized] public int   fullResStrokePieces;
    [System.NonSerialized] public float buildMs;


    struct Sample
    {
        public float3 pos, fwd, up;
        public float  width;
        public float  along; // 0 - 1 along its curve
        public Color  color;
    }

    class Strand
    {
        public List<Sample> samples;
        public Shape shape;
        public float flatten = 1; // tube squashed along up ( Quill's ellipse brush )
        public bool  square;      // tube with 4 flat sides , hard edges ( Quill's cube brush ) , at every LOD
    }

    // a stretch of one strand : chunks are made of these
    struct Piece
    {
        public int strand, start, end;
    }

    class Chunk
    {
        public Mesh[] lods;
        public int[]  pieces; // stroke pieces in each LOD ( null from an old bake )
        public Bounds bounds; // in Space
        public int    lastLod;
    }

    readonly List<Strand> strands = new();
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

        // ( nothing kept from before : build it )
        if ( chunks.Count == 0 ) dirty = true;
    }

    /*
        Switched off along with its object ( a whole island going off till the tutorial's done ) : in play the chunks are
        kept , so coming back on just draws them again. Building them all over again was the freeze at the end of the dive .
        Still listening to the curve while it's off : re-baked = dirty , built again when it's back
    */
    void OnDisable()
    {
        Camera.onPreCull -= OnCameraPreCull;
        cameraStats.Clear();

        if ( Application.isPlaying && !gameObject.activeInHierarchy ) return;

        LetGo();
    }

    // ( also after an OnDisable that kept them )
    void OnDestroy() => LetGo();

    void LetGo()
    {
        if ( magicCurve != null ) magicCurve.BakeChanged.RemoveListener( OnCurveBaked );
        Spline.Changed -= OnSplineChanged;

        if ( curvesOnCurve != null ) curvesOnCurve.externallyRendered = false;

        ShowSourceRenderer();
        ClearChunks();
        dirty = true;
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


    private static readonly PerfSampler s_perfOnCameraPreCull = Perf.Sampler( "CurveOptimizedRenderer.OnCameraPreCull" , "Rendering" );
    void OnCameraPreCull( Camera cam )
    {
        using var _perf = s_perfOnCameraPreCull.Auto();
        if ( this == null || !isActiveAndEnabled ) {
            return;
        }

        if ( dirty ) {
            dirty = false;
            long b = System.Diagnostics.Stopwatch.GetTimestamp();
            Build();
            buildMs = (float)( ( System.Diagnostics.Stopwatch.GetTimestamp() - b ) * 1000.0 / System.Diagnostics.Stopwatch.Frequency );
        }

        if ( !cameraStats.TryGetValue( cam , out var stats ) ) {
            // a new camera : forget the ones that are gone ( play mode cameras etc )
            var gone = new List<Camera>();
            foreach (var k in cameraStats.Keys) if ( k == null ) gone.Add( k );
            foreach (var k in gone) cameraStats.Remove( k );

            cameraStats[cam] = stats = new CameraStats();
        }

        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        Draw( cam , stats );
        stats.ms = (float)( ( System.Diagnostics.Stopwatch.GetTimestamp() - t ) * 1000.0 / System.Diagnostics.Stopwatch.Frequency );
        stats.time = Time.realtimeSinceStartupAsDouble;
    }


    /*
        Draw
    */

    void Draw( Camera cam , CameraStats stats )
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

        stats.triangles = 0;
        stats.chunks = 0;
        stats.strokePieces = 0;
        if ( stats.perLod.Length != lodCount ) stats.perLod = new int[lodCount];
        System.Array.Clear( stats.perLod , 0 , stats.perLod.Length );

        // the chunk gizmos show the Scene view's LODs ( that's where they're drawn )
        bool gizmoCam = cam.cameraType == CameraType.SceneView || !Application.isEditor;

        // screen size : chunk radius over the half height the view covers at its distance
        float halfFov = cam.orthographic ? 0 : Mathf.Tan( cam.fieldOfView * .5f * Mathf.Deg2Rad );
        float logFull = Mathf.Log( Mathf.Max( 1e-5f , fullResScreenSize ) );
        float logLowest = Mathf.Log( Mathf.Max( 1e-5f , Mathf.Min( lowestScreenSize , fullResScreenSize * .999f ) ) );

        foreach (var c in chunks) {
            float dist = Mathf.Sqrt( c.bounds.SqrDistance( camLocal ) ) * scale;
            float t;

            if ( lodMetric == LodMetric.ScreenSize ) {
                float radius = c.bounds.extents.magnitude * scale;
                float centreDist = Vector3.Distance( c.bounds.center , camLocal ) * scale;
                float halfView = cam.orthographic ? cam.orthographicSize : Mathf.Max( 1e-4f , centreDist ) * halfFov;
                float screen = dist <= 0 ? 1e5f : radius / Mathf.Max( 1e-6f , halfView ) * lodBias; // inside the chunk = huge
                t = falloff.Evaluate( Mathf.InverseLerp( logFull , logLowest , Mathf.Log( Mathf.Max( 1e-6f , screen ) ) ) );
            } else {
                t = falloff.Evaluate( Mathf.InverseLerp( near , far , dist ) );
            }
            int lod = Mathf.Clamp( Mathf.RoundToInt( t * ( c.lods.Length - 1 ) ) , 0 , c.lods.Length - 1 );

            if ( gizmoCam ) c.lastLod = lod;
            var mesh = c.lods[lod];
            if ( mesh.GetIndexCount( 0 ) == 0 ) continue; // all tiny strokes, dropped at this LOD

            Graphics.DrawMesh( mesh , m , mat , gameObject.layer , cam , 0 , drawMpb , shadows , receiveShadows );
            stats.triangles += (int)mesh.GetIndexCount( 0 ) / 3;
            stats.chunks++;
            if ( lod < stats.perLod.Length ) stats.perLod[lod]++;
            stats.strokePieces = c.pieces == null || stats.strokePieces < 0 ? -1 : stats.strokePieces + c.pieces[lod];
        }

        drawnTriangles = stats.triangles;
    }


    /*
        Build
    */

    void Build( bool ignoreBake = false )
    {
        ClearChunks();
        FindSources();
        HideSourceRenderer();

        if ( baked != null && !ignoreBake ) {
            LoadBaked();
            return;
        }

        SampleSources();
        DropBadSamples();

        float far = Mathf.Min( farSegmentsPerMeter , nearSegmentsPerMeter );

        // each LOD halves the rings, till we're at ( or just under ) far
        lodCount = Mathf.Clamp( 1 + Mathf.CeilToInt( Mathf.Log( nearSegmentsPerMeter / far , 2 ) - .001f ) , 1 , 10 );
        int coarsest = 1 << ( lodCount - 1 );

        // chunks a whole number of coarsest steps long, so every LOD lands on the chunk ends
        int chunkSteps = Mathf.Max( 1 , Mathf.RoundToInt( chunkLength * nearSegmentsPerMeter / coarsest ) ) * coarsest;

        /*
         * Cut every strand into pieces chunkLength long, then gather the pieces into chunkLength
         * sized cells : a curve across the whole landscape gets split up along its length, and lots
         * of little strokes close together ( Quill ) share one mesh instead of a draw call each.
         */
        float cell = chunkLength / Mathf.Max( 1e-6f , Space.lossyScale.x );
        var cells = new Dictionary<Vector3Int , List<Piece>>();

        for ( int s = 0; s < strands.Count; s++ ) {
            var samples = strands[s].samples;

            for ( int start = 0; start < samples.Count - 1; start += chunkSteps ) {
                int end = Mathf.Min( start + chunkSteps , samples.Count - 1 );

                var key = Vector3Int.FloorToInt( (Vector3)samples[( start + end ) / 2].pos / cell );
                if ( !cells.TryGetValue( key , out var pieces ) ) cells[key] = pieces = new List<Piece>();
                pieces.Add( new Piece { strand = s , start = start , end = end } );
            }
        }

        fullResTriangles = 0;
        fullResStrokePieces = 0;

        foreach (var pieces in cells.Values) {
            var chunk = new Chunk { lods = new Mesh[lodCount] , pieces = new int[lodCount] };

            for ( int lod = 0; lod < lodCount; lod++ ) {
                float l = lodCount == 1 ? 0 : (float)lod / ( lodCount - 1 );
                int radial = Mathf.Max( 2 , Mathf.RoundToInt( Mathf.Lerp( nearRadialSegments , farRadialSegments , l ) ) );
                chunk.lods[lod] = BuildChunkMesh( pieces , 1 << lod , radial );
                chunk.pieces[lod] = builtPieces;
            }

            chunk.bounds = chunk.lods[0].bounds;
            fullResTriangles += (int)chunk.lods[0].GetIndexCount( 0 ) / 3;
            fullResStrokePieces += chunk.pieces[0];
            chunks.Add( chunk );
        }

        chunkCount = chunks.Count;
    }


    // each piece : samples [ start - end ] every 'step', plus the end ( and a step past each end for hideSeams )
    readonly List<int> rows = new();
    readonly List<Vector3> verts = new();
    readonly List<Vector3> norms = new();
    readonly List<Vector4> tans = new();
    readonly List<Vector2> uvs = new();
    readonly List<Vector2> uvs2 = new();
    readonly List<Color> cols = new();
    readonly List<int> tris = new();
    int builtPieces; // how many pieces the last BuildChunkMesh kept

    Mesh BuildChunkMesh( List<Piece> pieces , int step , int radial )
    {
        verts.Clear(); norms.Clear(); tans.Clear(); uvs.Clear(); uvs2.Clear(); cols.Clear(); tris.Clear();
        builtPieces = 0;

        foreach (var piece in pieces) {
            var strand = strands[piece.strand];
            var samples = strand.samples;
            int last = samples.Count - 1;

            // the whole stroke is shorter than one ring step here : too small to see
            if ( dropTinyStrokes && step > 1 && last < step ) continue;
            builtPieces++;

            rows.Clear();
            int from = hideSeams ? Mathf.Max( 0 , piece.start - step ) : piece.start;
            int to = hideSeams ? Mathf.Min( last , piece.end + step ) : piece.end;

            for ( int i = from; i < to; i += step ) rows.Add( i );
            rows.Add( to );

            bool tube = strand.shape == Shape.Tube;
            bool square = tube && strand.square;
            int across = square ? 8 : tube ? radial + 1 : radial; // tube rings repeat their first vert for the uv seam , squares have 2 per corner ( one per face )
            int baseVert = verts.Count;

            foreach (int i in rows) {
                var p = samples[i];
                float3 rit = normalize( cross( p.up , p.fwd ) );
                float3 up = cross( p.fwd , rit );
                float w = p.width * radius;

                for ( int j = 0; j < across; j++ ) {
                    float a = (float)j / ( across - 1 );
                    float3 pos, normal;

                    if ( square ) {
                        // face j / 2 runs between two corners , flat normal straight out of it : faces on up / rit like Quill's cube
                        int face = j / 2;
                        float corner = ( face + j % 2 ) * PI * .5f + PI * .25f;
                        float faceAngle = face * PI * .5f + PI * .5f;
                        pos = p.pos + ( rit * cos( corner ) + up * sin( corner ) ) * w * SQRT2;
                        normal = rit * cos( faceAngle ) + up * sin( faceAngle );
                    } else if ( tube ) {
                        // an ellipse squashed along up ( flatten 1 = round )
                        float angle = a * PI * 2;
                        pos = p.pos + ( rit * cos( angle ) + up * sin( angle ) * strand.flatten ) * w;
                        normal = normalize( rit * cos( angle ) * strand.flatten + up * sin( angle ) );
                    } else {
                        normal = flipFaces ? -up : up;
                        pos = p.pos + rit * ( a - .5f ) * w;
                    }

                    verts.Add( pos );
                    norms.Add( normal );
                    tans.Add( new Vector4( p.fwd.x , p.fwd.y , p.fwd.z , 1 ) );
                    uvs.Add( new Vector2( p.along , a ) );
                    uvs2.Add( new Vector2( piece.strand , (float)piece.strand / strands.Count ) );
                    cols.Add( p.color );
                }
            }

            // tube outsides face out with this order, a ribbon's up side needs it the other way
            bool flip = !tube && !flipFaces;

            for ( int r = 0; r < rows.Count - 1; r++ ) {
                for ( int j = 0; j < across - 1; j++ ) {
                    if ( square && j % 2 == 1 ) continue; // between two faces : same spot , nothing to fill

                    int id1 = baseVert + r * across + j;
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
        }

        var mesh = new Mesh { name = name + " (optimized curve chunk)" , hideFlags = HideFlags.DontSave };
        if ( verts.Count > 65535 ) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices( verts );
        mesh.SetNormals( norms );
        mesh.SetTangents( tans );
        mesh.SetUVs( 0 , uvs );
        mesh.SetUVs( 1 , uvs2 );
        mesh.SetColors( cols );
        mesh.SetTriangles( tris , 0 );
        mesh.RecalculateBounds();
        return mesh;
    }


    /*
        Sampling : every source becomes strands of evenly spaced samples ( in Space ), at the near
        resolution.
    */

    void SampleSources()
    {
        strands.Clear();

        switch ( source ) {
            case Source.MagicCurve: SampleMagicCurve(); break;
            case Source.CurvesOnCurve: SampleCurvesOnCurve(); break;
            case Source.UnitySpline: SampleUnitySpline(); break;
            case Source.Quill: SampleQuill(); break;
        }
    }

    // every Quill stroke is a strand : its painted points evenly respaced at the near resolution
    // ( so the LODs can halve them like any other curve ). Already in our space, from the importer
    void SampleQuill()
    {
        if ( quill == null || quill.StrokeCount == 0 ) {
            return;
        }

        float scale = Space.lossyScale.x;

        for ( int s = 0; s < quill.StrokeCount; s++ ) {
            int first = quill.strokeStarts[s];
            int count = quill.strokeCounts[s];
            if ( count < 2 ) continue;

            var brush = (QuillStrokes.Brush)quill.strokeBrushes[s];
            var strand = new Strand { shape = shape };

            if ( useQuillBrushShape ) {
                strand.shape = brush == QuillStrokes.Brush.Ribbon ? Shape.Ribbon : Shape.Tube;
                if ( brush == QuillStrokes.Brush.Ellipse ) strand.flatten = quillEllipseFlatten;
                if ( brush == QuillStrokes.Brush.Cube ) strand.square = true;
            }

            // Quill's width is half across : a ribbon here is the whole width
            float widthScale = strand.shape == Shape.Ribbon ? 2 : 1;

            float length = 0;
            for ( int i = 1; i < count; i++ ) length += Vector3.Distance( quill.positions[first + i - 1] , quill.positions[first + i] );

            Vector3 strokeDir = quill.positions[first + count - 1] - quill.positions[first];
            int n = SampleCount( length * scale );
            strand.samples = new List<Sample>( n );

            // walk along the painted points, dropping a sample every length / ( n - 1 )
            int seg = 0;
            float segStart = 0;
            float segLength = Vector3.Distance( quill.positions[first] , quill.positions[first + 1] );

            for ( int i = 0; i < n; i++ ) {
                float d = length * i / ( n - 1 );

                while ( seg < count - 2 && segStart + segLength < d ) {
                    segStart += segLength;
                    seg++;
                    segLength = Vector3.Distance( quill.positions[first + seg] , quill.positions[first + seg + 1] );
                }

                int a = first + seg;
                int b = a + 1;
                float t = segLength > 1e-6f ? Mathf.Clamp01( ( d - segStart ) / segLength ) : 0;

                Vector3 fwd = quill.positions[b] - quill.positions[a];
                if ( fwd.sqrMagnitude < 1e-12f ) fwd = strokeDir;

                var sample = MakeSample(
                    Vector3.Lerp( quill.positions[a] , quill.positions[b] , t ) ,
                    fwd ,
                    Vector3.Lerp( quill.normals[a] , quill.normals[b] , t ) ,
                    Mathf.Lerp( quill.widths[a] , quill.widths[b] , t ) * widthScale ,
                    (float)i / ( n - 1 ) );

                sample.color = Color.Lerp( quill.colors[a] , quill.colors[b] , t );
                strand.samples.Add( sample );
            }

            strands.Add( strand );
        }
    }

    // NaN / infinite samples ( bad points in the source, or a zero scale ) : dropped, else the whole chunk's mesh
    // and bounds go NaN. Says where, so the source can be fixed
    void DropBadSamples()
    {
        int dropped = 0, strandWithBad = -1;

        for ( int s = 0; s < strands.Count; s++ ) {
            int n = strands[s].samples.RemoveAll( p => !( all( isfinite( p.pos ) ) && all( isfinite( p.fwd ) ) && all( isfinite( p.up ) ) && isfinite( p.width ) ) );
            if ( n > 0 && strandWithBad < 0 ) strandWithBad = s;
            dropped += n;
        }

        if ( dropped > 0 ) {
            Debug.LogWarning( $"[CurveOptimizedRenderer] {name} : dropped {dropped} NaN / infinite samples from its {source} " +
                              $"( first in strand {strandWithBad}, Space scale {Space.lossyScale} )" , this );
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

        strands.Add( new Strand { samples = strand , shape = shape } );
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

            strands.Add( new Strand { samples = strand , shape = shape } );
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

            strands.Add( new Strand { samples = strand , shape = shape } );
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
        if ( lengthsq( up ) < 1e-12f || abs( dot( normalizesafe( up ) , fwd ) ) > .999f ) {
            up = abs( fwd.y ) > .99f ? float3( 0 , 0 , 1 ) : float3( 0 , 1 , 0 );
        }

        return new Sample { pos = pos , fwd = fwd , up = up , width = width , along = along , color = Color.white };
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
        // baked meshes belong to the bake asset, not us
        if ( !chunksFromBake ) {
            foreach (var c in chunks) {
                foreach (var mesh in c.lods) {
                    var m = mesh;
                    Curve.DestroyMesh( ref m );
                }
            }
        }

        chunks.Clear();
        chunkCount = 0;
        chunksFromBake = false;
    }


    /*
        Baking : save the chunks into an asset so they don't get rebuilt every time
    */

    bool chunksFromBake;

    void LoadBaked()
    {
        lodCount = baked.lodCount;
        fullResTriangles = baked.fullResTriangles;
        fullResStrokePieces = 0;
        bool hasPieces = baked.pieces != null && baked.pieces.Length == baked.meshes.Length;

        for ( int c = 0; c < baked.ChunkCount; c++ ) {
            var chunk = new Chunk { lods = new Mesh[lodCount] };
            System.Array.Copy( baked.meshes , c * lodCount , chunk.lods , 0 , lodCount );
            if ( hasPieces ) {
                chunk.pieces = new int[lodCount];
                System.Array.Copy( baked.pieces , c * lodCount , chunk.pieces , 0 , lodCount );
                fullResStrokePieces += chunk.pieces[0];
            }
            if ( chunk.lods[0] == null ) continue;

            chunk.bounds = chunk.lods[0].bounds;
            if ( !( all( isfinite( (float3)chunk.bounds.center ) ) && all( isfinite( (float3)chunk.bounds.extents ) ) ) ) {
                Debug.LogWarning( $"[CurveOptimizedRenderer] {name} : baked chunk {c} has NaN in it, skipped. Bake again", this );
                continue;
            }
            chunks.Add( chunk );
        }

        chunkCount = chunks.Count;
        chunksFromBake = true;
    }

    [EasyButtons.Button( "Bake" )]
    public void Bake()
    {
#if UNITY_EDITOR
        // bake again into the same asset ( keeps every reference to it ), or pick where the first time
        string path = baked != null ? UnityEditor.AssetDatabase.GetAssetPath( baked ) : null;

        if ( string.IsNullOrEmpty( path ) ) {
            string dir = quill != null ? System.IO.Path.GetDirectoryName( UnityEditor.AssetDatabase.GetAssetPath( quill ) ) : "Assets";
            path = UnityEditor.EditorUtility.SaveFilePanelInProject( "Bake optimized curve" , name + "_optimized" , "asset" , "Where to save the baked chunks" , dir );
            if ( string.IsNullOrEmpty( path ) ) return;
        }

        Build( ignoreBake: true );

        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<CurveOptimizedBake>( path );

        if ( asset == null ) {
            asset = ScriptableObject.CreateInstance<CurveOptimizedBake>();
            UnityEditor.AssetDatabase.CreateAsset( asset , path );
        } else {
            // out with the old meshes
            foreach (var sub in UnityEditor.AssetDatabase.LoadAllAssetRepresentationsAtPath( path )) {
                if ( sub is Mesh ) {
                    UnityEditor.AssetDatabase.RemoveObjectFromAsset( sub );
                    DestroyImmediate( sub , true );
                }
            }
        }

        var meshes = new Mesh[chunks.Count * lodCount];
        var pieces = new int[chunks.Count * lodCount];

        for ( int c = 0; c < chunks.Count; c++ ) {
            for ( int l = 0; l < lodCount; l++ ) {
                pieces[c * lodCount + l] = chunks[c].pieces[l];
                var mesh = chunks[c].lods[l];
                mesh.name = name + " chunk " + c + " lod " + l;
                mesh.hideFlags = HideFlags.None;
                UnityEditor.AssetDatabase.AddObjectToAsset( mesh , asset );

                // not read / write : builds keep it on the GPU only, no CPU copy
                var so = new UnityEditor.SerializedObject( mesh );
                so.FindProperty( "m_IsReadable" ).boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                meshes[c * lodCount + l] = mesh;
            }
        }

        asset.lodCount = lodCount;
        asset.meshes = meshes;
        asset.pieces = pieces;
        asset.fullResTriangles = fullResTriangles;

        UnityEditor.EditorUtility.SetDirty( asset );
        UnityEditor.AssetDatabase.SaveAssets();

        // the meshes are the asset's now
        chunksFromBake = true;
        baked = asset;
        UnityEditor.EditorUtility.SetDirty( this );

        Debug.Log( "[CurveOptimizedRenderer] baked " + chunks.Count + " chunks x " + lodCount + " LODs to " + path , this );
#endif
    }

    // the Quill Debug window turns this on while it's open : every renderer's chunks , not just the selected one's
    public static bool debugDrawChunks;

    void OnDrawGizmos()
    {
        if ( debugDrawChunks && !showChunks ) DrawChunkGizmos();
    }

    void OnDrawGizmosSelected()
    {
        if ( showChunks ) DrawChunkGizmos();
    }

    void DrawChunkGizmos()
    {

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
