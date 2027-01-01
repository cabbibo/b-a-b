using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// What every crystal of a bird is cut like. Shape , on the CrystalBirdSO.
public enum CrystalShape { LowPoly , NaturalCrystal , Gemstone }

// The crystals for the two finer shapes , cut once and then shared by every bird there is. It's the crystal cutter's way ( CrystalCutter ): begin with a block and
// take a plane off it , again and again. The planes come from the outline of the low poly stone it stands in for , so a bird keeps its shape and its size.
//   Natural crystal   a shard as the crystal cutter makes them: six uneven sides and a steep point of uneven facets. Five ways to have grown ( Natural ). Only
//                     how it gets wider or narrower along the way is still the low poly stone's
//   Gemstone          the same all round: a thin girdle , two rows of facets up to a flat table , and one row down to the point
// Feathers have no outline of their own but four numbers , so they get one of a few with the widest place further along ( BELTS ).
public static class CrystalShapes
{
    const int CUTS = 13 , VARIED = 5;
    static readonly float[] BELTS = { .22f , .36f , .5f , .64f };
    static readonly int SHAPES = CUTS + BELTS.Length;
    public static readonly int COUNT = SHAPES * ( VARIED + 1 );

    static Mesh[] meshes;
    static readonly List<Vector3>[] corners = new List<Vector3>[SHAPES * ( VARIED + 1 )] , wheres = new List<Vector3>[SHAPES * ( VARIED + 1 )];

    // which one. nth: any number that stays the same for that stone
    public static int Of( CrystalShape look , Cutting cut , int nth ) { return At( look , (int)cut , nth ); }
    public static int Feather( CrystalShape look , float belt , int nth )
    {
        int best = 0; for ( int i = 1; i < BELTS.Length; i++ ) if ( Mathf.Abs( BELTS[i] - belt ) < Mathf.Abs( BELTS[best] - belt ) ) best = i;
        return At( look , CUTS + best , nth );
    }
    static int At( CrystalShape look , int shape , int nth ) { return look == CrystalShape.Gemstone ? SHAPES * VARIED + shape : shape * VARIED + ( nth & 0x7fffffff ) % VARIED; }
    // the low poly cut that is most like it , for whoever only knows those ( ShardTrail )
    public static Cutting Like( int i ) { int shape = i >= SHAPES * VARIED ? i - SHAPES * VARIED : i / VARIED; return shape < CUTS ? (Cutting)shape : Cutting.Kite; }

    // the same as CrystalCuts.Sides: one unit wide , one up and one down , one long
    public static void Sides( int i , out List<Vector3> at , out List<Vector3> where )
    {
        if ( corners[i] == null ) {
            bool gem = i >= SHAPES * VARIED; int shape = gem ? i - SHAPES * VARIED : i / VARIED;
            List<Vector2> rim = Hull( shape < CUTS ? CrystalCuts.Rim( (Cutting)shape ) : Feather( BELTS[shape - CUTS] ) );
            var a = new List<Vector3>(); var w = new List<Vector3>(); Fan( gem ? Gem( rim ) : Natural( rim , shape == (int)Cutting.Head , i % VARIED , new System.Random( 71 + i * 13 ) ) , a , w );
            wheres[i] = w; corners[i] = a;
        }
        at = corners[i]; where = wheres[i];
    }

    public static Mesh Make( int i )
    {
        if ( meshes == null ) meshes = new Mesh[COUNT];
        if ( meshes[i] != null ) return meshes[i];
        List<Vector3> v , w; Sides( i , out v , out w );
        var real = new List<Vector2>(); var t = new int[v.Count]; int side = 0;
        // y: a number for each side of a natural one , its shader wants to tell them apart. 0 for the gemstones
        for ( int k = 0; k < t.Length; k++ ) { t[k] = k; if ( k % 3 == 0 && w[k].z < .5f ) side++; real.Add( new Vector2( 1f , i >= SHAPES * VARIED ? 0f : .1f + .9f * Mathf.Repeat( side * .618f , 1f ) ) ); }
        Mesh m = new Mesh { name = "Crystal shape " + i , hideFlags = HideFlags.DontSave };
        m.SetVertices( v ); m.SetUVs( 0 , w ); m.SetUVs( 1 , real ); m.SetTriangles( t , 0 ); m.bounds = new Bounds( new Vector3( 0f , 0f , .5f ) , new Vector3( 1f , 2f , 1.1f ) );
        return meshes[i] = m;
    }

