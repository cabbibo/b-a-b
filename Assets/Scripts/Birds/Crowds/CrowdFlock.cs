using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// How one kind of bird flocks. Worked out from its LivingBird numbers , so there's nothing extra to fill in.
public struct CrowdWays
{
    public CrowdShape shape;
    public int   together;      // birds in a flock
    public float size , speed , flaps , glide;
    public float gap;           // between birds ( Cloud: half the width of the flock )
    public float high;          // how far above the land it cruises
    public float clear;         // it never comes closer to the land than this while it's flying
    public float roams;         // how far from home the flock goes ( Loose: how far each bird strays )
    public float up , rest;     // seconds in the air , seconds on the ground

    public static CrowdWays Of( BirdKind k , BirdSpeciesSO body , int together )
    {
        CrowdWays w = new CrowdWays();
        w.size  = k.wingspan;
        w.speed = k.speed;
        w.flaps = body != null ? body.flapsPerSecond : 3f;
        w.glide = body != null && body.glideSeconds.y > 0f ? .35f : 0f;
        if ( k.flight == FlightStyle.Soar ) w.glide = .8f;

        switch ( k.company ) {
            case Company.Murmuration: w.shape = CrowdShape.Cloud; w.together = 220; break;
            case Company.Line:        w.shape = CrowdShape.V;     w.together = 13;  break;
            default:                  w.shape = CrowdShape.Loose; w.together = k.company == Company.Crowd ? 24 : 32; break;
        }
        if ( together > 0 ) w.together = together;
        w.together = Mathf.Clamp( w.together , 1 , 512 );

        float tall = Mathf.Lerp( 7f , 30f , k.weight );
        switch ( k.flight ) {
            case FlightStyle.Flutter: tall = 1.6f; break;
            case FlightStyle.Hover:   tall = 4f;   break;
            case FlightStyle.Soar:    tall = 45f;  break;
            case FlightStyle.Hop:     tall = 0f;   break;
        }
        w.high  = tall;
        w.up    = Mathf.Clamp( k.tiredAfter , 25f , 160f );
        w.rest  = w.up * .42f;
        if ( w.shape == CrowdShape.Loose ) {
            w.clear = Mathf.Max( .02f , tall );
            w.roams = k.flight == FlightStyle.Hop ? .02f : 4f + k.speed * 2.2f;
            if ( k.flight == FlightStyle.Hop ) w.rest = 1e6f;
        } else {
            w.clear = Mathf.Max( 1.5f , w.size * 1.6f );
            w.roams = 50f + k.speed * 7f;
        }
        w.gap = w.shape == CrowdShape.Cloud ? w.size * .95f * Mathf.Pow( w.together , 1f / 3f ) : w.size * .95f;
        return w;
    }

    public float Length( int count )
    {
        switch ( shape ) {
            case CrowdShape.Cloud: return Mathf.Max( 1f , gap * 2.6f );
            case CrowdShape.V:     return Mathf.Max( 1f , Mathf.Floor( count * .5f ) * gap * .78f + gap );
            case CrowdShape.Line:  return Mathf.Max( 1f , count * gap );
            default:               return 1f;
        }
    }
}

// One flock. Its whole life is a formula of its clock: where it wanders , when it comes down , where it lands.
public class CrowdFlock
{
    public int        kind;         // which draw it belongs to
    public BirdKind   mind;         // nerve , breath , dodge ... for when you get close
    public CrowdWays  ways;
    public ICrowdPath path;         // a drawn curve , or null = wanders round home
    public Vector3    home;
    public Vector3[]  rests;        // places it likes to come down
    public float      patch;        // Loose: how big its patch is
    public float      seed;
    public float      start;        // where on the curve it begins , 0..1
    public int        count , born; // birds left , birds it had
    public float      clock;        // its own time. Waits a little while its birds are scattered
    public float      regrow;       // seconds until the next eaten one is replaced
    public bool       runs = true;  // from you
    public object     owner;        // the row or the route it came from

    // ── Coming and going , when a painted area is switched on or off. Also a formula of its clock.
    // Flocks fly in from out there and join their round. Birds that keep to themselves grow where they are.
    public float   arrivesAt = -1e9f , leavesAt = 1e9f;
    public Vector3 outThere;                    // which way they come from and go to , and how far
    const float TAKES = 11f;

    public bool Hidden  => clock < arrivesAt + ( ways.shape == CrowdShape.Loose ? 2f : TAKES ) || clock > leavesAt;     // not to be chased or eaten yet
    public bool Gone    => clock > leavesAt + TAKES;

    public void Arrive( Vector3 from , float wait )
    {
        outThere = from;
        if ( rests != null && rests.Length > 0 && ways.rest > 0f && ways.shape != CrowdShape.Loose ) {
            // begin in the air: just after the start of one of its rounds
            float whole = ways.up + ways.rest;
            clock = ( Mathf.Floor( seed * 13f ) + 1f - seed * 13f ) * whole + .5f;
        }
        arrivesAt = clock + wait;
    }

