using System;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Being down. It has weight on both sides , and moves it about; it has two feet , seen or not , and what stands on them is held up over the one that carries it.
public partial class CrystalBird
{
    // how it gets about once it is there. far , slow , high: how far a foot is left behind before it moves , how long the step takes , how high the foot goes
    class Gait_ { public double far , slow , high; public Gait_( double f , double s , double h ) { far = f; slow = s; high = h; } }
    // push0 , push1: how hard it pushes with a foot in the air , and with both down. slide: how soon it stops. tall , nose: how it holds itself. row: about how many steps before it stops
    class Way { public int row; public Gait_ gait; public bool pushes; public double push0 , push1 , wide = 1 , nose , tall; public double? slide; public bool hops , big , rolls; }
    static readonly Way[] WAY = {
        new Way { row = 5 } ,
        new Way { row = 5  , gait = new Gait_( .24 , .46 , .24 )  , pushes = true , push0 = 1.45 , push1 = .05 , slide = 6.5 , wide = .8   , nose = 8  , tall = .20 } ,       // struts
        new Way { row = 7  , gait = new Gait_( .10 , .27 , .09 )  , pushes = true , push0 = .85  , push1 = .40 , slide = 5.5 , wide = 1.6  , nose = -3 , tall = .03 } ,       // waddles
        new Way { row = 3  , hops = true } ,
        new Way { row = 4  , hops = true , big = true } ,
        new Way { row = 11 , gait = new Gait_( .34 , .15 , .17 )  , pushes = true , push0 = 2.7  , push1 = 2.3 , slide = 5.2 , wide = .7   , nose = -9 , tall = .05 } ,       // runs
        new Way { row = 12 , gait = new Gait_( .045 , .13 , .035 ) , pushes = true , push0 = .62 , push1 = .55 , slide = 7   , wide = 1.25 , nose = -7 , tall = -.03 } ,      // shuffles
        new Way { row = 4  , gait = new Gait_( .52 , .50 , .10 )  , pushes = true , push0 = .12  , push1 = 2.7 , slide = .85 , wide = 1.15 , nose = -6 , tall = 0 } ,         // skates
        new Way { row = 9  , gait = new Gait_( .16 , .22 , .12 )  , pushes = true , push0 = 1.0  , push1 = .8  , slide = 5.5 , wide = .8   , nose = 5  , tall = .14 } ,       // twirls
        new Way { row = 1  , hops = true , rolls = true } };
    static readonly Gait_ STEP = new Gait_( .17 , .23 , .13 );

    class Foot { public V3 p , from , to , slip; public double t , wait; public bool on , slips; }
    readonly Foot[] feet = new Foot[2];
    bool Stepping( int i ) { return feet[i].on && feet[i].t < 1; }
    int  Swinging { get { return Stepping( 0 ) ? 0 : Stepping( 1 ) ? 1 : -1; } }

    V3 gv;                                          // how it slides along the ground
    double yy , hopT , sh = 1 , flapped , sitYaw; double shT = 2; V3 hopV;
    readonly double[] hit = new double[2];          // wings flung out to catch itself
    double[] lo , lw;                               // how long each wing has been waiting to be shut , and how long it will
    Landing how = Landing.Plainly;                  // the way it came down
    double sits , run , hopU , slideV , spray , skew = 1 , stuck , stuckT , dizzy , later , runUp , both , ov , ovT , go2;
    int    hops; bool bigHops , hopper;
    double tall , noseUp , toe , thrust , tuckIn; readonly double[] spread = new double[2];
    double? slide; bool pushes; double push0 , push1; Gait_ gait; double wideBy = 1;
    bool   hopping;                                 // it hops now , whatever it does otherwise
    double trailSide = 1 , weight;
    class Roll_ { public double d , sd; public int n; }
    Roll_ rolling;
    readonly Steps g = new Steps();

