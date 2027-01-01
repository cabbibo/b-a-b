using System;
using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// The body that carries a figure. It flies , lands , walks and changes its mind as every bird does; only what hangs on it is its own.
// Each stone does what the body did a moment ago , how long ago is its own , and does it on a spring. That is all the softness there is: no stone ever bends.
public partial class CrystalBird
{
    class Held { public V3 p , d , u , dv , uv , td , tu , p2 , d2 , u2 , hp , hd , hu; public bool on , looks; public double h0 , h1 , v0 , v1; }

    CrystalFigure fig { get { return kind.figure; } }
    const int MEM = 240 , SAID = 26;                // for each moment: shut , beat , how fast , how deep ( right and left ) , brake , shown off , walking , step , where in the beat , how far it has flown , where it was , how it was turned
    readonly double[] past1 = new double[MEM * SAID]; int pastAt , pastN;
    Held[] held1 = new Held[0]; double[][] then = new double[0][];
    double[] own0 = new double[0] , own1 = new double[0];
    readonly Spring[] kk = { new Spring( 1 , .5 ) , new Spring( 1 , .5 ) };      // how far each side of it is shut
    readonly Spring   sk = new Spring( 1 , .6 );                                 // how far it has gone from the way it flies to the way it sits
    readonly double[] deep = { 1 , 1 };
    double fa1 , shown1 , wk1 , step1 , gone1 , rz , look0 , look1;

    void ShapeOfAFigure()
    {
        if ( fig == null ) { held1 = new Held[0]; return; }
        int n = fig.all.Length; Held[] old = held1; held1 = new Held[n]; own0 = new double[n]; own1 = new double[n];
        for ( int i = 0; i < n; i++ ) { held1[i] = old.Length == n ? old[i] : new Held(); own0[i] = .5 + .5 * Sin( i * 7.3 + luck * 9 ); own1[i] = .5 + .5 * Sin( i * 3.1 + luck * 5 ); }
        then = new double[Math.Max( fig.air.Length , fig.down.Length )][]; for ( int i = 0; i < then.Length; i++ ) then[i] = new double[SAID];
    }
    void AtRest( bool down1 ) { kk[0].x = kk[1].x = sk.x = shown1 = down1 ? 1 : 0; step1 = luck; }

    // which foot is in the air , and how far. One that has no feet of its own goes by the steps its stones take
    int    FootUp { get { return fig == null ? Swinging : wk1 > .3 ? (int)( Floor( step1 * 2 ) % 2 ) : -1; } }
    double FootAt { get { int i = FootUp; return i < 0 ? 0 : fig == null ? feet[i].t : step1 * 2 % 1; } }

    // those that come to rest where they touch are already shutting when they do; those that run or hop it out shut when that is done
    bool Settles { get { return Perched || !( q.landing == Landing.Struts || q.landing == Landing.Hops || q.landing == Landing.Bounces || q.landing == Landing.Skids || q.landing == Landing.Rolls || q.landing == Landing.SkisOnWater ); } }
    void TouchOfAFigure()
    {
        posing = false; like = Landing.Plainly;
        if ( !Settles ) return;
        for ( int i = 0; i < 2; i++ ) { fl[i].x = Max( fl[i].x , kk[i].x ); fl[i].v = 0; hit[i] *= .22; }
        lo = new double[] { 9 , 9 }; lw = new[] { .1 , .1 };
    }