    public void Leave( Vector3 to ) { outThere = to; leavesAt = clock; }

    // how much of the bird you see , 0..1
    float Shown( float t )
    {
        float into = t - arrivesAt , off = t - leavesAt;
        if ( into > TAKES && off < 0f ) return 1f;
        return ways.shape == CrowdShape.Loose ? CrowdMath.Smooth( into / 2.5f ) * ( 1f - CrowdMath.Smooth( off / 2.5f ) )
                                              : CrowdMath.Smooth( into / 1.2f ) * ( 1f - CrowdMath.Smooth( ( off - TAKES + 1.5f ) / 1.4f ) );
    }

    // how far out it still is , or already
    float Out( float t )
    {
        float into = t - arrivesAt , off = t - leavesAt;
        if ( into > TAKES && off < 0f ) return 0f;
        float a = 1f - CrowdMath.Smooth( into / TAKES ) , b = CrowdMath.Smooth( off / TAKES );
        return Mathf.Max( a * a , b );
    }

    public CrowdFrame   frame;
    public Vector3      middle;     // rough middle and size , for distances and what's in view
    public float        radius;
    public Vector3      seenAt;     // the same , from the last time its frame was worked out
    public float        seenSize;
    public int          worked = int.MinValue / 2;
    public CrowdNear    near;       // set while its birds are on the CPU
    public CrowdLiving  living;     // set while its birds have minds of their own
    public float        away;       // how far you are from its closest bird , about

    public float Seed01( int n ) => CrowdMath.Luck( unchecked( (uint)( seed * 16777216f ) * 31u + (uint)n * 101u + 7u ) );

    // Without working anything out: could you see it , is it near?
    public void Roughly()
    {
        if ( path != null )                         { middle = path.Middle; radius = path.Radius + ways.gap * 3f; }
        else if ( ways.shape == CrowdShape.Loose )  { middle = home;        radius = patch + ways.roams + ways.high; }
        else                                        { middle = home;        radius = ways.roams * 1.9f + frame.length + ways.high * 2f; }
        float o = path == null ? Out( clock ) : 0f;
        if ( o > 0f && ways.shape != CrowdShape.Loose ) radius += outThere.magnitude * o;
    }

    // Its way round , as if it never came down. s = seconds spent flying so far.
    Vector3 Round( float s )
    {
        float r = ways.roams , w = ways.speed / ( r * 1.55f ) , q = seed * 6.2831853f;
        return new Vector3( home.x + r * ( 1.05f * Mathf.Sin( w * s + q ) + .52f * Mathf.Sin( w * 2.13f * s + q * 3f ) ) , w * 2.7f * s + q ,
                            home.z + r * ( 1.05f * Mathf.Cos( w * .87f * s + q * 2f ) + .46f * Mathf.Sin( w * 1.79f * s + q * 5f ) ) );
    }

    // Where the flock's front is at this moment , flying.
    Vector3 Wander( float t , CrowdLand land , CrowdRoof roof )
    {
        float   rests01 , low , flown , rung , turnAt;
        Vector3 at = Schedule( t , out rests01 , out low , out flown , out rung , out turnAt );
        Vector3 p  = Round( flown );
        p.y = roof.At( p.x , p.z ) + ways.high * ( 1f + .28f * Mathf.Sin( p.y ) );
        // coming down , down , and getting up again
        if ( low > 0f ) {
            float   ring = Mathf.Max( 9f , ways.Length( born ) * 1.5f ) , s = turnAt + rung * ways.speed / ring * .8f;
            Vector3 over = at + new Vector3( Mathf.Sin( s ) * ring , 0f , Mathf.Cos( s ) * ring );
            over.y = roof.At( over.x , over.z ) + Mathf.Lerp( ways.high * .6f , ways.clear * 1.2f + ways.gap * .5f , low );
            p = Vector3.Lerp( p , over , low );
        }
        float o = Out( t );
        if ( o > 0f ) {
            p += outThere * o;
            float over = roof.At( p.x , p.z ) + ways.high * .6f - p.y;          // over the hills on the way , down to its own height at the end
            if ( over > 0f ) p.y += over * CrowdMath.Smooth( o / .05f );
        }
        return p;
    }

    const float LANDS = 11f , LIFTS = 6f;
    int     roundNow = int.MinValue;
    Vector3 cameFrom , goesTo;
    float   wayOut , wayIn , wayNext;

    // the angle on a ring where you'd be going the way it's going on its round
    float Way( float s ) { Vector3 v = Round( s + .3f ) - Round( s - .3f ); return Mathf.Atan2( -v.z , v.x ); }

