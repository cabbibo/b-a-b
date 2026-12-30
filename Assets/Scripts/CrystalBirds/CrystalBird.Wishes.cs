using System;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// The small ones , and those that come out of the water: flutter , hover , circle a light , jink , cut long curves , leap , roll like a manta.
// None of these has a list of moves. Each has something it is after , how much it still cares , and how hard it is trying right now ,
// all three always on the way from one to the next , and what you see is what a body with weight makes of that.
public partial class CrystalBird
{
    class Wish_
    {
        public double[] o = new double[3];          // wishes that never settle
        public bool   hasQ , hasAt , hasM , out_ , peek;
        public V3     q , at , m , c;               // what it has taken a fancy to , where it hangs , what it hunts , the light it goes round
        public V3?    v;                            // how it is moving , by its own account
        public double af , asw;                     // how hard it is being pushed: ahead , aside
        public double I , u , z , kick , side , ahead , sw , life = 1 , hit , mh , tire , wait , f , lo , wind , last , w , pow = 1 , lift , turn , im , ims , off , big = 1 , keeps;
        public int    hops;
        public bool   hasI , hasSw;
    }
    Wish_ Y { get { return mz.y ?? ( mz.y = new Wish_() ); } }

    // these four carry themselves from place to place , also on the way down
    static bool Free( Fly k ) { return k == Fly.FluttersAllNerves || k == Fly.HoversAndDarts || k == Fly.CirclesALight || k == Fly.JinksLikeABat; }

    double Longing( int i , double tau ) { double[] o = Y.o; o[i] += -o[i] * H / tau + Sqrt( 2 * H / tau ) * ( rnd.Next() + rnd.Next() + rnd.Next() - 1.5 ) * 2; return o[i]; }

    // something it has taken a fancy to: food , whatever is new , another of its kind , or only a place in the air
    V3 Fancy( double far , double high )
    {
        double[] x = mind.x; V3 h = S.home , c; Crumbs fd = mind.Food( S );
        double[] w = { .55 + .5 * x[6] , fd != null ? .05 + 1.4 * x[0] * x[0] : 0 , S.bright != null ? 1.1 * x[2] * x[2] : 0 , mind.mate != null ? .20 + .7 * x[4] + .5 * x[5] : 0 };
        double d = rnd.Next() * ( w[0] + w[1] + w[2] + w[3] ); int k = 0; while ( k < 3 && ( d -= w[k] ) > 0 ) k++;
        double y = rnd.Next();
        if ( k == 0 || w[k] == 0 ) {
            double t = Sm( 5 , 15 , ( h - p ).Flat ) * .75; c = Add( p , Fwd( rnd.Next() * 360 ) , far * ( .45 + .9 * rnd.Next() ) );
            c = new V3( Mix( c.x , h.x , t ) , 0 , Mix( c.z , h.z , t ) ); k = 0;
        }
        else { V3 at = k == 1 ? fd.p : k == 2 ? S.bright.p : mind.mate.p; c = Add( at , Fwd( rnd.Next() * 360 ) , .5 + .8 * rnd.Next() ); }
        return new V3( c.x , lift + high * ( k == 1 ? .45 + .4 * y : .35 + 1.0 * y ) , c.z );
    }

    // nobody flies through anybody. Which way to be pushed , and how much
    V3 Room( double k )
    {
        V3 o1 = V3.zero; double far = k * 1.75 * q.halfWide;
        foreach ( CrystalBird c in S.birds ) {
            if ( c == this ) continue;
            V3 d = p - c.p; double l = Sqrt( d.x * d.x + d.y * 1.3 * d.y * 1.3 + d.z * d.z ); if ( l == 0 ) l = .01;
            if ( l < far ) o1 = Add( o1 , new V3( d.x / l , down ? 0 : d.y / l * .8 , d.z / l ) , Math.Pow( 1 - l / far , 1.5 ) * 1.5 );
        }
        return o1;
    }

