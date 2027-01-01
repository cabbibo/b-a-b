using System;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Being on something that is not the ground. The bird still thinks it comes down on the ground: that is lifted for it , up to the branch or up under the roof ,
// and it is turned , on top of however it leans , to the way its shape holds on there. What is loose on it hangs from then on.
public partial class CrystalBird
{
    public CrystalTree tree;                        // the one it is on its way to , or on
    public double raised;                           // how much higher it is than it thinks
    readonly Spring pk = new Spring( 6.5 , .72 );   // how much it has hold of it
    double  round1;
    double? gripAt;

    // where it comes down. On the ground and on the water it is an ordinary bird
    public bool Perched { get { return InTrees( q ); } }
    CrystalTree.Place Its { get { return CrystalTree.AT[(int)q.sits]; } }

    // round and round a place it can't turn tight enough for: it picks another , straight ahead
    bool Again()
    {
        CrystalMind m = mind;
        if ( down || m.spot == null || m.set < .55 ) { round1 = 0; return false; }
        // a real tree can't come to the bird: it gets the time to fly there , and then to try longer
        bool to = tree != null && tree.real;
        if ( to && ( tree.c - p ).Flat > 14 ) return false;
        if ( ( round1 += H ) < ( to ? 13 : 6.5 ) ) return false;
        notThat = to ? tree : null;
        round1 = 0; m.spot.p = Add( p.OnGround , Fwd( head ) , Min( 9 , 3.5 + s0 * .55 ) ); falling = null; return true;
    }

    // the nearest place in a real tree that nobody else in the flock has. On a trunk , rather one on this side of it
    CrystalTree notThat;                            // the one it just gave up on
    CrystalTree Real( V3 a )
    {
        CrystalTree to = null; double best = 1e9;
        foreach ( CrystalTree x in S.real ) {
            if ( x.k != q.sits ) continue;
            double d = ( x.c - a ).Flat + ( x.k == Perch.OnATrunk ? .12 * Abs( Wrap( YawTo( x.c - p ) - x.yaw ) ) : 0 ) + ( x == notThat ? 60 : 0 ); if ( d >= best ) continue;
            bool taken = false; foreach ( CrystalBird b in S.birds ) if ( b != this && b.tree == x ) taken = true;
            if ( !taken ) { best = d; to = x; }
        }
        return to;
    }
    // it is in one already , from the start
    public void StartIn( CrystalTree x )
    {
        tree = x; head = yaw = x.yaw; V3 at = Add( Add( x.c , Fwd( head ) , kind.seat.o.z ) , Fwd( head + 90 ) , kind.seat.o.x ); p = before = new V3( at.x , p.y , at.z );
        floor = floorWas = top = under = x.floor; air = x.floor - Its.low * S.size; aloft = 0; pk.x = 1; nearly = 1;
    }
    public void StartInATree() { if ( !down || !Perched || Busy ) return; CrystalTree x = Real( p ); if ( x != null ) StartIn( x ); else if ( S.onlyReal ) GoFly( 4 ); }

    // the last of the way to a real tree. The longer it goes round , the more it is helped
    void Closer()
    {
        if ( down || mind.spot == null || mind.set < .55 || tree == null || !tree.real ) return;
        V3 d = ( tree.c - p ).OnGround; double l = d.Flat , k = Sm( 1.5 , 7 , round1 ) * Sm( 14 , 8 , l ); if ( k <= 0 || l < .05 ) return;
        p = Add( p , d , Min( Ease( 1.6 * k ) , 4 * H / l ) );
        if ( l > 1.2 ) { double e = Wrap( YawTo( d ) - head ) * Ease( 2.4 * k ); head += e; mind.psi += Wrap( YawTo( d ) - mind.psi ) * Ease( 3 * k ); }
    }
    // it came down beside it: there is only air there , so up again
    bool Short() { if ( !Perched || Busy || tree == null || !tree.real || ( tree.c - p ).Flat <= 2.6 ) return false; p.y = lift + .15; vy = Max( vy , 1.4 ); falling = null; return true; }