    // what the body is doing , said in the few words a figure knows
    void Signs()
    {
        Figure f = fig.so; double hh = p.y - lift; bool falls = vy < -.2;
        double soon = !down && falls && ( falling != null || want != null && want.land > .55 && want.D < 2.6 ) ? Sm( .42 , .12 , hh / Max( .6 , -vy ) ) : 0;
        bool going1 = down && ( run > 0 || hops > 0 );
        sk.w = f.turnsFast * Mix( 1 , T.quick , .4 ); sk.z = f.turnsSoftly; sk.To( down ? ( going1 ? f.walksShut : 1 ) : Settles ? soon * .75 : 0 );
        for ( int i = 0; i < 2; i++ ) {
            double x = down ? Min( fl[i].x , .86 ) / .86 + Max( 0 , fl[i].x - 1 ) : fl[i].x , tk = Cl( 1 - ex[i].x ) , inAir = Max( f.closes * Cl( x ) , .30 * tk );
            double k = down ? x + .012 * Sin( clock * T.breath + i * .4 ) * ( 1 - mind.x[1] ) - .05 * Max( 0 , op.x ) : Max( inAir , Settles ? soon * .8 : 0 );
            if ( down && f.opensAtRest > 0 && sits > 1 ) k -= f.opensAtRest * Cl( 1.1 - .9 * mind.x[1] - .7 * mind.x[3] ) * Math.Pow( .5 - .5 * Cos( clock * f.opensEvery * TAU + .5 * Sin( clock * .7 ) ) , 1.5 );
            if ( OnItsWay ) k = Max( k , lying * Cl( x ) );
            Spring s = kk[i]; s.w = f.shutsFast * ( down ? 1.25 : 1.5 ) * Mix( 1 , T.quick , .4 ); s.z = f.shutsSoftly; s.To( k );
        }
        if ( shk != 0 ) foreach ( Spring s in kk ) s.x += shk * .02;
        // a beat that is worth the name: it either rows , or it lets go
        fa1 += ( ( down ? 0 : Sm( .04 , .30 , flap ) * Mix( .62 , 1 , Cl( flap ) ) ) - fa1 ) * Ease( 8 );
        for ( int i = 0; i < 2; i++ ) deep[i] = down ? am[i] * 1.1 : fa1 * Mix( 1 , i == 0 ? g1 : g2 , .6 ) * ( 1 - u * ( i == 1 ? -1 : 1 ) * .30 ) * f.beats;
        shown1 += ( ( down && sits > .45 ? Cl( 1.25 - 1.5 * mind.x[1] - .9 * Max( 0 , mind.x[3] - .45 ) ) : 0 ) - shown1 ) * Ease( down ? 5 : 14 );
        double fast = down ? v.Flat : 0; wk1 += ( Sm( .08 , .7 , fast ) - wk1 ) * Ease( 10 ); if ( down ) step1 += fast * H / 1.25; gone1 += v.Length * H;
    }

    // the beat as a figure knows it: 1 at the top , -1 at the bottom , quicker down than up
    static double Row( double p1 ) { p1 *= TAU; return Cos( p1 + .55 * Sin( p1 ) ); }
    void Remember()
    {
        pastAt = ( pastAt + 1 ) % MEM; pastN = Math.Min( MEM , pastN + 1 ); int o1 = pastAt * SAID; double[] h = past1; double b0 = Beat_( 1 ) , b1 = Beat_( -1 );
        h[o1] = kk[0].x; h[o1 + 1] = kk[1].x; h[o1 + 2] = Row( b0 ) * deep[0]; h[o1 + 3] = Row( b1 ) * deep[1]; h[o1 + 4] = ( Row( b0 + .02 ) - Row( b0 - .02 ) ) * deep[0]; h[o1 + 5] = ( Row( b1 + .02 ) - Row( b1 - .02 ) ) * deep[1]; h[o1 + 6] = deep[0]; h[o1 + 7] = deep[1];
        h[o1 + 8] = br * ( 1 - Cl( kk[0].x ) ); h[o1 + 9] = shown1; h[o1 + 10] = wk1; h[o1 + 11] = step1; h[o1 + 12] = b0; h[o1 + 13] = gone1; h[o1 + 14] = p.x; h[o1 + 15] = p.y; h[o1 + 16] = p.z;
        h[o1 + 17] = R.x.x; h[o1 + 18] = R.y.x; h[o1 + 19] = R.z.x; h[o1 + 20] = R.x.y; h[o1 + 21] = R.y.y; h[o1 + 22] = R.z.y; h[o1 + 23] = R.x.z; h[o1 + 24] = R.y.z; h[o1 + 25] = R.z.z;
    }
    int Then( int i ) { return ( pastAt - i + MEM ) % MEM * SAID; }
    // everything as it was a moment ago. Following: as it was when the first of it flew by there
    void Ago( double l , bool follows , double[] o1 )
    {
        double[] h = past1; double f;
        if ( follows ) {
            double t = h[pastAt * SAID + 13] - l * fig.so.follows; int i = 0; while ( i < pastN - 2 && h[Then( i ) + 13] > t ) i++;
            double a = h[Then( Math.Max( 0 , i - 1 ) ) + 13] , b = h[Then( i ) + 13]; f = i > 0 ? i - 1 + Cl( ( a - t ) / Max( 1e-5 , a - b ) ) : 0;
        }
        else f = l / H;
        int i0 = (int)Min( pastN - 1 , Floor( f ) ) , A = Then( i0 ) , B1 = Then( Math.Min( i0 + 1 , pastN - 1 ) ); double w = f - Floor( f );
        for ( int j = 0; j < SAID; j++ ) o1[j] = h[A + j] + ( h[B1 + j] - h[A + j] ) * w;
    }