    // ── the moment it is down. What it brought with it has to go somewhere: the side it came from takes it , the other wing and the tail swing out against it
    void Touch() { if ( Dives ) { GoIn(); return; } if ( Short() ) return; double h1 = -vy; Touch_(); TouchOnIt( h1 ); if ( fig != null ) TouchOfAFigure(); }
    void Touch_()
    {
        double s = s0; Landing k = how = q.landing; Touch t = q.touch;
        bool wet = S.wet && WaterHome;
        double hit0 = -vy; vy *= t.landsHeavy;
        double h1 = -vy , late = sl;
        trailSide = ( sl != 0 ? sl : r ) >= 0 ? 1 : -1;
        down = true; up = 0;
        pp += Cl( late * 26 + phi * 2.4 , -260 , 260 );
        hit[0] = Cl( Max( 0 , late ) * .22 + Max( 0 , phi ) * .012 + h1 * .10 , 0 , 1.1 ); hit[1] = Cl( Max( 0 , -late ) * .22 + Max( 0 , -phi ) * .012 + h1 * .10 , 0 , 1.1 );
        lo = new double[2];
        int first = late + phi * .05 > 0 ? 0 : 1;
        lw = new double[2]; for ( int i = 0; i < 2; i++ ) lw[i] = ( i == first ? 1.0 : .55 ) + .35 * rnd.Next();
        sq.v += h1 * 4.2; gv = v; yy = vy * .55;
        if ( S.wet ) S.Splash( p.OnGround , 3 + (int)Min( 8 , Round( h1 * 2 ) ) , .6 + h1 * .5 ); else S.Ring( p , .9 + h1 * .2 , .8 );
        mind.go = 0; mind.stay = 0; mind.psi = head; mind.down = 0;
        sitYaw = head;
        // the feet , one after the other
        int f0 = sl + phi * .05 >= 0 ? 0 : 1;
        if ( fig == null ) for ( int i = 0; i < 2; i++ ) { Foot f = feet[i]; f.on = false; f.t = 1; f.wait = i == f0 ? 0 : .07 + Min( .16 , Abs( phi ) * .006 + Abs( sl ) * .05 ) + .03 * rnd.Next(); f.slips = false; }
        if ( fig == null ) swv += ( f0 == 1 ? -1 : 1 ) * .9;

        sits = 0; run = 0; hops = 0; slide = null;
        if ( ask != Ask.None ) { ask = Ask.None; stay = 9; if ( stroll == null && q.walk != Walk.Plainly ) stroll = 0; after = true; }
        bigHops = k == Landing.Bounces; stuck = 0; dizzy = 0; rolling = null; flip = 0;
        double W = t.wingsStayOpen;
        switch ( k ) {
            case Landing.Struts:  run = 3.3; gv = gv * .92; lw = new[] { 2.6 * W , ( 2.35 + .3 * rnd.Next() ) * W }; break;
            case Landing.Hops:    hops = 4; hopU = .07; gv = gv * .86; yy = Max( yy , -1.6 ); break;
            case Landing.Bounces: hops = 4; hopU = .03; gv = gv * .92; yy = Max( yy , -1.6 ); break;
            case Landing.Rolls:   run = 9; rolling = new Roll_ { n = s > 4.6 ? 2 : 1 , sd = ( sl != 0 ? sl : phi ) >= 0 ? 1 : -1 }; gv = gv * Max( 1 , 4.4 / Max( .1 , s ) ); lw = new double[2]; lo = new double[] { 9 , 9 }; hit[0] = hit[1] = 0; break;
            case Landing.Skids:   run = 6; slideV = Max( 3.2 , s ); gv = gv * Max( 1 , 3.2 / Max( .1 , s ) ); yy = Max( 0 , hit0 * .35 ); lw = new double[] { 9 , 9 }; spray = 0; skew = ( sl != 0 ? sl : phi ) >= 0 ? 1 : -1; break;
            case Landing.FloatsDown:
            case Landing.HangsOnTheWind: lw = new[] { .8 * W , 1.15 * W }; yy *= .4; break;
            case Landing.DropsFolded: sq.v += hit0 * 2.6; yy = -hit0 * .42 * t.landsHeavy; hit[0] = hit[1] = .25; lo = new double[2]; lw = new[] { .05 , .05 }; later = .9; break;
            case Landing.DivesAndBrakes:
            case Landing.Tumbles: yy = -1.2 * t.landsHeavy; lw = new[] { 1.1 * W , .8 * W }; hit[0] = hit[1] = .7; later = 1.8; break;
            case Landing.SpinsLikeASeed: dizzy = 1; lw = new[] { 1.2 * W , 1.5 * W }; break;
            case Landing.OnItsPoint: stuck = 2.4; stuckT = 0; mind.LookAway( 0 , -125 , 2 ); gv = V3.zero; yy = 0; lo = new double[] { 9 , 9 }; lw = new double[2]; hit[0] = hit[1] = 0; no.x = noseUp = -104; ta.x = tall = .5 * q.body.length + .16 - lift; S.Ring( p , 1.5 , .6 ); break;
            case Landing.AsStandingStones: posing = true; like = k; gv = V3.zero; break;
            case Landing.SkisOnWater: run = 6; slideV = Max( 3.6 , s ); gv = gv * Max( 1 , 3.6 / Max( .1 , s ) ); yy = Max( 0 , hit0 * .5 ); lw = new double[] { 9 , 9 }; spray = 0; skew = ( sl != 0 ? sl : phi ) >= 0 ? 1 : -1; break;
            case Landing.OpensLikeALily: posing = true; like = k; lw = new double[2]; pp += 26 * ( rnd.Next() < .5 ? -1 : 1 ); if ( wet ) S.Ring( p , 3.6 , 2.6 ); break;
            case Landing.LikeACrystal: posing = true; like = k; gv = V3.zero; yy = 0; sq.v += hit0 * 2.2 * t.landsHeavy; S.Ring( p , 2.2 , .7 ); hit[0] = hit[1] = 0; break;
        }
    }

    // ── nobody walks without stopping. A few steps , then a real stop , and a reason for it: something over there , a sound , a crumb , whoever is behind.
    // How many and how long comes out of its mood , and is never the same twice running
    enum Why { None , Look , Listen , Peck , Back , Shake }
    class Spell { public int left , peck , was , n; public double rest , gap , t; public Why why; public bool end; }
    Spell spell;

    int Some( Way w , bool hop )
    {
        double[] x = mind.x; double c = rnd.Next() , n = ( w != null && !( hop && w.row > 4 ) ? w.row : 3 ) * q.touch.stepsInARow * ( .45 + 1.0 * c ) * ( 1 + .6 * x[6] + .35 * x[5] - .35 * x[2] - .3 * x[3] );
        double k = rnd.Next() < .12 ? 1 : n == spell.n ? n + 1 : n;
        return (int)Max( 1 , Round( k ) );
    }

