using LivingBirds;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// What a bird can have in its head that is bigger than its mood. The real world's meters , like the ways down the hill:
//   Fishes        flies out over the water , hangs there , folds up and falls in after a fish. Up again , dripping , and another go
//   HuntsBirds    climbs above another flock , picks one , shuts its wings and comes down through the middle of them. It nearly always misses
//   HuntsButterflies   goes after a butterfly , or anything that flutters , twisting after it and snapping. Every third time or so it has it
//   you chase it  it sprints and jinks just ahead of you until it is out of breath. Then it gives in and flies home , and you can follow it there
// The tunes are the older living birds' own ( BirdMind.cs: DoHunt , DoPlunge , DoStoop , DoFlee ).
public partial class CrystalBird
{
    enum Errand { None , ToTheWater , Hangs , Plunges , Under , Up , Climbs , Stoops , Runs , GoesHome , Snaps }

    Errand  errand;
    Vector3 rp , rv , goal , faces;                 // where it is and how it goes , out there
    double  errandT , hangs , again , nextHunt = -1 , breath = 1 , jinkIn , side1 = 1 , rung , yawR , wet1;
    Vector3 jink;
    int     goes;

    public bool Busy     { get { return errand != Errand.None; } }
    public bool Stooping { get { return errand == Errand.Stoops; } }
    public bool Spent    { get { return errand == Errand.GoesHome; } }
    public bool ledYou;                             // you followed it all the way. Whoever keeps the flock gives you something for it
    bool        homeward;                           // it is coming down there now. Nothing more to run from
    public Vector3 Heading { get { return rv; } }

    double Cruise { get { return Max( 7 , T.speed * S.size * 1.35 ); } }
    // some never leave the ground , the water or their cage
    bool Free1 { get { return S.hill != null && !S.caged && !Swims( q ) && !Downhill( q ) && !gone; } }

    // ── when does it begin
    void Errands()
    {
        if ( !Free1 ) return;
        if ( homeward ) {
            if ( down || ( again -= H ) < 0 ) homeward = false;
        }
        breath = Min( 1 , breath + H / ( q.chase.breath * 2 ) );
        if ( down || falling != null || !( aloft >= 0 ) || mind.set > .5 ) return;
        // you , right behind it
        if ( S.youHere && q.chase.runs && !homeward ) {
            Vector3 from = World - S.youAt; double d = Max( .01 , from.magnitude ) , closing = Vector3.Dot( S.youGo , from ) / d , nerve = q.chase.within + q.halfWide * S.size;
            if ( d < nerve * ( .3 + .7 * Cl( closing / 25 ) ) && closing > 5 && breath > .5 ) { Begins( Errand.Runs ); side1 = rnd.Next() < .5 ? -1 : 1; rung = 1; return; }
        }
        if ( q.hunts == Hunts.WhatIsThere ) return;
        if ( nextHunt < 0 ) nextHunt = q.hunting.every * ( .15 + .5 * rnd.Next() );
        if ( mind.shock > .4 || ( nextHunt -= H ) > 0 ) return;
        nextHunt = q.hunting.every * ( .6 + .8 * rnd.Next() ); goes = 1 + (int)( rnd.Next() * 2.6 );
        if ( q.hunts == Hunts.Fishes ) { if ( FindWater( World ) ) Begins( Errand.ToTheWater ); else nextHunt = 8; }
        else if ( S.preyHere ) { Begins( q.hunts == Hunts.HuntsButterflies ? Errand.Snaps : Errand.Climbs ); hangs = 0; jinkIn = 0; } else nextHunt = 3;
    }

    // the nearest water that is deep enough , more or less
    bool FindWater( Vector3 from )
    {
        double a = rnd.Next() * TAU;
        for ( int i = 0; i < 60; i++ ) {
            double r = 4 + 2.4 * i , f = a + i * 2.4; float x = from.x + (float)( Sin( f ) * r ) , z = from.z + (float)( Cos( f ) * r );
            if ( S.hill.Ground( x , z ) > S.hill.water - .7f || S.hill.Ground( x + 2f , z ) > S.hill.water - .3f || S.hill.Ground( x - 2f , z ) > S.hill.water - .3f ) continue;
            if ( S.inside != null && !S.inside( new Vector3( x , 0f , z ) ) ) continue;
            goal = new Vector3( x , S.hill.water + (float)( q.hunting.from * ( .8 + .4 * rnd.Next() ) ) , z ); return true;
        }
        return false;
    }

