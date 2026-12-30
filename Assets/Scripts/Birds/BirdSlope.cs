using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// The way down to the sea , from anywhere near here. Worked out once: it spreads up from the shore ,
// so whoever follows the arrows gets to the water , without a hollow or a rock face in the way.

public class BirdSlope
{
    public Vector3 middle;
    public float   half;
    public Vector3 top;             // the best place to jump from
    public bool    toWater;         // false when there is no sea: then it's the bottom of the valley

    const float FAR = 1e9f;

    BirdLand land;
    int     n;
    float   cell;
    float[] h;
    float[] cost;
    float[] climb;                  // how far up it has to go on the way down
    float[] length;
    int[]   next;

    public BirdSlope( BirdLand l , Vector3 at , float reach , float size , float near )
    {
        land   = l;
        middle = at;
        half   = reach;
        cell   = size;
        n      = Mathf.CeilToInt( reach * 2f / size ) + 1;
        h      = new float[n * n];
        cost   = new float[n * n];
        climb  = new float[n * n];
        length = new float[n * n];
        next   = new int[n * n];
        Spread();
        PickTop( near );
    }

    int   Row( int i ) => Mathf.FloorToInt( ( i + .5f ) / n );
    float X( int i ) => middle.x - half + ( i % n ) * cell;
    float Z( int i ) => middle.z - half + Row( i ) * cell;

    public bool Has( float x , float z ) => Mathf.Abs( x - middle.x ) < half - cell && Mathf.Abs( z - middle.z ) < half - cell;

    void Spread()
    {
        float low = FAR;
        for ( int i = 0; i < n * n; i++ ) {
            h[i]    = land.Ground( X( i ) , Z( i ) );
            cost[i] = FAR;
            next[i] = -1;
            low     = Mathf.Min( low , h[i] );
        }
        // trees and rocks are in the way
        float[] thick = new float[n * n];
        foreach ( BirdPlace p in land.places ) {
            if ( ( p.offer != Offer.Trunk && p.offer != Offer.Branch && p.offer != Offer.Cliff ) || !Has( p.pos.x , p.pos.z ) ) continue;
            thick[Mathf.FloorToInt( ( p.pos.z - middle.z + half ) / cell + .5f ) * n + Mathf.FloorToInt( ( p.pos.x - middle.x + half ) / cell + .5f )] = 30f;
        }

        List<List<int>> ring = new List<List<int>>();
        List<int> first = new List<int>();
        ring.Add( first );
        toWater = low < land.water - .6f;
        float goal = toWater ? land.water - .6f : low + .5f;
        for ( int i = 0; i < n * n; i++ ) if ( h[i] <= goal ) { cost[i] = 0f; first.Add( i ); }

        for ( int r = 0; r < ring.Count; r++ ) {
            List<int> now = ring[r];
            for ( int q = 0; q < now.Count; q++ ) {
                int   a  = now[q];
                if ( cost[a] < r - 1f ) continue;                       // done already , by a shorter way
                int   ax = a % n;
                int   az = Row( a );
                for ( int d = 0; d < 8; d++ ) {
                    int dx = d == 0 || d == 4 || d == 5 ? 1 : d == 1 || d == 6 || d == 7 ? -1 : 0;
                    int dz = d == 2 || d == 4 || d == 6 ? 1 : d == 3 || d == 5 || d == 7 ? -1 : 0;
                    int bx = ax + dx;
                    int bz = az + dz;
                    if ( bx < 0 || bz < 0 || bx >= n || bz >= n ) continue;
                    int   b    = bz * n + bx;
                    float l    = d < 4 ? cell : cell * 1.414f;
                    float fall = ( h[b] - h[a] ) / l;                   // going from b down to a
                    float c    = cost[a] + thick[b] + l * ( .25f + 2.5f * Mathf.Max( 0f , .28f - fall ) + 40f * Mathf.Max( 0f , -fall ) );
                    if ( c >= cost[b] - .001f ) continue;
                    cost[b]   = c;
                    next[b]   = a;
                    climb[b]  = climb[a] + Mathf.Max( 0f , -fall * l );
                    length[b] = length[a] + l;
                    int into  = Mathf.FloorToInt( c );
                    if ( into < r ) into = r;
                    while ( ring.Count <= into ) ring.Add( new List<int>() );
                    ring[into].Add( b );
                }
            }
        }
    }