    readonly double[] whys = new double[5];
    void Pauses( Way w )
    {
        if ( spell == null ) spell = new Spell();
        Spell B = spell; CrystalMind m = mind; double[] x = m.x;
        bool hop = hopper || ( w == null || w.gait == null ) && hopping;
        int now = hop ? ( hopT > 0 || p.y > lift + .12 ? 1 : 0 ) : FootUp + 1;
        bool step = hop ? now != 0 && B.was == 0 : now > 0 && now != B.was;
        B.was = now;
        if ( x[1] > .6 ) { B.rest = 0; B.left = 9; return; }
        bool wants = g.m > .18 || stroll > 0 || hop && m.step > .7;
        if ( B.rest > 0 ) {
            B.rest -= H; g.m = 0; g.V = V3.zero; m.step = Min( m.step , .25 );
            if ( B.peck > 0 && !( m.pkT > 0 ) && ( B.gap -= H ) < 0 && B.rest > .25 ) { B.peck--; B.gap = .06 + .22 * rnd.Next(); m.pkL = m.pkT = T.peck * ( .8 + .5 * rnd.Next() ); }
            if ( B.rest <= 0 ) { B.left = B.n = Some( w , hop ); if ( m.look == Gaze.Far ) m.lookFor = Min( m.lookFor , .1 ); }
            return;
        }
        if ( !wants ) return;
        if ( B.left <= 0 ) B.left = B.n = Some( w , hop );
        if ( step && --B.left <= 0 && !B.end ) { B.end = true; B.t = 0; }
        if ( B.end ) { g.m = 0; g.V = V3.zero; m.step = Min( m.step , .3 ); B.t += H; }
        // the last step is finished before it stands still
        if ( B.end && ( now == 0 || B.t > 1 ) ) {
            B.end = false;
            double lg = rnd.Next() < ( stroll > 0 ? .08 : .2 ) ? 1.8 : 1;
            B.rest = Max( .28 , ( .38 + .80 * rnd.Next() ) * lg * ( 1 + .7 * x[3] + .6 * x[2] - .45 * x[6] ) * Math.Pow( T.dwell , .4 ) ) * q.touch.pauses;
            if ( !( B.rest > 0 ) ) { B.left = Some( w , hop ); return; }
            whys[0] = .45 + .8 * x[2]; whys[1] = .30 + .9 * x[1]; whys[2] = .22 + 1.1 * x[0] + .2 * x[2]; whys[3] = .14 + .5 * x[4]; whys[4] = .05 + .10 * x[5];
            double all = 0; for ( int i = 0; i < 5; i++ ) all += (int)B.why == i + 1 ? whys[i] * .35 : whys[i];
            double c = rnd.Next() * all;
            Why was = B.why;
            for ( int i = 0; i < 5; i++ ) { c -= (int)was == i + 1 ? whys[i] * .35 : whys[i]; if ( c <= 0 ) { B.why = (Why)( i + 1 ); break; } }
            double sd = rnd.Next() < .5 ? -1 : 1;
            switch ( B.why ) {
                case Why.Look:   { double a = sd * ( 28 + 62 * rnd.Next() ) , b = 6 + 14 * rnd.Next(); m.LookAway( a / .8 , b / .6 , B.rest * .75 ); break; }
                case Why.Listen: m.LookAway( sd * ( 14 + 22 * rnd.Next() ) / .8 , -6 / .6 , B.rest * .95 ); break;
                case Why.Back:   m.LookAway( sd * ( 96 + 34 * rnd.Next() ) / .8 , 8 / .6 , B.rest * .7 ); break;
                case Why.Peck:   B.peck = 1 + (int)Floor( 2.6 * rnd.Next() ); B.gap = .10 + .14 * rnd.Next(); B.rest = Max( B.rest , .40 * B.peck + .3 ) * q.touch.pauses; break;
                case Why.Shake:  m.shake = Max( m.shake , .6 ); m.LookAway( sd * 20 / .8 , 4 / .6 , B.rest ); break;
            }
            return;
        }
        if ( B.end ) return;
        // while it goes , it goes: no dithering between one step and the next
        if ( hop ) m.step = Min( 1.05 , m.step + 4.2 * H * q.touch.quickFeet );
        else { double l = g.V.Flat; if ( l > .02 && l < .8 ) g.V = g.V * ( .8 / l ); g.m = Max( g.m , .5 ); }
    }

