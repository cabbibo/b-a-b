using System;
using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// You , as the birds see you.
public struct CrowdYou
{
    public bool    here;
    public Vector3 pos , vel;
}

// A flock you're close to. Its birds live on the CPU now: they see you , run , pull back together , and can be eaten.
// They arrive exactly where the formula had them , and they go back to it once they're all in their places and you've gone.
public class CrowdNear
{
    public struct One
    {
        public Vector3 pos , vel;
        public Vector3 off , offGo;         // what's left of the way back to its place , and how fast that's changing
        public Vector3 facing;
        public float   fear , breath , dodge , side;
        public float   ahead;               // clear way in front , from last frame's rays
        public Vector3 wall;                // which way that wall faces
        public float   bank , phase , amp , sit;
        public float   ran;                 // seconds it's been running
        public byte    mode;                // 0 in its place , 1 running , 2 coming back , 3 sliding the last bit
    }

    public One[]       birds = new One[0];
    public CrowdBird[] drawn = new CrowdBird[0];
    public int         loose;               // how many aren't in their places
    public bool        fresh = true;
    public float       quiet;               // seconds since anybody was scared
    public float       pace = 1f;           // how fast the flock's clock runs: it waits for its birds

    struct Alarm { public Vector3 at; public float age; public int told; }     // told: how many birds it's been passed on by
    readonly List<Alarm> alarms = new List<Alarm>();
    float alarmIn;

    public void Begin( CrowdFlock f )
    {
        if ( birds.Length < f.born ) { birds = new One[f.born]; drawn = new CrowdBird[f.born]; }
        fresh = true; loose = 0; quiet = 99f; pace = 1f;
        alarms.Clear();
    }

    // The bird at the end of the flock moves up into the gap , so the V closes over an eaten one.
    public void Lose( CrowdFlock f , int i )
    {
        f.count--;
        if ( i == f.count ) return;
        One last = birds[f.count];
        if ( last.mode == 0 || last.mode == 3 ) last.mode = 2;
        birds[i] = last;
    }

