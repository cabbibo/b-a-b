using LivingBirds;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Birds that wait for you. They sit , and look about , and breathe , with the same mind as all the others , only nobody leaves. Then you come close.
//   FliesUp         the whole lot of them at once , straight up , and they come down again when you have gone
//   BouncesDown     up , and down the hill away from you , a hop at a time , for as long as you are there. Your Gravity BounceDown birds
//   SlidesToTheSea  up , over the edge , a bounce or two , and on its belly all the way into the sea. The penguins: it is their own way down ( BirdSlope.cs )
// Out there it works in the real world's meters. The body knows nothing about that: it is thrown about and does what a body does.
public partial class CrystalBird
{
    // it never flies: it goes down the hill , so it lives on dry land whatever else it can do
    public static bool Downhill( CrystalBirdSO q ) { return q.wakes == Wakes.BouncesDown || q.wakes == Wakes.SlidesToTheSea; }
    public static bool InTrees( CrystalBirdSO q )  { return CrystalTree.Off( q.sits ) && !Downhill( q ); }

    public bool   gone;                             // in the sea , or as far down as it goes. Whoever keeps the flock takes it away
    public double grown = 1;                        // it goes under , and comes up , not all at once
    public double floorWas;                         // the ground under it a step ago: this one goes fast enough to see it
    public bool   OnItsWay { get { return sled != null || hop != null; } }

    BirdSlider sled;                                // on its way to the sea
    class Hop_ { public Vector3 at , v; public int n; public bool air; }
    Hop_   hop;                                     // bouncing down
    double wakeIn = -1 , tight , lying , up1 , spun , spins , aloftFor , dust;
    bool   heard , home1;

    Vector3 World { get { return S.at + new Vector3( (float)( p.x * S.size ) , 0f , (float)( p.z * S.size ) ) + Vector3.up * (float)( floor - S.at.y + aloft + ( p.y - lift ) * S.size ); } }

    // it was told to , or somebody beside it went
    public void WakeUp( double in_ = 0 ) { if ( q.wakes != Wakes.ByItself && down && !OnItsWay ) wakeIn = wakeIn < 0 ? in_ : Min( wakeIn , in_ ); }

    // ── sitting tight
    void Waits()
    {
        if ( q.wakes == Wakes.ByItself || OnItsWay ) return;
        if ( gone ) { mind.go = Min( mind.go , .2 ); return; }
        CrystalMind m = mind; double d = S.youHere ? ( S.youAt - World ).magnitude : 1e9 , reach = q.waking.within * ( .72 + .56 * luck ) + Min( 14 , S.youFast * .3 );
        if ( !down ) {
            // up there until you have gone , but not for ever
            if ( q.wakes != Wakes.FliesUp ) return;
            aloftFor += H; heard = true;
            if ( aloftFor > 6 && d > reach * 1.7 || aloftFor > 50 ) { if ( !home1 ) { home1 = true; ComeDown(); } } else { flyFor = Max( flyFor , .5 ); home1 = false; }
            return;
        }
        if ( home1 && q.wakes == Wakes.BouncesDown ) { heard = false; }         // it is flying back up , or about to
        home1 = false; aloftFor = 0; tight += H; flyFor = 0; asks = asks && d < 1e8;
        if ( asks ) { asks = false; WakeUp(); }
        if ( sits < .25 ) return;
        // the nerves show: it freezes , looks , and still doesn't go
        m.go = Min( m.go , .28 ); if ( ask == Ask.Off ) ask = Ask.None;
        if ( heard && ( d > reach * 1.15 || tight > ( q.wakes == Wakes.FliesUp ? 3 : .12 + .5 * luck ) ) ) heard = false;        // near you it hops again the moment it is down
        if ( !heard && wakeIn < 0 && d < reach ) wakeIn = .10 * rnd.Next();
        if ( wakeIn < 0 ) {
            // down the hill and you've lost interest: it goes back up to the others , on its wings
            if ( q.wakes == Wakes.BouncesDown && tight > 9 && d > reach * 1.8 && ( p - S.home ).Flat * S.size > 16 ) { home1 = true; m.go = Max( m.go , 1.02 ); cr.x = Max( cr.x , q.ground.ready + .01 ); stay = 0; posing = false; }
            return;
        }
        if ( ( wakeIn -= H ) > 0 ) return;
        wakeIn = -1; Wake( d );
    }

