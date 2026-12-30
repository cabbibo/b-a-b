using System;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Ways of coming down , of going up , of eating , of being scared and of showing off. The same bird , with the same weight and the same wings , wanting to do it differently.
// None of these is a set of poses. Each one asks for something: come in lower and faster , let go over the spot , stand on one foot longer. What the body does about it is the body's own.
public partial class CrystalBird
{
    // what is added to the way it stands
    class Posture { public double nose , tall , yo , ro , hn , sp , tuck , close , beat; public bool still , hasTwo , hasTail; public double sp0 , sp1 , tail , fan;
        public void Two( double a , double b ) { hasTwo = true; sp0 = a; sp1 = b; }
        public void Tail( double up , double open ) { hasTail = true; tail = up; fan = open; } }

    static double Smooth( double a , double b , double x ) { return Sm( a , b , x ); }

    // ── asked for something by somebody. It goes up if it has to , comes round , and does it
    enum Ask { None , Off , Round , Land }
    enum Wish { None , Eat , Show , Fright }
    Ask    ask;
    Wish   wish;
    int    wishN;
    double askT , flyFor , stay , wishW;
    bool   asks , asks2 , after;                    // asks: leave , now
    double? stroll , way3;

    public void GoFly( double seconds ) { flyFor = seconds; wish = Wish.None; stay = 0; asks = false; stroll = way3 = null; after = false; ask = down ? Ask.Off : Ask.None; if ( mz != null ) mz.T = Min( mz.T == 0 ? 1 : mz.T , 1 ); }
    public void ComeDown()   { flyFor = 0; wish = Wish.None; asks = false; ask = down ? Ask.Off : Ask.Round; askT = down ? 0 : 1.4; stroll = way3 = null; if ( spell != null ) spell.rest = 0; }
    public void Stroll()   { ComeDown(); if ( down ) ask = Ask.None; stroll = 11; }
    public void GoUp()   { flyFor = 0; wish = Wish.None; asks = true; if ( !down ) { ask = Ask.Round; askT = 1.4; } stroll = way3 = null; after = false; }
    public void Peck()    { Wishes( Wish.Eat , 2 ); mind.pkT = mind.pk = 0; }
    public void ShowOff()  { Wishes( Wish.Show , 1 ); showing = null; }
    public void Startle()  { Wishes( Wish.Fright , 1 ); scaredOnce = false; scare = null; }
    void Wishes( Wish k , int n ) { flyFor = 0; asks = false; wish = k; wishN = n; wishW = 0; if ( !down && k != Wish.Fright ) { ask = Ask.Round; askT = 1.4; } else ask = Ask.None; stroll = way3 = null; after = false; }

    void Asked()
    {
        Told();
        CrystalMind m = mind; bool first = S.birds[0] == this;
        if ( flyFor > 0 ) {
            flyFor -= H;
            if ( !down ) { ask = Ask.None; m.set = Min( m.set , .08 ); m.spot = null; m.x[1] = Min( m.x[1] , .35 ); }
            else if ( sits > 1.2 && ask == Ask.None ) ask = Ask.Off;
        }
        Heed();
        if ( first ) S.Lay();
        if ( first && S.keepUp > 0 ) {
            S.keepUp -= H;
            if ( down ) { stay = 0; posing = false; m.go = Min( 1.02 , m.go + 1.2 * H ); }
            else { m.set = Min( m.set , .1 ); m.spot = null; m.x[1] = Min( m.x[1] , .4 ); }
        }
        if ( wish != Wish.None && ( down || wish == Wish.Fright ) ) {
            bool idle = !down || sits > 1.4 && !( run > 0 ) && !( hops > 0 ) && !( stuck > 0 ) && rolling == null;
            if ( down ) { stay = Max( stay , 1.5 ); if ( posing && sits > 2.6 ) posing = false; }
            if ( idle ) {
                if ( wish == Wish.Fright ) { m.x[1] = Max( m.x[1] , .98 ); m.shock = 1.1; m.from = p + Fwd( head + 60 * rnd.Next() - 30 ) * 5; m.hasFrom = true; wish = Wish.None; stay = 0; }
                else if ( wish == Wish.Show ) { asks2 = true; wish = Wish.None; }
                else if ( !( m.pkT > 0 ) ) {
                    if ( wishN-- <= 0 ) wish = Wish.None;
                    else if ( wishW > 0 ) { wishW -= H; wishN++; }
                    else { wishW = .35; m.pkL = m.pkT = T.peck; m.LookAway( 0 , -60 , 1.2 ); }
                }
            }
        }
        if ( asks && down ) { stroll = null; stay = 0; if ( sits > 1.3 && !( run > 0 ) && !( hops > 0 ) && !( stuck > 0 ) && ( !posing || sits > 3 ) ) m.go = Min( 1.02 , m.go + 1.3 * H ); }
        if ( ask == Ask.Off ) { if ( down ) { stay = 0; m.go = Min( 1.02 , m.go + 1.5 * H ); } else { ask = Ask.Round; askT = 0; } }
        else if ( ask == Ask.Round ) {
            askT += H; m.set = Min( m.set , .1 );
            V3 h = S.home , c = Add( p , Fwd( head ) , 10.5 );
            if ( ( p - h ).Flat > 7 ) m.psi += Wrap( YawTo( h - p ) - m.psi ) * Ease( 2 );
            if ( ( askT > 1.6 && p.y > lift + 2.2 || askT > 9 ) && Abs( phi ) < ( askT > 6 ? 40 : 16 ) && ( ( c - h ).Flat < 15 || askT > 6 ) ) { ask = Ask.Land; m.spot = new Spot { p = c.OnGround }; m.set = .97; }
        }
        else if ( ask == Ask.Land && !down ) {
            m.set = Max( m.set , .97 ); m.shock *= .9; if ( m.x[1] > .4 ) m.x[1] *= .97;
            if ( m.spot != null && q.landing != Landing.Plainly ) { V3 d = m.spot.p - p , f = Fwd( head ); double D = d.Flat; if ( D > 2.6 && Dot( d , f ) / D < .3 ) m.spot = null; }
            if ( m.spot == null ) { V3 h = S.home , c = Add( p , Fwd( head ) , 10 ) , d = c - h; double l = d.Flat; if ( l > 12 ) c = Add( h , d , 12 / l ); m.spot = new Spot { p = c.OnGround }; }
        }
        if ( stay > 0 && down ) { stay -= H; m.go = Min( m.go , .25 ); }
    }

