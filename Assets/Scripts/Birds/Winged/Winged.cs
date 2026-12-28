using System;
using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// What everything with wings shares, whether the wings are in air or in water: a place to be, a way of
// not hitting things, a lean into the turn, and an opinion about you.
//
// Bat, CliffSwallow, FlyingFish, Manta and Bee are each one file on top of this, and each file is only what
// makes that animal itself. Everything is in seconds and units per second, so it moves the same at any frame rate.

// Small vector sums that plain Vector3 doesn't have in the phone version.
public static class Vec
{
    public static readonly Vector3 up = new Vector3( 0f , 1f , 0f );

    public static Vector3 Unit( Vector3 v , Vector3 otherwise )
    {
        float m = v.magnitude;
        return m > .0001f ? v / m : otherwise;
    }
    public static Vector3 Cross( Vector3 a , Vector3 b ) => new Vector3( a.y * b.z - a.z * b.y , a.z * b.x - a.x * b.z , a.x * b.y - a.y * b.x );
    public static Vector3 Mix( Vector3 a , Vector3 b , float t ) => a + ( b - a ) * t;
    public static Vector3 Flat( Vector3 v ) => new Vector3( v.x , 0f , v.z );
    // turn v round an axis ( of length 1 )
    public static Vector3 Turn( Vector3 v , Vector3 axis , float a )
    {
        float c = Mathf.Cos( a );
        float s = Mathf.Sin( a );
        return v * c + Cross( axis , v ) * s + axis * ( Vector3.Dot( axis , v ) * ( 1f - c ) );
    }
    public static float Lerp( float a , float b , float t ) => a + ( b - a ) * Mathf.Clamp01( t );
    public static float Smooth( float a , float b , float x )
    {
        float t = Mathf.Clamp01( ( x - a ) / ( b - a ) );
        return t * t * ( 3f - 2f * t );
    }
    // how much of the way to go in dt, at this rate per second
    public static float Ease( float rate , float dt ) => 1f - Mathf.Exp( -rate * dt );
}

// Something the scene should show: a splash, a ring on the water, a puff of dust.
public enum Mark { Splash , Ring , Slap , Dust , Gust , Burst , Jet , Drip }

public class WingMark
{
    public Mark    kind;
    public Vector3 pos;
    public Vector3 vel;
    public float   size;
}

// The world they live in. The scene fills this in every frame.
public class Wilds
{
    public float    time;
    public float    dusk;                       // 0 = day, 1 = night
    public bool     youAreHere;
    public Vector3  you;
    public Vector3  yourVelocity;
    public AirSpace air;                        // the place with walls. Can be null
    public List<AirSpace> more = new List<AirSpace>();  // and any others
    public SeaPatch sea;                        // the waves for a long way round. Can be null
    public SeaPatch fine;                       // the waves close to you, finer. Can be null
    public Func<float , float , float> groundAt;

    public List<Winged>   all   = new List<Winged>();
    public List<WingMark> marks = new List<WingMark>();

    public float Room( Vector3 p )
    {
        AirSpace a = Which( p );
        if ( a != null ) return a.Room( p );
        return ( p.y - groundAt( p.x , p.z ) ) * .8f;
    }
    public Vector3 Away( Vector3 p )
    {
        AirSpace a = Which( p );
        return a != null ? a.Away( p ) : Vec.up;
    }
    AirSpace Which( Vector3 p )
    {
        if ( air != null && air.Holds( p ) ) return air;
        for ( int i = 0; i < more.Count; i++ ) if ( more[i].Holds( p ) ) return more[i];
        return null;
    }
    public float Sea( float x , float z )
    {
        if ( sea == null ) return -9999f;
        float h = sea.Height( x , z );
        float k = fine == null ? 0f : fine.Cover( x , z );
        return k <= 0f ? h : h + ( fine.level + fine.Raw( x , z ) - h ) * k;
    }
    public float   Clear( Vector3 from , Vector3 dir , float fat , float max )
    {
        float t = 0f;
        for ( int i = 0; i < 18; i++ ) {
            float d = Room( from + dir * t ) - fat;
            if ( d < .04f ) return t;
            t += Mathf.Max( d , .35f );
            if ( t >= max ) return max;
        }
        return Mathf.Min( t , max );
    }
    public void Show( Mark kind , Vector3 at , Vector3 vel , float size )
    {
        if ( marks.Count > 200 ) return;
        WingMark m = new WingMark();
        m.kind = kind;
        m.pos  = at;
        m.vel  = vel;
        m.size = size;
        marks.Add( m );
    }
}

public class Winged
{
    public Wilds   wild;
    public Dice    dice;
    public float   luck;                        // 0..1, fixed: small differences between two of a kind

    public Vector3 pos;
    public Vector3 vel;
    public Vector3 fwd = new Vector3( 0f , 0f , 1f );   // where the head points
    public Vector3 up  = new Vector3( 0f , 1f , 0f );   // where the back points. A hanging bat's isn't up