    // carries it the way it means to go , as fast as its weight lets it. V: how it would like to move , this moment
    V3 Carry( V3 V , double quick , double a , double nose , double? face = null )
    {
        Wish_ Z = Y; double pull = Cl( want.land * 1.3 );
        // on the way down it still flies like itself , only that the place pulls
        if ( pull > 0 && mind.spot != null ) {
            V3 t = mind.spot.p - p; double d1 = t.Flat; if ( d1 == 0 ) d1 = 1; double s = Min( T.speed * .62 , d1 * 1.5 ) * pull;
            V = new V3( V.x * ( 1 - .55 * pull ) + t.x / d1 * s , Mix( V.y , V.y * .5 + ( lift + .5 + .42 * d1 - p.y ) * 1.1 , pull ) , V.z * ( 1 - .55 * pull ) + t.z / d1 * s );
        }
        V = Add( V , Room( 1.05 ) , T.speed );
        V3 u = Z.v ?? v; if ( a < .35 ) u = Mix( u , v , Ease( 9 ) );
        V3 was = u; u = Mix( u , V , Ease( quick * Math.Pow( T.quick , .35 ) ) );
        double L = lift; V3 f = Fwd( head ) , rt = Right() , acc = ( u - was ) * ( 1 / H );
        if ( p.y < L + .5 && u.y < .2 ) u.y += ( .5 - u.y ) * Ease( 8 );
        p = Add( p , u - v , H * a ); v = Mix( v , u , a ); if ( p.y < L + .04 ) p.y = L + .04;
        s0 = Mix( s0 , Max( .5 , Dot( u , f ) ) , a ); sl = Mix( sl , Dot( u , rt ) , a ); vy = Mix( vy , u.y , a );
        double d = Wrap( ( face ?? ( u.Flat > .6 ? YawTo( u ) : head ) ) - head );
        r += ( Cl( d * 7 , -560 , 560 ) - r ) * Ease( 9 ) * a; head += r * H * .55 * a;
        // it leans into it before it goes , and lies back when it stops
        Z.af += ( Dot( acc , f ) - Z.af ) * Ease( 11 ); Z.asw += ( Dot( acc , rt ) - Z.asw ) * Ease( 11 );
        phi += ( Cl( Z.asw * 3.0 + r * .05 , -62 , 62 ) - phi ) * Ease( 10 ) * a; pp *= 1 - Ease( 8 ) * a;
        qq += ( ( Cl( -Z.af * nose + Cl( u.y * 4 , -24 , 24 ) , -48 , 52 ) - th ) * 70 - qq * 10 ) * H * a;
        Z.v = u; return u;
    }

