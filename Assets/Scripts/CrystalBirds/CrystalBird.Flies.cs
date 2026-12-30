using System;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Ways of flying: go round without a beat , shut and shoot , hang on the wind. None is a set of poses. Each one leans on the same flight:
// where it would like to point , how high , how fast , when to beat , when to let go. The wings , the weight and the wind do the rest , and landing , fear and the others always come first.
public partial class CrystalBird
{
    // cycle: seconds from one go to the next. room: the least height it wants for it
    struct Air_ { public double cycle , room; public Air_( double c , double r ) { cycle = c; room = r; } }
    static readonly Air_[] AIR = {
        new Air_( 0 , 0 ) , new Air_( 11 , 3.4 ) , new Air_( 0 , 0 ) , new Air_( 0 , 0 ) , new Air_( 0 , 0 ) , new Air_( 2.7 , 0 ) , new Air_( 1.7 , 0 ) , new Air_( 3.3 , 0 ) ,        // plainly , soars , rows , bounds , claps , surges , banks , weaves
        new Air_( 3.0 , 2.8 ) , new Air_( 3.0 , 3.0 ) , new Air_( 4.2 , 0 ) , new Air_( .7 , 0 ) , new Air_( 0 , 0 ) , new Air_( 7.5 , 2.6 ) , new Air_( 0 , 2.6 ) , new Air_( 0 , 3.0 ) ,    // ribbon , pendulum , sways , flits , skims , hangs , pulses , upright
        new Air_( 4.6 , 0 ) , new Air_( 7.5 , 5.6 ) , new Air_( 4.0 , 2.8 ) , new Air_( 4.8 , 3.2 ) , new Air_( 6.2 , 4.6 ) , new Air_( 4.6 , 3.4 ) , new Air_( 6.4 , 2.8 ) ,                  // rears , dives , rolls , cartwheels , tumbles , spins , apart
        new Air_( .34 , 0 ) , new Air_( 1.5 , 1.2 ) , new Air_( 5 , 1.6 ) , new Air_( .62 , 2.2 ) , new Air_( 3.4 , 1.4 ) , new Air_( 2.2 , 0 ) , new Air_( 8.5 , 0 ) };                 // flutters , hovers , circles , jinks , cuts curves , leaps , the manta
    // three goes that build , and then a rest: small , bigger , biggest
    static readonly double[] BUILD = { .72 , .90 , 1.16 };

    class Turn_ { public Fly k; public double t , s , ph , T , g , a , v , r , w , up , far , was; public int n , st , many = 1; public double? psi , fast; public double dy , round; public V3 c; public bool off , go , burst , hasG , hasWas , idle , hasC , spun; public int kick; }
    Turn_  mz;                                      // which go it is on
    double fa;                                      // how much it is at it , 0 when anything else matters more
    double apart1 , apart2;                         // in two halves
    double often;
    class Off { public double x , y; }
    Off aside;                                      // flown to one side of where it was flying anyway

    void TurnTo( Want W , double psi , double k ) { W.psi += Wrap( psi - W.psi ) * Cl( k ); }
    void Shut( double to , double k ) { for ( int i = 0; i < 2; i++ ) fl[i].Pin( to * ( 1 - .03 * i ) , k ); }
    void Kick( double k ) { fl[0].v = k; fl[1].v = k; }
    void Shift( double x , double y )
    {
        if ( aside == null ) aside = new Off();
        V3 rt = Right(); double dx = x - aside.x , dy = y - aside.y; aside.x = x; aside.y = y;
        p = new V3( p.x + rt.x * dx , Max( lift + .05 , p.y + dy ) , p.z + rt.z * dx );
        v = Add( v , rt * ( dx / H ) + V3.up * ( dy / H ) , .8 );
    }
    void Next( Turn_ Z , double cycle , double uneven = .28 ) { Z.t = 0; Z.st = 0; Z.n++; Z.T = cycle / often * ( 1 - uneven / 2 + uneven * rnd.Next() ) * ( Z.n % 3 == 0 ? 1.35 : 1 ); }

