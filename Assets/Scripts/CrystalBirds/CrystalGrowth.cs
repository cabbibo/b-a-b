using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// What makes a bird richer never touches the few crystals that are the bird. Second level: a stone or two of the same kind at their corners.
// Third and fourth: more feathers. First the wing fills , then rows of small ones lie over where the big ones start , every row shorter than the one it lies on.
// All of it goes one step at a time , small inside and big outside.
public static class CrystalGrowth
{
    static Color Tint( Color a , Color b , double k ) { return new Color( (float)Mix( a.r , b.r , k ) , (float)Mix( a.g , b.g , k ) , (float)Mix( a.b , b.b , k ) , 1f ); }
    static Color Orn( Color[] c , int i ) { return c.Length == 0 ? Color.white : c[Math.Min( c.Length - 1 , Math.Max( 0 , i ) )]; }

    // colorOf: for a left wing with colors of its own
    public static void On( CrystalKind k , int i , List<Gem> into , Func<Feather , Color> colorOf )
    {
        Stone s = k.stones[i];
        CrystalBirdSO q = k.so;
        if ( colorOf == null ) colorOf = f => f.color;
        Color col = s.part == Part.Wing ? colorOf( q.wings[s.wing].feathers[s.j] ) : s.color;
        if ( s.Bodily ) { new Rows( k , i , col , into , colorOf ).Grow(); return; }
        Gem tip = Corners( k , i , col , into );
        new Rows( k , i , col , into , colorOf ).Grow();
        if ( s.part == Part.Wing && !s.arm && s.f.rip >= q.eye.onLongerThan || s.part != Part.Wing && s.j == 0 ) Eye( k , i , col , into );
        if ( s.part == Part.Wing && !s.arm && q.lastDrop.length > 0f && tip != null ) LastDrop( k , i , tip , into );
    }

    // ── the second level. What grows from the corners
    static Gem Corners( CrystalKind k , int i , Color col , List<Gem> into )
    {
        Stone b = k.stones[i];
        Cut   own = b.cut;
        Dice  R = new Dice( ( k.so.seed == 0 ? 1 : k.so.seed ) * 7919 + i * 104729 + 11 );
        double S = Min( own.L , 2.1 ) * ( own.L < 1.2 ? .27 : .235 );
        Gem tip = null;
        Func<V3 , double , double , double , Gem> kid = ( at , L , a , w ) => {
            double t = Cl( at.z / own.L );
            L *= Mix( .42 , 1.55 , t * t ); a *= Mix( .7 , 1.2 , t );
            if ( w <= 0 ) w = R.Next( .20 , .29 );
            double t1 = R.Next( .62 , .86 ) , t2 = R.Next( .60 , .84 ) , w1 = w * R.Next( .80 , 1.15 ) , w2 = w * R.Next( .80 , 1.15 ) , lift = R.Next( -9 , 11 ) , roll = R.Next( -24 , 24 );
            Gem g = new Gem { i = i , tier = 2 , cut = new Cut( L , t1 , w1 , t2 , w2 , L * .17 ) , at = at , rel = Turn( a , lift , roll ) , color = Tint( Orn( k.so.ornaments , 0 ) , Orn( k.so.ornaments , 1 ) , R.Next( 0 , .42 ) ) };
            into.Add( g );
            return g;
        };
        const double Q = .96;
        V3 l = own.P[4] * Q , r = own.P[2] * Q , top = own.P[1] * Q;
        if ( b.rich >= .12 ) { double x = R.Next( .92 , 1.12 ); tip = kid( top , S * x , R.Next( -17 , -5 ) , 0 ); if ( !( top.z > own.L * .9 ) ) tip = null; }
        if ( b.rich >= .45 ) { double x = R.Next( .86 , 1.05 ); kid( l , S * x , -R.Next( 20 , 36 ) , 0 ); }
        if ( b.rich >= .7 )  { double x = R.Next( .92 , 1.10 ); kid( r , S * x , R.Next( 26 , 46 ) , 0 ); }
        if ( b.rich >= .9 )  { double x = R.Next( .42 , .52 ); kid( Mix( own.P[2] , own.P[1] , .55 ) , S * x , R.Next( 4 , 12 ) , .13 ); }
        return tip;
    }