    // High up , with one clean run to the sea
    void PickTop( float near )
    {
        top = middle;
        float most = -FAR;
        for ( int i = 0; i < n * n; i++ ) {
            float x = X( i );
            float z = Z( i );
            float d = Mathf.Sqrt( ( x - middle.x ) * ( x - middle.x ) + ( z - middle.z ) * ( z - middle.z ) );
            if ( d > near || cost[i] >= FAR || next[i] < 0 || !Has( x , z ) || h[i] < land.water + 5f ) continue;
            float flat = Mathf.Abs( h[i] - land.Ground( x + 2.5f , z ) ) + Mathf.Abs( h[i] - land.Ground( x , z + 2.5f ) );
            float drop = h[i] - land.water;
            float good = Mathf.Min( toWater ? drop : length[i] * .3f , 42f ) - climb[i] * 8f - Mathf.Max( 0f , length[i] - 130f ) * .4f - Mathf.Max( 0f , length[i] * .24f - drop ) * 2f - flat * 1.5f - d * .05f;
            if ( good > most ) { most = good; top = new Vector3( x , h[i] , z ); }
        }
    }

    Vector3 Arrow( int x , int z )
    {
        x = x < 0 ? 0 : x >= n ? n - 1 : x;
        z = z < 0 ? 0 : z >= n ? n - 1 : z;
        int i = z * n + x;
        int to = next[i];
        if ( to < 0 ) return new Vector3( 0f , 0f , 0f );
        float l = cell * ( to % n != x && Row( to ) != z ? 1.414f : 1f );
        return new Vector3( ( X( to ) - X( i ) ) / l , 0f , ( Z( to ) - Z( i ) ) / l );
    }

    // Which way is down from here. Nothing once you're in the water
    public Vector3 Way( Vector3 p )
    {
        float   u = ( p.x - middle.x + half ) / cell;
        float   v = ( p.z - middle.z + half ) / cell;
        int     x = Mathf.FloorToInt( u );
        int     z = Mathf.FloorToInt( v );
        u -= x;
        v -= z;
        Vector3 w = ( Arrow( x , z ) * ( 1f - u ) + Arrow( x + 1 , z ) * u ) * ( 1f - v ) + ( Arrow( x , z + 1 ) * ( 1f - u ) + Arrow( x + 1 , z + 1 ) * u ) * v;
        float   m = w.magnitude;
        return m > .15f ? w / m : Arrow( Mathf.FloorToInt( u + x + .5f ) , Mathf.FloorToInt( v + z + .5f ) );
    }
}

// One bird that can't fly , on that slope. It pops up , comes down , bounces , and slides on its belly all
// the way into the sea. Then it's gone , until you come near the top: there it is again.
public enum SlideAct { Top , Down , Swim , Gone }

public class BirdSlider
{
    public BirdLand  land;
    public BirdSlope slope;
    public Vector3   pos;
    public Vector3   vel;
    public Vector3   facing;
    public SlideAct  act;
    public bool      air;           // off the ground
    public bool      onBelly;
    public float     splash;        // 1 as it goes in
    public int       bounces;
    public float     size = 1.5f;
    public float     luck;
    public float     wait;
    public Vector3   lean;          // the ground it's on: straight up when it's flat
    public float     near  = 55f;   // how close to the top you have to be before it comes back
    public float     bouncy = .46f; // how much of it is left after each bounce
    public bool      waits = false; // somebody else decides when it comes back , by calling Back()