    // ── before the body moves: what it asks for
    void AskOfTheAir( Want W )
    {
        Fly k = q.flies; CrystalMind m = mind; double[] x = m.x; Flight A = q.flight; Air_ B = AIR[(int)k];
        double to = k == Fly.Plainly && !( A.beatsFor > 0 ) ? 0 : ( 1 - Cl( W.land * 1.7 ) ) * Sm( .7 , 1.9 , m.air ) * ( 1 - Sm( .42 , .75 , x[1] ) ) * ( going != null || fled != null ? 0 : 1 ) * ( hasAt2 ? 0 : 1 ) * ( ask == Ask.Land || ask == Ask.Round && askT > 2.5 ? 0 : 1 );
        fa += ( to - fa ) * Ease( to > fa ? 1.5 : 5 );
        if ( fa < .01 && to == 0 ) { mz = null; return; }
        if ( mz == null ) mz = new Turn_ { k = k , s = rnd.Next() < .5 ? -1 : 1 };
        Turn_ Z = mz;
        if ( Z.k != k ) { mz = null; aside = null; return; }
        // how much of it , this moment: its mood is in it , and every third go is the big one
        double mood = Cl( .80 + .42 * x[5] + .26 * x[6] - .40 * x[3] , .5 , 1.25 ) , a = fa , g0 = A.flyBig * mood * BUILD[Z.n % 3];
        if ( !Z.hasG ) { Z.g = g0; Z.hasG = true; }
        Z.g += ( g0 - Z.g ) * Ease( 2.5 ); Z.a = a;
        double G = Z.g * a; often = A.flyOften * ( .82 + .45 * x[5] + .25 * x[6] - .25 * x[3] );
        Z.t += H;
        if ( Z.T == 0 ) Z.T = ( B.cycle == 0 ? 3 : B.cycle ) * ( .7 + .3 * rnd.Next() ) / often;
        double L = lift;
        if ( B.room > 0 && k != Fly.ClimbsAndDives ) W.alt = Mix( W.alt , Max( W.alt , L + B.room - .6 ) , a );
        V3 hm = S.home - p; double far = hm.Flat , back = YawTo( hm );
        switch ( k ) {
            case Fly.Soars: // round and round with its wings held , up as the air goes up; then a long slide to somewhere else
                if ( Z.st == 0 ) {
                    TurnTo( W , head + Z.s * ( 52 + 14 * Sin( Z.t * .7 ) ) , a ); W.bank = Mix( W.bank , 27 + 6 * Z.g , a ); W.alt = Mix( W.alt , L + 3.6 + Min( 3.2 , Z.t * .45 ) * Z.g , a );
                    if ( Z.t > Z.T * ( far > 22 ? .12 : .72 ) ) { Z.st = 1; Z.t = 0; Z.psi = far > 11 ? back : head + Z.s * 20; }
                }
                else { if ( far > 20 ) Z.psi = back; TurnTo( W , Z.psi.Value , a * .8 ); W.bank = Mix( W.bank , far > 20 ? 30 : 18 , a ); W.alt = Mix( W.alt , L + 2.8 , a ); if ( Z.t > Z.T * .34 && far < 20 ) { Next( Z , B.cycle ); if ( rnd.Next() < .45 ) Z.s *= -1; } }
                W.sp = Mix( W.sp , T.speed * .92 , a ); break;
            case Fly.Surges: { double c = Z.t / Z.T; W.sp = Mix( W.sp , T.speed * ( c > .22 && c < .58 ? 1.5 : c < .22 ? 1.0 : .82 ) , a ); W.vy += ( c < .22 ? .9 : -.2 ) * a; if ( c >= 1 ) Next( Z , B.cycle ); break; }
            case Fly.BanksHard: {
                TurnTo( W , head + Z.s * 120 , a ); W.bank = Mix( W.bank , Min( 74 , 58 + 9 * Z.g ) , a ); W.sp = Mix( W.sp , T.speed * 1.06 , a ); W.alt = Mix( W.alt , Max( W.alt , L + 2.6 ) , a );
                // it goes over to the other side when it has come far enough round , sooner on the side that leads away
                double outw = Wrap( back - head ) * Z.s; if ( Z.t > Z.T * ( outw > 60 ? 1.5 : outw < -60 ? .75 : 1 ) ) { Next( Z , B.cycle , .5 ); Z.s *= -1; } break; }
            case Fly.Weaves: {
                double q0 = Z.psi ?? head; Z.psi = q0 + Wrap( W.psi - q0 ) * Ease( .55 ); Z.ph += TAU / B.cycle * often * H; double c = Z.ph;
                TurnTo( W , head + 70 * Z.g * Cos( c ) + .7 * Wrap( Z.psi.Value + 66 * Z.g * Sin( c ) - head ) , a ); W.bank = Mix( W.bank , 50 + 9 * Z.g , a ); W.alt = Mix( W.alt , Max( W.alt , L + 2.0 ) , a ); W.alt += .38 * Sin( c * 2 + .6 ) * G; if ( c > TAU ) { Z.ph -= TAU; Z.n++; } break; }
            case Fly.WindsLikeARibbon:
            case Fly.SwingsLikeAPendulum:
            case Fly.Sways:
                Z.ph += TAU / B.cycle * often * ( k == Fly.SwingsLikeAPendulum ? 1 + .10 * Cos( Z.ph * 2 ) : 1 ) * H; if ( Z.ph > TAU ) { Z.ph -= TAU; Z.n++; }
                W.bank = Mix( W.bank , 22 , a * .8 ); if ( k == Fly.SwingsLikeAPendulum ) W.alt = Max( W.alt , Mix( W.alt , L + 3.4 , a ) ); break;
            case Fly.Flits:
                if ( Z.t > Z.T ) {
                    bool wide = Z.n % 4 == 3; Z.s = rnd.Next() < .72 ? -Z.s : Z.s; double e = Wrap( back - head ); if ( far > 13 && Abs( e ) > 50 && rnd.Next() < .8 ) Z.s = Sign( e );
                    Z.psi = head + Z.s * ( wide ? 35 : 66 + 50 * rnd.Next() ); Z.up = ( wide ? .4 : 1 ) * ( rnd.Next() < .5 ? -1 : 1 ) * ( .7 + .5 * rnd.Next() ); Next( Z , wide ? 1.35 : .55 , .4 );
                }
                if ( Z.psi != null ) TurnTo( W , Z.psi.Value , a * .85 ); W.bank = Mix( W.bank , 58 , a ); W.sp = Mix( W.sp , T.speed * ( .86 + .14 * Z.g ) , a ); break;
            case Fly.SkimsLow: // so low that the air under it holds it up. Now and then up over something that isn't there
                Z.up += ( ( Z.t > Z.T && Z.t < Z.T + 1.5 ? 1 : 0 ) - Z.up ) * Ease( 2.4 ); if ( Z.t > Z.T + 2.2 ) Next( Z , 7.5 , .6 );
                W.alt = Mix( W.alt , L + .50 + q.halfWide * .11 + .10 * Sin( Z.t * 1.3 ) + 2.1 * Z.up * Z.g , a ); W.sp = Mix( W.sp , T.speed * ( 1.06 + .06 * Z.g ) , a ); W.bank = Mix( W.bank , Mix( 20 , 40 , Z.up ) , a ); W.firm = Mix( W.firm , 1.7 , a ); break;
            case Fly.HangsOnTheWind: // it flies as fast as the wind comes , and so it stays
                if ( Z.psi == null ) Z.psi = head;
                if ( Z.t > Z.T ) { Z.st ^= 1; Z.t = 0; Z.T = ( Z.st == 1 ? 1.7 : B.cycle / often ) * ( .8 + .4 * rnd.Next() ); if ( Z.st == 1 ) { Z.n++; Z.psi = far > 7 ? back + ( rnd.Next() - .5 ) * 50 : Z.psi + ( rnd.Next() - .5 ) * 110; } }
                TurnTo( W , Z.psi.Value + ( Z.st == 1 ? 0 : 9 * Sin( clock * .9 + luck * 9 ) * Z.g ) , a ); W.bank = Mix( W.bank , Z.st == 1 ? 34 : 13 , a ); W.sp = Mix( W.sp , T.speed * .80 , a ); W.alt = Mix( W.alt , L + 3.0 + .45 * Sin( clock * .62 + luck * 20 ) * Z.g , a ); W.firm = Mix( W.firm , 1.5 , a ); break;
            case Fly.Pulses: W.sp = Mix( W.sp , T.speed * .46 , a ); W.bank = Mix( W.bank , 20 , a ); W.nose += 26 * a; break;
            case Fly.HangsUpright: Z.far = far > 9 ? Wrap( back - head ) / 30 : 0; W.sp = Mix( W.sp , T.speed * .30 , a ); W.bank = Mix( W.bank , 10 , a ); W.nose += ( 58 + 6 * Z.g ) * a; break;
            case Fly.RowsDeep: W.sp = Mix( W.sp , T.speed * .95 , a ); W.bank = Mix( W.bank , 30 , a ); break;
            case Fly.RearsUp:
                if ( Z.st == 0 ) { if ( Z.t > Z.T ) { Z.st = 1; Z.t = 0; } }
                else { double e = Sm( 0 , .18 , Z.t ) * Sm( 1.05 , .72 , Z.t ); W.br = Max( W.br ?? 0 , 0 ); W.nose += 16 * e * G; W.vy += 1.1 * e * G; if ( Z.t > 1.05 ) Next( Z , B.cycle ); } break;
            case Fly.ClimbsAndDives: {
                double y = p.y - L;
                if ( Z.st == 0 ) { W.alt = Mix( W.alt , L + B.room + 1.3 * Z.g , a ); W.vy += .8 * a; W.sp = Mix( W.sp , T.speed * .80 , a ); if ( a > .8 && ( y > B.room - .3 || Z.t > 6 && y > 3.8 ) && Z.t > 1.2 ) { Z.st = 1; Z.t = 0; } }
                else if ( Z.st == 2 ) { W.vy += 2.2 * Sm( 1.4 , .1 , Z.t ) * a; W.sp = Mix( W.sp , T.speed * 1.5 , a ); if ( Z.t > 1.5 ) Next( Z , 3 ); } break; }
            case Fly.RollsOver:
            case Fly.Cartwheels:
            case Fly.ShutsAndSpins:
            case Fly.Tumbles:
            case Fly.ComesApart:
                if ( Z.st == 0 ) {
                    if ( k == Fly.Tumbles ) W.alt = Mix( W.alt , L + B.room + .8 * Z.g , a );
                    double near = Z.T - Z.t; if ( near < .35 ) W.vy += 1.4 * a;
                    if ( near < 0 && a > .8 && p.y > L + B.room - 1.5 && Abs( phi ) < 30 ) { Z.st = 1; Z.t = 0; Z.many = k == Fly.RollsOver && Z.n % 3 == 2 ? 2 : 1; Z.s = Abs( phi ) > 6 ? Sign( phi ) : rnd.Next() < .5 ? -1 : 1; }
                }
                else { W.bank = Min( W.bank , 14 ); W.psi = head; } break;
            case Fly.FluttersAllNerves: // nothing it wants lasts longer than a third of a second
                if ( Z.t > Z.T ) {
                    double e = Wrap( back - head ); Z.psi = head + ( far > 10 && rnd.Next() < .6 ? Cl( e , -90 , 90 ) : ( rnd.Next() - .5 ) * 230 );
                    double r1 = rnd.Next(); Z.up = ( r1 < .42 ? -1 : 1 ) * ( .5 + .9 * rnd.Next() ); Z.idle = rnd.Next() < .22; Z.fast = .45 + .9 * rnd.Next(); Next( Z , .34 , 1.2 );
                }
                TurnTo( W , Z.psi ?? head , a ); W.bank = Mix( W.bank , 62 , a ); W.sp = Mix( W.sp , T.speed * ( Z.fast ?? .8 ) , a ); W.alt = Mix( W.alt , L + 1.7 + 1.1 * Sin( clock * .7 + luck * 9 ) , a ); break;
            case Fly.HoversAndDarts: // it stays exactly there , and then it is somewhere else
                if ( Z.st == 0 ) {
                    W.sp = Mix( W.sp , .05 , a );
                    if ( Z.t > Z.T ) { Z.st = 1; Z.t = 0; if ( far > 7 ) Z.psi = back + ( rnd.Next() - .5 ) * 40; else { double over1 = rnd.Next() < .3 ? 180 : 0; Z.psi = head + over1 + ( rnd.Next() - .5 ) * 200; } Z.dy = ( rnd.Next() - .5 ) * 1.6; }
                }
                else { TurnTo( W , Z.psi.Value , a ); W.sp = Mix( W.sp , T.speed * 1.2 , a ); if ( Z.t > .34 + .22 * Z.g ) Next( Z , 1.5 , .9 ); }
                W.bank = Mix( W.bank , 40 , a ); W.alt = Mix( W.alt , L + 1.7 + Z.dy , a ); W.firm = Mix( W.firm , 2 , a ); break;
            case Fly.CirclesALight: { // something shines there that nobody else can see
                if ( !Z.hasC || Hyp( Z.c.x - p.x , Z.c.z - p.z ) > 9 ) { Z.c = Add( p , Right() , Z.s * 2 ); Z.hasC = true; }
                Z.round = 1.5 + .8 * Sin( clock * .9 + luck * 7 );
                if ( Z.t > Z.T ) { Next( Z , B.cycle ); if ( far > 9 ) Z.c = Add( p , Fwd( back ) , 3.2 ); if ( rnd.Next() < .35 ) Z.s *= -1; }
                V3 dc = Z.c - p; double d = dc.Flat; if ( d == 0 ) d = 1;
                TurnTo( W , YawTo( dc ) - Z.s * Cl( 90 - ( d - Z.round ) * 46 , 8 , 150 ) , a ); W.bank = Mix( W.bank , 58 , a ); W.sp = Mix( W.sp , T.speed * ( .8 + .25 * Sin( clock * 2.3 ) ) , a ); W.alt = Mix( W.alt , L + 2.1 + .7 * Sin( clock * 1.6 + luck * 5 ) , a ); break; }
            case Fly.JinksLikeABat:
                if ( Z.t > Z.T ) {
                    Z.s = rnd.Next() < .7 ? -Z.s : Z.s; double e = Wrap( back - head ); if ( far > 15 && rnd.Next() < .8 ) Z.s = Sign( e );
                    Z.psi = head + Z.s * ( 55 + 85 * rnd.Next() ); Z.up = rnd.Next() < .45 ? -1.5 : 1; Next( Z , Z.n % 5 == 4 ? 1.5 : .62 , .8 );
                }
                TurnTo( W , Z.psi ?? head , a ); W.bank = Mix( W.bank , 76 , a ); W.sp = Mix( W.sp , T.speed * ( Z.n % 5 == 4 ? 1.25 : .92 ) , a ); W.alt = Mix( W.alt , L + 3.0 + .8 * Sin( clock * .8 ) , a ); break;
            case Fly.CutsLongCurves: { // down along the ground as fast as it can , round , up , over
                double c = Z.t / Z.T; bool low = c < .42; TurnTo( W , head + Z.s * ( low ? 16 : 112 ) , a ); W.bank = Mix( W.bank , low ? 30 : 78 , a ); W.sp = Mix( W.sp , T.speed * ( low ? 1.32 : .98 ) , a ); W.alt = Mix( W.alt , low ? L + .7 : L + 4.4 , a );
                double outw = Wrap( back - head ) * Z.s; if ( c > 1 && ( far < 14 || Abs( outw ) < 50 || c > 1.6 ) ) { Next( Z , 3.4 , .5 ); if ( far > 10 ) { int s1 = Sign( Wrap( back - head ) ); Z.s = s1 == 0 ? 1 : s1; } else Z.s = rnd.Next() < .6 ? -Z.s : Z.s; } break; }
            case Fly.LeapsAndGlides:
                if ( Z.st == 0 ) {
                    W.alt = Mix( W.alt , L + .05 , a ); W.sp = Mix( W.sp , T.speed * Mix( .55 , 1.05 , Sm( .4 , 1 , Z.t / Z.T ) ) , a ); W.bank = Mix( W.bank , 30 , a ); if ( far > 16 ) TurnTo( W , back , a );
                    if ( Z.t > Z.T && a > .7 ) { Z.st = 1; Z.t = 0; Z.n++; Z.kick = Z.n % 3 == 0 ? 2 : Z.n % 3 == 2 ? 1 : 0; }
                }
                else { W.psi = head + Z.s * 9 * Sin( Z.t * 1.4 ); W.bank = Min( W.bank , 24 ); W.sp = Mix( W.sp , T.speed * 1.12 , a ); W.alt = Mix( W.alt , L + 1.2 , a ); }
                W.firm = Mix( W.firm , 1.6 , a ); break;
            case Fly.RollsLikeAManta:
                if ( Z.st == 0 ) {
                    W.alt = Mix( W.alt , L + .16 + .10 * Sin( clock * .8 ) , a ); W.sp = Mix( W.sp , T.speed * ( Z.t / Z.T > .82 ? 1.35 : .9 ) , a ); W.bank = Mix( W.bank , 24 , a ); if ( far > 14 ) TurnTo( W , back , a );
                    if ( Z.t > Z.T && a > .8 ) { Z.st = 1; Z.t = 0; Z.n++; Z.spun = Z.n % 3 == 0; }
                }
                else { W.psi = head; W.bank = 8; W.sp = Mix( W.sp , T.speed * 1.1 , a ); } break;
        }
    }

