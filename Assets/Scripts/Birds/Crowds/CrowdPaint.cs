using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Which painted channel a bird lives in. Birds 1 to 8 are the Birds tab of the Terrain Painter , Area 1 to 8 the Bird Areas
// tab: those can be switched on and off ( BirdManager ). The rest are the ones you've already painted.
public enum PaintedOn
{
    Birds1 , Birds2 , Birds3 , Birds4 , Birds5 , Birds6 , Birds7 , Birds8 ,
    Area1 , Area2 , Area3 , Area4 , Area5 , Area6 , Area7 , Area8 ,
    FoodButterflies = 16 , FoodSmallBirds , FoodBigBirds , FoodLizardsWater ,
    Biome1 = 32 , Biome2 , Biome3 , Biome4 , Biome5 , Biome6 , Biome7 , Biome8 ,
    Everywhere = 64
}

// Turns paint into flocks. Darker paint = more birds. The number you ask for is the whole island's ,
// so painting a bigger area spreads them out instead of adding more.
public static class CrowdPaint
{
    public const int N = 256;       // the paint is read at this many cells a side

    public class Homes
    {
        public List<Vector3> at    = new List<Vector3>();
        public float         area;  // square units painted
    }

    // Picks `flocks` places in the paint. Evenly , not in clumps: it walks the island square by square ( in an order
    // where neighbours stay neighbours ) and drops one flock each time it has passed enough paint.
    public static Homes Settle( float[] paint , int flocks , uint seed , Vector3 origin , Vector3 size )
    {
        var h = new Homes();
        double all = 0; int cells = 0;
        for ( int i = 0; i < paint.Length; i++ ) if ( paint[i] > .02f ) { all += paint[i]; cells++; }
        h.area = cells * ( size.x / N ) * ( size.z / N );
        if ( all <= 0 || flocks <= 0 ) return h;

        double each = all / flocks , next = each * CrowdMath.Luck( seed ) , passed = 0;
        uint   n = seed * 977u + 13u;
        for ( int m = 0; m < N * N; m++ ) {
            int   x = Even( m ) , z = Even( m >> 1 );
            float p = paint[z * N + x];
            if ( p <= .02f ) continue;
            passed += p;
            while ( passed > next && h.at.Count < flocks ) {
                next += each;
                float a = CrowdMath.Luck( n++ ) , b = CrowdMath.Luck( n++ );
                h.at.Add( new Vector3( origin.x + ( x + a ) / N * size.x , 0f , origin.z + ( z + b ) / N * size.z ) );
            }
        }
        return h;
    }

    // every other bit of m ( Morton order )
    static int Even( int m )
    {
        m &= 0x55555555;
        m = ( m | m >> 1 ) & 0x33333333;
        m = ( m | m >> 2 ) & 0x0f0f0f0f;
        m = ( m | m >> 4 ) & 0x00ff00ff;
        m = ( m | m >> 8 ) & 0x0000ffff;
        return m;
    }

    public static float At( float[] paint , float x , float z , Vector3 origin , Vector3 size )
    {
        int i = Mathf.FloorToInt( ( x - origin.x ) / size.x * N ) , j = Mathf.FloorToInt( ( z - origin.z ) / size.z * N );
        return i < 0 || j < 0 || i >= N || j >= N ? 0f : paint[j * N + i];
    }

    // How far you can go from here before you leave the paint , up to most.
    public static float Room( float[] paint , Vector3 from , float most , Vector3 origin , Vector3 size )
    {
        for ( int ring = 1; ring <= 4; ring++ ) {
            float r = most * ring / 4f;
            for ( int k = 0; k < 8; k++ ) {
                float a = k * .7853982f;
                if ( At( paint , from.x + Mathf.Sin( a ) * r , from.z + Mathf.Cos( a ) * r , origin , size ) < .02f ) return most * ( ring - .5f ) / 4f;
            }
        }
        return most;
    }

    // Everything one row asks for , as flocks.
    public static List<CrowdFlock> Flocks( float[] paint , BirdKind k , CrowdWays w , int howMany , uint seed , CrowdLand land , float water , Vector3 origin , Vector3 size , float[] food = null )
    {
        var list = new List<CrowdFlock>();
        int flocks = Mathf.CeilToInt( howMany / (float)w.together );
        Homes h = Settle( paint , flocks , seed , origin , size );
        if ( h.at.Count == 0 ) return list;
        float patch = Mathf.Max( 3f , Mathf.Sqrt( h.area / h.at.Count / Mathf.PI ) * 1.25f );
        bool  swims = ( k.restsOn & RestOn.Water ) != 0;
        int   left  = howMany;
        uint  n     = seed * 4099u + 77u;
        for ( int i = 0; i < h.at.Count; i++ ) {
            var f = new CrowdFlock { ways = w , mind = k };
            f.seed  = CrowdMath.Luck( n++ );
            f.born  = f.count = Mathf.Max( 1 , left / ( h.at.Count - i ) );
            left   -= f.born;
            f.home  = h.at[i];
            f.home.y = land.At( f.home.x , f.home.z );
            f.clock = CrowdMath.Luck( n++ ) * 100f;
            f.patch = Room( paint , f.home , patch , origin , size );
            if ( w.shape != CrowdShape.Loose ) {
                // a few places it comes down: painted , flat enough , and dry unless it swims
                var rests = new List<Vector3>();
                for ( int t = 0; t < 60 && rests.Count < 8; t++ ) {
                    float a = CrowdMath.Luck( n++ ) * 6.2831853f , r = Mathf.Sqrt( CrowdMath.Luck( n++ ) ) * w.roams * 1.5f;
                    Vector3 p = new Vector3( f.home.x + Mathf.Sin( a ) * r , 0f , f.home.z + Mathf.Cos( a ) * r );
                    if ( At( paint , p.x , p.z , origin , size ) < .02f ) continue;
                    if ( food != null && t < 40 && At( food , p.x , p.z , origin , size ) < .1f ) continue;      // where there's something to eat , if they can
                    p.y = land.At( p.x , p.z );
                    if ( !swims && p.y < water + .5f ) continue;
                    if ( Mathf.Abs( land.At( p.x + 6f , p.z ) - land.At( p.x - 6f , p.z ) ) + Mathf.Abs( land.At( p.x , p.z + 6f ) - land.At( p.x , p.z - 6f ) ) > 9f ) continue;
                    rests.Add( p );
                }
                f.rests = rests.ToArray();
            }
            f.Roughly();
            list.Add( f );
        }
        return list;
    }
}
}
