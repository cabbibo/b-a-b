using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Manta rays. Birds of the slowest kind: the wingbeat starts at the shoulder and takes a third of a beat to reach
// the tip, so the tip is still going up while the shoulder comes down. A few strokes, then a long glide with the
// wings held up. They bank right over to turn, loop backwards when there's food, and sometimes, for no reason
// anybody agrees on, they jump clean out of the sea.
//
// From film of one off Bali, and a study of thirty turns off Yap: a third of a stroke a second, up to 80 degrees
// of bank, and the outside wing does most of the work.

public enum MantaAct { Cruise , Loop , Visit , Wind , Run , Air , Sink }

public class Manta : Winged
{
    public MantaAct act = MantaAct.Cruise;
    public Vector3  home;
    public float    roam = 34f;
    public Manta    ahead;                      // the one it follows, in a slow train
    public float    turn;                       // for the body: outside wing works, inside wing holds

    float heading;
    float deep;
    float strokes = 3f;
    float glideFor;
    int   loops;
    float turned;
    Vector3 axis;
    float whim;
    float t;
    float slap;

    public Manta( Wilds w , Vector3 at , float how , uint seed ) : base( w , at , seed )
    {
        home   = at;
        roam   = how;
        span   = 7.5f + 3f * luck;
        speed  = 4.4f + .8f * luck;
        fat    = 2.1f;
        grip   = 1.1f;
        strong = 9f;
        nerve  = 0f;
        catchRadius = 2.6f;
        heading = dice.Next() * 6.28f;
        deep    = dice.Range( 4f , 8f );
        whim    = dice.Range( 5f , 26f );
        t       = dice.Next() * 50f;
        fwd     = new Vector3( Mathf.Sin( heading ) , 0f , Mathf.Cos( heading ) );
        vel     = fwd * speed;
    }

    void Go( MantaAct a ) { act = a; clock = 0f; }

    public override string Says()
    {
        if ( act == MantaAct.Loop )  return "Looping through its food.";
        if ( act == MantaAct.Visit ) return "It came to look at you.";
        if ( act == MantaAct.Wind )  return "Going down for a run at it.";
        if ( act == MantaAct.Run )   return "Here it comes.";
        if ( act == MantaAct.Air )   return "Flying.";
        if ( act == MantaAct.Sink )  return "Sinking back.";
        return ahead != null ? "Following the one in front." : beat < .3f ? "Gliding." : "Flying, slowly.";
    }

    public override void Step( float dt )
    {
        clock += dt;
        t     += dt;
        distance = wild.youAreHere ? ( pos - wild.you ).magnitude : 999f;
        if      ( act == MantaAct.Loop ) DoLoop( dt );
        else if ( act == MantaAct.Air )  DoAir( dt );
        else                             DoSwim( dt );
    }

    float Bottom( Vector3 p ) => wild.groundAt( p.x , p.z );