    // ── from its own way of flying to this one , and back. It is the same bird in the same place , only counted differently
    void Begins( Errand e )
    {
        if ( errand == Errand.None ) {
            rp = World; rv = ( v * S.size ).ToUnity; if ( rv.sqrMagnitude < 1f ) rv = ( Fwd( head ) * 2 ).ToUnity; yawR = 0;
            double by = aloft / S.size; Lift_( lineR , by ); Lift_( lineL , by ); for ( int i = 0; i < pastN; i++ ) past1[Then( i ) + 15] += by;
            aloft = 0; rises = 0; posing = false; like = Landing.Plainly; going = null; mz = null; fa = 0; over = 0; showing = null; stroll = way3 = null; wish = Wish.None; ask = Ask.None; asks = false; apart1 = 0; aside = null; hasAt2 = false; branch = -1; coming = false;
            Place( rp , rv , false ); before = p; floorWas = floor;
        }
        errand = e; errandT = 0;
    }
    void Ends()
    {
        errand = Errand.None; homeward = false; double z = p.y - lift , low = Min( Max( 1.5 , z ) , 3.5 ); aloft = Max( 0 , ( z - low ) * S.size ); double by = ( z - low );
        if ( aloft > 0 ) { p.y -= by; before.y = p.y; Lift_( lineR , -by ); Lift_( lineL , -by ); for ( int i = 0; i < pastN; i++ ) past1[Then( i ) + 15] -= by; }
        floor = air = under = floorWas = Max( S.hill.Ground( rp.x , rp.z ) , S.hill.water ); top = floor + aloft; slopeX = slopeZ = 0; rises = 0;
        s0 = Cl( s0 , 1 , T.speed * 1.7 ); vy = Cl( vy , -4 , 4 ); sl = 0; bout = true; past.Clear(); r = Cl( r , -60 , 60 ); phi = Cl( phi , -60 , 60 ); sub = false; CL = 1; dive = 0; stall = 0; u = 0;
        mind.psi = head; mind.set = 0; mind.spot = null; mind.go = 0; flyFor = 3 + 4 * rnd.Next(); falling = null; before = p;
    }

    static Vector3 Unit1( Vector3 a , Vector3 or ) { float m = a.magnitude; return m > .0001f ? a / m : or; }
    static Vector3 Level( Vector3 a ) { a.y = 0f; return a; }
    // as hard as it can , and no harder
    void Pulls( Vector3 to , double nimble )
    {
        Vector3 d = to - rv; float most = (float)( nimble * ( 9 + 1.6 * Cruise ) * H ) , m = d.magnitude; rv += m > most ? d * ( most / m ) : d;
    }

