using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// One loose crystal of any cut: where its root is , which way it points , which way is its top.
public struct Piece { public V3 p , d , u; public double L , W , H; public Cutting cut; public Color c; public bool fine; public int nth; }

// Somewhere to be that is not the ground. Any bird can sit on a branch , hang under one or under a roof , or hold on to a trunk.
// What it holds on to is crystal too. It comes up stone by stone while the bird is still on its way , and gives when it is landed on.
public class CrystalTree
{
    // high: how high over where the bird thinks the ground is. low: how far under that the real ground lies. top: where the thing itself is
    public struct Place { public double high , low , top; public Place( double h , double l , double t ) { high = h; low = l; top = t; } }
    public static readonly Place[] AT = { new Place( 0 , 0 , 0 ) , new Place( 0 , 0 , 0 ) , new Place( 0 , 3.1 , 0 ) , new Place( 2.6 , 1.5 , -.26 ) , new Place( 2.2 , 1.6 , 0 ) , new Place( 2.9 , 1.5 , 0 ) };      // ground , water , branch , under , trunk , roof
    public static bool Off( Perch k ) { return k != Perch.OnTheGround && k != Perch.OnTheWater; }

    public class Limb { public Piece s; public double t , L , give , ph; public bool leaf; public V3 p0 , d0; }

    public readonly Perch  k;
    public V3              c;                       // the place itself
    public readonly V3     f , r;                   // which way whoever comes will face , and to the right of that
    public readonly double yaw;
    public readonly Limb[] limbs;
    public readonly Spring b = new Spring( 13 , .16 );
    public readonly bool   real;                    // a tree that stands there already ( CrystalBirdTree ): only the place to hold on to is ours , and nothing is drawn
    public double t , gone , floor;                 // how old. How much of it has gone again , 1 all of it. floor: how high its birds' ground is in the real world
    readonly List<Limb> _new = new List<Limb>();
    readonly int _sd; readonly Color _ink;

    static double Wob( double a , double b1 ) { double x = Sin( a * 127.1 + b1 * 311.7 ) * 43758.5; return x - Floor( x ); }
    double R( double i ) { return Wob( _sd , i ); }
    static Color Tint( Color a , Color b , double k ) { return Color.Lerp( a , b , (float)k ); }
    static Color Hex( int h ) { return new Color( ( h >> 16 & 255 ) / 255f , ( h >> 8 & 255 ) / 255f , ( h & 255 ) / 255f ); }
    static readonly Color WOOD = Hex( 0x8a5a3c ) , WARM = Hex( 0xf0c890 ) , GREEN = Hex( 0x4f9a5a ) , PALE = Hex( 0xf1dcbc ) , YOUNG = Hex( 0xa8d078 ) , DEEP = Hex( 0x2f6f5a );

    V3 At( double a , double b1 , double y ) { return new V3( c.x + f.x * a + r.x * b1 , y , c.z + f.z * a + r.z * b1 ); }
    Color Bark( int i ) { return Tint( Tint( WOOD , _ink , .18 ) , WARM , .06 + .10 * ( i % 3 ) ); }
    Color Leaf( int i ) { return Tint( Tint( GREEN , PALE , .2 ) , i % 3 != 0 ? YOUNG : DEEP , .12 + .2 * R( i + 50 ) ); }
    void Put( Cutting cut , V3 p , V3 d , V3 u , double L , double W , double H , Color col , double when , double long1 , double give , bool leaf = false , double ph = 0 )
    {
        _new.Add( new Limb { s = new Piece { cut = cut , p = p , d = Nrm( d ) , u = u , L = L , W = W , H = H , c = col } , t = when , L = long1 , give = give , leaf = leaf , ph = ph } );
    }
    void Branch( V3 p , V3 e , double w , int i , double give = 0 , Cutting cut = Cutting.Long ) { V3 d = e - p; double L = d.Length; Put( cut , p , d , Abs( d.y ) > L * .8 ? f : V3.up , L * 1.12 , w , w * .62 , Bark( i ) , .1 * i , L * 1.12 , give ); }
    void Leaves( V3 p , int n , int i0 , double when , double k1 = 1 , double give = 0 )
    {
        for ( int j = 0; j < n; j++ ) {
            double a = (double)j / n * TAU + R( i0 + j ) * 1.4 , e = .25 + .7 * R( i0 + j + 9 ) , L = ( .62 + .42 * R( i0 + j + 3 ) ) * k1;
            Put( Cutting.Petal , p , new V3( Cos( a ) * Cos( e ) , Sin( e ) , Sin( a ) * Cos( e ) ) , V3.up , L , L * .46 , L * .10 , Leaf( i0 + j ) , when + .06 * j , L , give , true , i0 + j * 2.1 );
        }
    }