    // ── Under ────────────────────────────────────────────────────────────────────────────────────
    void DoSwim( float dt )
    {
        float   sea = wild.Sea( pos.x , pos.z );
        Vector3 to;
        float   fast = speed;

        if ( act == MantaAct.Cruise || act == MantaAct.Sink ) {
            heading += ( Mathf.Sin( t * .17f + luck * 9f ) * .16f + Mathf.Sin( t * .41f + luck * 30f ) * .13f ) * dt;
            to = new Vector3( Mathf.Sin( heading ) , 0f , Mathf.Cos( heading ) );
            Vector3 back = Vec.Flat( home - pos );
            float   far  = back.magnitude;
            if ( far > roam ) { to = Vec.Unit( to + back * ( Mathf.Min( 1.6f , far / roam - 1f + .25f ) / far ) , to ); heading = Mathf.Atan2( to.x , to.z ); }
            float down = deep + 1.6f * Mathf.Sin( t * .23f + luck * 20f );
            if ( ahead != null && ahead.act == MantaAct.Cruise ) {
                Vector3 d = ahead.pos - ahead.fwd * ( ahead.span * 1.15f ) + Vec.Cross( Vec.up , ahead.fwd ) * ( ( luck - .5f ) * 5f ) - pos;
                to   = Vec.Unit( Vec.Flat( ahead.vel * 1.2f + d * .55f ) , to );
                down = sea - ahead.pos.y + ( luck - .3f ) * 2.5f;
                fast = Mathf.Clamp( ahead.speed + Vector3.Dot( d , ahead.fwd ) * .35f , speed * .6f , speed * 1.7f );
                heading = Mathf.Atan2( to.x , to.z );
            }
            to.y = Mathf.Clamp( ( sea - down - pos.y ) * .22f , -.5f , .5f );
            whim -= dt;
            if ( whim < 0f && act == MantaAct.Cruise ) Whim( sea );
            if ( act == MantaAct.Sink && clock > 2.5f ) Go( MantaAct.Cruise );
            // you, near the water: it wants to know what you are
            if ( act == MantaAct.Cruise && wild.youAreHere && distance < 26f && wild.you.y < sea + 9f && clock > 7f && dice.Next() < dt * .5f ) Go( MantaAct.Visit );
        } else if ( act == MantaAct.Visit ) {
            // up underneath you, at your pace if it can, and then it rolls away and shows you its belly
            Vector3 v = Vec.Flat( wild.yourVelocity );
            Vector3 d = wild.you + v * .5f - pos;
            d.y  = Mathf.Min( wild.you.y , sea ) - 2.4f - pos.y;
            to   = Vec.Unit( v * .5f + d * .6f , fwd );
            fast = Mathf.Clamp( v.magnitude + d.magnitude * .3f , speed , 13f );
            if ( clock > 6f || distance > 40f || !wild.youAreHere ) { Go( MantaAct.Cruise ); heading = Mathf.Atan2( fwd.x , fwd.z ) + ( luck < .5f ? 2.2f : -2.2f ); }
        } else if ( act == MantaAct.Wind ) {
            to   = Vec.Unit( Vec.Flat( fwd ) , fwd ) + new Vector3( 0f , -.75f , 0f );
            fast = speed * 1.35f;
            if ( pos.y < sea - 9.5f || pos.y - Bottom( pos ) < 3.4f || clock > 5f ) Go( MantaAct.Run );
        } else {
            // the run: hard strokes, steeper and steeper
            Vector3 f = Vec.Unit( Vec.Flat( fwd ) , new Vector3( 0f , 0f , 1f ) );
            to   = f + new Vector3( 0f , Mathf.Min( 1.75f , .3f + clock * 1.5f ) , 0f );
            fast = Mathf.Min( 14.5f , speed + clock * 8f );
            if ( pos.y > sea ) {
                Go( MantaAct.Air );
                wild.Show( Mark.Splash , new Vector3( pos.x , sea , pos.z ) , vel * .4f , 3.2f );
                vel  = f * Mathf.Min( 5.5f , Vec.Flat( vel ).magnitude ) + new Vector3( 0f , Mathf.Clamp( vel.y , 9f , 11.5f ) , 0f );
                axis = Vec.Cross( Vec.up , f );
                slap = dice.Next();
                return;
            }
            if ( clock > 5f ) Go( MantaAct.Cruise );
        }

        to = Vec.Unit( to , fwd ) * fast;
        // the surface is a ceiling that moves. Wingtips may cut it, the back may not
        if ( act != MantaAct.Run ) {
            float over = pos.y - ( sea - 1.9f );
            float soon = wild.Sea( pos.x + vel.x * 1.2f , pos.z + vel.z * 1.2f ) - 1.9f;
            if ( pos.y > soon - 1f ) to.y = Mathf.Min( to.y , ( soon - pos.y ) * 1.2f );
            if ( over > 0f && act != MantaAct.Sink ) pos.y -= over * Vec.Ease( 3f , dt );
        }
        to = Around( to , dt , 1.7f );
        Move( to , dt , act == MantaAct.Run ? 2.6f : act == MantaAct.Visit ? 1.7f : 1f );
        Lean( dt , 1.1f , 2.2f , 1.5f );
        Stroke( dt , act == MantaAct.Run ? 1f : act == MantaAct.Visit ? .5f : 0f );
        pose += ( .12f - pose ) * Vec.Ease( 1.5f , dt );
    }

    void Whim( float sea )
    {
        whim = dice.Range( 16f , 34f );
        float under = pos.y - Bottom( pos );
        float water = sea - Bottom( pos );
        if ( water > 13f && dice.Next() < .5f ) { Go( MantaAct.Wind ); return; }
        if ( water > 13.5f ) { StartLoop(); return; }
        if ( under < 5f ) deep = dice.Range( 3f , 6f ); else deep = dice.Range( 4f , 9f );
    }

    // Some strokes, some gliding.
    void Stroke( float dt , float hard )
    {
        float want = 0f;
        if ( strokes > 0f || hard > 0f ) {
            want     = 1f;
            strokes -= dt * .42f;
            if ( strokes <= 0f ) glideFor = dice.Range( 1.6f , 4.5f );
        } else {
            glideFor -= dt;
            if ( glideFor < 0f || vel.magnitude < speed * .6f ) strokes = 1f + (int)( dice.Next() * 4f );
        }
        phase += dt * ( .42f + .75f * hard );
        beat  += ( want * ( .85f + .3f * hard ) - beat ) * Vec.Ease( 1.6f , dt );
        // glides with the wings held up
        lift  += ( ( 1f - want ) * .3f - lift ) * Vec.Ease( 1.1f , dt );
        float side = Vector3.Dot( pull , Vec.Cross( up , fwd ) );
        turn += ( Mathf.Clamp( side / 3f , -1f , 1f ) - turn ) * Vec.Ease( 1.6f , dt );
        foldL = 0f;
        foldR = 0f;
    }

