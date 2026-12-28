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
//
// The leaps are from slow film of their smaller cousins, the mobulas, off Baja. The tips of the horns come out first and
// hardly wet the air, then the rest comes at a steep slant with the wings still folded back and water peeling off them.
// They don't hang there: they go on flapping, one to three whole deep beats of nothing. The nose comes over the top and
// they land on their belly with the wings going up, so the tips are the last you see. The water goes out in two sheets,
// one each side with a gap between, and a moment later one white column stands up in the middle. And when one goes,
// others go. Landing tail first, nose first and going right over I know only from people who wrote it down.

public enum MantaAct { Cruise , Loop , Visit , Wind , Run , Air , Sink }

// Flat on its belly , in by the nose , down on its tail , right over backwards , half over and onto its back , rolling
public enum MantaLeap { Flop , Nose , Tail , Over , Back , Twist }

// The ones that live together. It decides when somebody leaps, so there's one number for all of them.
public class MantaPod
{
    public List<Manta> all = new List<Manta>();
    public Wilds wild;
    public float leapsAMinute = 2f;             // how often one of them decides to. 0 = never. Others may join in
    public float joins = .25f;                  // how likely each one near it is to go too
    public MantaLeap last = MantaLeap.Flop;

    Dice  dice;
    float next;

    public MantaPod( Wilds w , uint seed )
    {
        wild = w;
        dice = new Dice( seed );
        next = dice.Range( .2f , .7f );         // of a turn
    }

    public void Add( Manta m ) { m.pod = this; all.Add( m ); }

    public void Step( float dt )
    {
        if ( leapsAMinute <= 0f ) return;
        next -= dt * leapsAMinute / 60f;
        if ( next > 0f ) return;
        Manta m = Somebody();
        if ( m == null ) { next = .05f; return; }
        m.LeapNow();
        next = dice.Range( .75f , 1.15f );
    }

    // Anybody who has the water for it and hasn't just been. Near you if you're there, or who's it for.
    public Manta Somebody()
    {
        Manta best = null;
        float most = -999f;
        foreach ( Manta m in all ) {
            if ( !m.CanLeap() ) continue;
            float q = dice.Next() - ( m.rested < 9f ? 1f : 0f );
            if ( wild.youAreHere ) q -= ( m.pos - wild.you ).magnitude / 60f;
            if ( q > most ) { most = q; best = m; }
        }
        return best;
    }