    // ── Outlines , seen from above. x along , y across
    static Vector2[] Feather( float m )
    {
        float a = m * .5f , b = m + ( 1f - m ) * .5f;
        return new[] { new Vector2( 0f , .03f ) , new Vector2( a , .32f ) , new Vector2( m , .5f ) , new Vector2( b , .32f ) , new Vector2( 1f , .03f ) , new Vector2( 1f , -.03f ) , new Vector2( b , -.32f ) , new Vector2( m , -.5f ) , new Vector2( a , -.32f ) , new Vector2( 0f , -.03f ) };
    }
    static float Turn( Vector2 a , Vector2 b , Vector2 c ) { return ( b.x - a.x ) * ( c.y - a.y ) - ( b.y - a.y ) * ( c.x - a.x ); }
    // planes can only cut what bulges , so any dents are left out
    static List<Vector2> Hull( Vector2[] rim )
    {
        var p = new List<Vector2>( rim ); p.Sort( ( a , b ) => a.x != b.x ? a.x.CompareTo( b.x ) : a.y.CompareTo( b.y ) );
        var h = new List<Vector2>();
        for ( int pass = 0; pass < 2; pass++ ) {
            int from = h.Count;
            foreach ( Vector2 q in p ) { while ( h.Count >= from + 2 && Turn( h[h.Count - 2] , h[h.Count - 1] , q ) <= 1e-5f ) h.RemoveAt( h.Count - 1 ); h.Add( q ); }
            h.RemoveAt( h.Count - 1 ); p.Reverse();
        }
        return h;
    }

    // ── The planes
    // through a line that is d out from the middle at height y , and in * d further in at height y1
    static void Slope( List<List<Vector3>> f , Vector3 mid , Vector3 n , float d , float y , float inward , float y1 )
    {
        Vector3 up = n * Mathf.Abs( y1 - y ) + Vector3.up * ( Mathf.Sign( y1 - y ) * d * inward );
        Cut( f , mid + n * d + Vector3.up * y , up.normalized );
    }

    // The ways one can have grown. how long its point is , how long the one at the root ( 0: broken off there ) , how wide , how long , how flat , how much of the point is one big side
    static readonly float[][] GREW = {
        new[] { .27f , 0f   , .92f , 1.00f , 0f   , .25f } ,        // a point , broken off at the root
        new[] { .24f , .20f , .86f , 1.03f , 0f   , .15f } ,        // pointed at both ends
        new[] { .13f , 0f   , 1.0f , .90f  , .45f , .60f } ,        // wide and short , a slab with a chisel's edge
        new[] { .40f , .10f , .76f , 1.05f , 0f   , .80f } ,        // a splinter , nearly all of its point is one side
        new[] { .36f , .30f , 1.0f , .94f  , .15f , .35f } };       // stout , pointed at both ends

    // Round is easier: here it is 1 out to every side , and it's made to fit at the end
    static List<List<Vector3>> Natural( List<Vector2> rim , bool pointy , int way , System.Random dice )
    {
        System.Func<float , float , float> R = ( a , b ) => a + ( b - a ) * (float)dice.NextDouble();
        float[] g = GREW[way]; float tip = pointy ? Mathf.Max( g[0] , .34f ) : g[0] , root = g[1];
        // how wide the stone it stands in for is near the root and near the tip. Mostly straight , a shard has long straight sides
        float w0 = Wide( rim , .2f ) , w1 = Wide( rim , .8f ) , most = Mathf.Max( w0 , w1 ) , straight = pointy ? .25f : .6f;
        w0 = Mathf.Lerp( w0 / most , 1f , straight ); w1 = Mathf.Lerp( w1 / most , 1f , straight );

        List<List<Vector3>> f = Block( 2f , 2f ); float turned = R( 0f , 1f ); var a6 = new float[6];
        for ( int i = 0; i < 6; i++ ) {
            float a = a6[i] = ( i + turned + R( -.16f , .16f ) ) * Mathf.PI / 3f; Vector3 n = new Vector3( Mathf.Cos( a ) , 0f , Mathf.Sin( a ) );
            float d = R( .72f , 1f ) * ( 1f - g[4] * Mathf.Abs( n.z ) );    // some sides are far wider than others
            n = new Vector3( n.x , n.z , 0f );
            Cut( f , n * ( d * w0 ) + Vector3.forward * .2f , ( n + Vector3.forward * ( d * ( w0 - w1 ) / .6f ) ).normalized );
        }
        Point( f , a6 , tip , w1 , g[5] , true , R );
        if ( root > 0f ) Point( f , a6 , root , w0 , g[5] , false , R );
        else {
            Cut( f , Vector3.forward * .03f , new Vector3( R( -.07f , .07f ) , R( -.07f , .07f ) , -1f ).normalized );
            Cut( f , Vector3.forward * .05f , new Vector3( R( .1f , .22f ) , R( -.2f , .2f ) , -1f ).normalized );
        }
        return Fit( f , g[2] , g[3] );
    }