    void FigureStep()
    {
        posing = false; like = Landing.Plainly; ps = 0;
        CrystalFigure F = fig; Figure f = F.so; double al1 = ac.Length , ka = al1 > 45 ? 45 / al1 : 1;
        if ( lent ) SignsOfOthers(); else Signs(); Remember();
        bool fol = f.follows > 0 && !down; double[] when = fol ? F.air : F.down;
        for ( int i = 0; i < when.Length; i++ ) Ago( when[i] , fol , then[i] );
        double windy = down ? .12 : .35 + .65 * s0 / T.speed , nv = T.nerves * ( 1 + 1.2 * mind.x[1] ) , kL = f.longer , kX = f.further;
        foreach ( int i in F.order ) {
            CrystalFigure.One e = F.all[i]; double[] a = then[fol ? e.whenAir : e.whenDown]; Held r1 = held1[i];
            CrystalFigure.Sign s;
            if ( e.side == 0 ) { s.k = ( a[0] + a[1] ) * .5; s.beat = ( a[2] + a[3] ) * .5; s.vel = ( a[4] + a[5] ) * .5; s.amp = ( a[6] + a[7] ) * .5; }
            else { int z = e.side > 0 ? 0 : 1; s.k = a[z]; s.beat = a[2 + z]; s.vel = a[4 + z]; s.amp = a[6 + z]; }
            s.br = a[8]; s.late = a[9]; s.wa = a[10]; s.step = a[11]; s.ph = a[12];
            V3 xp , xd , xu; CrystalFigure.Pose( e , ref s , out xp , out xd , out xu );
            M3 M = new M3( new V3( a[17] , a[20] , a[23] ) , new V3( a[18] , a[21] , a[24] ) , new V3( a[19] , a[22] , a[25] ) ); V3 d = M * xd , u1 = M * xu , at;
            // a little of the air in every one of them
            d = Add( d , u1 , windy * nv * .018 * Sqrt( e.L ) * ( Sin( clock * ( 7 + 5 * own0[i] ) + i * 2.1 ) + .6 * Sin( clock * ( 13 + 6 * own1[i] ) + i ) ) );
            if ( e.on >= 0 ) { Held P = held1[e.on]; at = P.p + Frame( P.d , P.u ) * new V3( e.at.x , e.at.y , e.at.z * F.all[e.on].L * kL ); }
            else at = ( fol ? new V3( a[14] , a[15] , a[16] ) : o ) + M * ( kX == 1 ? xp : new V3( xp.x * kX , xp.y , xp.z * Mix( 1 , kX , .4 ) ) );
            if ( !r1.on ) { r1.on = true; r1.d = Nrm( d ); r1.u = u1; r1.dv = r1.uv = V3.zero; r1.td = d; r1.tu = u1; }
            double W = f.firm * 31 / ( .55 + .42 * e.L ) * Mix( 1 , T.quick , .5 ) , zt = f.rings;
            V3 g = Nrm( Add( d , ac - d * Dot( d , ac ) , -.0042 * e.L * ka ) ) , tv = ( d - r1.td ) * ( 1 / H ) , uv1 = ( u1 - r1.tu ) * ( 1 / H );
            for ( int m = 0; m < 2; m++ ) {
                const double h = H / 2;
                r1.dv = r1.dv + ( ( g - r1.d ) * ( W * W ) - ( r1.dv - tv * .8 ) * ( 2 * zt * W ) ) * h; r1.uv = r1.uv + ( ( u1 - r1.u ) * ( W * W ) - ( r1.uv - uv1 * .8 ) * ( 2 * ( zt + .15 ) * W ) ) * h;
                double l = r1.dv.Length; if ( l > 30 ) r1.dv = r1.dv * ( 30 / l ); l = r1.uv.Length; if ( l > 30 ) r1.uv = r1.uv * ( 30 / l );
                r1.d = Add( r1.d , r1.dv , h ); r1.u = Add( r1.u , r1.uv , h );
            }
            r1.d = Nrm( r1.d ); r1.dv = Add( r1.dv , r1.d , -Dot( r1.dv , r1.d ) ); r1.u = Square( r1.u , r1.d ); r1.td = d; r1.tu = u1; r1.p = e.on >= 0 && e.by ? Add( at , r1.d , -e.L * kL ) : at;
            if ( level > 1 ) {
                // what hangs from it swings when it is moved , and is the last to be still
                double w2 = 26 / ( .30 + .10 * own0[i] ) * .65;
                r1.v0 = Cl( r1.v0 + ( -w2 * r1.h0 - 1.1 * r1.v0 - ( ac.x * ka + r1.dv.x * e.L * 7 ) * 1.5 ) * H , -22 , 22 ); r1.h0 = Cl( r1.h0 + r1.v0 * H , -1.5 , 1.5 );
                r1.v1 = Cl( r1.v1 + ( -w2 * r1.h1 - 1.1 * r1.v1 - ( ac.z * ka + r1.dv.z * e.L * 7 ) * 1.5 ) * H , -22 , 22 ); r1.h1 = Cl( r1.h1 + r1.v1 * H , -1.5 , 1.5 );
            }
        }
        Hung();
        TailInTheWater();
        Heads();
        OverTheGround();
    }