    void Wake( double d )
    {
        CrystalMind m = mind; tight = 0; heard = true; stay = 0; posing = false; stroll = way3 = null; wish = Wish.None; ask = Ask.None; showing = null; scare = null; scaredOnce = true; spell = null; run = 0; hops = 0; home1 = false;
        m.shock = Max( m.shock , .7 ); if ( S.youHere ) { m.from = p + ( new V3( S.youAt - World ) ).OnGround; m.hasFrom = true; }
        // one goes , and the ones beside it can't help it
        foreach ( CrystalBird b in S.birds ) if ( b != this && b.down && !b.OnItsWay && ( b.p - p ).Flat * S.size < 8 && rnd.Next() < q.waking.others * ( q.wakes == Wakes.FliesUp ? 1.6 : 1 ) )
            b.WakeUp( q.wakes == Wakes.FliesUp ? .04 + .30 * b.rnd.Next() : .3 + 1.7 * b.rnd.Next() );
        double hard = q.waking.pops / 10.0 * ( .9 + .2 * rnd.Next() );
        if ( q.wakes == Wakes.FliesUp ) { fled = q.takeOff == TakeOff.Plainly ? TakeOff.BurstsUp : q.takeOff; m.go = 1.02; cr.x = Max( cr.x , q.ground.ready + .01 ); flyFor = 6 + 5 * rnd.Next(); aloftFor = 0; m.x[1] = Max( m.x[1] , .8 ); return; }
        if ( S.hill == null || S.slope == null ) return;
        if ( q.wakes == Wakes.SlidesToTheSea ) {
            sled = new BirdSlider( S.hill , S.slope , World , (float)luck , new LivingBirds.Dice( (uint)( 1 + rnd.Next() * 1e6 ) ) ) { size = (float)( q.halfWide * S.size ) , waits = true , bouncy = q.waking.bounce };
            sled.facing = Fwd( head ).ToUnity; sled.Go( (float)hard );
        }
        else {
            hop = new Hop_ { at = World };
            Throw( hard );
        }
        Leaves();
    }
    // off the ground , without having flown a beat
    void Leaves()
    {
        down = false; up1 = 0; lying = 0; spun = 0; spins = 0; bout = false; gv = V3.zero; yy = 0; hopT = 0; falling = null; going = null; mz = null; fa = 0; slopeX = slopeZ = 0; branch = -1; coming = false; rises = 0; aloft = 0;
        phi *= .5; sq.v -= 5; pp += ( rnd.Next() - .5 ) * 120; for ( int i = 0; i < 2; i++ ) { hit[i] = .9 + .25 * rnd.Next(); fl[i].v -= 16; }
        S.Ring( p.OnGround , .9 , .6 ); Dust( 3 , 1.6 );
    }

    Vector3 Lie( Vector3 at )
    {
        float e = .8f; Vector3 n = new Vector3( S.hill.Ground( at.x - e , at.z ) - S.hill.Ground( at.x + e , at.z ) , 2f * e , S.hill.Ground( at.x , at.z - e ) - S.hill.Ground( at.x , at.z + e ) );
        return n.normalized;
    }
    // the way your own birds are thrown up: mostly up , some of it off the slope , on ahead , and away from you
    void Throw( double hard )
    {
        Vector3 n = Lie( hop.at ) , ahead = Fwd( head + ( rnd.Next() - .5 ) * 45 ).ToUnity , away = S.youHere ? hop.at - S.youAt : Vector3.zero; away.y = 0f; away = away.sqrMagnitude > .01f ? away.normalized : ahead;
        hop.v = ( Vector3.up * .6f + n * .4f ).normalized * (float)( 10 * hard ) + ahead * 1.5f + away * 2f; hop.air = true; hop.n = 0;
    }