    // ── eating. The mind says when; this says how
    bool ate; Eat ateHow; double atS , stamped;
    static double Long( Eat e )
    {
        switch ( e ) {
            case Eat.Stabs: return 1.05; case Eat.ProbesDeep: return 1.7; case Eat.TipsUp: return 2.8; case Eat.Sweeps: return 2.1; case Eat.Stamps: return 1.5;
            case Eat.Hammers: return 1.0; case Eat.Rocks: return 2.0; case Eat.ThrowsItsHeadBack: return 1.6; case Eat.ShadesIt: return 2.8;
        }
        return 0;
    }

    void Feed( Posture P )
    {
        CrystalMind m = mind; double L = Long( q.eats );
        if ( L == 0 ) { ate = false; return; }
        if ( m.pkT > 0 && !ate ) { ate = true; ateHow = q.eats; m.pkL = m.pkT = L * ( .82 + .36 * rnd.Next() ); atS = rnd.Next() < .5 ? -1 : 1; }
        else if ( !( m.pkT > 0 ) ) ate = false;
        if ( !ate ) return;
        double u = Cl( 1 - m.pkT / m.pkL ) , e = Sm( 0 , .18 , u ) * Sm( 1 , .84 , u ) , t = u * m.pkL , s = atS , pk = 0;
        switch ( ateHow ) {
            case Eat.Stabs: { double a = Sm( .60 , .66 , u ); pk = -.22 * Sm( 0 , .4 , u ) * ( 1 - a ) + 1.05 * a * Sm( 1 , .80 , u ); P.nose += 9 * Sm( 0 , .4 , u ) * ( 1 - a ) - 26 * a * Sm( .95 , .75 , u ); P.hn += -9 * Sm( .1 , .5 , u ) * ( 1 - a ) + 20 * a * Sm( .9 , .7 , u ); P.tall += .05 * Sm( 0 , .4 , u ) * ( 1 - a ); break; }
            case Eat.ProbesDeep: pk = e; P.nose += -16 * e; P.yo += 5 * Sin( t * 13 ) * e; P.ro += 3 * Sin( t * 9.1 ) * e; P.tall -= .04 * e; P.hn += ( 6 + 5 * Sin( t * 11 ) ) * e; break;
            case Eat.TipsUp: pk = e; P.nose += -( 74 + 5 * Sin( t * 4.1 ) ) * e; P.tall += .10 * e; P.ro += 5 * Sin( t * 3.3 ) * e; P.Tail( -14 * e , .2 ); break;
            case Eat.Sweeps: pk = .92 * e; P.yo += 30 * s * Sin( TAU * u * 2.2 ) * e; P.ro += -7 * s * Cos( TAU * u * 2.2 ) * e; P.nose -= 10 * e; break;
            case Eat.Stamps: {
                double a = 1 - Sm( .55 , .62 , u ) , w = Abs( Sin( t * 17 ) ); P.tall += .055 * w * a * e; P.ro += 6 * Sin( t * 17 ) * a * e; P.nose += 10 * a * e;
                if ( a > .5 && w > .985 && !( stamped > 0 ) ) { stamped = .12; S.Ring( p , .5 , .6 ); }
                stamped -= H; pk = Sm( .66 , .74 , u ) * Sm( 1 , .86 , u ); P.nose -= 14 * pk; m.LookAway( 0 , -60 , Max( .05 , m.pkT ) ); break; }
            case Eat.Hammers: { double w = .5 + .5 * Cos( TAU * t * 7.5 ); pk = e * ( .45 + .6 * w ); P.nose += -( 6 + 15 * w ) * e; P.hn += ( -6 + 16 * w ) * e; P.tall -= .03 * e; break; }
            case Eat.Rocks: { double w = Sin( TAU * t * 1.15 ); pk = e * ( .55 + .45 * w ); P.nose += ( -10 - 20 * w ) * e; P.tall += .03 * w * e; P.Tail( 12 * w * e , .3 ); break; }
            case Eat.ThrowsItsHeadBack: { double a = Sm( .40 , .52 , u ) * Sm( 1 , .86 , u ); pk = Sm( 0 , .12 , u ) * Sm( .40 , .30 , u ) - 1.2 * a; P.nose += 20 * a - 10 * Sm( 0 , .12 , u ) * Sm( .4 , .3 , u ); P.hn += ( 6 * Sin( t * 19 ) - 6 ) * a; P.tall += .05 * a; break; }
            case Eat.ShadesIt: P.sp = .96 * e; pk = e * ( .35 + .65 * Sm( .35 , .45 , u ) * Sm( .85 , .72 , u ) ); P.nose += -14 * e; P.tall -= .05 * e; P.Tail( -10 * e , .95 * e ); P.yo += 10 * s * Sin( t * .9 ) * e; break;
        }
        m.pk = pk;
    }

