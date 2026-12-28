using System.Runtime.InteropServices;
using UnityEngine;

namespace LivingBirds
{
// Where a bird in a far flock is, worked out from the time. Nothing is remembered from frame to frame, so the
// GPU and the CPU can both ask "where is bird 41 right now" and get the same answer. That's what lets a far bird
// ( GPU ) turn into a near one ( CPU ) without ever reading anything back.
//
// CrowdMath.cginc is this file again in HLSL. Change one, change the other.

public enum CrowdShape
{
    Cloud , // a murmuration , pouring along
    V ,     // geese
    Line ,  // one behind the other
    Loose   // everybody goes their own way over the same patch
}

// One flock , this moment. The CPU works this out for each flock ( a few thousand of them ) and that's all the GPU gets.
[StructLayout( LayoutKind.Sequential )]
public struct CrowdFrame
{
    public Vector3 tail;   public float seed;      // the flock is strung along a bend from tail to head
    public Vector3 tailGo; public float length;
    public Vector3 head;   public float shape;     // CrowdShape
    public Vector3 headGo; public float time;      // the flock's own clock , seconds
    public Vector3 rest;   public float restRadius;// where it lands , or for Loose the patch it lives over
    public float   down;   public float downGo;    // 0 = everybody's up , 1 = everybody's down. downGo = change per second
    public float   gap;    public float speed;     // units between birds , units per second
    public float   size;   public float flaps;     // wingspan , beats per second
    public float   glide;  public float clear;     // share of the time it glides , how far it keeps off the ground
    public float   reach;  public float cycle;     // Loose: how far a bird strays , seconds between rests
    public float   turn;   public float show;      // how hard the flock is turning , 0 = hidden .. 1 = full size

    public const int STRIDE = 128;
}

// One bird , this moment. What the shaders draw.
[StructLayout( LayoutKind.Sequential )]
public struct CrowdBird
{
    public Vector3 pos;    public float size;
    public Vector3 facing; public float phase;
    public float   amp;    public float sit;       // how hard it's flapping , 1 = standing with its wings shut
    public float   bank;   public float seed;

    public const int STRIDE = 48;
}

// Heights of the land , the same numbers on both sides. The sea counts as land here: birds rest on it.
public class CrowdLand
{
    public float[] height;
    public int     n;
    public Vector3 origin;      // y isn't used , heights are world heights
    public float   cellX , cellZ;

    public float At( float x , float z )
    {
        float u = Mathf.Clamp( ( x - origin.x ) / cellX , 0f , n - 1.001f );
        float v = Mathf.Clamp( ( z - origin.z ) / cellZ , 0f , n - 1.001f );
        int   i = (int)u , j = (int)v;
        float a = u - i , b = v - j;
        int   k = j * n + i;
        return ( height[k] * ( 1f - a ) + height[k + 1] * a ) * ( 1f - b ) + ( height[k + n] * ( 1f - a ) + height[k + n + 1] * a ) * b;
    }
}

public static class CrowdMath
{
    // 0..1 , the same on every machine
    public static float Luck( uint n )
    {
        unchecked {
            uint s = n * 747796405u + 2891336453u;
            s = ( ( s >> (int)( ( s >> 28 ) + 4u ) ) ^ s ) * 277803737u;
            s = ( s >> 22 ) ^ s;
            return ( s >> 8 ) / 16777216f;
        }
    }

    public static float Smooth( float x ) { x = Mathf.Clamp01( x ); return x * x * ( 3f - 2f * x ); }

    // never lower than b , without a corner in it
    static float Above( float a , float b , float soft )
    {
        float d = a - b;
        if ( d >= soft )  return a;
        if ( d <= -soft ) return b;
        return b + ( d + soft ) * ( d + soft ) / ( 4f * soft );
    }

    static Vector3 Bend( in CrowdFrame f , float u )
    {
        float u2 = u * u , u3 = u2 * u;
        return f.tail * ( 2f * u3 - 3f * u2 + 1f ) + f.tailGo * ( u3 - 2f * u2 + u ) + f.head * ( 3f * u2 - 2f * u3 ) + f.headGo * ( u3 - u2 );
    }