    // and once it holds on to something , what is loose goes where its weight takes it
    Loose[] loose1;
    void Hung()
    {
        foreach ( Held r1 in held1 ) { r1.p2 = r1.p; r1.d2 = r1.d; r1.u2 = r1.u; }
        Seat s = kind.seat; if ( ( !Perched || !s.loose || s.free == null || sk.x < .01 ) && !sags ) return;
        CrystalFigure F = fig; int n = held1.Length;
        if ( loose1 == null || loose1.Length != n ) { loose1 = new Loose[n]; for ( int i = 0; i < n; i++ ) loose1[i] = new Loose { i = i }; }
        for ( int i = 0; i < n; i++ ) { Loose x = loose1[i]; Held r1 = held1[i]; CrystalFigure.One e = F.all[i]; x.p = r1.p; x.d = r1.d; x.u = r1.u; x.L = e.L * F.so.longer; x.by = e.by; x.free = s.free != null && s.free[i]; x.root = s.root != null && s.root[i]; x.on = e.on >= 0 ? loose1[e.on] : null; x.to = false; }
        Drape( loose1 , F.order , sk.x );
        for ( int i = 0; i < n; i++ ) if ( loose1[i].to ) { held1[i].p2 = loose1[i].tp; held1[i].d2 = loose1[i].td; held1[i].u2 = loose1[i].tu; }
    }

