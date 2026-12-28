using System;
using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Bats. They hang from the ceiling by their feet, wrapped in their wings. Come close and they stir, and then one
// lets go: it falls head first, opens its wings, and swoops out of the fall. The rest hear it.
//
// Nothing here is a played-back move. A landing is a throw at a piece of ceiling that gets corrected on the way, then two
// feet that each have to find something to hold, then a body on two legs swinging until it stops. A take-off is the same
// body with its feet undone. So speed, side, a rough roof and whoever is already up there all change how it goes.
//
// From real ones: a colony filmed close up at Kamen castle ( Wikimedia Commons ), landings frame by frame from Boerma and
// Swartz 2024, and Riskin 2009, Bergou 2015, Schutt 1997, Gardiner and Nudds 2011 and Adams 2012 for the numbers.

public enum BatAct { Hang , Drop , Fly , Out , Home , Flip , Rise , Ground , Vault }

// How it meets the ceiling. Two: over sideways, feet only. Late: nearly over backwards, then round. Three: not quite over,
// and a thumb takes the rest. Four: flat on its back, thumbs and feet together, and then it lets its head down.
public enum BatWay { Two , Late , Three , Four }

// A hand or a foot, and what it has hold of.
public class BatLimb
{
    public Vector3 at;                          // in the world
    public bool    on;                          // holding
    public float   hold;                        // 0 loose .. 1 holding, for the drawing
    public float   wait;                        // not before this
    public float   lost;                        // how long it's been groping
    public float   move;                        // on its way to somewhere else, 1 .. 0
    public float   quick;
    public Vector3 from;
    public Vector3 to;
}

// The cave they share.
public class BatCave
{
    public Wilds  wild;
    public Vector3 middle;                      // the open air they circle in
    public float   round = 7f;                  // how wide they circle
    public Vector3 door;                        // where the cave ends
    public Vector3 field;                       // where they hunt at dusk
    public AirWay  wayIn;
    public AirWay  wayOut;
    public List<Vector3> spots = new List<Vector3>();
    public List<Bat>     bats  = new List<Bat>();
    public Bat[]         on;                    // who has which spot

    // The nearest thing on the ceiling a foot could hold, and the ground under a point. Leave them empty and it feels
    // for the rock in the AirSpace, which is a little rounder than the real thing.
    public Func<Vector3 , Vector3> gripAt;
    public Func<Vector3 , Vector3> floorAt;

    public void Settle( int many , uint seed )
    {
        on = new Bat[spots.Count];
        for ( int i = 0; i < many && i < spots.Count; i++ ) {
            Bat b = new Bat( this , spots[i] , seed + (uint)i * 7u );
            b.Take( i );
            b.HangNow();
            bats.Add( b );
            wild.all.Add( b );
        }
    }

    public Vector3 Grip( Vector3 near )
    {
        if ( gripAt != null ) return gripAt( near );
        return FeelUp( near );
    }

    public Vector3 FeelUp( Vector3 near )
    {
        Vector3 p = new Vector3( near.x , near.y - .7f , near.z );
        for ( int i = 0; i < 14; i++ ) {
            float r = wild.Room( p );
            if ( r < .02f || p.y > near.y + .8f ) break;
            p.y += Mathf.Max( .01f , r * .8f );
        }
        return p;
    }

    public Vector3 Floor( Vector3 under )
    {
        if ( floorAt != null ) return floorAt( under );
        return FeelDown( under );
    }

    public Vector3 FeelDown( Vector3 under )
    {
        Vector3 p = under;
        for ( int i = 0; i < 40; i++ ) {
            float r = wild.Room( p );
            if ( r < .02f ) break;
            p.y -= Mathf.Max( .01f , r * .9f );
        }
        return p;
    }

    // One bat's fright goes out through the ones near it.
    public void Alarm( Bat from , float reach )
    {
        foreach ( Bat b in bats ) {
            if ( b == from || b.act != BatAct.Hang ) continue;
            float d = ( b.pos - from.pos ).magnitude;
            if ( d < reach ) b.Hear( d / 11f , .75f );
        }
    }
}

public class Bat : Winged
{
    public BatCave cave;
    public BatAct  act  = BatAct.Fly;
    public BatWay  how  = BatWay.Two;           // how it's landing, or landed
    public int     spot = -1;
    public int     landed;                      // counts, for looking at
    public int     missed;
    public int     vaulted;

    // Its bones, in wing spans. WingedCore.cginc has the same ones.
    public const float LEG  = .198f;            // hip to toe, straight
    public const float ARM  = .24f;             // shoulder to wrist, straight
    const float HIPX = .020f;
    const float HIPZ = -.098f;
    const float SHOX = .034f;
    const float SHOZ = .062f;
    const float DOWN = 21f;                     // how hard it falls

    readonly BatLimb legL  = new BatLimb();
    readonly BatLimb legR  = new BatLimb();
    readonly BatLimb armL  = new BatLimb();
    readonly BatLimb armR  = new BatLimb();

    // hanging
    Vector3 spin3;                              // how it's turning, round any axis
    Vector3 shove;                              // whatever is pushing it this moment
    Vector3 wring;                              // and twisting it
    float   turnTo;
    float   lookFor;
    float   stretchIn;
    float   stretch;
    float   sleepFor;
    float   brake;                              // wings thrown open to stop the swing
    float   tuckL;                              // when each wing gets put away
    float   tuckR;
    float   thumbs;                             // how long it leans on its thumbs
    float   leanFor;                            // and how long it means to
    float   shuffleIn;
    float   crowd;                              // how squashed it is
    float   roofY = 1e9f;                       // the rock right over it
    float   leaving;                            // the feet have been told to let go
    float   head;

    // flying
    float   kinkIn;
    Vector3 kink;
    float   round;                              // which way round it circles
    float   flyFor;
    Vector3 goal;
    float   askIn;
    bool    free;                               // outside, and clear of the cave
    Vector3 under;                              // where it starts its throw at the ceiling
    float   underFor;
    Vector3 beetle;                             // something to eat on the floor
    bool    hungry;
    float   hungerIn;

    // the throw
    Vector3 from;
    Vector3 fromVel;
    Vector3 fromFwd;
    Vector3 fromUp;
    Vector3 ahead;                              // the way it was going, flat
    float   T;
    float   hand;                               // which way over it goes
    Vector3 aim;                                // the middle of its two holds
    Vector3 off;                                // how wrong its aim is to begin with
    Vector3 left;                               // and how wrong it still is at the end
    float   late;                               // when it notices
    float   tip;                                // how far back it tips
    float   yaw;                                // how far round it goes
    float   yawAt;
    float   bank;
    Vector3 nose;
    Vector3 back;

    // falling and jumping
    float   fell;
    float   openIn;
    float   uneven;
    Vector3 pullTo;
    float   leap;

    public Bat( BatCave c , Vector3 at , uint seed ) : base( c.wild , at , seed )
    {
        cave   = c;
        limbs  = true;
        span   = 1.35f + .3f * luck;
        speed  = 8.5f + 2f * luck;
        fat    = .55f;
        grip   = 6.5f;
        strong = 75f;
        nerve  = 8f;
        catchRadius = 1.7f;
        round  = dice.Next() < .8f ? 1f : -1f;
        turnTo = dice.Next() * 6.28f;
        flyFor = dice.Range( 5f , 12f );
        hand   = dice.Next() < .5f ? -1f : 1f;
        hungerIn  = dice.Range( 8f , 60f );
        shuffleIn = dice.Range( .5f , 9f );
    }

    void Go( BatAct a ) { act = a; clock = 0f; }

    public void Take( int i ) { spot = i; cave.on[i] = this; }

    void LeaveSpot()
    {
        if ( spot < 0 ) return;
        if ( cave.on[spot] == this ) cave.on[spot] = null;
        spot = -1;
    }

    Vector3 Side() => Vec.Cross( up , fwd );

    // Already there, and asleep.
    public void HangNow()
    {
        Go( BatAct.Hang );
        foldL = 1f; foldR = 1f; beat = 0f;
        sleepFor  = dice.Range( 6f , 60f );
        stretchIn = dice.Range( 0f , 14f );
        lookFor = 0f; leaving = -1f; leanFor = 0f; brake = 0f; thumbs = 0f; tuckL = 0f; tuckR = 0f;
        fwd = new Vector3( 0f , -1f , 0f );
        up  = new Vector3( Mathf.Sin( turnTo ) , 0f , Mathf.Cos( turnTo ) );
        vel   = new Vector3( 0f , 0f , 0f );
        spin3 = new Vector3( 0f , 0f , 0f );
        PickHolds( cave.spots[spot] , Side() );
        legL.on = true; legL.move = 0f; legL.hold = 1f;
        legR.on = true; legR.move = 0f; legR.hold = 1f;
        armL.on = false; armR.on = false; armL.hold = 0f; armR.hold = 0f;
        Vector3 a = ( legL.at + legR.at ) * .5f;
        float   l = LEG * span * .9f;
        float   h = Mathf.Min( legL.at.y , legR.at.y );
        pos = new Vector3( a.x , h - l + HIPZ * span , a.z );
    }

