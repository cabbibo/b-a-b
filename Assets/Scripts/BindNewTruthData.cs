using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IMMATERIA;
using EasyButtons;


public class BindNewTruthData : Binder
{
    public Form form;

    public int toAdd;
    public int toAddID = -1;
    public int total;

    public Transform truthAdder;

    [Tooltip( "0 -> 1 : the ones being added leave Truth Adder and join the truth, one by one. OnAdded takes the rest " +
              "( a cut scene's CutScenePathFollow drives this )" )]
    [Range( 0 , 1 )] public float addBlend;

    [Tooltip( "How much the ones being added are carried along with Truth Adder as it moves ( 1 = right with it, " +
              "0 = only pulled, so they trail behind )" )]
    [Range( 0 , 1 )] public float addFollow = 1;

    [Tooltip( "Some of them carried less and pulled softer, so they trail behind it as it moves ( 0 = all right with " +
              "it, 1 = the most trailing ones hardly carried at all )" )]
    [Range( 0 , 1 )] public float addTrail = .8f;

    [Tooltip( "How far out round Truth Adder the ones being added splay ( times its scale ), times the cube root of how " +
              "many there are ( so 8 to add = 2x as wide as 1, 64 = 4x : the same crowding however many )" )]
    public float addSpreadScale = 5;

    [Header( "Joining" )]
    [Tooltip( "How hard one that's just joined is thrown out from the truth's center ( at first )" )]
    public float joinBurst = 20000;

    [Tooltip( "How hard it's then sucked back in" )]
    public float joinSuck = 30000;

    [Tooltip( "How long the burst and suck take ( seconds ), before it settles into the usual" )]
    public float joinTime = 2;

    public enum AlignType { Grid , Mesh , Center }

    [Header( "Attempting To Align" )]
    [Tooltip( "On : the ones in the truth are pulled to their spots ( building over Align In Time ) and go grey, ending " +
              "right on them, still, all pointing the same way. Off : thrown out, then pulled back in to the center in " +
              "clumps, then the usual. Key this on a cut scene" )]
    public bool aligning;

    [Tooltip( "How long it takes to get all the way aligned after Aligning's turned on ( seconds )" )]
    public float alignInTime = 1.5f;

    [Tooltip( "How long letting go takes after it's turned off ( seconds : short, so it's a snap )" )]
    public float alignOutTime = .1f;

    [Tooltip( "How fast they turn to point the way their spot does once aligning ( a second : lower = slower, smoother )" )]
    public float alignTurnSpeed = 3;

    // how aligned they are now, 0 - 1 ( heads up / down to Aligning over the times above )
    float alignAmount;

    [Tooltip( "Grid = a cube of spots. Mesh = remaking a crystal : spread over Align Mesh's surface, pointing out along it. " +
              "Center = all at exactly the truth's center" )]
    public AlignType alignType = AlignType.Grid;

    [Tooltip( "How big the grid is ( across, in the truth's own space : 1 = about the size of its usual cloud's spots )" )]
    public float alignSize = 1;

    [Tooltip( "For Mesh : the crystal to remake ( needs Read/Write on in its import settings for builds )" )]
    public Mesh alignMesh;

    [Tooltip( "For Mesh : where it is ( its position, rotation and scale ). Else on the truth" )]
    public Transform alignMeshTransform;

    [Tooltip( "How hard they're thrown out when Aligning's turned off ( times how aligned they'd got ). Turning it on and " +
              "off = bouncing" )]
    public float alignBurst = 30000;

    [Tooltip( "How long the throw out lasts after a drop ( seconds )" )]
    public float alignBurstTime = .4f;

    [Tooltip( "How hard they're then pulled back in to the center, after the throw out" )]
    public float alignSuck = 30000;

    [Tooltip( "How long the pull back in takes to build up and fade ( seconds : longer than Align Burst Time, so it " +
              "comes after )" )]
    public float alignSuckTime = .8f;

    [Tooltip( "While they're pulled back in, how hard they also clump up : one clump for each island's crystals, round " +
              "the center" )]
    public float alignClump = 2000;

    [Tooltip( "How far out from the center the clumps are ( in the truth's own space )" )]
    public float alignClumpSize = .3f;

    [Header( "Continuous Alignment Attempts" )]
    [Tooltip( "On : it keeps trying to align by itself ( Aligning / Align Type ignored ) : quick into a grid ( its shape, " +
              "turn, size, crystal size and who goes where different every time ), moving some crystals about, shaking " +
              "more and more, then exploding. Never locks" )]
    public bool continuousAlignmentAttempts;

    public enum AttemptShape { Grid , Sphere , Tetrahedron , Pyramid , Cube , Octahedron , Icosahedron , Dodecahedron , RiemannSpiral , LorenzAttractor }

    [Tooltip( "What it can try to align to, one picked each time ( and any Attempt Meshes )" )]
    public AttemptShape[] attemptShapes = {
        AttemptShape.Grid , AttemptShape.Sphere , AttemptShape.Tetrahedron , AttemptShape.Pyramid , AttemptShape.Cube ,
        AttemptShape.Octahedron , AttemptShape.Icosahedron , AttemptShape.Dodecahedron , AttemptShape.RiemannSpiral ,
        AttemptShape.LorenzAttractor
    };

    [Tooltip( "Meshes it can try to align to too ( fitted to the same size : need Read/Write on in their import settings for builds )" )]
    public Mesh[] attemptMeshes;

    [Tooltip( "How often a shape's done along its edges instead of over its surface ( a sphere : three rings round it )" )]
    [Range( 0 , 1 )] public float attemptEdgeChance = .4f;

    [Tooltip( "How long it takes to get into each one ( seconds : quick )" )]
    public float attemptInTime = .3f;

    [Tooltip( "How long it's in each configuration ( seconds, once it's there ), shaking more and more till it explodes" )]
    public float timeInConfiguration = 3;

    [Tooltip( "How much that varies each time ( 0 = always the same, .5 = anywhere from half to one and a half times it )" )]
    [Range( 0 , 1 )] public float timeInConfigurationNoise = .4f;

    [Tooltip( "How long it's out between them ( seconds )" )]
    public float timeOutsideConfiguration = 2;

