using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Cliff swallows. A town of little mud nests, each with a face in the door. They tip out, drop, open, and swoop
// low between the columns; flap, flap, glide; two of them chase; and they come home from underneath, climbing until
// they've run out of speed exactly at the door.
//
// From a barn swallow filmed under stone arches, and from a study that tracked cliff swallows round a bridge: about
// twice their weight in a hard turn, chases of two or three seconds, the chaser beside and a little above.

public enum SwallowAct { Nest , Drop , Fly , Chase , Come , Cling }

public class SwallowNest
{
    public Vector3 door;
    public Vector3 face;                        // which way the door looks
    public CliffSwallow owner;
}

public class SwallowTown
{
    public Wilds   wild;
    public Vector3 middle;                      // of the hall
    public Vector3 half;                        // half its size
    public Vector3 outside;                     // the open air they feed in
    public float   roam = 34f;
    public AirWay  home;
    public List<SwallowNest>  nests = new List<SwallowNest>();
    public List<CliffSwallow> birds = new List<CliffSwallow>();

    public void Settle( uint seed )
    {
        for ( int i = 0; i < nests.Count; i++ ) {
            CliffSwallow b = new CliffSwallow( this , nests[i] , seed + (uint)i * 13u );
            nests[i].owner = b;
            birds.Add( b );
            wild.all.Add( b );
        }
    }

    // When one goes, they all go.
    public void Alarm( CliffSwallow from )
    {
        foreach ( CliffSwallow b in birds ) {
            if ( b == from || b.act != SwallowAct.Nest ) continue;
            float d = ( b.pos - from.pos ).magnitude;
            if ( d < 26f ) b.Hear( d / 24f , .8f );
        }
    }
}

public class CliffSwallow : Winged
{
    public SwallowTown  town;
    public SwallowNest  nest;
    public SwallowAct   act = SwallowAct.Nest;
    public CliffSwallow after;                  // who it's chasing
    public CliffSwallow by;                     // who's chasing it
    public float peek;                          // 0 = back in the dark, 1 = head and shoulders out
    public float look;                          // turning its head, -1..1

    Vector3 goal;
    float   goalFor;
    int     stops;                              // how many more places before home
    float   stayFor;
    float   lookNext;
    float   lookTo;
    float   peekTo;
    float   flapFor;
    float   glideFor;
    float   jinkIn;
    Vector3 jink;
    float   side = 1f;
    float   seeIn;
    Vector3 aim;
    Vector3 from;
    Vector3 fromVel;
    float   T;
    bool    escort;
    float   goingIn;

    public CliffSwallow( SwallowTown t , SwallowNest n , uint seed ) : base( t.wild , n.door , seed )
    {
        town   = t;
        nest   = n;
        span   = 1.35f + .15f * luck;
        speed  = 12.5f + 2f * luck;
        fat    = .6f;
        grip   = 4.2f;
        strong = 62f;
        nerve  = 13f;
        catchRadius = 1.8f;
        side   = dice.Next() < .5f ? -1f : 1f;
        if ( dice.Next() < .45f ) { GoIn(); stayFor = dice.Range( .5f , 16f ); }
        else {
            act   = SwallowAct.Fly;
            pos   = n.door + n.face * 4f + new Vector3( 0f , -2f , 0f );
            vel   = n.face * speed;
            fwd   = n.face;
            stops = 1 + (int)( dice.Next() * 5f );
            Pick();
        }
    }

    void Go( SwallowAct a ) { act = a; clock = 0f; }

    public override string Says()
    {
        if ( act == SwallowAct.Nest )  return fear > .12f ? "Somebody's coming." : peek > .5f ? "Watching from the door." : "In the dark at the back.";
        if ( act == SwallowAct.Drop )  return "Tipping out.";
        if ( act == SwallowAct.Chase ) return "Chasing its neighbour.";
        if ( act == SwallowAct.Come )  return "Climbing home from underneath.";
        if ( act == SwallowAct.Cling ) return "Holding on at the door.";
        if ( escort )                  return "Flying along with you.";
        return by != null ? "Being chased." : fear > .3f ? "Everybody out." : "Out after flies.";
    }

    public override void Step( float dt )
    {
        clock += dt;
        NoticeYou( dt );
        if      ( act == SwallowAct.Nest )  DoNest( dt );
        else if ( act == SwallowAct.Drop )  DoDrop( dt );
        else if ( act == SwallowAct.Come )  DoCome( dt );
        else if ( act == SwallowAct.Cling ) DoCling( dt );
        else                                DoFly( dt );
    }

    // ── At home ──────────────────────────────────────────────────────────────────────────────────
    void GoIn()
    {
        Go( SwallowAct.Nest );
        stayFor = dice.Range( 3f , 17f );
        peekTo  = 0f;
        lookNext = dice.Range( .5f , 2f );
        breath  = 1f;
        spent   = false;
        escort  = false;
        if ( by != null ) { by.after = null; by = null; }
    }