    // Two things to hold, never quite level and never quite the same distance apart.
    void PickHolds( Vector3 near , Vector3 side )
    {
        Vector3 s = Vec.Unit( Vec.Flat( side ) , new Vector3( 1f , 0f , 0f ) );
        Vector3 f = new Vector3( -s.z , 0f , s.x );
        float   g = dice.Range( .05f , .12f );
        legL.at = cave.Grip( near - s * g + f * dice.Range( -.07f , .07f ) );
        legR.at = cave.Grip( near + s * g + f * dice.Range( -.07f , .07f ) );
        if ( ( legL.at - legR.at ).magnitude < .05f ) {
            legL.at -= s * .035f;
            legR.at += s * .035f;
        }
        // on a steep bit the high foot comes down to where both legs reach
        for ( int i = 0; i < 4 && Mathf.Abs( legL.at.y - legR.at.y ) > .13f; i++ ) {
            if ( legL.at.y > legR.at.y ) legL.at = cave.Grip( Vec.Mix( legL.at , legR.at , .45f ) );
            else                         legR.at = cave.Grip( Vec.Mix( legR.at , legL.at , .45f ) );
        }
    }

    public override string Says()
    {
        if ( act == BatAct.Hang ) {
            if ( leaving >= 0f )  return "Unhooking its feet.";
            if ( clock < 1.2f && landed > 0 ) {
                if ( thumbs > 0f && how == BatWay.Four )  return "Flat on its back, all four holding.";
                if ( thumbs > 0f )                        return "Two feet and a thumb.";
                if ( legL.on != legR.on )                 return "One foot has it. Now the other.";
                return "Got it. Swinging.";
            }
            if ( fear > .12f )    return "It has heard you.";
            if ( legL.on != legR.on ) return crowd > .02f ? "Shoving along." : "Moving a foot.";
            if ( crowd > .05f )   return "Squashed in with the others.";
            if ( stretch > .3f )  return "Stretching a wing.";
            if ( lookFor > 0f )   return "Having a look round.";
            return "Asleep, upside down.";
        }
        if ( act == BatAct.Drop )   return clock < openIn ? "Letting go." : "Opening up.";
        if ( act == BatAct.Rise )   return "Flapping up level before it lets go.";
        if ( act == BatAct.Ground ) return clock < .45f ? "Coming down." : "Down after a beetle.";
        if ( act == BatAct.Vault )  return "Vaulting off its wrists.";
        if ( act == BatAct.Flip )   return how == BatWay.Four ? "Belly up to the ceiling." : how == BatWay.Three ? "Half way over." : how == BatWay.Late ? "Over backwards, then round." : "Over sideways, feet first.";
        if ( act == BatAct.Out )    return "Pouring out into the dusk.";
        if ( act == BatAct.Home )   return "Going home to bed.";
        if ( spent )                return "Out of breath.";
        if ( missed > 0 && clock < 2f && spot < 0 && fear < .2f ) return "Missed. Round again.";
        return fear > .3f ? "Up, up, up." : hungry ? "Heard something on the floor." : "Looking for its place.";
    }

    // For anyone who wants to see it now rather than later.
    public bool Settled()  => act == BatAct.Hang && clock > 1.5f && leaving < 0f;
    public void LandNow()  { if ( act == BatAct.Fly ) { flyFor = 0f; hungry = false; fear = 0f; } }
    public void LeaveNow( bool calmly ) { if ( act == BatAct.Hang && leaving < 0f ) LetGo( calmly ); }
    public bool RiseNow()  { if ( act != BatAct.Hang || leaving >= 0f || !CanRise() ) return false; StartRise(); return true; }
    public void FeedNow()  { if ( act == BatAct.Fly && spot < 0 ) { hungerIn = 0f; fear = 0f; } }

    public override void Step( float dt )
    {
        clock += dt;
        NoticeYou( dt );
        if      ( act == BatAct.Hang )   DoHang( dt );
        else if ( act == BatAct.Rise )   DoRise( dt );
        else if ( act == BatAct.Drop )   DoDrop( dt );
        else if ( act == BatAct.Flip )   DoFlip( dt );
        else if ( act == BatAct.Ground ) DoGround( dt );
        else if ( act == BatAct.Vault )  DoVault( dt );
        else                             DoFly( dt );
        Limbs( dt );
    }

    // ── The body on its legs ─────────────────────────────────────────────────────────────────────
    // A stick that weighs something, hung from whatever has hold. Legs and arms are ropes that pull harder the longer they
    // get and then don't get longer at all.
    void Swing( float dt , float drag )
    {
        int   n = Mathf.CeilToInt( dt * 160f );
        if ( clock < 2f || act != BatAct.Hang ) roofY = cave.Grip( pos + fwd * ( .05f * span ) ).y;
        float h = dt / n;
        for ( int i = 0; i < n; i++ ) {
            vel   += ( shove + new Vector3( 0f , -DOWN , 0f ) ) * h;
            spin3 += wring * h;
            vel   = vel * Mathf.Exp( -drag * h );
            spin3 = spin3 * Mathf.Exp( -( drag * 1.3f + .5f ) * h );
            Vector3 p0 = pos;
            Vector3 f0 = fwd;
            Vector3 u0 = up;
            pos += vel * h;
            Twist( spin3 * h );
            for ( int k = 0; k < 2; k++ ) {
                if ( legL.on ) Rope( legL.at , -HIPX , HIPZ , LEG , h );
                if ( legR.on ) Rope( legR.at ,  HIPX , HIPZ , LEG , h );
                if ( armL.on ) Rope( armL.at , -SHOX , SHOZ , ARM , h );
                if ( armR.on ) Rope( armR.at ,  SHOX , SHOZ , ARM , h );
            }
            // not into the ceiling
            float top = legL.on ? legL.at.y : legR.at.y;
            if ( legL.on && legR.on ) top = Mathf.Max( legL.at.y , legR.at.y );
            top = Mathf.Min( top , roofY );
            Under( top - .05f * span , 0f );
            Under( top - .035f * span , .15f );
            Under( top - .04f * span , -.12f );
            vel = ( pos - p0 ) / h;
            spin3 = Turning( f0 , u0 , h );
            float v = vel.magnitude;
            if ( v > 6.5f ) vel = vel * ( 6.5f / v );
            v = spin3.magnitude;
            if ( v > 18f ) spin3 = spin3 * ( 18f / v );
        }
    }

    // What turned f0 and u0 into fwd and up, as a spin.
    Vector3 Turning( Vector3 f0 , Vector3 u0 , float h )
    {
        Vector3 s0 = Vec.Cross( u0 , f0 );
        Vector3 s1 = Side();
        return ( Vec.Cross( f0 , fwd ) + Vec.Cross( u0 , up ) + Vec.Cross( s0 , s1 ) ) * ( .5f / h );
    }

    void Twist( Vector3 by )
    {
        float a = by.magnitude;
        if ( a < .000001f ) return;
        Vector3 x = by / a;
        fwd = Vec.Unit( Vec.Turn( fwd , x , a ) , fwd );
        up  = Vec.Turn( up , x , a );
        up  = Vec.Unit( up - fwd * Vector3.Dot( up , fwd ) , up );
    }

    // How easily it turns: rolling over is quicker than going end over end.
    Vector3 Easy( Vector3 t )
    {
        float   roll = Vector3.Dot( t , fwd );
        float   a    = 1f / ( .075f * span * .075f * span );
        float   b    = 1f / ( .135f * span * .135f * span );
        return ( t - fwd * roll ) * b + fwd * ( roll * a );
    }

    void Rope( Vector3 to , float x , float z , float whole , float h )
    {
        Vector3 r = ( Side() * x + fwd * z ) * span;
        Vector3 d = pos + r - to;
        float   l = d.magnitude;
        if ( l < .0001f ) return;
        Vector3 n = d / l;
        float   give = whole * span * .82f;         // bent a little even at rest
        float   most = whole * span * .975f;
        if ( l < give ) return;
        Vector3 t = Vec.Cross( r , n );
        Vector3 e = Easy( t );
        float   w = 1f + Vector3.Dot( t , e );
        float   k = ( l - give ) / ( w + 1f / ( 520f * h * h ) );
        float   m = ( l - most ) / w;
        if ( m > k ) k = m;
        k = Mathf.Min( k , 9f * h );                // a long reach is hauled in , not snapped in
        pos -= n * k;
        Twist( e * -k );
    }

    void Under( float top , float z )
    {
        Vector3 r = fwd * ( z * span );
        float   d = pos.y + r.y - top;
        if ( d <= 0f ) return;
        Vector3 t = Vec.Cross( r , Vec.up );
        Vector3 e = Easy( t );
        float   k = Mathf.Min( .002f , d ) / ( 1f + Vector3.Dot( t , e ) );
        pos.y -= k;
        Twist( e * -k );
    }