    // the head goes round to what it is looking at , before the rest of it does
    void Heads()
    {
        CrystalFigure F = fig; if ( F.heads.Length == 0 ) return;
        double lim = down ? F.so.looks : 20 , dy = Cl( Wrap( hy.x - yaw ) , -lim , lim ) * ( down ? .85 : .5 ) , dp = ( down ? Cl( hp.x , -55 , 38 ) * .8 : Cl( hp.x , -14 , 14 ) * .4 ) + thrust;
        look0 += ( dy - look0 ) * Ease( 16 ); look1 += ( dp - look1 ) * Ease( 16 );
        V3 pv = V3.zero; double z = 1e9;
        foreach ( int i in F.heads ) { CrystalFigure.One e = F.all[i]; double a = Min( e.p.z , e.p.z + e.d.z * e.L ); if ( a < z ) { z = a; pv = e.d.z > 0 ? held1[i].p2 : Add( held1[i].p2 , held1[i].d2 , e.L ); } }
        double y = look0 * RAD , c = Cos( y ) , s = Sin( y ) , yy1 = ( yaw + look0 ) * RAD; V3 w = new V3( Cos( yy1 ) , 0 , -Sin( yy1 ) ) * ( -look1 * RAD );
        foreach ( int i in F.heads ) { Held r1 = held1[i]; r1.looks = true; r1.hp = pv + Round_( r1.p2 - pv , c , s , w ); r1.hd = Round_( r1.d2 , c , s , w ); r1.hu = Round_( r1.u2 , c , s , w ); }
    }
    static V3 Round_( V3 a , double c , double s , V3 w ) { return CrystalFigure.Spin( w , new V3( c * a.x + s * a.z , a.y , -s * a.x + c * a.z ) ); }

    // nothing of it goes into the ground
    void OverTheGround()
    {
        if ( Perched && pk.x > .05 ) { rz = 0; return; }
        if ( sub ) { rz *= 1 - Ease( 10 ); return; }
        bool wet = S.wet && WaterHome; double y = 9;
        if ( p.y < 4.5 ) for ( int i = 0; i < held1.Length; i++ ) { Held r1 = held1[i]; V3 a = r1.looks ? r1.hp : r1.p2 , b = Add( a , r1.looks ? r1.hd : r1.d2 , fig.all[i].L ); y = Min( y , Min( a.y - Low( a ) , b.y - Low( b ) ) ); }
        if ( OnItsWay ) {
            // on a hillside it can't be lifted clear of it: each of them gives way a little instead
            rz = Min( .10 , Max( 0 , -y ) );
            if ( p.y < 2.5 ) for ( int i = 0; i < held1.Length; i++ ) { Held r1 = held1[i]; if ( !r1.on ) continue; if ( r1.looks ) Along_( ref r1.hp , ref r1.hd , ref r1.hu , fig.all[i].L ); else Along_( ref r1.p2 , ref r1.d2 , ref r1.u2 , fig.all[i].L ); }
            return;
        }
        double to = Max( 0 , ( wet ? -.45 : .02 ) - y ); rz = to > rz ? to : rz + ( to - rz ) * Ease( 10 );
    }