    // ── frights. It starts when fear comes up past the middle , once , and is over when it is over
    class Act { public double t , T , s; public Fright k; public Show show; public TakeOff off; public bool d; }
    Act scare , flown , showing , going;
    bool scaredOnce; TakeOff? fled; bool flees;
    static double Long( Fright f )
    {
        switch ( f ) { case Fright.Freezes: return 1.8; case Fright.PuffsUp: return 1.7; case Fright.BurstsAway: return .8; case Fright.Runs: return 1.7; case Fright.PlaysDead: return 2.6; case Fright.DivesLow: return 1.3; case Fright.RollsAway: return .9; }
        return 0;
    }

    void Scare( Posture P )
    {
        CrystalMind m = mind; double x = m.x[1] , L = Long( q.fright );
        if ( scare == null && x > .55 && !scaredOnce && L > 0 ) { scare = new Act { k = q.fright }; scare.T = L * ( .8 + .4 * rnd.Next() ); scare.s = rnd.Next() < .5 ? -1 : 1; posing = false; stroll = null; showing = null; }
        scaredOnce = x > .55 || !( x < .35 ) && scaredOnce;
        Act z = scare; if ( z == null ) return;
        z.t += H; double u = z.t / z.T , e = Sm( 0 , .07 , z.t ) * Sm( 1 , .72 , u ) , t = z.t;
        if ( u >= 1 ) { scare = null; fled = null; if ( z.k == Fright.PlaysDead && down ) { hit[0] = hit[1] = .4; lo = new double[2]; lw = new[] { .1 , .3 }; yy = 1.6; m.shake = Max( m.shake , .7 ); } return; }
        if ( !down ) { flown = z; return; }
        P.still = true;
        switch ( z.k ) {
            case Fright.Freezes: P.tall -= ( .20 * lift + .03 ) * e; P.nose -= ( q.ground.stands + 4 ) * e * .8; m.go = Min( m.go , .45 ); m.shake = 0; m.LookAway( 0 , 4 , .1 ); P.close = e; P.Tail( 0 , 0 ); break;
            case Fright.PuffsUp: P.sp = 1.0 * e; P.tall += .14 * e; P.nose += 20 * e; P.Tail( 26 * e , 1 * e ); m.go = Min( m.go , .55 ); P.yo += 8 * z.s * Sin( t * 5 ) * e; P.ro += 4 * Sin( t * 31 ) * Exp( -t * 2 ); break;
            case Fright.Runs: m.go = Min( m.go , t < 1.0 ? .6 : .95 ); P.still = false; flees = true; break;
            case Fright.PlaysDead: { double a = Sm( 0 , .24 , t ) * Sm( 1 , .93 , u ); P.ro += z.s * ( 104 + 6 * Sin( t * 22 ) * Exp( -t * 5 ) ) * a; P.nose -= q.ground.stands * .8 * a; P.tall -= Max( .12 , lift - .26 ) * a; P.tuck = a; P.Two( ( z.s > 0 ? .05 : .34 ) * a , ( z.s > 0 ? .34 : .05 ) * a ); m.go = Min( m.go , .3 ); m.LookAway( 20 * z.s , -20 , .1 ); P.Tail( -8 * a , .2 ); break; }
            default: fled = z.k == Fright.BurstsAway ? TakeOff.BurstsUp : z.k == Fright.DivesLow ? TakeOff.LeapsLow : TakeOff.Somersaults; P.still = false; m.go = 1.02; P.tall -= .05; break;
        }
    }