    // ── Hanging ──────────────────────────────────────────────────────────────────────────────────
    void DoHang( float dt )
    {
        shove = new Vector3( 0f , 0f , 0f );
        wring = new Vector3( 0f , 0f , 0f );

        // stirring: the closer the scare, the more it shakes
        float stir = Mathf.Clamp01( fear * 1.6f );
        if ( stir > 0f ) shove += new Vector3( Mathf.Sin( wild.time * 31f + luck * 60f ) , 0f , Mathf.Sin( wild.time * 27f + luck * 90f ) ) * ( stir * 9f );
        // the wind of whoever flies past
        if ( wild.youAreHere && distance < 6f ) shove += Vec.Flat( wild.yourVelocity ) * ( .5f * ( 1f - distance / 6f ) );

        Crowd( dt );
        Feet( dt );
        if ( act != BatAct.Hang ) return;
        Settle( dt , stir );

        // muscles: hips square to its feet, and on one leg it turns to look where it likes
        Vector3 want = legL.on && legR.on ? Vec.Cross( Vec.Unit( Vec.Flat( legR.at - legL.at ) , Side() ) , Vec.up ) : new Vector3( Mathf.Sin( turnTo ) , 0f , Mathf.Cos( turnTo ) );
        float   off1 = Vector3.Dot( Vec.Cross( up , want ) , fwd );
        if ( Vector3.Dot( up , want ) < 0f ) off1 = off1 < 0f ? -1f : 1f;
        wring += fwd * ( ( legL.on && legR.on ? 34f : 20f ) * off1 * Mathf.Clamp01( clock * 2f ) );

        float open = 1f - .5f * ( foldL + foldR );
        Swing( dt , .8f + 5f * open + ( thumbs > 0f ? 6f : 0f ) );

        bool night = wild.dusk > .5f;
        if ( night ) sleepFor = Mathf.Min( sleepFor , 1f + 14f * luck );
        sleepFor -= dt;
        if ( leaving < 0f && ( fear > .5f && clock > .25f || sleepFor < 0f ) ) LetGo( fear <= .5f );
    }

    // What the feet and thumbs are up to.
    void Feet( float dt )
    {
        if ( leaving >= 0f ) {
            // one foot comes unhooked, then the other
            leaving -= dt;
            if ( legL.on && leaving < legL.wait ) { legL.on = false; legL.lost = -9f; }
            if ( legR.on && leaving < legR.wait ) { legR.on = false; legR.lost = -9f; }
            armL.on = false; armR.on = false; thumbs = 0f;
            if ( !legL.on && !legR.on ) Fall();
            return;
        }
        Foot( legL , -HIPX , dt );
        Foot( legR ,  HIPX , dt );
        if ( !legL.on && !legR.on ) {
            // nothing has hold, and it isn't going to
            if ( legL.lost > .12f || legR.lost > .12f ) { missed++; Fall(); }
            return;
        }
        if ( clock < .16f ) { Thumb( armL , -1f ); Thumb( armR , 1f ); }
        if ( thumbs > 0f ) {
            // it drags its thumbs in toward itself until the claws bite, rests, and lets its head down one hand at a time
            thumbs -= dt;
            Vector3 mid = pos + fwd * ( SHOZ * span );
            armL.at = Vec.Mix( armL.at , new Vector3( mid.x , armL.at.y , mid.z ) , Vec.Ease( 1.1f , dt ) );
            armR.at = Vec.Mix( armR.at , new Vector3( mid.x , armR.at.y , mid.z ) , Vec.Ease( 1.1f , dt ) );
            if ( thumbs < armL.wait ) armL.on = false;
            if ( thumbs < armR.wait ) armR.on = false;
            if ( thumbs <= 0f ) { armL.on = false; armR.on = false; }
        }
    }

    void Foot( BatLimb g , float x , float dt )
    {
        if ( g.move > 0f ) {
            // reaching across to somewhere new, a little away from the rock
            g.move = Mathf.Max( 0f , g.move - dt * g.quick );
            float k = 1f - g.move;
            k = k * k * ( 3f - 2f * k );
            g.at = Vec.Mix( g.from , g.to , k ) - Vec.up * ( .07f * Mathf.Sin( k * 3.1416f ) );
            if ( g.move > 0f ) return;
        }
        if ( g.on ) return;
        g.wait -= dt;
        Vector3 hip  = pos + ( Side() * x + fwd * HIPZ ) * span;
        float   away = ( hip - g.at ).magnitude;
        if ( g.wait <= 0f && away < LEG * span * 1.02f ) { g.on = true; g.lost = 0f; return; }
        g.lost += dt;
        // that one's out of reach: feel about for something nearer
        if ( g.lost > .14f && ( legL.on || legR.on ) ) {
            g.lost = 0f;
            Vector3 p = cave.Grip( new Vector3( hip.x , hip.y + .2f , hip.z ) + Side() * ( x * 2.5f ) );
            g.from = g.at; g.to = p; g.move = 1f; g.quick = 9f;
        }
    }

    // Take hold somewhere else with one foot. The other one carries it meanwhile, so the whole bat sways.
    void StepFoot( BatLimb g , Vector3 to , float seconds )
    {
        g.on    = false;
        g.lost  = 0f;
        g.wait  = 0f;
        g.from  = g.at;
        g.to    = cave.Grip( to );
        g.move  = 1f;
        g.quick = 1f / seconds;
    }

    // The others up here. Bodies push, everyone they touch sways, and those that are awake shuffle closer or shove back.
    void Crowd( float dt )
    {
        float   squash = 0f;
        Vector3 lean   = new Vector3( 0f , 0f , 0f );
        Bat     near   = null;
        float   best   = 9f;
        float   fatness = .17f * span;
        foreach ( Bat b in cave.bats ) {
            if ( b == this || b.act != BatAct.Hang ) continue;
            Vector3 d = b.pos - pos;
            float   m = d.x * d.x + d.z * d.z;
            if ( m > 4f || Mathf.Abs( d.y ) > 1.4f ) continue;
            float l = Mathf.Sqrt( m );
            if ( l < best ) { best = l; near = b; }
            // chest to chest, and head to head
            for ( int e = 0; e < 2; e++ ) {
                Vector3 q = e == 0 ? d : d + ( b.fwd * b.span - fwd * span ) * .13f;
                float   r = q.magnitude;
                float   o = fatness + .17f * b.span - r;
                if ( o <= 0f || r < .001f ) continue;
                Vector3 push = q * ( -o * 150f / r );
                push.y *= .3f;
                shove  += push;
                lean   += push;
                squash += o;
                if ( e == 1 ) wring += Easy( Vec.Cross( fwd * ( .13f * span ) , push ) ) * .5f;
            }
        }
        crowd += ( squash - crowd ) * Vec.Ease( 5f , dt );

        shuffleIn -= dt * ( crowd > .06f ? 4f : 1f );
        if ( shuffleIn > 0f || clock < 1.6f || leaving >= 0f || !legL.on || !legR.on || thumbs > 0f || near == null ) return;
        shuffleIn = dice.Range( .22f , .5f );
        Vector3 to   = Vec.Flat( near.pos - pos ) / Mathf.Max( .01f , best );
        Vector3 home = Vec.Flat( cave.spots[spot] - pos );
        float   gap  = best - ( fatness + .17f * near.span );
        if ( crowd > .05f )                        to = Vec.Unit( Vec.Flat( lean ) , to );
        else if ( gap < .05f || best > 1.7f || home.magnitude > .5f || dice.Next() < .1f ) { shuffleIn = dice.Range( 3f , 20f ); return; }
        // the foot that's furthest behind goes first
        bool    l1   = Vector3.Dot( legL.at - legR.at , to ) < 0f;
        BatLimb go   = l1 ? legL : legR;
        BatLimb stay = l1 ? legR : legL;
        Vector3 s    = Side() * ( l1 ? -.07f : .07f );
        StepFoot( go , stay.at + Vec.Flat( s ) + to * dice.Range( .1f , .2f ) , dice.Range( .16f , .3f ) );
    }

