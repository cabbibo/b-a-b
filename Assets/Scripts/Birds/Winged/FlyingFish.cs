using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Flying fish. Under water they're a shoal of quick silver fish with their wings shut. Hunt them and they come up
// through the face of a wave, throw four wings open, and scull along the top with only the tail still in the sea,
// getting faster, until a crest throws them off. Then they glide, wings dead level, riding the cushion of air just
// over the water, and when that runs out they either dip the tail and go again, or shut everything and go in.
//
// I've only seen these in stills and studies ( tail 50 to 70 beats a second, 15 to 20 metres a second, up to 50
// metres a glide, tail back in for another go ). In the stills the wings stay level even when the body points up.

public enum FishAct { Swim , Rise , Taxi , Glide , Plunge , Flop }

public class FishShoal
{
    public Wilds   wild;
    public Vector3 home;                        // the middle of their water
    public float   roam = 30f;
    public float   deep = 2.6f;                 // how far under the waves
    public Vector3 lead;
    public Vector3 heading = new Vector3( 1f , 0f , 0f );
    public List<FlyingFish> fish = new List<FlyingFish>();
    public Dice    dice;
    public float   next = 5f;                   // when they'll next go up for no reason you can see
    float t;

    public FishShoal( Wilds w , Vector3 at , float how , uint seed ) { wild = w; home = at; lead = at; roam = how; dice = new Dice( seed ); }

    public void Settle( int many , uint seed )
    {
        for ( int i = 0; i < many; i++ ) {
            FlyingFish f = new FlyingFish( this , new Vector3( home.x + dice.Range( -6f , 6f ) , wild.Sea( home.x , home.z ) - deep , home.z + dice.Range( -6f , 6f ) ) , seed + (uint)i * 5u );
            fish.Add( f );
            wild.all.Add( f );
        }
    }

    public void Step( float dt )
    {
        t += dt;
        Vector3 back = Vec.Flat( home - lead );
        float   far  = back.magnitude;
        float   turn = Mathf.Sin( t * .31f ) * .5f + Mathf.Sin( t * .83f + 1f ) * .4f;
        heading = Vec.Turn( heading , Vec.up , turn * dt );
        if ( far > roam ) heading = Vec.Unit( heading + back * ( dt * 1.2f / far ) , heading );
        lead += heading * ( 4.2f * dt );
        lead.y = wild.Sea( lead.x , lead.z ) - deep;
        next -= dt;
        if ( next < 0f ) { next = dice.Range( 13f , 24f ); Spook( lead - heading * 12f , 1f ); }
    }

    // Everybody up, nearest first, away from whatever it was.
    public void Spook( Vector3 from , float share )
    {
        foreach ( FlyingFish f in fish ) {
            if ( f.act != FishAct.Swim || dice.Next() > share ) continue;
            float d = ( f.pos - from ).magnitude;
            f.Scare( from , d / 26f + .25f * dice.Next() );
        }
        if ( next < 4f ) next = 4f + 5f * dice.Next();
    }
}

public class FlyingFish : Winged
{
    public FishShoal shoal;
    public FishAct   act = FishAct.Swim;

    Vector3 place;                              // its place in the shoal
    float   goIn = -1f;                         // about to go up
    Vector3 dir;                                // which way it goes
    int     again;                              // how many more times it can dip the tail and carry on
    float   ringIn;
    float   ringSide = 1f;
    float   taxiFor;
    float   bend;
    float   swimBeat = 2f;
    float   nose;                               // how far the body points up while the wings stay level

    public FlyingFish( FishShoal s , Vector3 at , uint seed ) : base( s.wild , at , seed )
    {
        shoal  = s;
        span   = 1.5f + .4f * luck;
        speed  = 5f;
        fat    = .5f;
        grip   = 4f;
        strong = 40f;
        nerve  = 17f;
        catchRadius = 1.7f;
        foldL  = 1f;
        foldR  = 1f;
        place  = new Vector3( dice.Range( -1f , 1f ) , dice.Range( -.5f , .4f ) , dice.Range( -1f , 1f ) );
        fwd    = s.heading;
        vel    = fwd * speed;
    }