    public CrystalTree( Perch k , V3 c , double yaw , double floor ) { this.k = k; this.c = c; this.yaw = yaw; this.floor = floor; f = Fwd( yaw ); r = Fwd( yaw + 90 ); real = true; limbs = new Limb[0]; }

    // dig: how deep it goes into the ground , more where that is steep
    public CrystalTree( CrystalBirdSO q , Perch k , V3 c , double yaw , double dig )
    {
        this.k = k; this.c = c; this.yaw = yaw; f = Fwd( yaw ); r = Fwd( yaw + 90 ); _ink = q.lines;
        _sd = (int)Floor( c.x * 7 + c.z * 13 );
        double G = -AT[(int)k].low , y0 = AT[(int)k].high , D = G - dig;
        if ( k == Perch.UnderARoof ) {              // a roof of three slabs , on two crooked posts behind it
            double y = y0 + .17;
            Slab( 0 , 0 , 2.0 , 2.5 , y , 0 ); Slab( -.5 , -2.1 , 1.7 , 2.1 , y , 1 ); Slab( .45 , 2.15 , 1.8 , 2.2 , y , 2 );
            Branch( At( 1.0 + .15 , -2.5 , D ) , At( 1.0 , -2.5 , y ) , .34 , 3 , 0 , Cutting.Bar ); Branch( At( 1.1 + .15 , 2.7 , D ) , At( 1.1 , 2.7 , y ) , .34 , 4 , 0 , Cutting.Bar );
            Branch( At( 1.0 , -2.5 , y - 1.1 ) , At( .9 , -1.2 , y ) , .18 , 5 ); Branch( At( 1.1 , 2.7 , y - 1.2 ) , At( .9 , 1.5 , y ) , .18 , 6 );
            Leaves( At( -.6 , -2.4 , y + .15 ) , 4 , 10 , .6 , .8 ); Leaves( At( .5 , 2.3 , y + .2 ) , 5 , 20 , .7 );
        }
        else if ( k == Perch.OnATrunk ) {
            double[] Y = { D , G + 2.1 , G + 4.3 , G + 6.4 } , X = { 0 , .05 , -.03 , .10 };
            for ( int i = 0; i < 3; i++ ) Branch( At( 0 , X[i] , Y[i] ) , At( .02 * i , X[i + 1] , Y[i + 1] + .25 ) , i > 0 ? .80 - .10 * i : .66 , i , 0 , i > 0 ? Cutting.Long : Cutting.Bar );
            double top = Y[3];
            Branch( At( .1 , .05 , top - 1.7 ) , At( 1.3 , 1.35 , top + .1 ) , .30 , 3 ); Branch( At( .1 , -.05 , top - 1.0 ) , At( .9 , -1.3 , top + .6 ) , .26 , 4 ); Branch( At( 0 , .1 , top - .2 ) , At( -.1 , .5 , top + 1.5 ) , .30 , 5 );
            Leaves( At( 1.3 , 1.35 , top + .1 ) , 5 , 10 , .5 ); Leaves( At( .9 , -1.3 , top + .6 ) , 5 , 20 , .6 ); Leaves( At( -.1 , .5 , top + 1.4 ) , 6 , 30 , .7 , 1.15 );
        }
        else {
            double tx = 2.5 + .5 * R( 2 ) , h = y0 - .11;
            Branch( At( .12 , tx , D ) , At( .05 , tx - .10 , h - .9 ) , .46 , 0 , 0 , Cutting.Bar ); Branch( At( .05 , tx - .10 , h - 1.15 ) , At( .0 , tx - .05 , h + 1.5 ) , .46 , 1 );
            // the one it sits on , in two lengths , a little crooked
            Branch( At( 0 , tx - .05 , h - .34 ) , At( 0 , .95 , h - .01 ) , .28 , 2 , .35 ); Branch( At( 0 , 1.15 , h - .03 ) , At( -.03 , -1.25 , h + .03 ) , .23 , 3 , 1 ); Branch( At( -.02 , -1.05 , h ) , At( .18 , -2.05 , h + .42 ) , .15 , 4 , 1.25 );
            Branch( At( 0 , tx , h + 1.3 ) , At( -.5 , tx - 1.2 , h + 2.5 ) , .26 , 4 ); Branch( At( 0 , tx , h + 1.2 ) , At( .6 , tx + .9 , h + 2.3 ) , .24 , 5 );
            Leaves( At( .18 , -2.05 , h + .42 ) , 4 , 10 , .55 , .8 , 1.4 ); Leaves( At( -.5 , tx - 1.2 , h + 2.4 ) , 5 , 20 , .6 ); Leaves( At( .6 , tx + .9 , h + 2.2 ) , 5 , 30 , .7 , 1.1 ); Leaves( At( 0 , tx - 1.0 , h - .1 ) , 2 , 40 , .5 , .6 , .35 );
        }
        limbs = _new.ToArray();
        foreach ( Limb x in limbs ) { x.p0 = x.s.p; x.d0 = x.s.d; x.s.L = 0; }
    }
    void Slab( double a , double b1 , double l , double w , double y , int i ) { double L = l * 1.5; Put( Cutting.Gem , At( a - L * .5 , b1 , y + .05 * i ) , f , V3.up , L , w , .17 , Bark( i ) , .12 + .14 * i , L , 0 ); }