    // Wings, head, and putting itself to bed.
    void Settle( float dt , float stir )
    {
        brake -= dt; tuckL -= dt; tuckR -= dt;
        stretchIn -= dt;
        lookFor   -= dt;
        bool quiet = clock > 1.5f && stir < .1f && leaving < 0f;
        if ( stretchIn < 0f && quiet ) {
            stretchIn = dice.Range( 4f , 22f );
            float r = dice.Next();
            if ( r < .35f && crowd < .04f ) { stretch = 1f; hand = dice.Next() < .5f ? -1f : 1f; }
            else if ( r < .6f && legL.on && legR.on && crowd < .06f ) {
                // lets go with one foot and turns right round on the other
                turnTo = Mathf.Atan2( up.x , up.z ) + dice.Range( .7f , 2.2f ) * ( dice.Next() < .5f ? -1f : 1f );
                BatLimb g = dice.Next() < .5f ? legL : legR;
                BatLimb o = g == legL ? legR : legL;
                Vector3 s = new Vector3( Mathf.Cos( turnTo ) , 0f , -Mathf.Sin( turnTo ) ) * ( g == legL ? -.13f : .13f );
                StepFoot( g , o.at + s , dice.Range( .7f , 1.6f ) );
                lookFor = 1.8f;
            }
            else lookFor = dice.Range( .8f , 2.4f );
        }
        stretch = Mathf.Max( 0f , stretch - dt * .8f );
        float open = Mathf.Sin( stretch * 3.14f ) * .75f;
        float hold = 1f - stir * .12f * ( 1f + Mathf.Sin( wild.time * 19f + luck * 40f ) );
        // just caught: both wings out against the swing, then away with one and then the other
        float sway = Mathf.Clamp01( vel.magnitude * .22f - .1f );
        float wantL = tuckL > 0f ? .12f + ( brake > 0f ? 0f : .4f ) : hold - .3f * sway - ( hand < 0f ? open : 0f );
        float wantR = tuckR > 0f ? .12f + ( brake > 0f ? 0f : .4f ) : hold - .3f * sway - ( hand > 0f ? open : 0f );
        if ( armL.on ) wantL = .9f;
        if ( armR.on ) wantR = .9f;
        foldL += ( wantL - foldL ) * Vec.Ease( brake > 0f ? 26f : 8f , dt );
        foldR += ( wantR - foldR ) * Vec.Ease( brake > 0f ? 26f : 8f , dt );
        beat  += -beat * Vec.Ease( 9f , dt );
        lift  += ( ( brake > 0f ? .5f : 0f ) - lift ) * Vec.Ease( 9f , dt );
        // it bends its neck to see the room the right way up
        float see = lookFor > 0f || stir > .05f || clock < 2f && landed > 0 ? 1f : 0f;
        pose += ( see - pose ) * Vec.Ease( 5f , dt );
        head += ( ( see > 0f ? Mathf.Sin( wild.time * ( 1.1f + luck ) + luck * 20f ) * .7f : 0f ) - head ) * Vec.Ease( 4f , dt );
    }

    // ── Letting go ───────────────────────────────────────────────────────────────────────────────
    bool CanRise() => crowd < .03f && legL.on && legR.on && thumbs <= 0f && wild.Clear( pos + new Vector3( 0f , -.4f , 0f ) , Vec.Unit( Vec.Flat( up ) , up ) , fat * .5f , 3f ) > 1.7f;

    void StartRise()
    {
        LeaveSpot();
        Go( BatAct.Rise );
        leap = dice.Range( .42f , .62f );
    }

    void LetGo( bool calmly )
    {
        if ( !calmly ) cave.Alarm( this , 7f );
        // in no hurry and with room to do it: flap up level first, feet still hooked
        if ( calmly && dice.Next() < .4f && CanRise() ) { StartRise(); return; }
        float gap = calmly ? dice.Range( .05f , .22f ) : dice.Range( 0f , .06f );
        float t   = calmly ? dice.Range( .1f , .3f ) : .03f;
        leaving = t + gap;
        bool l1 = dice.Next() < .5f;
        legL.wait = l1 ? gap : 0f;
        legR.wait = l1 ? 0f : gap;
    }

    void Fall()
    {
        LeaveSpot();
        leaving = -1f;
        Go( BatAct.Drop );
        fell    = pos.y;
        flyFor  = dice.Range( 5f , 13f );
        openIn  = dice.Range( .04f , .2f ) + ( fear > .5f ? 0f : .06f );
        uneven  = dice.Range( -.07f , .07f );
        thumbs  = 0f;
        // out of the fall toward its back, which is the way a wing pulls, unless there's a wall there
        Vector3 d = Vec.Unit( Vec.Flat( up ) , Vec.Flat( cave.middle - pos ) );
        Vector3 low = pos + new Vector3( 0f , -1.6f , 0f );
        if ( wild.youAreHere && distance < 7f && Vector3.Dot( wild.you - pos , d ) > 0f ) d = d * -1f;
        if ( wild.Clear( low , d , fat , 6f ) < 4.5f ) {
            float best = 0f;
            for ( int i = 0; i < 8; i++ ) {
                float   a = i * .7854f + luck;
                Vector3 v = new Vector3( Mathf.Sin( a ) , 0f , Mathf.Cos( a ) );
                float   c = wild.Clear( low , v , fat , 7f ) + Vector3.Dot( v , up ) * 1.5f;
                if ( c > best ) { best = c; d = v; }
            }
        }
        pullTo = d;
    }

    // Wings going, feet still holding: the body comes up level under the ceiling, and then it unhooks and is simply flying.
    void DoRise( float dt )
    {
        float k = Vec.Smooth( 0f , leap , clock );
        shove = new Vector3( 0f , 0f , 0f );
        wring = new Vector3( 0f , 0f , 0f );
        Vector3 d = Vec.Unit( Vec.Flat( up ) + Vec.Flat( fwd ) * .6f , ahead );
        if ( clock <= dt * 1.5f ) ahead = Vec.Unit( Vec.Flat( up ) , new Vector3( 0f , 0f , 1f ) );
        d = ahead;
        float stroke = .5f + .5f * Mathf.Cos( phase * 6.283f );
        shove += Vec.up * ( DOWN * ( .35f + .75f * k ) * ( .55f + .9f * stroke ) * Mathf.Clamp01( clock * 7f ) ) + d * ( 7f * k );
        Vector3 f = Vec.Unit( d + Vec.up * ( .5f * k - .25f ) , d );
        wring += Easy( Vec.Cross( fwd , f ) ) * ( .75f * k ) + Vec.Cross( up , Vec.up ) * ( 40f * k );
        foldL += -foldL * Vec.Ease( 13f , dt );
        foldR += -foldR * Vec.Ease( 11f , dt );
        beat  += ( 1f - beat ) * Vec.Ease( 10f , dt );
        lift  += ( .15f - lift ) * Vec.Ease( 8f , dt );
        phase += dt * 7.6f;
        pose  += ( .5f - pose ) * Vec.Ease( 6f , dt );
        if ( legL.on && clock > leap * ( .92f + .12f * luck ) ) { legL.on = false; legL.lost = -9f; }
        if ( legR.on && clock > leap * ( 1.04f - .12f * luck ) ) { legR.on = false; legR.lost = -9f; }
        Swing( dt , 2.2f );
        if ( legL.on || legR.on ) { if ( fear > .6f ) { legL.on = false; legR.on = false; } else return; }
        flyFor = dice.Range( 5f , 13f );
        vel    = Vec.Mix( vel , d * 3.2f + Vec.up * .6f , .5f );
        pull   = new Vector3( 0f , 0f , 0f );
        kinkIn = .5f;
        kink   = d;
        way    = d;
        Go( BatAct.Fly );
    }

    // ── Falling ──────────────────────────────────────────────────────────────────────────────────
    void DoDrop( float dt )
    {
        float far = fell - pos.y;
        bool  low = wild.Room( pos + new Vector3( 0f , -1.6f , 0f ) ) < .7f;
        // the wings come open while it's still falling, one a moment before the other
        float a = Vec.Smooth( openIn , openIn + .2f , clock + uneven + ( low ? .1f : 0f ) );
        float b = Vec.Smooth( openIn , openIn + .2f , clock - uneven + ( low ? .1f : 0f ) );
        foldL += ( Mathf.Min( foldL , 1f - a ) - foldL ) * Vec.Ease( 30f , dt );
        foldR += ( Mathf.Min( foldR , 1f - b ) - foldR ) * Vec.Ease( 30f , dt );
        float open = 1f - .5f * ( foldL + foldR );
        lift += ( .5f * open - lift ) * Vec.Ease( 14f , dt );
        beat += ( .15f * open - beat ) * Vec.Ease( 8f , dt );
        pose += ( .7f - pose ) * Vec.Ease( 5f , dt );

        // still turning however it was turning when it let go, until there's air to hold on to
        Twist( spin3 * dt );
        spin3 = spin3 * Mathf.Exp( -( 1.5f + 16f * open ) * dt );
        float   v = vel.magnitude;
        Vector3 f = Vec.Unit( vel , fwd );
        vel.y -= DOWN * dt;
        // lift goes along its back. It rolls so that its back faces the way out
        Vector3 want = pullTo + Vec.up * .55f;
        want = Vec.Unit( want - f * Vector3.Dot( want , f ) , up );
        float bite = open * open;
        Frame( Vec.Unit( f + want * ( .45f * bite ) , f ) , want , dt , 3f + 11f * bite , 2f + 12f * bite );
        Vector3 l = up - f * Vector3.Dot( up , f );
        vel += l * ( bite * ( 17f + 4.2f * v ) * ( low ? 1.5f : 1f ) * dt );
        vel  = vel * Mathf.Exp( -.35f * open * dt );
        pull = l * ( bite * 30f );
        pos += vel * dt;
        // it starts right up against the rock. Ease away from it, don't jump
        Vector3 p = pos;
        KeepOut();
        Vector3 o = pos - p;
        float   j = o.magnitude;
        if ( j > 2.5f * dt && clock < .5f ) pos = p + o * ( 2.5f * dt / j );
        phase = phase - Mathf.Floor( phase );
        phase += ( .2f - phase ) * Vec.Ease( 6f , dt );      // wings high, ready

        if ( low && open < .6f && far < 1.4f && wild.Room( pos ) < fat * .7f && vel.y < 0f && Belly() ) return;
        if ( open > .8f && vel.y > -Mathf.Abs( .28f * v ) || clock > 1.3f ) {
            Go( BatAct.Fly );
            kinkIn = .45f;
            kink   = Vec.Unit( vel , pullTo );
            way    = kink;
        }
    }