    void Go( FishAct a ) { act = a; clock = 0f; }

    public override string Says()
    {
        if ( act == FishAct.Swim )   return goIn > 0f ? "Something's behind them." : "Swimming with the shoal.";
        if ( act == FishAct.Rise )   return "Coming up fast.";
        if ( act == FishAct.Taxi )   return "Sculling along the top.";
        if ( act == FishAct.Glide )  return again > 0 ? "Gliding on the air above the water." : "Last glide.";
        if ( act == FishAct.Flop )   return "Oh no. Not water.";
        return "Wings shut, and in.";
    }

    public void Scare( Vector3 from , float delay )
    {
        if ( act != FishAct.Swim || goIn > 0f ) return;
        goIn = delay + .02f;
        dir  = Vec.Unit( Vec.Unit( Vec.Flat( pos - from ) , shoal.heading ) + shoal.heading * .7f , shoal.heading );
        dir  = Vec.Turn( dir , Vec.up , dice.Range( -.42f , .42f ) );
    }

    public override void Step( float dt )
    {
        clock += dt;
        NoticeYou( dt );
        // you, low over the water, are a hunter
        if ( act == FishAct.Swim && fear > .5f && wild.youAreHere && wild.yourVelocity.magnitude > 5f && goIn < 0f ) shoal.Spook( wild.you , .8f );
        if      ( act == FishAct.Swim )   DoSwim( dt );
        else if ( act == FishAct.Rise )   DoRise( dt );
        else if ( act == FishAct.Taxi )   DoTaxi( dt );
        else if ( act == FishAct.Glide )  DoGlide( dt );
        else if ( act == FishAct.Plunge ) DoPlunge( dt );
        else                              DoFlop( dt );
        if ( act == FishAct.Taxi || act == FishAct.Glide || act == FishAct.Plunge ) if ( Stranded() ) { Go( FishAct.Flop ); hop = 0f; }
    }

    // ── Under ────────────────────────────────────────────────────────────────────────────────────
    void DoSwim( float dt )
    {
        // each has a place in the shoal, and the shoal slowly turns itself inside out
        float   a = wild.time * .23f + luck * 6.28f;
        float   r = 1.6f + Mathf.Sqrt( shoal.fish.Count ) * .62f;
        Vector3 q = Vec.Turn( new Vector3( place.x * r , 0f , place.z * r ) , Vec.up , .5f * Mathf.Sin( a ) );
        q.y = place.y * 2.4f + .5f * Mathf.Sin( a * 2.3f );
        Vector3 to = shoal.lead + q - pos;
        float   l  = to.magnitude;
        to = shoal.heading * 4.2f + to * ( .9f + .4f * luck );
        float   m  = to.magnitude;
        float   most = l > 9f ? 10f : 6.5f;
        if ( m > most ) to = to * ( most / m );

        // stay under the wave that's there now, and off the bottom
        float sea = wild.Sea( pos.x , pos.z );
        if ( pos.y > sea - 1.1f ) to.y = Mathf.Min( to.y , ( sea - 1.1f - pos.y ) * 5f );
        to = Around( to , dt , .7f );
        Move( to , dt , .8f );
        if ( pos.y > sea - .5f ) { pos.y = sea - .5f; if ( vel.y > 0f ) vel.y = 0f; }
        Lean( dt , 14f , 7f , 6f );

        // the tail does the work, in bursts
        float work = Mathf.Clamp01( ( vel.magnitude - 2.5f ) / 5f );
        swimBeat += ( 1.6f + 3.4f * work - swimBeat ) * Vec.Ease( 5f , dt );
        phase += dt * swimBeat;
        beat  += ( .35f + .5f * work - beat ) * Vec.Ease( 5f , dt );
        Shut( dt , 10f );
        nose  += -nose * Vec.Ease( 8f , dt );
        pose   = nose;

        if ( goIn > 0f ) {
            goIn -= dt;
            if ( goIn <= 0f ) { goIn = -1f; again = (int)( dice.Next() * 2.7f ); Go( FishAct.Rise ); }
        }
    }