    static Vector3 BendGo( in CrowdFrame f , float u )
    {
        float u2 = u * u;
        return f.tail * ( 6f * u2 - 6f * u ) + f.tailGo * ( 3f * u2 - 4f * u + 1f ) + f.head * ( 6f * u - 6f * u2 ) + f.headGo * ( 3f * u2 - 2f * u );
    }

    // How far to the right of the middle , how far above it , and how far back from the head.
    static Vector3 Slot( in CrowdFrame f , int i , float a , float b , float c , float t )
    {
        if ( f.shape < .5f ) {                          // Cloud
            float z = c * 2f - 1f;                      // -1 at the tail , 1 at the head
            float r = Mathf.Sqrt( Mathf.Max( 0f , 1f - z * z ) ) * Mathf.Pow( a , .4f );
            float w = f.gap * ( .62f + .38f * Mathf.Sin( t * .61f + z * 2.6f + f.seed * 40f ) );   // pinches and swells run down it
            float q = b * 6.2831853f + t * ( .16f + .22f * a ) + z * 1.7f * Mathf.Sin( t * .23f + f.seed * 9f );
            float x = Mathf.Cos( q ) * r * w;
            float y = Mathf.Sin( q ) * r * w * .55f + Mathf.Sin( t * .47f + z * 2.1f ) * f.gap * .28f;
            return new Vector3( x , y , ( 1f - c ) * f.length );
        }
        float row = Mathf.Floor( ( i + 1f ) * .5f );
        float lr  = ( i & 1 ) == 0 ? 1f : -1f;
        float sway = Mathf.Sin( t * ( .5f + .3f * a ) + b * 6.28f );
        if ( f.shape < 1.5f )                           // V: half on each arm , each off the wingtip in front
            return new Vector3( lr * row * f.gap + ( sway * .16f + ( a - .5f ) * .22f ) * f.gap , ( Mathf.Sin( t * .7f + b * 9f ) * .12f + row * .03f ) * f.gap ,
                                row * f.gap * .78f + ( c - .5f ) * .3f * f.gap );
        return new Vector3( ( sway * .3f + Mathf.Sin( t * .4f - i * .35f ) * .5f ) * f.gap , Mathf.Sin( t * .6f - i * .3f ) * .25f * f.gap , i * f.gap );
    }

    static Vector3 Flying( in CrowdFrame f , int i , float a , float b , float c , float t , CrowdLand land )
    {
        Vector3 s = Slot( f , i , a , b , c , t );
        float   u = 1f - s.z / Mathf.Max( .01f , f.length );
        Vector3 p = Bend( f , u ) , g = BendGo( f , u );
        float   m = Mathf.Sqrt( g.x * g.x + g.z * g.z ) + 1e-5f;
        p.x += g.z / m * s.x;
        p.z -= g.x / m * s.x;
        p.y  = Above( p.y + s.y , land.At( p.x , p.z ) + f.clear , f.clear );
        return p;
    }

    // Loose: round and about its own spot , and back down to it every so often.
    static Vector3 Roaming( in CrowdFrame f , float a , float b , float c , Vector3 spot , float t , out float down , CrowdLand land )
    {
        float k = t / f.cycle + a * 7f;
        k -= Mathf.Floor( k );
        float on = f.down;                              // share of its time spent sitting
        float ease = Mathf.Min( .12f , 6f / f.cycle );
        down = on <= 0f ? 0f : Smooth( k / ease ) * ( 1f - Smooth( ( k - on ) / ease ) );
        if ( on >= 1f ) down = 1f;
        float w = f.speed / Mathf.Max( .5f , f.reach ) * ( .55f + .3f * b ) , q = c * 6.2831853f;
        float r = f.reach * ( 1f - down );
        Vector3 p = spot;
        p.x += r * ( .62f * Mathf.Sin( w * t + q ) + .38f * Mathf.Sin( w * 1.73f * t + q * 2.3f ) );
        p.z += r * ( .62f * Mathf.Cos( w * .91f * t + q * 1.4f ) + .38f * Mathf.Sin( w * 1.57f * t + q * 3.1f ) );
        float up = f.clear * ( .5f + b + .35f * Mathf.Sin( w * 1.3f * t + q * 1.9f ) );
        p.y = land.At( p.x , p.z ) + up * ( 1f - down );
        return p;
    }