    // where a feather is , with the wing open and with it shut. The right side
    class Pose { public FeatherK f; public Feather so; public int j; public M3 M , N; public V3 o , p; public double L; public bool lone; }

    class Rows
    {
        readonly CrystalKind k; readonly int i; readonly Stone b; readonly Cut c; readonly Color col; readonly List<Gem> into; readonly MoreFeathers r; readonly Color[] orn; readonly Func<Feather , Color> colorOf;
        public Rows( CrystalKind k , int i , Color col , List<Gem> into , Func<Feather , Color> colorOf ) { this.k = k; this.i = i; b = k.stones[i]; c = b.cut; this.col = col; this.into = into; r = k.so.feathers; orn = k.so.ornaments; this.colorOf = colorOf; }

        Color Hue( double x )  { return Tint( col , Orn( orn , 1 ) , r.lighter * x ); }
        Color Pale( double x ) { return Tint( col , Orn( orn , 99 ) , x ); }

        // small ones laid over it , row on row. z: where the row starts , n: how many side by side , pile: how high in the pile
        void Row( double z , int n , double l , double w , int tier , double pile , Func<double , Color> color , double splay , int flip = 1 , bool under = false )
        {
            for ( int j = 0; j < n; j++ ) {
                double v = n < 2 ? 0 : (double)j / ( n - 1 ) * 2 - 1 , L = l * ( 1 - .16 * Abs( v ) * ( n > 1 ? 1 : 0 ) ) , x = v * Abs( c.Wide( v < 0 ? -1 : 1 , Cl( z / c.L + .02 , .02 , .98 ) ) ) * .72;
                double a = ( flip < 0 ? 180 : 0 ) + v * splay * flip , mx = Sin( a * RAD ) , mz = Cos( a * RAD ) , zz = z + ( n > 2 ? ( 1 - Abs( v ) ) * l * .07 : 0 ) * flip , h = L * w * .62;
                double sg = under ? -1 : 1 , y0 = under ? -c.Top( x , zz ) * .62 : c.Top( x , zz ) , x1 = x + mx * L * .8 , z1 = zz + mz * L * .8 , y1 = under ? -c.Top( x1 , z1 ) * .62 : c.Top( x1 , z1 );
                V3 d = Nrm( new V3( mx * L * .8 , y1 - y0 + sg * L * .035 , mz * L * .8 ) );
                into.Add( new Gem { i = i , cut = new Cut( L , .60 , w , .60 , w , h ) , at = new V3( x , y0 + sg * ( .0025 * pile * c.L + h * .12 ) , zz ) , rel = Frame( d , Nrm( Add( new V3( 0 , sg , 0 ) , d , -sg * d.y ) ) ) , tier = tier , color = color( v ) , set = true } );
            }
        }