    // the same frights with the air under it
    void Frightened()
    {
        Act z = flown; flown = null; if ( z == null ) return;
        const double h = H; double t = z.t , e = Sm( 0 , .07 , t ) * Sm( 1 , .72 , t / z.T );
        switch ( z.k ) {
            case Fright.Freezes: flap *= 1 - Ease( 10 ) * e; bout = false; break;
            case Fright.PuffsUp: br = Mix( br , 1.1 , Ease( 12 ) * e ); s0 *= 1 - 2.2 * h * e; vy += 5 * h * e; tf.Pin( 1 , .3 * e ); break;
            case Fright.BurstsAway: if ( !z.d ) { z.d = true; vy += 2.6; pp += z.s * 330; } flap = Max( flap , 1.1 * e ); head += z.s * 62 * h * e; s0 += 7 * h * e; break;
            case Fright.Runs: flap = Max( flap , 1.0 * e ); s0 += 6 * h * e; break;
            case Fright.PlaysDead: { double g = e * Sm( .7 , 1.1 , p.y - lift ); if ( t < .75 && g > .2 ) { foreach ( Spring f in fl ) f.Pin( .96 , .5 * g ); vy -= 9 * h * g; pp += z.s * 260 * h * g; flap *= 1 - Ease( 12 ) * g; } break; }
            case Fright.DivesLow: { double g = e * Sm( 1.0 , 2.6 , p.y - lift ); vy -= 17 * h * g; s0 += 5 * h * e; qq -= 260 * h * g; foreach ( Spring f in fl ) f.Pin( .62 , .25 * g ); break; }
            case Fright.RollsAway: over = 360 * Sm( 0 , .85 , t ) * z.s; if ( t > .85 ) over = 0; sl += z.s * 9 * h * e; vy += 9.5 * h * e; foreach ( Spring f in fl ) f.Pin( .35 , .2 * e ); break;
        }
    }

    // ── being looked at. It comes when it is in the mood , with somebody or something to do it for
    double? showIn; double wave , waveT;            // wave: feather after feather
    static double Long( Show s )
    {
        switch ( s ) { case Show.OpensEverything: return 2.8; case Show.FansItsTail: return 3.4; case Show.Bows: return 2.6; case Show.Sways: return 4.2; case Show.Twirls: return 2.6; case Show.Ripples: return 3.8; case Show.Flutters: return 2.4; case Show.StretchesUp: return 3.0; }
        return 0;
    }