    double nearly;
    void GoesToIt( bool fresh )
    {
        CrystalMind m = mind; Perch k = q.sits;
        if ( S.onlyReal && !down && tree != null && !tree.real ) tree = null;
        // the tree is there before it is needed
        if ( !down && m.spot != null && falling == null ) {
            V3 a = m.spot.p; double far = tree != null ? ( tree.c - a ).Flat : 99;
            if ( tree == null || tree.k != k || far > 9 ) {
                CrystalTree old = Real( a ); double best = 13;
                if ( !fresh && old == null && !S.onlyReal ) foreach ( CrystalTree x in S.trees ) { double d = ( x.c - a ).Flat; if ( x.k != k || d >= best || x.gone > 0 ) continue; bool taken = false; foreach ( CrystalBird b in S.birds ) if ( b != this && b.tree == x ) taken = true; if ( !taken ) { best = d; old = x; } }
                if ( old != null ) { tree = old; m.spot.p = new V3( old.c.x , a.y , old.c.z ); }
                else if ( S.onlyReal ) { tree = null; m.spot = null; m.set = Min( m.set , .1 ); }       // all taken: it flies on
                else {
                    // trees leave each other room
                    foreach ( CrystalTree x in S.trees ) { if ( x.gone > 0 ) continue; V3 e = a - x.c; double l = e.Flat; if ( l == 0 ) l = .01; if ( l < 5.6 ) a = new V3( x.c.x + e.x / l * 5.6 , a.y , x.c.z + e.z / l * 5.6 ); }
                    m.spot.p = a; tree = S.Plant( q , k , a.OnGround , YawTo( a - p ) );
                }
            }
            else m.spot.p = new V3( tree.c.x , a.y , tree.c.z );
            Closer();
        }
        bool none = down && ( tree == null || tree.k != k || ( tree.c - p ).Flat > 3 );
        if ( down && S.onlyReal && ( none || !tree.real ) ) { if ( flyFor <= 0 ) GoFly( 4 ); if ( none ) { tree = null; nearly = 0; return; } }
        else if ( none ) tree = S.Plant( q , k , Add( p.OnGround , Fwd( head ) , -kind.seat.o.z ) , head );
        double hh = p.y - lift;
        nearly = down ? 1 : tree != null && ( falling != null || want != null && want.land > .55 && want.D < 3.2 ) ? Sm( 2.8 , .3 , hh ) * Sm( 4.2 , 2.6 , ( tree.c - p ).Flat ) : 0;
        if ( tree != null && nearly > 0 ) {
            double s = Wrap( head - tree.yaw ) , y = k == Perch.OnATrunk && !tree.real ? ( down ? gripAt ?? head : head ) : Abs( s ) < 90 || k == Perch.OnATrunk ? tree.yaw : tree.yaw + 180;
            if ( down ) { if ( gripAt == null ) gripAt = head; head += Wrap( y - head ) * Ease( 5 ); r *= 1 - Ease( 9 ); } else gripAt = null;
            V3 w = kind.seat.o; double back = -w.z + ( k == Perch.UnderABranch || k == Perch.UnderARoof ? 1.5 * Sm( .05 , 1.3 , hh ) : 0 ) , e = Ease( down ? 9 : 5 * nearly );
            V3 to = Add( Add( tree.c , Fwd( head ) , -back ) , Fwd( head + 90 ) , down ? w.x : 0 );
            p = new V3( p.x + ( to.x - p.x ) * e , p.y , p.z + ( to.z - p.z ) * e );
        }
        if ( down ) {
            gv = new V3( 0 , gv.y , 0 ); stroll = null; way3 = null; run = 0; hops = 0; m.step = 0; if ( k != Perch.OnABranch ) tuckIn = 1;
            int i = S.birds.IndexOf( this ); if ( k == Perch.OnABranch && i < S.food.Count && S.food[i].left > 0 ) S.food[i].p = Add( tree.c.OnGround , tree.r , .42 );
        }
    }
    // up under it , or out from it: the last of the way is not the ground's
    void HasIt()
    {
        pk.w = down ? 7.5 : nearly > 0 ? 6 : 4.2; pk.To( down ? 1 : nearly );
        raised = Its.high * pk.x + ( down && ( q.sits == Perch.UnderABranch || q.sits == Perch.UnderARoof ) ? -.5 : 0 ) * pk.x;
    }
    void TouchOnIt( double h1 ) { if ( !Perched || tree == null ) return; notThat = null; run = 0; hops = 0; tree.b.v -= Cl( h1 , .6 , 4 ) * .55 + .35; gripAt = head; }

    // how it sits is on top of how it leans
    void HoldOn()
    {
        Seat s = kind.seat; double j = fig != null ? sk.x : pk.x; bool on = Perched;
        if ( Abs( j ) > 1e-4 && s.w.Length > 1e-6 && ( fig != null || on ) ) R = R * Seat.Turned( s.w * j );
        if ( s.turns && on && j > 1e-4 ) o = Add( o , Rot( yaw , 0 , 0 ) * s.q - R * s.c , Cl( j ) * Cl( pk.x ) );
        double y = s.o.y * j; if ( on ) y += ( Its.high + ( tree != null && down ? tree.b.x : 0 ) ) * pk.x;
        o.y += y;
    }

    // ── what is loose hangs. In the order they hang; each keeps its place on the one it is on
    class Loose { public V3 p , d , u , tp , td , tu; public M3 f; public double L; public Loose on; public bool by , free , root , neck , to; public int i; }
    double[][] sag = new double[0][]; bool sags;    // for each stone: how far it has swung from the way it was drawn , and how fast it goes