    // ── one sixtieth of a second of it
    void Errand_()
    {
        const float h = (float)H; errandT += H; double work = .7 , tuck = 0 , c = Cruise; bool hover = false; Vector3 here = rp , ahead = Unit1( rv , Fwd( head ).ToUnity ); grown = Min( 1 , grown + h * 3.5 );
        float sea = S.hill.water , land1 = S.hill.Ground( rp.x , rp.z );
        switch ( errand ) {
            case Errand.ToTheWater: {
                Vector3 d = goal - rp; Pulls( Unit1( d , ahead ) * (float)( c * ( d.magnitude < 9f ? .55 : 1.15 ) ) , 1.1 ); work = .55 + .4 * Cl( d.y / 6 );
                m_look = goal; if ( d.magnitude < 2.4f || Vector3.Dot( d , rv ) < 0f && d.magnitude < 5f ) { errand = Errand.Hangs; errandT = 0; hangs = q.hunting.hangs ? .7 + 1.2 * rnd.Next() : .12; faces = Unit1( Level( rv ) , Fwd( head ).ToUnity ); }
                else if ( errandT > 16 ) { Ends(); return; }
                break; }
            case Errand.Hangs: {
                // hanging there , head dead still , making up its mind
                hover = q.hunting.hangs; if ( hover ) { Pulls( new Vector3( (float)Sin( errandT * 1.7 + luck * 9 ) * .35f , (float)Sin( errandT * 2.3 ) * .35f + ( goal.y - rp.y ) * .5f , 0f ) , 1.6 ); work = .95; }
                m_look = new Vector3( rp.x + faces.x , sea , rp.z + faces.z );
                if ( errandT > hangs ) { errand = Errand.Plunges; errandT = 0; goal = new Vector3( rp.x + faces.x * ( hover ? 1f : 4f ) , sea , rp.z + faces.z * ( hover ? 1f : 4f ) ); }
                break; }
            case Errand.Plunges: {
                // wings shut , nearly straight down
                Vector3 d = goal - rp; Pulls( Unit1( d + Vector3.down * .6f , Vector3.down ) * (float)Max( 13 , c * 1.7 ) , 2.6 ); tuck = Sm( 0 , .25 , errandT ); work = 0; m_look = goal;
                if ( rp.y <= sea + .1f || errandT > 4 ) {
                    if ( land1 > sea - .3f ) { errand = Errand.Up; errandT = 0; rv = new Vector3( rv.x * .4f , (float)c * .5f , rv.z * .4f ); break; }        // that was a sandbank
                    V3 w = p.OnGround; S.Splash( w , 12 , 2.2 ); S.Ring( w , 3.2 , 2.2 ); S.Bubbles( new V3( w.x , -.6 , w.z ) , 14 , q.halfWide * .7 , v * .4 ); errand = Errand.Under; errandT = 0; wet1 = 1;
                }
                break; }
            case Errand.Under: {
                rv *= 1f - (float)Ease( 5.5 ); float deep = Mathf.Max( land1 + .35f , sea - 1.9f ); if ( rp.y < deep ) rv.y = Mathf.Max( rv.y , .6f ); tuck = 1 - Sm( .25 , .6 , errandT ); work = Sm( .3 , .55 , errandT );
                if ( errandT > .35 ) Pulls( Unit1( Level( rv ) , faces ) * 2.2f + Vector3.up * 7.5f , 2.4 );
                if ( errandT > .35 && rp.y > sea - .05f ) { V3 w = p.OnGround; S.Splash( w , 7 , 1.5 ); errand = Errand.Up; errandT = 0; rv = Unit1( Level( rv ) , faces ) * (float)( c * .55 ) + Vector3.up * (float)( c * .6 ); mind.x[0] *= .5; goes--; }
                break; }
            case Errand.Up: {
                Pulls( Unit1( Level( rv ) , ahead ) * (float)( c * .8 ) + Vector3.up * (float)( c * .38 * Sm( 1.6 , .4 , errandT ) ) , .8 ); work = 1.1 * Sm( 2 , 1 , errandT ) + .35;
                if ( errandT > 1.3 ) { if ( q.hunts == Hunts.Fishes && goes > 0 && FindWater( rp ) ) { errand = Errand.ToTheWater; errandT = 0; } else { Ends(); return; } }
                break; }
            case Errand.Climbs: {
                // above them , out of the sun
                if ( !S.preyHere || errandT > 26 ) { Ends(); return; }
                Vector3 d = S.preyAt + S.preyGo * .35f - rp , to = d + Vector3.up * 26f; m_look = S.preyAt; Pulls( Unit1( to , ahead ) * (float)Max( 15 , c * 1.9 ) , 1.2 ); work = .8 + .4 * Cl( to.y / 14 );
                if ( Level( d ).magnitude < 24f && d.y < -14f ) { errand = Errand.Stoops; errandT = 0; }
                break; }
            case Errand.Stoops: {
                Vector3 d = S.preyAt + S.preyGo * .2f - rp; m_look = S.preyAt; Pulls( Unit1( d , ahead ) * (float)Max( 32 , c * 3.6 ) , 2.6 ); tuck = Sm( 0 , .3 , errandT ); work = 0;
                if ( !S.preyHere || d.magnitude < 2.2f || d.y > -.5f || errandT > 5 || rp.y < Mathf.Max( land1 , sea ) + 3f ) { errand = Errand.Up; errandT = 0; goes = 0; rv *= .75f; rv.y = Mathf.Abs( rv.y ) * .3f; mind.x[0] *= .4; }
                break; }
            case Errand.Snaps: {
                // it isn't faster than a butterfly turns: past it , round , and at it again
                if ( !S.preyHere || errandT > 13 || goes <= 0 ) { errand = Errand.Up; errandT = 0; break; }
                Vector3 d = S.preyAt + S.preyGo * .15f - rp; float m = d.magnitude; m_look = S.preyAt;
                if ( ( jinkIn -= H ) > 0 ) { Pulls( Unit1( ahead + Vector3.up * .35f , ahead ) * (float)( c * 1.05 ) , .9 ); work = .6; break; }
                Pulls( Unit1( d , ahead ) * (float)( Max( 9 , c * 1.3 ) * ( m < 4f ? .8 : 1 ) ) , 1.7 ); work = 1 - .7 * Sm( 7 , 2 , m ); tuck = .25 * Sm( 6 , 1.5 , m );
                if ( m < .8 + q.halfWide * S.size * .35 ) { if ( rnd.Next() < .34 ) { S.preyCaught = true; mind.x[0] *= .3; goes = 0; } else { goes--; jinkIn = .5 + .5 * rnd.Next(); } }
                break; }
            default: Runs( ref work , ahead , land1 , sea ); if ( errand == Errand.None ) return; break;
        }
        rp += rv * h;
        // the ground is still the ground
        float lowest = errand == Errand.Under ? land1 + .25f : errand == Errand.Plunges ? Mathf.Max( land1 + .3f , sea - .5f ) : Mathf.Max( land1 + .5f , sea + .9f * ( errand == Errand.Up ? Mathf.Clamp01( (float)errandT * 1.6f ) - .1f : 1f ) );
        if ( rp.y < lowest ) { rp.y = lowest; if ( rv.y < 0f ) rv.y = errand == Errand.Up ? 1f : 0f; }
        else if ( errand != Errand.Plunges && errand != Errand.Under && errand != Errand.Stoops ) {
            float soon = Mathf.Max( S.hill.Ground( rp.x + rv.x * .7f , rp.z + rv.z * .7f ) , sea ) + 1.6f; if ( rp.y + rv.y * .7f < soon ) rv.y += ( soon - rp.y - rv.y * .7f ) * 5f * h;
        }
        Place( rp , rv , false ); if ( errand == Errand.Under || errand == Errand.Plunges ) slopeX = slopeZ = 0;
        sub = errand == Errand.Under;
        Flying( hover ? faces * .5f : rv , work , tuck , hover );
        // what it brought up with it runs off
        if ( wet1 > 0 && !sub ) { wet1 -= H / 1.6; if ( rnd.Next() < wet1 * .5 ) S.Drop( new V3( p.x + ( rnd.Next() - .5 ) * .6 , p.y , p.z + ( rnd.Next() - .5 ) * .6 ) , new V3( v.x * .5 , v.y * .3 , v.z * .5 ) ); }
    }
    Vector3 m_look;