    // Bird i of this flock , right now.
    public static CrowdBird Bird( in CrowdFrame f , int i , CrowdLand land , out Vector3 vel )
    {
        uint  h = unchecked( (uint)( f.seed * 16777216f ) * 7919u + (uint)i * 4u );
        float a = Luck( h ) , b = Luck( h + 1u ) , c = Luck( h + 2u ) , d = Luck( h + 3u );

        // its own spot on the ground
        float   q = d * 6.2831853f , r = Mathf.Sqrt( b ) * f.restRadius;
        Vector3 spot = new Vector3( f.rest.x + Mathf.Sin( q ) * r , 0f , f.rest.z + Mathf.Cos( q ) * r );
        spot.y = land.At( spot.x , spot.z );

        CrowdBird o = new CrowdBird();
        Vector3 pos;
        float   down;
        const float D = .08f;
        if ( f.shape > 2.5f ) {
            float   was;
            Vector3 old = Roaming( f , a , b , c , spot , f.time - D , out was , land );
            pos = Roaming( f , a , b , c , spot , f.time , out down , land );
            vel = ( pos - old ) / D;
        } else {
            Vector3 old = Flying( f , i , a , b , c , f.time - D , land );
            pos = Flying( f , i , a , b , c , f.time , land );
            float   u  = 1f - Slot( f , i , a , b , c , f.time ).z / Mathf.Max( .01f , f.length );
            Vector3 go = BendGo( f , u );
            vel = go * ( f.speed / Mathf.Max( .01f , go.magnitude ) ) + ( pos - old ) / D;
            // they go down a few at a time , and get up the same way
            float x = f.down * 1.6f - .6f * a;
            down = Smooth( x );
            float go01 = x > 0f && x < 1f ? 6f * x * ( 1f - x ) * 1.6f * f.downGo : 0f;
            vel = vel * ( 1f - down ) + ( spot - pos ) * go01;
            pos = pos + ( spot - pos ) * down;
            pos.y = Mathf.Max( pos.y , land.At( pos.x , pos.z ) );
        }

        float v = vel.magnitude;
        // on the ground it keeps looking the way it came in , more or less
        float   fq    = ( d + c ) * 6.2831853f;
        Vector3 stand = new Vector3( Mathf.Sin( fq ) , 0f , Mathf.Cos( fq ) );
        float   still = Smooth( ( down - .9f ) * 10f );
        o.facing = v > .01f ? vel / v * ( 1f - still ) + stand * still : stand;
        float fm = o.facing.magnitude;
        o.facing = fm > .01f ? o.facing / fm : stand;

        o.pos  = pos;
        o.size = f.size * ( .92f + .16f * c ) * f.show;
        o.sit  = still;
        float beat = f.flaps * ( .9f + .2f * b );
        o.phase = f.time * beat + a;
        o.phase -= Mathf.Floor( o.phase );
        // a few flaps , then a glide
        float gl = f.time * ( .16f + .08f * c ) + d;
        gl -= Mathf.Floor( gl );
        float gliding = f.glide <= 0f ? 0f : Smooth( ( gl - ( 1f - f.glide ) ) * 12f ) * ( 1f - Smooth( ( gl - .96f ) * 25f ) );
        o.amp  = ( 1f - gliding ) * ( 1f - still );
        o.bank = Mathf.Clamp( f.turn + ( f.shape < .5f ? Mathf.Sin( f.time * .9f + c * 3f ) * .35f : 0f ) , -1f , 1f ) * ( 1f - down );
        o.seed = a;
        return o;
    }
}
}