    void Shut( float dt , float quick )
    {
        foldL += ( 1f - foldL ) * Vec.Ease( quick , dt );
        foldR += ( 1f - foldR ) * Vec.Ease( quick , dt );
        lift  += -lift * Vec.Ease( quick , dt );
    }

    // Flat out for the surface, wings shut, at a low angle.
    void DoRise( float dt )
    {
        float   v  = Mathf.Min( 15f , vel.magnitude + 26f * dt );
        Vector3 up1 = new Vector3( 0f , Mathf.Sin( .42f ) , 0f );
        Vector3 to = ( dir * Mathf.Cos( .42f ) + up1 ) * v;
        to = Around( to , dt , .4f );
        vel += ( to - vel ) * Vec.Ease( 9f , dt );
        pos += vel * dt;
        KeepOut();
        pull = new Vector3( 0f , 0f , 0f );
        Lean( dt , 14f , 13f , 6f );
        phase += dt * 6.5f;
        beat  += ( 1f - beat ) * Vec.Ease( 9f , dt );
        Shut( dt , 14f );
        if ( pos.y + fwd.y * .5f > wild.Sea( pos.x + fwd.x * .5f , pos.z + fwd.z * .5f ) ) {
            // out through the face of the wave
            wild.Show( Mark.Splash , pos + fwd * .5f , vel * .35f , .8f );
            StartTaxi( .55f );
        } else if ( clock > 2.5f ) Go( FishAct.Swim );
    }

    void StartTaxi( float how )
    {
        Go( FishAct.Taxi );
        taxiFor = how + .5f * dice.Next();
        ringIn  = 0f;
        bend    = dice.Range( -.35f , .35f );
    }

    // ── On top ───────────────────────────────────────────────────────────────────────────────────
    void Open( float dt )
    {
        // they snap open, front pair first ( the shader brings the back pair a moment later )
        foldL += ( 0f - foldL ) * Vec.Ease( 20f , dt );
        foldR += ( 0f - foldR ) * Vec.Ease( 20f , dt );
    }

    void Steer( float dt , float how )
    {
        // away from you if you're behind it, and otherwise a slow curve of its own
        float t = bend;
        if ( wild.youAreHere && distance < 26f ) {
            Vector3 s = Vec.Cross( Vec.up , dir );
            float   o = Vector3.Dot( pos - wild.you , s );
            t += Mathf.Clamp( o * .3f , -1f , 1f ) * ( spent ? .2f : 1f );
        }
        Vector3 back = Vec.Flat( shoal.home - pos );
        if ( back.magnitude > shoal.roam * 1.5f ) t += Mathf.Clamp( Vector3.Dot( back , Vec.Cross( Vec.up , dir ) ) * .1f , -1f , 1f ) * 1.3f;
        // not into the rocks, or up onto them: look along the water, not along the air
        Vector3 low = new Vector3( pos.x , wild.Sea( pos.x , pos.z ) - .6f , pos.z );
        if ( wild.Clear( low , dir , .5f , 18f ) < 17f ) t += wild.Clear( low , Vec.Turn( dir , Vec.up , .7f ) , .5f , 18f ) > wild.Clear( low , Vec.Turn( dir , Vec.up , -.7f ) , .5f , 18f ) ? 2.4f : -2.4f;
        dir  = Vec.Unit( Vec.Turn( dir , Vec.up , t * how * dt ) , dir );
        turning += ( t * how - turning ) * Vec.Ease( 6f , dt );
    }
    float turning;