    // for the body
    public float phase;                         // wingbeats so far
    public float beat;                          // 0 gliding .. 1 full strokes
    public float foldL;                         // 0 spread .. 1 shut, each wing by itself
    public float foldR;
    public float lift;                          // extra raise ( + ) or droop ( - ) of both wings
    public float pose;                          // whatever this kind needs: a mouth open, a tail down, legs out
    public float size = 1f;

    // Arms and legs, for the kinds that have them ( bats ). Where each hand and foot is going, measured from the middle of
    // the body in wing spans: x to its right, y toward its back, z toward its head. The hold beside it says how much it
    // is going there: 0 = leave the limb to the wingbeat, up to 1 = holding on, with the toes shut. The bones keep their
    // length whatever you put here. Draw it without any of these and it still flies.
    public bool    limbs;
    public Vector3 handL;
    public Vector3 handR;
    public Vector3 footL;
    public Vector3 footR;
    public float   handHoldL;
    public float   handHoldR;
    public float   footHoldL;
    public float   footHoldR;

    // what it can do
    public float span   = 1.5f;
    public float speed  = 10f;
    public float fat    = .5f;                  // how close to a wall it will go
    public float grip   = 4f;                   // how quickly it changes its mind
    public float strong = 40f;                  // hardest it can pull, units per second squared

    // you
    public float nerve = 9f;
    public float catchRadius = 1.8f;
    public float fear;
    public float breath = 1f;
    public bool  spent;
    public float distance = 999f;
    protected float alarmIn = -1f;
    protected float alarmBy;
    protected float dodgeIn;

    protected float   clock;                    // how long it's been doing this
    protected Vector3 way = new Vector3( 0f , 0f , 1f );
    protected float   lookIn;
    protected bool    blocked;
    protected Vector3 pull;                     // the acceleration it ended up with

    public Winged( Wilds w , Vector3 at , uint seed )
    {
        wild   = w;
        pos    = at;
        dice   = new Dice( seed + 1u );
        luck   = dice.Next();
        phase  = dice.Next() * 7f;
        lookIn = dice.Next() * .1f;
    }

    public virtual void   Step( float dt ) { }
    public virtual string Says()           => "";
    public virtual bool   Hidden()         => false;

    // ── You ──────────────────────────────────────────────────────────────────────────────────────
    // Come in slowly and you get much closer. Fear is a feeling with a tail: it comes fast and goes slowly.
    protected void NoticeYou( float dt )
    {
        dodgeIn -= dt;
        if ( alarmIn > 0f ) { alarmIn -= dt; if ( alarmIn <= 0f ) fear = Mathf.Max( fear , alarmBy ); }
        breath = Mathf.Min( 1f , breath + dt / 16f );
        if ( breath > .6f ) spent = false;
        if ( !wild.youAreHere ) { distance = 999f; fear = Mathf.Max( 0f , fear - dt * .35f ); return; }
        Vector3 from    = pos - wild.you;
        float   d       = Mathf.Max( .01f , from.magnitude );
        float   closing = Vector3.Dot( wild.yourVelocity , from ) / d;
        distance = d;
        float reach = nerve * ( .3f + .7f * Mathf.Clamp01( closing / 20f ) );
        if ( d < reach ) fear = Mathf.Min( 1.4f , fear + dt * ( 3f + 26f * ( 1f - d / reach ) ) );
        else             fear = Mathf.Max( 0f , fear - dt * .35f );
    }

    // A neighbour took fright. It gets here a moment later, so a scare runs through a colony like wind through grass.
    public void Hear( float delay , float how )
    {
        if ( alarmIn > 0f || fear > .5f ) return;
        alarmIn = delay + .02f + .08f * luck;
        alarmBy = how;
    }

    // Just as you're about to touch it.
    protected bool Jink( float hard , float cost )
    {
        if ( !wild.youAreHere || spent || dodgeIn > 0f ) return false;
        Vector3 from    = pos - wild.you;
        float   d       = Mathf.Max( .01f , from.magnitude );
        float   closing = Vector3.Dot( wild.yourVelocity - vel , from ) / d;
        if ( closing < 4f || d / closing > .32f ) return false;
        Vector3 ahead = Vec.Unit( wild.yourVelocity , fwd );
        Vector3 side  = Vec.Unit( Vec.Cross( ahead , Vec.up ) , new Vector3( 1f , 0f , 0f ) );
        if ( Vector3.Dot( side , from ) < 0f ) side = -side;
        side = side + new Vector3( 0f , dice.Next() < .5f ? -.8f : .5f , 0f );
        if ( wild.Clear( pos , Vec.Unit( side , Vec.up ) , fat , 3f ) < 2f ) side = side * -1f;
        vel    += side * hard;
        breath  = Mathf.Max( 0f , breath - cost );
        if ( breath <= .02f ) spent = true;
        dodgeIn = .7f;
        return true;
    }