    // ── Flying ───────────────────────────────────────────────────────────────────────────────────
    void DoFly( float dt )
    {
        // a new idea every fraction of a second. This is most of what makes it a bat
        kinkIn -= dt;
        if ( kinkIn <= 0f ) {
            kinkIn = dice.Range( .16f , .62f );
            Vector3 r = new Vector3( dice.Range( -1f , 1f ) , dice.Range( -.75f , .75f ) , dice.Range( -1f , 1f ) );
            kink = r * ( act == BatAct.Out && pos.y > cave.middle.y ? .75f : .95f );
        }

        bool night = wild.dusk > .5f;
        if ( act == BatAct.Fly && night && clock > .8f + 3f * luck && fear < .5f ) { free = false; hungry = false; LeaveSpot(); Go( BatAct.Out ); }
        if ( act == BatAct.Out && !night && clock > 2f + 6f * luck ) Go( BatAct.Home );
        if ( act == BatAct.Fly && !hungry && clock > flyFor && ( fear < .1f || spent ) ) FindPlace();
        if ( act != BatAct.Fly && act != BatAct.Out && act != BatAct.Home ) return;
        hungerIn -= dt;
        if ( act == BatAct.Fly && spot < 0 && hungerIn < 0f && fear < .05f && !night ) FindBeetle();

        askIn -= dt;
        Vector3 to;
        float   calm = 1f;
        if ( act == BatAct.Fly && spot >= 0 ) {
            // to where it can throw itself at its spot from. Which side and how fast is different every time
            if ( cave.on[spot] != this ) { spot = -1; return; }
            Vector3 d = under - pos;
            float   l = d.magnitude;
            underFor += dt;
            to = d / Mathf.Max( .5f , l ) * ( speed * Vec.Lerp( .62f , 1f , l / 6f ) ) + kink * ( speed * Vec.Lerp( .08f , .6f , l / 8f ) );
            Vector3 g = cave.spots[spot] - pos;
            if ( l < 1.1f + .35f * luck || underFor > 1f && g.magnitude < 3.4f && g.y > 1.1f && Vector3.Dot( g , vel ) > 0f ) { StartFlip(); return; }
            if ( underFor > 7f ) { LeaveSpot(); flyFor = clock + dice.Range( .5f , 3f ); return; }
        } else if ( act == BatAct.Fly && hungry ) {
            Vector3 d = beetle + new Vector3( 0f , 1.0f , 0f ) - pos;
            float   l = d.magnitude;
            underFor += dt;
            to   = d / Mathf.Max( .5f , l ) * ( speed * Vec.Lerp( .3f , 1f , l / 7f ) ) + kink * ( speed * Vec.Lerp( .06f , .5f , l / 8f ) );
            calm = Vec.Lerp( .7f , 1f , l / 3f );
            if ( fear > .1f || underFor > 9f ) hungry = false;
            else if ( l < .8f ) { StartDown(); return; }
        } else if ( act == BatAct.Fly ) to = Circle();
        else                            to = Travel( dt );

        if ( fear > .5f && wild.youAreHere && distance < 14f ) to += Vec.Unit( pos - wild.you , Vec.up ) * ( speed * .9f );
        if ( Jink( 9f , .16f ) ) { kinkIn = .4f; kink = Vec.Unit( vel , kink ); }

        to = Around( to , dt , .55f );
        // each downstroke heaves the body up a little
        to.y += Mathf.Sin( phase * 6.283f ) * 1.6f;
        float hurry = fear > .5f ? 1.25f : 1f;
        Move( to * hurry , dt , 1f );
        Lean( dt , 9f , 13f , 11f );

        phase += dt * ( 6.2f + 1.4f * luck ) * ( .85f + .3f * hurry );
        beat  += ( 1f - beat ) * Vec.Ease( 9f , dt );
        lift  += -lift * Vec.Ease( 7f , dt );
        pose  += -pose * Vec.Ease( 6f , dt );
        // hard turns pull the inside wing in, as in the film
        float turn = Vector3.Dot( pull , Vec.Cross( up , fwd ) ) / 60f;
        foldL += ( Mathf.Clamp( -turn , 0f , .55f ) - foldL ) * Vec.Ease( 12f , dt );
        foldR += ( Mathf.Clamp( turn , 0f , .55f ) - foldR ) * Vec.Ease( 12f , dt );
        spin3 = spin3 * calm;
    }

    Vector3 Circle()
    {
        Vector3 c = pos - cave.middle;
        float   r = Mathf.Max( .5f , Vec.Flat( c ).magnitude );
        float   R = cave.round * ( .55f + .5f * luck );
        Vector3 o = Vec.Flat( c ) / r;
        Vector3 t = new Vector3( o.z , 0f , -o.x ) * round;
        Vector3 v = t + o * ( ( R - r ) / R * 1.4f );
        v.y = ( cave.middle.y + ( luck - .5f ) * cave.round * .7f + Mathf.Sin( wild.time * .9f + luck * 30f ) * 1.2f - pos.y ) * .3f;
        return ( Vec.Unit( v , fwd ) + kink * .85f ) * speed;
    }

    Vector3 Travel( float dt )
    {
        bool out1 = act == BatAct.Out;
        if ( askIn <= 0f ) {
            askIn = .16f;
            AirWay w = out1 ? cave.wayOut : cave.wayIn;
            if ( !out1 || !free ) goal = w.Next( pos , 8f );
            if ( free && out1 || ( goal - pos ).magnitude < 1.2f || w.Left( pos ) < 3f ) {
                if ( !out1 ) { Go( BatAct.Fly ); flyFor = dice.Range( 1f , 6f ); goal = cave.middle; }
                else {
                    free = true;
                    // out in the open: up in a loose spiral, then off over the water after moths
                    Vector3 c = pos - cave.field;
                    float   r = Mathf.Max( 1f , Vec.Flat( c ).magnitude );
                    float   R = 9f + 12f * luck;
                    Vector3 o = Vec.Flat( c ) / r;
                    Vector3 v = new Vector3( o.z , 0f , -o.x ) * round + o * ( ( R - r ) / R );
                    v.y  = ( cave.field.y + ( luck - .5f ) * 9f - pos.y ) * .12f;
                    goal = pos + Vec.Unit( v , fwd ) * 7f;
                }
            }
        }
        return ( Vec.Unit( goal - pos , fwd ) + kink * ( out1 && pos.y > cave.door.y ? .8f : .45f ) ) * ( speed * 1.1f );
    }

    // ── Landing on a ceiling ─────────────────────────────────────────────────────────────────────
    void FindPlace()
    {
        if ( spot >= 0 ) return;
        // a free one near, and not right by you. Beside somebody is nicer
        int   best = -1;
        float s    = 1e9f;
        for ( int i = 0; i < cave.spots.Count; i++ ) {
            if ( cave.on[i] != null ) continue;
            Vector3 p = cave.spots[i];
            float   d = ( p - pos ).magnitude + dice.Next() * 6f;
            if ( wild.youAreHere && !spent && ( p - wild.you ).magnitude < nerve * 1.3f ) d += 40f;
            foreach ( Bat b in cave.bats ) if ( b.act == BatAct.Hang && ( b.pos - p ).sqrMagnitude < 3f ) { d -= 2.5f; break; }
            if ( d < s ) { s = d; best = i; }
        }
        if ( best < 0 || s > 40f ) { flyFor = clock + 3f; return; }
        Take( best );
        underFor = 0f;
        // Come up at it from this side, more or less, and from further out when it's going fast
        Vector3 at = cave.spots[best];
        for ( int i = 0; i < 6; i++ ) {
            Vector3 d = Vec.Unit( Vec.Flat( at - pos ) , Vec.Flat( fwd ) );
            float   a = dice.Range( -1f , 1f ) * ( .5f + .5f * i );
            d = d * Mathf.Cos( a ) + new Vector3( d.z , 0f , -d.x ) * Mathf.Sin( a );
            under = at - d * dice.Range( .7f , 2.1f ) - Vec.up * dice.Range( 1.5f , 2.5f );
            if ( wild.Room( under ) > .75f && wild.Clear( under , Vec.Unit( at - under , Vec.up ) , .3f , 1.6f ) > 1.1f ) return;
        }
        under = at - Vec.up * 2.2f;
    }