    public void Went( Manta who )
    {
        int went = 0;
        foreach ( Manta m in all ) {
            if ( m == who || went > 2 || ( m.pos - who.pos ).magnitude > 50f || !m.CanLeap() || dice.Next() > joins ) continue;
            m.LeapSoon( dice.Range( .1f , 2.2f ) );
            went++;
        }
    }
}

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

    // leaping
    public MantaPod  pod;
    public MantaLeap leap;
    public float     rested = 20f;              // seconds since the last one
    public int       more;                      // and again, and again
    bool    joined;
    float   soon = -1f;
    Vector3 aim = new Vector3( 0f , 0f , 1f );
    float   rise;                               // how fast it leaves, upward
    float   steep;
    float   under;
    bool    nosed;
    bool    dipped;
    float   flight;                             // how long it'll be up
    float   from;
    float   till;
    float   roll;
    float   flap;
    float   drip;
    float   jetIn = -1f;
    float   jetHow;
    Vector3 jetAt;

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
        if ( act == MantaAct.Air )   return leap == MantaLeap.Over && clock > .5f ? "Right over." : leap == MantaLeap.Twist && clock > .5f ? "Rolling." : "Flying.";
        if ( act == MantaAct.Sink )  return "Sinking back.";
        return ahead != null ? "Following the one in front." : beat < .3f ? "Gliding." : "Flying, slowly.";
    }

    public override void Step( float dt )
    {
        clock += dt;
        t     += dt;
        rested += dt;
        distance = wild.youAreHere ? ( pos - wild.you ).magnitude : 999f;
        if ( soon > 0f ) { soon -= dt; if ( soon <= 0f && LeapNow() ) { joined = true; more = 0; } }
        if ( jetIn > 0f ) { jetIn -= dt; if ( jetIn <= 0f ) wild.Show( Mark.Jet , new Vector3( jetAt.x , wild.Sea( jetAt.x , jetAt.z ) , jetAt.z ) , new Vector3( 0f , 1f , 0f ) , jetHow ); }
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
            if ( act == MantaAct.Sink ) { fast = speed * ( clock < .7f ? .5f : 1.4f ); if ( clock > 2.5f ) Go( MantaAct.Cruise ); }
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
            // down and round to where there's room
            to   = aim + new Vector3( 0f , -.8f , 0f );
            fast = speed * 1.4f;
            bool ready = Vector3.Dot( Vec.Unit( Vec.Flat( fwd ) , aim ) , aim ) > .8f;
            if ( ( pos.y < sea - under && ready ) || ( pos.y - Bottom( pos ) < 2.6f && clock > .6f ) || clock > 5f ) Go( MantaAct.Run );
        } else {
            // the run: hard strokes, steeper and steeper
            float up1 = Mathf.Min( steep , .3f + clock * 1.35f );
            to   = aim * Mathf.Cos( up1 ) + new Vector3( 0f , Mathf.Sin( up1 ) , 0f );
            fast = Mathf.Min( rise / Mathf.Sin( steep ) * 1.12f + .8f , speed + clock * 8.5f );
            Vector3 nose = pos + fwd * ( span * .2f );
            float   here = wild.Sea( nose.x , nose.z );
            if ( !nosed && nose.y > here ) { nosed = true; wild.Show( Mark.Splash , new Vector3( nose.x , here , nose.z ) , vel * .25f , .8f ); }
            if ( pos.y > sea ) { Leave( sea ); return; }
            if ( clock > 5f ) Go( MantaAct.Cruise );
        }

        to = Vec.Unit( to , fwd ) * fast;
        // the surface is a ceiling that moves. Wingtips may cut it, the back may not
        if ( act != MantaAct.Run ) {
            float over = pos.y - ( sea - 1.9f );
            float next = wild.Sea( pos.x + vel.x * 1.2f , pos.z + vel.z * 1.2f ) - 1.9f;
            if ( pos.y > next - 1f ) to.y = Mathf.Min( to.y , ( next - pos.y ) * 1.2f );
            if ( over > 0f && act != MantaAct.Sink ) pos.y -= over * Vec.Ease( 3f , dt );
        }
        to = Around( to , dt , 1.7f );
        Move( to , dt , act == MantaAct.Run ? 2.8f : act == MantaAct.Wind ? 1.6f : act == MantaAct.Visit ? 1.7f : 1f );
        bool run = act == MantaAct.Run;
        Lean( dt , 1.1f , run ? 6f : 2.2f , run ? 3f : 1.5f );
        if ( act == MantaAct.Sink && clock < .9f ) {
            // it's in, and its wings are still up there
            beat  += -beat * Vec.Ease( 6f , dt );
            lift  += ( ( clock < .4f ? .95f : .3f ) - lift ) * Vec.Ease( clock < .4f ? 7f : 3f , dt );
            foldL += ( -.5f - foldL ) * Vec.Ease( 5f , dt );
            foldR += -foldR * Vec.Ease( 2f , dt );
        } else {
            Stroke( dt , run || act == MantaAct.Sink ? 1f : act == MantaAct.Wind ? .6f : act == MantaAct.Visit ? .5f : 0f );
            foldR += ( ( run ? .45f : 0f ) - foldR ) * Vec.Ease( 3f , dt );
        }
        pose += ( ( run ? 0f : .12f ) - pose ) * Vec.Ease( run ? 4f : 1.5f , dt );
        if ( act == MantaAct.Sink && more > 0 && clock > 1.3f ) { more--; float tired = rise; Plan(); rise = Mathf.Min( rise , tired * .95f ); Fits(); Go( MantaAct.Wind ); }
    }

    void Whim( float sea )
    {
        whim = dice.Range( 16f , 34f );
        float clear = pos.y - Bottom( pos );
        float water = sea - Bottom( pos );
        if ( water > 13.5f && dice.Next() < .6f ) { StartLoop(); return; }
        if ( clear < 5f ) deep = dice.Range( 3f , 6f ); else deep = dice.Range( 4f , 9f );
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
        foldL += -foldL * Vec.Ease( 3f , dt );                       // here: how far the tips droop
        foldR += -foldR * Vec.Ease( 3f , dt );                       // and how far they're swept back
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
    float Water( Vector3 p ) => wild.Sea( p.x , p.z ) - Bottom( p );

    public bool CanLeap() => ( act == MantaAct.Cruise || act == MantaAct.Visit ) && soon <= 0f && rested > 4f && Water( pos ) > 6.5f;

    // Going, as soon as it has gone down for the run-up. False = it can't from here.
    public bool LeapNow()
    {
        if ( !CanLeap() ) return false;
        joined = false;
        more   = dice.Next() < .2f ? 1 + (int)( dice.Next() * 2f ) : 0;
        Plan();
        Go( MantaAct.Wind );
        return true;
    }
    public void LeapSoon( float when ) { soon = when; }

    void Plan()
    {
        // the more water, the longer the run, the higher it goes
        float deepness = Mathf.Clamp01( ( Water( pos ) - 4f ) / 9f );
        float high     = dice.Next();
        leap  = Pick();
        if ( pod != null && leap == pod.last ) leap = Pick();
        if ( leap == MantaLeap.Over || ( leap == MantaLeap.Twist && luck > .5f ) ) { if ( deepness < .85f ) leap = MantaLeap.Flop; else high = .7f + .3f * high; }
        if ( pod != null ) pod.last = leap;
        rise  = Vec.Lerp( 6.2f , 12f , high ) * ( .62f + .38f * deepness );
        steep = dice.Range( .92f , 1.24f );
        if ( leap == MantaLeap.Tail ) steep = dice.Range( 1.15f , 1.32f );
        under = Vec.Lerp( 5f , 9.5f , ( rise - 5f ) / 7f );
        nosed = false;
        Fits();

        // which way: over deep water, clear of rock, not too sharp a turn, and side on to you if you're there
        Vector3 f = Vec.Unit( Vec.Flat( fwd ) , aim );
        Vector3 h = Vec.Flat( home - pos ) / roam;
        Vector3 y = wild.youAreHere ? Vec.Unit( Vec.Flat( wild.you - pos ) , f ) : new Vector3( 0f , 0f , 0f );
        float most = -999f;
        for ( int i = 0; i < 16; i++ ) {
            Vector3 d = Vec.Turn( f , Vec.up , i * .3927f );
            float   q = .5f * Vector3.Dot( d , f ) + .8f * Vector3.Dot( d , h ) - .5f * Mathf.Abs( Vector3.Dot( d , y ) );
            for ( int k = 1; k < 5; k++ ) {
                Vector3 p = pos + d * ( k * 9f );
                q += .12f * Mathf.Min( 0f , Water( p ) - 9f );
                p.y = wild.Sea( p.x , p.z ) + 3f;
                if ( wild.Room( p ) < 2.2f ) q -= 1.5f;
            }
            if ( q > most ) { most = q; aim = d; }
        }
    }

    // going right round takes height
    void Fits() { if ( leap == MantaLeap.Over && rise < 9.6f ) leap = MantaLeap.Flop; }

    MantaLeap Pick()
    {
        float q = dice.Next();
        return q < .42f ? MantaLeap.Flop : q < .56f ? MantaLeap.Nose : q < .67f ? MantaLeap.Tail : q < .81f ? MantaLeap.Over : q < .89f ? MantaLeap.Back : MantaLeap.Twist;
    }

    void Leave( float sea )
    {
        Go( MantaAct.Air );
        rested = 0f;
        dipped = false;
        drip   = 0f;
        Vector3 f  = Vec.Unit( Vec.Flat( vel ) , aim );
        float   vy = Mathf.Clamp( vel.y , rise * .92f , rise * 1.08f );
        float   vx = Mathf.Clamp( Vec.Flat( vel ).magnitude , rise * .28f , rise * .72f );
        vel  = f * vx + new Vector3( 0f , vy , 0f );
        aim  = f;
        axis = Vec.Cross( Vec.up , f );
        wild.Show( Mark.Burst , new Vector3( pos.x , sea , pos.z ) , vel , span * .3f * Mathf.Clamp( vy / 10f , .6f , 1.1f ) );
        // where it comes down, and what it'll be doing by then. Nothing to push on up there: it turns at one speed
        Vector3 there = pos + vel * ( vy / 4.9f );
        flight = ( vy + Mathf.Sqrt( Mathf.Max( 1f , vy * vy + 19.6f * ( pos.y - wild.Sea( there.x , there.z ) ) ) ) ) / 9.8f;
        from   = Mathf.Atan2( fwd.y , Vec.Flat( fwd ).magnitude );
        roll   = dice.Range( -.3f , .3f );
        float side = dice.Next() < .5f ? -1f : 1f;
        if      ( leap == MantaLeap.Nose ) till = dice.Range( -1.15f , -.75f );
        else if ( leap == MantaLeap.Tail ) till = from * dice.Range( .8f , 1f );
        else if ( leap == MantaLeap.Over ) till = 6.2832f + dice.Range( -.3f , .05f );
        else if ( leap == MantaLeap.Back ) till = 3.1416f + dice.Range( -.35f , .1f );
        else                               till = dice.Range( -.28f , .06f );
        if ( leap == MantaLeap.Twist ) roll = side * ( vy > 9.5f ? 6.2832f : 3.1416f );
        // whole beats, so that it lands with its wings on the way up
        float end = Mathf.Floor( phase ) + 1.08f;
        while ( ( end - phase ) / flight < .8f ) end += 1f;
        flap = ( end - phase ) / flight;
        if ( pod != null && !joined ) pod.Went( this );
    }

    void DoAir( float dt )
    {
        vel.y -= 9.8f * dt;
        pos   += vel * dt;
        float   sea = wild.Sea( pos.x , pos.z );
        float   u   = clock / flight;
        Vector3 f   = aim;
        float   a   = from + ( till - from ) * u;
        if ( leap == MantaLeap.Tail && dipped ) { from = Mathf.Max( -.1f , from - dt * 4.2f ); a = from; }
        Vector3 n = f * Mathf.Cos( a ) + Vec.up * Mathf.Sin( a );
        Vector3 b = Vec.up * Mathf.Cos( a ) - f * Mathf.Sin( a );
        b = Vec.Turn( b , n , roll * Vec.Smooth( .05f , leap == MantaLeap.Twist ? .92f : 1f , u ) );
        float quick = 5f + 14f * Mathf.Clamp01( clock * 3f );
        Frame( n , b , dt , quick , quick );

        // still swimming, in nothing
        bool dive = leap == MantaLeap.Nose && u > .5f;
        phase += dt * flap;
        beat  += ( ( dive ? .25f : leap == MantaLeap.Over || leap == MantaLeap.Back ? .95f : 1.25f ) - beat ) * Vec.Ease( 4f , dt );
        lift  += ( ( dive ? -.15f : .08f ) - lift ) * Vec.Ease( 3f , dt );
        // the tips are only skin: they hang back from wherever it's going
        float fell = Vector3.Dot( vel , up ) / 11f;
        foldL += ( Mathf.Clamp( fell , -.8f , .9f ) - foldL ) * Vec.Ease( 7f , dt );
        foldR += ( ( dive ? .85f : 0f ) - foldR ) * Vec.Ease( dive ? 3.5f : 4.5f , dt );
        turn  += -turn * Vec.Ease( 3f , dt );
        pose  += ( .1f - pose ) * Vec.Ease( 3f , dt );

        // water running off the back edges of its wings
        drip -= dt;
        if ( drip <= 0f && clock < .95f ) {
            drip = .028f;
            Vector3 r = Vec.Cross( up , fwd );
            for ( int i = 0; i < 3; i++ ) {
                float s = dice.Next() * 2f - 1f;
                float e = 1f - Mathf.Abs( s );
                wild.Show( Mark.Drip , pos + r * ( s * span * .42f ) - fwd * ( span * ( .09f + .15f * e ) ) , vel * .82f , 1.1f - clock );
            }
        }

        if ( vel.y > 0f ) return;
        if ( leap == MantaLeap.Nose ) {
            Vector3 nose = pos + fwd * ( span * .2f );
            float   here = wild.Sea( nose.x , nose.z );
            if ( nose.y < here ) { Land( nose , here , .42f ); return; }
        }
        if ( leap == MantaLeap.Tail && !dipped ) {
            Vector3 tail = pos - fwd * ( span * .2f );
            float   here = wild.Sea( tail.x , tail.z );
            if ( tail.y < here ) { dipped = true; from = a; vel = new Vector3( vel.x * .7f , vel.y * .8f , vel.z * .7f ); wild.Show( Mark.Splash , new Vector3( tail.x , here , tail.z ) , vel * .3f , 2.2f ); }
        }
        if ( pos.y < sea + span * .012f ) Land( pos , sea , .35f + .65f * Mathf.Abs( up.y ) );
    }

    void Land( Vector3 at , float sea , float flat )
    {
        float hard = Mathf.Clamp( -vel.y / 10f , .5f , 1.2f );
        float big  = span * .5f * flat * hard;
        wild.Show( Mark.Slap , new Vector3( at.x , sea , at.z ) , aim * Mathf.Max( .5f , Vec.Flat( vel ).magnitude ) + new Vector3( 0f , -vel.y , 0f ) , big );
        jetIn  = .3f + .16f * hard;
        jetHow = big;
        jetAt  = at + aim * .8f;
        rested = 0f;
        Go( MantaAct.Sink );
        if ( leap == MantaLeap.Nose ) vel = fwd * 7f;
        else                          vel = Vec.Unit( Vec.Flat( fwd ) , aim ) * 2.4f + new Vector3( 0f , -2.2f , 0f );
        pull    = new Vector3( 0f , 0f , 0f );
        heading = Mathf.Atan2( fwd.x , fwd.z );
        deep    = dice.Range( 5f , 8f );
    }
}
}