    void DoTaxi( float dt )
    {
        Steer( dt , .7f );
        float v = Mathf.Min( 22f , Vec.Flat( vel ).magnitude + 13f * dt );
        // the tail stays in the wave, so the whole fish rides up and down it
        float sea   = wild.Sea( pos.x , pos.z );
        float ahead = wild.Sea( pos.x + dir.x * 1.6f , pos.z + dir.z * 1.6f );
        float slope = ( ahead - sea ) / 1.6f;
        float want  = sea + .42f;
        float vy    = slope * v + ( want - pos.y ) * 11f;
        vel = dir * v + new Vector3( 0f , vel.y + ( vy - vel.y ) * Vec.Ease( 22f , dt ) , 0f );
        pos += vel * dt;
        if ( pos.y < sea + .1f ) pos.y = sea + .1f;
        KeepOut();
        nose += ( .46f - nose ) * Vec.Ease( 9f , dt );
        pose  = nose;
        Level( dt , slope * .6f );
        phase += dt * 13f;
        beat  += ( 1f - beat ) * Vec.Ease( 14f , dt );
        Open( dt );
        lift  += ( .1f - lift ) * Vec.Ease( 9f , dt );

        // the tail writes a zigzag on the water
        ringIn -= dt;
        if ( ringIn <= 0f ) {
            ringIn   = .05f;
            ringSide = -ringSide;
            Vector3 s = Vec.Cross( Vec.up , dir );
            Vector3 p = pos - dir * .75f + s * ( ringSide * .22f );
            wild.Show( Mark.Ring , new Vector3( p.x , sea , p.z ) , s * ( ringSide * 1.5f ) , .5f );
        }
        // off the top of a crest if there is one, and off anyway when it's fast enough
        bool crest = slope < -.05f && clock > .22f && v > 16f;
        if ( crest || clock > taxiFor ) {
            Go( FishAct.Glide );
            vel.y = Mathf.Max( vel.y , 1.4f ) + 1.2f + dice.Next() * 1.1f;
        }
    }

    void Level( float dt , float climb )
    {
        // wings level, whatever the body's doing; only a turn tips them
        Vector3 f = Vec.Unit( dir + new Vector3( 0f , climb , 0f ) , fwd );
        Vector3 s = Vec.Cross( Vec.up , dir );
        Frame( f , Vec.Unit( Vec.up + s * ( turning * .75f + .05f * Mathf.Sin( wild.time * 5f + luck * 20f ) ) , Vec.up ) , dt , 11f , 6f );
    }

    void DoGlide( float dt )
    {
        Steer( dt , .85f );
        float v   = Vec.Flat( vel ).magnitude;
        float sea = wild.Sea( pos.x , pos.z );
        float h   = pos.y - sea;
        // close to the water the air holds you up better. That cushion is the whole trick
        float soft = Mathf.Exp( -Mathf.Max( 0f , h - .3f ) / .9f );
        float hold = ( v / 20f ) * ( v / 20f ) * ( 3.7f + 3.6f * soft );
        // and it's what lifts them over the next crest
        float ahead = wild.Sea( pos.x + dir.x * 4f , pos.z + dir.z * 4f );
        if ( ahead + .5f > pos.y && v > 12f ) hold += 9f * Mathf.Clamp01( ( ahead + .9f - pos.y ) / 1.2f );
        float vy = vel.y + ( hold - 5.4f - vel.y * .5f ) * dt;
        v  -= ( 2.3f + .9f * Mathf.Abs( turning ) ) * dt;
        vel = dir * v + new Vector3( 0f , vy , 0f );
        pos += vel * dt;
        KeepOut();
        nose += ( .1f + Mathf.Clamp( -vy * .05f , -.05f , .16f ) - nose ) * Vec.Ease( 5f , dt );
        pose  = nose;
        Level( dt , vy / Mathf.Max( 5f , v ) * .8f );
        beat  += -beat * Vec.Ease( 9f , dt );
        Open( dt );
        lift  += ( .16f + .04f * Mathf.Sin( wild.time * 9f + luck * 30f ) - lift ) * Vec.Ease( 9f , dt );

        sea = wild.Sea( pos.x , pos.z );
        if ( pos.y < sea + .34f && clock > .15f ) {
            if ( again > 0 && !spent && v > 9f ) { again--; if ( pos.y < sea + .1f ) pos.y = sea + .1f; wild.Show( Mark.Ring , new Vector3( pos.x , sea , pos.z ) , vel * .1f , 1f ); StartTaxi( .35f ); }
            else Go( FishAct.Plunge );
        }
    }