    // where a crystal's own weight takes it , on that surface. d: which way it points , at: its root , Y: how high the surface is , N: out from the trunk , c: the middle of what it holds on to
    static V3 Fall( Seat s , V3 d , V3 at , double L , double Y , V3 N , V3 c , bool neck )
    {
        if ( s.k == Perch.OnATrunk ) {
            double x = d.x * N.z - d.z * N.x , w = Dot( d , N ) , y = d.y , w1;
            if ( s.hold == Hold.ByItsRoot ) { w1 = Max( w , .10 ); y -= .42; } else if ( s.hold == Hold.FlatAgainstIt ) w1 = Min( w , .05 ) - .42 * Abs( x ); else { w1 = ( w > .10 ? .10 + ( w - .10 ) * .22 : Max( w , .02 ) ) - .18 * Abs( x ); y -= .30; }
            return Nrm( new V3( N.x * w1 + N.z * x , y , N.z * w1 - N.x * x ) );
        }
        if ( s.k == Perch.OnABranch ) { double a = Dot( Add( at , d , L * .8 ) - c , N ) , over1 = at.y + d.y * L - Y , m = Sm( .25 , 1.1 , Abs( a ) ) * Sm( .7 , .12 , over1 ); return m > 0 ? Nrm( new V3( d.x , d.y - 1.25 * m , d.z ) ) : d; }
        double y0 = ( Y - .07 - at.y ) / L;
        if ( s.hold == Hold.ByItsRoot ) return Nrm( new V3( d.x , Min( -Abs( d.y ) - .22 , y0 ) , d.z ) );
        if ( s.hold == Hold.FlatAgainstIt ) return Nrm( new V3( d.x , Min( d.y , y0 ) - ( s.k == Perch.UnderARoof ? .14 : .55 ) , d.z ) );
        // folded wings may lie up along it as long as there is room for them. What is longer hangs down , behind
        double t = neck ? 1 : Max( Sm( .66 , .56 , y0 ) , Sm( .82 , .74 , d.y ) ); if ( t <= 0 && d.y <= y0 || d.y < -.93 ) return d;
        double y2 = Mix( Min( d.y , y0 ) , Min( -.86 , d.y ) , t ) , vx = d.x + N.x * .42 * t , vz = d.z + N.z * .42 * t , l = Hyp( vx , vz ) , rr = Sqrt( Max( 0 , 1 - y2 * y2 ) ); if ( l == 0 ) l = 1;
        return new V3( vx / l * rr , y2 , vz / l * rr );
    }

    void Drape( Loose[] A , int[] order , double j )
    {
        Seat s = kind.seat; Perch k = q.sits; j = Perched && s.loose && tree != null ? Cl( j ) : 0;
        if ( j < .01 && !sags ) return;
        if ( sag.Length != A.Length ) { sag = new double[A.Length][]; for ( int i = 0; i < sag.Length; i++ ) sag[i] = new double[6]; }
        sags = false; V3 c = tree != null ? tree.c : p , N = Fwd( head + 180 ); double Y = j != 0 ? Its.high * pk.x + tree.b.x + Its.top : 0;
        foreach ( Loose x in A ) x.f = Frame( x.d , x.u );
        for ( int n = 0; n < A.Length; n++ ) {
            Loose x = A[order != null ? order[n] : n] , h = x.on; V3 at = x.p , d = x.d , u1 = x.u;
            if ( h != null && h.to ) { V3 e = x.by ? Add( x.p , x.d , x.L ) : x.p; at = h.tp + Frame( h.td , h.tu ) * ( h.f.Back * ( e - h.p ) ); }
            else if ( x.root && !x.by ) {
                V3 z = ( at - c ).OnGround; double a = Dot( z , N ) , b = z.x * N.z - z.z * N.x;
                if ( k == Perch.OnATrunk ) { double l = Hyp( a , b ) , w = .36; if ( l == 0 ) l = 1; if ( l > w ) { double an = Math.Atan2( b , Max( a , .02 ) ) * .8; at = Mix( x.p , new V3( c.x + N.x * Cos( an ) * w + N.z * Sin( an ) * w , at.y , c.z + N.z * Cos( an ) * w - N.x * Sin( an ) * w ) , j ); } }
                else if ( Abs( a ) > .12 ) at = Add( at , N , ( ( a < 0 ? -1 : 1 ) * .12 - a ) * j );
            }
            if ( x.free ) {                         // it swings to where it hangs , and past it
                double[] m = sag[x.i]; V3 t = V3.zero;
                if ( j > .01 ) {
                    V3 g = Nrm( Mix( d , Fall( s , d , x.by ? Add( at , d , -x.L ) : at , x.L , Y , N , c , x.neck ) , j ) ) , a = Cross( d , g ); double l = a.Length , an = Math.Atan2( l , Dot( d , g ) );
                    t = l > 1e-5 ? a * ( an / l ) : new V3( m[0] , m[1] , m[2] ) * ( an > 1 ? 1 : 0 ); if ( an > 2.1 && t.x * m[0] + t.y * m[1] + t.z * m[2] < 0 ) t = t * ( 1 - TAU / an );
                }
                double o1 = 8.5 / ( .62 + .38 * x.L );
                m[3] += ( ( t.x - m[0] ) * o1 * o1 - 2 * .46 * o1 * m[3] ) * H; m[0] += m[3] * H; m[4] += ( ( t.y - m[1] ) * o1 * o1 - 2 * .46 * o1 * m[4] ) * H; m[1] += m[4] * H; m[5] += ( ( t.z - m[2] ) * o1 * o1 - 2 * .46 * o1 * m[5] ) * H; m[2] += m[5] * H;
                V3 w1 = new V3( m[0] , m[1] , m[2] ); if ( w1.Length > 2e-3 || t.Length > 0 ) sags = true; d = CrystalFigure.Spin( w1 , d ); u1 = CrystalFigure.Spin( w1 , u1 );
            }
            if ( x.by ) at = Add( at , d , -x.L );
            x.tp = at; x.td = d; x.tu = u1; x.to = true;
        }
    }