    // ── before the body moves
    void AskSmall( Urge W , Turn_ Z , double a , double G , double far , double back )
    {
        double L = lift , V = T.speed; double[] x = mind.x;
        switch ( flies ) {
            case Fly.FluttersAllNerves: W.sp = Mix( W.sp , V * .6 , a ); W.bank = Mix( W.bank , 50 , a ); W.alt = Mix( W.alt , L + 1.9 , a ); break;
            case Fly.HoversAndDarts:    W.sp = Mix( W.sp , .3 , a ); W.bank = Mix( W.bank , 30 , a ); W.alt = Mix( W.alt , Z.y != null && Z.y.hasQ ? Z.y.q.y : L + 1.8 , a ); W.firm = Mix( W.firm , 2 , a ); break;
            case Fly.CirclesALight:     W.sp = Mix( W.sp , V * .7 , a ); W.bank = Mix( W.bank , 50 , a ); W.alt = Mix( W.alt , L + 2.2 , a ); break;
            case Fly.JinksLikeABat:     W.sp = Mix( W.sp , V , a ); W.bank = Mix( W.bank , 70 , a ); W.alt = Mix( W.alt , L + 3.0 , a ); break;
            case Fly.CutsLongCurves: {  // one long line: down along the ground , round , up , over , and every part of it already on its way into the next
                Wish_ y = Y; double o1 = Longing( 0 , 2.6 ) , q1 = Longing( 1 , 5 ) , sp = s0 / V;
                Z.ph += TAU / 3.4 * often * ( .55 + .55 * sp ) * ( 1 + .22 * o1 ) * H;
                if ( Z.ph > TAU ) { Z.ph -= TAU; Z.n++; double e = Wrap( back - head ); Z.s = far > 9 && Abs( e ) > 35 ? Sign( e ) : rnd.Next() < .62 ? -Z.s : Z.s; y.big = .6 + .7 * rnd.Next(); }
                if ( !y.hasSw ) { y.hasSw = true; y.sw = Z.s; }
                y.sw += ( Z.s - y.sw ) * Ease( 1.6 ); y.lo = Sm( .30 , .72 , .5 + .5 * Cos( Z.ph ) ); double hi = 1 - y.lo;
                TurnTo( W , head + y.sw * ( hi * ( 96 + 22 * q1 ) + y.lo * 10 ) + 22 * o1 * y.lo + ( far > 16 ? .5 * Wrap( back - head ) * y.lo : 0 ) , a );
                W.bank = Mix( W.bank , 30 + 48 * hi , a ); W.sp = Mix( W.sp , V * ( 1.0 + .30 * y.lo - .06 * hi ) , a ); W.alt = Mix( W.alt , L + Mix( 3.0 + 1.9 * y.big * G , .75 + .35 * Max( 0 , q1 ) , y.lo ) , a ); break; }
            case Fly.LeapsAndGlides: {
                Wish_ y = Y;
                if ( Z.st == 0 ) {      // just under the top of it , winding itself up. Sometimes it thinks better of it
                    double o1 = Longing( 0 , 1.4 ); y.wind = Cl( y.wind + H * ( .42 * often + .30 * x[5] - .10 + .22 * o1 ) ); double g1 = Sm( .35 , 1 , y.wind );
                    W.alt = Mix( W.alt , L + .17 - .13 * g1 * ( 1 - Sm( .86 , 1 , y.wind ) ) , a ); W.sp = Mix( W.sp , V * Mix( .42 , 1.12 , g1 ) , a ); W.bank = Mix( W.bank , 32 , a );
                    TurnTo( W , head + 30 * o1 * ( 1 - g1 ) + ( far > 15 ? .8 * Wrap( back - head ) : 0 ) , a ); W.bank = Mix( W.bank , 48 , a * Sm( 14 , 40 , far ) );
                    if ( y.wind >= 1 && a > .7 ) { Z.st = 1; Z.t = 0; Z.n++; y.pow = Cl( .62 + .5 * rnd.Next() + .22 * o1 , .5 , 1.25 ); }
                }
                else { double e = Cl( Wrap( back - head ) , -75 , 75 ) * Sm( 14 , 40 , far ); W.psi = head + 14 * y.o[0] + e; W.bank = Min( W.bank , 26 + 18 * Sm( 14 , 40 , far ) ); W.sp = Mix( W.sp , V * 1.12 , a ); W.alt = Mix( W.alt , L + 1.2 , a ); }
                W.firm = Mix( W.firm , 1.6 , a ); break; }
            case Fly.RollsLikeAManta: {
                Wish_ y = Y; double o1 = Longing( 0 , 4 ) , q1 = Longing( 1 , 7 );
                if ( Z.st == 0 ) {      // it rises and sinks as it goes along , each swell a little more than the last , until one of them carries it out
                    y.wind = Cl( y.wind + H / Mix( 10.5 , 5 , Cl( .5 * x[5] + .5 * often - .2 ) ) * ( 1 + .6 * o1 ) ); Z.ph += TAU / Mix( 4.4 , 2.7 , y.wind ) * H; double e = Sin( Z.ph ) * Mix( .16 , .62 , y.wind );
                    W.alt = Mix( W.alt , L + .16 + e , a ); W.sp = Mix( W.sp , V * Mix( .80 , 1.32 , y.wind ) , a ); W.bank = Mix( W.bank , 26 , a );
                    TurnTo( W , head + 46 * q1 * ( 1 - .6 * y.wind ) + ( far > 13 ? .7 * Wrap( back - head ) : 0 ) , a );
                    if ( y.wind >= 1 && a > .8 && Cos( Z.ph ) > .55 && Sin( Z.ph ) < -.1 ) { Z.st = 1; Z.t = 0; Z.n++; y.pow = Cl( .7 + .45 * rnd.Next() + .15 * o1 , .6 , 1.25 ); y.turn = rnd.Next() * ( .6 + .9 * x[5] ); if ( rnd.Next() < .5 ) Z.s *= -1; }
                }
                else { W.psi = head; W.bank = 8; W.sp = Mix( W.sp , V * 1.1 , a ); } break; }
        }
    }