    void StartFlip()
    {
        Go( BatAct.Flip );
        from    = pos;
        fromVel = vel;
        fromFwd = fwd;
        fromUp  = up;
        Vector3 at = cave.spots[spot];
        ahead   = Vec.Unit( Vec.Flat( vel ) + Vec.Flat( at - pos ) * 1.5f , Vec.Flat( fwd ) );
        ahead   = Vec.Unit( ahead , new Vector3( 0f , 0f , 1f ) );
        float v = vel.magnitude;
        // everyone has a way they like, and doesn't always get it
        float r = dice.Next();
        float w = r < .68f ? luck * 7.3f - Mathf.Floor( luck * 7.3f ) : dice.Next();
        how = w < .4f ? BatWay.Two : w < .58f ? BatWay.Late : w < .78f ? BatWay.Three : BatWay.Four;
        if ( v > speed * 1.05f && dice.Next() < .5f ) how = BatWay.Four;

        // who's already up there? Go over on the empty side
        Vector3 side = Vec.Cross( Vec.up , ahead );
        float   push = 0f;
        foreach ( Bat b in cave.bats ) {
            if ( b == this || b.act != BatAct.Hang ) continue;
            Vector3 d = b.pos - at;
            float   m = d.x * d.x + d.z * d.z;
            if ( m < 2.5f ) push += Vector3.Dot( d , side ) / ( .3f + m );
        }
        if ( Mathf.Abs( push ) > .12f ) hand = push > 0f ? -1f : 1f;
        else if ( dice.Next() < .3f )   hand = -hand;
        if ( Mathf.Abs( push ) > 1f && how == BatWay.Four ) how = BatWay.Two;

        T     = Mathf.Clamp( 1.75f * ( at - pos ).magnitude / ( v + 2.5f ) , .4f , .72f ) * dice.Range( .92f , 1.1f );
        yawAt = dice.Range( .3f , .42f );
        bank  = dice.Range( -.15f , .4f );
        if      ( how == BatWay.Two )   { tip = dice.Range( .95f , 1.35f ); yaw = dice.Range( 2.7f , 3.4f ); }
        else if ( how == BatWay.Late )  { tip = dice.Range( 1.75f , 2.1f ); yaw = dice.Range( 2.3f , 2.9f ); yawAt = dice.Range( .5f , .6f ); }
        else if ( how == BatWay.Three ) { tip = dice.Range( 1.35f , 1.8f ); yaw = dice.Range( 1.7f , 2.2f ); }
        else                            { tip = dice.Range( 2.7f , 3.0f ); yaw = dice.Range( -.2f , .2f ); bank = dice.Range( -.12f , .12f ); }

        // how it'll be when it gets there says where its feet will be
        Pose1( 1f );
        PickHolds( at , Vec.Cross( back , nose ) );
        aim  = ( legL.at + legR.at ) * .5f;
        // it aims at where it thinks the spot is, sees better on the way, and is still a little out when it arrives
        float   e = dice.Range( .1f , .5f ) * ( .6f + .07f * v );
        off  = side * ( e * ( dice.Next() < .5f ? -1f : 1f ) ) - ahead * dice.Range( -.2f , .25f ) - Vec.up * dice.Range( 0f , .15f );
        float   m1 = dice.Next();
        float   miss = m1 < .06f ? dice.Range( .28f , .5f ) : m1 < .4f ? dice.Range( .06f , .16f ) : dice.Range( 0f , .06f );
        float   an = dice.Range( 0f , 6.283f );
        left = new Vector3( Mathf.Sin( an ) , -.35f , Mathf.Cos( an ) ) * miss;
        late = dice.Range( .28f , .55f );
        // a little out is nothing: feet take what's under them when they get there
        if ( miss < .25f ) {
            legL.at = cave.Grip( legL.at + Vec.Flat( left ) * .85f );
            legR.at = cave.Grip( legR.at + Vec.Flat( left ) * .85f );
        }
        legL.on = false; legR.on = false; armL.on = false; armR.on = false;
        legL.move = 0f; legR.move = 0f; legL.lost = 0f; legR.lost = 0f;
        // the foot on the outside of the turn gets there first
        float   gap = dice.Next() < .3f ? dice.Range( .1f , .3f ) : dice.Range( .01f , .07f );
        bool    l1  = hand > 0f;
        legL.wait = l1 ? 0f : gap;
        legR.wait = l1 ? gap : 0f;
    }

    // Which way it faces, s of the way through: nose up, then round in the plane of its wings.
    void Pose1( float s )
    {
        float t = tip * ( .62f * Vec.Smooth( 0f , .5f , s ) + .38f * Vec.Smooth( .4f , 1f , s ) );
        nose = ahead * Mathf.Cos( t ) + Vec.up * Mathf.Sin( t );
        back = Vec.up * Mathf.Cos( t ) - ahead * Mathf.Sin( t );
        nose = Vec.Turn( nose , back , yaw * hand * Vec.Smooth( yawAt , 1.02f , s ) );
        back = Vec.Turn( back , nose , bank * hand * Mathf.Sin( 3.1416f * Mathf.Clamp01( s ) ) );
    }

    void DoFlip( float dt )
    {
        float   k   = Mathf.Min( 1f , clock / T );
        Vector3 was = pos;
        Vector3 f0  = fwd;
        Vector3 u0  = up;

        Pose1( k );
        float   start = Vec.Smooth( 0f , .28f , k );
        Vector3 f = Vec.Mix( fromFwd , nose , start );
        Vector3 u = Vec.Mix( fromUp , back , start );
        fwd = Vec.Unit( f , fwd );
        up  = Vec.Unit( u - fwd * Vector3.Dot( u , fwd ) , up );

        // the hips have to end up a bent leg's length under the holds, whatever way the body is facing by then
        Vector3 end = aim + off * ( 1f - Vec.Smooth( late , late + .42f , k ) ) + left - Vec.up * ( LEG * span * ( how == BatWay.Four ? .5f : .74f ) );
        Vector3 f1  = fwd;
        Vector3 b1  = up;
        float   nose0 = fwd.y;
        Pose1( 1f );
        end = end - nose * ( HIPZ * span );
        Vector3 into = ahead * ( how == BatWay.Four ? 1.1f : 1.7f + .1f * fromVel.magnitude ) + Vec.up * ( how == BatWay.Four ? 1.9f : .7f );
        Vector3 p = Curve( from , fromVel , end , into , k , T );
        if ( clock > T ) p = was + ( vel + new Vector3( 0f , -DOWN * dt , 0f ) ) * dt;
        // the roof comes down to meet it in places: slide along under it
        float roof = cave.Grip( p ).y - .085f * span - ( how == BatWay.Four ? .03f : .1f ) * span * Mathf.Abs( nose0 );
        if ( p.y > roof && p.y < roof + 1.2f ) p.y = Mathf.Max( roof , Mathf.Min( p.y , was.y ) - 3f * dt );
        // and nothing it does takes it faster than a bat goes
        float gone = ( p - was ).magnitude;
        if ( gone > 12f * dt ) p = was + ( p - was ) * ( 12f * dt / gone );
        pos = p;
        fwd = f1; up = b1;
        vel = ( pos - was ) / Mathf.Max( .0001f , dt );
        spin3 = Turning( f0 , u0 , Mathf.Max( .0001f , dt ) );

        // even beats on the way up. Then one wing in, one wing out: that's what turns it over
        float   one  = Vec.Smooth( yawAt - .12f , yawAt + .14f , k ) * ( 1f - Vec.Smooth( .84f , 1f , k ) );
        float   fix  = ( Vec.Smooth( late , late + .12f , k ) - Vec.Smooth( late + .25f , late + .42f , k ) ) * Mathf.Clamp( off.magnitude * 1.3f , 0f , .6f );
        float   lean = Vector3.Dot( off , Vec.Cross( up , fwd ) ) > 0f ? 1f : -1f;
        float   inn  = how == BatWay.Four ? .72f * Vec.Smooth( .55f , .95f , k ) : .85f * one;
        float   oth  = how == BatWay.Four ? inn : .22f * one;
        float   wl   = ( hand < 0f ? inn : oth ) + ( lean < 0f ? fix : 0f );
        float   wr   = ( hand > 0f ? inn : oth ) + ( lean > 0f ? fix : 0f );
        foldL += ( Mathf.Clamp01( wl ) - foldL ) * Vec.Ease( 24f , dt );
        foldR += ( Mathf.Clamp01( wr ) - foldR ) * Vec.Ease( 24f , dt );
        float   work = 1f - .75f * Vec.Smooth( yawAt + .1f , .8f , k );
        beat  += ( work - beat ) * Vec.Ease( 16f , dt );
        lift  += ( .4f * one - lift ) * Vec.Ease( 14f , dt );
        pose  += ( 1f - pose ) * Vec.Ease( 7f , dt );
        phase += dt * ( 7.4f - 2f * k );

        if ( fear > .6f && k < .5f ) { LeaveSpot(); Go( BatAct.Fly ); return; }
        if ( k < .78f ) return;
        if ( how == BatWay.Four || how == BatWay.Three ) ReachUp();
        legL.wait -= dt; legR.wait -= dt;
        bool a = Reaches( legL , -HIPX );
        bool b = Reaches( legR ,  HIPX );
        if ( a || b ) { Caught( a , b ); return; }
        if ( clock < T * 1.05f + .03f ) return;
        // not this time
        missed++;
        Fall();
        openIn = .02f;
    }