    public void Grow( double clock )
    {
        t += H; b.To( 0 ); double s = b.x;
        foreach ( Limb x in limbs ) {
            double u = Cl( ( t - x.t ) / .55 ) , k1 = u <= 0 ? 0 : 1 + 2.2 * ( u - 1 ) * ( u - 1 ) * ( u - 1 ) + 1.2 * ( u - 1 ) * ( u - 1 );
            x.s.L = k1 < .02 ? 0 : x.L * Max( .01 , k1 ) * ( 1 - Sm( 0 , 1 , gone ) );
            double w = x.leaf ? .05 * Sin( clock * 1.7 + x.ph ) + .9 * s * Sin( x.ph ) + .012 * b.v * Cos( x.ph * 3 ) : 0;
            x.s.p = new V3( x.p0.x , x.p0.y + s * x.give , x.p0.z ); if ( x.leaf ) x.s.d = Nrm( x.d0 + new V3( w , w * .6 - s * .4 , w * .7 ) );
        }
    }
}

// How a shape sits there. A bird holds on with its feet , a palm tree by its root wherever that is , a lantern by its top , a moth lies flat against it.
public class Seat
{
    public Hold  hold; public Perch k;
    public V3    w;                                 // how it is turned , as one arrow
    public V3    o;                                 // where its middle goes from the place it holds on to: aside , up , back
    public bool  turns; public V3 q , c;            // and the point it turns about , seen from the ground and from the bird
    public bool  loose;                             // not the way it was made for: what is loose goes where its weight takes it
    public bool[] free , root;                      // which of its crystals that is. And which ones it stands on , that come together there

    struct Bone { public V3 a , b , d , q0 , q1; public double L , big; public bool head; }