    // ── Oh no ────────────────────────────────────────────────────────────────────────────────────
    // Now and then one lands on something that isn't the sea ( ships' decks, in life ). It flips itself back in.
    float hop;
    float flip;
    bool Stranded()
    {
        float sea = wild.Sea( pos.x , pos.z );
        return pos.y > sea + .15f && wild.Room( pos ) < fat * .75f && wild.Room( new Vector3( pos.x , sea - .3f , pos.z ) ) < .2f;
    }

    void DoFlop( float dt )
    {
        float sea = wild.Sea( pos.x , pos.z );
        hop -= dt;
        vel += new Vector3( 0f , -15f * dt , 0f );
        if ( wild.Room( pos ) < fat * .62f && vel.y < .5f ) {
            vel = vel * ( 1f - Vec.Ease( 12f , dt ) );
            if ( hop < 0f ) {
                Vector3 out1 = Vec.Unit( Vec.Flat( shoal.home - pos ) , dir );
                dir  = Vec.Turn( out1 , Vec.up , dice.Range( -.6f , .6f ) );
                vel  = dir * dice.Range( 2.2f , 3.8f ) + new Vector3( 0f , dice.Range( 3.6f , 5.4f ) , 0f );
                flip = dice.Range( -9f , 9f );
                hop  = .5f + .5f * dice.Next();
            }
        }
        pos += vel * dt;
        KeepOut();
        phase += dt * 9f;
        beat  += ( 1f - beat ) * Vec.Ease( 9f , dt );
        foldL += ( .55f - foldL ) * Vec.Ease( 9f , dt );
        foldR += ( .75f - foldR ) * Vec.Ease( 9f , dt );
        nose  += -nose * Vec.Ease( 9f , dt );
        pose   = nose;
        // over and over in the air, flat on its side when it lands
        flip *= 1f - Vec.Ease( wild.Room( pos ) < fat * .7f ? 14f : 1f , dt );
        Vector3 side = Vec.Turn( up , fwd , flip * dt );
        Frame( Vec.Unit( dir + new Vector3( 0f , vel.y * .12f , 0f ) , fwd ) , side , dt , 8f , 60f );
        if ( pos.y < sea ) { wild.Show( Mark.Splash , new Vector3( pos.x , sea , pos.z ) , vel * .3f , .8f ); vel = dir * 5f; Go( FishAct.Plunge ); }
    }

    // Everything shut, nose down, hardly a splash.
    void DoPlunge( float dt )
    {
        bool  was = pos.y > wild.Sea( pos.x , pos.z );
        float v   = vel.magnitude;
        Vector3 to = dir * ( v * .9f ) + new Vector3( 0f , -v * .55f , 0f );
        vel += ( to - vel ) * Vec.Ease( 6f , dt );
        if ( !was ) vel = vel * ( 1f - Vec.Ease( 1.6f , dt ) );
        pos += vel * dt;
        KeepOut();
        Shut( dt , 24f );
        nose += -nose * Vec.Ease( 14f , dt );
        pose  = nose;
        beat += ( .3f - beat ) * Vec.Ease( 6f , dt );
        phase += dt * 3f;
        pull = new Vector3( 0f , 0f , 0f );
        Lean( dt , 14f , 12f , 6f );
        float sea = wild.Sea( pos.x , pos.z );
        if ( was && pos.y <= sea ) wild.Show( Mark.Splash , new Vector3( pos.x , sea , pos.z ) , vel * .25f , .55f );
        if ( pos.y < sea - 1.6f || clock > 1.4f ) { Go( FishAct.Swim ); breath = 1f; spent = false; }
    }
}
}
