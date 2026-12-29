using System.Collections.Generic;
using UnityEngine;

namespace Plants
{
// one plant , where it stands
public struct PlantOne
{
    public Vector3 pos , up;
    public float   yaw , size;
    public float   rank;        // 0 to 1. The low ones are the last to go with distance
}

// What the plants stand on. ( A class of its own so the same code can be tested outside Unity. )
public abstract class PlantGround
{
    public Vector3 origin , size;
    public abstract float   Height( float x , float z );
    public abstract Vector3 Normal( float x , float z );
    public virtual  bool    Hole( float x , float z ) => false;
}

// Turns paint into plants. Nothing is stored: the same square of the same paint always grows the same plants , so they can be
// thrown away behind you and made again. They come out in an order where the first few are already spread evenly over the
// square , so "a quarter of them" is a thinner field , not a quarter of the ground.
public static class PlantMath
{
    public const float TILE = 32f;      // the smallest square , in units

    public static uint Mix( uint n ) { n ^= n >> 16; n *= 0x7feb352du; n ^= n >> 15; n *= 0x846ca68bu; n ^= n >> 16; return n; }
    public static float Luck( uint n ) => ( Mix( n ) >> 8 ) / 16777216f;
    public static uint Name( string s ) { uint h = 2166136261u; foreach ( char c in s ) h = ( h ^ c ) * 16777619u; return h; }
    static float Frac( float v ) => v - Mathf.Floor( v );

    // One channel of one map , smooth between its texels. The painter's texel i is at ( i + .5 ) / n
    public static float Paint( byte[] map , int n , int channel , float u , float v )
    {
        if ( map == null ) return 0f;
        float x = Mathf.Clamp( u * n - .5f , 0f , n - 1.001f ) , y = Mathf.Clamp( v * n - .5f , 0f , n - 1.001f );
        int   i = (int)x , j = (int)y , k = ( j * n + i ) * 4 + channel;
        float a = x - i , b = y - j;
        return ( ( map[k] * ( 1f - a ) + map[k + 4] * a ) * ( 1f - b ) + ( map[k + n * 4] * ( 1f - a ) + map[k + n * 4 + 4] * a ) * b ) / 255f;
    }

    // Adds the plants of one square , up to this share of them ( 1 = all ).
    public static void Grow( PlantSO p , float amount , uint seed , byte[] map , int n , int channel , PlantGround g , float sea , int tx , int tz , float share , List<PlantOne> into )
    {
        uint  s    = Mix( seed ^ (uint)( tx * 73856093 ) ^ (uint)( tz * 19349663 ) );
        float many = p.perHundred * amount * ( TILE * TILE / 10000f );
        int   all  = Mathf.FloorToInt( many + Luck( s ) );
        if ( all <= 0 ) return;
        float x0 = tx * TILE , z0 = tz * TILE , ox = Luck( s + 1u ) , oz = Luck( s + 2u ) , or = Luck( s + 3u );
        float shake = .75f / Mathf.Sqrt( all ) , far = 1f / Mathf.Max( 4f , p.driftSize );
        float dx = ( seed & 1023u ) * .37f , dz = ( seed >> 10 & 1023u ) * .37f , flat = Mathf.Cos( p.steepest * Mathf.Deg2Rad );
        int   first = Mathf.Min( all , Mathf.CeilToInt( share * all - or ) );
        for ( int i = 0; i < first; i++ ) {
            uint  q = s + 16u + (uint)i * 8u;
            // every new one lands in the biggest gap left by the ones before it , then gets shaken so you never see the pattern
            float x = x0 + TILE * Frac( ox + i * .7548777f + ( Luck( q ) - .5f ) * shake );
            float z = z0 + TILE * Frac( oz + i * .5698403f + ( Luck( q + 1u ) - .5f ) * shake );
            if ( x >= g.size.x || z >= g.size.z ) continue;
            float paint = Paint( map , n , channel , x / g.size.x , z / g.size.z );
            if ( paint < .01f ) continue;
            if ( p.drifts > 0f ) {
                float a = Mathf.PerlinNoise( x * far + dx + 7.3f , z * far + dz + 3.1f ) * .7f + Mathf.PerlinNoise( x * far * 2.7f + dz + 1.7f , z * far * 2.7f + dx + 9.2f ) * .3f;
                paint *= 1f - p.drifts * ( 1f - Mathf.SmoothStep( 0f , 1f , ( a - .4f ) / .2f ) );
            }
            float luck = Luck( q + 2u );
            if ( luck >= paint ) continue;

            float wx = g.origin.x + x , wz = g.origin.z + z , y = g.Height( wx , wz );
            if ( y < sea + p.aboveSea || g.Hole( wx , wz ) ) continue;
            Vector3 up = g.Normal( wx , wz );
            if ( up.y < flat ) continue;
            into.Add( new PlantOne {
                pos  = new Vector3( wx , y , wz ) ,
                up   = Vector3.Lerp( Vector3.up , up , p.lean ).normalized ,
                yaw  = Luck( q + 3u ) * 360f ,
                // smaller at the edges of the paint and of a drift , so a field has a shape instead of a border
                size = Mathf.Lerp( p.size.x , p.size.y , ( Luck( q + 4u ) + Luck( q + 5u ) ) * .5f ) * Mathf.Lerp( .5f , 1f , ( paint - luck ) * 3f ) ,
                rank = ( i + or ) / all ,
            } );
        }
    }

    public static Matrix4x4 Place( in PlantOne o )
    {
        // straight up , turned , then tipped over to its own up
        float   a = o.yaw * Mathf.Deg2Rad;
        Vector3 f = new Vector3( Mathf.Sin( a ) , 0f , Mathf.Cos( a ) );
        f = ( f - o.up * Vector3.Dot( f , o.up ) ).normalized;
        Vector3 r = Vector3.Cross( o.up , f );
        Matrix4x4 m = Matrix4x4.identity;
        m.m00 = r.x * o.size; m.m01 = o.up.x * o.size; m.m02 = f.x * o.size; m.m03 = o.pos.x;
        m.m10 = r.y * o.size; m.m11 = o.up.y * o.size; m.m12 = f.y * o.size; m.m13 = o.pos.y;
        m.m20 = r.z * o.size; m.m21 = o.up.z * o.size; m.m22 = f.z * o.size; m.m23 = o.pos.z;
        return m;
    }

    // a point on the plant , like its blossom
    public static Vector3 On( in PlantOne o , Vector3 local ) => Place( o ).MultiplyPoint3x4( local );
}
}