    // It flies round , comes down at the nearest good place , and carries on round from there.
    // rests01: 0 flying , 1 everybody's on the ground. low: how far the flock has been drawn in over the place it lands.
    Vector3 Schedule( float t , out float rests01 , out float low , out float flown , out float rung , out float turnAt )
    {
        rests01 = low = rung = turnAt = 0f; flown = t;
        if ( rests == null || rests.Length == 0 || ways.rest <= 0f ) return home;
        float air   = ways.up - LANDS , whole = ways.up + ways.rest;
        float comes = Mathf.Clamp( ways.roams * .2f , 10f , air * .45f );
        float k     = t / whole + seed * 13f;
        float n     = Mathf.Floor( k );
        float s     = ( k - n ) * whole;                // seconds into this round: first it flies , then it rests
        rests01 = Mathf.Clamp01( ( s - air ) / LANDS ) * ( 1f - Mathf.Clamp01( ( s - ( whole - LIFTS ) ) / LIFTS ) );      // each bird eases by itself
        // it leaves its way round as gently as it's drawn in to the ring over the landing place , and joins the ring
        // going the way it was going ( while they're all on the ground nobody sees the ring change )
        float over = air - comes;
        if ( (int)n != roundNow ) {
            roundNow = (int)n;
            cameFrom = Nearest( n * over ); goesTo = Nearest( ( n + 1f ) * over );
            wayOut = Way( n * over + .1f * comes ); wayIn = Way( ( n + 1f ) * over - .1f * comes ); wayNext = Way( ( n + 1f ) * over + .1f * comes );
        }
        if ( s < comes ) {
            float x = s / comes , into = ( x * x * x - .5f * x * x * x * x ) * comes;
            low = 1f - CrowdMath.Smooth( x ); flown = into; rung = s - into - .4f * comes; turnAt = wayOut;
        } else {
            float x = Mathf.Clamp01( ( s - over ) / comes ) , into = ( x * x * x - .5f * x * x * x * x ) * comes;
            low   = CrowdMath.Smooth( x );
            flown = s - .5f * comes - into - Mathf.Max( 0f , s - air );
            if ( s < air + LANDS + ( ways.rest - LIFTS ) * .5f ) { rung = into + Mathf.Max( 0f , s - air ) - .1f * comes; turnAt = wayIn; }
            else                                                 { rung = s - whole - .4f * comes; turnAt = wayNext; }
        }
        flown += n * over;
        return s < comes ? cameFrom : goesTo;
    }

    Vector3 Nearest( float flown )
    {
        Vector3 p = Round( flown ) , best = rests[0];
        float   d = float.MaxValue;
        foreach ( Vector3 r in rests ) {
            float e = ( r.x - p.x ) * ( r.x - p.x ) + ( r.z - p.z ) * ( r.z - p.z );
            if ( e < d ) { d = e; best = r; }
        }
        return best;
    }

    // Fills in the frame. This is all the work a far flock costs the CPU.
    public void Work( CrowdLand land , CrowdRoof roof )
    {
        frame.seed   = seed;
        frame.time   = clock;
        frame.shape  = (float)ways.shape;
        frame.gap    = ways.gap;
        frame.speed  = ways.speed;
        frame.size   = ways.size;
        frame.flaps  = ways.flaps;
        frame.glide  = ways.glide;
        frame.clear  = ways.clear;
        frame.length = ways.Length( born );
        frame.show   = Shown( clock );
        frame.turn   = 0f;

        if ( ways.shape == CrowdShape.Loose && path == null ) {
            frame.rest       = home;
            frame.restRadius = patch;
            frame.reach      = ways.roams;
            frame.cycle      = ways.up + Mathf.Min( ways.rest , 1e4f );
            frame.down       = ways.rest > 1e5f ? 1f : Mathf.Clamp01( ways.rest / frame.cycle );
            frame.downGo     = 0f;
            frame.head = frame.tail = home;
            frame.headGo = frame.tailGo = Vector3.forward;
            seenAt = middle = home; seenSize = radius = patch + ways.roams + ways.high;
            return;
        }

        float back = frame.length / Mathf.Max( .1f , ways.speed );      // seconds from head to tail
        const float E = .25f;
        if ( path != null ) {
            float show;
            frame.head   = path.At( clock , 0f , start , ways.speed , frame.length , out show );
            Vector3 h2   = path.At( clock , E , start , ways.speed , frame.length , out _ );
            frame.tail   = path.At( clock , back , start , ways.speed , frame.length , out _ );
            Vector3 t2   = path.At( clock , back + E , start , ways.speed , frame.length , out _ );
            frame.headGo = ( frame.head - h2 ) * ( back / E );
            frame.tailGo = ( frame.tail - t2 ) * ( back / E );
            frame.show   = show;
            frame.down   = frame.downGo = 0f;
            frame.rest   = frame.head;
            frame.restRadius = 0f;
        } else {
            frame.head   = Wander( clock , land , roof );
            Vector3 h2   = Wander( clock - E , land , roof );
            frame.tail   = Wander( clock - back , land , roof );
            Vector3 t2   = Wander( clock - back - E , land , roof );
            frame.headGo = ( frame.head - h2 ) * ( back / E );
            frame.tailGo = ( frame.tail - t2 ) * ( back / E );
            float d2;
            frame.rest   = Schedule( clock , out frame.down , out _ , out _ , out _ , out _ );
            Schedule( clock - E , out d2 , out _ , out _ , out _ , out _ );
            frame.downGo = ( frame.down - d2 ) / E;
            frame.restRadius = 2f + ways.size * .9f * Mathf.Sqrt( born );
        }
        // leaning into the turn
        float a = Mathf.Atan2( frame.tailGo.x , frame.tailGo.z ) , b = Mathf.Atan2( frame.headGo.x , frame.headGo.z );
        frame.turn = Mathf.Clamp( Mathf.DeltaAngle( a * Mathf.Rad2Deg , b * Mathf.Rad2Deg ) / Mathf.Max( .3f , back ) / 50f , -1f , 1f );

        middle = ( frame.head + frame.tail ) * .5f;
        radius = frame.length * .5f + ways.gap * ( ways.shape == CrowdShape.V ? born * .5f + 1f : 1.6f );
        if ( frame.down > .01f ) { middle = Vector3.Lerp( middle , frame.rest , .5f ); radius += frame.restRadius + ( frame.head - frame.rest ).magnitude * .5f; }
        seenAt = middle; seenSize = radius;
    }
}