    // ── how it goes about on the ground
    double leanTo , twV , twA , twS = 1; Posture held;
    void Tread()
    {
        CrystalMind m = mind; const double h = H; Touch K = q.touch;
        bool wet = S.wet && WaterHome;
        Way w = wet ? null : WAY[(int)q.walk]; bool plain = w == null || q.walk == Walk.Plainly;
        sits += h;
        slide = w != null ? w.slide : null; pushes = w != null && w.pushes; if ( pushes ) { push0 = w.push0; push1 = w.push1; }
        gait = w != null ? w.gait : null; wideBy = w != null ? w.wide : 1;
        double tuck = 0 , ta0 = w != null ? w.tall : 0 , nose = w != null ? w.nose : 0 , toe0 = 0 , s0_ = 0 , s1_ = 0 , yo = 0 , po = 0 , ro = 0 , hn = 0;

        // told to show how it walks: a short round
        if ( after && stroll != null && sits > ( run > 0 ? 2.4 : 1.6 ) && !posing && hops <= 0 ) { stroll = Max( stroll.Value , 10 ); after = false; }
        if ( stroll > 0 && !after && hops <= 0 && ask != Ask.Off ) {
            stroll -= h; stay = Max( stay , 1 ); m.go = Min( m.go , .2 );
            V3 c = p - S.home; double w0 = way3 ?? 0;
            way3 = ( way3 ?? head ) + 34 * h * Sin( clock * .5 ) + ( c.Flat > 9 ? Wrap( YawTo( -c ) - w0 ) * h : 0 );
            g.V = Fwd( way3.Value ); g.m = 1; g.psi = way3.Value;
            if ( m.look == Gaze.Self || m.look == Gaze.Sleep ) m.lookFor = 0;
            if ( stroll <= 0 ) { stroll = null; way3 = null; }
        }
        if ( !wet && !posing && hops <= 0 && !( run > 0 ) ) { hopper = w != null && w.hops; Pauses( w ); }

        double moving = gv.Flat; int sw = FootUp; double f = FootAt , sd = sw == 1 ? -1 : 1;
        go2 += ( Sm( .12 , .5 , moving ) - go2 ) * Ease( 5 );
        double go = go2;
        if ( !plain ) switch ( q.walk ) {
            case Walk.Struts: { // it goes up over the leg it stands on , waits there , and the head is thrown forward with every step and left behind until the next
                double k = Sin( PI * f ); ta0 += ( .05 + .085 * k ) * go; nose += ( 4 - 7 * Sin( TAU * f ) ) * go * .8; ro += -sd * 4.5 * k * go; yo += sd * 7 * ( sw >= 0 ? Cos( PI * f ) : 0 ) * go; hn = ( -20 * Sm( 0 , .35 , f ) * ( 1 - Sm( .45 , 1 , f ) ) + 7 ) * go; s0_ = s1_ = .10 * go; break; }
            case Walk.RunsInBursts: ta0 += .05 * Sin( PI * f ) * go; ro += -sd * 3 * go; nose += -5 * go; hn = 8 * go; s0_ = s1_ = .05 * go; break;
            case Walk.Shuffles: yo += 5 * Sin( clock * 9 ) * go; ro += 3.5 * Sin( clock * 9 + 1.2 ) * go; hn = 6 * Sin( clock * 4.5 ) * go; break;
            case Walk.Skates: { // one push , and then it stands on the other foot and goes
                double k = Sin( PI * f ); leanTo += ( ( sw >= 0 ? -sd * 13 : leanTo * .9 ) - leanTo ) * Ease( 4 ); ro += leanTo * go; yo += -leanTo * .9 * go; ta0 += -.05 * k * go; double a = .12 * ( leanTo < 0 ? 1 : -1 ); s0_ = ( .26 + a ) * go; s1_ = ( .26 - a ) * go; break; }
            case Walk.Twirls: { // the feet go one way and the rest goes round
                bool on = g.m > .18 && go > .3; if ( !on && twV < 20 ) twS = rnd.Next() < .5 ? -1 : 1;
                twV += ( ( on ? 330 : 0 ) - twV ) * Ease( on ? 3 : 5 ); twA = Wrap( twA + twV * twS * h ); if ( !on ) twA *= 1 - Ease( 5 );
                yo += twA; double e = Cl( twV / 330 ); ro += 6 * e * Sin( twA * RAD * .5 ); s0_ = s1_ = .42 * e; ta0 += .05 * e; oy.x = twA - 8 * e * twS; oy.v = 0; break; }
            case Walk.Waddles: { double k = Sin( PI * f ); ro += -sd * 13 * ( sw >= 0 ? .35 + .65 * k : 0 ) * go; yo += -sd * 11 * ( sw >= 0 ? Cos( PI * f ) : 0 ) * go; ta0 += .035 * k * go; hn = 4 * go; break; }
        }
        // stopped: it stands up out of the walk , and holds still with whatever it is about
        if ( spell != null && spell.rest > 0 && !wet ) { double a = spell.why == Why.Look || spell.why == Why.Back ? 1 : spell.why == Why.Listen ? .6 : 0; ta0 += .05 * a; nose += 3 * a; if ( spell.why == Why.Listen ) ro += 6 * ( luck > .5 ? 1 : -1 ); }
        both = sw >= 0 ? 0 : both + h;
        if ( !plain && q.walk == Walk.Struts ) { pushes = true; push0 = 1.35; push1 = both > .14 ? 1.35 : .04; }
        hopper = w != null && w.hops;

        Posture P = held = new Posture();
        wave = 0; flees = false;
        if ( !wet || lift < .9 ) { Scare( P ); Feed( P ); Display( P ); } else Scare( P );
        nose += P.nose; ta0 += P.tall; yo += P.yo; ro += P.ro; hn += P.hn; tuck = Max( tuck , P.tuck );
        if ( P.still || ate && q.eats != Eat.Pecks ) { g.m = 0; g.V = V3.zero; g.psi = head; m.step = Min( m.step , .2 ); }
        if ( flees ) { hopper = false; gait = WAY[(int)Walk.RunsInBursts].gait; pushes = true; push0 = 3.1; push1 = 2.7; slide = 5; g.V = Fwd( m.psi ); g.m = 1; g.psi = m.psi; nose -= 9; s0_ = s1_ = .3; }

        // a run at it: faster and faster , and it is not let go before it has room
        if ( ( fled ?? q.takeOff ) == TakeOff.TakesARun && !wet && m.go > .5 && !( run > 0 ) && hops <= 0 && !posing ) {
            runUp += h; double e = Sm( 0 , .9 , runUp ); hopper = false; gait = new Gait_( .30 , Mix( .20 , .12 , e ) , .17 ); pushes = true; push0 = 1.2 + 2.4 * e; push1 = 1 + 2.2 * e; slide = 5;
            g.V = Fwd( head + ( stroll > 0 ? 0 : Wrap( m.psi - head ) * .2 ) ); g.m = 1; g.psi = head; nose += -8 * e; ta0 += .05; s0_ = s1_ = .75 * e;
            if ( m.x[1] < .8 ) { if ( runUp < 1.25 ) m.go = Min( m.go , .96 ); else m.go = Max( m.go , 1.01 ); }
        }
        else runUp = 0;

        // ── what is left of the landing
        if ( run > 0 ) {
            run -= h;
            if ( how == Landing.Struts ) {
                double e = Sm( .3 , 1.6 , run ) , k = Cl( ( moving - .6 ) / 3.4 ); slide = Mix( 4.6 , 1.0 , k ); gait = new Gait_( Mix( .24 , .40 , k ) , Mix( .42 , .15 , k ) , Mix( .24 , .20 , k ) ); pushes = true; push0 = Mix( 1.45 , 0 , k ); push1 = both > .12 ? 1.25 * ( 1 - k ) : .05;
                if ( run < 2.7 ) { g.V = Fwd( head ); g.m = 1; g.psi = head; }
                nose += 16 * k + 7 * e; ta0 += .12 * e;
                if ( q.walk != Walk.Struts ) { double w1 = Sin( PI * f ); ta0 += .08 * w1 * ( 1 - k ); ro += -sd * 4 * w1 * ( 1 - k ); yo += sd * 6 * ( sw >= 0 ? Cos( PI * f ) : 0 ) * ( 1 - k ); hn += ( -18 * Sm( 0 , .35 , f ) * ( 1 - Sm( .45 , 1 , f ) ) + 6 ) * ( 1 - k ); }
                s0_ = s1_ = .42 * e + .10 + .22 * k;
                if ( run <= 0 && lo != null ) { hit[0] = hit[1] = .32; m.shake = Max( m.shake , .55 ); }
            }
            else if ( how == Landing.SkisOnWater || how == Landing.Skids ) {
                bool dry = how == Landing.Skids; double z = Cl( moving / ( dry ? 3.6 : 4.6 ) ); slide = dry ? 1.05 + .9 * ( 1 - z ) : .58 + .62 * ( 1 - z ); double e = Sm( .12 , .8 , z );
                ta0 += .34 * e; nose += 25 * e; toe0 = .62 * e; s0_ = s1_ = .92 * e + .05; ro += skew * ( 5 * Sin( clock * 7.3 ) * e + 4 * e * ( 1 - z ) ); spray -= h * moving;
                if ( dry && spray < 0 && moving > .9 ) { spray = .34; S.Ring( p.OnGround , .35 + .12 * moving , .55 ); }
                if ( spray < 0 && moving > .9 ) {
                    spray = .42; V3 fw = Fwd( head ) , rt = Right();
                    for ( int s = 1; s >= -1; s -= 2 ) {
                        V3 at = Add( Add( p.OnGround , fw , .45 ) , rt , s * .18 ); S.Ring( at , .5 + .10 * moving , .9 );
                        for ( int j = 0; j < 2; j++ ) { double c = rnd.Next(); V3 vv = Add( fw * ( moving * ( .45 + .3 * c ) ) , rt , s * ( .7 + 1.1 * rnd.Next() ) ) + V3.up * ( 1.3 + 2.6 * c * z ); rnd.Next(); S.Drop( new V3( at.x , .05 , at.z ) , vv ); }
                    }
                }
                if ( moving < .75 || run <= 0 ) { run = 0; lo = new double[2]; lw = new[] { .2 * K.wingsStayOpen , .75 * K.wingsStayOpen }; yy -= 1.1 * K.landsHeavy; pp += 30 * skew; later = 1.3; }
            }
            // right over , nose first , as far as its own length carries it
            if ( rolling != null ) {
                double Rr = .55 * q.body.length , once = TAU * Max( .45 , Rr ) * .92; Roll_ z = rolling; slide = .55; z.d += Max( once / .85 , moving ) * h; double a = Cl( z.d / ( z.n * once ) );
                flip = -360 * z.n * a; ta0 += Rr * .55 * Abs( Sin( flip * RAD ) ) + .10 * Sin( PI * a ) - Max( 0 , lift - .55 ) * .6 * Sm( 0 , .12 , a ) * Sm( 1 , .85 , a ); tuck = Sm( 0 , .1 , a ) * Sm( 1 , .9 , a ); ro += z.sd * 5 * Sin( PI * a ); g.m = 0; g.V = V3.zero;
                if ( ( spray -= h * moving ) < 0 ) { spray = .8; S.Ring( p.OnGround , .5 , .5 ); }
                if ( a >= 1 ) { run = 0; flip = 0; rolling = null; gv = gv * .5; hit[0] = hit[1] = .45; lo = new double[2]; lw = new[] { .25 * K.wingsStayOpen , .5 * K.wingsStayOpen }; dizzy = .6; later = 1.4; qq -= 60; }
            }
        }
        // standing on its point: it quivers , thinks about it , and lets itself down
        if ( stuck > 0 ) {
            stuck -= h; stuckT += h; double e = Sm( 0 , .7 , stuck ) , a = 9 * Sin( stuckT * 31 ) * Exp( -stuckT * 3.4 ); g.m = 0; g.V = V3.zero; m.step = 0; m.go = Min( m.go , .4 );
            nose += ( -104 + a ) * e; ta0 += ( .5 * q.body.length + .16 - lift ) * e; tuck = e;
            if ( stuck <= 0 ) { hit[0] = hit[1] = .5; lo = new double[2]; lw = new[] { .1 , .3 }; later = .8; }
        }
        // giddy
        if ( dizzy > 0 ) { dizzy -= h * .5; double e = Max( 0 , dizzy ); ro += 9 * e * Sin( sits * 5.2 ); yo += 10 * e * Sin( sits * 3.7 + 1 ); nose += 5 * e * Sin( sits * 4.4 ); s0_ = s1_ = .35 * e; }
        if ( later > 0 && ( later -= h ) <= 0 ) m.shake = Max( m.shake , .8 );

        // hops that get smaller: each one is thrown up by the last , and the wings go out to steady it
        if ( hops > 0 ) {
            slide = p.y <= lift + .05 ? 1.2 : .12;
            bool on = p.y <= lift + .04 && yy <= .2;
            if ( on ) {
                hopU -= h;
                if ( hopU <= 0 ) {
                    int n = hops--;
                    if ( n > 1 ) { yy = ( n == 2 ? 2.1 : n == 3 ? 3.0 : 3.9 ) * ( bigHops ? 1.32 : 1 ) * Mix( 1 , K.steps , .6 ); gv = gv * ( bigHops ? .86 : .72 ); hopU = bigHops ? .05 : .10; hit[0] = n == 2 ? .40 : n == 3 ? .62 : .9; hit[1] = n == 2 ? .46 : n == 3 ? .55 : .8; pp += ( rnd.Next() - .5 ) * 70; qq += 70; S.Ring( p , .7 , .6 ); }
                    else { hops = 0; gv = gv * .45; hit[0] = .28; hit[1] = .34; lo = new double[2]; later = .9; }
                }
            }
            else nose += ( bigHops ? 17 : 8 ) * Cl( yy / 3 , -1 , 1 );
            lw = hops > 0 ? new[] { .8 , 1.05 } : new[] { .05 * K.wingsStayOpen , .32 * K.wingsStayOpen };
            s0_ = s1_ = .10;
        }

        // ── sitting like something else , until it wants to be a bird again
        if ( posing ) {
            bool leave = m.go > .62 , stir = sits > ( stay > 0 ? 6.5 : 5 ) * Mix( 1 , K.wingsStayOpen , .7 ) && ( g.m > .3 || sits > 16 ) || ask == Ask.Off;
            if ( leave || stir ) posing = false;
            if ( posing ) {
                g.m = 0; g.V = V3.zero; m.step = 0; s0_ = s1_ = 1; double e = Sm( 0 , 1.1 , sits );
                if ( like == Landing.OpensLikeALily ) { nose += 34 * e; ta0 += .10 * e - Max( 0 , lift - .55 ) * .82 * e; }
                else if ( like == Landing.AsStandingStones ) nose += 20 * Sm( 0 , .8 , sits );
                else { nose += 58 * Sm( 0 , .35 , sits ); ta0 += .16; toe0 = 0; }
            }
            else if ( !leave ) { lo = new double[2]; lw = new[] { .2 , .5 }; }
        }
        if ( ps > .05 && !posing ) { double e = Sm( 0 , .6 , ps ); s0_ = Max( s0_ , e * .4 ); s1_ = Max( s1_ , e * .4 ); }

        if ( gait != null && ( K.steps != 1f || K.quickFeet != 1f ) ) gait = new Gait_( gait.far * K.steps , gait.slow / K.quickFeet , gait.high * Mix( 1 , K.steps , .7 ) );
        if ( pushes && ( K.steps != 1f || K.quickFeet != 1f ) ) { double k = Cl( (double)K.steps * K.quickFeet , .4 , 2.2 ); push0 *= k; push1 *= k; }
        tall = ta.To( ta0 );
        nose = Min( nose , ( posing ? 82 : 56 ) - q.ground.stands ); noseUp = no.To( nose );
        toe += ( toe0 - toe ) * Ease( 9 );
        if ( P.sp != 0 || P.hasTwo ) { s0_ = Max( s0_ , P.hasTwo ? P.sp0 : P.sp ); s1_ = Max( s1_ , P.hasTwo ? P.sp1 : P.sp ); }
        double es = Ease( how == Landing.SkisOnWater || posing ? 9 : 6 ); spread[0] += ( s0_ - spread[0] ) * es; spread[1] += ( s1_ - spread[1] ) * es;
        tuckIn += ( tuck - tuckIn ) * Ease( 16 );
        thrust = th2.To( hn ); tip[0] = oy.To( yo ); tip[1] = opp.To( po ); tip[2] = oz.To( ro );
    }