        public void Grow()
        {
            double LEN = c.L;
            if ( b.part == Part.Wing ) {
                Between();
                if ( !b.arm ) {
                    int n = r.across;
                    double reach = Min( Min( r.reach , .95 / LEN ) , 3.1 * ( c.lx + c.rx ) / 2 + .14 ) , l = reach;
                    Row( LEN * .09 , n , LEN * reach , r.wide , 3 , 1 , v => Hue( .7 + .3 * Abs( v ) ) , r.splay );
                    for ( int m = 1; m <= r.rows; m++ ) { l *= r.shorter; int at = m; Row( LEN * Max( .02 , .09 - .035 * m ) , Math.Max( 2 , n - m + 1 ) , LEN * l , r.wide * 1.08 , 4 , 1 + m , v => Pale( .22 + .24 * at ) , r.splay ); }
                    Row( LEN * .07 , n , LEN * reach * .9 , r.wide , 4 , 1 , v => Tint( col , Orn( orn , 1 ) , .30 + .2 * Abs( v ) ) , r.splay , 1 , true );
                    // further out it is laid with long narrow ones , closer together toward the tip
                    for ( int m = 0; m < 3; m++ ) { int at = m; Row( LEN * ( .50 + .13 * m ) , 2 , LEN * ( .20 + .03 * m ) , .15 , 4 , 0 , v => Pale( .18 + .10 * at ) , 20 - 3 * m ); }
                }
                else {
                    Row( LEN * .12 , 3 , LEN * .42 , .20 , 4 , 1 , v => Tint( col , Orn( orn , 1 ) , .35 ) , r.splay , 1 , true );
                    Row( LEN * .16 , 2 , LEN * .40 , .20 , 3 , 1 , v => Hue( .55 ) , r.splay );
                    Row( LEN * .50 , 2 , LEN * .38 , .20 , 3 , 0 , v => Hue( .8 ) , r.splay );
                    Row( LEN * .33 , 3 , LEN * .30 , .20 , 4 , 1 , v => Pale( .3 ) , r.splay );
                    Row( LEN * .04 , 2 , LEN * .26 , .22 , 4 , 2 , v => Pale( .5 ) , r.splay );
                }
            }
            // the tail has its own , and so do the back and the neck: they lie from the head toward the tail
            if ( b.part == Part.Tail || b.part == Part.Trail ) {
                double TL = Min( r.reach , 3.1 * ( c.lx + c.rx ) / 2 + .14 );
                Row( LEN * .08 , 3 , LEN * TL , r.wide , 3 , 1 , v => Hue( .7 ) , r.splay );
                Row( LEN * .05 , 2 , LEN * TL * r.shorter , r.wide * 1.1 , 4 , 2 , v => Pale( .4 ) , r.splay );
                for ( int m = 0; m < 3; m++ ) { int at = m; Row( LEN * ( .48 + .14 * m ) , 2 , LEN * .2 , .15 , 4 , 0 , v => Pale( .2 + .1 * at ) , 18 ); }
            }
            if ( b.part == Part.Body ) {
                int n = r.back;
                for ( int m = 0; m < n; m++ ) { int at = m; Row( LEN * ( .90 - .17 * m ) , m == 0 ? 3 : m == n - 1 ? 1 : 4 - m % 2 , LEN * ( .17 + .035 * m ) , .24 , 3 , n - m , v => Hue( .45 + .4 * at / n ) , 20 - 4 * m , -1 ); }
                for ( int m = 0; m < n + 1; m++ ) { int at = m; Row( LEN * ( .96 - .15 * m ) , m < 2 ? 4 : 3 , LEN * .10 , .26 , 4 , n - m + .5 , v => Pale( .25 + .12 * ( at % 2 ) ) , 24 - 3 * m , -1 ); }
            }
            if ( b.part == Part.Neck && LEN > .9 && b.j < k.so.neck.Length - 1 )
                for ( int m = 0; m < 4; m++ ) Row( LEN * ( .92 - .2 * m ) , 1 , LEN * .22 , .13 , 4 , 4 - m , v => Hue( .5 ) , 0 , -1 );
        }