    [Tooltip( "How much that varies each time ( 0 = always the same, .5 = anywhere from half to one and a half times it )" )]
    [Range( 0 , 1 )] public float timeOutsideConfigurationNoise = .5f;

    [Tooltip( "How big each grid is, times Align Size ( picked between these, each time )" )]
    public Vector2 attemptSize = new Vector2( .7f , 1.5f );

    [Tooltip( "How big the crystals get while in it ( picked between these, each time : 1 = as usual )" )]
    public Vector2 attemptCrystalScale = new Vector2( .4f , 2 );

    [Tooltip( "Up to how many times in each it tries moving crystals to different spots" )]
    public int attemptShuffles = 3;

    [Tooltip( "About how many of them move each time ( 0 - 1 )" )]
    [Range( 0 , 1 )] public float attemptShuffleAmount = .3f;

    [Tooltip( "How long each move takes ( seconds )" )]
    public float attemptShuffleTime = .6f;

    [Tooltip( "How hard it's shaking by the end, just before it explodes ( in grid spots : 1 = a whole spot either way )" )]
    public float attemptShake = .6f;

    [Tooltip( "How the shaking builds ( 1 = steadily, higher = saved more for the end )" )]
    public float attemptShakeBuild = 2.5f;

    [Header( "Align To Final Crystal" )]
    [Tooltip( "On : slowly pulled onto Final Crystal ( spread all over its surface, pointing out along it ), shrinking " +
              "to Final Crystal Scale ( over everything else, attempts too ). Off : they let go bottom to top, each " +
              "blown away like dust, flashing white" )]
    public bool alignToFinalCrystal;

    [Tooltip( "The crystal to make ( its mesh, where it is, its turn and scale : needs Read/Write on in its import settings for builds )" )]
    public MeshFilter finalCrystal;

    [Tooltip( "How long the pull onto it takes to build up ( seconds : slow )" )]
    public float finalCrystalInTime = 6;

    [Tooltip( "How big the crystals get once on it ( 1 = as usual )" )]
    public float finalCrystalScale = .3f;

    [Header( "Align To Final Crystal : Letting Go" )]
    [Tooltip( "Once it's turned off : seconds from the bottom ones letting go to the top ones" )]
    public float finalLetGoTime = 8;

    [Tooltip( "How big the wind's swirls are ( world units ) : once they let go, curl noise is the only force on them, " +
              "like dust blown away" )]
    public float finalNoiseSize = 5;

    [Tooltip( "How hard the wind blows them" )]
    public float finalNoiseStrength = 200;

    [Tooltip( "How fast the wind's swirls change and flow" )]
    public float finalNoiseSpeed = .2f;

    [Tooltip( "How long each takes to get back to normal after it lets go : the wind giving way to the usual forces, " +
              "growing back to its usual size ( seconds : each its own, +- 40% )" )]
    public float finalGrowTime = 12;

    [Tooltip( "As each lets go it flashes to white over this many seconds ..." )]
    public float finalWhiteInTime = .2f;

    [Tooltip( "... then fades back to its own color over this many" )]
    public float finalWhiteOutTime = 1;

    [Tooltip( "How white the flash goes ( 0 = none, 1 = all the way )" )]
    [Range( 0 , 1 )] public float finalWhiteStrength = 1;

    [Header( "Super Simulation" )]
    [Tooltip( "On : extra alive. Attractors drift through it ( pulling, swirling, now and then pushing ), repellers carve " +
              "through, the whole thing breathes. Eased in and out over Super Fade Time" )]
    public bool superSimulation;

    public float superFadeTime = 1.5f;

    [Tooltip( "How hard it all pulls and pushes" )]
    public float superStrength = 1;

    [Tooltip( "How fast the attractors and repellers move about, and their pulls swell and fade" )]
    public float superSpeed = 1;

    [Tooltip( "How far out from the truth's center it all reaches ( world units ). Match it to the usual cloud : the " +
              "cyan sphere ( select this ) should take in most of the crystals" )]
    public float superSize = 30;

    [Tooltip( "How far up from the truth's center it all is ( world units ), so being bigger it doesn't go through the floor" )]
    public float superHeight = 15;

    [Tooltip( "Each crystal's own offset to every attractor / repeller ( Super Size units ), so they gather in clouds, " +
              "not lines. More = looser" )]
    public float superSpread = .15f;

    [Tooltip( "How fast the spread goes down to 0 ( tight ) and back up to Super Spread, each color at its own time " +
              "( times Super Speed )" )]
    public float superSpreadPulse = .25f;

    [Tooltip( "Smooth curl noise on top, flowing slowly" )]
    public float superNoise = 200;

    [Header( "Super Simulation : Color Clumping" )]
    [Tooltip( "How hard each island's crystals pull together ( round their own drifting spot ). Each color's pull comes " +
              "and goes at its own times" )]
    public float superColorClump = 300;

    [Tooltip( "How far out from the center each color's spot wanders ( Super Size units )" )]
    public float superColorClumpRange = .4f;

    [Tooltip( "How fast each color's pull comes and goes ( times Super Speed )" )]
    public float superColorClumpPulse = .3f;

    [Tooltip( "How much of the usual simulation's forces are kept while it's on ( 1 = all of them, 0 = none )" )]
    [Range( 0 , 1 )] public float superUsualForces = .4f;

    // ( the rest in Super Size units : 1 = Super Size )
    [Header( "Super Simulation : Attractors" )]
    [Range( 0 , 8 )] public int superAttractors = 5;

    [Tooltip( "How far out from the center they wander ( Super Size units )" )]
    public float superAttractRange = .6f;

    [Tooltip( "How far round each it reaches ( Super Size units )" )]
    public float superAttractRadius = .35f;

    [Tooltip( "How hard each pulls ( or pushes, when it's flipped )" )]
    public float superAttractPull = 600;

    [Tooltip( "How hard they swirl round each" )]
    public float superAttractSwirl = 400;

    [Tooltip( "How fast their pulls swell, fade and flip ( times Super Speed )" )]
    public float superAttractPulse = 1;