    void Display( Posture P )
    {
        CrystalMind m = mind; double[] x = m.x; Show k = showing != null ? showing.show : q.shows; double L = Long( k );
        if ( L == 0 || scare != null || x[1] > .5 || m.go > .6 || run > 0 || hops > 0 || posing || stuck > 0 || m.pkT > 0 ) { if ( showing != null && x[1] > .5 ) showing = null; if ( !asks2 ) return; }
        showIn = ( showIn ?? 4 + 8 * rnd.Next() ) - H * ( .25 + 1.6 * x[5] + .6 * x[4] );
        if ( showing == null && sits > 1 && ( asks2 || showIn < 0 ) && L > 0 ) { asks2 = false; showing = new Act { show = k }; showing.T = L * ( .8 + .4 * rnd.Next() ); showing.s = rnd.Next() < .5 ? -1 : 1; showIn = 9 + 16 * rnd.Next(); }
        Act z = showing; if ( z == null ) return;
        z.t += H; double u = z.t / z.T , t = z.t;
        if ( u >= 1 ) { showing = null; return; }
        double e = Sm( 0 , .16 , u ) * Sm( 1 , .80 , u ) , look = 6;
        P.still = true; m.go = Min( m.go , .55 ); m.shake = Min( m.shake , .2 );
        switch ( k ) {
            case Show.OpensEverything: P.sp = 1.0 * e; P.Tail( 22 * e , 1 * e ); P.tall += .10 * e; P.nose += ( 14 + 2 * Sin( t * 23 ) ) * e; P.ro += 2.5 * Sin( t * 21 ) * e; break;
            case Show.FansItsTail: P.Tail( ( 36 + 5 * Sin( t * 9 ) ) * e , 1.15 * e ); P.nose -= 8 * e; P.yo += 16 * z.s * Sin( t * 1.9 ) * e; P.ro += 8 * z.s * Sin( t * 3.8 + .6 ) * e; P.sp = ( q.tail.Length < 3 ? .62 : .16 ) * e; P.tall += .03 * Abs( Sin( t * 5.7 ) ) * e; break;
            case Show.Bows: { double a = Math.Pow( Sin( PI * Cl( u * 2 % 1 ) ) , .8 ); P.nose += -40 * a; P.hn += 8 * a; P.tall -= .04 * a; P.sp = .42 * a; P.Tail( 24 * a , .7 * a ); look = -50 * a; break; }
            case Show.Sways: { double w = t * 2.5; P.ro += 17 * z.s * Sin( w ) * e; P.yo += 13 * z.s * Sin( w * .5 ) * e; P.hn += 7 * Cos( w ) * e; P.Two( ( .30 + .28 * Sin( w ) ) * e , ( .30 - .28 * Sin( w ) ) * e ); P.Tail( 10 * e , .6 * e ); break; }
            case Show.Twirls: { double a = 720 * Sm( .08 , .86 , u ) * z.s; oy.x = Wrap( a ); oy.v = 0; P.yo += Wrap( a ); P.sp = .72 * e; P.tall += .10 * e; P.nose += 8 * e; P.Tail( 10 * e , .8 * e ); P.ro += 5 * Sin( a * RAD ) * e; break; }
            case Show.Ripples: P.sp = .86 * e; wave = Max( 0 , e ); waveT = t; P.tall += .06 * e; P.nose += 8 * e; P.Tail( 14 * e , .8 * e ); break;
            case Show.Flutters: P.sp = 1.05 * e; P.beat = e; P.tall += ( .10 + .05 * Sin( t * TAU * q.beat.perSecond * 1.5 ) ) * e; P.nose += 26 * e; P.Tail( -10 * e , .8 * e ); break;
            case Show.StretchesUp: P.tall += .16 * e; P.nose += 34 * e; P.hn -= 8 * e; P.Two( Sm( .1 , .35 , u ) * Sm( .75 , .55 , u ) * .9 , Sm( .4 , .65 , u ) * Sm( 1 , .85 , u ) * .9 ); P.Tail( -16 * e , .35 * e ); look = 34 * e; break;
        }
        m.LookAway( 0 , look , .1 );
    }

    // ── going up. The legs give the push; what it does with it is its own
    double unrolled;                                // caught in the middle of a roll: it finishes it in the air
    void Goes()
    {
        double j = q.ground.jumps;
        TakeOff k = fled ?? q.takeOff;
        asks = false; stroll = way3 = null; unrolled = Wrap( flip );
        if ( k == TakeOff.Plainly ) { going = null; return; }
        going = new Act { off = k , s = rnd.Next() < .5 ? -1 : 1 };
        switch ( k ) {
            case TakeOff.SpringsUp:     vy = j * 1.75; s0 *= .5; up = .8; break;
            case TakeOff.TakesARun:     vy = j * .62; s0 = Max( s0 , 3.4 ); up = 2.4; break;
            case TakeOff.RisesStraight: vy = j * .85; s0 = .3; up = .8; break;
            case TakeOff.TwirlsUp:      vy = j * 1.15; s0 = .3; up = .8; break;
            case TakeOff.BurstsUp:      vy = j * 1.6; s0 = j * 1.15; head += ( rnd.Next() - .5 ) * 70; up = .6; flap = 1.15; foreach ( Spring f in fl ) f.v = -22; for ( int i = 0; i < 3; i++ ) S.Ring( p , .7 + .8 * i , .8 ); break;
            case TakeOff.LeapsLow:      vy = j * .72; s0 = Max( 3.8 , T.speed * .8 ); up = 1.6; break;
            case TakeOff.Somersaults:   vy = j * 1.7; s0 = Max( s0 , 1.7 ); up = 1.2; break;
        }
    }

    void ShutFor( double a , double b , double t ) { double k = 1 - Sm( a , b , t ); if ( k > 0 ) for ( int i = 0; i < 2; i++ ) { double w = k * ( 1 - .06 * i ); if ( fl[i].x < w ) { fl[i].x = w; fl[i].v = Min( 0 , fl[i].v ); } } }