    Dice dice;
    float    going;                 // how long it has been at this
    float    nextHop;

    const float GRAVITY = 25f;

    public BirdSlider( BirdLand l , BirdSlope s , Vector3 at , float mine , Dice d )
    {
        land   = l;
        slope  = s;
        pos    = at;
        luck   = mine;
        dice   = d;
        vel    = new Vector3( 0f , 0f , 0f );
        facing = new Vector3( Mathf.Sin( mine * 40f ) , 0f , Mathf.Cos( mine * 40f ) );
        lean   = new Vector3( 0f , 1f , 0f );
        wait   = d.Range( 0f , 6f );
        act    = SlideAct.Top;
    }

    static Vector3 Level( Vector3 v ) => new Vector3( v.x , 0f , v.z );
    static Vector3 Short( Vector3 v , Vector3 or ) { float m = v.magnitude; return m > .0001f ? v / m : or; }

    public Vector3 Spot() => slope.top + new Vector3( Mathf.Sin( luck * 40f ) , 0f , Mathf.Cos( luck * 40f ) ) * ( 1f + 7f * Mathf.Repeat( luck * 7.3f , 1f ) ) * size * .6f;

    Vector3 Normal( float x , float z )
    {
        float e = .8f;
        return Short( new Vector3( land.Ground( x - e , z ) - land.Ground( x + e , z ) , 2f * e , land.Ground( x , z - e ) - land.Ground( x , z + e ) ) , new Vector3( 0f , 1f , 0f ) );
    }

    // Up you go , and then down
    public void Go( float hard )
    {
        if ( act == SlideAct.Swim || act == SlideAct.Gone ) return;
        if ( act == SlideAct.Down ) { if ( !air ) { vel.y += 4f; air = true; } return; }
        lean    = Normal( pos.x , pos.z );
        vel     = ( new Vector3( 0f , .6f , 0f ) + lean * .4f ) * dice.Range( 9f , 11f ) * hard + slope.Way( pos ) * dice.Range( 1.5f , 3f );
        act     = SlideAct.Down;
        air     = true;
        onBelly = false;
        bounces = 0;
        going   = 0f;
        nextHop = dice.Range( .8f , 2f );
        up      = 0f;
        lookIn  = 0f;
        nose    = Short( Level( facing ) , new Vector3( 0f , 0f , 1f ) );
        tip     = 0f;
    }

    public void Step( float dt )
    {
        splash = Mathf.Max( 0f , splash - dt * 2f );
        if ( act == SlideAct.Gone ) {
            wait -= dt;
            if ( wait < 0f && !waits && Seen( near ) ) Back();
            return;
        }
        int   many = Mathf.CeilToInt( dt / .034f );
        float d    = dt / Mathf.Max( 1 , many );
        for ( int i = 0; i < many; i++ ) {
            going += d;
            if      ( act == SlideAct.Down ) Tumble( d );
            else if ( act == SlideAct.Swim ) Paddle( d );
            else                             Potter( d );
        }
    }

    // Is anybody about?
    public bool Seen( float within )
    {
        if ( !land.youAreHere && !land.watched ) return false;
        Vector3 to = Level( ( land.youAreHere ? land.you : land.eye ) - slope.top );
        return to.magnitude < within;
    }

    // Which way its nose points , and how far it's rolled ( radians ). It's lying along the ground before it gets there
    public Vector3 Nose() => onBelly ? nose : Short( Level( facing ) , new Vector3( 0f , 0f , 1f ) );
    public float   Tip()  => onBelly ? tip : 0f;
    Vector3 nose = new Vector3( 0f , 0f , 1f );
    Vector3 comes = new Vector3( 0f , 1f , 0f );    // the ground it's coming down on
    float   tip , hits , lookIn , up;