        // ── the ones in between. Each hangs from whatever carries the one before it , and is put away with it
        void Between()
        {
            WingK w = k.wings[b.wing];
            Pose[] P = Poses( w );
            List<Pose> R = P.Where( x => !x.f.arm ).OrderByDescending( x => x.f.rip ).ToList();
            // a wing that is one single feather gets the others it would have had: shorter and shorter ones , swept back from the same place
            if ( R.Count == 1 ) {
                Pose A = R[0];
                double h = A.f.a < 40 ? 1 : .55;
                R.Add( new Pose { f = A.f , so = A.so , j = A.j , L = A.L * .40 , o = A.o + A.M * new V3( .10 * A.L , 0 , .01 * A.L ) , p = A.p + A.N * new V3( .03 * A.L , -.02 * A.L , 0 ) , M = A.M * Turn( 52 * h , 0 , 0 ) , N = A.N * Turn( 13 * h , 0 , 0 ) , lone = true } );
            }
            for ( int n = 0; n < R.Count - 1; n++ ) {
                Pose A = R[n] , Z = R[n + 1];
                int host = A.f.on >= 0 ? A.f.on : A.j;
                if ( host != b.j ) continue;
                Pose H = P[host];
                double far = Min( A.L , Z.L ) * .8 , wa = A.so.front.y + (double)A.so.back.y , wz = Z.so.front.y + (double)Z.so.back.y;
                double gap = ( Add( A.o , A.M.z , far ) - Add( Z.o , Z.M.z , far ) ).Length , wd = ( A.L * wa + Z.L * wz ) / 2;
                int m = (int)Round( Cl( Round( gap / ( wd * .95 ) ) , 1 , Z.lone ? 3 : 4 ) * r.fills ) , all = r.fills < .06f ? 0 : 2 * m + 1;
                for ( int q = 1; q <= all; q++ ) {
                    double t = (double)q / ( all + 1 );
                    bool first = q % 2 == 0 || all == 1 || m == 1 && q == 2;
                    double Lm = Mix( A.L , Z.L , t ) * r.fillsLong * ( first ? 1 : .70 ) * ( 1 - .10 * Sin( PI * t ) );
                    M3 M = Slerp( A.M , Z.M , t ) , N = Slerp( A.N , Z.N , t ) , J = H.M.Back , S = H.N.Back , rel = J * M , rs = S * N;
                    V3 o = Mix( A.o , Z.o , t ) , p = Mix( A.p , Z.p , t );
                    double w1 = Min( .3 , Mix( wa , wz , t ) / 2 * r.fillsWide * ( first ? 1 : .9 ) ) , at = Mix( ( (double)A.so.front.x + A.so.back.x ) / 2 , ( (double)Z.so.front.x + Z.so.back.x ) / 2 , t ) , dn = -.03 - .02 * ( first ? 0 : 1 );
                    into.Add( new Gem { i = i , cut = new Cut( Lm , at + .04 , w1 , at - .04 , w1 , Lm * .07 ) , at = J * ( o - H.o ) + rel * new V3( 0 , dn , 0 ) , rel = rel , goesIn = true , inAt = S * ( p - H.p ) + rs * new V3( 0 , dn , 0 ) , inRel = rs ,
                                        tier = first ? 3 : 4 , color = Tint( Tint( colorOf( A.so ) , colorOf( Z.so ) , t ) , Orn( orn , first ? 1 : 2 ) , first ? .22 : .42 ) , set = true } );
                }
            }
        }

        static M3 Slerp( M3 A , M3 B , double t ) { V3 d = Nrm( Mix( A.z , B.z , t ) ) , y = Mix( A.y , B.y , t ); return Frame( d , Nrm( Add( y , d , -Dot( y , d ) ) ) ); }

        static Pose[] Poses( WingK w )
        {
            Pose[] O = new Pose[w.f.Length];
            for ( int j = 0; j < O.Length; j++ ) {
                FeatherK f = w.f[j];
                Pose x = O[j] = new Pose { f = f , so = w.so.feathers[j] , j = j , L = f.L };
                double e = w.up - w.droop * f.u + f.e;
                if ( f.on >= 0 ) { Pose h = O[f.on]; x.M = h.M * Turn( f.de , 0 , 0 ); x.o = h.o + h.M * f.hangsAt; }
                else { x.M = Frame( Dir( 1 , f.a , e ) , Face( 1 , f.a , e , 0 ) ); x.o = f.root; }
                if ( f.shut ) {
                    V3 d = Dir( 1 , f.sa , f.sp ) , u = new V3( Cos( f.lean * RAD ) , Sin( f.lean * RAD ) , 0 );
                    x.N = Frame( d , Nrm( Add( u , d , -Dot( u , d ) ) ) );
                    x.p = f.on >= 0 ? O[f.on].p + O[f.on].N * f.shutAt : f.sits;
                }
                else { x.N = Frame( Dir( 1 , f.g0 , f.g1 ) , Face( 1 , f.g0 , f.g1 , f.g2 ) ); x.p = f.sits; }
            }
            return O;
        }
    }