    // back at the top , up out of nowhere
    public void Back( Vector3 to )
    {
        Fresh1(); p = new V3( ( to.x - S.at.x ) / S.size , 0 , ( to.z - S.at.z ) / S.size ); floor = air = top = under = to.y; aloft = 0; floorWas = floor; grown = 0; head = yaw = hy.x = sitYaw = rnd.Next() * 360;
        if ( S.hill == null || !Downhill( q ) ) { down = true; p.y = lift; before = p; AtRest( true ); return; }
        hop = new Hop_ { at = to , v = Vector3.up * (float)( 3.5 + 1.5 * rnd.Next() ) , air = true , n = 9 }; p.y = lift; before = p; down = false; heard = true; tight = 0;
    }
    void Fresh1() { gone = false; sled = null; hop = null; sub = false; tree = null; errand = Errand.None; homeward = ledYou = false; breath = 1; wakeIn = -1; lying = 0; v = gv = V3.zero; vy = yy = 0; s0 = sl = 0; phi = pp = qq = r = 0; th = q.ground.stands; m1(); }
    void m1() { mind.go = 0; mind.shock = 0; mind.x[1] = Min( mind.x[1] , .3 ); mind.spot = null; mind.set = 0; flyFor = 0; ask = Ask.None; asks = false; stay = 2; sits = 0; posing = false; home1 = false; aloftFor = 0; }

    void Dust( int n , double hard )
    {
        V3 b = Nrm( v.OnGround ); for ( int i = 0; i < n; i++ ) { double a = rnd.Next() - .5; S.Drop( new V3( p.x - b.x * .3 + a * .5 , .06 , p.z - b.z * .3 - a * .5 ) , new V3( v.x * .35 + b.z * a * 3 , hard * ( .6 + .8 * rnd.Next() ) , v.z * .35 - b.x * a * 3 ) ); }
    }

    // ── on its way down. One sixtieth of a second
    void GoesDown()
    {
        const double h = H; double size = S.size; Vector3 at , vel; bool belly , inAir , sea = false; int was; up1 += h; grown = Min( 1 , grown + h * 3.5 );
        if ( sled != null ) {
            SlideAct act = sled.act; was = sled.bounces; bool air0 = sled.air; double fell = -sled.vel.y; sled.Step( (float)h ); at = sled.pos; vel = sled.vel; belly = sled.onBelly; inAir = sled.air; sea = sled.act == SlideAct.Swim;
            if ( sled.bounces != was || air0 && !inAir && !sea ) Bump( fell );
            if ( act == SlideAct.Down && sea ) { p.y = 0; V3 w = p.OnGround; S.Splash( w , 9 , 1.3 ); S.Ring( w , 3 , 2 ); S.Bubbles( new V3( w.x , -.5 , w.z ) , 10 , q.halfWide , v * .5 ); }
            if ( sea && sled.wait < .4 ) grown = Min( grown , Max( 0 , sled.wait / .4 ) );
            if ( sled.act == SlideAct.Gone ) { gone = true; if ( !S.slope.toWater ) { sled = null; Lands( .2 ); return; } }
        }
        else {
            Hop_ B = hop; B.v.y -= 25f * (float)h; B.at += B.v * (float)h; at = B.at; float g = S.hill.Ground( at.x , at.z ); belly = false; inAir = true;
            if ( g < S.hill.water - .3f && at.y < S.hill.water ) { V3 w = p.OnGround; S.Splash( w , 7 , 1.1 ); gone = true; grown = 0; return; }        // off the edge and into the sea , like the others
            if ( at.y <= g ) {
                at.y = g; Vector3 n = Lie( at ); float into = Vector3.Dot( B.v , n ); double fell = -into; Vector3 along = B.v - n * into;
                if ( fell > 2.2 && B.n < 9 ) { B.v = along * .55f + n * (float)( fell * q.waking.bounce * .65 ); B.n++; Bump( fell ); }
                else { B.at = at; Place( at , B.v , false ); hop = null; Lands( fell ); return; }
            }
            B.at = at; vel = B.v;
        }
        Place( at , vel , belly );
        OfIt( vel , belly , inAir , sea );
    }