    void DoNest( float dt )
    {
        if ( goingIn > 0f ) {
            // head first into the dark. It turns round in there, where nobody can see
            goingIn -= dt;
            pos  += nest.face * ( -3.2f * dt );
            fwd   = Vec.Unit( Vec.Mix( fwd , nest.face * -1f , Vec.Ease( 18f , dt ) ) , nest.face * -1f );
            up    = Vec.Unit( Vec.up - fwd * Vector3.Dot( Vec.up , fwd ) , up );
            foldL = 1f; foldR = 1f;
            if ( goingIn <= 0f ) { fwd = nest.face; up = Vec.up; peek = -.3f; peekTo = -.3f; lookNext = dice.Range( .6f , 2f ); }
            return;
        }
        lookNext -= dt;
        if ( lookNext < 0f ) {
            lookNext = dice.Range( .35f , 2.4f );
            peekTo   = dice.Next() < .78f ? dice.Range( .6f , 1f ) : .1f;
            lookTo   = dice.Range( -1f , 1f );
        }
        if ( fear > .08f ) { peekTo = 1f; if ( wild.youAreHere ) lookTo = Mathf.Clamp( Vector3.Dot( Vec.Unit( wild.you - pos , fwd ) , Vec.Cross( Vec.up , nest.face ) ) * 1.6f , -1f , 1f ); }
        peek += ( peekTo - peek ) * Vec.Ease( 11f , dt );
        look += ( lookTo - look ) * Vec.Ease( 16f , dt );          // heads move in snaps
        pos  = nest.door + nest.face * ( .42f * peek - .55f );
        vel  = new Vector3( 0f , 0f , 0f );
        foldL = 1f; foldR = 1f; beat = 0f; lift = 0f; pose = 0f;
        Frame( nest.face , Vec.up , dt , 14f , 14f );
        stayFor -= dt * ( wild.dusk > .6f ? .12f : 1f );
        if ( fear > .5f || ( stayFor < 0f && peek > .6f ) ) TipOut();
    }

    void TipOut()
    {
        if ( fear > .5f ) town.Alarm( this );
        Go( SwallowAct.Drop );
        vel   = nest.face * 3.4f + new Vector3( 0f , .3f , 0f );
        pull  = new Vector3( 0f , 0f , 0f );
        stops = fear > .5f ? 4 + (int)( dice.Next() * 5f ) : 2 + (int)( dice.Next() * 5f );
        Pick();
    }

    // ── Out ──────────────────────────────────────────────────────────────────────────────────────
    void DoDrop( float dt )
    {
        vel.y -= 17f * dt;
        pos   += vel * dt;
        KeepOut();
        float open = Vec.Smooth( .12f , .34f , clock );
        foldL += ( 1f - open - foldL ) * Vec.Ease( 24f , dt );
        foldR += ( 1f - open - foldR ) * Vec.Ease( 24f , dt );
        lift  += ( .3f * open - lift ) * Vec.Ease( 12f , dt );
        pose  += ( .7f * open - pose ) * Vec.Ease( 10f , dt );
        Frame( Vec.Unit( vel , fwd ) , up , dt , 9f , 6f );
        if ( clock > .42f + .2f * luck || wild.Room( pos + new Vector3( 0f , -1.6f , 0f ) ) < fat ) {
            Go( SwallowAct.Fly );
            glideFor = .25f;
            way = Vec.Unit( vel + nest.face * 5f , fwd );
        }
    }

    // Somewhere to fly through next: between the columns, or out in the light.
    void Pick()
    {
        goalFor = 6f;
        escort  = false;
        if ( wild.youAreHere && distance < 45f && fear < .3f && wild.yourVelocity.magnitude > 6f && dice.Next() < .4f ) { escort = true; goalFor = 5f; return; }
        for ( int i = 0; i < 8; i++ ) {
            if ( dice.Next() < .56f ) {
                goal = new Vector3( town.middle.x + dice.Range( -1f , 1f ) * town.half.x , town.middle.y + dice.Range( -.75f , .7f ) * town.half.y ,
                                    town.middle.z + dice.Range( -1f , 1f ) * town.half.z );
            } else {
                float a = dice.Next() * 6.28f;
                float r = town.roam * dice.Range( .3f , 1f );
                goal = new Vector3( town.outside.x + Mathf.Sin( a ) * r , 0f , town.outside.z + Mathf.Cos( a ) * r );
                float floor = Mathf.Max( wild.groundAt( goal.x , goal.z ) , wild.Sea( goal.x , goal.z ) );
                goal.y = dice.Next() < .45f ? floor + 1.6f : floor + dice.Range( 5f , 17f );
            }
            if ( wild.Room( goal ) > 1.6f ) return;
        }
    }