    // Ahead of you and off to one side , on a curve you can follow. It sprints when you are on its tail and eases off when you drop back , so you are never just left behind
    void Runs( ref double work , Vector3 ahead , float land1 , float sea )
    {
        if ( !S.youHere ) { Ends(); return; }
        Vector3 from = rp - S.youAt; float d = Mathf.Max( .01f , from.magnitude ) , ys = S.youGo.magnitude; double nerve = q.chase.within + q.halfWide * S.size , closing = Vector3.Dot( S.youGo , from ) / d , wt = Cl( ( q.halfWide - 1.2 ) / 3 );
        if ( d < nerve * ( .3 + .7 * Cl( closing / 25 ) ) ) rung = Min( 1.4 , rung + H * 8 ); else rung = Max( 0 , rung - H * .45 );
        if ( d < nerve * 1.5 + 10 ) breath = Max( 0 , breath - H * ( 1 / q.chase.breath + 1 / ( q.chase.breath * 2 ) ) );
        Vector3 away = from / d , fwd = ys > 2f ? S.youGo / ys : away , across = away - fwd * Vector3.Dot( away , fwd ) , right = new Vector3( fwd.z , 0f , -fwd.x );
        if ( across.magnitude < .12f ) across = right * (float)side1; across = Unit1( across , right );
        double t = S.clock * Mix( 2.3 , .7 , wt ) + luck * 30 , weave = Sin( t ) + .5 * Sin( t * 1.7 + 2 );
        Vector3 dir = away * .8f + fwd * .55f + across * .4f + right * (float)( weave * Mix( .75 , .3 , wt ) ); dir.y = dir.y * .45f + .28f * (float)Sin( t * .8 + 4 );
        double room = Cl( ( d - 5 ) / ( nerve + 12 ) ) , s = Max( ys , 7 ) * q.chase.pace * Mix( 1.18 , .7 , room );
        if ( breath <= 0 ) errand = Errand.GoesHome;
        if ( errand == Errand.GoesHome ) {
            Vector3 h1 = S.at + new Vector3( (float)( ( S.home.x + strays.x ) * S.size ) , 0f , (float)( ( S.home.z + strays.z ) * S.size ) ); h1.y = Mathf.Max( S.hill.Ground( h1.x , h1.z ) , sea ) + 3f; Vector3 to1 = h1 - rp;
            s *= .62; dir = Unit1( to1 , dir ) + dir * .22f; rung = Max( rung , .3 );
            if ( Level( to1 ).magnitude < 13f && rp.y < h1.y + 9f ) { bool with = d < 45f; Ends(); flyFor = 0; ComeDown(); homeward = true; ledYou = with; again = 14; breath = .3; return; }
            if ( d > 90f || errandT > 70 ) { Ends(); breath = .4; return; }
        }
        // just as you are about to touch it: a jink. It costs breath
        else if ( ( jinkIn -= H ) < 0 && closing > 6 && d / closing < .34 && q.chase.jinks > 0 ) {
            Vector3 r1 = Vector3.Dot( right , from ) < 0f ? right * -1f : right; double k = q.chase.jinks; rv += r1 * (float)Mix( 5 , 17 , k ) + Vector3.up * (float)Mix( 1 , 6 , k );
            pp += ( Vector3.Dot( r1 , Right().ToUnity ) > 0f ? 1 : -1 ) * ( k > .5 ? 520 : 200 ); breath = Max( .01 , breath - .10 ); jinkIn = Mix( 4 , .7 , k );
        }
        s = Cl( s , Cruise * .9 , Cruise * 3.2 ); Vector3 to = Unit1( dir , away ) * (float)s; if ( rp.y - Mathf.Max( land1 , sea ) > 24f ) to.y -= (float)s * .3f;
        // and not into each other
        foreach ( CrystalBird b in S.birds ) if ( b != this && b.Busy ) { Vector3 e = rp - b.rp; float l = e.magnitude; if ( l < 4f && l > .01f ) to += e * ( ( 4f - l ) / l * 1.6f ); }
        Pulls( to , errandT < 1.2 ? 2.4 : 1.4 ); work = .6 + .5 * ( 1 - room ); m_look = rung > .8 && rnd.Next() < .02 ? S.youAt : rp + ahead * 9f;
        if ( errand == Errand.Runs && rung < .12 && errandT > 1.4 ) Ends();
    }