    // holds its height by itself , with this much coming and going on top
    void Level( double k , double add ) { vy += ( Cl( ( want.alt - p.y ) * 1.0 , -1.9 , 1.9 ) + add - vy ) * Ease( k ) * mz.a; }

    // so long beating , so long let go
    bool Rests( double beating , double letting , double close , double drop , double vy0 )
    {
        Turn_ Z = mz; double a = Z.a , y = p.y - lift; Z.r += H;
        bool change = Z.off ? Z.r > letting || ( vy < -3.4 || p.y < lift + .9 ) && Z.r > .12 : Z.r > beating && s0 > T.speed * .62 && y > 1.3 && vy > -1.2;
        if ( change ) { Z.off = !Z.off; Z.r = 0; if ( !Z.off ) bout = true; rnd.Next(); }
        if ( Z.off ) { bout = false; flap *= 1 - Ease( 11 ) * a; if ( close > 0 ) { Shut( close , .22 * a ); if ( drop > 0 ) vy = Mix( vy , vy0 - drop * H , a ); } }
        else if ( a > .5 ) { bout = true; flap = Max( flap , .62 * a ); }
        return Z.off;
    }
    void Deepen( Func<double , double> f ) { am[0] = f( am[0] ); am[1] = f( am[1] ); }

    // ── after it: what the wings and the weight do about it that plain flying would not
    void Flourish( double vy0 )
    {
        Turn_ Z = mz; Flight A = q.flight;
        if ( Z == null ) { if ( aside != null && Abs( aside.x ) + Abs( aside.y ) > .01 ) aside = null; return; }
        const double h = H; Fly k = q.flies; double a = Z.a , G = ( Z.g == 0 ? 1 : Z.g ) * a , L = lift , y = p.y - L , beat = ph , wasPh = Z.hasWas ? Z.was : ph , V = T.speed;
        apart1 = 0;
        switch ( k ) {
            case Fly.Plainly: Rests( A.beatsFor , A.glidesFor , A.shutsBetween , 0 , vy0 ); break;
            case Fly.Bounds: {
                bool off = Rests( Max( .34 , A.beatsFor == 0 ? .5 : A.beatsFor ) , Max( .36 , A.glidesFor == 0 ? .55 : A.glidesFor ) * ( .8 + .25 * Z.g ) , Max( .86 , A.shutsBetween ) , 9.6 , vy0 );
                if ( !off ) { flap = Max( flap , .95 * a ); vy += ( 2.9 * Z.g * Cl( 1 - ( p.y - want.alt ) * .55 , -.4 , 1.15 ) - vy ) * Ease( 5 ) * a; s0 += 2.0 * h * a; } break; }
            case Fly.ClapsAndCoasts: {
                double two = 2 / Max( .6 , q.beat.perSecond ); bool off = Rests( two , Max( .6 , A.glidesFor == 0 ? 1.0 : A.glidesFor ) * ( .85 + .3 * Z.g ) , Max( .72 , A.shutsBetween ) , 4.2 , vy0 );
                if ( !off ) { flap = Max( flap , 1.0 * a ); Deepen( w => Max( w , 1.42 * a ) ); vy += ( 2.0 * Z.g * Cl( 1 - ( p.y - want.alt ) * .55 , -.4 , 1.2 ) - vy ) * Ease( 5 ) * a; tf.Pin( .85 , .10 * a ); } break; }
            case Fly.RowsDeep: {
                flap = Max( flap , .80 * a ); bout = true; Deepen( w => w * ( 1 + .40 * G ) ); ph -= ( beat - wasPh ) * .18 * a; Level( 4 , 0 );
                Shift( 0 , .12 * q.halfWide * G * Sin( TAU * ( ph - .05 ) ) * .55 ); qq += 26 * G * Cos( TAU * ph ) * h * 6; break; }
            case Fly.Soars: {
                if ( Z.st == 0 || A.glidesFor > 0 ) { bout = false; flap *= 1 - Ease( 4 ) * a; }
                vy = Mix( vy , Max( vy , Cl( ( want.alt - p.y ) * .8 , -.9 , 1.3 ) ) , a * Ease( 14 ) ); s0 += ( V * .90 - s0 ) * Ease( 1.4 ) * a;
                for ( int i = 0; i < 2; i++ ) ld[i].Pin( 1.25 + .35 * Sin( clock * 1.9 + i * 2.2 + luck * 7 ) + .45 * ( Z.s * ( i == 1 ? -1 : 1 ) > 0 ? -1 : 1 ) * ( Z.st == 1 ? 0 : .6 ) , .05 * a ); tf.Pin( .55 , .05 * a ); break; }
            case Fly.Surges: {
                double c = Z.t / Z.T; Level( 2.2 , c < .22 ? 1.1 * Z.g : -.2 );
                if ( c < .22 ) { bout = true; flap = Max( flap , 1.05 * a ); }
                else if ( c < .58 ) { double e = Sm( .22 , .30 , c ) * Sm( .58 , .50 , c ); Shut( .80 , .30 * e * a ); flap *= 1 - Ease( 14 ) * a; vy = Mix( vy , vy0 - 1.6 * h , e * a ); s0 += 13 * G * h * Sm( .42 , .24 , c ); }
                else { bout = false; flap *= 1 - Ease( 6 ) * a; tf.Pin( .9 , .12 * a * Sm( .95 , .6 , c ) ); s0 -= ( s0 - V * .85 ) * Ease( 1.7 ) * a; foreach ( Spring e in ex ) e.Pin( 1.08 , .2 * a ); } break; }
            case Fly.BanksHard: head += Z.s * 16 * h * G; foreach ( Spring e in ex ) e.Pin( 1 , .10 * a ); if ( y < 2.2 ) vy += 5 * h * a; tf.Pin( .5 , .06 * a ); break;
            case Fly.Weaves: Level( 3 , .55 * Z.g * Cos( Z.ph * 2 + .6 ) ); r += ( 66 * Z.g * Cos( Z.ph ) * TAU / 3.3 * A.flyOften + Wrap( Z.psi.Value + 66 * Z.g * Sin( Z.ph ) - head ) * 1.1 - r ) * Ease( 5 ) * a; break;
            case Fly.WindsLikeARibbon: { double Rr = ( .34 + .20 * q.halfWide * .5 ) * G , c = Z.ph; Shift( Rr * Sin( c ) , Rr * .95 * Cos( c ) ); over = 26 * G * Cos( c ); tip[0] += 14 * G * Cos( c ); tip[1] -= 15 * G * Sin( c ); break; }
            case Fly.SwingsLikeAPendulum: { double Rr = .95 * q.halfWide * G , c = Z.ph; Shift( Rr * Sin( c ) , Rr * .62 * Sin( c ) * Sin( c ) ); over = -46 * G * Sin( c ); tip[0] += 17 * G * Cos( c ); tip[1] += 9 * G * Sin( 2 * c ); double e = Cos( c ) * Cos( c ); bout = false; flap = Max( flap * ( 1 - Ease( 6 ) * a * e ) , .85 * a * ( 1 - e ) * Sm( .6 , 1 , Abs( Sin( c ) ) ) ); break; }
            case Fly.Sways: { double c = Z.ph; Shift( .24 * q.halfWide * G * Sin( c ) , .16 * G * Cos( 2 * c ) ); over = 17 * G * Sin( c + .5 ); tip[0] += 10 * G * Cos( c ); ty.Pin( -13 * G * Sin( c - .7 ) , .08 ); break; }
            case Fly.Flits: { bout = true; flap = Max( flap , .85 * a ); Level( 5 , Z.up * 2.6 * Z.g * Sm( .55 , .05 , Z.t ) ); double d = Wrap( ( Z.psi ?? head ) - head ); r += ( Cl( d * 6.5 , -430 , 430 ) - r ) * Ease( 7 ) * a * Sm( .7 , .35 , Z.t ); break; }
            case Fly.SkimsLow:
                if ( Z.up < .3 ) { bout = vy < -.7 || s0 < V * .8 || bout; if ( bout && Z.a > .6 ) Deepen( w => Min( w , .62 ) ); }
                Z.w -= h * s0; if ( y < .95 && Z.w < 0 && a > .6 ) { Z.w = 2.6 + 2 * rnd.Next(); double s = rnd.Next() < .5 ? 1 : -1; S.Ring( Add( p.OnGround , Right() , s * q.halfWide * .62 ) , S.wet ? .55 : .32 , S.wet ? 1.3 : .55 ); } break;
            case Fly.HangsOnTheWind: {
                Z.v += ( ( Z.st == 1 ? .20 : .985 ) * a - Z.v ) * Ease( Z.st == 1 ? 1.8 : 1.3 ); V3 w = Fwd( head ) * ( -s0 * Z.v ); double side = Z.st == 1 ? 0 : .85 * G * Sin( clock * .47 + luck * 30 );
                w = Add( w , Right() , side ); p = Add( p , w , h ); v = v + w;
                if ( Z.st == 0 ) {
                    bout = false; double need = p.y < want.alt - .5 ? 1 : 0; flap *= 1 - Ease( 5 ) * a * ( 1 - need ); vy += ( ( want.alt - p.y ) * 1.1 - vy ) * Ease( 3 ) * a;
                    for ( int i = 0; i < 2; i++ ) ld[i].Pin( .9 + .5 * Sin( clock * ( 3.1 + i * .4 ) + i * 2 ) , .05 * a );
                    ty.Pin( -( phi * .9 ) + 11 * G * Sin( clock * 1.3 ) , .10 * a ); tw.Pin( -phi * 2.2 + 16 * G * Sin( clock * 1.05 + 1 ) , .10 * a ); tf.Pin( .7 + .25 * Sin( clock * .8 ) , .06 * a );
                } break; }
            case Fly.Pulses: {
                bout = true; flap = Max( flap , .95 * a ); ph -= ( beat - wasPh ) * .24 * a; double up_ = Max( 0 , Push( ph ) ) / .30;
                vy = Mix( vy , vy0 + ( ( -1.15 + ( want.alt - p.y ) * .55 ) - vy0 ) * Ease( 1.9 ) + up_ * Mix( 4.6 , 6.2 , Z.g - .5 ) * h * q.beat.perSecond * .8 , a ); Deepen( w => w * ( 1 + .22 * G ) );
                double f = ( ph % 1 + 1 ) % 1; Shut( .42 * Z.g , .18 * Sm( .30 , .52 , f ) * Sm( .92 , .62 , f ) * a ); s0 += ( V * ( .34 + .30 * up_ * .3 ) - s0 ) * Ease( 2.2 ) * a; break; }
            case Fly.HangsUpright:
                vy = Mix( vy , Cl( ( want.alt - p.y ) * .9 + .42 * Sin( clock * 1.25 + luck * 9 ) * Z.g , -1.5 , 1.7 ) , a * Ease( 12 ) ); flap = Mix( flap , .34 , Ease( 3 ) * a ); am[0] = am[1] = flap; bout = true; s0 += ( V * .26 - s0 ) * Ease( 1.6 ) * a;
                wave = ( .62 + .30 * Z.g ) * a; waveT = clock * .62; r += ( Z.s * 13 * Sin( clock * .21 + luck * 7 ) - r ) * Ease( .8 ) * a; phi *= 1 - Ease( 2 ) * a; if ( Z.far != 0 ) head += Cl( Z.far , -1 , 1 ) * 16 * h * a; tf.Pin( .5 + .3 * Sin( clock * .9 ) , .05 * a ); break;
            case Fly.RearsUp:
                if ( Z.st == 1 ) { double e = Sm( 0 , .18 , Z.t ) * Sm( 1.05 , .72 , Z.t ); br = Mix( br , 1.15 * Z.g , Ease( 13 ) * e * a ); s0 *= 1 - 1.9 * h * e * a; vy += 4.6 * h * e * a; qq += 150 * h * e * G; tf.Pin( 1.05 , .25 * e * a ); if ( Z.t > .70 ) { bout = true; flap = Max( flap , 1.1 * a ); s0 += 8 * h * a; } } break;
            case Fly.ClimbsAndDives:
                if ( Z.st == 1 ) {
                    double e = Sm( 0 , .30 , Z.t ); bout = false; flap *= 1 - Ease( 12 ); Shut( .93 , .28 * e ); vy = Mix( vy , vy0 - 14.5 * h , e ); s0 += ( V * .78 - s0 ) * Ease( 1.5 ); qq += ( ( -66 * Z.g - th ) * 52 - qq * 12 ) * h * e;
                    if ( y < Max( 1.7 , .9 + .046 * vy * vy ) && vy < -2.5 || y < 1.6 || Z.t > 1.5 ) { Z.st = 2; Z.t = 0; Kick( -17 ); sq.v -= 2; }
                }
                else if ( Z.st == 2 ) { double e = Sm( .75 , 0 , Z.t ); vy += ( ( 1.4 + 1.4 * Z.g ) - vy ) * Ease( 6.2 ) * Sm( 1.5 , .2 , Z.t ); s0 += Max( 0 , V * 1.45 - s0 ) * Ease( 5 ) * e; foreach ( Spring l in ld ) l.Pin( 2.3 * e , .16 ); tf.Pin( .9 * e , .15 ); flap *= 1 - Ease( 9 ) * e; } break;
            case Fly.RollsOver:
                if ( Z.st == 1 ) {
                    double Tt = .92 + .10 * ( 1 - Z.g ); int n = Z.many; double c = Z.t / ( Tt * n );
                    if ( c >= 1 ) { Next( Z , AIR[(int)k].cycle ); over = 0; pp *= .4; break; }
                    double w = c * n , lean = -9 * Sin( PI * Cl( Z.t / .16 ) ) * Sm( .17 , .12 , Z.t ) , rr = .34 * q.halfWide * .6 * Sin( PI * Cl( c ) );
                    over = Z.s * ( lean + 360 * n * Sm( .05 , 1 , c ) ); Shift( Z.s * rr * Sin( TAU * w * .5 ) , rr * .8 * Sin( PI * ( w % 1 ) ) ); Shut( .40 , .12 * Sin( PI * Cl( c ) ) ); vy += 2.4 * h * Sm( 1 , .3 , c ); flap *= 1 - Ease( 8 ) * Sm( 0 , .2 , c ) * Sm( 1 , .8 , c );
                } break;
            case Fly.Cartwheels:
                if ( Z.st == 1 ) {
                    double c = Z.t / 1.25; if ( c >= 1 ) { Next( Z , AIR[(int)k].cycle ); over = flip = 0; break; }
                    double e = Sm( 0 , .24 , c ) * Sm( 1 , .76 , c ); over = Z.s * 86 * e; flip = -360 * Sm( .10 , .92 , c ); vy = Mix( vy , vy0 + ( c < .35 ? 9 : -7 ) * h , e ); flap *= 1 - Ease( 10 ) * e; foreach ( Spring s in ex ) s.Pin( 1.05 , .2 * e ); tf.Pin( .95 , .2 * e );
                } break;
            case Fly.ShutsAndSpins:
                if ( Z.st == 1 ) {
                    double c = Z.t / 1.05; if ( c >= 1 ) { Next( Z , AIR[(int)k].cycle ); over = 0; break; }
                    double e = Sm( 0 , .16 , c ) * Sm( 1 , .80 , c ); if ( !Z.go ) { Z.go = true; vy = Max( vy , 3.3 ); }
                    Shut( .95 , .34 * e ); over = Z.s * 720 * Sm( .06 , .90 , c ); vy = Mix( vy , vy0 - 7.0 * h , e ); flap *= 1 - Ease( 12 ) * e; if ( c > .80 && !Z.burst ) { Z.burst = true; Kick( -20 ); flap = 1.0; }
                }
                else Z.go = Z.burst = false; break;
            case Fly.Tumbles:
                if ( Z.st == 1 ) {
                    const double Tt = .98; double c = Cl( Z.t / Tt ); flip = c < 1 ? -720 * Sm( 0 , .96 , c ) : 0;
                    if ( c < .84 && !( y < 1.5 ) ) { Shut( .93 , .32 * Sm( 0 , .12 , c ) ); vy = Mix( vy , Max( -6.2 , vy0 - 9.4 * h ) , Sm( 0 , .1 , c ) ); flap *= 1 - Ease( 12 ); s0 += ( V * .45 - s0 ) * Ease( 2.6 ); }
                    else { if ( !Z.burst ) { Z.burst = true; Kick( -20 ); } vy += ( .9 - vy ) * Ease( 5.5 ); br = Mix( br , 1.0 , Ease( 10 ) ); foreach ( Spring l in ld ) l.Pin( 1.9 , .12 ); tf.Pin( 1 , .2 ); }
                    if ( Z.t > Tt + .75 ) { flip = 0; Z.burst = false; bout = true; flap = 1; Next( Z , AIR[(int)k].cycle ); }
                } break;
            case Fly.ComesApart:
                if ( Z.st == 1 ) {
                    double c = Z.t / 2.5; if ( c >= 1 ) { Next( Z , AIR[(int)k].cycle ); apart1 = 0; break; }
                    apart1 = Sm( 0 , .26 , c ) * Sm( 1 , .76 , c ); apart2 = 360 * Sm( .24 , .78 , c ); flap = Mix( flap , .55 , Ease( 6 ) * apart1 ); bout = true; vy += ( .25 - vy ) * Ease( 2 ) * apart1;
                } break;
            case Fly.FluttersAllNerves: {
                bout = !Z.idle; flap = Z.idle ? flap * ( 1 - Ease( 16 ) * a ) : Max( flap , 1.0 * a ); for ( int i = 0; i < 2; i++ ) am[i] *= 1 + .35 * Sin( clock * 9.1 + i * 2.4 + luck * 8 ) * a; if ( Z.idle ) Shut( .75 , .2 * a );
                Level( 7 , Z.idle ? -2.1 : Z.up * 3.0 * Z.g ); double d = Wrap( ( Z.psi ?? head ) - head ); r += ( Cl( d * 9 , -620 , 620 ) - r ) * Ease( 11 ) * a; phi += 11 * Sin( clock * 13.7 + luck * 20 ) * h * 8 * a; sl += ( 2.2 * Sin( clock * 5.3 + luck * 31 ) - sl ) * Ease( 4 ) * a; head += r * h * .35 * a; break; }
            case Fly.HoversAndDarts:
                bout = true; flap = Max( flap , 1.0 * a ); Level( 8 , 0 );
                if ( Z.st == 0 ) { s0 += ( 0 - s0 ) * Ease( 9 ) * a; sl += ( .55 * Sin( clock * 2.1 + luck * 9 ) * Z.g - sl ) * Ease( 6 ) * a; br = Mix( br , .75 , Ease( 8 ) * a ); vy += .9 * Cos( clock * 4.2 ) * h * 8 * a; head += 34 * Sin( clock * 1.1 + luck * 12 ) * h * a; phi *= 1 - Ease( 5 ) * a; }
                else { s0 += ( V * 1.1 - s0 ) * Ease( 13 ) * a; double d = Wrap( Z.psi.Value - head ); head += d * Ease( 16 ) * a; qq -= 190 * h * Sm( .2 , 0 , Z.t ) * a; } break;
            case Fly.CirclesALight: bout = true; flap = Max( flap , .9 * a ); Level( 5 , 1.0 * Sin( clock * 6.1 + luck * 3 ) * Z.g ); phi += 4 * Sin( clock * 11 + luck * 20 ) * h * 8 * a; break;
            case Fly.JinksLikeABat: {
                double e = Sm( .0 , .10 , Z.t ) * Sm( .55 , .25 , Z.t ); bout = true; flap = Max( flap , .9 * a ); Level( 6 , Z.up * 2.4 * Z.g * e ); double d = Wrap( ( Z.psi ?? head ) - head );
                r += ( Cl( d * 7 , -560 , 560 ) - r ) * Ease( 10 ) * a * e; head += r * h * .3 * e * a; if ( Z.up < 0 ) Shut( .55 , .22 * e * a ); break; }
            case Fly.CutsLongCurves: {
                double c = Z.t / Z.T , e = Sm( 0 , .12 , c );
                if ( c < .42 ) { bool f = clock * 1.1 % 1 < .45; bout = f; if ( !f ) { flap *= 1 - Ease( 9 ) * a; Shut( .45 , .12 * a ); } s0 += 2.2 * h * a; }
                else { bout = false; flap *= 1 - Ease( 6 ) * a; head += Z.s * 26 * h * G; tf.Pin( 1 , .14 * a ); }
                if ( y < 1 && vy < 0 ) vy += ( .2 - vy ) * Ease( 7 ) * e * a; break; }
            case Fly.LeapsAndGlides:
                if ( Z.st == 0 ) {
                    Shut( 1 , .35 * a ); flap *= 1 - Ease( 9 ) * a; bout = false; vy += ( ( L + .10 - p.y ) * 6 - vy ) * Ease( 12 ) * a; head += 16 * Sin( clock * 11 ) * h * a * 8 * Sm( .3 , 1 , Z.t / Z.T ) * .6;
                    if ( p.y < L + .3 && ( Z.w -= h ) < 0 && a > .5 ) { Z.w = .34; S.Ring( p.OnGround , .8 , 1.0 ); }
                }
                else {
                    if ( !Z.go ) { Z.go = true; vy = 4.4 + 1.1 * Z.g; s0 = Max( s0 , V * 1.1 ); Kick( -24 ); if ( S.wet ) S.Splash( p.OnGround , 7 , 1.6 ); }
                    bout = false; flap *= 1 - Ease( 9 ) * a; double g = Sm( .25 , .7 , Z.t ); vy = Mix( vy0 - 9.5 * h , Mix( vy0 , -.72 , Ease( 3.2 ) ) , g ); phi += 9 * Sin( clock * 3 + luck * 9 ) * h * a * 2; pp *= 1 - Ease( 3 );
                    if ( y < .22 && vy < 0 && Z.t > .5 ) {
                        if ( Z.kick > 0 ) { Z.kick--; Z.t = .18; vy = 3.0 + .8 * Z.g; s0 += 2; if ( S.wet ) S.Splash( p.OnGround , 4 , .9 ); }
                        else { Z.st = 0; Z.t = 0; Z.go = false; Z.T = 2.2 / A.flyOften * ( .7 + .7 * rnd.Next() ); if ( S.wet ) S.Splash( p.OnGround , 6 , 1.2 ); }
                    }
                } break;
            case Fly.RollsLikeAManta:
                bout = true; flap = Max( flap , .85 * a );
                if ( Z.st == 0 ) {
                    Z.go = false; vy += ( ( want.alt - p.y ) * 3 - vy ) * Ease( 4 ) * a;
                    if ( ( Z.w -= h ) < 0 && a > .5 && y < .5 ) { Z.w = 1.0; for ( int s = 1; s >= -1; s -= 2 ) S.Ring( Add( p.OnGround , Right() , s * q.halfWide * .8 ) , .7 , 1.6 ); }
                }
                else {
                    if ( !Z.go ) { Z.go = true; vy = 6.6 + 1.5 * Z.g; flap = 1.2; if ( S.wet ) S.Splash( p.OnGround , 14 , 2.4 ); }
                    vy = vy0 - 8.6 * h; qq += ( ( Cl( vy * 9 , -52 , 46 ) - th ) * 22 - qq * 7 ) * h; if ( Z.spun ) over = Z.s * 360 * Sm( .10 , 1.35 , Z.t );
                    if ( y < .2 && vy < 0 ) { Z.st = 0; over = 0; Next( Z , 8.5 , .5 ); if ( S.wet ) { S.Splash( p.OnGround , 18 , 2.8 ); S.Ring( p , 4.5 , 2.2 ); } vy = -.4; }
                } break;
        }
        Z.was = ph; Z.hasWas = true;
        // what beats this much would climb away for ever
        double high = p.y - want.alt - .7;
        if ( high > 0 && !( Z.st == 1 && ( k == Fly.ClimbsAndDives || k == Fly.Tumbles || k == Fly.ShutsAndSpins || k == Fly.Cartwheels || k == Fly.LeapsAndGlides || k == Fly.RollsLikeAManta ) ) ) vy -= Min( 26 , high * 9 + Max( 0 , vy ) * 4 ) * h * a;
        // whatever it was doing , it is not done into the ground. Those two are at home down there
        if ( k == Fly.LeapsAndGlides || k == Fly.RollsLikeAManta ) return;
        if ( y < .45 && vy < .2 ) vy += ( .5 - vy ) * Ease( 9 ) * a;
        if ( p.y < L + .9 && vy < -1 && k != Fly.SkimsLow ) { vy += 16 * h * a; if ( k != Fly.Plainly && fl[0].x > .5 ) foreach ( Spring f in fl ) f.v = Min( f.v , -12 ); }
    }