    // ── one moment of being down
    double beatBy; bool beats;
    void OnTheGround()
    {
        hopping = q.gait == Gait.Hops;
        if ( hopper || hops > 0 ) hopping = true;
        else if ( WAY[(int)q.walk].gait != null || run > 0 || runUp > 0 || flees ) hopping = false;
        if ( hops > 0 ) hopT = 0;
        double was = hopT;
        Stand_();
        FeetOnTheGround();
        if ( down && th > 74 && !posing ) { th += ( 74 - th ) * .25; qq = Min( 0 , qq ); }
        if ( !down ) { Goes(); fled = null; return; }

        Posture P = held;
        if ( P.hasTail ) { te.Pin( P.tail , .16 ); tf.Pin( P.fan , .16 ); }
        if ( P.close > 0 ) foreach ( Spring f in fl ) f.Pin( 1 , .3 * P.close );
        if ( P.beat > 0 ) { am[0] = .75 * P.beat; am[1] = .72 * P.beat; flap = amp = .7 * P.beat; if ( !beats ) { beats = true; beatBy = Floor( ph ) + .02; } beatBy += q.beat.perSecond * 1.7 * H; ph = beatBy; } else beats = false;
        Way w = WAY[(int)q.walk];
        if ( hopper && was > 0 && hopT == 0 && yy > .5 ) {
            if ( w.big ) { yy *= 1.55; gv = gv * 1.5; foreach ( Spring f in fl ) f.v -= 5; hit[0] = hit[1] = .5; qq += 90; }
            if ( w.rolls && !( ov > 0 ) ) { tuckIn = 1; yy *= 1.5; ov = .0001; ovT = 2 * yy / 15; }
        }
        if ( ov > 0 ) { ov += H / ( ovT == 0 ? .62 : ovT ); flip = -360 * Sm( 0 , 1 , Cl( ov ) ); tuckIn = Sm( 0 , .2 , ov ) * Sm( 1 , .8 , ov ); if ( ov >= 1 ) { ov = 0; flip = 0; } }
    }

