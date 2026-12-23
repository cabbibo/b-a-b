using System.Collections.Generic;
using MagicCurve;
using UnityEngine;

// Connect two points with magic curves : drops in some curve prefabs ( anything with a MagicCurve Curve in it,
// like tubeCurve / RibbonPath ) and bends each one from A to B. They fan out around the line between the two,
// how far along the way set by the spread shape ( 0 at the ends keeps them pinned to the points ), with noise on top.
// Works in edit mode : move the points or change anything and they re-shape. Not when it's loaded or scripts reload ( what
// they were left as stays : points moved by hand too ) , not at all with Keep Shape , and re-shaping is on the undo
[ExecuteAlways]
public class ConnectWithMagicCurves : MonoBehaviour
{
    public Transform pointA;
    public Transform pointB;

    [Tooltip( "Never re-shape by itself ( the curves' points edited by hand ) : only Rebuild does" )]
    public bool keepShape = false;

    [Tooltip( "A or B moving only moves the curves' first / last point with it ( the rest stays as it's shaped ) , " +
              "instead of shaping them all again . Settings changing / Rebuild still shape them" )]
    public bool endsFollow = false;

    [Header( "Curves" )]
    public GameObject curvePrefab; // has a Curve on it ( or in its children )
    [Min( 1 )] public int count = 3;
    [Min( 2 ), Tooltip( "Control points along each curve ( more = the noise can wiggle more )" )]
    public int pointsPerCurve = 6;
    public int seed = 1;

    [Header( "Spread" )]
    [Tooltip( "How far out the curves go along the way ( 0 - 1 along, times Spread )" )]
    public AnimationCurve spreadShape = new( new Keyframe( 0 , 0 ) , new Keyframe( .5f , 1 ) , new Keyframe( 1 , 0 ) );
    public float spread = 3;
    [Range( 0 , 1 ), Tooltip( "0 = every curve goes out the same amount, 1 = some hardly at all" )]
    public float spreadRandomness = .3f;
    [Tooltip( "Turns the curves wind round the line from A to B" )]
    public float twist = 0;

    [Header( "Forward Offset" )]
    // the curves leave A along its forward ( blue arrow ) and come into B along its forward
    [Tooltip( "Meters the curves get pushed out along A's forward as they leave it" )]
    public float forwardOffsetStart = 0;
    [Tooltip( "Meters the curves get pushed back along B's forward as they come into it" )]
    public float forwardOffsetEnd = 0;
    [Tooltip( "Both of the above times this ( 0 = off : straight from A to B )" )]
    public float forwardOffsetMultiplier = 1;

    [Header( "Noise" )]
    public float noiseAmount = 1;  // how far it pushes them about
    public float noiseSize   = 2;  // wiggles along each curve ( bigger = more, smaller )
    [Tooltip( "Play mode only : the noise drifts ( re-bakes every curve every frame, so not free )" )]
    public float noiseSpeed  = 0;

    [Header( "Width" )]
    public float          width      = 1;
    public AnimationCurve widthShape = AnimationCurve.Constant( 0 , 1 , 1 );
    [Tooltip( "Meters at each end the width pinches down to nothing over ( the same on a short curve or a huge one ). 0 = off : just the width shape" )]
    public float endTaperLength = 0;

    [Header( "Resolution" )]
    [Range( 0 , .95f ), Tooltip( "Bunches the control points up toward both ends ( .8 = about 9x as many per meter at the ends as the middle ), " +
                                 "so long curves can still be small and precise where they start and end" )]
    public float endResolutionWeight = 0;

    [Header( "Rendering" )]
    [Tooltip( "Draw each curve with a CurveOptimizedRenderer ( its curves on curve if it has them, else its curve ), " +
              "instead of its own mesh" )]
    public bool     optimizedRenderer = false;
    [Tooltip( "Empty = the curve's own material" )]
    public Material optimizedMaterial;
    public float    optimizedRadius = 1;

    [Header( "Debug" )]
    public List<Curve> curves = new();

    [SerializeField, HideInInspector] GameObject builtPrefab;

    bool dirty;