    // ── an eye like a peacock's. Stones on stones: a pale kite , a coloured one , a dark one , and the light in it. And lashes , opening from under it
    static void Eye( CrystalKind k , int i , Color col , List<Gem> into )
    {
        Eye G = k.so.eye;
        if ( G.length <= 0f || G.colors.Length < 3 ) return;
        Stone b = k.stones[i];
        Cut   c = b.cut;
        double L = c.L , big = b.part == Part.Wing ? Mix( .72 , 1 , b.f.rip ) : .9 , l = L * G.length * big , z = L * G.at , w = Min( G.wide , .95 * ( c.lx + c.rx ) / 2 * L / l );
        Action<double , double , double , double , double , Color , double , double , double> sit = ( x , at , a , len , wide , color , pile , widest , T ) => {
            double nx = Sin( a * RAD ) , nz = Cos( a * RAD ) , y0 = c.Top( x , at ) , y1 = c.Top( x + nx * len , at + nz * len );
            V3 d = Nrm( new V3( nx * len , y1 - y0 , nz * len ) );
            into.Add( new Gem { i = i , cut = new Cut( len , widest , wide , widest , wide , .10 * T * len ) , at = new V3( x , y0 + pile * .002 * L , at ) , rel = Frame( d , Nrm( Add( V3.up , d , -d.y ) ) ) , tier = 3 , color = color , set = true } );
        };
        for ( int j = 0; j < G.lashes; j++ ) {
            double v = G.lashes < 2 ? 0 : (double)j / ( G.lashes - 1 ) * 2 - 1 , a = v * G.lashesOpen , q = z + l * .42;
            sit( c.Ridge( q / L ) + Sin( a * RAD ) * l * w * .5 , q + Cos( a * RAD ) * l * .22 , a , l * G.lashesLong * ( 1 - .42 * Abs( v ) ) , .13 , Tint( G.colors[0] , col , .12 + .3 * Abs( v ) ) , 0 , .7 , .7 );
        }
        sit( c.Ridge( z / L ) , z , 0 , l , w , G.colors[0] , 2 , .60 , 1 );
        sit( c.Ridge( ( z + l * .20 ) / L ) , z + l * .20 , 0 , l * .64 , w * .98 , G.colors[1] , 3 , .60 , 1 );
        sit( c.Ridge( ( z + l * .34 ) / L ) , z + l * .34 , 0 , l * .38 , w * .98 , G.colors[2] , 4 , .60 , 1 );
        sit( c.Ridge( ( z + l * .50 ) / L ) - l * .03 , z + l * .50 , -24 , l * .13 , .24 , G.colors.Length > 3 ? G.colors[3] : Color.white , 5 , .55 , 1 );
    }

    // ── what hangs from the very tip: short links , and a stone that is widest near its far end
    static void LastDrop( CrystalKind k , int i , Gem tip , List<Gem> into )
    {
        LastDrop G = k.so.lastDrop;
        double l = k.stones[i].cut.L * G.length * Mix( .6 , 1.1 , k.stones[i].f.rip );
        int up = into.IndexOf( tip );
        V3  at = new V3( 0 , 0 , tip.cut.L * .96 );
        for ( int j = 0; j < G.links; j++ ) {
            double q = l * .34;
            into.Add( new Gem { i = i , up = up , at = at , cut = new Cut( q , .5 , .17 , .5 , .17 , q * .2 ) , rel = Turn( 0 , -14 , 0 ) , tier = 4 , color = Tint( G.color , Color.white , .25 ) , hangs = 1 } );
            up = into.Count - 1;
            at = new V3( 0 , 0 , q * .97 );
        }
        into.Add( new Gem { i = i , up = up , at = at , cut = new Cut( l , .70 , .24 , .70 , .24 , l * .24 ) , rel = Turn( 0 , -6 , 0 ) , tier = 4 , color = G.color , hangs = 2 } );
    }
}
}