    // Where will it hit , and how does the ground lie there?
    void LookDown()
    {
        hits = 0f;
        for ( int i = 1; i < 30; i++ ) {
            float   t = i * .07f;
            Vector3 p = pos + vel * t;
            p.y -= .5f * GRAVITY * t * t;
            hits = t;
            if ( p.y > Mathf.Max( land.Ground( p.x , p.z ) , land.water ) ) continue;
            comes = land.Ground( p.x , p.z ) < land.water - .3f ? Short( new Vector3( 0f , 1f , 0f ) + Level( vel ) * .06f , comes ) : Normal( p.x , p.z );
            return;
        }
    }

    // Belly to the ground. A little late on it , but never by the time it touches
    void Lie( float dt , Vector3 n , float quick )
    {
        Vector3 f = Short( Level( facing ) , new Vector3( 0f , 0f , 1f ) );
        Vector3 to = Short( f - n * Vector3.Dot( f , n ) , f );
        float   k  = 1f - Mathf.Exp( -dt * quick );
        nose = Short( nose + ( to - nose ) * k , to );
        Vector3 right = new Vector3( f.z , 0f , -f.x );
        tip += ( Mathf.Atan2( Vector3.Dot( n , right ) , Mathf.Max( .2f , n.y ) ) - tip ) * k;
    }

    // It's back at the top , popping up out of nowhere
    public void Back()
    {
        pos     = Spot();
        pos.y   = land.Ground( pos.x , pos.z );
        act     = SlideAct.Top;
        air     = true;
        onBelly = false;
        vel     = new Vector3( 0f , dice.Range( 3.5f , 5f ) , 0f );
        facing  = Short( slope.Way( pos ) + new Vector3( dice.Range( -1f , 1f ) , 0f , dice.Range( -1f , 1f ) ) * .5f , facing );
        wait    = 1f;
    }

    void Tumble( float dt )
    {
        Vector3 way  = slope.Way( pos );
        Vector3 over = Level( vel );
        float   fast = over.magnitude;
        // the hill does the work. It's only kept pointing at the sea , and never left standing
        float   least = 3.5f + 2f * luck + Mathf.Max( 0f , going - 8f ) * .4f;
        float   along = over.x * way.x + over.z * way.z;
        Vector3 off   = over - way * along;
        vel -= off * Mathf.Min( 1f , dt * 1.4f );
        if ( along < least ) vel += way * Mathf.Min( least - along , ( 9f + Mathf.Max( 0f , going - 8f ) * 2f ) * dt );
        float   most  = 12f + 4f * luck;
        if ( fast > most ) vel -= over * Mathf.Min( 1f , ( fast - most ) / fast * dt * 3f );
        vel.y -= GRAVITY * dt;
        pos   += vel * dt;
        if ( fast > .5f ) facing = Short( facing + over / fast * dt * 8f , facing );

        // tips forward as it goes over the top , and comes down along the slope it's going to hit
        up += dt;
        if ( up > .12f ) onBelly = true;
        if ( air ) {
            lookIn -= dt;
            hits   -= dt;
            if ( lookIn <= 0f ) { LookDown(); lookIn = .1f; }
            Lie( dt , comes , Mathf.Max( 5f , 2.6f / Mathf.Max( .06f , hits ) ) );
        } else Lie( dt , lean , 16f );

        float g = land.Ground( pos.x , pos.z );
        if ( slope.toWater && ( g < land.water - .35f || ( way.magnitude < .1f && g < land.water + 1f ) || going > 40f ) ) {
            if ( pos.y > Mathf.Max( land.water , g ) + .05f ) { air = true; return; }
            // in!
            splash  = 1f;
            act     = SlideAct.Swim;
            going   = 0f;
            wait    = dice.Range( 1.2f , 1.9f );
            air     = false;
            onBelly = true;
            vel     = new Vector3( vel.x * .6f , Mathf.Max( -5f , vel.y * .5f ) - 1f , vel.z * .6f );
            return;
        }
        if ( !slope.toWater && way.magnitude < .1f && pos.y <= g + .1f ) { act = SlideAct.Gone; wait = dice.Range( 1f , 6f ); air = false; pos.y = g; return; }

        nextHop -= dt;
        if ( pos.y > g ) { if ( pos.y > g + .25f ) air = true; return; }
        // the ground: bounce off it , a bit less each time , until it's a slide
        pos.y = g;
        Vector3 n    = Normal( pos.x , pos.z );
        float   into = Vector3.Dot( vel , n );
        lean = n;
        if ( into < -2.4f && air ) {
            bounces++;
            vel -= n * ( into * ( 1f + bouncy ) );
            vel += n * dice.Range( 0f , .8f );
            lookIn  = 0f;
            nextHop = dice.Range( .5f , 1.4f );
            return;
        }
        air     = false;
        onBelly = true;
        vel    -= n * into;
        vel    -= vel * Mathf.Min( 1f , .10f * dt );
        // a bump in the snow
        if ( nextHop < 0f && fast > 4.5f ) { vel += n * dice.Range( 3f , 5.5f ); air = true; lookIn = 0f; nextHop = dice.Range( .9f , 2.2f ); }
    }