    // which way round something is turned from one to the other , as an arrow
    public static V3 Between( M3 B )
    {
        double t = Cl( ( B.x.x + B.y.y + B.z.z - 1 ) / 2 , -1 , 1 ) , a = System.Math.Acos( t ); if ( a < 1e-5 ) return V3.zero;
        V3 v = new V3( B.y.z - B.z.y , B.z.x - B.x.z , B.x.y - B.y.x ); double l = v.Length;
        if ( l < 1e-4 ) { V3 x = new V3( Sqrt( Max( 0 , ( B.x.x + 1 ) / 2 ) ) , Sqrt( Max( 0 , ( B.y.y + 1 ) / 2 ) ) , Sqrt( Max( 0 , ( B.z.z + 1 ) / 2 ) ) ); if ( B.y.x + B.x.y < 0 ) x.y *= -1; if ( B.z.x + B.x.z < 0 ) x.z *= -1; return Nrm( x ) * a; }
        return v * ( a / l );
    }
    public static M3 Turned( V3 w ) { return new M3( CrystalFigure.Spin( w , new V3( 1 , 0 , 0 ) ) , CrystalFigure.Spin( w , V3.up ) , CrystalFigure.Spin( w , new V3( 0 , 0 , 1 ) ) ); }

    public Seat( CrystalBirdSO so , CrystalFigure f , Perch k )
    {
        this.k = k; hold = so.holdsOn; Figure fo = so.figure; Perch own = fo.restsLike;
        M3 A = f != null ? Rot( 0 , fo.pitch , fo.roll ) : M3.one; double st = so.ground.stands , lift = so.ground.height;
        bool low1 = CrystalTree.Off( k ) && k != Perch.OnABranch , home = f != null && ( k == own || own == Perch.UnderABranch && k == Perch.UnderARoof ) , trunk = k == Perch.OnATrunk , roof = k == Perch.UnderARoof;
        loose = !( home && k != Perch.OnABranch );
        M3 M = A;
        if ( home || !low1 ) { if ( f != null && own == Perch.UnderABranch && !low1 && fo.roll != 0 ) M = Rot( 0 , fo.pitch , 0 ); }
        else if ( trunk ) M = hold == Hold.ByItsFeet ? Rot( 0 , 78 - st , 0 ) : hold == Hold.FlatAgainstIt ? Rot( 0 , 86 - st , 0 ) * ( f != null && Abs( fo.pitch ) < 46 ? A : M3.one ) : hold == Hold.ByItsRoot ? Rot( 0 , 50 - st * .6 , 0 ) * A : A;
        else M = hold == Hold.ByItsFeet ? Rot( 0 , -78 - st , 0 ) : hold == Hold.ByItsTop ? A : Rot( 0 , -st , 180 ) * ( roof && hold == Hold.FlatAgainstIt && own == Perch.OnATrunk ? M3.one : A );
        w = Between( M );
        double top0 = CrystalTree.AT[(int)k].top;
        if ( f != null ) {
            // the crystals that hold it together stay as they are. Which those are depends on what it is
            Bone[] O = f.all.Select( ( e , i ) => { V3 a = A * e.p1 , d = A * e.d1; return new Bone { a = a , b = Add( a , d , e.L ) , d = d , L = e.L , big = e.L * e.W * e.H * ( e.side != 0 ? 0 : 1 ) , head = e.head , q0 = M * e.p1 , q1 = M * Add( e.p1 , e.d1 , e.L ) }; } ).ToArray();
            double lo = 9 , hi = -9; int big = 0; for ( int i = 0; i < O.Length; i++ ) { lo = Min( lo , Min( O[i].a.y , O[i].b.y ) ); hi = Max( hi , Max( O[i].a.y , O[i].b.y ) ); if ( O[i].big > O[big].big ) big = i; }
            double tall = hi - lo;
            free = O.Select( ( x , i ) => hold == Hold.ByItsRoot ? x.d.y < .05 && Min( x.a.y , x.b.y ) > lo + .22 * tall : hold == Hold.ByItsTop ? false : !( i == big || x.head ) ).ToArray();
            root = hold == Hold.ByItsRoot && !roof ? O.Select( x => x.a.y < lo + .14 * Max( 1 , tall * .6 ) && x.L > .45 * tall ).ToArray() : null; if ( root != null && root.Count( x => x ) < 4 ) root = null;
            if ( !CrystalTree.Off( k ) ) free = root = null;
            // where its own places are , once it is turned that way
            Bone[] T = O.Where( ( x , i ) => free == null || !free[i] ).ToArray(); double top = -9 , fz = -9; foreach ( Bone x in T ) { top = Max( top , Max( x.q0.y , x.q1.y ) ); fz = Max( fz , Max( x.q0.z , x.q1.z ) ); }
            if ( home && low1 ) {
                double z = -9; foreach ( Bone x in O ) z = Max( z , Max( x.q0.z , x.q1.z ) );
                o = trunk ? ( fo.offTheTrunk == 0 ? new V3( 0 , -lift , -( Min( .8 , z ) * .8 + .36 ) ) : new V3( 0 , 0 , -fo.offTheTrunk ) ) : new V3( 0 , roof ? .12 : 0 , 0 );
            }
            else if ( trunk ) {
                if ( hold == Hold.ByItsRoot ) { double y = 9; V3 L0 = V3.zero; foreach ( Bone x in O ) { if ( x.a.y < y + 1e-6 ) { y = x.a.y; L0 = x.q0; } if ( x.b.y < y + 1e-6 ) { y = x.b.y; L0 = x.q1; } } o = new V3( -L0.x , -L0.y - lift , -.30 - L0.z ); }
                else o = new V3( 0 , hold == Hold.ByItsTop ? .9 - top - lift : -lift , -( Min( hold == Hold.FlatAgainstIt ? .5 : 1.2 , fz ) + .34 ) );
            }
            else if ( low1 ) {
                if ( hold == Hold.ByItsFeet ) { V3 e = O[big].q0.y > O[big].q1.y ? O[big].q0 : O[big].q1; o = new V3( 0 , -e.y - .16 - lift + top0 , -e.z ); }        // from the back end of its body , with a little air for the feet
                else { V3 e = hold == Hold.FlatAgainstIt ? ( O[big].q0 + O[big].q1 ) * .5 : Edge( T , top ); o = new V3( -e.x , -top - lift + top0 + ( hold == Hold.FlatAgainstIt ? -.12 : .03 ) , -e.z ); }
            }
            else {
                double l = 9; foreach ( Bone x in O ) l = Min( l , Min( x.q0.y , x.q1.y ) );
                o = new V3( 0 , k == own ? 0 : -l - lift , 0 );
                if ( k == Perch.OnABranch && hold == Hold.ByItsRoot ) { V3 e = Edge( T , l ); o = new V3( -e.x , o.y , -e.z ); q = new V3( e.x , l , e.z ); turns = true; }
            }
            // it swings about the place it holds on to
            if ( low1 ) { if ( trunk ) { q = new V3( -o.x , hold == Hold.ByItsRoot && !home ? -o.y - lift : 0 , -o.z - .34 ); turns = true; } else if ( !home ) { q = new V3( -o.x , -o.y - lift + top0 , -o.z ); turns = true; } }
        }
        else if ( low1 ) {                          // it has legs: they reach up , or in
            Feet F = so.feet; Body B = so.body; M3 S = Rot( 0 , st , 0 ) * M; V3 hip = S * new V3( 0 , F.hipUp , F.hipForward ); double l = hold == Hold.ByItsRoot ? F.length * .86 : .14;
            if ( !trunk && hold != Hold.ByItsRoot ) hip = S * new V3( B.at.x , B.at.y , B.at.z - (double)B.length * B.balance );
            if ( !trunk ) { q = new V3( 0 , l + hip.y , hip.z ); turns = true; }
            o = trunk ? new V3( 0 , 0 , -( hold == Hold.ByItsRoot ? .34 + hip.z + l * .6 : .62 + .35 * F.length ) ) : new V3( 0 , top0 - l - hip.y - lift , -hip.z );
        }
        if ( turns ) c = M.Back * q;
    }
    static V3 Edge( Bone[] T , double y ) { int n = 0; V3 c = V3.zero; foreach ( Bone x in T ) { if ( Abs( x.q0.y - y ) < .10 ) { c = c + x.q0; n++; } if ( Abs( x.q1.y - y ) < .10 ) { c = c + x.q1; n++; } } return n > 0 ? c * ( 1.0 / n ) : V3.zero; }
}
}