    // every crystal of it , for whoever draws it. shown: how many of them , 1 to 4 , the next ones growing in
    public void Pieces( List<Piece> O , double shown )
    {
        CrystalFigure F = fig; Figure f = F.so; double kL = f.longer , kW = f.wider , kH = f.thicker;
        for ( int i = 0; i < held1.Length; i++ ) {
            CrystalFigure.One e = F.all[i]; Held r1 = held1[i]; if ( !r1.on ) continue;
            double kh = r1.looks ? f.headSize : 1 , g = e.so.glows > 0 ? 1 + e.so.glows * f.flame * ( .66 * Sin( clock * 3.1 + i ) + .34 * Sin( clock * 7.3 + i * 2.1 ) ) : 1;
            V3 at = r1.looks ? r1.hp : r1.p2 , d = r1.looks ? r1.hd : r1.d2 , u1 = r1.looks ? r1.hu : r1.u2; double L = e.L * g * kL * kh , W = e.W * g * kW * kh , T1 = e.H * kH * kh;
            at = Add( at , d , ( 1 - g ) * .5 * e.L ); at.y += rz;
            O.Add( new Piece { nth = i , cut = e.so.cut , p = at , d = d , u = u1 , L = L , W = W , H = T1 * g , c = e.so.color } );
            if ( shown <= 1 || r1.looks && e.W < .04 ) continue;          // a beak stays one stone
            V3 x = Nrm( Cross( u1 , d ) );
            if ( L > .62 ) foreach ( CrystalFigure.Fan z in CrystalFigure.FAN ) {
                double grown = Sm( 0 , 1 , shown - ( z.tier - 1 ) ); if ( grown < .02 || !F.Grows( z , L ) ) continue;
                double sw = Cl( -Dot( r1.dv , x ) * .035 , -.3 , .3 ) * ( 1 + z.z ) , li = Cl( -Dot( r1.dv , u1 ) * .035 , -.35 , .35 ) , a = z.a * ( W / L > .5 ? 1.35 : 1 ) + sw , l = L * z.k * ( .94 + .12 * own0[i] );
                V3 D = Nrm( Add( Add( d * Cos( a ) , x , Sin( a ) ) , u1 , li + .05 * z.up ) );
                O.Add( new Piece { nth = i , cut = e.so.cut , p = Add( Add( Add( at , d , L * z.z ) , x , z.a * W * .22 ) , u1 , T1 * ( z.up > 0 ? .30 + .16 * z.up : -.12 ) ) , d = D , u = Square( u1 , D ) , L = l * grown , W = W * z.k * .92 * grown , H = T1 * z.k * .9 * grown , c = e.hue[( z.up > 0 ? z.up + 1 : z.tier - 1 ) - 1] , fine = true } );
            }
            if ( L > .8 && ( e.side != 0 || i % 3 == 0 ) ) {
                double grown = Sm( 0 , 1 , shown - ( own0[i] > .45 ? 1 : 2 ) ) , more = Sm( 0 , 1 , shown - 3 ); if ( grown < .02 ) continue;
                double l = ( .20 + .10 * own1[i] ) * Min( 1.3 , Sqrt( L ) ) * grown; V3 D = Nrm( new V3( r1.h0 , -1 , r1.h1 ) ) , tip1 = Add( at , d , L * .97 );
                O.Add( new Piece { nth = i , cut = Cutting.Drop , p = Add( tip1 , D , .03 ) , d = D , u = Square( Nrm( new V3( .3 , 0 , 1 ) ) , D ) , L = l , W = l * .6 , H = l * .4 , c = e.hue[2] , fine = true } );
                if ( more > .02 ) { V3 E = Nrm( new V3( r1.h0 * 1.7 , -1 , r1.h1 * 1.7 ) ); O.Add( new Piece { nth = i , cut = Cutting.Diamond , p = Add( tip1 , D , l + .04 ) , d = E , u = Square( Nrm( new V3( 1 , 0 , .3 ) ) , E ) , L = l * .6 * more , W = l * .36 * more , H = l * .3 * more , c = e.hue[1] , fine = true } ); }
            }
        }
    }
    // the few that are the bird , added up , to see whether it is the same bird as somewhere else
    public void Sum( out double a , out double b , out double c )
    {
        a = b = c = 0; Action<V3 , V3 , V3 , double[]> add1 = ( p1 , d1 , u1 , s ) => { s[0] += p1.x + p1.y * 2 + p1.z * 3; s[1] += d1.x + d1.y * 2 + d1.z * 3; s[2] += u1.x + u1.y * 2 + u1.z * 3; }; double[] t = new double[3];
        if ( fig != null ) foreach ( Held r1 in held1 ) add1( r1.p2 , r1.d2 , r1.u2 , t ); else foreach ( Now n in B ) add1( n.o , n.d , n.u , t );
        a = t[0]; b = t[1]; c = t[2];
    }
}
}
