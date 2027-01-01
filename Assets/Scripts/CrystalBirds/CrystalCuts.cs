using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// The thirteen ways a stone can be cut. Each is an outline , seen from above , and a ridge or a flat top that its sides run up to , the same above as below.
// Along: 0 at the root , 1 at the tip. Across: half a unit to either side. How long , wide and thick it is comes with each stone.
public static class CrystalCuts
{
    class Shape { public Vector2[] rim , top; public bool flat; }
    static readonly Shape[] ALL = {
        Ridge( .16f , .80f , 0 , .07f , .64f , .40f , .97f , .5f , 1 , -.36f , .60f , -.44f , 0 , -.07f ) ,        // blunt
        Ridge( .14f , .74f , 0 , .08f , .70f , .5f , 1 , .16f , .94f , -.34f , .55f , -.42f , 0 , -.08f ) ,        // slim
        Ridge( .2f , .70f , 0 , .06f , .60f , .5f , 1 , .18f , .92f , -.38f , .5f , -.44f , 0 , -.06f ) ,          // kite
        Ridge( .40f , .40f , 0 , 0 , .40f , .5f , 1 , 0 , .40f , -.5f ) ,                                          // diamond
        Ridge( .30f , .30f , 0 , 0 , .30f , .5f , 1 , 0 , .30f , -.5f ) ,                                          // long
        Ridge( .22f , .78f , Round( 12 , 0f , true ) ) ,                                                           // petal
        Table( .44f , .45f , 0 , .16f , .07f , .5f , .80f , .5f , 1 , 0 , .80f , -.5f , .07f , -.5f , 0 , -.16f ) , // point
        Ridge( .5f , .62f , 0 , .10f , 1 , .5f , .80f , -.5f , 0 , -.10f ) ,                                       // triangle
        Ridge( .3f , .7f , 0 , .36f , 1 , .5f , 1 , -.5f , 0 , -.36f ) ,                                           // wedge
        Ridge( .74f , .74f , 0 , 0 , .42f , .27f , .62f , .44f , .80f , .5f , .95f , .30f , 1 , 0 , .95f , -.30f , .80f , -.5f , .62f , -.44f , .42f , -.27f ) ,        // drop
        Table( .5f , .45f , 0 , .5f , .86f , .5f , 1 , -.5f , 0 , -.5f ) ,                                         // bar
        Table( .55f , .5f , Round( 8 , .39f , false ) ) ,                                                          // gem
        Ridge( .34f , .34f , 0 , .5f , 1 , 0 , 0 , -.5f ) };                                                       // head

    public static Vector2[] Rim( Cutting cut ) { return ALL[(int)cut].rim; }

    static float[] Round( int n , float turned , bool petal )
    {
        var l = new float[n * 2];
        for ( int i = 0; i < n; i++ ) { double a = i * System.Math.PI * 2 / n + turned , s = System.Math.Sin( a ); l[i * 2] = (float)( .5 - .5 * System.Math.Cos( a ) ); l[i * 2 + 1] = (float)( .5 * s * ( petal ? System.Math.Pow( System.Math.Abs( s ) , .35 ) : 1 ) ); }
        return l;
    }
    static Shape Ridge( float from , float to , params float[] rim ) { Shape s = Rim( rim ); for ( int i = 0; i < s.rim.Length; i++ ) s.top[i] = new Vector2( Mathf.Max( from , Mathf.Min( to , s.rim[i].x ) ) , 0f ); return s; }
    static Shape Table( float small , float middle , params float[] rim ) { Shape s = Rim( rim ); s.flat = true; for ( int i = 0; i < s.rim.Length; i++ ) s.top[i] = new Vector2( middle + ( s.rim[i].x - middle ) * small , s.rim[i].y * small ); return s; }
    static Shape Rim( float[] rim ) { Shape s = new Shape { rim = new Vector2[rim.Length / 2] , top = new Vector2[rim.Length / 2] }; for ( int i = 0; i < s.rim.Length; i++ ) s.rim[i] = new Vector2( rim[i * 2] , rim[i * 2 + 1] ); return s; }

    // x across , y up , z along: one unit wide , one up and one down , one long. where: which place in its side a corner is , 1 all over for an edge that isn't there , because two of these make one side
    public static void Sides( Cutting cut , List<Vector3> at , List<Vector3> where )
    {
        Shape s = ALL[(int)cut]; int n = s.rim.Length;
        for ( int up = 1; up >= -1; up -= 2 ) {
            System.Func<Vector2 , bool , Vector3> P = ( p , top ) => new Vector3( p.y , top ? up : 0f , p.x );
            for ( int i = 0; i < n; i++ ) {
                int j = ( i + 1 ) % n; Vector3 a = P( s.rim[i] , false ) , b = P( s.rim[j] , false ) , c = P( s.top[j] , true ) , d = P( s.top[i] , true );
                bool four = ( c - d ).sqrMagnitude > 1e-6f;
                Side( at , where , a , b , c , false , four , false );
                if ( four ) Side( at , where , a , c , d , false , false , true );
            }
            if ( s.flat ) for ( int k = 1; k < n - 1; k++ ) Side( at , where , P( s.top[0] , true ) , P( s.top[k] , true ) , P( s.top[k + 1] , true ) , false , k + 1 < n - 1 , k > 1 );
        }
    }
    static void Side( List<Vector3> at , List<Vector3> where , Vector3 a , Vector3 b , Vector3 c , bool hideA , bool hideB , bool hideC )
    {
        at.Add( a ); at.Add( b ); at.Add( c );
        for ( int i = 0; i < 3; i++ ) where.Add( new Vector3( hideA || i == 0 ? 1f : 0f , hideB || i == 1 ? 1f : 0f , hideC || i == 2 ? 1f : 0f ) );
    }
    public static Mesh Make( Cutting cut )
    {
        var v = new List<Vector3>(); var w = new List<Vector3>(); Sides( cut , v , w );
        var real = new List<Vector2>(); var t = new int[v.Count]; for ( int i = 0; i < t.Length; i++ ) { t[i] = i; real.Add( Vector2.one ); }
        Mesh m = new Mesh { name = "Crystal , " + cut , hideFlags = HideFlags.DontSave };
        m.SetVertices( v ); m.SetUVs( 0 , w ); m.SetUVs( 1 , real ); m.SetTriangles( t , 0 ); m.bounds = new Bounds( new Vector3( 0f , 0f , .5f ) , new Vector3( 1f , 2f , 1f ) );
        return m;
    }
}
}