    // eaten: called with the bird's place in the flock and where it was. One a step at most.
    public void Step( CrowdFlock f , CrowdYou you , CrowdLand land , float dt , bool canEat , Action<CrowdFlock , Vector3> eaten )
    {
        BirdKind k = f.mind;
        float cruise = Mathf.Max( .5f , f.ways.speed );
        float ys = you.here ? you.vel.magnitude : 0f;
        bool  walks = k.flight == FlightStyle.Hop;

        for ( int a = alarms.Count - 1; a >= 0; a-- ) { Alarm q = alarms[a]; q.age += dt; if ( q.age > 1.6f ) alarms.RemoveAt( a ); else alarms[a] = q; }
        alarmIn -= dt;
        quiet   += dt;
        loose    = 0;
        int  bite  = -1;
        float hears = 14f + f.ways.gap * ( f.ways.shape == CrowdShape.Cloud ? .5f : 2.5f );

        for ( int i = 0; i < f.count; i++ ) {
            ref One b = ref birds[i];
            Vector3   go;
            CrowdBird place = CrowdMath.Bird( f.frame , i , land , out go );
            go *= pace;

            if ( fresh ) {
                b = new One { pos = place.pos , vel = go , facing = place.facing , breath = 1f , ahead = 999f , wall = Vector3.up , phase = place.phase , side = place.seed < .5f ? -1f : 1f };
            }

            // ── does it mind you? ──
            float   d = 999f , closing = 0f;
            int     told = 99;
            Vector3 from = Vector3.up;
            if ( you.here ) {
                from    = b.pos - you.pos;
                d       = Mathf.Max( .01f , from.magnitude );
                closing = Vector3.Dot( you.vel , from ) / d;
                if ( canEat && bite < 0 && d < k.catchRadius ) bite = i;
            }
            if ( you.here && f.runs ) {
                float reach = k.nerve * ( .3f + .7f * Mathf.Clamp01( closing / 25f ) );
                if ( d < reach ) b.fear = Mathf.Min( 1.4f , b.fear + dt * ( 3f + 26f * ( 1f - d / reach ) ) );
                else             b.fear = Mathf.Max( 0f , b.fear - dt * ( d > k.nerve * 1.6f + 8f ? .8f : .2f ) );
                if ( d < reach ) told = 0;              // saw you itself
                else if ( b.mode != 1 && b.ran <= 0f && b.fear < .5f ) for ( int a = 0; a < alarms.Count; a++ ) {
                    float far = ( alarms[a].at - b.pos ).magnitude;
                    if ( far < hears && far < alarms[a].age * 26f - 1f ) { b.fear = .75f; told = alarms[a].told + 1; break; }
                }
            } else b.fear = Mathf.Max( 0f , b.fear - dt );

            if ( b.mode == 1 ) b.ran += dt; else b.ran = Mathf.Max( 0f , b.ran - dt );
            bool enough = b.ran > k.breath * 1.5f + 5f && d > k.catchRadius * 2.5f;       // it breaks off instead of being herded for miles
            if ( b.mode != 1 && b.fear > .5f && !enough ) {
                b.mode = 1;
                b.side = place.seed < .5f ? -1f : 1f;
                if ( place.sit > .5f && !walks ) b.vel = from / d * cruise * .4f + new Vector3( 0f , cruise * .5f , 0f );
                if ( alarmIn <= 0f && alarms.Count < 8 && told < 6 ) { alarms.Add( new Alarm { at = b.pos , told = told } ); alarmIn = .12f; }
            }
            if ( b.mode == 1 ) { quiet = 0f; if ( b.fear < .2f || enough ) b.mode = 2; }

            // ── in its place: exactly where the formula says ──
            if ( b.mode == 0 ) {
                b.pos = place.pos; b.vel = go; b.facing = place.facing; b.breath = Mathf.Min( 1f , b.breath + dt * .1f );
                b.bank = place.bank; b.phase = place.phase; b.amp = place.amp; b.sit = place.sit;
                drawn[i] = place;
                continue;
            }
            loose++;

            float was = b.phase;
            if ( b.mode == 3 ) {                        // the last bit
                b.offGo += ( b.off * -6.25f - b.offGo * 5f ) * dt;
                b.off   += b.offGo * dt;
                b.pos = place.pos + b.off;
                b.vel = go + b.offGo;
                if ( b.off.sqrMagnitude < .0004f && b.offGo.sqrMagnitude < .01f ) b.mode = 0;
            } else {
                Vector3 want;
                float   most;
                if ( b.mode == 1 ) {
                    // away from you , a bit up , each to its own side , and slower once it's out of breath
                    b.breath = Mathf.Max( 0f , b.breath - dt / Mathf.Max( 1f , k.breath ) * ( d < k.nerve * 1.5f + 10f ? 1f : -.5f ) );
                    Vector3 away  = from / d;
                    Vector3 right = ys > 1f ? new Vector3( you.vel.z , 0f , -you.vel.x ) / ys : new Vector3( away.z , 0f , -away.x );
                    float   lr    = Vector3.Dot( right , away );
                    right *= ( Mathf.Abs( lr ) > .12f ? Mathf.Sign( lr ) : b.side ) * ( .5f + place.seed );
                    want  = away + right + new Vector3( 0f , walks ? 0f : .22f + .5f * ( Mathf.Repeat( place.seed * 7f , 1f ) - .35f ) , 0f ) + b.vel / cruise * .55f + ( place.pos - b.pos ) / 220f;
                    most  = Mathf.Max( cruise * 1.25f , ys * k.pace ) * ( b.breath > 0f ? 1f : .62f );
                    want  = want.normalized * most;
                    // just as you're about to touch it
                    b.dodge -= dt;
                    if ( k.dodge > 0f && b.dodge <= 0f && b.breath > 0f && closing > 6f && d / closing < .34f ) {
                        b.vel   += right.normalized * Mathf.Lerp( 5f , 19f , k.dodge ) + new Vector3( 0f , Mathf.Lerp( 1f , 6f , k.dodge ) , 0f );
                        b.breath = Mathf.Max( 0f , b.breath - .12f );
                        b.dodge  = Mathf.Lerp( 4f , .6f , k.dodge );
                    }
                } else {
                    // back to its place , meeting it where it'll be
                    b.breath = Mathf.Min( 1f , b.breath + dt / ( k.breath * 2f + 1f ) );
                    Vector3 to   = place.pos - b.pos;
                    float   left = to.magnitude;
                    most = go.magnitude + Mathf.Min( cruise * .75f , left * .9f );
                    want = go + to * Mathf.Min( .9f , cruise * .75f / Mathf.Max( .01f , left ) );
                    if ( left < 2f + f.ways.size && ( b.vel - go ).magnitude < 3f + cruise * .3f ) { b.mode = 3; b.off = b.pos - place.pos; b.offGo = b.vel - go; }
                }

                // something solid ahead
                float s = b.vel.magnitude;
                if ( b.ahead < s * .8f + 1f ) want += b.wall * ( most * 1.6f * ( 1f - b.ahead / ( s * .8f + 1f ) ) );
                // and the ground
                Vector3 soon = b.pos + b.vel * .5f;
                float   low  = land.At( soon.x , soon.z ) + ( walks ? 0f : f.ways.size * .8f );
                if ( soon.y < low ) want.y += ( low - soon.y ) * 3f;

                Vector3 push = ( want - b.vel ) * Mathf.Lerp( 5f , 2f , k.weight );
                float   hard = push.magnitude , can = cruise * Mathf.Lerp( 4f , 1.8f , k.weight ) + ( b.mode == 1 ? ys : 0f );
                if ( hard > can ) push *= can / hard;
                b.vel += push * dt;
                b.pos += b.vel * dt;
                float floor = land.At( b.pos.x , b.pos.z ) + ( walks ? 0f : .1f );
                if ( b.pos.y < floor || walks ) { b.pos.y = floor; if ( b.vel.y < 0f ) b.vel.y = 0f; }

                // leaning
                Vector3 r2 = new Vector3( b.vel.z , 0f , -b.vel.x ) / Mathf.Max( .1f , s );
                b.bank += ( Mathf.Clamp( Vector3.Dot( push , r2 ) / 22f , -1f , 1f ) - b.bank ) * ( 1f - Mathf.Exp( -dt * 5f ) );
            }

            float v = b.vel.magnitude;
            Vector3 face = v > .4f ? b.vel / v : place.facing;
            b.facing = Vector3.Lerp( b.facing , face , 1f - Mathf.Exp( -dt * 9f ) );
            b.facing = b.facing.sqrMagnitude > 1e-4f ? b.facing.normalized : place.facing;
            float stand = b.mode == 3 ? place.sit : walks ? 1f : 0f;
            b.sit  += ( stand - b.sit ) * ( 1f - Mathf.Exp( -dt * 8f ) );
            float work = b.mode == 1 ? 1.15f : b.mode == 3 ? place.amp : 1f;
            b.amp  += ( work * ( 1f - b.sit ) - b.amp ) * ( 1f - Mathf.Exp( -dt * 6f ) );
            // coming back into step with the formula's wingbeat
            float beat = f.ways.flaps * ( b.mode == 1 ? 1.5f : 1.1f );
            b.phase = was + beat * dt;
            if ( b.mode == 3 ) { float off = Mathf.Repeat( place.phase - b.phase + .5f , 1f ) - .5f; b.phase += off * ( 1f - Mathf.Exp( -dt * 4f ) ); }
            b.phase -= Mathf.Floor( b.phase );
            if ( b.mode == 0 ) { b.phase = place.phase; b.bank = place.bank; }

            drawn[i] = new CrowdBird { pos = b.pos , size = place.size , facing = b.facing , phase = b.phase , amp = b.amp , sit = b.sit , bank = b.bank , seed = place.seed };
        }
        fresh = false;
        pace  = 1f - .6f * loose / Mathf.Max( 1f , f.count );

        if ( bite >= 0 ) {
            Vector3 at = birds[bite].pos;
            Lose( f , bite );
            alarms.Add( new Alarm { at = at } );
            quiet = 0f;
            eaten( f , at );
        }
    }
}
}