    [Header( "Super Simulation : Repellers" )]
    [Range( 0 , 8 )] public int superRepellers = 3;

    [Tooltip( "How far out from the center they wander ( Super Size units )" )]
    public float superRepelRange = .5f;

    [Tooltip( "How far round each it pushes ( Super Size units )" )]
    public float superRepelRadius = .17f;

    public float superRepelPush = 1500;

    [Header( "Super Simulation : Whole Thing" )]
    [Tooltip( "How hard it breathes in and out" )]
    public float superBreathe = 150;

    [Tooltip( "How fast it breathes ( times Super Speed )" )]
    public float superBreatheSpeed = .5f;

    [Tooltip( "How hard it's pulled back to the center, so it stays together" )]
    public float superHold = 300;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( 0 , 1 , 1 , .4f );
        Gizmos.DrawWireSphere( transform.position + Vector3.up * superHeight , superSize );
    }

    float superAmount;

    float SuperAmount()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );
        superAmount = superFadeTime > 0 ? Mathf.MoveTowards( superAmount , superSimulation ? 1 : 0 , dt / superFadeTime ) : ( superSimulation ? 1 : 0 );
        return superAmount;
    }

    public ComputeBuffer numCrystalsBuffer;

    float lastAlign;
    float alignRelease;
    float alignPull;

    // the pull back in : follows the throw out, but slower, so it builds after it and lasts longer ( asked once a
    // dispatch, after AlignRelease )
    float AlignPull()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );
        float k = alignSuckTime > 0 ? 1 - Mathf.Exp( -dt / alignSuckTime ) : 1;
        alignPull += ( alignRelease - alignPull ) * k;
        return alignPull;
    }

    /*
        For the Mesh alignment ( and the attempts' shapes ) : a point each, and which way it points. Spread evenly over
        the surface ( pointing out along it ), or along its edges ( pointing out from its middle ), or along a curve
        ( pointing along it ). Remade when what it's aligning to or how many crystals there are changes
    */
    ComputeBuffer alignPoints;
    ( object source , bool edges , bool fit , int count ) alignPointsMade;

    // what it's aligning to now ( a Mesh, an AttemptShape, or null = nothing ), along its edges, fitted to 1 across
    ( object source , bool edges , bool fit ) alignPointsWant;

    ComputeBuffer AlignPoints()
    {
        int count = Mathf.Max( 1 , total );
        var want = ( alignPointsWant.source , alignPointsWant.edges , alignPointsWant.fit , count );
        if ( alignPoints != null && alignPointsMade.Equals( want ) ) return alignPoints;

        alignPoints?.Release();
        alignPointsMade = want;

        var data = new Vector3[count * 2];
        var src  = want.source;

        if ( src is AttemptShape shape && shape == AttemptShape.Sphere ) {
            SpherePoints( data , count , want.edges );
        } else if ( src is AttemptShape curve && ( curve == AttemptShape.RiemannSpiral || curve == AttemptShape.LorenzAttractor ) ) {
            CurvePoints( data , count , curve == AttemptShape.RiemannSpiral ? RiemannSpiral() : LorenzAttractor() , curve == AttemptShape.RiemannSpiral );
        } else if ( src != null ) {
            Vector3[] verts;
            int[]     tris;
            Vector3[] norms = null;

            if ( src is Mesh mesh ) {
                verts = mesh.vertices;
                tris = mesh.triangles;
                norms = mesh.normals;
            } else {
                Solid( (AttemptShape)src , out verts , out tris );
            }

            if ( want.fit ) Fit( verts );

            if ( want.edges ) EdgePoints( data , count , verts , tris );
            else SurfacePoints( data , count , verts , tris , norms );
        }

        alignPoints = new ComputeBuffer( count , sizeof( float ) * 6 );
        alignPoints.SetData( data );
        return alignPoints;
    }

    // centered, and the longest side 1 across
    static void Fit( Vector3[] verts )
    {
        if ( verts.Length == 0 ) return;

        var b = new Bounds( verts[0] , Vector3.zero );
        foreach ( var v in verts ) b.Encapsulate( v );

        float s = 1 / Mathf.Max( Mathf.Max( b.size.x , b.size.y ) , Mathf.Max( b.size.z , .0001f ) );
        for ( int i = 0; i < verts.Length; i++ ) verts[i] = ( verts[i] - b.center ) * s;
    }

    static Vector3 Middle( Vector3[] verts )
    {
        var sum = Vector3.zero;
        foreach ( var v in verts ) sum += v;
        return verts.Length > 0 ? sum / verts.Length : sum;
    }

    // evenly over the surface : each triangle gets its share by area, spread over it with an R2 sequence
    static void SurfacePoints( Vector3[] data , int count , Vector3[] verts , int[] tris , Vector3[] norms )
    {
        var   areaUpTo = new float[tris.Length / 3];
        float area     = 0;
        for ( int t = 0; t < areaUpTo.Length; t++ ) {
            Vector3 a = verts[tris[t * 3]] , b = verts[tris[t * 3 + 1]] , c = verts[tris[t * 3 + 2]];
            area += Vector3.Cross( b - a , c - a ).magnitude * .5f;
            areaUpTo[t] = area;
        }

        if ( area <= 0 ) return;

        bool smooth = norms != null && norms.Length == verts.Length;
        var  middle = Middle( verts );

        for ( int i = 0; i < count; i++ ) {
            int t = System.Array.BinarySearch( areaUpTo , ( i + .5f ) / count * area );
            if ( t < 0 ) t = ~t;
            t = Mathf.Min( t , areaUpTo.Length - 1 );

            float u = ( .5f + i * .7548776662f ) % 1 , v = ( .5f + i * .5698402910f ) % 1;
            if ( u + v > 1 ) { u = 1 - u; v = 1 - v; }

            int     i0  = tris[t * 3] , i1 = tris[t * 3 + 1] , i2 = tris[t * 3 + 2];
            Vector3 pos = verts[i0] + ( verts[i1] - verts[i0] ) * u + ( verts[i2] - verts[i0] ) * v;
            Vector3 nor;

            if ( smooth ) {
                nor = ( norms[i0] * ( 1 - u - v ) + norms[i1] * u + norms[i2] * v ).normalized;
            } else {
                nor = Vector3.Cross( verts[i1] - verts[i0] , verts[i2] - verts[i0] ).normalized;
                if ( Vector3.Dot( nor , pos - middle ) < 0 ) nor = -nor; // ( pointing out )
            }

            data[i * 2] = pos;
            data[i * 2 + 1] = nor;
        }
    }

    // evenly along the edges where the surface folds ( or ends ), not the ones across flat faces
    static void EdgePoints( Vector3[] data , int count , Vector3[] verts , int[] tris )
    {
        var info = new Dictionary<( Vector3Int , Vector3Int ) , ( Vector3 a , Vector3 b , Vector3 n , int faces , bool fold )>();

        for ( int t = 0; t + 2 < tris.Length; t += 3 ) {
            Vector3 a = verts[tris[t]] , b = verts[tris[t + 1]] , c = verts[tris[t + 2]];
            Vector3 n = Vector3.Cross( b - a , c - a );
            if ( n.sqrMagnitude < 1e-12f ) continue;
            n.Normalize();

            foreach ( var (p, q) in new[] { ( a , b ) , ( b , c ) , ( c , a ) } ) {
                // ( by where they are, so meshes split at their seams still join up )
                var kp  = Vector3Int.RoundToInt( p * 10000 );
                var kq  = Vector3Int.RoundToInt( q * 10000 );
                bool pFirst = kp.x != kq.x ? kp.x < kq.x : kp.y != kq.y ? kp.y < kq.y : kp.z < kq.z;
                var key = pFirst ? ( kp , kq ) : ( kq , kp );

                if ( info.TryGetValue( key , out var e ) ) {
                    e.faces++;
                    if ( Vector3.Dot( e.n , n ) < .999f ) e.fold = true;
                    info[key] = e;
                } else {
                    info[key] = ( p , q , n , 1 , false );
                }
            }
        }

        var   edges     = new List<( Vector3 a , Vector3 b )>();
        var   lengthUpTo = new List<float>();
        float length    = 0;
        foreach ( var e in info.Values ) {
            if ( e.faces != 1 && !e.fold ) continue;
            edges.Add( ( e.a , e.b ) );
            length += Vector3.Distance( e.a , e.b );
            lengthUpTo.Add( length );
        }

        if ( length <= 0 ) return;

        var middle = Middle( verts );
        var upTo   = lengthUpTo.ToArray();

        for ( int i = 0; i < count; i++ ) {
            float s = ( i + .5f ) / count * length;
            int   k = System.Array.BinarySearch( upTo , s );
            if ( k < 0 ) k = ~k;
            k = Mathf.Min( k , upTo.Length - 1 );

            float start = k > 0 ? upTo[k - 1] : 0;
            float along = ( s - start ) / Mathf.Max( upTo[k] - start , .00001f );
            var   pos   = Vector3.Lerp( edges[k].a , edges[k].b , along );
            var   out_  = pos - middle;

            data[i * 2] = pos;
            data[i * 2 + 1] = out_.sqrMagnitude > 1e-10f ? out_.normalized : Vector3.up;
        }
    }

    // a sphere 1 across : evenly over it ( a Fibonacci spiral ), or three rings round it
    static void SpherePoints( Vector3[] data , int count , bool rings )
    {
        int perRing = Mathf.CeilToInt( count / 3f );

        for ( int i = 0; i < count; i++ ) {
            Vector3 p;

            if ( rings ) {
                float a = ( i / 3 + .5f ) / perRing * Mathf.PI * 2;
                float x = Mathf.Cos( a ) * .5f , y = Mathf.Sin( a ) * .5f;
                p = ( i % 3 ) == 0 ? new Vector3( x , y , 0 ) : ( i % 3 ) == 1 ? new Vector3( x , 0 , y ) : new Vector3( 0 , x , y );
            } else {
                float y = 1 - 2 * ( i + .5f ) / count;
                float r = Mathf.Sqrt( Mathf.Max( 0 , 1 - y * y ) );
                float a = i * 2.3999632f;
                p = new Vector3( Mathf.Cos( a ) * r , y , Mathf.Sin( a ) * r ) * .5f;
            }

            data[i * 2] = p;
            data[i * 2 + 1] = p.normalized;
        }
    }

    // evenly along a line through these points ( fitted to 1 across ), pointing along it ( or out from the middle )
    static void CurvePoints( Vector3[] data , int count , Vector3[] line , bool pointOut )
    {
        Fit( line );

        var   upTo   = new float[line.Length];
        float length = 0;
        for ( int i = 1; i < line.Length; i++ ) {
            length += Vector3.Distance( line[i - 1] , line[i] );
            upTo[i] = length;
        }

        if ( length <= 0 ) return;

        for ( int i = 0; i < count; i++ ) {
            float s = ( i + .5f ) / count * length;
            int   k = System.Array.BinarySearch( upTo , s );
            if ( k < 0 ) k = ~k;
            k = Mathf.Clamp( k , 1 , line.Length - 1 );

            float along = ( s - upTo[k - 1] ) / Mathf.Max( upTo[k] - upTo[k - 1] , .00001f );
            var   pos   = Vector3.Lerp( line[k - 1] , line[k] , along );
            var   dir   = pointOut ? pos : line[k] - line[k - 1];

            data[i * 2] = pos;
            data[i * 2 + 1] = dir.sqrMagnitude > 1e-12f ? dir.normalized : Vector3.up;
        }
    }

    // a log spiral in the plane, put onto the Riemann sphere ( stereographically ) : winding from pole to pole
    static Vector3[] RiemannSpiral()
    {
        const int   steps = 4000;
        const float turns = 40 , grow = .15f;

        var line = new Vector3[steps];
        for ( int i = 0; i < steps; i++ ) {
            float a  = ( i / ( steps - 1f ) * 2 - 1 ) * turns;
            float r  = Mathf.Exp( grow * a );
            float r2 = r * r;
            line[i] = new Vector3( 2 * r * Mathf.Cos( a ) , ( r2 - 1 ) , 2 * r * Mathf.Sin( a ) ) / ( 1 + r2 );
        }

        return line;
    }

    // the Lorenz attractor ( sigma 10, rho 28, beta 8/3 ), once it's settled onto it
    static Vector3[] LorenzAttractor()
    {
        const int   settle = 1000 , steps = 12000;
        const float dt     = .005f;

        var p    = new Vector3( .1f , 0 , 0 );
        var line = new Vector3[steps];

        for ( int i = -settle; i < steps; i++ ) {
            p += new Vector3( 10 * ( p.y - p.x ) , p.x * ( 28 - p.z ) - p.y , p.x * p.y - 8f / 3 * p.z ) * dt;
            if ( i >= 0 ) line[i] = new Vector3( p.x , p.z , p.y ); // ( its wings stood up )
        }

        return line;
    }

    // the platonic solids ( and a square pyramid ) : their corners, then their faces worked out ( the hull )
    static void Solid( AttemptShape shape , out Vector3[] verts , out int[] tris )
    {
        float phi = ( 1 + Mathf.Sqrt( 5 ) ) / 2;
        var   pts = new List<Vector3>();

        switch ( shape ) {
            case AttemptShape.Tetrahedron:
                pts.AddRange( new[] { new Vector3( 1 , 1 , 1 ) , new Vector3( 1 , -1 , -1 ) , new Vector3( -1 , 1 , -1 ) , new Vector3( -1 , -1 , 1 ) } );
                break;
            case AttemptShape.Pyramid:
                pts.AddRange( new[] { new Vector3( 1 , -1 , 1 ) , new Vector3( 1 , -1 , -1 ) , new Vector3( -1 , -1 , 1 ) , new Vector3( -1 , -1 , -1 ) , new Vector3( 0 , 1 , 0 ) } );
                break;
            case AttemptShape.Cube:
                Signs( pts , new Vector3( 1 , 1 , 1 ) );
                break;
            case AttemptShape.Octahedron:
                Signs( pts , new Vector3( 1 , 0 , 0 ) );
                Signs( pts , new Vector3( 0 , 1 , 0 ) );
                Signs( pts , new Vector3( 0 , 0 , 1 ) );
                break;
            case AttemptShape.Icosahedron:
                Signs( pts , new Vector3( 0 , 1 , phi ) );
                Signs( pts , new Vector3( 1 , phi , 0 ) );
                Signs( pts , new Vector3( phi , 0 , 1 ) );
                break;
            default: // Dodecahedron
                Signs( pts , new Vector3( 1 , 1 , 1 ) );
                Signs( pts , new Vector3( 0 , 1 / phi , phi ) );
                Signs( pts , new Vector3( 1 / phi , phi , 0 ) );
                Signs( pts , new Vector3( phi , 0 , 1 / phi ) );
                break;
        }

        verts = pts.ToArray();
        tris = Hull( verts );
    }

    // every +/- of v
    static void Signs( List<Vector3> pts , Vector3 v )
    {
        for ( int s = 0; s < 8; s++ ) {
            var p = new Vector3( ( s & 1 ) == 0 ? v.x : -v.x , ( s & 2 ) == 0 ? v.y : -v.y , ( s & 4 ) == 0 ? v.z : -v.z );
            if ( !pts.Contains( p ) ) pts.Add( p );
        }
    }

    // the faces round points that make a convex shape round the origin : each plane with them all on one side, its
    // points in order round it, fanned into triangles ( all facing out )
    static int[] Hull( Vector3[] pts )
    {
        var tris   = new List<int>();
        var planes = new List<Vector3>();

        for ( int i = 0; i < pts.Length; i++ )
        for ( int j = i + 1; j < pts.Length; j++ )
        for ( int k = j + 1; k < pts.Length; k++ ) {
            var n = Vector3.Cross( pts[j] - pts[i] , pts[k] - pts[i] );
            if ( n.sqrMagnitude < 1e-8f ) continue;
            n.Normalize();

            float d = Vector3.Dot( n , pts[i] );
            if ( d < 0 ) { n = -n; d = -d; }

            bool outside = false;
            foreach ( var p in pts ) if ( Vector3.Dot( n , p ) > d + 1e-4f ) { outside = true; break; }
            if ( outside || planes.Exists( q => Vector3.Dot( q , n ) > .9999f ) ) continue;
            planes.Add( n );

            var face = new List<int>();
            var mid  = Vector3.zero;
            for ( int m = 0; m < pts.Length; m++ ) {
                if ( Mathf.Abs( Vector3.Dot( n , pts[m] ) - d ) < 1e-4f ) { face.Add( m ); mid += pts[m]; }
            }
            mid /= face.Count;

            var x = ( pts[face[0]] - mid ).normalized;
            var y = Vector3.Cross( n , x );
            face.Sort( ( a , b ) => Mathf.Atan2( Vector3.Dot( pts[a] - mid , y ) , Vector3.Dot( pts[a] - mid , x ) )
                .CompareTo( Mathf.Atan2( Vector3.Dot( pts[b] - mid , y ) , Vector3.Dot( pts[b] - mid , x ) ) ) );

            for ( int f = 1; f + 1 < face.Count; f++ ) tris.AddRange( new[] { face[0] , face[f] , face[f + 1] } );
        }

        return tris.ToArray();
    }

    void OnDestroy() => alignPoints?.Release();

    static readonly int AlignAttemptID = Shader.PropertyToID( "_NewTruthAlignAttempt" );
    static readonly int AlignScaleID   = Shader.PropertyToID( "_NewTruthAlignScale" );
    static readonly int WhiteID        = Shader.PropertyToID( "_NewTruthWhite" );
    // on the final crystal, or still letting go of it ( finalLetGo 0 -> 1 : bottom to top ), the last let go was it
    // ( no burst or pull back in after : they drift off by themselves )
    bool  finalOn;
    bool  finalNow;
    bool  finalLast;
    float finalLetGo;

    // how aligned they are, heading to Aligning ( asked once a dispatch, first ). The greying and crystal size are on
    // the crystals' material, so they're globals ( each one's let go and rainbow are in the particles )
    float AlignAmount()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );

        // the final crystal over everything : kept till they've all let go of it, so they don't jump to another shape
        bool canFinal = finalCrystal != null && finalCrystal.sharedMesh != null;
        finalOn = canFinal && alignToFinalCrystal;

        if ( finalOn ) {
            finalNow = true;
            finalLetGo = 0;
        } else if ( finalNow ) {
            // ( held till the last ones' rainbows are done too, so they've all grown back before it lets go of the scale )
            float letGoTime = Mathf.Max( finalLetGoTime , .0001f );
            finalLetGo += dt / letGoTime;
            if ( finalLetGo >= 1 + finalGrowTime * 1.4f / letGoTime || !canFinal ) {
                finalNow = false;
                alignAmount = 0; // ( all gone already )
            }
        }

        bool letting = finalNow && !finalOn;

        // what it's heading for : the final crystal, Aligning / Align Type, or the attempts doing it by themselves
        bool on = aligning;
        alignTypeNow = alignType;
        if ( finalNow ) {
            FinalCrystal();
            on = finalOn;
        } else if ( continuousAlignmentAttempts ) {
            StepAttempts( dt , out on );
        } else {
            PlainGrid();
            alignPointsWant = ( alignMesh != null ? alignMesh : null , false , false );
        }

        if ( finalNow ) finalLast = true;
        else if ( on ) finalLast = false;

        float time = on ? ( finalNow ? finalCrystalInTime : continuousAlignmentAttempts ? attemptInTime : alignInTime ) : alignOutTime;
        if ( !letting ) alignAmount = time > 0 ? Mathf.MoveTowards( alignAmount , on ? 1 : 0 , dt / time ) : ( on ? 1 : 0 );

        Shader.SetGlobalFloat( AlignAttemptID , alignAmount );
        Shader.SetGlobalFloat( AlignScaleID , alignCrystalScale );
        Shader.SetGlobalVector( WhiteID , new Vector4( finalWhiteInTime , finalWhiteOutTime , finalWhiteStrength , 0 ) );
        return alignAmount;
    }

    // onto the final crystal's surface where it is, each its own spot, still, shrunk. The attempts wait till after
    void FinalCrystal()
    {
        alignTypeNow = AlignType.Mesh;
        alignPointsWant = ( finalCrystal.sharedMesh , false , false );
        alignPerm = new Vector4( 1 , 0 , 0 , 0 );
        alignShuffle = new Vector4( 0 , 0 , 0 , 1 );
        alignShake = 0;
        alignCrystalScale = finalCrystalScale;

        attemptOn = false;
        attemptTimer = 0;
        attemptFor = timeOutsideConfiguration;
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat( AlignAttemptID , 0 );
        Shader.SetGlobalFloat( AlignScaleID , 1 );
    }

    // the final crystal's bottom and top ( world y ), so they let go bottom to top
    Vector4 FinalHeight()
    {
        if ( !finalNow ) return new Vector4( 0 , 1 , 0 , 0 );

        var   b  = finalCrystal.sharedMesh.bounds;
        var   m  = finalCrystal.transform.localToWorldMatrix;
        float lo = float.MaxValue , hi = float.MinValue;
        for ( int i = 0; i < 8; i++ ) {
            var c = b.center + Vector3.Scale( b.extents , new Vector3( ( i & 1 ) == 0 ? -1 : 1 , ( i & 2 ) == 0 ? -1 : 1 , ( i & 4 ) == 0 ? -1 : 1 ) );
            float y = m.MultiplyPoint3x4( c ).y;
            lo = Mathf.Min( lo , y );
            hi = Mathf.Max( hi , y );
        }

        return new Vector4( lo , hi , 0 , 0 );
    }

    /*
        The grid they align to : a box of spots alignGridDims across ( turned and sized by alignGrid ), crystal id's
        spot = ( id * a + b ) % total ( alignPerm.xy ). Moving some about = swapping pairs of spots ( spot xor a key,
        alignPerm.z before, .w now, each pair swapping or not by its seed, alignShuffle.x before, .y now, alignShuffle.z
        of them ), alignShuffle.w how far through the move
    */
    Matrix4x4 alignGrid = Matrix4x4.identity;
    Vector3   alignGridDims = Vector3.one;
    Vector4   alignPerm = new Vector4( 1 , 0 , 0 , 0 );
    Vector4   alignShuffle = new Vector4( 0 , 0 , 0 , 1 );
    float     alignShake;
    float     alignCrystalScale = 1;

    // just Aligning : the plain cube grid
    void PlainGrid()
    {
        float side = Mathf.Ceil( Mathf.Pow( Mathf.Max( total , 1 ) , 1f / 3 ) - .001f );
        alignGrid = Matrix4x4.identity;
        alignGridDims = Vector3.one * side;
        alignPerm = new Vector4( 1 , 0 , 0 , 0 );
        alignShuffle = new Vector4( 0 , 0 , 0 , 1 );
        alignShake = 0;
        alignCrystalScale = 1;
    }

    /*
        Continuous attempts : quick into a new grid, held Time In Configuration ( moving some crystals about, shaking
        more and more ), then let go ( the explosion : letting go throws them out ), out for Time Outside Configuration,
        and again. Both times noisy, so it's not a steady cycle
    */
    AlignType alignTypeNow;
    AlignType attemptTypeNow; // ( Grid, or Mesh for the shapes )
    bool      attemptOn;
    float     attemptTimer;
    float     attemptFor;
    int       shufflesLeft;
    float     nextShuffle;

    void StepAttempts( float dt , out bool on )
    {
        attemptTimer += dt;

        if ( attemptTimer >= attemptFor ) {
            attemptOn = !attemptOn;
            attemptTimer = 0;
            attemptFor = attemptOn
                ? attemptInTime + timeInConfiguration * ( 1 + Random.Range( -1f , 1f ) * timeInConfigurationNoise )
                : timeOutsideConfiguration * ( 1 + Random.Range( -1f , 1f ) * timeOutsideConfigurationNoise );

            if ( attemptOn ) NewConfiguration();
        }

        alignTypeNow = attemptTypeNow;
        on = attemptOn;
        if ( !attemptOn ) return;

        float held    = Mathf.Max( 0 , attemptTimer - attemptInTime );
        float holdFor = Mathf.Max( .0001f , attemptFor - attemptInTime );

        // shaking more and more till it goes
        alignShake = attemptShake * Mathf.Pow( Mathf.Clamp01( held / holdFor ) , attemptShakeBuild );

        // moving some about, now and then ( one move at a time )
        alignShuffle.z = attemptShuffleAmount;
        alignShuffle.w = attemptShuffleTime > 0 ? Mathf.Min( 1 , alignShuffle.w + dt / attemptShuffleTime ) : 1;

        if ( shufflesLeft > 0 && held >= nextShuffle && alignShuffle.w >= 1 ) {
            shufflesLeft--;
            nextShuffle = held + holdFor * Random.Range( .15f , .35f );

            alignPerm.z = alignPerm.w;
            alignPerm.w = Random.Range( 1 , Mathf.Max( 2 , Mathf.NextPowerOfTwo( Mathf.Max( 1 , total ) ) ) );
            alignShuffle.x = alignShuffle.y;
            alignShuffle.y = Random.Range( 0f , 1000f );
            alignShuffle.w = 0;
        }
    }

    void NewConfiguration()
    {
        int n = Mathf.Max( 1 , total );

        // what it's trying for : one of the shapes or meshes ( a grid if there's none, or that's what's picked )
        int    shapes = attemptShapes != null ? attemptShapes.Length : 0;
        int    meshes = attemptMeshes != null ? attemptMeshes.Length : 0;
        int    pick   = Random.Range( 0 , Mathf.Max( 1 , shapes + meshes ) );
        object shape  = pick < shapes ? attemptShapes[pick] : pick - shapes < meshes && attemptMeshes[pick - shapes] != null ? attemptMeshes[pick - shapes] : null;
        bool   grid   = shape == null || ( shape is AttemptShape picked && picked == AttemptShape.Grid );

        attemptTypeNow = grid ? AlignType.Grid : AlignType.Mesh;
        alignPointsWant = ( grid ? null : shape , Random.value < attemptEdgeChance , true );

        // its shape : each side its own length ( long, flat, cube - ish ... ), with enough spots for all of them
        var   aspect = new Vector3( Random.Range( .2f , 1f ) , Random.Range( .2f , 1f ) , Random.Range( .2f , 1f ) );
        float s      = Mathf.Pow( n / ( aspect.x * aspect.y * aspect.z ) , 1f / 3 );
        alignGridDims = new Vector3( Mathf.Ceil( aspect.x * s ) , Mathf.Ceil( aspect.y * s ) , Mathf.Ceil( aspect.z * s ) );

        // ( the grid's times Align Size in the compute, the shapes' here )
        alignGrid = Matrix4x4.TRS( Vector3.zero , Random.rotation , Vector3.one * Random.Range( attemptSize.x , attemptSize.y ) * ( grid ? 1 : alignSize ) );
        alignCrystalScale = Random.Range( attemptCrystalScale.x , attemptCrystalScale.y );

        // who goes where : a sharing no factor with n, so each gets its own spot
        int a = 1;
        for ( int i = 0; i < 20 && n > 1; i++ ) {
            int t = Random.Range( 1 , n );
            if ( Gcd( t , n ) == 1 ) { a = t; break; }
        }

        alignPerm = new Vector4( a , Random.Range( 0 , n ) , 0 , 0 );
        alignShuffle = new Vector4( 0 , 0 , attemptShuffleAmount , 1 );
        alignShake = 0;

        shufflesLeft = Mathf.Min( attemptShuffles , Random.Range( 1 , attemptShuffles + 1 ) );
        nextShuffle = ( attemptFor - attemptInTime ) * Random.Range( .1f , .3f );
    }

    static int Gcd( int a , int b )
    {
        while ( b != 0 ) { int t = a % b; a = b; b = t; }
        return a;
    }

    // how much it's just let go ( how aligned it was ), fading off over Align Burst Time ( asked once a dispatch )
    float AlignRelease()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );
        alignRelease *= alignBurstTime > 0 ? Mathf.Exp( -dt / alignBurstTime ) : 0;
        alignRelease += finalLast ? 0 : Mathf.Max( 0 , lastAlign - alignAmount );
        lastAlign = alignAmount;
        return alignRelease;
    }

    Matrix4x4 lastTruthAdder;
    bool      hasLastTruthAdder;

    public override void Create()
    {
        GetTotal();
        form.count = Mathf.Max( 1 , total );

        // the form needs at least 1 particle, but with no crystals that 1 shouldn't be drawn
        foreach (var drawer in FindObjectsOfType<DrawInstancedMesh>( true )) {
            if ( drawer.form == form ) {
                drawer.enabled = total > 0;
            }
        }
    }

    public void GetTotal()
    {

        // the ones waiting to be added ( tmp ) counted too : this can run before StateCheck's ConsumeCrystals, and then
        // they'd have no particles
        // ( edit mode : what's saved , not FullState's numbers left in BaseScene - its LoadState only runs playing )
        var state = WrenUtils.God.state;
        bool live = Application.isPlaying && state != null;
        var collected = live ? state.crystalsCollectedPerIsland : PlayerPrefsX.GetIntArray( "_CrystalsCollectedPerIsland" );
        var tmp = live ? state.tmpCrystalsCollectedPerIsland : PlayerPrefsX.GetIntArray( "_TMPCrystalsCollectedPerIsland" );

        var perIsland = new int[7];
        for ( int i = 0; i < perIsland.Length; i++ ) {
            if ( collected != null && i < collected.Length ) perIsland[i] += collected[i];
            if ( tmp != null && i < tmp.Length ) perIsland[i] += tmp[i];
        }

        total = 0;
        foreach (var n in perIsland) total += n;

        numCrystalsBuffer = new ComputeBuffer( 7 , sizeof(int) );
        numCrystalsBuffer.SetData( perIsland );


    }

    public override void Bind()
    {

        toBind.BindInt( "_ToAdd" , () => toAdd );
        toBind.BindInt( "_Total" , () => total );
        toBind.BindBuffer( "_NumCrystalsBuffer" , () => numCrystalsBuffer );
        toBind.BindInt( "_ToAddID" , () => toAddID );
        toBind.BindFloat( "_AddBlend" , () => addBlend );

        toBind.BindMatrix( "_TruthAdder" , () => truthAdder.localToWorldMatrix );
        toBind.BindMatrix( "_TruthAdderMove" , TruthAdderMove );
        toBind.BindFloat( "_AddFollow" , () => addFollow );
        toBind.BindFloat( "_AddTrail" , () => addTrail );
        toBind.BindFloat( "_AddSpread" , () => addSpreadScale );
        toBind.BindFloat( "_JoinBurst" , () => joinBurst );
        toBind.BindFloat( "_JoinSuck" , () => joinSuck );
        toBind.BindFloat( "_JoinTime" , () => joinTime );
        toBind.BindFloat( "_AlignAttempt" , AlignAmount );
        toBind.BindFloat( "_AlignSize" , () => alignSize );
        toBind.BindFloat( "_AlignTurn" , () => alignTurnSpeed );
        toBind.BindFloat( "_AlignRelease" , AlignRelease );
        toBind.BindFloat( "_AlignBurst" , () => alignBurst );
        toBind.BindFloat( "_AlignPull" , AlignPull );
        toBind.BindFloat( "_AlignSuck" , () => alignSuck );
        toBind.BindFloat( "_AlignClump" , () => alignClump );
        toBind.BindFloat( "_AlignClumpSize" , () => alignClumpSize );
        toBind.BindFloat( "_Super" , SuperAmount );
        toBind.BindFloat( "_SuperStrength" , () => superStrength );
        toBind.BindFloat( "_SuperSpeed" , () => superSpeed );
        toBind.BindFloat( "_SuperSize" , () => superSize );
        toBind.BindFloat( "_SuperUsual" , () => superUsualForces );
        toBind.BindFloat( "_SuperSpread" , () => superSpread );
        toBind.BindFloat( "_SuperSpreadPulse" , () => superSpreadPulse );
        toBind.BindFloat( "_SuperNoise" , () => superNoise );
        toBind.BindFloat( "_SuperHeight" , () => superHeight );
        toBind.BindFloat( "_SuperColorClump" , () => superColorClump );
        toBind.BindFloat( "_SuperColorClumpRange" , () => superColorClumpRange );
        toBind.BindFloat( "_SuperColorClumpPulse" , () => superColorClumpPulse );
        toBind.BindInt( "_SuperAttractors" , () => superAttractors );
        toBind.BindFloat( "_SuperAttractRange" , () => superAttractRange );
        toBind.BindFloat( "_SuperAttractRadius" , () => superAttractRadius );
        toBind.BindFloat( "_SuperAttractPull" , () => superAttractPull );
        toBind.BindFloat( "_SuperAttractSwirl" , () => superAttractSwirl );
        toBind.BindFloat( "_SuperAttractPulse" , () => superAttractPulse );
        toBind.BindInt( "_SuperRepellers" , () => superRepellers );
        toBind.BindFloat( "_SuperRepelRange" , () => superRepelRange );
        toBind.BindFloat( "_SuperRepelRadius" , () => superRepelRadius );
        toBind.BindFloat( "_SuperRepelPush" , () => superRepelPush );
        toBind.BindFloat( "_SuperBreathe" , () => superBreathe );
        toBind.BindFloat( "_SuperBreatheSpeed" , () => superBreatheSpeed );
        toBind.BindFloat( "_SuperHold" , () => superHold );
        toBind.BindInt( "_AlignType" , () => (int)alignTypeNow );
        toBind.BindMatrix( "_AlignGrid" , () => alignGrid );
        toBind.BindVector3( "_AlignGridDims" , () => alignGridDims );
        toBind.BindVector4( "_AlignPerm" , () => alignPerm );
        toBind.BindVector4( "_AlignShuffle" , () => alignShuffle );
        toBind.BindFloat( "_AlignShake" , () => alignShake );
        toBind.BindBuffer( "_AlignPoints" , AlignPoints );
        toBind.BindInt( "_AlignPoints_COUNT" , () => alignPointsWant.source != null ? Mathf.Max( 1 , total ) : 0 ); // ( 0 = nothing to align to )
        toBind.BindMatrix( "_AlignMesh" , () => finalNow ? finalCrystal.transform.localToWorldMatrix : alignMeshTransform != null ? alignMeshTransform.localToWorldMatrix : Matrix4x4.identity );
        toBind.BindInt( "_AlignMeshOnTruth" , () => finalNow ? 0 : continuousAlignmentAttempts || alignMeshTransform == null ? 1 : 0 );
        toBind.BindInt( "_AlignFinal" , () => finalNow ? 1 : 0 );
        toBind.BindFloat( "_FinalLetGo" , () => finalLetGo );
        toBind.BindVector4( "_FinalHeight" , FinalHeight );
        toBind.BindFloat( "_FinalGrowTime" , () => finalGrowTime );
        toBind.BindVector4( "_FinalNoise" , () => new Vector4( finalNoiseSize , finalNoiseStrength , finalNoiseSpeed , 0 ) );

    }

    // how Truth Adder moved since the last dispatch ( asked once a dispatch )
    Matrix4x4 TruthAdderMove()
    {
        var now = truthAdder.localToWorldMatrix;
        var move = hasLastTruthAdder ? now * lastTruthAdder.inverse : Matrix4x4.identity;
        lastTruthAdder = now;
        hasLastTruthAdder = true;
        return move;
    }


    public override void OnBirthed()
    {

    }

    public void SetToAdd( int id , int number )
    {
        toAdd = number;
        toAddID = id;
        addBlend = 0;
    }

    [Button( "OnAdded" )]
    public void OnAdded()
    {
        toAdd = 0;
        toAddID = -1;
        addBlend = 0;
    }

    [Button( "RandomToAdd" )]
    public void RandomToAdd()
    {
        // randomID
        int id = Random.Range( 0 , 7 );

        int count = WrenUtils.God.state.crystalsCollectedPerIsland[id];

        int randCount = Random.Range( 0 , count );
        SetToAdd( id , randCount );


    }
}