    // ── Loops ────────────────────────────────────────────────────────────────────────────────────
    public void StartLoop()
    {
        Go( MantaAct.Loop );
        loops  = 1 + (int)( dice.Next() * 2.6f );
        turned = 0f;
        Vector3 f = Vec.Unit( Vec.Flat( fwd ) , fwd );
        axis = Vec.Cross( f , Vec.up );                             // over backwards
    }

    void DoLoop( float dt )
    {
        float sea  = wild.Sea( pos.x , pos.z );
        float v    = Mathf.Max( 4.2f , vel.magnitude );
        // rounder at the bottom, tighter over the top, as things are that slow down going up
        float r    = 3.7f + .7f * Mathf.Cos( turned );
        float k    = Mathf.Clamp01( clock / 1.2f );
        float a    = v / r * dt * k;
        // get deep enough first
        if ( turned < .05f && pos.y > sea - 10.4f && clock < 4f ) { a = 0f; clock = Mathf.Min( clock , 1f ); fall += dt; if ( fall > 7f ) { fall = 0f; Go( MantaAct.Cruise ); return; } }
        turned += a;
        if ( a <= 0f ) {
            Vector3 to = ( Vec.Unit( Vec.Flat( fwd ) , fwd ) + new Vector3( 0f , -.42f , 0f ) ) * speed;
            to = Around( to , dt , 1.7f );
            Move( to , dt , 1f );
            Lean( dt , 1.1f , 2.2f , 1.5f );
            axis = Vec.Cross( Vec.Unit( Vec.Flat( fwd ) , fwd ) , Vec.up );
            if ( pos.y - Bottom( pos ) < 3f ) { fall = 0f; Go( MantaAct.Cruise ); return; }
            Stroke( dt , .2f );
        } else {
            fall = 0f;
            Vector3 f = Vec.Turn( Vec.Unit( Vec.Flat( fwd0() ) , fwd ) , axis , turned );
            Vector3 u = Vec.Turn( Vec.up , axis , turned );
            Frame( f , u , dt , 9f , 9f );
            vel  = f * ( v + ( 4.6f - 1.1f * Mathf.Sin( turned ) - v ) * Vec.Ease( 1.5f , dt ) );
            pos += vel * dt;
            KeepOut();
            Stroke( dt , .35f );
            turn += -turn * Vec.Ease( 4f , dt );
        }
        pose += ( 1f - pose ) * Vec.Ease( 1.6f , dt );               // mouth and horns open
        if ( turned > loops * 6.2832f - .3f ) { heading = Mathf.Atan2( fwd.x , fwd.z ); pull = new Vector3( 0f , 0f , 0f ); Go( MantaAct.Cruise ); }
    }
    float fall;
    Vector3 fwd0() => Vec.Cross( Vec.up , axis );

    // ── Out ──────────────────────────────────────────────────────────────────────────────────────
    void DoAir( float dt )
    {
        vel.y -= 9.8f * dt;
        pos   += vel * dt;
        float sea = wild.Sea( pos.x , pos.z );
        // it comes out nose up, hangs, and lands flat on its belly, or sometimes goes all the way over
        float   air  = clock / 2.1f;
        Vector3 f    = Vec.Unit( Vec.Flat( Vec.Cross( axis , Vec.up ) ) , fwd );
        bool    over = slap > .72f;
        float   a    = over ? 1.05f + 4.9f * Vec.Smooth( .08f , .95f , air ) : 1.05f - 1.25f * Vec.Smooth( .1f , .85f , air );
        Vector3 n    = f * Mathf.Cos( a ) + Vec.up * Mathf.Sin( a );
        Vector3 b    = Vec.up * Mathf.Cos( a ) - f * Mathf.Sin( a );
        Frame( n , b , dt , 8f , 8f );
        // wings thrown up on the way out, down hard as it drops
        phase += dt * 1.1f;
        beat  += ( .35f - beat ) * Vec.Ease( 3f , dt );
        lift  += ( ( vel.y > 0f ? -.35f : .55f ) - lift ) * Vec.Ease( 3f , dt );
        turn  += -turn * Vec.Ease( 3f , dt );
        if ( pos.y < sea - .1f && vel.y < 0f ) {
            wild.Show( Mark.Slap , new Vector3( pos.x , sea , pos.z ) , vel * .3f , span * .55f );
            Go( MantaAct.Sink );
            vel     = f * 3.4f + new Vector3( 0f , -2.4f , 0f );
            pull    = new Vector3( 0f , 0f , 0f );
            heading = Mathf.Atan2( f.x , f.z );
            deep    = dice.Range( 5f , 8f );
        }
    }
}
}