    void Stand_()
    {
        CrystalMind m = mind; double[] x = m.x; const double h = H; Ground G = q.ground;
        m.Stand( S , g );
        double go = m.go; bool wet = S.wet && WaterHome;
        Tread();
        V3 V = g.V; double moving;
        // moving about on foot , or paddling , or hopping
        if ( wet ) { double k = g.m * T.brisk; gv = Add( gv * ( 1 - ( slide ?? 1.1 ) * h ) , V , k * h * 2.6 * ( .6 + .4 * Sin( clock * 3.1 ) ) ); moving = gv.Flat; }
        else if ( !hopping ) { bool st = FootUp >= 0; gv = Add( gv * ( 1 - ( slide ?? 5 ) * h ) , V , ( g.m > .18 ? 1 : 0 ) * T.brisk * h * 8.5 * ( st ? ( pushes ? push0 : 1.15 ) : ( pushes ? push1 : .75 ) ) ); moving = gv.Flat; }
        else {
            bool on = p.y <= lift + .05; gv = gv * ( 1 - ( on ? slide ?? 9 : .4 ) * h );
            if ( on && m.step >= 1 && hopT == 0 ) { m.step = .25 * rnd.Next(); double l = V.Flat; if ( l == 0 ) l = 1; double k = Cl( V.Flat == 0 ? 1 : V.Flat , .35 , 1 ); hopV = new V3( V.x / l * ( 1.3 + 1.2 * k ) , 2.0 + .8 * k + .6 * rnd.Next() , V.z / l * ( 1.3 + 1.2 * k ) ); hopT = .13; }
            if ( hopT != 0 ) { hopT -= h; if ( hopT <= 0 ) { hopT = 0; gv = hopV.OnGround; yy = hopV.y; pp += ( rnd.Next() - .5 ) * 90; } }
            moving = gv.Flat;
        }
        // turning to face where it is going , or what it has been looking at for a while
        double gy , gp; m.Look( out gy , out gp ); double over0 = Wrap( gy - head ) , tT = 0;
        if ( g.m > .18 || go > .35 ) tT = Wrap( g.psi - head ) * Cl( g.m * 1.3 + go * 1.2 ); else if ( Abs( over0 ) > 62 && m.look != Gaze.Self ) tT = over0 - Sign( over0 ) * 50;
        r += ( Cl( tT * 2.6 , -190 , 190 ) * ( !hopping || wet ? .6 : 1 ) - r ) * Ease( 7 * T.quick ); head += r * h;

        // held up by a spring: it sinks into it , and comes back up past where it was
        cr.To( Sm( .50 , .95 , go ) * ( 1 - .4 * x[1] ) );
        double rest = lift + tall - cr.x * G.crouches , wk = G.springy * T.quick;
        if ( p.y < rest + .001 || wet ) yy += ( ( ( wet ? rest + .05 * Sin( clock * 1.35 + luck * 6 ) + .025 * Sin( clock * 2.4 ) : rest ) - p.y ) * wk * wk - 2 * ( wet ? .22 : .30 ) * wk * yy ) * h; else yy -= G0 * h;
        double y0 = p.y; p = new V3( p.x + gv.x * h , p.y + yy * h , p.z + gv.z * h );
        if ( y0 > rest + .03 && p.y <= rest + .03 && yy < -.8 ) { sq.v += -yy * 2.6; pp += rnd.Next() < .5 ? 30 : -30; }
        // two of them cannot sit in one place
        foreach ( CrystalBird a in S.birds ) if ( a != this && a.down ) { V3 d = p - a.p; double l = d.Flat , n = T.room * .62; if ( l == 0 ) l = .01; if ( l < n ) { double k = ( n - l ) * 1.6 * h / l; p = new V3( p.x + d.x * k , p.y , p.z + d.z * k ); } }

        // weight from one side to the other: slow , and never quite even
        shT -= h * ( .6 + .8 * x[6] );
        if ( shT < 0 ) { shT = ( 2.2 + 4.5 * rnd.Next() ) * T.dwell; double a = T.sway * ( .4 + .6 * rnd.Next() ); sh = ( sh == 0 ? 1 : sh ) > 0 ? -a : a; pp += Sign( sh ) * 14; shSet = true; }
        double pT = ( shSet ? sh : 0 ) * ( 1 - .6 * x[1] ) + T.wobble * T.nerves * .5 * Noise( 2 ) - Cl( r * .03 , -6 , 6 ) + go * 3 * Noise( 4 );
        pp += ( ( pT - phi ) * G.steady * G.steady - 2 * .26 * G.steady * pp ) * h; phi += pp * h;

        // wings: out for balance on the side it is falling to , half open when it is thinking of leaving , shut one after the other
        for ( int i = 0; i < 2; i++ ) { hit[i] *= Exp( -h * ( i == 1 ? 2.3 : 1.9 ) * T.quick ); if ( lo != null ) lo[i] += h * T.quick / Math.Pow( T.dwell , .4 ); }
        double think = Sm( .34 , .92 , go );
        for ( int i = 0; i < 2; i++ ) {
            int sd = i == 0 ? 1 : -1; double bal = Cl( ( phi * sd - 3 ) * .035 ) + Cl( pp * sd * .004 , 0 , .5 ) , kept = lo != null ? 1 - Sm( lw[i] * .45 , lw[i] * .45 + .95 , lo[i] ) : 0;
            fl[i].To( 1 - Cl( Max( hit[i] * .95 , kept * ( .78 + .12 * Sin( clock * 5 + i * 2 ) ) ) + bal * .75 + think * ( .50 + .10 * sd * Noise( 6 ) ) + m.stretch[i] * .85 + .12 * m.shake + spread[i] ) );
            ex[i].To( 1 ); am[i] = 0; ld[i].To( think * .4 - .15 );
        }
        shk = m.shake > 0 ? Sin( clock * 46 ) * m.shake * m.shake : 0;
        flap += ( 0 - flap ) * Ease( 8 ); amp = flap;
        double pg = Floor( ph ) + ( ph - Floor( ph ) > .6 ? 1 : 0 ); ph += ( pg + .02 - ph ) * Ease( 6 );
        br *= 1 - Ease( 5 ); stall *= 1 - Ease( 6 ); CL += ( 1 - CL ) * Ease( 6 ); dive = 0; u *= 1 - Ease( 8 );
        double nose = G.stands + noseUp - 22 * m.pk * G.bows + 8 * al.x * G.rearsUp - 12 * cr.x - 5 * x[3];
        qq += ( ( nose - th ) * 70 * T.quick - qq * 7.5 ) * h; th += qq * h;
        al.To( Cl( .15 + 1.0 * x[1] + .35 * x[2] + .4 * go - .75 * x[3] ) );
        op.To( Cl( .10 + .55 * x[2] + .35 * x[5] + .25 * x[6] - .45 * x[3] - .9 * Sm( .25 , .8 , x[1] ) * ( 1 - go ) + .10 * Noise( 7 ) + .10 * Sin( clock * T.breath ) ) );
        sq.To( Cl( ( rest - p.y ) * 2.2 , -.3 , 1 ) ); tw.To( -phi * 1.2 - pp * .05 ); ty.To( -r * .14 - ( m.look == Gaze.Self ? 14 * m.pSide : 0 ) + 6 * Noise( 8 ) );
        te.To( 6 * x[1] - 10 * cr.x + -qq * .07 + 4 * Noise( 9 ) - yy * 3 ); tf.To( Cl( .06 + .55 * x[5] * x[5] + .5 * hit[0] + .5 * hit[1] + .25 * think ) );
        v = new V3( gv.x , yy , gv.z ); s0 = moving; vy = yy;
        if ( wet && moving > .5 && ( flapped -= h ) < 0 ) { flapped = .55; S.Ring( p , 1.2 , 1.5 ); }

        // over the edge
        if ( go >= 1 && cr.x > G.ready ) {
            down = false; up = G.looksRun ? 2.4 : .5; bout = true; flap = .7; ph = Floor( ph ) + .02; vy = G.jumps * ( .85 + .4 * x[1] ); s0 = Max( s0 , G.jumps * .5 ); sl = 0; past.Clear(); CL = 1.4; m.go = 0; m.air = 0; hit[0] = hit[1] = 0; phi *= .5; gv = V3.zero; yy = 0; shT = 2;
            if ( S.wet ) S.Splash( p.OnGround , 4 , .8 ); else S.Ring( p , 1.1 , .8 );
        }
    }
    bool shSet;