    // the few stones of one that has wings and feet
    Loose[] loose2; int[] order2;
    void DrapeStones()
    {
        bool on = Perched; if ( !on && !sags ) return;
        Perch k = q.sits; Seat s = kind.seat; int n = B.Length;
        if ( loose2 == null || loose2.Length != n ) {
            loose2 = new Loose[n]; for ( int i = 0; i < n; i++ ) loose2[i] = new Loose { i = i };
            var l = new System.Collections.Generic.List<int>(); var done = new bool[n]; Action<int> go = null; go = i => { if ( done[i] ) return; done[i] = true; int h = Holds( i ); if ( h >= 0 ) go( h ); l.Add( i ); };
            for ( int i = 0; i < n; i++ ) go( i ); order2 = l.ToArray();
        }
        bool plant = s.hold == Hold.ByItsRoot;
        for ( int i = 0; i < n; i++ ) {
            Loose x = loose2[i]; Now b = B[i]; Stone t = kind.stones[i]; int h = Holds( i ); Part a = t.part; x.p = b.o; x.d = b.d; x.u = b.u; x.L = t.cut.L; x.neck = a == Part.Neck; x.on = h >= 0 ? loose2[h] : null; x.to = false;
            x.free = a == Part.Tail || a == Part.Trail || !plant && ( a == Part.Wing || a == Part.Neck && k != Perch.OnABranch && k != Perch.OnATrunk );
        }
        Drape( loose2 , order2 , pk.x );
        if ( loose2[0].to ) for ( int i = 0; i < n; i++ ) { Now b = B[i]; b.o = loose2[i].tp; b.d = loose2[i].td; b.u = loose2[i].tu; }
        // and its legs go to what it holds on to
        if ( !on || k == Perch.OnABranch || tree == null || pk.x <= .01 ) return;
        double j = Cl( pk.x ) , Y = Its.high * pk.x + Its.top; Feet f = q.feet; V3 N = Fwd( head + 180 ) , rt = Right() , c = tree.c;
        for ( int i = 0; i < n; i++ ) {
            Stone t = kind.stones[i]; if ( t.part != Part.Foot ) continue;
            Now b = B[i]; bool trunk = k == Perch.OnATrunk; V3 hip = At3( t.side * f.apart , f.hipUp , f.hipForward ) , to = trunk ? Add( Add( new V3( c.x , hip.y + .06 , c.z ) , N , .30 ) , rt , t.side * .12 ) : Add( new V3( c.x , Y + .04 , c.z ) , rt , t.side * f.apart );
            V3 d = Nrm( Mix( b.d , Nrm( to - hip ) , j ) ); b.d = d; b.o = trunk || plant ? hip : Mix( b.o , Add( to , d , -t.cut.L ) , j ); b.u = Nrm( Add( N , d , -Dot( N , d ) ) );
        }
    }
    // which one it hangs on
    int Holds( int i )
    {
        Stone t = kind.stones[i];
        if ( t.part == Part.Neck ) return kind.stones[i - 1].part == Part.Neck ? i - 1 : 0;
        if ( t.part == Part.Trail && kind.stones[i - 1].part == Part.Trail && kind.stones[i - 1].side == t.side ) return i - 1;
        return t.host;
    }
}
}