    // where A + B were , and the settings , when they were last shaped ( saved : loading isn't a change )
    [SerializeField, HideInInspector] bool       shaped;
    [SerializeField, HideInInspector] Vector3    lastA, lastB;
    [SerializeField, HideInInspector] Quaternion lastRotA, lastRotB;
    [SerializeField, HideInInspector] string     shapedSettings;

    bool Built => curves.Count == count && !curves.Contains( null );

    void OnEnable() { dirty = !Built; } // ( already there : left as they are )

    // ( called on load too : only a setting really changed re-shapes )
    void OnValidate()
    {
        if ( shaped && !string.IsNullOrEmpty( shapedSettings ) && Settings() != shapedSettings ) dirty = true;
    }

    // what the shape's made from , as text
    string Settings()
    {
        string Shape( AnimationCurve c )
        {
            if ( c == null ) return "";
            string k = "";
            foreach (var key in c.keys) k += key.time + ":" + key.value + ":" + key.inTangent + ":" + key.outTangent + ";";
            return k;
        }

        return string.Join( "," , curvePrefab != null ? curvePrefab.name : "" , count , pointsPerCurve , seed , Shape( spreadShape ) , spread ,
            spreadRandomness , twist , forwardOffsetStart , forwardOffsetEnd , forwardOffsetMultiplier , noiseAmount , noiseSize ,
            width , Shape( widthShape ) , endTaperLength , endResolutionWeight , optimizedRenderer ,
            optimizedMaterial != null ? optimizedMaterial.name : "" , optimizedRadius );
    }

    void Remember()
    {
        shaped = true;
        lastA = pointA.position;
        lastB = pointB.position;
        lastRotA = pointA.rotation;
        lastRotB = pointB.rotation;
        shapedSettings = Settings();
    }

    void Update()
    {
        if ( pointA == null || pointB == null || curvePrefab == null ) {
            return;
        }

        // ( made before this was saved : what's there stays , from here on it's known )
        if ( !shaped && Built ) {
            Remember();
            return;
        }

        if ( keepShape ) return;

        bool moved = pointA.position != lastA || pointB.position != lastB ||
                     pointA.rotation != lastRotA || pointB.rotation != lastRotB;
        bool drifting = Application.isPlaying && noiseSpeed != 0;

        if ( !dirty && !moved && !drifting ) {
            return;
        }

        // just moved , Ends Follow : only the ends go with it
        if ( !dirty && !drifting && endsFollow && Built ) {
            Remember();
            MoveEnds();
            return;
        }

        dirty = false;
        Remember();

        BuildCurves();
        ShapeCurves();
    }

    // each curve's first point onto A , last onto B , the rest left as they are
    void MoveEnds()
    {
        foreach (var curve in curves) {
            if ( curve == null || curve.positions.Count < 2 ) continue;
#if UNITY_EDITOR
            if ( !Application.isPlaying ) UnityEditor.Undo.RecordObject( curve , "Move Curve Ends" );
#endif
            curve.positions[0] = pointA.position;
            curve.positions[curve.positions.Count - 1] = pointB.position;
            curve.FullBake();
        }
    }

    // build + shape them right now ( a generator setting us up ), not on the next Update
    public void GenerateNow()
    {
        if ( pointA == null || pointB == null || curvePrefab == null ) return;

        builtPrefab = null; // fresh copies
        dirty = false;
        Remember();

        BuildCurves();
        ShapeCurves();
    }

    [EasyButtons.Button( "Rebuild" )]
    public void Rebuild()
    {
        // fresh copies of the prefab ( after editing it ) , shaped now ( Keep Shape too )
        GenerateNow();
    }