    bool diving { get { return errand == Errand.Plunges || errand == Errand.Under; } }
    void Place( Vector3 at , Vector3 vel , bool belly )
    {
        double size = S.size , ground = Max( S.hill.Ground( at.x , at.z ) , S.hill.water ); floorWas = floor; floor = air = top = under = ground; aloft = 0;
        lying += ( ( belly ? 1 : 0 ) - lying ) * Ease( 9 );
        // the middle of it: as high as it stands , or as thick as it is
        double thick = fig != null ? .18 : Max( .10 , q.body.thick * .42 ) , mid = Mix( lift , thick , Sm( 0 , 1 , lying ) );
        p = new V3( ( at.x - S.at.x ) / size , ( at.y - ground ) / size + mid , ( at.z - S.at.z ) / size ); v = new V3( vel ) * ( 1 / size ); s0 = v.Flat; vy = v.y; sl = 0;
        // how the hill lies under it , so that what trails behind it lies up the hill and not in it
        const float e = .7f; double near1 = Sm( 3 , 1 , p.y ) * ( ground > S.hill.water + .01 ? 1 : 0 ) , k = Ease( 22 );
        slopeX += ( Cl( ( S.hill.Ground( at.x + e , at.z ) - S.hill.Ground( at.x - e , at.z ) ) / ( 2 * e ) , -2.2 , 2.2 ) * near1 - slopeX ) * k; slopeZ += ( Cl( ( S.hill.Ground( at.x , at.z + e ) - S.hill.Ground( at.x , at.z - e ) ) / ( 2 * e ) , -2.2 , 2.2 ) * near1 - slopeZ ) * k;
        // and it went down , but the air that its tail lies on didn't
        double fell = ( floorWas - floor ) / size; if ( fell != 0 ) { Lift_( lineR , fell ); Lift_( lineL , fell ); for ( int i = 0; i < pastN; i++ ) past1[Then( i ) + 15] += fell; }
    }
    // nothing of it goes into the hill: whatever would , lies down along it
    void Along_( ref V3 at , ref V3 d , ref V3 u , double L )
    {
        double y = at.y - Low( at ) - .03; if ( y < 0 ) { at.y -= y; y = 0; }
        double w = LowBy( d ) - y / L; if ( d.y >= w ) return;
        for ( int i = 0; i < 3; i++ ) d = Nrm( Add( d , V3.up , ( LowBy( d ) - y / L - d.y ) * .7 ) );
        u = Square( u , d );
    }
    static void Lift_( V3[] a , double by ) { if ( a != null ) for ( int i = 0; i < a.Length; i++ ) a[i].y += by; }

    // it hit the ground: that goes through all of it , and the wings come out to catch it
    void Bump( double fell )
    {
        double k = Cl( fell / 9 ); sq.v += 9 * k; pp += ( rnd.Next() - .5 ) * 260 * k; qq -= 90 * k; double out_ = k * 1.3 * ( 1 - .55 * lying ); hit[0] = Max( hit[0] , ( .35 + .5 * rnd.Next() ) * out_ ); hit[1] = Max( hit[1] , ( .35 + .5 * rnd.Next() ) * out_ );
        foreach ( Spring f in fl ) f.v -= ( 12 - 9 * lying ) * k; S.Ring( p.OnGround , .7 + 1.2 * k , .7 ); Dust( 2 + (int)( 5 * k ) , 1.2 + 2.4 * k );
    }