    // ── in two halves: each wing goes off with its own side of the tail , leans out , goes once round and comes home
    void Halves()
    {
        double k = apart1; if ( k < .002 ) return;
        V3 rt = Right() , f = Fwd( head ); double far = 1.15 * ( mz != null && mz.g != 0 ? mz.g : 1 ) * .5 * q.halfWide * .52 + .35;
        for ( int i = 0; i < B.Length; i++ ) {
            Stone s = kind.stones[i]; int sd = s.part == Part.Wing ? s.side : s.part == Part.Tail ? Sign( s.t.angle ) : 0; if ( sd == 0 ) continue;
            double an = sd * ( 46 * k + apart2 ) * RAD , c = Cos( an ) , z = Sin( an ); V3 mid = new V3( p.x + rt.x * sd * .42 , p.y , p.z + rt.z * sd * .42 );
            Func<V3 , V3> turn = u0 => { double d = Dot( u0 , f ); V3 x = Cross( f , u0 ); return new V3( u0.x * c - x.x * z + f.x * d * ( 1 - c ) , u0.y * c - x.y * z + f.y * d * ( 1 - c ) , u0.z * c - x.z * z + f.z * d * ( 1 - c ) ); };
            V3 at = turn( B[i].o - mid );
            B[i].o = Add( Add( mid + at + V3.up * ( .42 * Sin( PI * Cl( apart2 / 360 ) ) * k ) , rt , sd * far * k ) , f , -.10 * k );
            B[i].d = turn( B[i].d ); B[i].u = turn( B[i].u );
        }
    }
}
}