    // three big sides and three small ones between them , not quite meeting in the middle
    static void Point( List<List<Vector3>> f , float[] around , float length , float wide , float one , bool tip , System.Func<float , float , float> R )
    {
        int big = (int)R( 0f , 5.99f );
        for ( int i = 0; i < 6; i++ ) {
            float a = around[i] + R( -.12f , .12f ) , high = length * ( i == big ? 1f - one * .35f : 1f + ( ( i + big ) % 2 == 0 ? R( 0f , .12f ) : R( .12f , .4f ) ) );
            float steep = ( i == big ? length * ( 1f + one ) : length * R( .9f , 1.15f ) ) / wide;
            Vector3 n = new Vector3( Mathf.Cos( a ) * steep , Mathf.Sin( a ) * steep , tip ? 1f : -1f ).normalized;
            float z = 1f - length + high; Cut( f , Vector3.forward * ( tip ? z : 1f - z ) , n );
        }
    }

    static float Wide( List<Vector2> rim , float z )
    {
        float w = .02f;
        for ( int i = 0; i < rim.Count; i++ ) { Vector2 a = rim[i] , b = rim[( i + 1 ) % rim.Count]; if ( Mathf.Min( a.x , b.x ) <= z && Mathf.Max( a.x , b.x ) >= z && Mathf.Abs( a.x - b.x ) > 1e-5f ) w = Mathf.Max( w , Mathf.Abs( Mathf.Lerp( a.y , b.y , ( z - a.x ) / ( b.x - a.x ) ) ) ); }
        return w;
    }

    // as big as the stones it stands in for: one across , two high , one long , or that much of it
    static List<List<Vector3>> Fit( List<List<Vector3>> f , float wide , float length )
    {
        Vector3 lo = Vector3.one * 9f , hi = -lo; foreach ( List<Vector3> l in f ) foreach ( Vector3 p in l ) { lo = Vector3.Min( lo , p ); hi = Vector3.Max( hi , p ); }
        Vector3 mid = ( lo + hi ) * .5f , size = hi - lo;
        foreach ( List<Vector3> l in f ) for ( int i = 0; i < l.Count; i++ ) l[i] = new Vector3( ( l[i].x - mid.x ) / size.x * wide , ( l[i].y - mid.y ) / size.y * 2f * wide , ( l[i].z - lo.z ) / size.z * length );
        return f;
    }

    static List<List<Vector3>> Gem( List<Vector2> rim )
    {
        List<List<Vector3>> f = Block(); Vector3 mid = Middle( rim ); int n = rim.Count;
        for ( int i = 0; i < n; i++ ) {
            Vector3 o , o1; float d , d1; Edge( rim , mid , i , out o , out d ); Edge( rim , mid , ( i + 1 ) % n , out o1 , out d1 );
            Cut( f , mid + o * d , o );                                         // the girdle
            Slope( f , mid , o , d , .10f , .30f , .66f );                      // the big facets
            Slope( f , mid , o , d , -.10f , 1f , -1f );                        // and down to the point
            // the stars , between two of those. They begin further in
            Vector3 s = ( o + o1 ).normalized , c = new Vector3( rim[( i + 1 ) % n].y , 0f , rim[( i + 1 ) % n].x ) - mid; float far = Vector3.Dot( c , s );
            if ( far > .02f ) Slope( f , mid , s , far * .70f , .66f , .45f , 1f );
        }
        return f;
    }