    void DoFly( float dt )
    {
        Vector3 to;
        float   fast = speed;
        goalFor -= dt;

        if ( act == SwallowAct.Chase ) {
            if ( after == null || clock > 2.6f + 2f * luck || after.act != SwallowAct.Fly || ( after.pos - pos ).magnitude > 22f ) {
                if ( after != null ) after.by = null;
                after = null;
                Go( SwallowAct.Fly );
                Pick();
            }
        }

        if ( act == SwallowAct.Chase ) {
            // beside it and a little above, never straight behind
            Vector3 s = Vec.Cross( Vec.up , after.fwd ) * side;
            Vector3 d = after.pos + after.vel * .16f + s * 1.3f + new Vector3( 0f , .5f , 0f ) - pos;
            to   = after.vel + d * 2.6f;
            fast = after.speed * 1.12f;
            float m = to.magnitude;
            if ( m > fast * 1.3f ) to = to * ( fast * 1.3f / m );
        } else if ( escort ) {
            Vector3 v = wild.yourVelocity;
            Vector3 s = Vec.Unit( Vec.Cross( Vec.up , v ) , new Vector3( 1f , 0f , 0f ) ) * ( side * ( 3f + 2.5f * luck ) );
            Vector3 d = wild.you + v * .35f + s + new Vector3( 0f , 1f + Mathf.Sin( wild.time * 1.7f + luck * 9f ) * 1.4f , 0f ) - pos;
            to = v + d * 1.6f;
            float m = to.magnitude;
            fast = Mathf.Clamp( v.magnitude * 1.25f , speed , 32f );
            if ( m > fast ) to = to * ( fast / m );
            if ( goalFor < 0f || !wild.youAreHere || distance > 60f || fear > .8f ) { stops--; Pick(); }
        } else {
            Vector3 d = goal - pos;
            float   l = d.magnitude;
            if ( l < 4f || goalFor < 0f ) {
                stops--;
                if ( stops <= 0 && ( fear < .1f || spent ) && !( by != null ) ) { StartHome(); return; }
                Pick();
            }
            seeIn -= dt;
            if ( seeIn <= 0f ) {
                seeIn = .2f;
                aim   = goal;
                if ( stops <= 0 && town.home != null && wild.Clear( pos , Vec.Unit( d , fwd ) , fat * .7f , l ) < l - .1f ) aim = town.home.Next( pos , 12f );
                if ( by == null && dice.Next() < .02f ) StartChase();
            }
            to = Vec.Unit( aim - pos , fwd ) * speed;
            // a long lazy weave, so nobody flies in straight lines
            to += Vec.Cross( Vec.up , fwd ) * ( Mathf.Sin( wild.time * ( 1.1f + luck ) + luck * 40f ) * speed * .28f );
        }

        // running from somebody, it throws itself about
        if ( by != null ) {
            jinkIn -= dt;
            if ( jinkIn <= 0f ) { jinkIn = dice.Range( .4f , .95f ); jink = ( Vec.Cross( Vec.up , fwd ) * ( dice.Next() < .5f ? -1f : 1f ) + new Vector3( 0f , dice.Range( -.7f , .8f ) , 0f ) ) * ( speed * .8f ); }
            to  += jink;
            fast = speed * 1.12f;
        }
        if ( fear > .5f && wild.youAreHere && distance < 12f ) { to += Vec.Unit( pos - wild.you , Vec.up ) * ( speed * .8f ); fast = Mathf.Max( fast , Mathf.Min( 24f , wild.yourVelocity.magnitude * ( spent ? .75f : 1.02f ) ) ); }
        Jink( 11f , .14f );

        // height is speed: quicker in a dive, slower in a climb
        fast *= 1f - .32f * Mathf.Clamp( vel.y / speed , -1f , 1f );
        to = Vec.Unit( to , fwd ) * ( escort || act == SwallowAct.Chase ? Mathf.Min( to.magnitude , fast * 1.3f ) : fast );
        to = Around( to , dt , .85f );
        Move( to , dt , 1f );
        Lean( dt , 10f , 12f , 8.5f );
        Wings( to , dt );
    }