    // ── Moving ───────────────────────────────────────────────────────────────────────────────────
    // The best open way that's close to the way it wants. Looks straight ahead first; only when that's shut does it
    // look round, in rings that get wider. It likes the way it's already going, so it commits to one side of a column.
    protected Vector3 Around( Vector3 want , float dt , float seconds )
    {
        float   w = want.magnitude;
        if ( w < .001f ) return want;
        Vector3 d = want / w;
        lookIn -= dt;
        if ( lookIn <= 0f ) {
            lookIn = .05f + .03f * luck;
            float look = Mathf.Max( vel.magnitude , speed * .4f ) * seconds + fat;
            float straight = wild.Clear( pos , d , fat , look );
            // where it's really going matters as much as where it wants to go
            Vector3 now = Vec.Unit( vel , d );
            blocked = straight < look || wild.Clear( pos , now , fat , look * .6f ) < look * .6f;
            if ( blocked ) way = OpenWay( d , now , look , straight );
            else           way = d;
        }
        if ( !blocked ) return want;
        return way * w;
    }

    Vector3 OpenWay( Vector3 want , Vector3 now , float look , float straight )
    {
        Vector3 x = Vec.Unit( Vec.Cross( Mathf.Abs( want.y ) > .9f ? new Vector3( 1f , 0f , 0f ) : Vec.up , want ) , new Vector3( 1f , 0f , 0f ) );
        Vector3 y = Vec.Cross( want , x );
        Vector3 best  = want;
        float   score = straight / look * 1.4f + 1.1f + Vector3.Dot( want , now ) * .35f;
        for ( int ring = 0; ring < 4; ring++ ) {
            float a = ring == 0 ? .38f : ring == 1 ? .8f : ring == 2 ? 1.35f : 2.1f;
            float c = Mathf.Cos( a );
            float s = Mathf.Sin( a );
            bool  found = false;
            for ( int i = 0; i < 8; i++ ) {
                float   t = ( i + ring * .5f ) * .7854f;
                Vector3 v = want * c + ( x * Mathf.Cos( t ) + y * Mathf.Sin( t ) ) * s;
                float   f = wild.Clear( pos , v , fat , look ) / look;
                float   q = f * 1.4f + c * 1.1f + Vector3.Dot( v , now ) * .35f + Vector3.Dot( v , way ) * .3f;
                if ( q > score ) { score = q; best = v; }
                if ( f >= 1f ) found = true;
            }
            if ( found ) break;
        }
        return best;
    }

    // Lean the real velocity toward the wanted one, and never go through a wall whatever happens.
    protected void Move( Vector3 to , float dt , float quick )
    {
        float   room = wild.Room( pos );
        if ( room < fat * 1.6f ) to += wild.Away( pos ) * ( speed * ( 1.6f - room / fat ) * .8f );
        float   g = grip * quick;
        Vector3 a = ( to - vel ) * g;
        float   m = a.magnitude;
        if ( m > strong * quick ) a = a * ( strong * quick / m );
        a = a * ( ( 1f - Mathf.Exp( -g * dt ) ) / ( g * dt ) );
        vel  += a * dt;
        pos  += vel * dt;
        pull += ( a - pull ) * Vec.Ease( 14f , dt );
        KeepOut();
    }

    protected void KeepOut()
    {
        float hard = fat * .55f;
        float room = wild.Room( pos );
        if ( room >= hard ) return;
        Vector3 n = wild.Away( pos );
        pos += n * ( hard - room );
        float into = Vector3.Dot( vel , n );
        if ( into < 0f ) vel -= n * into;
    }

    // Point the body. Wings push along the back, so the back leans into whatever it's pulling: that one line is
    // every banked turn, every knife-edge past a column and every pull-out from a dive.
    protected void Lean( float dt , float gravity , float head , float roll )
    {
        Frame( Vec.Unit( vel , fwd ) , Vec.Unit( pull + new Vector3( 0f , gravity , 0f ) , up ) , dt , head , roll );
    }

    protected void Frame( Vector3 f , Vector3 u , float dt , float head , float roll )
    {
        Vector3 was = fwd;
        if ( Vector3.Dot( fwd , f ) < -.96f ) f = Vec.Unit( f + up * .4f , f );     // about to flip end over end: go round by the back
        fwd = Vec.Unit( Vec.Mix( fwd , f , Vec.Ease( head , dt ) ) , was );
        if ( Vector3.Dot( up , u ) < -.96f ) u = Vec.Unit( u + Vec.Cross( up , fwd ) * .4f , u );
        up  = Vec.Mix( up , u , Vec.Ease( roll , dt ) );
        up  = Vec.Unit( up - fwd * Vector3.Dot( up , fwd ) , Vec.Unit( Vec.Cross( fwd , new Vector3( .3f , .1f , .9f ) ) , Vec.up ) );
    }

    protected static Vector3 Curve( Vector3 a , Vector3 va , Vector3 b , Vector3 vb , float k , float T )
    {
        float k2 = k * k;
        float k3 = k2 * k;
        return a * ( 2f * k3 - 3f * k2 + 1f ) + va * ( T * ( k3 - 2f * k2 + k ) ) + b * ( 3f * k2 - 2f * k3 ) + vb * ( T * ( k3 - k2 ) );
    }
}
}
