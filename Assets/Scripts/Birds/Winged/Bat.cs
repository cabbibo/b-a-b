using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Bats. They hang from the ceiling by their feet, wrapped in their wings. Come close and they stir, and then one
// lets go: it falls head first, opens its wings, and swoops out of the fall. The rest hear it.
//
// From film of real ones ( Brown University's falling bats, and a tunnel full of them ): the path is never smooth
// for longer than half a second. They land by throwing themselves at the ceiling: nose up, one wing pulled in,
// a cartwheel, feet first, and then they swing until it dies down.

public enum BatAct { Hang , Drop , Fly , Out , Home , Flip }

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
    public BatAct  act = BatAct.Fly;
    public int     spot = -1;

    const float HANG = .55f;                    // feet to middle

    Vector3 foot;
    float   swingX;                             // it hangs like a pendulum
    float   swingZ;
    float   swingVX;
    float   swingVZ;
    float   turnTo;
    float   facing;
    float   stretchIn;
    float   stretch;
    float   sleepFor;
    float   kinkIn;
    Vector3 kink;
    float   spin;                               // which way round it circles
    float   flyFor;
    Vector3 from;                               // the flip
    Vector3 fromVel;
    Vector3 fromFwd;
    Vector3 fromUp;
    float   T;
    float   hand;                               // which wing it pulls in
    Vector3 goal;
    float   askIn;
    float   fell;
    bool    free;                               // outside, and clear of the cave

    public Bat( BatCave c , Vector3 at , uint seed ) : base( c.wild , at , seed )
    {
        cave   = c;
        span   = 1.35f + .3f * luck;
        speed  = 8.5f + 2f * luck;
        fat    = .55f;
        grip   = 6.5f;
        strong = 75f;
        nerve  = 8f;
        catchRadius = 1.7f;
        spin   = dice.Next() < .8f ? 1f : -1f;
        facing = dice.Next() * 6.28f;
        turnTo = facing;
        flyFor = dice.Range( 5f , 12f );
        hand   = dice.Next() < .5f ? -1f : 1f;
    }

    void Go( BatAct a ) { act = a; clock = 0f; }

    public void Take( int i ) { spot = i; cave.on[i] = this; foot = cave.spots[i]; }

    void LeaveSpot()
    {
        if ( spot < 0 ) return;
        if ( cave.on[spot] == this ) cave.on[spot] = null;
        spot = -1;
    }

    public void HangNow()
    {
        Go( BatAct.Hang );
        foldL = 1f; foldR = 1f; beat = 0f;
        sleepFor = dice.Range( 6f , 60f );
        pos = foot + new Vector3( 0f , -HANG , 0f );
        fwd = new Vector3( 0f , -1f , 0f );
        up  = new Vector3( Mathf.Sin( facing ) , 0f , Mathf.Cos( facing ) );
        vel = new Vector3( 0f , 0f , 0f );
    }

    public override string Says()
    {
        if ( act == BatAct.Hang ) return fear > .12f ? "It has heard you." : stretch > .3f ? "Stretching a wing." : "Asleep, upside down.";
        if ( act == BatAct.Drop ) return "Letting go.";
        if ( act == BatAct.Flip ) return "Cartwheeling onto the ceiling.";
        if ( act == BatAct.Out )  return "Pouring out into the dusk.";
        if ( act == BatAct.Home ) return "Going home to bed.";
        return spent ? "Out of breath." : fear > .3f ? "Up, up, up." : "Looking for its place.";
    }

    public override void Step( float dt )
    {
        clock += dt;
        NoticeYou( dt );
        if      ( act == BatAct.Hang ) DoHang( dt );
        else if ( act == BatAct.Drop ) DoDrop( dt );
        else if ( act == BatAct.Flip ) DoFlip( dt );
        else                           DoFly( dt );
    }

    // ── Hanging ──────────────────────────────────────────────────────────────────────────────────
    void DoHang( float dt )
    {
        // stirring: the closer the scare, the more it shakes
        float stir = Mathf.Clamp01( fear * 1.6f );
        float jig  = stir * 26f;
        swingVX += ( -30f * swingX - 1.5f * swingVX + jig * Mathf.Sin( wild.time * 31f + luck * 60f ) ) * dt;
        swingVZ += ( -30f * swingZ - 1.5f * swingVZ + jig * Mathf.Sin( wild.time * 27f + luck * 90f ) ) * dt;
        // the wind of whoever flies past
        if ( wild.youAreHere && distance < 6f ) {
            swingVX += wild.yourVelocity.x * dt * .5f;
            swingVZ += wild.yourVelocity.z * dt * .5f;
        }
        swingX += swingVX * dt;
        swingZ += swingVZ * dt;

        // now and then one wing comes out for a stretch, or it turns to look
        stretchIn -= dt;
        if ( stretchIn < 0f ) {
            stretchIn = dice.Range( 4f , 22f );
            if ( dice.Next() < .55f ) turnTo = facing + dice.Range( -1.4f , 1.4f );
            else { stretch = 1f; hand = dice.Next() < .5f ? -1f : 1f; }
        }
        stretch = Mathf.Max( 0f , stretch - dt * .8f );
        facing += ( turnTo - facing ) * Vec.Ease( 3f , dt );
        float open = Mathf.Sin( stretch * 3.14f ) * .75f;
        float hold = 1f - stir * .12f * ( 1f + Mathf.Sin( wild.time * 19f + luck * 40f ) );
        foldL += ( hold - ( hand < 0f ? open : 0f ) - foldL ) * Vec.Ease( 9f , dt );
        foldR += ( hold - ( hand > 0f ? open : 0f ) - foldR ) * Vec.Ease( 9f , dt );
        beat  += -beat * Vec.Ease( 9f , dt );
        lift  += -lift * Vec.Ease( 6f , dt );

        Vector3 down = Vec.Unit( new Vector3( Mathf.Sin( swingX ) , -1f , Mathf.Sin( swingZ ) ) , new Vector3( 0f , -1f , 0f ) );
        pos = foot + down * HANG;
        vel = new Vector3( 0f , 0f , 0f );
        Frame( down , new Vector3( Mathf.Sin( facing ) , 0f , Mathf.Cos( facing ) ) , dt , 22f , 9f );

        bool night = wild.dusk > .5f;
        if ( night ) sleepFor = Mathf.Min( sleepFor , 1f + 14f * luck );
        sleepFor -= dt;
        if ( fear > .5f || sleepFor < 0f ) LetGo();
    }

    void LetGo()
    {
        if ( fear > .5f ) cave.Alarm( this , 7f );
        LeaveSpot();
        Go( BatAct.Drop );
        fell   = pos.y;
        flyFor = dice.Range( 5f , 13f );
        vel    = new Vector3( swingVX * .4f , -.6f , swingVZ * .4f );
    }

    // ── Falling ──────────────────────────────────────────────────────────────────────────────────
    void DoDrop( float dt )
    {
        vel.y -= 21f * dt;
        pos   += vel * dt;
        KeepOut();
        float far = fell - pos.y;
        // the wings come open while it's still falling
        float open = Vec.Smooth( .35f , 1.5f , far );
        foldL += ( 1f - open - foldL ) * Vec.Ease( 26f , dt );
        foldR += ( 1f - open - foldR ) * Vec.Ease( 26f , dt );
        lift  += ( .55f * open - lift ) * Vec.Ease( 14f , dt );
        beat  += ( .2f * open - beat ) * Vec.Ease( 8f , dt );
        Frame( Vec.Unit( vel , fwd ) , up , dt , 10f , 4f );
        if ( far > 1.7f + luck * .9f || clock > .75f || wild.Room( pos + new Vector3( 0f , -2f , 0f ) ) < 1f ) {
            Go( BatAct.Fly );
            kinkIn = .5f;
            kink   = new Vector3( 0f , 0f , 0f );
            // out of the fall in whichever way its belly faces, or wherever there's room
            Vector3 d = up * -1f;
            if ( wild.Clear( pos , d , fat , 6f ) < 5f ) d = Vec.Unit( Vec.Flat( cave.middle - pos ) , d );
            way = d;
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
        if ( act == BatAct.Fly && night && clock > .8f + 3f * luck && fear < .5f ) { free = false; LeaveSpot(); Go( BatAct.Out ); }
        if ( act == BatAct.Out && !night && clock > 2f + 6f * luck ) Go( BatAct.Home );
        if ( act == BatAct.Fly && clock > flyFor && ( fear < .1f || spent ) ) FindPlace();
        if ( act != BatAct.Fly && act != BatAct.Out && act != BatAct.Home ) return;

        askIn -= dt;
        Vector3 to;
        if ( act == BatAct.Fly && spot >= 0 ) {
            // to just under its spot, and then up at it
            Vector3 under = foot + new Vector3( 0f , -2.6f , 0f );
            Vector3 d     = under - pos;
            float   l     = d.magnitude;
            to = d / Mathf.Max( .5f , l ) * ( speed * Vec.Lerp( .6f , 1f , l / 6f ) ) + kink * ( speed * Vec.Lerp( .1f , .6f , l / 8f ) );
            if ( l < 1.5f ) { StartFlip(); return; }
            if ( cave.on[spot] != this ) spot = -1;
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
        // hard turns pull the inside wing in, as in the film
        float turn = Vector3.Dot( pull , Vec.Cross( up , fwd ) ) / 60f;
        foldL += ( Mathf.Clamp( -turn , 0f , .55f ) - foldL ) * Vec.Ease( 12f , dt );
        foldR += ( Mathf.Clamp( turn , 0f , .55f ) - foldR ) * Vec.Ease( 12f , dt );
    }

    Vector3 Circle()
    {
        Vector3 c = pos - cave.middle;
        float   r = Mathf.Max( .5f , Vec.Flat( c ).magnitude );
        float   R = cave.round * ( .55f + .5f * luck );
        Vector3 o = Vec.Flat( c ) / r;
        Vector3 t = new Vector3( o.z , 0f , -o.x ) * spin;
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
                    Vector3 v = new Vector3( o.z , 0f , -o.x ) * spin + o * ( ( R - r ) / R );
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
        // a free one near, and not right by you
        int   best = -1;
        float s    = 1e9f;
        for ( int i = 0; i < cave.spots.Count; i++ ) {
            if ( cave.on[i] != null ) continue;
            Vector3 p = cave.spots[i];
            float   d = ( p - pos ).magnitude + dice.Next() * 6f;
            if ( wild.youAreHere && !spent && ( p - wild.you ).magnitude < nerve * 1.3f ) d += 40f;
            if ( d < s ) { s = d; best = i; }
        }
        if ( best < 0 || s > 40f ) { flyFor = clock + 3f; return; }
        Take( best );
    }

    void StartFlip()
    {
        Go( BatAct.Flip );
        from    = pos;
        fromVel = vel;
        fromFwd = fwd;
        fromUp  = up;
        hand    = dice.Next() < .5f ? -1f : 1f;
        T       = Mathf.Clamp( 2f * ( foot - pos ).magnitude / ( vel.magnitude + 3f ) , .42f , .75f );
    }

    void DoFlip( float dt )
    {
        float   k   = Mathf.Min( 1f , clock / T );
        Vector3 end = foot + new Vector3( 0f , -HANG , 0f );
        Vector3 was = pos;
        pos = Curve( from , fromVel , end , new Vector3( 0f , 2.2f , 0f ) , k , T );
        vel = ( pos - was ) / Mathf.Max( .0001f , dt );

        // nose up first, then round in the plane of the wings until the feet are on top
        Vector3 flat = Vec.Unit( Vec.Flat( fromFwd ) , new Vector3( 0f , 0f , 1f ) );
        float   rise = 1.05f * Vec.Smooth( 0f , .45f , k );
        Vector3 nose = flat * Mathf.Cos( rise ) + Vec.up * Mathf.Sin( rise );
        Vector3 back = Vec.up * Mathf.Cos( rise ) - flat * Mathf.Sin( rise );
        float   a    = 3.14159f * Vec.Smooth( .3f , .97f , k ) * hand;
        nose = Vec.Turn( nose , back , a );
        // the last of it: hang straight
        float   end1 = Vec.Smooth( .75f , 1f , k );
        nose = Vec.Unit( Vec.Mix( nose , new Vector3( 0f , -1f , 0f ) , end1 ) , nose );
        back = Vec.Unit( back - nose * Vector3.Dot( back , nose ) , flat );
        float   start = Vec.Smooth( 0f , .25f , k );
        nose = Vec.Mix( fromFwd , nose , start );
        back = Vec.Mix( fromUp , back , start );
        fwd  = Vec.Unit( nose , fwd );
        up   = Vec.Unit( back - fwd * Vector3.Dot( back , fwd ) , up );

        // one wing in, one wing out: that's what turns it over
        float one = Vec.Smooth( .22f , .5f , k );
        float two = Vec.Smooth( .72f , 1f , k );
        foldL = hand < 0f ? one : two;
        foldR = hand > 0f ? one : two;
        beat += ( ( 1f - one ) - beat ) * Vec.Ease( 16f , dt );
        lift  = .35f * one * ( 1f - two );
        phase += dt * 7f;

        if ( fear > .6f && k < .5f ) { LeaveSpot(); Go( BatAct.Fly ); return; }
        if ( k < 1f ) return;
        // caught hold. What's left of the speed becomes swinging
        Go( BatAct.Hang );
        swingX   = 0f;
        swingZ   = 0f;
        swingVX  = Mathf.Clamp( fromVel.x * .55f , -5f , 5f );
        swingVZ  = Mathf.Clamp( fromVel.z * .55f , -5f , 5f );
        facing   = Mathf.Atan2( up.x , up.z );
        turnTo   = facing;
        stretch  = 0f;
        stretchIn = dice.Range( 3f , 9f );
        sleepFor = dice.Range( 14f , 70f );
        breath   = 1f;
        spent    = false;
        wild.Show( Mark.Dust , foot , new Vector3( 0f , -.6f , 0f ) , .5f );
    }
}
}