    static Vector3 Middle( List<Vector2> rim ) { Vector2 m = Vector2.zero; foreach ( Vector2 r in rim ) m += r / rim.Count; return new Vector3( m.y , 0f , m.x ); }
    static void Edge( List<Vector2> rim , Vector3 mid , int i , out Vector3 n , out float d )
    {
        Vector2 a = rim[i] , b = rim[( i + 1 ) % rim.Count]; Vector3 A = new Vector3( a.y , 0f , a.x ) , e = new Vector3( b.y - a.y , 0f , b.x - a.x );
        n = new Vector3( e.z , 0f , -e.x ).normalized; d = Vector3.Dot( A - mid , n ); if ( d < 0f ) { n = -n; d = -d; }
    }

    // ── The cutter
    static List<List<Vector3>> Block( float X = .5f , float Y = 1f )
    {
        Vector3[] p = new Vector3[8]; for ( int i = 0; i < 8; i++ ) p[i] = new Vector3( ( i & 1 ) == 0 ? -X : X , ( i & 2 ) == 0 ? -Y : Y , ( i & 4 ) == 0 ? 0f : 1f );
        var f = new List<List<Vector3>>(); foreach ( int[] q in new[] { new[] { 0,1,3,2 } , new[] { 4,5,7,6 } , new[] { 0,1,5,4 } , new[] { 2,3,7,6 } , new[] { 0,2,6,4 } , new[] { 1,3,7,5 } } ) f.Add( new List<Vector3> { p[q[0]] , p[q[1]] , p[q[2]] , p[q[3]] } );
        return f;
    }

    const float THIN = 1e-5f;
    static void Put( List<Vector3> l , Vector3 p ) { foreach ( Vector3 q in l ) if ( ( p - q ).sqrMagnitude < 1e-8f ) return; l.Add( p ); }
    // takes off everything above the plane , and closes the hole with a new side
    static void Cut( List<List<Vector3>> faces , Vector3 at , Vector3 up )
    {
        bool any = false; foreach ( List<Vector3> f in faces ) foreach ( Vector3 p in f ) any |= Vector3.Dot( p - at , up ) > THIN;
        if ( !any ) return;
        var hole = new List<Vector3>();
        for ( int k = faces.Count - 1; k >= 0; k-- ) {
            List<Vector3> f = faces[k] , left = new List<Vector3>();
            for ( int i = 0; i < f.Count; i++ ) {
                Vector3 a = f[i] , b = f[( i + 1 ) % f.Count]; float x = Vector3.Dot( a - at , up ) , y = Vector3.Dot( b - at , up );
                if ( x <= THIN ) { Put( left , a ); if ( x >= -THIN ) Put( hole , a ); }
                if ( x > THIN && y < -THIN || x < -THIN && y > THIN ) { Vector3 c = a + ( b - a ) * ( x / ( x - y ) ); Put( left , c ); Put( hole , c ); }
            }
            if ( left.Count < 3 ) faces.RemoveAt( k ); else faces[k] = left;
        }
        if ( hole.Count < 3 ) return;
        Vector3 mid = Vector3.zero; foreach ( Vector3 p in hole ) mid += p / hole.Count;
        Vector3 e = Vector3.Cross( up , Mathf.Abs( up.y ) < .9f ? Vector3.up : Vector3.right ).normalized , g = Vector3.Cross( up , e );
        hole.Sort( ( a , b ) => Mathf.Atan2( Vector3.Dot( a - mid , g ) , Vector3.Dot( a - mid , e ) ).CompareTo( Mathf.Atan2( Vector3.Dot( b - mid , g ) , Vector3.Dot( b - mid , e ) ) ) );
        faces.Add( hole );
    }

    // where: as in CrystalCuts , 1 all over for the lines across a side that aren't really there
    static void Fan( List<List<Vector3>> faces , List<Vector3> at , List<Vector3> where )
    {
        foreach ( List<Vector3> f in faces ) for ( int k = 1; k < f.Count - 1; k++ ) {
            bool hideB = k + 1 < f.Count - 1 , hideC = k > 1;
            at.Add( f[0] ); at.Add( f[k] ); at.Add( f[k + 1] );
            for ( int i = 0; i < 3; i++ ) where.Add( new Vector3( i == 0 ? 1f : 0f , hideB || i == 1 ? 1f : 0f , hideC || i == 2 ? 1f : 0f ) );
        }
    }
}
}