    // ── what the body makes of it
    void OfIt( Vector3 vel , bool belly , bool inAir , bool sea )
    {
        const double h = H; CrystalMind m = mind; double[] x = m.x; double thTo , phiTo = 0 , yawTo , fast = s0 * S.size , rise = Cl( vy * S.size / 9 , -1 , 1 );
        if ( sled != null ) {
            Vector3 n = sled.Nose(); yawTo = YawTo( new V3( n ) ); double lie = System.Math.Asin( Cl( n.y , -1 , 1 ) ) / RAD; phiTo = -sled.Tip() / RAD * lying;        // which side of the hill is up
            thTo = Mix( q.ground.stands + 16 * rise , lie , Sm( 0 , 1 , lying ) );
            // no two go down the same: one is steady , one swings its tail about , and one that feels like it goes round and round on the way
            if ( belly && !inAir && !sea ) {
                double w = clock * ( 2.2 + 1.6 * luck ); phiTo += 9 * T.nerves * Sin( w ) * Cl( fast / 9 ); oy.To( ( 7 + 12 * x[5] ) * Sin( w * .8 + 1 ) * Cl( fast / 8 ) + spun );
                if ( spins == 0 && fast > 6 && rnd.Next() < h * .55 * x[5] * x[5] * T.nerves ) spins = rnd.Next() < .5 ? -1 : 1;
                if ( ( dust -= h ) < 0 && fast > 3 ) { dust = .05 + .10 * rnd.Next(); Dust( 1 , .7 + .10 * fast ); }
            }
            else oy.To( spun );
            if ( spins != 0 ) { spun += spins * 420 * h; if ( Abs( spun ) >= 360 ) { spun = 0; spins = 0; oy.x -= Sign( oy.x ) * 360; } }
        }
        else { yawTo = s0 > .3 ? YawTo( v ) : head; thTo = q.ground.stands * .8 + 24 * rise; oy.To( 0 ); }
        double turn = Wrap( yawTo - head ); r = Cl( turn * 9 , -300 , 300 ); head += turn * Ease( sled != null ? 16 : 6 );
        double kk = inAir ? 13 : 26 , th0 = th , ph0 = phi; th += Wrap( thTo - th ) * Ease( kk ) + qq * h; phi += Wrap( phiTo - phi ) * Ease( kk ) + pp * h; qq *= 1 - Ease( 11 ); pp *= 1 - Ease( 9 );

        // up: it beats as if that would help. Over the top they come in , and out again to meet the ground. On its belly they are shut , but for the one that steers
        double beats = Sm( .55 , .1 , up1 ) * Cl( .4 + rise ); flap += ( beats - flap ) * Ease( 12 ); am[0] = flap; am[1] = flap * .92; if ( flap > .05 ) ph += q.beat.perSecond * 2.4 * h; amp = flap;
        double meets = inAir && vy < 0 ? .45 * Cl( -vy * S.size / 8 ) : 0 , tucked = belly ? Mix( 1 , .30 , Sm( .7 , 1.2 , up1 ) ) : 1 , paddles = sea ? .35 + .3 * Sin( clock * 9 ) : 0;
        for ( int i = 0; i < 2; i++ ) {
            int sd = i == 0 ? 1 : -1; hit[i] *= Exp( -h * ( belly && !inAir ? 6.5 : 2.6 ) );
            double steer = belly ? Cl( ( turn * sd - 1 ) * .05 , 0 , .30 ) : 0;
            double opens = Cl( ( Max( hit[i] , beats ) + meets * ( 1 + .2 * sd * Noise( 6 ) ) ) * tucked + steer + paddles ); fl[i].To( 1 - opens ); if ( belly && !sea ) fl[i].Pin( 1 - opens , .12 * ( 1 - tucked ) ); if ( fl[i].x < 0 ) { fl[i].x *= .6; fl[i].v *= .6; } ex[i].To( 1 ); ld[i].To( .3 * beats );
        }
        // it looks where it is going , with its head up
        m.LookAway( 0 , belly ? 14 : 4 , .1 ); m.go = 0;
        CL += ( 1 - CL ) * Ease( 6 ); br *= 1 - Ease( 5 ); stall *= 1 - Ease( 6 ); dive = 0; u *= 1 - Ease( 8 ); bout = false;
        cr.To( 0 ); sq.To( 0 ); op.To( .1 ); al.To( .8 ); tw.To( Cl( ( phi - ph0 ) * 60 * -.05 , -20 , 20 ) ); ty.To( -r * .12 + 10 * Sin( clock * 7 + luck * 9 ) * Cl( fast / 10 ) ); te.To( belly ? 16 + 6 * Noise( 9 ) : -12 * rise ); tf.To( Cl( .15 + .35 * ( hit[0] + hit[1] ) + .3 * meets ) );
        tip[0] = oy.x; tip[1] = opp.To( 0 ); tip[2] = oz.To( 0 ); tall *= 1 - Ease( 9 ); noseUp *= 1 - Ease( 9 ); thrust = th2.To( belly ? 6 : 0 ); toe = 0; spread[0] = spread[1] = 0; tuckIn *= 1 - Ease( 6 ); shk = 0;
    }

    // on its feet again , with what is left of it still in there
    void Lands( double fell )
    {
        down = true; sits = 0; tight = 0; sled = null; hop = null; lying = 0; posing = false; how = Landing.Plainly; yy = -Cl( fell / 4 ) * 1.4; gv = v.OnGround * .3; vy = 0; sitYaw = head; p.y = Max( p.y , lift ); floorWas = floor; oy.x = Wrap( oy.x );
        lo = new double[2]; lw = new[] { .15 , .30 + .2 * rnd.Next() }; slide = null; hopper = false; hopT = 0; mind.go = 0; mind.stay = 0; mind.psi = head; mind.down = 0; sq.v += 3; past.Clear();
        for ( int i = 0; i < 2; i++ ) { feet[i].on = false; feet[i].t = 1; feet[i].wait = .03 * i; }
        S.Ring( p.OnGround , .8 , .6 );
    }
}
}