    // the right number of prefab copies under us ( all new if the prefab changed )
    void BuildCurves()
    {
        curves.RemoveAll( c => c == null );

        if ( builtPrefab != curvePrefab ) {
            ClearCurves();
            builtPrefab = curvePrefab;
        }

        while ( curves.Count > count ) {
            DestroyCurve( curves[curves.Count - 1] );
            curves.RemoveAt( curves.Count - 1 );
        }

        while ( curves.Count < count ) {
            // made switched off ( under an off holder ), so it's all set up before anything on it wakes : drawn optimized,
            // its curves on curve never builds a mesh of its own ( not even once, from wherever the prefab's curve was )
            var holder = new GameObject( "( making curve )" );
            holder.SetActive( false );
            holder.transform.SetParent( transform , false );

            var go = Instantiate( curvePrefab , holder.transform );
            go.name = curvePrefab.name + " " + curves.Count;

            var curve = go.GetComponentInChildren<Curve>( true );

            if ( curve == null ) {
                Debug.LogWarning( "[ConnectWithMagicCurves] " + curvePrefab.name + " has no Curve on it" , this );
                DestroyNow( holder );
                return;
            }

            if ( optimizedRenderer ) {
                foreach (var onCurve in go.GetComponentsInChildren<CurvesOnCurve>( true )) onCurve.externallyRendered = true;
                AddOptimizedRenderer( curve );
            }

            go.transform.SetParent( transform , false ); // ( wakes up now )
            DestroyNow( holder );

            curves.Add( curve );
        }
    }

    void AddOptimizedRenderer( Curve curve )
    {
        var r = curve.GetComponent<CurveOptimizedRenderer>();
        if ( r == null ) r = curve.gameObject.AddComponent<CurveOptimizedRenderer>();

        var onCurve = curve.GetComponent<CurvesOnCurve>();
        r.source = onCurve != null ? CurveOptimizedRenderer.Source.CurvesOnCurve : CurveOptimizedRenderer.Source.MagicCurve;
        r.magicCurve = curve;
        r.curvesOnCurve = onCurve;
        r.material = optimizedMaterial;
        r.radius = optimizedRadius;

        // ( it read its sources when it was added : again, now they're set )
        r.enabled = false;
        r.enabled = true;
    }

    void ClearCurves()
    {
        foreach (var c in curves) {
            if ( c != null ) DestroyCurve( c );
        }

        curves.Clear();
    }

    // the whole prefab copy, not just the object the Curve's on
    void DestroyCurve( Component c )
    {
        var go = c.transform;
        while ( go.parent != null && go.parent != transform ) go = go.parent;

        DestroyNow( go.gameObject );
    }

    static void DestroyNow( GameObject go )
    {
        if ( Application.isPlaying ) Destroy( go );
        else DestroyImmediate( go );
    }


    void ShapeCurves()
    {
        Vector3 a = pointA.position;
        Vector3 b = pointB.position;
        Vector3 axis = b - a;
        float   length = axis.magnitude;

        if ( length < 1e-4f ) {
            return;
        }

        axis /= length;

        // two directions across the line to fan out in
        Vector3 right = Vector3.Cross( axis , Mathf.Abs( axis.y ) > .99f ? Vector3.forward : Vector3.up ).normalized;
        Vector3 up = Vector3.Cross( right , axis );

        float time = Application.isPlaying ? Time.time * noiseSpeed : 0;
        int   n = Mathf.Max( 2 , pointsPerCurve );

        // the spine : a bezier from A to B, the forward offsets as its handles
        // ( out along A's forward leaving, back along B's forward coming in )
        Vector3 aHandle = a + pointA.forward * forwardOffsetStart * forwardOffsetMultiplier;
        Vector3 bHandle = b - pointB.forward * forwardOffsetEnd * forwardOffsetMultiplier;

        var rand = new System.Random( seed );

        for ( int c = 0; c < curves.Count; c++ ) {
            var curve = curves[c];

            // each one its own way round, and its own amount out
            float angle = ( c + (float)rand.NextDouble() * .5f ) / curves.Count * Mathf.PI * 2;
            float amount = 1 - spreadRandomness * (float)rand.NextDouble();
            float noiseSeed = (float)rand.NextDouble() * 1000;

            var positions = new List<Vector3>();

            for ( int i = 0; i < n; i++ ) {
                float t = PointT( i , n );

                // the spine they all follow, and which ways are across it here
                Vector3 spine = Spine( a , aHandle , bHandle , b , t );
                Vector3 along = SpineDirection( a , aHandle , bHandle , b , t );
                Vector3 r = Vector3.ProjectOnPlane( right , along ).normalized;
                if ( r == Vector3.zero ) r = right;
                Vector3 u = Vector3.Cross( r , along ).normalized;

                float turn = angle + t * twist * Mathf.PI * 2;
                Vector3 across = Mathf.Cos( turn ) * r + Mathf.Sin( turn ) * u;

                Vector3 p = spine + across * spread * amount * spreadShape.Evaluate( t );

                // noise, faded out at the ends so they stay on the points
                float nx = Mathf.PerlinNoise( noiseSeed , t * noiseSize + time ) - .5f;
                float ny = Mathf.PerlinNoise( noiseSeed + 71.3f , t * noiseSize + time ) - .5f;
                p += ( nx * r + ny * u ) * 2 * noiseAmount * Mathf.Sin( t * Mathf.PI );

                positions.Add( p );
            }

#if UNITY_EDITOR
            if ( !Application.isPlaying ) UnityEditor.Undo.RecordObject( curve , "Re-shape Curves" ); // ( Ctrl Z puts it back )
#endif
            curve.positions = positions;
            curve.rotations = new List<Quaternion>();
            curve.powers = new List<Vector3>();

            for ( int i = 0; i < n; i++ ) {
                Vector3 prev = positions[Mathf.Max( i - 1 , 0 )];
                Vector3 next = positions[Mathf.Min( i + 1 , n - 1 )];
                Vector3 forward = ( next - prev ).normalized;
                if ( forward == Vector3.zero ) forward = axis;

                // leave / arrive straight along the points' forwards
                if ( forwardOffsetStart * forwardOffsetMultiplier != 0 && i == 0 ) forward = pointA.forward;
                if ( forwardOffsetEnd * forwardOffsetMultiplier != 0 && i == n - 1 ) forward = pointB.forward;

                curve.rotations.Add( Quaternion.LookRotation( forward , Vector3.Cross( forward , right ) ) );

                // handles a third of the way to each neighbour, so it flows smoothly through
                float t = PointT( i , n );
                curve.powers.Add( new Vector3(
                    Vector3.Distance( positions[i] , next ) / 3 ,
                    Vector3.Distance( positions[i] , prev ) / 3 ,
                    width * widthShape.Evaluate( t ) * EndTaper( t , length ) ) );
            }

            curve.closed = false;
            curve.FullBake();
        }
    }