    // In , under , a stroke or two out to sea , and that's the last you see of it
    void Paddle( float dt )
    {
        wait -= dt;
        Vector3 ahead = Short( Short( Level( vel ) , facing ) * .7f + Short( Level( Normal( pos.x , pos.z ) ) , facing ) , facing );        // where it gets deeper
        float   k    = 1f - Mathf.Exp( -dt * 3f );
        vel.x += ( ahead.x * 2.5f - vel.x ) * k;
        vel.z += ( ahead.z * 2.5f - vel.z ) * k;
        float   deep = wait > .8f ? .15f : 3f;                       // up for a moment , then down
        vel.y += ( ( land.water - deep - pos.y ) * 12f - vel.y * 4f ) * dt;
        pos   += vel * dt;
        float   g = land.Ground( pos.x , pos.z ) + .15f;
        if ( pos.y < g ) pos.y = Mathf.Min( g , land.water - .1f );
        facing = Short( facing + Level( vel ) * dt , facing );
        lean   = new Vector3( 0f , 1f , 0f );
        Lie( dt , lean , 6f );
        if ( wait < .8f && vel.y < 0f ) nose = Short( nose + new Vector3( 0f , -1.6f , 0f ) * dt , nose );                // head first
        if ( wait < 0f ) { act = SlideAct.Gone; wait = dice.Range( 1.5f , 7f ); }
    }

    void Potter( float dt )
    {
        lean = new Vector3( 0f , 1f , 0f );
        float g = Mathf.Max( land.Ground( pos.x , pos.z ) , land.water - .2f );
        if ( air ) {
            vel.y -= GRAVITY * dt;
            pos   += vel * dt;
            Vector3 f = Level( vel );
            facing = Short( facing + f * dt * 2f , facing );
            g = Mathf.Max( land.Ground( pos.x , pos.z ) , land.water - .2f );
            if ( pos.y > g || vel.y > 0f ) return;
            pos.y = g;
            air   = false;
            vel   = new Vector3( 0f , 0f , 0f );
            wait  = dice.Range( .4f , 2.2f );
            return;
        }
        pos.y = g;
        wait -= dt;
        if ( wait > 0f ) return;

        Vector3 dir;
        float   push;
        float   up;
        Vector3 any = new Vector3( dice.Range( -1f , 1f ) , 0f , dice.Range( -1f , 1f ) );
        if ( dice.Next() < .3f && Seen( near * 1.4f ) ) { Go( 1f ); return; }
        Vector3 back = Level( Spot() - pos );
        dir  = Short( any + back * .3f , facing );
        push = dice.Range( .8f , 1.8f );
        up   = dice.Range( 2.2f , 3.4f );
        vel    = dir * push + new Vector3( 0f , up , 0f );
        facing = Short( facing + dir * 2f , dir );
        air    = true;
    }
}
}