    // ── two feet. Each has its own spot
    V3 FootSpot( int i , double ahead )
    {
        Feet f = q.feet; int s = i == 0 ? 1 : -1; double x = s * f.apart * wideBy * ( ( luck > .5 ) == ( i > 0 ) ? 1.08 : .95 ) , z = toe + f.hipForward * Cos( th * RAD ) * .9 + ( i > 0 ? .05 : -.04 ) * ( luck - .3 ) * 2 , c = Cos( head * RAD ) , n = Sin( head * RAD );
        return new V3( p.x + c * x + n * z + gv.x * ahead , 0 , p.z - n * x + c * z + gv.z * ahead );
    }

    void FeetOnTheGround()
    {
        if ( !down || fig != null ) return;
        const double h = H; Gait_ G = gait ?? STEP;
        bool air = p.y > lift + .10 && yy > -6 && hopT == 0 && ( hopping || hops > 0 ) && ( yy > .4 || p.y > lift + .2 );
        int swing = Swinging;
        for ( int i = 0; i < 2; i++ ) {
            Foot f = feet[i] , o2 = feet[1 - i];
            if ( air ) { f.on = false; f.t = 1; f.wait = i == 1 ? .02 + .05 * luck : .01; V3 t = FootSpot( i , .02 ); t.y = Max( 0 , p.y - lift ); f.p = Mix( f.p , t , Ease( 26 ) ); continue; }
            if ( !f.on ) {
                f.wait -= h; V3 t = FootSpot( i , .04 ); t.y = Max( 0 , f.p.y - h * 3 );
                if ( f.wait <= 0 ) { f.on = true; f.t = 1; t.y = 0; f.p = Mix( f.p.OnGround , t , .8 ); f.slip = gv.OnGround * .55; f.slips = true; yy -= .35; swv += ( i == 1 ? -1 : 1 ) * .35; S.Ring( f.p , S.wet ? .5 : .28 , S.wet ? 1.1 : .5 ); }
                else f.p = Mix( f.p , t , Ease( 20 ) );
                continue;
            }
            if ( f.slips ) { f.p = Add( f.p , f.slip , h ); f.slip = f.slip * Exp( -h * 14 ); f.p.y = 0; }
            if ( f.t < 1 ) {
                f.t = Min( 1 , f.t + h / ( G.slow / Sqrt( T.quick ) ) ); double e = Sm( 0 , 1 , f.t );
                f.to = Mix( f.to , FootSpot( i , .10 ) , .25 ); f.p = Mix( f.from , f.to , e ); f.p.y = G.high * Sin( PI * f.t );
                if ( f.t >= 1 ) { f.p.y = 0; yy -= .22; if ( S.wet ) S.Ring( f.p , .4 , .9 ); }
            }
            else if ( swing < 0 && o2.on && o2.t >= 1 ) {
                V3 t = FootSpot( i , .12 ); double d = ( t - f.p ).Flat , od = ( o2.p - FootSpot( 1 - i , .12 ) ).Flat;
                if ( d > G.far + .05 * luck && d >= od * .8 ) { f.from = f.p; f.to = t; f.t = 0; swing = i; swv += ( i == 1 ? 1 : -1 ) * .42; }
            }
        }
        // it leans over whichever one is carrying it
        int lifted = !feet[0].on || feet[0].t < 1 ? 0 : !feet[1].on || feet[1].t < 1 ? 1 : -1;
        double w = lifted >= 0 && !air ? ( lifted == 1 ? 1 : -1 ) * .8 : Cl( phi / 6 , -1 , 1 ) * .75;
        swv += ( ( w * q.feet.apart * .62 - sway ) * 46 - swv * 8.5 ) * h; sway += swv * h;
    }

