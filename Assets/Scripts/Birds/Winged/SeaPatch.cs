using UnityEngine;

namespace LivingBirds
{
// The sea's surface near you, as a small moving map of heights that any number of creatures can read for free.
//
// Crest works its waves out on the graphics card and sends heights back a few frames late, and every separate
// asker costs it bookkeeping. So there is one asker. It asks for one grid of points at once, and this fills in
// the rest: heights between the points, and how far the wave has moved on since the answer left.
//
// Each point keeps its own patch of sea. When you move, only the row that fell off the back edge jumps to the
// front; nothing else in the map changes, so a late answer is never put down in the wrong place.

public class SeaPatch
{
    public float level;          // where the sea would be with no waves
    public int   n;              // points along each side
    public float cell;           // units between them
    public float late;           // how old the answers are, seconds
    public float[] high;         // height above level
    public float[] rise;         // how fast it's going up, units per second
    public float midX;
    public float midZ;
    int baseI;
    int baseK;

    public SeaPatch( int points , float spacing )
    {
        n    = points;
        cell = spacing;
        high = new float[n * n];
        rise = new float[n * n];
    }

    static int Wrap( int a , int n ) => ( ( a % n ) + n ) % n;

    public void MoveTo( float x , float z )
    {
        baseI = Mathf.FloorToInt( x / cell ) - ( n >> 1 );
        baseK = Mathf.FloorToInt( z / cell ) - ( n >> 1 );
        midX  = x;
        midZ  = z;
    }

    // Where point number a is in the world right now.
    public float XOf( int a )
    {
        int i = a % n;
        return ( baseI + Wrap( i - baseI , n ) ) * cell;
    }
    public float ZOf( int a )
    {
        int k = (int)( (float)a / n );
        return ( baseK + Wrap( k - baseK , n ) ) * cell;
    }

    float Sample( float[] of , float x , float z )
    {
        float u = x / cell;
        float v = z / cell;
        int   i = Mathf.FloorToInt( u );
        int   k = Mathf.FloorToInt( v );
        if ( i < baseI || k < baseK || i >= baseI + n - 1 || k >= baseK + n - 1 ) return 0f;
        float a = u - i;
        float b = v - k;
        int   i0 = Wrap( i , n );
        int   i1 = Wrap( i + 1 , n );
        int   k0 = Wrap( k , n ) * n;
        int   k1 = Wrap( k + 1 , n ) * n;
        float h  = ( of[k0 + i0] * ( 1f - a ) + of[k0 + i1] * a ) * ( 1f - b ) + ( of[k1 + i0] * ( 1f - a ) + of[k1 + i1] * a ) * b;
        return h;
    }

    // 1 well inside the map, 0 off it, so nobody hits a step where it ends.
    public float Cover( float x , float z )
    {
        float u = x / cell;
        float v = z / cell;
        return Mathf.Clamp01( Mathf.Min( Mathf.Min( u - baseI , baseI + n - 1 - u ) , Mathf.Min( v - baseK , baseK + n - 1 - v ) ) / 4f );
    }

    public float Raw( float x , float z )    => Sample( high , x , z ) + Sample( rise , x , z ) * late;
    public float Rise( float x , float z )   => Sample( rise , x , z );
    public float Height( float x , float z )
    {
        float k = Cover( x , z );
        return k <= 0f ? level : level + Raw( x , z ) * k;
    }

    public Vector3 Normal( float x , float z )
    {
        float   h = cell * .5f;
        Vector3 g = new Vector3( Height( x - h , z ) - Height( x + h , z ) , 2f * h , Height( x , z - h ) - Height( x , z + h ) );
        return g / g.magnitude;
    }
}
}