    void Going()
    {
        Act z = going; if ( z == null ) return;
        z.t += H; double t = z.t;
        switch ( z.off ) {
            case TakeOff.SpringsUp:     ShutFor( .10 , .42 , t ); break;
            case TakeOff.LeapsLow:      ShutFor( .16 , .46 , t ); break;
            case TakeOff.Somersaults:   ShutFor( .26 , .58 , t ); flip = t < .62 ? -360 * Sm( 0 , .62 , t ) : 0; break;
            case TakeOff.RisesStraight: { double e = 1 - Sm( 1.0 , 1.8 , t ); s0 = Mix( s0 , Min( s0 , .5 ) , e ); vy += ( 2.3 - vy ) * Ease( 5 ) * e; bout = true; flap = Max( flap , 1.05 * e ); br = Max( br , .75 * e ); break; }
            case TakeOff.TwirlsUp:      { double e = 1 - Sm( .9 , 1.7 , t ); s0 = Mix( s0 , Min( s0 , .5 ) , e ); vy += ( 2.8 - vy ) * Ease( 5 ) * e; r += ( z.s * 620 * e - r ) * Ease( 6 ) * e; head += r * H * .6 * e; br = Max( br , .45 * e ); phi += ( z.s * 10 * e - phi ) * Ease( 4 ) * e; break; }
            case TakeOff.BurstsUp:      flap = Max( flap , 1.1 * ( 1 - Sm( .6 , 1.4 , t ) ) ); break;
        }
        if ( t > 1.8 ) going = null;
    }

    // everything that belongs to the ground fades out in the air
    void Calm( double k )
    {
        tip[0] = oy.To( 0 ); tip[1] = opp.To( 0 ); tip[2] = oz.To( 0 );
        tall *= 1 - Ease( k ); noseUp *= 1 - Ease( k ); toe *= 1 - Ease( k );
        thrust = th2.To( 0 ); spread[0] = spread[1] = 0;
        hops = 0; run = 0; flip = 0; ov = 0; rolling = null; stuck = 0; dizzy = 0; runUp = 0; tuckIn *= 1 - Ease( 5 );
    }

    // ── coming in: how low , how fast , how far back it leans
    class Falling { public double t , spin , y0; public Landing k; public bool b; }
    Falling falling;

    static double Above( Landing k )
    {
        switch ( k ) { case Landing.FloatsDown: return 3.2; case Landing.SpinsLikeASeed: return 4.2; case Landing.HangsOnTheWind: return 1.9; case Landing.DropsFolded: return 2.2; case Landing.DivesAndBrakes: return 6.4; case Landing.Tumbles: return 5.0; case Landing.OnItsPoint: return 4.4; case Landing.OpensLikeALily: return 2.7; case Landing.LikeACrystal: return 2.9; case Landing.AsStandingStones: return 2.6; }
        return 0;
    }

    void Come( Urge W )
    {
        if ( !Dives ) Join( W ); else if ( out1 == null ) { W.alt = Min( W.alt , lift - .5 ); W.vy = Min( 0 , W.vy ) - .8; W.land = 0; }      // down into it , and nowhere else
        if ( flyFor > 0 && ask == Ask.None ) W.alt = Max( W.alt , lift + 1.9 );
        AskOfTheAir( W );
        double l = W.land , D = W.D; Landing k = q.landing; Touch t = q.touch;
        if ( ask == Ask.Round ) { W.alt = Max( W.alt , lift + Max( 3.7 , Above( k ) + .4 ) ); W.bank = Min( W.bank , 40 ); }
        if ( k == Landing.Plainly || !( l > .02 ) ) return;
        double L = lift , far = L + 3.1 , fast = t.comesInFast;
        Func<double , double , double> near = ( a , b ) => l * Sm( a * t.brakesEarly , b * t.brakesEarly , D );
        Action<double , double , double> ramp = ( slope , flat , end ) => {
            slope *= t.comesDownSteep; end *= Mix( .35 , 1 , t.landsHeavy );
            double y = L + Max( 0 , D - flat ) * slope; bool on = y < far && D > flat;
            W.alt = Mix( W.alt , Min( far , y ) , l ); W.vt = Glide( Min( far , y ) , on ? slope : 0 , end , D , flat ); W.work = true;
        };
        switch ( k ) {
            case Landing.SkisOnWater: ramp( .27 , 4 * fast , -.7 ); W.firm = 1.2; W.sp = Mix( W.sp , Cl( 4.7 + Max( 0 , D - 4 ) * .35 , 4.4 , T.speed * .9 ) * fast , l ); W.br = .08 + .40 * near( 7.4 , 4 ); W.nose = 13 * near( 7 , 4 ); break;
            case Landing.Struts:      ramp( .40 , 1.3 , -.7 ); W.firm = 1.5; W.sp = Mix( W.sp , Min( W.sp / fast , 1.6 + D * .56 ) * fast , l ); W.br = 1.15 * near( 8.5 , 2.6 ); W.nose = 10 * near( 5 , 1.5 ); break;
            case Landing.Skids:       ramp( .30 , 3 , -.9 ); W.firm = 1.2; W.sp = Mix( W.sp , Cl( 3.8 + Max( 0 , D - 3 ) * .40 , 3.6 , T.speed * .9 ) * fast , l ); W.br = .10 + .45 * near( 6.5 , 3 ); W.nose = 14 * near( 6 , 3 ); break;
            case Landing.Bounces:
            case Landing.Rolls:       ramp( .52 , 2.6 , k == Landing.Rolls ? -1.4 : -2.6 ); W.firm = 1.1; W.sp = Mix( W.sp , Min( W.sp / fast , 3.6 + D * .44 ) * fast , l ); W.br = .40 * near( 7 , 3 ); W.nose = -4 * near( 5 , 2 ); break;
            case Landing.Hops:        ramp( .46 , 2.4 , -1.9 ); W.firm = 1.2; W.sp = Mix( W.sp , Min( W.sp / fast , 3.0 + D * .46 ) * fast , l ); W.br = .85 * near( 8 , 3.2 ); W.nose = 5 * near( 5 , 2 ); break;
            default: {
                double y = L + Above( k ) , hi = Max( 1.2 , Above( k ) * .45 ) , dash = k == Landing.DivesAndBrakes ? 1.6 : 0;
                W.alt = Mix( W.alt , y , l ); W.vt = Cl( ( y - p.y ) * 1.2 , -1.5 , 2.2 ); W.firm = 1.3; W.work = true;
                W.sp = Mix( W.sp , Min( W.sp / fast , 1.2 + D * .55 + dash ) * fast , l ); W.br = ( dash > 0 ? .35 : 1 ) * near( 7 , 2 ); W.nose = ( dash > 0 || k == Landing.OnItsPoint ? 0 : 12 ) * near( 3 , .8 );
                if ( l > .55 && D < 2.3 + dash && s0 < 5.2 + dash && p.y < y + 1.6 && p.y > L + hi ) falling = new Falling { k = k , spin = r >= 0 ? 1 : -1 , y0 = p.y };
                break; }
        }
    }