    bool Reaches( BatLimb g , float x )
    {
        Vector3 hip = pos + ( Side() * x + fwd * HIPZ ) * span;
        return g.wait <= 0f && ( hip - g.at ).magnitude < LEG * span * .96f;
    }

    // Thumbs to the ceiling, out in front of the shoulders.
    void ReachUp()
    {
        Vector3 s = Side();
        Vector3 m = pos + fwd * ( SHOZ * span );
        float   o = .15f * span;
        if ( armL.move <= 0f ) { armL.at = cave.Grip( new Vector3( m.x , aim.y , m.z ) + Vec.Flat( s ) * -o + Vec.Flat( fwd ) * dice.Range( .02f , .12f ) ); armL.move = 1f; }
        if ( armR.move <= 0f ) { armR.at = cave.Grip( new Vector3( m.x , aim.y , m.z ) + Vec.Flat( s ) *  o + Vec.Flat( fwd ) * dice.Range( .02f , .12f ) ); armR.move = 1f; }
    }

    // A foot has it. From here on it's a weight on a leg.
    void Caught( bool a , bool b )
    {
        landed++;
        Go( BatAct.Hang );
        legL.on = a; legR.on = b;
        legL.lost = 0f; legR.lost = 0f;
        leaving = -1f;
        thumbs  = 0f;
        leanFor = how == BatWay.Four ? dice.Range( .3f , .9f ) : how == BatWay.Three ? dice.Range( .15f , .5f ) : 0f;
        armL.wait = dice.Next() < .5f ? 0f : dice.Range( .04f , .16f );
        armR.wait = armL.wait > 0f ? 0f : dice.Range( .04f , .16f );
        Thumb( armL , -1f );
        Thumb( armR ,  1f );
        armL.move = 0f; armR.move = 0f;
        float m = spin3.magnitude;
        if ( m > 16f ) spin3 = spin3 * ( 16f / m );
        brake = how == BatWay.Four ? 0f : dice.Range( .08f , .2f );
        tuckL = brake + dice.Range( .05f , .7f );
        tuckR = brake + dice.Range( .05f , .7f );
        turnTo = Mathf.Atan2( up.x , up.z );
        stretch   = 0f;
        stretchIn = dice.Range( 3f , 9f );
        sleepFor  = dice.Range( 14f , 70f );
        shuffleIn = dice.Range( 1.2f , 3.5f );
        lookFor   = dice.Range( 1f , 3f );
        breath    = 1f;
        spent     = false;
        wild.Show( Mark.Dust , a ? legL.at : legR.at , new Vector3( 0f , -.6f , 0f ) , how == BatWay.Four ? .8f : .45f );
        // whoever was asleep there knows about it
        foreach ( Bat o in cave.bats ) {
            if ( o == this || o.act != BatAct.Hang ) continue;
            Vector3 d = o.pos - pos;
            float   l = d.magnitude;
            if ( l < 1f ) o.Bump( d * ( ( 1f - l ) * 2.4f / Mathf.Max( .1f , l ) ) );
        }
    }

    // A thumb gets there with the feet, or just after them, or not at all.
    void Thumb( BatLimb g , float x )
    {
        if ( g.on || leanFor <= 0f || how == BatWay.Three && x * hand < 0f ) return;
        if ( ( pos + ( Side() * ( x * SHOX ) + fwd * SHOZ ) * span - g.at ).magnitude > ARM * span * 1.02f ) return;
        g.on   = true;
        thumbs = leanFor;
    }

    public void Bump( Vector3 by )
    {
        vel     += by;
        lookFor  = Mathf.Max( lookFor , 1.2f );
        shuffleIn = Mathf.Min( shuffleIn , .5f );
    }

    // ── Down, and up again off its wrists ────────────────────────────────────────────────────────
    void FindBeetle()
    {
        hungerIn = dice.Range( 25f , 90f );
        for ( int i = 0; i < 8; i++ ) {
            float   a = dice.Range( 0f , 6.283f );
            float   r = cave.round * dice.Range( .1f , .8f );
            Vector3 p = cave.middle + new Vector3( Mathf.Sin( a ) * r , 0f , Mathf.Cos( a ) * r );
            if ( wild.Room( p ) < 1f ) continue;
            Vector3 g = cave.Floor( p );
            if ( g.y < wild.Sea( g.x , g.z ) + .3f || wild.Room( g + new Vector3( 0f , 1.3f , 0f ) ) < .9f || wild.Away( g + new Vector3( 0f , .3f , 0f ) ).y < .8f ) continue;
            if ( wild.youAreHere && ( g - wild.you ).magnitude < nerve * 1.5f ) continue;
            beetle   = g;
            hungry   = true;
            underFor = 0f;
            return;
        }
    }

    void StartDown()
    {
        Go( BatAct.Ground );
        hungry  = false;
        from    = pos;
        fromVel = vel;
        fromFwd = fwd;
        fromUp  = up;
        ahead   = Vec.Unit( Vec.Flat( vel ) , new Vector3( 0f , 0f , 1f ) );
        aim     = beetle;
        T       = dice.Range( .34f , .5f );
        flyFor  = T + dice.Range( .7f , 2.6f );
        leap    = 0f;
        uneven  = 0f;
        Plant( armL , -1f , .13f , true ); Plant( armR , 1f , .13f , true );
        Plant( legL , -1f , -.15f , true ); Plant( legR , 1f , -.15f , true );
    }

    // It fell too near the floor to do anything about it.
    bool Belly()
    {
        Vector3 g = cave.Floor( pos );
        if ( Mathf.Abs( pos.y - g.y ) > .9f || g.y < wild.Sea( g.x , g.z ) + .1f ) return false;
        beetle = g;
        StartDown();
        T = .12f;
        wild.Show( Mark.Dust , beetle , new Vector3( 0f , .5f , 0f ) , 1f );
        return true;
    }

    void Plant( BatLimb g , float s , float z , bool now )
    {
        Vector3 side = Vec.Cross( Vec.up , ahead );
        Vector3 p    = cave.Floor( aim + side * ( s * ( z > 0f ? .15f : .085f ) * span ) + ahead * ( z * span + dice.Range( -.03f , .03f ) ) + Vec.up * .35f );
        if ( now ) { g.at = p; g.move = 0f; return; }
        g.from = g.at; g.to = p; g.move = 1f; g.quick = dice.Range( 6f , 9f );
    }