    // ── after it
    void DoSmall( Turn_ Z , double a , double G , double vy0 )
    {
        const double h = H; Wish_ y9 = Y; double L = lift , y = p.y - L , V0 = T.speed; double[] x = mind.x; Flight A = q.flight;
        switch ( flies ) {
            case Fly.FluttersAllNerves: {   // it jumps with every beat , sinks between them , and where it is going is only where it was looking
                double o1 = Longing( 0 , 1.1 ) , q1 = Longing( 1 , 3.2 ) , en = Longing( 2 , 1.7 );
                y9.I -= h / ( 1.1 + 1.5 * T.dwell ); if ( !y9.hasQ || y9.I <= 0 ) { y9.q = Fancy( 3.2 , 2.1 ); y9.hasQ = true; y9.I = .6 + .7 * rnd.Next(); }
                // now and then it lets go: wings up , nearly shut , and it falls a little way before it minds
                y9.z += ( Sm( .35 , 1.35 , -en - .5 * x[1] + ( y > 1.2 ? .1 : -1.4 ) ) - y9.z ) * Ease( 6 );
                V3 d = y9.q - p , rt = Right(); double l = d.Flat; if ( l == 0 ) l = .01; double E = Cl( .72 + .34 * en + .4 * x[6] + .6 * x[1] , .3 , 1.5 ); if ( l < .9 ) y9.I -= h * .9;
                V3 V = new V3( d.x / l , 0 , d.z / l ) * ( V0 * ( .34 + .42 * E ) * Cl( l / 1.1 , .15 , 1 ) );
                V = Add( V , rt , V0 * ( .70 * o1 + .25 * Sin( clock * 2.9 + luck * 17 ) * E ) ) * ( 1 - .45 * y9.z );
                if ( Floor( ph ) != Floor( Z.hasWas ? Z.was : ph ) && y9.z < .6 ) {
                    double k = E * ( .55 + .9 * rnd.Next() ) * Sqrt( T.nerves ); y9.kick += ( 1.5 + 1.1 * Z.g ) * k * Cl( .75 + d.y * .55 , .15 , 1.6 );
                    y9.side += ( rnd.Next() - .5 ) * V0 * 1.5 * k; y9.ahead = ( rnd.Next() - .5 ) * V0 * .7 * k;
                }
                y9.kick *= 1 - Ease( 6.5 ); y9.side *= 1 - Ease( 4.5 ); V = Add( Add( V , rt , y9.side ) , Fwd( head ) , y9.ahead );
                V.y = y9.kick * 3.1 - 1.35 + Cl( d.y , -1 , 1 ) * .75 - 1.3 * y9.z + 1.1 * en + .8 * q1; y9.ahead *= 1 - Ease( 5 );
                Carry( V , Mix( 8.5 , 3.4 , y9.z ) , a , 1.5 ); bout = y9.z < .5; flap = Mix( flap , Mix( .62 + .42 * E , .05 , y9.z ) , Ease( 10 ) * a );
                for ( int i = 0; i < 2; i++ ) am[i] *= 1 + ( .24 * Sin( clock * 7.1 + i * 2.4 + luck * 8 ) + .16 * ( i == 1 ? -1 : 1 ) * Cl( y9.side * .5 , -1 , 1 ) ) * a;
                Shut( .72 * y9.z , .20 * a * y9.z ); break; }
            case Fly.HoversAndDarts: {      // it makes up its mind , leans back , goes , overshoots , and hangs there looking at the next thing already
                double o1 = Longing( 0 , .9 ) , q1 = Longing( 1 , 2.4 );
                if ( !y9.hasQ ) { y9.q = Fancy( 3.0 , 2.0 ); y9.hasQ = true; y9.at = p; y9.u = 0; y9.I = 1; }
                V3 d = y9.q - p; double l = d.Length; if ( l == 0 ) l = .01; V3 n = d * ( 1 / l ); double near = Sm( 1.5 , .35 , l );
                // how sure it is. It climbs , slips back , and sometimes never gets there
                y9.u = Cl( y9.u + h * ( ( .72 + .5 * x[6] + .6 * x[1] ) * A.flyOften * ( 1 - near ) + .95 * o1 * T.nerves * .6 - 2.2 * near * y9.u ) , 0 , 1.15 );
                double go = Sm( .52 , .92 , y9.u ) , lean = Sm( .24 , .46 , y9.u ) * Sm( .66 , .50 , y9.u );
                y9.I -= h * ( near > .4 ? .55 / T.dwell : .06 ); if ( y9.I < 0 ) { y9.q = Fancy( 3.0 * ( .6 + .6 * rnd.Next() ) , 2.0 ); y9.I = .7 + .6 * rnd.Next(); y9.u *= .3; }
                y9.at = Mix( y9.at , p , Ease( Mix( .35 , 9 , go ) ) ); double c = clock , l9 = luck * 9 , R1 = .10 + .10 * Z.g;
                V3 hang = Add( ( y9.at + new V3( R1 * Sin( c * 1.7 + l9 ) + R1 * .6 * Sin( c * 3.9 + l9 * 2 ) , R1 * 1.2 * Sin( c * 2.3 + l9 * 3 ) + .05 * q1 , R1 * Cos( c * 1.3 + l9 ) ) - p ) * 4.2 , n , -1.5 * lean * Z.g );
                V3 V = Add( hang * ( 1 - go ) , n * ( Min( l * 3.4 , V0 * 1.25 ) * ( 1 + .12 * q1 ) ) , go );
                // it swings round behind itself a little on the way
                V = Add( V , Cross( V3.up , n ) , go * Sm( .5 , 2.2 , l ) * V0 * .34 * q1 ); V3 u = Carry( V , Mix( 6.5 , 8.5 , go ) , a , 2.4 , YawTo( d ) + 26 * q1 * ( 1 - go ) );
                bout = true; flap = Max( flap , ( .88 + .16 * Cl( ( V - u ).Length * .25 ) ) * a ); br = Mix( br , .55 * ( 1 - go ) , Ease( 6 ) * a ); tf.Pin( .25 + .7 * Sm( 4 , -9 , y9.af ) * ( 1 - .5 * go ) , .10 * a );
                for ( int i = 0; i < 2; i++ ) am[i] *= 1 + ( i == 1 ? -1 : 1 ) * Cl( y9.asw * .02 , -.25 , .25 ) * a; break; }
            case Fly.CirclesALight: {       // something shines there that nobody else can see. The more it cares the tighter it goes , until it bumps into it and has to begin again
                double o1 = Longing( 0 , 1.5 ) , q1 = Longing( 1 , 4 );
                if ( !y9.hasQ ) { y9.q = Fancy( 2.6 , 1.9 ); y9.hasQ = true; y9.c = y9.q; y9.I = .25; y9.sw = Z.s; }
                y9.I = Cl( y9.I + h * ( .16 + .10 * x[2] + .16 * o1 ) ); y9.life -= h / ( 7 + 5 * T.dwell * .5 );
                if ( y9.life < 0 || ( y9.c - p ).Flat > 9 ) { y9.q = Fancy( 4.2 , 1.9 ); y9.life = .7 + .6 * rnd.Next(); y9.I *= .3; }
                y9.c = Mix( y9.c , y9.q + new V3( .22 * Sin( clock * .9 ) , .12 * Sin( clock * 1.4 ) , .22 * Cos( clock * .7 ) ) , Ease( 1.1 ) );
                V3 d = y9.c - p; double l = d.Flat; if ( l == 0 ) l = .01; V3 n = new V3( d.x / l , 0 , d.z / l ); if ( rnd.Next() < h * .13 ) Z.s *= -1; y9.sw += ( Z.s - y9.sw ) * Ease( 1.8 );
                double R1 = Mix( 2.7 + .5 * q1 , .42 , Sm( .1 , .95 , y9.I ) ) , v1 = V0 * ( .62 + .25 * y9.I + .12 * q1 ); V3 t = new V3( n.z * y9.sw , 0 , -n.x * y9.sw );
                V3 V = Add( t * v1 , n , Cl( ( l - R1 ) * 2.1 , -2.6 , 2.6 ) + .18 * v1 * ( 1 - Abs( y9.sw ) ) );
                if ( l < .62 && y9.I > .7 && !( y9.hit > 0 ) ) { y9.hit = .5; y9.I = .12 + .25 * rnd.Next(); shk += .8 * T.nerves; y9.v = Add( y9.v ?? v , Add( n * -3.2 , V3.up , 1.7 ) , 1 ); }
                y9.hit = Max( 0 , y9.hit - h );
                V.y = ( d.y + ( .25 + .45 * ( 1 - y9.I ) ) * Sin( clock * ( 2.1 + 1.6 * y9.I ) + luck * 7 ) + .25 * o1 ) * 2.4 + .8 * Sin( TAU * ph ) * .5; V = Add( V , Right() , .9 * Sin( clock * 7.3 + luck * 20 ) * T.nerves * .5 );
                Carry( V , Mix( 5.5 , 2.2 , Sm( 0 , .5 , y9.hit ) ) , a , 1.4 ); bout = true; flap = Max( flap , ( .74 + .24 * y9.I + .1 * o1 ) * a ); if ( y9.hit > 0 ) Shut( .35 * y9.hit * 2 , .12 * a ); break; }
            case Fly.JinksLikeABat: {       // it is after something small that you can't see , and that doesn't want to be caught. Every turn it makes is one the other made first
                double o1 = Longing( 0 , .55 ) , q1 = Longing( 1 , 1.8 );
                if ( !y9.hasM ) { y9.m = Fancy( 5.0 , 3.1 ); y9.hasM = true; y9.m.y = Max( y9.m.y , L + 1.3 ); y9.mh = rnd.Next() * 360; y9.tire = 0; y9.wait = .15 + .9 * rnd.Next() * rnd.Next(); }
                y9.wait -= h; y9.tire += h; double l0 = ( y9.m - p ).Length; if ( l0 == 0 ) l0 = .01; double fear = Sm( 3.2 , .6 , l0 ); int s1 = Sign( q1 == 0 ? 1 : q1 );
                y9.mh += ( 210 * o1 + 330 * fear * s1 * ( .4 + Abs( q1 ) ) ) * h; V3 hm = S.home - p; if ( hm.Flat > 13 ) y9.mh += Wrap( YawTo( hm ) - y9.mh ) * Ease( 1.6 );
                V3 mf = Fwd( y9.mh ); y9.m = Add( y9.m , mf , ( 1.5 + 2.6 * fear ) * h ); y9.m.y = Cl( y9.m.y + ( 1.5 * q1 + 1.9 * o1 * fear ) * h , L + 1.0 , L + 5.2 );
                // it hears where it will be , not where it is
                V3 d = Add( y9.m , mf , Cl( l0 / V0 , 0 , .5 ) * 2.2 ) - p; double l = d.Length; if ( l == 0 ) l = .01; double eager = Sm( .25 , -.35 , y9.wait ) * ( 1 - .5 * Sm( 2.6 , 4.2 , y9.tire ) );
                V3 V = Add( Fwd( head + 30 * q1 ) * ( V0 * .8 * ( 1 - eager ) ) , d * ( 1 / l ) , V0 * Mix( .95 , 1.22 , fear ) * eager ); V.y += ( 1 - eager ) * ( L + 3.2 - p.y ) * .7;
                Carry( V , Mix( 3.4 , 6.5 , fear ) , a , 1.2 );
                // got it , out of the air , with its tail
                if ( l0 < .75 ) { y9.hasM = false; y9.f = 1; mind.food = Max( 0 , mind.food - .05 ); } else if ( y9.tire > 4.6 ) y9.hasM = false;
                y9.f = Max( 0 , y9.f - h / .62 ); double e = Sin( PI * Cl( y9.f ) ); flip = -58 * Z.g * e * a; tf.Pin( .3 + .8 * e , .14 * a ); if ( e > .02 ) Shut( .42 * e , .16 * a );
                bout = true; flap = Max( flap * ( 1 - .4 * e ) , ( .70 + .28 * fear + .12 * q1 ) * a * ( 1 - .45 * e ) );
                for ( int i = 0; i < 2; i++ ) am[i] *= 1 + ( i == 1 ? -1 : 1 ) * Cl( -phi / 90 , -.4 , .4 ) * a; break; }
            case Fly.CutsLongCurves: {      // a quick burst of beats when it has lost its speed , and long nothing in between
                double lo = y9.lo , hi = 1 - lo , o1 = y9.o[0] , slow = Sm( 1.08 , .80 , s0 / V0 );
                y9.f += ( Cl( 1.4 * slow + .5 * Sm( .3 , 1.1 , o1 ) - .25 * hi ) - y9.f ) * Ease( slow > .3 ? 7 : 2.6 ); bout = y9.f > .35; flap = Mix( flap , Max( flap * ( 1 - Ease( 6 ) ) , .92 * y9.f ) , .35 * a );
                Shut( .46 * lo * ( 1 - y9.f ) , .09 * a ); s0 += ( 2.6 * lo * y9.f + 1.2 * lo ) * h * a; head += y9.sw * 24 * hi * h * G; tf.Pin( .15 + .95 * hi * hi , .10 * a );
                for ( int i = 0; i < 2; i++ ) ex[i].Pin( 1 - .16 * lo - .12 * hi * Max( 0 , y9.sw * ( i == 1 ? -1 : 1 ) ) , .10 * a );
                if ( y < 1.1 && vy < 0 ) vy += ( .25 - vy ) * Ease( 6 ) * Sm( 1.1 , .5 , y ) * a; break; }
            case Fly.LeapsAndGlides: {
                V3 at0 = p.OnGround;
                if ( Z.st == 0 ) {          // its tail drives it , quicker and smaller the more it means it
                    double w = y9.wind , g1 = Sm( .35 , 1 , w ); Shut( 1 , .35 * a ); flap *= 1 - Ease( 9 ) * a; bout = false; vy += ( ( want.alt - p.y ) * 6 - vy ) * Ease( 12 ) * a;
                    head += Mix( 26 , 13 , g1 ) * Sin( clock * Mix( 7 , 17 , g1 ) ) * h * a * 5; phi += ( Mix( 9 , 3 , g1 ) * Sin( clock * 3.1 + luck * 9 ) - phi ) * Ease( 4 ) * a;
                    // its nose comes up , and it lets it go again
                    if ( y9.last > .80 && w < .74 && !y9.peek ) { y9.peek = true; if ( S.wet ) S.Ring( at0 , 1.3 , 1.2 ); vy += 1.1; }
                    if ( w < .6 ) y9.peek = false; y9.last = Max( w , y9.last - h * .25 );
                    if ( p.y < L + .3 && ( y9.w -= h ) < 0 && a > .5 ) { y9.w = Mix( .55 , .16 , g1 ); S.Ring( at0 , Mix( .5 , .9 , g1 ) , 1.0 ); }
                }
                else {
                    double P = y9.pow;
                    if ( !y9.out_ ) { y9.out_ = true; y9.last = 0; y9.im = ( 3.1 + 2.3 * P ) * ( .8 + .2 * Z.g ) - vy; y9.ims = Max( 0 , V0 * ( .85 + .3 * P ) - s0 ); y9.lift = 1; if ( S.wet ) S.Splash( at0 , (int)Round( 4 + 5 * P ) , 1.0 + .8 * P ); }
                    bout = false; flap *= 1 - Ease( 9 ) * a;
                    // one wing opens a moment before the other , and what holds it up runs out with its speed
                    for ( int i = 0; i < 2; i++ ) fl[i].Pin( Sm( .16 + .07 * i , 0 , Z.t ) * .9 + ( 1 - y9.lift ) * .12 , .30 );
                    double g = Sm( .18 , .75 , Z.t ); y9.lift = Sm( .42 , .95 , s0 / V0 ); vy = Mix( vy0 - 9.5 * h , Mix( vy0 , Mix( -2.6 , -.55 , y9.lift ) + .5 * Sin( clock * 2.3 + luck * 9 ) * y9.lift , Ease( 3.0 ) ) , g ); s0 -= ( 1.2 + .5 * Abs( phi ) / 30 ) * h;
                    double e9 = Ease( 20 ); if ( y9.im != 0 || y9.ims != 0 ) { vy = vy0 + ( vy - vy0 ) * ( 1 - Cl( y9.im / 2 ) ) + y9.im * e9; s0 += y9.ims * e9; y9.im *= 1 - e9; y9.ims *= 1 - e9; if ( y9.im < .05 && y9.ims < .05 ) y9.im = y9.ims = 0; }
                    phi += ( 17 * y9.o[0] * y9.lift + 7 * Sin( clock * 2.1 + luck * 9 ) - phi ) * Ease( 2.6 ) * a; pp *= 1 - Ease( 3 ); qq += ( ( Cl( vy * 7 , -40 , 40 ) - th ) * 30 - qq * 8 ) * h * a;
                    // the tail reaches the water first. If it has speed left , and wants to , that is enough to go on
                    if ( y < .24 && vy < 0 && Z.t > .4 ) {
                        double more = Cl( Sm( .60 , 1.0 , s0 / V0 ) * ( .55 + .7 * x[5] + .35 * y9.o[0] ) );
                        if ( rnd.Next() < more * .8 * ( out1 != null ? Math.Pow( .55 , y9.hops++ ) : 1 ) && x[3] < .7 ) { Z.t = .14; y9.pow = P * ( .55 + .35 * more ); y9.im = 2.0 + 1.9 * more * P - vy; y9.ims = 2.4 * more; if ( S.wet ) S.Splash( at0 , 3 + (int)Floor( 3 * more ) , .6 + .6 * more ); }
                        else if ( out1 != null ) { GoIn(); return; }
                        else { Z.st = 0; Z.t = 0; y9.out_ = false; y9.wind = 0; if ( S.wet ) S.Splash( at0 , 5 , .8 + .12 * Min( 6 , -vy ) ); }
                    }
                } break; }
            case Fly.RollsLikeAManta: {
                bout = true; V3 at0 = p.OnGround; double w = y9.wind , o1 = y9.o[0] , q1 = y9.o[1];
                if ( Z.st == 0 ) {          // its wings go slower and deeper as it winds up. One tip comes out when it turns
                    y9.out_ = false; flap = Mix( flap , Cl( .55 + .45 * w + .16 * o1 , .3 , 1.1 ) , Ease( 3 ) * a ); for ( int i = 0; i < 2; i++ ) am[i] *= 1 + ( .16 * ( i == 1 ? -1 : 1 ) * q1 + .25 * w ) * a;
                    vy += ( ( want.alt - p.y ) * 3.2 - vy ) * Ease( 4 ) * a; phi += ( Cl( 20 * q1 , -30 , 30 ) - phi ) * Ease( 1.3 ) * a * .6; qq += ( ( Cl( vy * 13 , -24 , 24 ) - th ) * 9 - qq * 5 ) * h * a;
                    if ( ( y9.w -= h ) < 0 && a > .5 && y < .5 ) { y9.w = Mix( 1.25 , .6 , w ); for ( int s = 1; s >= -1; s -= 2 ) if ( phi * s < 14 ) S.Ring( Add( at0 , Right() , s * q.halfWide * .8 ) , .5 + .4 * w , 1.6 ); }
                }
                else {
                    double P = y9.pow; if ( !y9.out_ ) { y9.out_ = true; y9.im = 5.2 + 2.7 * P - vy0; flap = 1.2; if ( S.wet ) S.Splash( at0 , (int)Round( 8 + 7 * P ) , 1.7 + .9 * P ); }
                    vy = vy0 - 8.6 * h * ( 1 - Cl( y9.im ) ); if ( out1 != null ) { s0 = y9.keeps; r *= 1 - Ease( 9 ); phi *= 1 - Ease( 2 ); }
                    if ( y9.im != 0 ) { double e = Ease( 18 ); vy += y9.im * e; y9.im *= 1 - e; if ( y9.im < .03 ) y9.im = 0; }
                    qq += ( ( Cl( vy * 9 , -52 , 46 ) - th ) * 22 - qq * 7 ) * h;
                    // over it goes , as far as it feels like: a lean and back , or all the way round
                    double T0 = 2 * ( 5.2 + 2.7 * P ) / 8.6 , u = Cl( Z.t / T0 ) , full = Sm( .55 , .95 , y9.turn ); over = Z.s * Mix( 62 * y9.turn * Sin( PI * u ) , 360 * Sm( .08 , .94 , u ) , full );
                    Shut( .22 * Sin( PI * u ) * full , .08 ); tf.Pin( .5 + .4 * u , .08 );
                    if ( y < .2 && vy < 0 ) {
                        if ( out1 != null ) { GoIn(); return; }
                        double hit = -vy; Z.st = 0; over = 0; y9.wind = .05 + .35 * rnd.Next() * x[5]; Z.ph = PI; Next( Z , 8.5 , .5 );
                        if ( S.wet ) { S.Splash( at0 , (int)Round( 8 + 1.4 * hit ) , 1.5 + .18 * hit ); S.Ring( p , 2.6 + .28 * hit , 2.2 ); } vy = -.4;
                    }
                } break; }
        }
    }
}
}