    // down a slope , and rounding out of it at the bottom
    double Glide( double alt , double slope , double end , double D , double flat )
    {
        double h = p.y - lift , v = Cl( -s0 * slope * .95 + ( alt - p.y ) * 1.5 , -3.4 , 1.9 );
        if ( D > flat + 3.5 && h < 1 ) v = Max( v , ( 1 - h ) * 2 );
        return v < end ? Mix( end , v , Sm( .12 , 1.2 , h ) ) : v;
    }

    // ── let go over the place. Its wings are up , the air holds what it can , and the rest is its weight.
    // Each kind only says how far open it is , how much the air may hold , which way its nose hangs and whether it turns. The fall comes out of that
    void Sink()
    {
        Falling z = falling; const double h = H; CrystalMind m = mind; Landing k = z.k;
        z.t += h; m.air += h; m.down = 0;
        double t = z.t , hh = p.y - lift;
        if ( m.x[1] > .75 && hh > .8 && k != Landing.OnItsPoint ) { falling = null; posing = false; flip = 0; m.set = 0; m.spot = null; Fly_(); return; }
        // open: how open. vt , kd: how fast it can fall like this , and how soon it gets there ( 0 is just falling ). nose. sp: turning , a second. rk: rocking
        double open = 1 , vt = -1.6 , kd = 3.1 , g = 0 , nose = 16 , sp = 0 , rk = 0 , lag = 1.5 , lifted = 1.5 , nq = 34;
        switch ( k ) {
            case Landing.OpensLikeALily: rk = Sin( t * 2.7 ) * Exp( -t * .35 ); vt = -1.45 - .35 * Abs( rk ); nose = 26 * Sm( 0 , 1.2 , t ); sp = z.spin * 52 * Exp( -t * .55 ); posing = true; like = Landing.OpensLikeALily; break;
            case Landing.FloatsDown: rk = 1.25 * Sin( t * 2.35 ) * ( 1 - .6 * Sm( 1.4 , .2 , hh ) ); vt = -1.55 - .5 * Abs( Sin( t * 2.35 ) ); nose = 12 + 7 * Cos( t * 4.7 ); sp = z.spin * 26 * Cos( t * 1.3 ); lifted = 1.7; if ( hh < .6 ) { vt = -.8; nose = 30; } break;
            case Landing.LikeACrystal: open = 1 - Sm( .16 , .52 , t ); kd = 0; g = 15 * ( 1 - .72 * open ); nose = -4 + 16 * open; lag = 3.2; break;
            case Landing.DropsFolded: open = 1 - Sm( .10 , .36 , t ); if ( hh < .42 && vy < -2 ) open = .7; kd = open > .5 ? 2.2 : 0; vt = -1; g = 15 * ( 1 - .6 * open ); nose = Mix( -6 , 26 , open ); lag = 2.4; break;
            case Landing.DivesAndBrakes: z.b = z.b || hh < Min( 2.6 , 1.0 + .035 * vy * vy ) && vy < -2.5; open = z.b ? 1 : .05; if ( z.b ) { kd = 11; vt = -1.15 - 1.7 * hh; nose = 52; nq = 80; lifted = 2.6; } else { g = 15; kd = 0; nose = -58; nq = 60; lag = .4; } break;
            case Landing.OnItsPoint: open = 1 - Sm( .04 , .30 , t ); kd = 0; g = 14; nose = -86; nq = 90; lag = 3.4; break;
            case Landing.SpinsLikeASeed: vt = -2.05; sp = z.spin * Mix( 120 , 560 , Sm( 0 , .8 , t ) ) * ( hh < .5 ? .5 : 1 ); nose = 9; lifted = 2.3; rk = .25 * Sin( t * 5 ); break;
            case Landing.Tumbles: { double a = Sm( 0 , .95 , t ); z.b = a > .8 || hh < .9; flip = a < 1 ? -720 * a : 0; open = z.b ? 1 : .04; if ( z.b ) { kd = 8; vt = -1.1 - 1.1 * hh; nose = 40 * Sm( .8 , 1 , a ); nq = 70; lifted = 2.4; } else { kd = 1.2; vt = -5; g = 2; nose = 0; } break; }
            case Landing.HangsOnTheWind: if ( t < 1.5 + .9 * luck ) { double y = z.y0 + .13 * Sin( t * 3.1 ) + .07 * Sin( t * 5.3 ); kd = 6; vt = Cl( ( y - p.y ) * 3.2 , -1 , 1.2 ); rk = .55 * Sin( t * 2.3 + z.y0 ); nose = 18 + 4 * Sin( t * 2.9 ); lifted = 1.3 + .5 * Sin( t * 8.7 ); } else { vt = -1.0; nose = 28; rk = .2 * Sin( t * 2 ); } break;
            case Landing.AsStandingStones: like = Landing.AsStandingStones; if ( hh < 2.2 ) posing = true; vt = -1.35; nose = 20; rk = .2 * Sin( t * 2 ); break;
        }
        for ( int i = 0; i < 2; i++ ) { fl[i].To( Cl( 1 - open + .03 * i ) ); ex[i].To( 1 ); am[i] = 0; }
        flap *= 1 - Ease( 7 ); amp = flap; br += ( ( open > .5 ? ( k == Landing.OpensLikeALily ? .55 : .8 * open ) : 0 ) - br ) * Ease( 6 ); stall *= 1 - Ease( 6 ); u *= 1 - Ease( 6 ); CL += ( 1 - CL ) * Ease( 5 ); dive = 0;
        double beat = Floor( ph ) + .2; ph += ( beat + ( ph - Floor( ph ) > .7 ? 1 : 0 ) - ph ) * Ease( 4 );
        vy += ( ( kd != 0 ? ( vt * Mix( .55 , 1 , q.touch.landsHeavy ) - vy ) * kd : -( open > .5 ? vy * 2.2 : 0 ) ) - g ) * h;
        s0 += ( 0 - s0 ) * Ease( lag ); sl += ( rk * 1.25 - sl ) * Ease( 3 ); r += ( sp - r ) * Ease( k == Landing.SpinsLikeASeed ? 5 : 2.2 ); head += r * h;
        pp += ( ( -rk * 13 - phi ) * 30 - pp * 5.2 ) * h; phi += pp * h; qq += ( ( nose - th ) * nq - qq * ( nq > 50 ? 13 : 8 ) ) * h; th += qq * h; if ( th > 70 ) { th = 70; qq = Min( 0 , qq ); }
        tw.To( 0 ); ty.To( Cl( r * .10 , -24 , 24 ) ); te.To( k == Landing.OnItsPoint ? 0 : open > .5 ? 8 : -6 ); tf.To( k == Landing.OnItsPoint ? .02 : .2 + .7 * open ); op.To( .2 ); al.To( .35 ); cr.To( 0 ); sq.To( open > .5 ? 0 : .10 );
        foreach ( Spring l in ld ) l.To( open > .5 ? lifted * open + .5 * rk : 0 );
        tip[0] = oy.To( 0 ); tip[1] = opp.To( 0 ); tip[2] = oz.To( 0 ); thrust = th2.To( 0 );
        v = Add( Fwd( head ) * s0 , Right() , sl ) + V3.up * vy; p = Add( p , v , h );
        if ( p.y <= lift + .02 ) { falling = null; flip = 0; Touch(); }
    }
}
}