    // ── what the body makes of it: it banks into where it is going , beats as hard as it works , and shuts when it falls
    void Flying( Vector3 vel , double work , double tuck , bool hover )
    {
        const double h = H; double fast = Hyp( vel.x , vel.z ) , climbs = Math2( vel.y , Max( .5 , fast ) ); CrystalMind m = mind; V3 d = new V3( vel );
        double to = fast > .4 ? Wrap( YawTo( d ) - head ) : 0 , quick = Mix( 9 , 4.5 , Cl( ( q.halfWide - 1.2 ) / 3 ) ) * Mix( 1 , T.quick , .5 ); yawR += ( ( to * quick * 1.7 ) - yawR ) * Ease( quick * 1.7 ); yawR = Cl( yawR , -420 , 420 ); head += yawR * h; r = yawR;
        double ph0 = phi , phiTo = hover ? 6 * Sin( errandT * 3.1 ) : Cl( yawR * Max( 5 , fast ) * .030 , -72 , 72 ) , thTo = hover ? 34 : Cl( climbs * .86 , -84 , 62 ) + 3 * work;
        phi += Wrap( phiTo - phi ) * Ease( 7 ) + pp * h; pp *= 1 - Ease( 5 ); th += Wrap( thTo - th ) * Ease( tuck > .3 ? 13 : 8 ) + qq * h; qq *= 1 - Ease( 9 );
        // beats
        flap += ( work * ( 1 - tuck ) - flap ) * Ease( 9 ); amp = flap; double beat = Floor( ph ); float[] phrase = q.beat.phrase;
        if ( flap > .10 ) ph += q.beat.perSecond * ( .9 + .75 * work ) * h * ( phrase.Length > 0 ? phrase[Turn( beat , phrase.Length )] : 1 ); else { double g = .17 + Round( ph - .17 ); ph += ( g - ph ) * Ease( 4 ); }
        if ( Floor( ph ) != beat ) { g1 = 1 + ( rnd.Next() - .5 ) * T.uneven; g2 = 1 + ( rnd.Next() - .5 ) * T.uneven; }
        u += ( Cl( to / 40 , -1 , 1 ) - u ) * Ease( 8 ); CL += ( 1 + .5 * flap - CL ) * Ease( 6 ); br += ( ( hover ? .55 : 0 ) - br ) * Ease( 6 ); stall *= 1 - Ease( 6 ); dive += ( tuck - dive ) * Ease( 9 ); tl += ( .8 - tl ) * Ease( 4 );
        for ( int i = 0; i < 2; i++ ) {
            int sd = i == 0 ? 1 : -1; am[i] = flap * ( i == 0 ? g1 : g2 ) * ( 1 - u * sd * .3 ); ex[i].To( Cl( 1 - .55 * tuck - .30 * Max( 0 , u * sd ) , .35 , 1.06 ) ); ld[i].To( Cl( .35 * flap + Abs( phi ) * .006 - .5 * tuck , -1 , 2 ) );
            hit[i] *= Exp( -h * 4 ); fl[i].To( .80 * tuck ); if ( tuck > .5 ) fl[i].Pin( .80 * tuck , .06 );
        }
        // it looks at what it is after
        V3 look = new V3( m_look - rp ); double ly = Wrap( YawTo( look ) - head ) , lp = Math2( look.y , Max( .5 , look.Flat ) ); m.LookAway( Cl( ly , -58 , 58 ) , Cl( lp - th * .5 , -60 , 40 ) , .15 ); m.go = 0; m.set = 0; m.spot = null;
        cr.To( 0 ); sq.To( 0 ); op.To( 0 ); al.To( Cl( .5 + .4 * rung ) ); tw.To( Cl( -u * 24 - pp * .05 , -30 , 30 ) ); ty.To( -yawR * .10 ); te.To( hover ? -26 : tuck * -4 + 4 - 6 * Push( ph ) * flap ); tf.To( Cl( ( hover ? .95 : .12 + .4 * Abs( u ) ) * ( 1 - tuck ) ) );
        tip[0] = opp.To( 0 ); oy.To( 0 ); tip[0] = oy.x; tip[1] = opp.x; tip[2] = oz.To( 0 ); tall *= 1 - Ease( 9 ); noseUp *= 1 - Ease( 9 ); thrust = th2.To( tuck * 5 ); toe = 0; spread[0] = spread[1] = 0; tuckIn *= 1 - Ease( 6 ); shk = 0; flip = 0;
    }
    static double Math2( double y , double x ) { return System.Math.Atan2( y , x ) / RAD; }
}
}