    // Flap, flap, glide.
    void Wings( Vector3 to , float dt )
    {
        float climb = vel.y / speed;
        bool  must  = climb > .22f || vel.magnitude < speed * .8f;
        if ( flapFor > 0f ) { flapFor -= dt; if ( flapFor <= 0f ) glideFor = dice.Range( .3f , 1.25f ); }
        else {
            glideFor -= dt;
            if ( must || glideFor <= 0f ) flapFor = dice.Range( .35f , .95f );
        }
        bool  flap  = flapFor > 0f && climb > -.35f;
        float sweep = flap ? .06f : .2f + .45f * Mathf.Clamp01( -climb * 1.4f );      // tucks in to dive
        beat  += ( ( flap ? .75f + .25f * Mathf.Clamp01( climb * 2f ) : 0f ) - beat ) * Vec.Ease( 13f , dt );
        phase += dt * ( 7.2f + 1.2f * luck );
        foldL += ( sweep - foldL ) * Vec.Ease( 9f , dt );
        foldR += ( sweep - foldR ) * Vec.Ease( 9f , dt );
        lift  += ( ( flap ? 0f : .07f ) - lift ) * Vec.Ease( 8f , dt );
        // the tail opens in hard turns
        pose  += ( Mathf.Clamp01( pull.magnitude / 45f ) - pose ) * Vec.Ease( 9f , dt );
    }

    void StartChase()
    {
        foreach ( CliffSwallow b in town.birds ) {
            if ( b == this || b.act != SwallowAct.Fly || b.by != null || b.escort || ( b.pos - pos ).magnitude > 13f ) continue;
            after = b;
            b.by  = this;
            Go( SwallowAct.Chase );
            return;
        }
    }

    // ── Home ─────────────────────────────────────────────────────────────────────────────────────
    void StartHome()
    {
        // first to a place below and in front of the door
        Vector3 under = nest.door + nest.face * 3.6f + new Vector3( 0f , -3.2f , 0f );
        goal    = under;
        goalFor = 7f;
        stops   = 0;
        escort  = false;
        if ( ( under - pos ).magnitude < 4.2f && wild.Clear( pos , Vec.Unit( nest.door + nest.face * .8f - pos , fwd ) , .2f , 4f ) > 3f ) {
            Go( SwallowAct.Come );
            from    = pos;
            fromVel = vel;
            T = Mathf.Clamp( 2.3f * ( nest.door - pos ).magnitude / ( vel.magnitude + 1f ) , .5f , 1.1f );
        }
    }

    void DoCome( float dt )
    {
        float   k   = Mathf.Min( 1f , clock / T );
        Vector3 end = nest.door + nest.face * .34f + new Vector3( 0f , -.22f , 0f );
        Vector3 was = pos;
        pos = Curve( from , fromVel , end , nest.face * -.8f + new Vector3( 0f , 1.2f , 0f ) , k , T );
        KeepOut();
        vel = ( pos - was ) / Mathf.Max( .0001f , dt );
        // standing on its tail by the end, belly to the wall
        Vector3 stand = Vec.Unit( Vec.up + nest.face * -.35f , Vec.up );
        Frame( Vec.Unit( Vec.Mix( Vec.Unit( vel , fwd ) , stand , Vec.Smooth( .35f , .9f , k ) ) , fwd ) , Vec.Unit( Vec.Mix( Vec.up , nest.face , Vec.Smooth( .2f , .8f , k ) ) , up ) , dt , 17f , 12f );
        float brake = Vec.Smooth( .3f , .7f , k );
        beat  += ( .3f + .7f * brake - beat ) * Vec.Ease( 14f , dt );
        phase += dt * ( 7f + 4f * brake );
        foldL += -foldL * Vec.Ease( 12f , dt );
        foldR += -foldR * Vec.Ease( 12f , dt );
        lift  += ( .35f * brake - lift ) * Vec.Ease( 12f , dt );
        pose  += ( brake - pose ) * Vec.Ease( 12f , dt );
        if ( fear > .6f && k < .7f ) { stops = 3; Go( SwallowAct.Fly ); Pick(); return; }
        if ( k >= 1f ) { Go( SwallowAct.Cling ); stayFor = dice.Range( .35f , 1.3f ); }
    }

    void DoCling( float dt )
    {
        float k = Mathf.Clamp01( clock / .3f );
        pos = nest.door + nest.face * ( .34f - .1f * k ) + new Vector3( 0f , -.22f , 0f );
        vel = new Vector3( 0f , 0f , 0f );
        beat  += ( ( clock < .25f ? .8f : 0f ) - beat ) * Vec.Ease( 12f , dt );
        phase += dt * 11f;
        foldL += ( Vec.Smooth( .2f , .5f , clock ) - foldL ) * Vec.Ease( 16f , dt );
        foldR += ( Vec.Smooth( .2f , .5f , clock ) - foldR ) * Vec.Ease( 16f , dt );
        lift  += -lift * Vec.Ease( 10f , dt );
        pose  += ( .5f - pose ) * Vec.Ease( 6f , dt );
        Frame( Vec.Unit( Vec.up + nest.face * -.35f , Vec.up ) , nest.face , dt , 15f , 12f );
        if ( fear > .5f ) { TipOut(); return; }
        if ( clock > stayFor + .4f ) { GoIn(); goingIn = .34f; }
    }
}
}