    void DoGround( float dt )
    {
        float   high = .1f * span;
        float   k    = Mathf.Min( 1f , clock / T );
        Vector3 was  = pos;
        // creeping: opposite hand and foot together, body rolling from side to side
        if ( k >= 1f && clock > T + .25f && flyFor - clock > .5f ) {
            uneven += dt * 3.4f;
            if ( leap <= 0f ) leap = 1f;
            float turn = Mathf.Sin( wild.time * 1.3f + luck * 40f ) * 1.4f * dt;
            ahead = Vec.Unit( Vec.Turn( ahead , Vec.up , turn ) , ahead );
            aim  += ahead * ( .32f * dt );
            Vector3 g = cave.Floor( aim + Vec.up * .35f );
            if ( Mathf.Abs( g.y - aim.y ) < .25f ) aim = g; else ahead = ahead * -1f;
            if ( uneven > 1f ) {
                uneven -= 1f;
                leap = -leap;
                if ( leap > 0f ) { Plant( armL , -1f , .17f , false ); Plant( legR , 1f , -.12f , false ); }
                else             { Plant( armR , 1f , .17f , false );  Plant( legL , -1f , -.12f , false ); }
            }
        }
        Crawl( armL , dt ); Crawl( armR , dt ); Crawl( legL , dt ); Crawl( legR , dt );
        Vector3 rest = aim + Vec.up * high;
        pos = k < 1f ? Curve( from , fromVel , rest , new Vector3( 0f , -.6f , 0f ) , k , T ) : Vec.Mix( pos , rest , Vec.Ease( 14f , dt ) );
        vel = ( pos - was ) / Mathf.Max( .0001f , dt );

        // chewing, and listening
        float   nod = k < 1f ? .5f * ( 1f - k ) : .12f + .05f * Mathf.Sin( wild.time * 9f + luck * 30f );
        Vector3 f   = Vec.Unit( ahead + Vec.up * nod , ahead );
        Vector3 r   = Vec.Cross( Vec.up , ahead );
        Vector3 u   = Vec.up + r * ( leap * .1f * Mathf.Sin( uneven * 3.1416f ) );
        Frame( f , u , dt , 14f , 14f );
        spin3 = new Vector3( 0f , 0f , 0f );

        float shut = Vec.Smooth( .75f , 1.25f , clock / T );
        foldL += ( shut - foldL ) * Vec.Ease( 16f , dt );
        foldR += ( shut - foldR ) * Vec.Ease( 14f , dt );
        beat  += ( ( 1f - shut ) * .9f - beat ) * Vec.Ease( 12f , dt );
        lift  += ( .5f * ( 1f - shut ) - lift ) * Vec.Ease( 10f , dt );
        phase += dt * 9f * ( 1f - shut );
        pose  += ( .55f - pose ) * Vec.Ease( 6f , dt );
        head  += ( Mathf.Sin( wild.time * 2.3f + luck * 30f ) * .6f - head ) * Vec.Ease( 5f , dt );
        if ( k >= 1f && clock - dt < T ) wild.Show( Mark.Dust , aim , new Vector3( 0f , .3f , 0f ) , .4f );
        if ( k >= 1f && ( clock > flyFor || fear > .3f ) ) StartVault();
    }

    void Crawl( BatLimb g , float dt )
    {
        if ( g.move <= 0f ) return;
        g.move = Mathf.Max( 0f , g.move - dt * g.quick );
        float k = 1f - g.move;
        g.at = Vec.Mix( g.from , g.to , k * k * ( 3f - 2f * k ) ) + Vec.up * ( .06f * Mathf.Sin( k * 3.1416f ) );
    }

    void StartVault()
    {
        Go( BatAct.Vault );
        vaulted++;
        from   = pos;
        T      = dice.Range( .09f , .15f ) * ( fear > .3f ? .6f : 1f );      // the dip
        leap   = dice.Range( .055f , .07f );                                // the push
        tip    = dice.Range( 1.2f , 1.42f );                                // nearly straight up
        yaw    = dice.Range( 6.2f , 7.8f );                                 // how fast it leaves
        bank   = dice.Range( .15f , .5f );
        // away from whoever's coming, or wherever there's room
        Vector3 d = ahead;
        if ( wild.youAreHere && distance < 10f ) d = Vec.Unit( Vec.Flat( pos - wild.you ) , ahead );
        if ( wild.Clear( pos + Vec.up * .8f , Vec.Unit( d + Vec.up * .6f , d ) , fat , 5f ) < 3.5f ) d = Vec.Unit( Vec.Flat( cave.middle - pos ) , d );
        pullTo = d;
    }

    void DoVault( float dt )
    {
        Vector3 go = pullTo * Mathf.Cos( tip ) + Vec.up * Mathf.Sin( tip );
        if ( clock < T ) {
            // down onto its wrists first
            float k = Vec.Smooth( 0f , T , clock );
            Vector3 was = pos;
            pos = from - Vec.up * ( .045f * span * k ) + ahead * ( .03f * span * k );
            vel = ( pos - was ) / Mathf.Max( .0001f , dt );
            Frame( Vec.Unit( ahead - Vec.up * bank , ahead ) , Vec.up , dt , 16f , 10f );
            foldL += ( 1f - foldL ) * Vec.Ease( 20f , dt );
            foldR += ( 1f - foldR ) * Vec.Ease( 20f , dt );
            beat  += -beat * Vec.Ease( 20f , dt );
            return;
        }
        float t = clock - T;
        if ( t < leap ) {
            // the arms do it all. The feet come off first
            vel = Vec.Mix( vel , go * yaw , Vec.Ease( 42f , dt ) );
            pos += vel * dt;
            Frame( Vec.Unit( ahead + Vec.up * ( 1.1f * t / leap ) , ahead ) , Vec.up - ahead * .4f , dt , 26f , 20f );
            lift += ( .3f - lift ) * Vec.Ease( 20f , dt );
            return;
        }
        if ( t - dt < leap ) { phase = .02f; wild.Show( Mark.Dust , aim , new Vector3( 0f , .8f , 0f ) , .6f ); }
        // in the air: wings snap up, then a short first beat and a longer one after it
        float a = t - leap;
        vel.y -= DOWN * dt * ( a < .12f ? 1f : .35f );
        vel   += pullTo * ( 11f * dt * Vec.Smooth( .08f , .25f , a ) );
        pos   += vel * dt;
        KeepOut();
        float up1 = Vec.Smooth( .0f , .07f , a );
        foldL += ( .75f * ( 1f - up1 ) - foldL ) * Vec.Ease( 34f , dt );
        foldR += ( .75f * ( 1f - up1 ) - foldR ) * Vec.Ease( 30f , dt );
        lift  += ( .75f * ( 1f - Vec.Smooth( .1f , .24f , a ) ) - lift ) * Vec.Ease( 26f , dt );
        beat  += ( Vec.Smooth( .05f , .34f , a ) - beat ) * Vec.Ease( 22f , dt );
        phase += dt * ( a < .07f ? 2.6f : 7.6f );
        pull   = Vec.up * 20f;
        Frame( Vec.Unit( vel + pullTo * 3f , go ) , Vec.up - pullTo * .3f , dt , 12f , 12f );
        if ( a < .34f ) return;
        Go( BatAct.Fly );
        flyFor = dice.Range( 4f , 12f );
        kinkIn = .3f;
        kink   = Vec.Unit( pullTo + Vec.up * .8f , pullTo );
        way    = kink;
    }

    // ── Telling the drawing where its hands and feet are ─────────────────────────────────────────
    void Limbs( float dt )
    {
        Vector3 s = Side();
        float legs = 0f;                        // how much the feet are reaching for something
        float arms = 0f;
        if ( act == BatAct.Hang || act == BatAct.Rise ) legs = 1f;
        // they come up out of the slipstream, tuck, and go for it with the toes spread
        if ( act == BatAct.Flip )   { float k = clock / T; legs = Vec.Smooth( .42f , .8f , k ); arms = how == BatWay.Four ? Vec.Smooth( .72f , .95f , k ) : 0f; }
        if ( act == BatAct.Ground ) { legs = Vec.Smooth( .4f , 1f , clock / T ); arms = legs; }
        if ( act == BatAct.Vault )  { legs = clock < T + leap * .45f ? 1f : 0f; arms = clock < T + leap ? 1f : 0f; }
        float ll = legs;
        float lr = legs;
        if ( ( act == BatAct.Hang || act == BatAct.Rise ) && legL.lost < -1f ) ll = 0f;
        if ( ( act == BatAct.Hang || act == BatAct.Rise ) && legR.lost < -1f ) lr = 0f;
        float quick = act == BatAct.Drop || act == BatAct.Vault ? 16f : 30f;
        bool  floor = act == BatAct.Ground || act == BatAct.Vault;
        legL.hold += ( ( legL.on || floor ? ll : ll * .9f ) - legL.hold ) * Vec.Ease( legL.on ? 60f : quick , dt );
        legR.hold += ( ( legR.on || floor ? lr : lr * .9f ) - legR.hold ) * Vec.Ease( legR.on ? 60f : quick , dt );
        float al = armL.on ? 1f : arms;
        float ar = armR.on ? 1f : arms;
        armL.hold += ( al - armL.hold ) * Vec.Ease( al > armL.hold ? 40f : act == BatAct.Vault ? 60f : 9f , dt );
        armR.hold += ( ar - armR.hold ) * Vec.Ease( ar > armR.hold ? 40f : act == BatAct.Vault ? 60f : 9f , dt );
        footL = In( legL.at , s ); footR = In( legR.at , s );
        handL = In( armL.at , s ); handR = In( armR.at , s );
        footHoldL = legL.hold; footHoldR = legR.hold;
        handHoldL = armL.hold; handHoldR = armR.hold;
        turning = act == BatAct.Hang || act == BatAct.Ground ? head : turning * Mathf.Exp( -8f * dt );
    }

    public float turning;                       // the head, by itself. Goes where a swallow's look goes

    Vector3 In( Vector3 p , Vector3 s )
    {
        Vector3 d = ( p - pos ) / span;
        return new Vector3( Vector3.Dot( d , s ) , Vector3.Dot( d , up ) , Vector3.Dot( d , fwd ) );
    }
}
}