    void FeetInTheAir()
    {
        if ( down ) return;
        sway *= 1 - Ease( 6 ); swv *= 1 - Ease( 6 );
        Feet f = q.feet; double near = Swims( q ) ? 0 : Sm( 1.6 , .3 , p.y - lift );
        for ( int i = 0; i < 2; i++ ) {
            Foot k = feet[i]; k.on = false; k.wait = 0; int s = i == 0 ? 1 : -1;
            V3 t = At3( s * f.apart * .8 , Mix( f.hipUp - .16 , -lift , near ) , Mix( f.hipForward - .42 , f.hipForward + .10 , near ) );
            // long ones lie side by side , straight out behind. They go along with it , or they would come off at the hip
            if ( f.Trail ) { k.p = k.p + ( p - before ); V3 h = At3( s * f.apart , f.hipUp , f.hipForward ) , b = At3( s * f.apart * .5 , f.hipUp - f.trailLow , f.hipForward - f.length ) , c = At3( s * f.apart , f.hipUp - f.length , f.hipForward + .12 ); t = Add( h , Nrm( Mix( b - h , c - h , near ) ) , f.length ); }
            k.p = Mix( k.p , t , Ease( f.Trail ? 11 : 18 ) );
            if ( ( k.p - t ).Length > Max( 1 , f.length * 1.5 ) ) k.p = t;
        }
    }
}
}
