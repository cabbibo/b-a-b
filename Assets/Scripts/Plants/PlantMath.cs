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
    public float   lift;        // how far up out of the ground , for every 1 of its size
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
    // Size randomness: 0 = all alike , 1 = from half as big to twice , 2 = from a quarter to four times. luck: 0 to 1
    public static float Vary( float random , float luck ) => Mathf.Pow( 2f , random * ( luck * 2f - 1f ) );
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

    // The plants' paint can go over 1 ( thicker ) : ONE is 1
    public const float ONE = 4096f;
    public static float Paint( ushort[] map , int n , int channel , float u , float v )
    {
        if ( map == null ) return 0f;
        float x = Mathf.Clamp( u * n - .5f , 0f , n - 1.001f ) , y = Mathf.Clamp( v * n - .5f , 0f , n - 1.001f );
        int   i = (int)x , j = (int)y , k = ( j * n + i ) * 4 + channel;
        float a = x - i , b = y - j;
        return ( ( map[k] * ( 1f - a ) + map[k + 4] * a ) * ( 1f - b ) + ( map[k + n * 4] * ( 1f - a ) + map[k + n * 4 + 4] * a ) * b ) / ONE;
    }

    // The middle of the clump that a place belongs to. Every kind has its own , so each gathers with its own kind.
    static void Clump( uint seed , float size , float x , float z , out float cx , out float cz )
    {
        int i = Mathf.FloorToInt( x / size ) , j = Mathf.FloorToInt( z / size ); float best = 1e9f; cx = x; cz = z;
        for ( int b = j - 1; b <= j + 1; b++ ) for ( int a = i - 1; a <= i + 1; a++ ) {
            uint  s = Mix( seed ^ (uint)( a * 83492791 ) ^ (uint)( b * 15485863 ) ) + 5u;
            if ( Luck( s + 2u ) < .35f ) continue;      // some are missing , so they're not all as big or as far apart
            float px = ( a + .1f + .8f * Luck( s ) ) * size , pz = ( b + .1f + .8f * Luck( s + 1u ) ) * size , d = ( px - x ) * ( px - x ) + ( pz - z ) * ( pz - z );
            if ( d < best ) { best = d; cx = px; cz = pz; }
        }
    }

    // Adds the plants of one square , up to this share of them ( 1 = all ). thick = the most paint in the square , when it's over 1.
    // room: who else stands there , this one being the kind'th of them
    public static void Grow( PlantSO p , float amount , uint seed , ushort[] map , int n , int channel , PlantGround g , float sea , int tx , int tz , float share , List<PlantOne> into , float thick , in Growing w , PlantRoom room = null , int kind = 0 )
    {
        uint  s    = Mix( seed ^ (uint)( tx * 73856093 ) ^ (uint)( tz * 19349663 ) );
        float many = p.perHundred * amount * thick * ( TILE * TILE / 10000f );
        int   all  = Mathf.FloorToInt( many + Luck( s ) );
        if ( all <= 0 ) return;
        float x0 = tx * TILE , z0 = tz * TILE , ox = Luck( s + 1u ) , oz = Luck( s + 2u ) , or = Luck( s + 3u );
        float shake = .75f / Mathf.Sqrt( all ) , far = 1f / Mathf.Max( 4f , w.noiseSize );
        float dx = ( seed & 1023u ) * .37f , dz = ( seed >> 10 & 1023u ) * .37f , flat = Mathf.Cos( w.steepest * Mathf.Deg2Rad ) - 1e-5f , size = Mathf.Clamp( w.clumpSize , 1f , 25f );
        int   first = Mathf.Min( all , Mathf.CeilToInt( share * all - or ) );
        for ( int i = 0; i < first; i++ ) {
            uint  q = s + 16u + (uint)i * 8u;
            // every new one lands in the biggest gap left by the ones before it , then gets shaken so you never see the pattern
            float x = x0 + TILE * Frac( ox + (float)( i * .7548777 % 1.0 ) + ( Luck( q ) - .5f ) * shake );
            float z = z0 + TILE * Frac( oz + (float)( i * .5698403 % 1.0 ) + ( Luck( q + 1u ) - .5f ) * shake );
            if ( w.selfClumpiness > 0f ) {
                // pulled in , each by a different amount. It can end up in the next square
                Clump( seed , size , x , z , out float cx , out float cz );
                float pull = w.selfClumpiness * ( .55f + .3f * Luck( q + 6u ) );
                x += ( cx - x ) * pull; z += ( cz - z ) * pull;
            }
            if ( x < 0f || z < 0f || x >= g.size.x || z >= g.size.z ) continue;
            float paint = Paint( map , n , channel , x / g.size.x , z / g.size.z );
            if ( paint < .01f ) continue;
            if ( w.noiseDensity > 0f ) {
                float a = Mathf.PerlinNoise( x * far + dx + 7.3f , z * far + dz + 3.1f ) * .7f + Mathf.PerlinNoise( x * far * 2.7f + dz + 1.7f , z * far * 2.7f + dx + 9.2f ) * .3f;
                paint *= 1f - w.noiseDensity * ( 1f - Mathf.SmoothStep( 0f , 1f , ( a - .4f ) / .2f ) );
            }
            float luck = Luck( q + 2u ) * thick;  // thick times as many tries , each as likely as paint / thick
            if ( luck >= paint ) continue;
            if ( room != null && !room.Free( kind , x , z ) ) continue;

            float wx = g.origin.x + x , wz = g.origin.z + z , y = g.Height( wx , wz );
            if ( y < sea + p.aboveSea || g.Hole( wx , wz ) ) continue;
            Vector3 up = g.Normal( wx , wz );
            if ( up.y < flat ) continue;
            if ( w.wantsFlat > 0f ) {
                paint *= Mathf.Pow( Mathf.Clamp01( 1f - Mathf.Acos( Mathf.Min( up.y , 1f ) ) * Mathf.Rad2Deg / Mathf.Max( w.steepest , 1f ) ) , w.wantsFlat * 4f );
                if ( luck >= paint ) continue;
            }
            up = Vector3.Lerp( Vector3.up , up , w.matchNormal ).normalized;
            if ( w.upNoise > 0f ) {
                float way = Luck( q + 7u ) * Mathf.PI * 2f , tip = Mathf.Tan( w.upNoise * Mathf.PI * .25f * Mathf.Sqrt( Luck( q ^ 0x5bd1e995u ) ) );
                up = ( up + new Vector3( Mathf.Cos( way ) , 0f , Mathf.Sin( way ) ) * tip ).normalized;
            }
            into.Add( new PlantOne {
                pos  = new Vector3( wx , y , wz ) ,
                up   = up ,
                yaw  = Luck( q + 3u ) * 360f ,
                // smaller at the edges of the paint and of a drift , so a field has a shape instead of a border
                size = Mathf.Lerp( p.size.x , p.size.y , ( Luck( q + 4u ) + Luck( q + 5u ) ) * .5f ) * Mathf.Lerp( .5f , 1f , ( paint - luck ) * 3f )
                     * ( w.sizeNoise > 0f ? Vary( w.sizeNoise , Luck( q ^ 0x2545f491u ) ) : 1f ) ,
                lift = w.verticalOffset / Mathf.Max( .0001f , ( p.size.x + p.size.y ) * .5f ) ,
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
        m.m10 = r.y * o.size; m.m11 = o.up.y * o.size; m.m12 = f.y * o.size; m.m13 = o.pos.y + o.lift * o.size;
        m.m20 = r.z * o.size; m.m21 = o.up.z * o.size; m.m22 = f.z * o.size; m.m23 = o.pos.z;
        return m;
    }

    // a point on the plant , like its blossom
    public static Vector3 On( in PlantOne o , Vector3 local ) => Place( o ).MultiplyPoint3x4( local );
}
}