// Something a flock can follow. BirdRoute is the one you draw.
public interface ICrowdPath
{
    // Where the front of a flock is after this many seconds , and what comes `back` seconds behind it.
    // start: 0..1 along the curve. show: 0 = not there ( open curves let a flock come and go at the ends )
    Vector3 At( float seconds , float back , float start , float speed , float length , out float show );
    Vector3 Middle { get; }
    float   Radius { get; }
}

// The highest land round about , smoothed: what a flock flies over instead of following every bump.
public class CrowdRoof
{
    readonly float[] top;
    readonly int     n;
    readonly CrowdLand land;
    readonly float   w , d;

    public CrowdRoof( CrowdLand l , int cells = 96 )
    {
        land = l; n = cells;
        w = l.cellX * ( l.n - 1 ) / ( n - 1 ); d = l.cellZ * ( l.n - 1 ) / ( n - 1 );
        var raw = new float[n * n];
        int step = Mathf.Max( 1 , ( l.n - 1 ) / ( n - 1 ) );
        for ( int j = 0; j < n; j++ ) for ( int i = 0; i < n; i++ ) {
            float m = -1e9f;
            int   ci = i * ( l.n - 1 ) / ( n - 1 ) , cj = j * ( l.n - 1 ) / ( n - 1 );
            for ( int b = -step; b <= step; b += Mathf.Max( 1 , step / 2 ) ) for ( int a = -step; a <= step; a += Mathf.Max( 1 , step / 2 ) ) {
                int x = Mathf.Clamp( ci + a , 0 , l.n - 1 ) , z = Mathf.Clamp( cj + b , 0 , l.n - 1 );
                m = Mathf.Max( m , l.height[z * l.n + x] );
            }
            raw[j * n + i] = m;
        }
        // soften
        top = new float[n * n];
        for ( int j = 0; j < n; j++ ) for ( int i = 0; i < n; i++ ) {
            float s = 0f , c = 0f;
            for ( int b = -1; b <= 1; b++ ) for ( int a = -1; a <= 1; a++ ) {
                int x = i + a , z = j + b;
                if ( x < 0 || z < 0 || x >= n || z >= n ) continue;
                float q = ( a == 0 ? 2f : 1f ) * ( b == 0 ? 2f : 1f );
                s += raw[z * n + x] * q; c += q;
            }
            top[j * n + i] = s / c;
        }
    }

    public float At( float x , float z )
    {
        float u = Mathf.Clamp( ( x - land.origin.x ) / w , 0f , n - 1.001f ) , v = Mathf.Clamp( ( z - land.origin.z ) / d , 0f , n - 1.001f );
        int i = (int)u , j = (int)v;
        float a = u - i , b = v - j;
        a = a * a * ( 3f - 2f * a ); b = b * b * ( 3f - 2f * b );
        int k = j * n + i;
        return ( top[k] * ( 1f - a ) + top[k + 1] * a ) * ( 1f - b ) + ( top[k + n] * ( 1f - a ) + top[k + n + 1] * a ) * b;
    }
}
}