    static Vector3 Spine( Vector3 p0 , Vector3 p1 , Vector3 p2 , Vector3 p3 , float t )
    {
        float s = 1 - t;
        return s * s * s * p0 + 3 * s * s * t * p1 + 3 * s * t * t * p2 + t * t * t * p3;
    }

    static Vector3 SpineDirection( Vector3 p0 , Vector3 p1 , Vector3 p2 , Vector3 p3 , float t )
    {
        float s = 1 - t;
        Vector3 d = 3 * s * s * ( p1 - p0 ) + 6 * s * t * ( p2 - p1 ) + 3 * t * t * ( p3 - p2 );
        return d.sqrMagnitude > 1e-8f ? d.normalized : ( p3 - p0 ).normalized;
    }

    // where control point i of n goes along the curve ( 0 - 1 ) : even, or bunched up toward the ends
    float PointT( int i , int n )
    {
        float u = (float)i / ( n - 1 );
        return u - endResolutionWeight * Mathf.Sin( u * Mathf.PI * 2 ) / ( Mathf.PI * 2 );
    }

    // 0 right at either end, 1 once it's endTaperLength meters in ( length : the whole way )
    float EndTaper( float t , float length )
    {
        if ( endTaperLength <= 0 ) return 1;
        float fromEnd = Mathf.Min( t , 1 - t ) * length;
        return Mathf.SmoothStep( 0 , 1 , fromEnd / endTaperLength );
    }

    void OnDrawGizmosSelected()
    {
        if ( pointA == null || pointB == null ) return;

        Gizmos.color = Color.cyan;
        // the spine they follow
        Vector3 a = pointA.position, b = pointB.position;
        Vector3 aHandle = a + pointA.forward * forwardOffsetStart * forwardOffsetMultiplier;
        Vector3 bHandle = b - pointB.forward * forwardOffsetEnd * forwardOffsetMultiplier;
        Vector3 last = a;

        for ( int i = 1; i <= 32; i++ ) {
            Vector3 p = Spine( a , aHandle , bHandle , b , i / 32f );
            Gizmos.DrawLine( last , p );
            last = p;
        }

        Gizmos.DrawWireSphere( pointA.position , .3f );
        Gizmos.DrawWireSphere( pointB.position , .3f );
    }
}
