using System;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Where every crystal is. None of them ever bends: each is one stone on a spring of its own , and what looks like one soft wing is many of them , each a little after the last.
public partial class CrystalBird
{
    // a stone now: where its root is , which way it points , which way is its top
    public class Now { public V3 o , d = new V3( 0 , 0 , 1 ) , u = V3.up , was; public bool hasWas; }
    // a feather on its spring
    class Node { public V3 d , u , dv , uv , td , tu; public double K; public bool on; }

    public Now[] B = new Now[0];
    Node[]   node;                                  // one for each stone , only the wings use theirs
    Spring[] petals;                                // and one for when it sits like something else
    V3[]     nudge , aim , bare; bool[] aimed;
    V3[]     apartBy; bool[] near_;                 // how each pair last lay to each other
    readonly bool[]   wasShut = new bool[2];
    readonly double[] shutAt  = { -99 , -99 };
    readonly double[] nod     = new double[2];
    double  ps , pt , pq;                           // sitting like something else: how far , for how long , how long not any more
    bool    posing;                                 // it wants to
    Landing like = Landing.Plainly;                 // like what. Plainly: like a bird

    void Shape()
    {
        int n = kind.stones.Count;
        Now[] old = B; Node[] oldN = node;
        B = new Now[n]; node = new Node[n]; petals = new Spring[n];
        for ( int i = 0; i < n; i++ ) { B[i] = i < old.Length ? old[i] : new Now(); node[i] = oldN != null && oldN.Length == n ? oldN[i] : new Node(); }
        nudge = new V3[n]; aim = new V3[n]; bare = new V3[n]; aimed = new bool[n];
        apartBy = new V3[kind.pairs.Length]; near_ = new bool[kind.pairs.Length];
        neck = null; lineR = lineL = null; curl = null;
        hang = null;
        ShapeOfAFigure(); sag = new double[0][]; loose1 = loose2 = null;
    }

    double LowBy( V3 d ) { return slopeX * d.x + slopeZ * d.z; }

    // ── the beat as it is danced: quick through the stroke , held at the top , and one wing a hair behind the other
    double Beat_( int s )
    {
        Beat b = q.beat; double x = ph - ( s < 0 ? b.otherWing : 0 ) , h = 0; int n = b.hangs.Length;
        if ( n > 0 ) { int k = (int)( Floor( x - .235 ) % n ); h = b.hangs[( k + n ) % n]; }
        return h != 0 ? x + h * Sin( TAU * ( x - .235 ) ) / TAU : x;
    }

    // where a feather wants to be
    void Blade( WingK w , int s , FeatherK f , int at , double p0 , out V3 D , out V3 U , out double K )
    {
        if ( f.on >= 0 ) { Hung( w , s , f , at , p0 , out D , out U , out K ); return; }
        int i = s > 0 ? 0 : 1; double A = am[i] , u = f.u;
        K = Cl( fl[i].x * ( 1 + .35 * u ) - .35 * u , -.03 , 1.03 );
        double p = p0 - w.off - w.lag * 1.35 * f.rip , pu = Push( p ) , dn = Max( 0 , pu ) * A , cu = Flex( p ) * Min( 1 , A * 1.2 ) , tk = 1 - ex[i].x , l = ld[i].x;
        double ow0 = s < 0 ? f.own.x : 0 , ow1 = s < 0 ? f.own.y : 0 , sp = 1 + .16 * dn - .26 * cu - .34 * tk + .14 * br , a0 = w.a0 + ( w.back == 0 ? 20 : w.back ) * ( cu * .8 + 1.1 * tk ) - br * 10;
        double a = a0 + ( f.a - w.a0 ) * sp + ow0 * ( 1 - K ) , e = ow1 * ( 1 - K ) + f.e * ( 1 - K ) + w.up - w.droop * u + w.flap * ( 1 - .18 * u ) * Lift( p ) * A + l * w.give + br * 9 - tk * 4;
        double t = -w.tw * pu * A * ( .5 + .5 * u ) - ( w.open == 0 ? 26 : w.open ) * cu * ( .35 + .65 * u ) + ( CL - 1 ) * 4 + br * 16 - this.u * s * 7;
        if ( f.shut ) { Shutting( s , i , f , a , e , R * Dir( s , a , e ) , R * Face( s , a , e , t ) , false , 0 , out D , out U , out K ); return; }
        // the older way: laid back , up and over so that nothing has to pass through anything
        double b = Mix( a , f.g0 , K ) , y = Mix( e , f.g1 + f.g3 * Max( 0 , op.x ) , K ) + w.over * Sin( PI * Cl( K ) ) * ( 1 - .35 * u ) , r = Mix( t , f.g2 , K );
        D = Feel( R * Dir( s , b , y ) , o.y , f.L ); U = R * Face( s , b , y , r );
    }

    // ── a wing that closes the way an arm does. Shoulder , elbow , wrist: the elbow draws back along the body while the wrist comes forward to the breast , so whatever is on the forearm turns to point ahead , and what hangs from it stays trailing and is carried in.
    // The inner feathers lie down first and the long outer ones slide in beneath them , last. All of it turns on edge as it comes , back of the wing outward. How far along each one is: its own share of the one closing
    double Due( int i , FeatherK f ) { return Cl( fl[i].x * 1.5 - .5 * f.late , -.02 , 1.02 ); }
    void Shutting( int s , int i , FeatherK f , double a , double e , V3 D0 , V3 U0 , bool rel , double high , out V3 D , out V3 U , out double K )
    {
        K = Cl( Due( i , f ) );
        double k = Sm( 0 , 1 , K ) , opn = Max( 0 , op.x ) , sh_ = Shuffle( i , f ) , w0 = s < 0 ? f.shutOwn.x : 0 , w1 = s < 0 ? f.shutOwn.y : 0;
        double b = Mix( a , f.sa + w0 , k ) + sh_ * 2.2 , y = Mix( e * ( 1 - .5 * k ) , f.sp + w1 + opn * f.give , k ) + f.via * Sin( PI * K ) + sh_ * 3.2 , w = rel ? Sm( 0 , .4 , K ) : 1;
        D = R * Dir( s , b , y ); if ( w < 1 ) D = Nrm( Mix( D0 , D , w ) );
        double c = ( f.lean + opn * 6 ) * RAD , z = Sm( .12 , .92 , K );
        U = Mix( U0 , R * new V3( s * Cos( c ) , Sin( c ) , 0 ) , z ); U = Add( U , D , -Dot( U , D ) ); if ( U.Length < .15 ) U = Add( U0 , D , -Dot( U0 , D ) );
        D = Feel( D , o.y + high , f.L ); U = Square( U , D );
    }
    // once it is in it wriggles into place , each a little after the last
    double Shuffle( int i , FeatherK f ) { double t = clock - shutAt[i] - .10 * f.late - .05; return t < 0 || t > 1.6 || fl[i].x < .8 ? 0 : Exp( -t * 3.4 ) * Sin( t * 15 + f.late * 2.4 ) * Sm( 0 , .08 , t ); }

    // the ground is felt before it is met: a stroke that would go into it goes along it
    V3 Feel( V3 D , double y , double L )
    {
        if ( p.y >= 4 || Swims( q ) || diving ) return D;
        double g = q.ground.wingsBrushIt && down ? .05 : .35 , lw_ = LowBy( D ) * L , h0 = y + D.y * L - ( g < .1 ? .03 : .10 ) - lw_;
        if ( h0 >= g ) return D;
        double m = h0 < -g ? 0 : ( h0 + g ) * ( h0 + g ) / ( 4 * g ) , t = Cl( D.y + ( m - h0 ) / L , -.95 , .95 ) , l = Hyp( D.x , D.z ) , c = Sqrt( 1 - t * t ); if ( l == 0 ) l = 1;
        return new V3( D.x / l * c , t , D.z / l * c );
    }

    // a feather that hangs from an arm. It only knows the arm: it wants to stay as it was drawn against it , and gets there late. So the arm leads , and the feathers fan open and trail after it , the ones at the end last
    void Hung( WingK w , int s , FeatherK f , int at , double p0 , out V3 D , out V3 U , out double K )
    {
        int i = s > 0 ? 0 : 1; Node n = node[kind.stones[at].host]; FeatherK h = w.f[f.on];
        double A = am[i] , u = f.u; K = Cl( fl[i].x * ( 1 + .35 * u ) - .35 * u , -.03 , 1.03 );
        double p = p0 - w.off - w.lag * ( .45 + 1.5 * f.rip ) , pu = Push( p ) * A , dn = Max( 0 , pu ) , cu = Flex( p ) * Min( 1 , A * 1.2 ) , tk = 1 - ex[i].x , l = ld[i].x , t = f.t , lf = Lift( p );
        double de = ( f.de * ( 1 + ( .13 * dn - .24 * cu - .22 * tk + .16 * br ) * f.spread ) + t * w.wrist * ( cu * .8 + .9 * tk ) - br * 6 * t ) * RAD , e = ( 13 * ( .45 + .55 * t ) * ( -lf * A * .55 + dn * .35 - cu * .75 ) + l * w.give * .6 * t + br * 5 * t ) * RAD;
        M3 M = Frame( n.d , n.u ); double x = s * Sin( de ) * Cos( e ) , y = Sin( e ) , z = Cos( de ) * Cos( e );
        D = M * new V3( x , y , z ); U = Nrm( M * new V3( -x * y , 1 - y * y , -z * y ) );
        if ( f.shut ) {
            double high = n.d.y * h.L * t;
            if ( h.on >= 0 ) high += node[kind.stones[kind.stones[at].host].host].d.y * w.f[h.on].L;
            Shutting( s , i , f , f.a , w.flap * .6 * lf * A + l * w.give , D , U , true , high , out D , out U , out K ); return;
        }
        double r = ( w.tw * .5 * pu + ( w.open == 0 ? 26 : w.open ) * cu * ( .35 + .65 * u ) - br * 14 ) * RAD * s; U = Add( U * Cos( r ) , Cross( U , D ) , Sin( r ) );
        if ( K > .002 ) {
            double k = Sm( 0 , 1 , K ) , y1 = f.g1 + f.g3 * Max( 0 , op.x ) + w.over * Sin( PI * Cl( K ) ) * ( 1 - .35 * u );
            D = Nrm( Mix( D , R * Dir( s , f.g0 , y1 ) , k ) ); U = Mix( U , R * Face( s , f.g0 , y1 , f.g2 ) , k );
        }
        D = Feel( D , o.y , f.L ); U = Square( U , D );
    }

    // where it hangs from: a place on the arm's edge , wherever the arm is now
    V3 SeatOf( int i ) { return From( i , SeatPlain( i ) ); }
    V3 SeatPlain( int i )
    {
        Stone s = kind.stones[i]; FeatherK f = s.f; Now h = B[s.host]; V3 c = f.hangsAt; M3 M = Frame( h.d , h.u );
        if ( f.shut ) { double k = Sm( 0 , 1 , Cl( Due( s.side > 0 ? 0 : 1 , f ) ) ); V3 g = f.shutAt; return h.o + M * new V3( Mix( c.x , g.x , k ) * s.side , Mix( c.y , g.y , k ) , Mix( c.z , g.z , k ) ); }
        double K = Sm( 0 , 1 , Cl( node[i].K ) ); V3 at = h.o + M * new V3( c.x * s.side , c.y , c.z );
        return K > .001 ? Mix( at , At3( s.side * f.sits.x , f.sits.y , f.sits.z ) , K ) : at;
    }

    // ── one step for all of them
    void StonesStep()
    {
        CrystalKind K = kind;
        if ( K.figure != null ) { FigureStep(); hang = null; return; }
        Petals();
        for ( int i = 0; i < 2; i++ ) { double x = fl[i].x; if ( x > .93 && !wasShut[i] ) { wasShut[i] = true; shutAt[i] = clock; } else if ( x < .6 ) wasShut[i] = false; }
        double al_ = ac.Length , pull = al_ > 45 ? 45 / al_ : 1 , pR = Beat_( 1 ) , pL = Beat_( -1 );
        for ( int wi = 0; wi < K.wings.Length; wi++ ) {
            WingK w = K.wings[wi];
            for ( int i = 0; i < 2; i++ ) for ( int j = 0; j < w.f.Length; j++ ) {
                FeatherK f = w.f[j]; int at = K.wingAt[wi] + j * 2 + i; Node c = node[at]; V3 D , U; double k;
                Blade( w , i == 0 ? 1 : -1 , f , at , i == 0 ? pR : pL , out D , out U , out k );
                AsAPetal( w , wi , i , j , f , at , ref D , ref U );
                if ( !c.on ) { c.on = true; c.d = D; c.u = U; c.dv = c.uv = V3.zero; c.td = D; c.tu = U; c.K = k; continue; }
                double W = Mix( w.w1 * 1.08 , w.w0 * .94 , f.rip ) * Mix( 1 , T.quick , .6 ) , z = w.z == 0 ? .62 : w.z;
                V3 tv = ( D - c.td ) * ( 1 / H ) * .7 , uv = ( U - c.tu ) * ( 1 / H ) * .7 , g = Nrm( Add( D , ac - D * Dot( ac , D ) , -( w.sag == 0 ? .004 : w.sag ) * pull ) );
                const double h = H / 2;
                for ( int m = 0; m < 2; m++ ) {
                    c.dv = c.dv + ( ( g - c.d ) * ( W * W ) - ( c.dv - tv ) * ( 2 * z * W ) ) * h; c.uv = c.uv + ( ( U - c.u ) * ( W * W ) - ( c.uv - uv ) * ( 2 * ( z + .1 ) * W ) ) * h;
                    double v1 = c.dv.Length; if ( v1 > 19 ) c.dv = c.dv * ( 19 / v1 ); double v2 = c.uv.Length; if ( v2 > 19 ) c.uv = c.uv * ( 19 / v2 );
                    c.d = Add( c.d , c.dv , h ); c.u = Add( c.u , c.uv , h );
                }
                c.d = Nrm( c.d ); c.dv = Add( c.dv , c.d , -Dot( c.dv , c.d ) ); c.u = Square( c.u , c.d ); c.td = D; c.tu = U; c.K = k;
            }
        }
        if ( K.Trails ) foreach ( int e in K.Sides ) Flow( e );
        Place();
        Apart();
        bool dry = !( S.wet && WaterHome );
        for ( int i = 0; i < B.Length; i++ ) {
            Now b = B[i]; Stone s = K.stones[i]; bool free = s.part == Part.Wing || s.part == Part.Tail;
            if ( s.part == Part.Foot && b.hasWas && Dot( b.d , b.was ) < .6 ) { b.d = Nrm( Add( Mix( b.was , b.d , .30 ) , b.u , .02 ) ); b.u = Square( b.u , b.d ); }
            if ( free && b.hasWas ) { double c = Dot( b.d , b.was ); if ( c < .92 ) { b.d = Nrm( Mix( b.was , b.d , c < -.9 ? .2 : .42 ) ); b.u = Square( b.u , b.d ); } }
            if ( free && p.y < 4.5 && dry ) {
                double L = s.cut.L , y = ( .03 - Max( .03 , b.o.y - Under( b.o ) ) ) / L + LowBy( b.d );
                if ( b.d.y < y ) { y = Cl( y , -.99 , .99 ); double l = Hyp( b.d.x , b.d.z ) , c = Sqrt( Max( 0 , 1 - y * y ) ); if ( l == 0 ) l = 1; b.d = new V3( b.d.x / l * c , y , b.d.z / l * c ); b.u = Square( b.u , b.d ); }
            }
            b.was = b.d; b.hasWas = true;
        }
        DrapeStones();
        if ( level > 1 ) Swing(); else hang = null;
    }

    // ── the few stones that are the bird , where they are now
    void Place()
    {
        Body b2 = q.body; double yy_ = ty.x * RAD , ee = te.x * RAD , wantY = Wrap( hy.x - yaw ); const double L = .2;
        nod[0] += ( Cl( wantY * L , -15 , 15 ) - nod[0] ) * Ease( 9 ); nod[1] += ( Cl( hp.x * L * 1.2 , -16 , 12 ) - nod[1] ) * Ease( 9 );
        double ny = nod[0] * RAD , np = ( nod[1] + al.x * ( down ? 7 : 0 ) ) * ( 1 - Sm( 48 , 74 , pitch ) ) * RAD;
        V3 face = Nrm( new V3( Sin( ny ) * Cos( np ) , Sin( np ) , Cos( ny ) * Cos( np ) ) ) , at = At3( b2.at.x , b2.at.y , b2.at.z ) , F = R * face;
        if ( q.neck.Length > 0 ) Reach( F , at );
        for ( int i = 0; i < B.Length; i++ ) {
            Stone s = kind.stones[i]; Now b = B[i];
            switch ( s.part ) {
                case Part.Body: {
                    double l = s.cut.L * b2.balance; b.d = F; b.u = R * Nrm( new V3( 0 , Cos( np ) , -Sin( np ) ) ); b.o = Add( at , b.d , -l );
                    if ( b.o.y - Under( b.o ) < .05 ) { double y = Cl( ( at.y - .05 - Under( b.o ) ) / l , -.95 , .95 ) , h = Hyp( b.d.x , b.d.z ) , c = Sqrt( 1 - y * y ); if ( h == 0 ) h = 1; b.d = new V3( b.d.x / h * c , y , b.d.z / h * c ); b.u = Square( b.u , b.d ); b.o = Add( at , b.d , -l ); }
                    break; }
                case Part.Wing: {
                    Node n = node[i]; FeatherK f = s.f; b.d = n.d; b.u = n.u; double K = Cl( n.K );
                    if ( f.on >= 0 ) b.o = SeatOf( i );
                    else { double k = f.shut ? Sm( 0 , 1 , K ) : K , m = f.shut ? Sin( PI * K ) : 0; b.o = At3( s.side * ( Mix( f.root.x , f.sits.x , k ) + f.bump.x * m ) , Mix( f.root.y , f.sits.y , k ) + f.bump.y * m , Mix( f.root.z , f.sits.z , k ) + f.bump.z * m ); }
                    break; }
                case Part.Tail: {
                    TailFeather t = s.t; double a = yy_ + t.angle * RAD * ( .86 + .55 * tf.x ) * ( down ? q.ground.tailOpen : 1 ) , e = ee + ( down ? q.ground.tailUp * RAD : 0 ) , w = tw.x * RAD;
                    b.d = R * Nrm( new V3( Sin( a ) * Cos( e ) , Sin( e ) + Sin( a ) * Sin( w ) * .6 , -Cos( a ) * Cos( e ) ) ); b.u = Square( R * Nrm( new V3( -Sin( w ) , Cos( w ) , 0 ) ) , b.d );
                    Now bo = B[0]; b.o = Add( Add( Add( bo.o , bo.d , t.at.z ) , Right() , t.at.x ) , bo.u , t.at.y ); double g = .05 + Under( b.o ); if ( b.o.y < g ) b.o.y = g;
                    break; }
                case Part.Neck: {
                    Link n = neck[s.j]; Now h = s.j > 0 ? B[i - 1] : B[0]; double pl = s.j > 0 ? kind.stones[i - 1].cut.L : b2.length; V3 up1 = R * V3.up;
                    b.d = n.d; b.u = Square( up1 , b.d ); if ( !( b.u.Length > .5 ) ) b.u = V3.up; b.o = Add( Add( h.o , h.d , pl ) , Nrm( h.d + b.d ) , q.neck[s.j].gap );
                    break; }
                case Part.Trail: {
                    double cl_ = s.cut.L; V3 a = Along( Max( 0 , s.along - cl_ * .5 ) , s.side ) , c = Along( Min( q.trail.length , s.along + cl_ * .5 ) , s.side ) , d = Nrm( c - a );
                    b.d = d; b.o = Add( ( a + c ) * .5 , d , -cl_ / 2 ); double lo_ = Min( b.o.y - Under( b.o ) , b.o.y + d.y * cl_ - Under( Add( b.o , d , cl_ ) ) ); if ( lo_ < .05 ) b.o.y += .05 - lo_;
                    b.u = Nrm( Cross( d , Nrm( Cross( Abs( d.y ) > .95 ? new V3( 1 , 0 , 0 ) : V3.up , d ) ) ) ); if ( b.u.y < 0 ) b.u = -b.u;
                    break; }
                case Part.Foot: {
                    Foot f = feet[s.side > 0 ? 0 : 1]; Feet k = q.feet; V3 hip = At3( s.side * k.apart , k.hipUp , k.hipForward ) , up1 = Nrm( hip - f.p + new V3( 0 , k.longLegs || !down && k.Trail ? 0 : .5 , 0 ) );
                    b.d = -up1; b.u = Square( Fwd( head ) , b.d ); b.o = Add( f.p , up1 , s.cut.L * .98 - k.dips ); b.o.y += Low( f.p );
                    break; }
            }
        }
        LegsIn();
        if ( apart1 != 0 ) Halves();
        if ( Sits ) for ( int i = 0; i < B.Length; i++ ) {
            Stone s = kind.stones[i];
            if ( s.part == Part.Wing && s.f.on < 0 ) B[i].o = From( i , B[i].o );
            else if ( s.part == Part.Tail && like != Landing.AsStandingStones ) TailPetal( i , s );
        }
    }

    // ── a neck: each stone is a stone of its own. In the air they lie in one line and only the end looks round. On the ground they stand up , bow to feed , and the head turns the most and the soonest
    class Link { public double p , y , vp , vy; public V3 d; }
    Link[] neck; double? neckUp;
    void Reach( V3 bd , V3 at )
    {
        NeckStone[] g = q.neck; int n = g.Length; double by = Math.Atan2( bd.x , bd.z ) / RAD , bp = Math.Asin( Cl( bd.y , -1 , 1 ) ) / RAD;
        if ( neck == null || neck.Length != n ) { neck = new Link[n]; for ( int j = 0; j < n; j++ ) neck[j] = new Link { p = bp , y = by , d = bd }; }
        double nu = neckUp ?? ( down ? 1 : 0 ); nu += ( ( down ? 1 : 0 ) - nu ) * Ease( down ? 3.2 : 5 ); neckUp = nu;
        double k = Sm( 0 , 1 , nu ) , look = Wrap( hy.x - by ) , low = Sm( 12 , 52 , -hp.x );
        for ( int j = 0; j < n; j++ ) {
            NeckStone t = g[j]; Link c = neck[j]; double f = ( j + 1.0 ) / n , sw = t.sways * Sin( clock * ( .9 + .17 * j ) + j * 1.3 ) * ( 1 - low );
            double fy = Cl( look , -70 , 70 ) * .30 * f * f , fp = bp * .45 + t.flying + Cl( hp.x , -40 , 30 ) * .22 * f , gy = Cl( look , -125 , 125 ) * Mix( .22 , .92 , f ) * ( 1 - .45 * low ) , gp = Mix( t.standing , t.bowed , low ) + thrust * f + ( 1 - low ) * Cl( hp.x , -12 , 45 ) * .35 * f + sw;
            double Y = by + Mix( fy , gy , k ) , P = Mix( fp , gp , k ) , W = Mix( 12 , 17 , f ) * Mix( 1 , T.quick , .6 ) * Mix( 1.25 , .72 , k ); const double h = H / 2;
            c.y = Y + Wrap( c.y - Y );
            for ( int m = 0; m < 2; m++ ) { c.vy += ( ( Y - c.y ) * W * W - 1.7 * W * c.vy ) * h; c.vp += ( ( P - c.p ) * W * W - 1.7 * W * c.vp ) * h; c.vy = Cl( c.vy , -540 , 540 ); c.vp = Cl( c.vp , -420 , 420 ); c.y += c.vy * h; c.p += c.vp * h; }
            double a = c.y * RAD , e = Cl( c.p , -84 , 115 ) * RAD; c.d = new V3( Sin( a ) * Cos( e ) , Sin( e ) , Cos( a ) * Cos( e ) );
        }
        // none of it goes into the ground
        V3 at1 = Add( at , bd , q.body.length * ( 1 - q.body.balance ) );
        for ( int j = 0; j < n; j++ ) {
            Link c = neck[j]; double l = (double)g[j].length + g[j].gap; V3 e = Add( at1 , c.d , l ); double fl_ = .05 + Under( e );
            if ( e.y < fl_ ) { double w = Cl( ( fl_ - at1.y ) / l , -.99 , .99 ) , h = Hyp( c.d.x , c.d.z ) , z = Sqrt( 1 - w * w ); if ( h == 0 ) h = 1; c.d = new V3( c.d.x / h * z , w , c.d.z / h * z ); }
            at1 = Add( at1 , c.d , l );
        }
    }

    // ── they are solid , so they may not be in the same place. Each feather gives way a little , in the order it lies , and only as fast as a feather moves
    double Reaches( int i , double t , V3 m ) { Now b = B[i]; Cut c = kind.stones[i].cut; double a = Dot( m , Cross( b.u , b.d ) ) , e = Dot( m , b.u ); return Hyp( a * c.Half( t , a ) , e * c.Thick( t ) ); }
    void Give( int i ) { double l = nudge[i].Length; if ( l > 1.1 ) nudge[i] = nudge[i] * ( 1.1 / l ); B[i].d = Nrm( bare[i] + nudge[i] ); }
    void Lean( int i , double t , V3 m , double by ) { aim[i] = Add( aim[i] , m , by / ( Max( .3 , t ) * kind.stones[i].cut.L ) ); aimed[i] = true; }
    static readonly double[] ALONG = { 0 , .35 , .7 , 1 };
    void Apart()
    {
        CrystalKind K = kind; int n = B.Length; double back = 1 - Ease( 2.6 );
        for ( int i = 0; i < n; i++ ) { bare[i] = B[i].d; if ( K.free[i] ) { nudge[i] = nudge[i] * back; Give( i ); } }
        if ( !careful ) { for ( int i = 0; i < n; i++ ) if ( K.stones[i].host >= 0 ) B[i].o = SeatOf( i ); KeepUp(); return; }
        for ( int it = 0; it < 3; it++ ) {
            for ( int i = 0; i < n; i++ ) { aim[i] = V3.zero; aimed[i] = false; }
            for ( int z = 0; z < K.pairs.Length; z++ ) {
                int pi = K.pairs[z].x , pj = K.pairs[z].y; Now a = B[pi] , b = B[pj]; double la = K.stones[pi].cut.L , lb = K.stones[pj].cut.L;
                V3 D = Add( a.o , a.d , la * .5 ) - Add( b.o , b.d , lb * .5 );
                if ( Dot( D , D ) > ( la + lb ) * ( la + lb ) * .27 ) { if ( it == 0 ) near_[z] = false; continue; }
                double best = 0 , ta = 0 , tb = 0; V3 bn = V3.zero; bool found = false;
                // the nearest places on the two , and a few more along the shorter one
                V3 w = a.o - b.o; double k = Dot( a.d , b.d ) , d1 = Dot( a.d , w ) , d2 = Dot( b.d , w ) , sq_ = 1 - k * k , s_ = sq_ > 1e-3 ? Cl( ( k * d2 - d1 ) / sq_ / la , .1 , 1 ) : .8;
                for ( int g0 = 0; g0 < 4; g0++ ) {
                    double t = g0 == 0 ? s_ : ALONG[g0]; V3 P = Add( a.o , a.d , la * t ); double v1 = Cl( Dot( P - b.o , b.d ) / lb , .08 , 1 ); V3 d = P - Add( b.o , b.d , lb * v1 );
                    double g = d.Length; V3 m = g > 1e-5 ? d * ( 1 / g ) : V3.up;
                    double need = Reaches( pi , t , m ) + Reaches( pj , v1 , m ) + .022; if ( g > need ) continue;
                    if ( near_[z] ) { double c = Dot( m , apartBy[z] ); if ( c < .25 || g < .04 ) { m = Nrm( Add( apartBy[z] , m , Cl( g * 4 ) * Max( 0 , c ) ) ); g = Dot( d , m ); need = Reaches( pi , t , m ) + Reaches( pj , v1 , m ) + .022; } }
                    double pen = need - g; if ( pen > best ) { best = pen; bn = m; ta = t; tb = v1; found = true; }
                }
                if ( !found ) { if ( it == 0 ) near_[z] = false; continue; }
                if ( it == 0 ) { apartBy[z] = near_[z] ? Nrm( Mix( apartBy[z] , bn , .10 ) ) : bn; near_[z] = true; }
                bool fa_ = K.free[pi] && !K.firm[pi] , fb = K.free[pj] && !( K.firm[pj] && K.free[pi] ); double x = Min( best , .35 ) * ( fa_ && fb ? .5 : 1 );
                if ( fa_ ) Lean( pi , ta , bn , x ); if ( fb ) Lean( pj , tb , bn , -x );
            }
            for ( int i = 0; i < n; i++ ) if ( K.free[i] && aimed[i] ) { double l = aim[i].Length; nudge[i] = Add( nudge[i] , aim[i] , l > .12 ? .12 / l * .34 : .34 ); Give( i ); }
            for ( int i = 0; i < n; i++ ) if ( K.stones[i].host >= 0 ) B[i].o = SeatOf( i );
        }
        KeepUp();
    }
    // the ground does not give at all
    void KeepUp()
    {
        CrystalKind K = kind; int n = B.Length;
        bool low = p.y < 3.8 && !( S.wet && WaterHome );
        for ( int i = 0; i < n; i++ ) if ( K.free[i] ) {
            Now b = B[i]; V3[] P = K.stones[i].cut.P;
            if ( low ) {
                double fl_ = .03 + Under( b.o ); if ( b.o.y < fl_ ) b.o.y = fl_;
                for ( int k = 0; k < 4; k++ ) {
                    b.u = Square( b.u , b.d ); V3 x = Cross( b.u , b.d ); double y = 0 , t = 1;
                    for ( int j = 1; j < 6; j++ ) { V3 e = x * P[j].x + b.u * P[j].y + b.d * P[j].z; double v1 = b.o.y + e.y - .012 - Under( b.o + e ); if ( v1 < y ) { y = v1; t = P[j].z; } }
                    if ( y >= 0 ) break;
                    b.d = Nrm( new V3( b.d.x , b.d.y - y / Max( .2 , t ) * 1.05 , b.d.z ) ); if ( Abs( b.d.y ) > .999 ) break;
                }
            }
            b.u = Square( b.u , b.d );
        }
    }

    // ── the trail: the air holds it to the road it took , and what is slow sinks. One of them , or two side by side ( e is which side ) that lean apart in the air and curl away from each other on the ground
    V3[] lineR , lineL , paceR , paceL; double settle; V3[] curl;
    V3[] Line( int e ) { return e < 0 ? lineL : lineR; }
    void Flow( int e )
    {
        Trail t = q.trail; int N = t.points == 0 ? 26 : t.points; double l = (double)t.length / N; V3 hd = At3( t.from.x + e * t.two , t.from.y , t.from.z ) , rt = Right();
        V3[] P = Line( e ) , V = e < 0 ? paceL : paceR;
        if ( P == null || P.Length != N + 1 || ( P[0] - hd ).Length > 5 ) {
            V3 back = Nrm( Add( -Fwd( head ) , rt , e * t.apart ) ); P = new V3[N + 1]; V = new V3[N + 1];
            for ( int i = 0; i <= N; i++ ) P[i] = down ? Ring_( i * l , e ) : Add( hd , back , i * l );
            if ( e < 0 ) { lineL = P; paceL = V; } else { lineR = P; paceR = V; } settle = down ? 1 : 0;
        }
        bool on = down; double fast = v.Flat;
        if ( e <= 0 ) { settle = on ? Cl( settle + H * ( fast > .9 ? -.5 : .30 ) ) : Cl( settle - H * 2 ); if ( on && fast > .5 ) sitYaw += Wrap( head - sitYaw ) * Ease( .8 ); }
        double gd = Sm( .12 , 1 , settle ) , sp = v.Length , fall = -t.heavy * ( 1 - .82 * Sm( 2 , 7.5 , sp ) ) , ev = Ease( on ? 4 : 2.6 );
        // only what pulls it moves it , so a turn runs down it from the front to the end
        P[0] = hd;
        for ( int i = 1; i <= N; i++ ) {
            double u1 = (double)i / N; V3 w;
            if ( on ) w = new V3( 0 , -1.6 , 0 );
            else { double f = t.sways * u1; w = Add( new V3( 0 , fall , 0 ) , rt , f * Sin( clock * 1.15 - u1 * 4.4 + e * .55 ) + e * t.apart * sp * .5 * ( 1 - .7 * u1 ) ); w.y += f * .45 * Sin( clock * .83 - u1 * 3.6 + 1 + e * .8 ); }
            if ( gd > .001 ) { V3 g = Ring_( i * l , e ) - P[i]; double m = g.Length; if ( m == 0 ) m = 1; w = Mix( w , g * ( Min( m * 1.5 , 1.7 ) / m ) , gd ); }
            V[i] = Mix( V[i] , w , ev ); P[i] = Add( P[i] , V[i] , H ); double fl_ = .07 + Bottom + Under( P[i] ); if ( P[i].y < fl_ ) { P[i].y = fl_; if ( V[i].y < 0 ) V[i].y = 0; }
        }
        for ( int i = 1; i <= N; i++ ) {
            V3 a = P[i - 1];
            if ( i > 1 ) P[i] = Mix( P[i] , a + ( a - P[i - 2] ) , ( on ? .02 * ( 1 - gd ) : t.stiff == 0 ? .045 : t.stiff ) * ( 1 - .6 * i / N ) );
            V3 d = P[i] - a; double m = d.Length; if ( m == 0 ) m = 1; P[i] = Add( a , d , l / m ); double fl_ = .07 + Bottom + Under( P[i] ); if ( P[i].y < fl_ ) P[i].y = fl_;
        }
    }
    // at rest it runs out behind and curls up there , open , on the side it came from
    V3 Ring_( double s , int e )
    {
        Trail t = q.trail; double side = e != 0 ? e : trailSide;
        if ( curl == null ) {
            curl = new V3[61]; double h1 = t.length / 60.0 , k0 = 5.0 / t.length , a = 0 , x1 = 0 , y1 = 0;
            for ( int j = 0; j < 60; j++ ) { double s1 = ( j + .5 ) * h1; a += h1 * Sm( 1.2 , 2.4 , s1 * k0 ) * Mix( 1 / 1.05 , 1 / .52 , Cl( ( s1 * k0 - 1.6 ) / 4 ) ) * k0 * t.curls; x1 += Sin( a ) * h1; y1 += Cos( a ) * h1; curl[j + 1] = new V3( x1 , y1 , 0 ); }
        }
        double k = Cl( s / t.length ) * 60; int i = (int)Min( 59 , Floor( k ) ); double f = k - i , x = Mix( curl[i].x , curl[i + 1].x , f ) * side + e * t.two , y = Mix( curl[i].y , curl[i + 1].y , f ) + t.onTheGround , h = sitYaw * RAD + PI - side * .22 , r1 = Max( .07 , lift * .8 * ( 1 - s / 1.1 ) );
        V3 at = new V3( p.x + Sin( h ) * y + Cos( h ) * x , r1 , p.z + Cos( h ) * y - Sin( h ) * x ); at.y += Low( at ) + Bottom; return at;
    }
    V3 Along( double s , int e )
    {
        V3[] P = Line( e ); int N = P.Length - 1; double l = (double)q.trail.length / N , k = Cl( s / l , 0 , N - .001 ); int i = (int)Floor( k ); double f = k - i;
        V3 a = P[Math.Max( 0 , i - 1 )] , b = P[i] , c = P[i + 1] , d = P[Math.Min( N , i + 2 )];
        return ( b * 2 + ( c - a ) * f + ( a * 2 - b * 5 + c * 4 - d ) * ( f * f ) + ( b * 3 - a - c * 3 + d ) * ( f * f * f ) ) * .5;
    }

    // ── the petals. Each is on a spring of its own , and they do not all start together
    bool Sits { get { return like != Landing.Plainly; } }
    Petal[] Plan { get { return like == Landing.OpensLikeALily ? kind.lily : like == Landing.AsStandingStones ? kind.standing : kind.cluster; } }
    Spring Petal_( int at ) { return petals[at] ?? ( petals[at] = new Spring( 9 + 3.2 * rnd.Next() , .42 ) ); }
    void Petals()
    {
        if ( !Sits ) return;
        bool lily = like == Landing.OpensLikeALily , stones = like == Landing.AsStandingStones; double top = 0;
        pt = posing ? pt + H : 0; pq = posing ? 0 : pq + H;
        Petal[] A = Plan;
        for ( int wi = 0; wi < kind.wings.Length; wi++ ) for ( int j = 0; j < kind.wings[wi].f.Length; j++ ) for ( int i = 0; i < 2; i++ ) {
            int at = kind.wingAt[wi] + j * 2 + i; Petal P = A[at]; Spring z = Petal_( at );
            double late = P.late * ( lily ? .95 : stones ? 1.5 : .42 ) + i * ( stones ? .13 : .06 ); bool on = posing ? pt > late : pq < ( 1 - P.late ) * .35;
            if ( lily ) { z.w = 5.4; z.z = .46; } else if ( stones ) { z.w = 8; z.z = .38; } else { z.w = 17; z.z = .30; }
            z.To( on ? 1 : 0 ); top = Max( top , Abs( z.x ) );
        }
        ps = top; if ( !posing && top < .004 && pq > 1 ) { like = Landing.Plainly; ps = 0; pt = 0; }
    }
    // where a petal points , and where it grows from: level with the ground , whatever the body is doing
    V3 Flatly( V3 v1 ) { double a = ( head + tip[0] ) * RAD , c = Cos( a ) , s = Sin( a ); return new V3( c * v1.x + s * v1.z , v1.y + v1.x * Sin( phi * .6 * RAD ) , -s * v1.x + c * v1.z ); }
    void AsAPetal( WingK w , int wi , int i , int j , FeatherK f , int at , ref V3 D , ref V3 U )
    {
        if ( wave > 0 && !f.arm ) { double a1 = wave * 26 * Sin( waveT * 6.4 - j * TAU / Math.Max( 3 , w.f.Length ) * .95 - wi * .8 ) * RAD , c = Cos( a1 ) , z1 = Sin( a1 ); V3 d1 = D; D = Nrm( Add( D * c , U , z1 ) ); U = Nrm( Add( U * c , d1 , -z1 ) ); }
        if ( !Sits ) return;
        double k = Petal_( at ).x; if ( Abs( k ) < .003 ) return;
        bool lily = like == Landing.OpensLikeALily; Petal P = Plan[at]; double e = Cl( k ) , a = P.az * RAD * ( i == 0 ? 1 : -1 ) , past1 = ( k - e ) * 30 , b = lily ? 1.6 * Sin( clock * 1.15 - P.az * .02 ) + ( falling != null ? 20 * Exp( -falling.t * .9 ) : 0 ) : 0 , el = Min( 88 , P.el + b - past1 * ( lily ? 1 : .4 ) ) * RAD;
        V3 D1 = Nrm( Flatly( new V3( Sin( a ) * Cos( el ) , Sin( el ) , Cos( a ) * Cos( el ) ) ) ) , U1 = Nrm( Flatly( new V3( -Sin( a ) * Sin( el ) , Cos( el ) , -Cos( a ) * Sin( el ) ) ) );
        // it swings there round the bird , not through it
        V3 d = Nrm( Mix( D , D1 , e ) + new V3( 0 , .35 * Sin( PI * e ) * ( lily ? 1 : .5 ) , 0 ) ) , u1 = Mix( U , U1 , e ); u1 = Add( u1 , d , -Dot( u1 , d ) );
        D = d; if ( u1.Length > .1 ) U = Nrm( u1 );
    }
    V3 From( int i , V3 at )
    {
        if ( !Sits ) return at;
        double k = Cl( Petal_( i ).x ); if ( k < .003 ) return at;
        Petal P = Plan[i]; double a = P.az * RAD * kind.stones[i].side , y = Max( .06 , p.y - lift * .72 + P.ro ); V3 e = Flatly( new V3( Sin( a ) * P.rt , 0 , Cos( a ) * P.rt + ( like == Landing.OpensLikeALily ? -.04 : 0 ) ) );
        return Mix( at , new V3( p.x + e.x , y + e.y , p.z + e.z ) , Sm( 0 , 1 , k ) );
    }
    // the tail is one of the petals too: it opens out behind , and stands up with the rest
    void TailPetal( int i , Stone s )
    {
        bool lily = like == Landing.OpensLikeALily; int n = q.tail.Length; double m = n > 1 ? s.t.angle / Max( 1 , kind.tailWide ) : 0 , az = 180 - m * ( lily ? 46 : 62 ) , el = lily ? ( Abs( m ) > .4 ? 20 : 30 ) : ( Abs( m ) > .4 ? 30 : 16 ); double L = s.t.length;
        el = Min( el , 80 * ( L < 1.2 ? 1 : 1.5 / L ) + 8 ); double late = .8 + .15 * Abs( m );
        Spring z = Petal_( i ); bool on = posing ? pt > late * ( lily ? .95 : .42 ) : pq < .1; z.w = lily ? 5.4 : 15; z.z = .46; z.To( on ? 1 : 0 );
        double k = Cl( z.x ); if ( k <= .003 ) return;
        double a = az * RAD , e = el * RAD; Now b = B[i]; k = Sm( 0 , 1 , k );
        V3 D = Nrm( Flatly( new V3( Sin( a ) * Cos( e ) , Sin( e ) , Cos( a ) * Cos( e ) ) ) ) , U = Flatly( new V3( -Sin( a ) * Sin( e ) , Cos( e ) , -Cos( a ) * Sin( e ) ) ) , c = Flatly( new V3( Sin( a ) * .10 , 0 , Cos( a ) * .10 ) );
        b.d = Nrm( Mix( b.d , D , k ) ); b.u = Square( Mix( b.u , U , Cl( z.x ) ) , b.d ); b.o = Mix( b.o , new V3( p.x + c.x , Max( .05 , p.y - lift * .72 ) , p.z + c.z ) , k );
    }
    // its feet are pulled in against it whenever it is not standing on them
    void LegsIn()
    {
        bool lily = like == Landing.OpensLikeALily; double k = Max( down ? tuckIn : OnItsWay ? lying : 0 , lily && lift > .7 ? Sm( .1 , .8 , ps ) : 0 ); if ( k < .01 ) return;
        Feet f = q.feet;
        for ( int i = 0; i < B.Length; i++ ) {
            Stone s = kind.stones[i]; if ( s.part != Part.Foot ) continue;
            Now b = B[i]; V3 h = At3( s.side * f.apart , f.hipUp , f.hipForward ) , D;
            if ( lily ) D = Nrm( Add( -Fwd( head ) , Right() , s.side * .35 ) + V3.up * -Min( .5 , Max( 0 , h.y - .06 ) / s.cut.L ) ); else D = Nrm( At3( s.side * f.apart * 1.2 , f.hipUp + .05 , f.hipForward - 1 ) - h );
            b.d = Nrm( Mix( b.d , D , k ) ); b.o = Mix( b.o , h , k ); b.u = Square( V3.up , b.d ); if ( OnItsWay ) Along_( ref b.o , ref b.d , ref b.u , s.cut.L );
        }
    }

    // ── a chandelier. Every small stone hangs from the one before it on a loose joint: it is dragged along late , it swings past , and what hangs from it swings later still. None of them bends
    public class Hanging { public V3[] d , v , p , q , a; public M3[] M; public bool[] on; public int level; }
    public Hanging hang;                            // where all of those are. null at the first level
    public int     level = 1;                       // how many crystals: 1 the bird itself ... 4 all of them
    struct Joint { public double s , g , a , c; public Joint( double s , double g , double a , double c ) { this.s = s; this.g = g; this.a = a; this.c = c; } }
    static readonly Joint[] HANG = { new Joint() , new Joint() , new Joint( 32 , 15 , .75 , 1.55 ) , new Joint( 13 , 16 , 1.05 , 1.05 ) , new Joint( 7 , 15 , 1.25 , .78 ) } , DROPS = { new Joint() , new Joint( 5 , 20 , .95 , 1.1 ) , new Joint( 2 , 21 , .9 , .8 ) };
    static readonly Joint SET = new Joint( 420 , 0 , .4 , 7 );
    M3[] stoneM;
    void Swing()
    {
        CrystalKind K = kind; int n = K.gems.Count; Hanging W = hang;
        if ( W == null || W.d.Length != n ) W = hang = new Hanging { d = new V3[n] , v = new V3[n] , p = new V3[n] , q = new V3[n] , a = new V3[n] , M = new M3[n] , on = new bool[n] };
        if ( stoneM == null || stoneM.Length != B.Length ) stoneM = new M3[B.Length];
        for ( int i = 0; i < B.Length; i++ ) stoneM[i] = Frame( B[i].d , B[i].u );
        bool wet = S.wet && WaterHome; W.level = level;
        for ( int i = 0; i < n; i++ ) {
            Gem g = K.gems[i];
            if ( g.tier > level || g.up >= 0 && !W.on[g.up] ) { W.on[i] = false; continue; }
            M3 A = g.up < 0 ? stoneM[g.i] : W.M[g.up] , rel = g.rel; V3 at = g.at;
            if ( g.goesIn ) {
                double k = Sm( 0 , 1 , Cl( node[g.i].K ) );
                if ( k >= .002 ) { V3 d2 = Nrm( Mix( rel.z , g.inRel.z , k ) ) , v2 = Mix( rel.y , g.inRel.y , k ); at = Mix( at , g.inAt , k ); rel = Frame( d2 , Square( v2 , d2 ) ); }
            }
            V3 P = ( g.up < 0 ? B[g.i].o : W.p[g.up] ) + A * at , rz = A * rel.z , d;
            V3 off = P - W.p[i];
            if ( !W.on[i] || Dot( off , off ) > 4 ) { d = rz; W.v[i] = W.a[i] = V3.zero; W.q[i] = W.on[i] ? V3.zero : v; W.on[i] = true; }
            else {
                Joint h = g.set ? SET : g.hangs > 0 ? DROPS[g.hangs] : HANG[g.tier]; double l = g.body ? .3 : 1 , s = h.s / ( .35 + .65 * l ) , gg = h.g * l , dr = h.a * l , k = g.set ? .10 : .055 * gg; V3 V = off * ( 1 / H );
                // how its joint is being thrown about , with the sharpest of it taken off
                V3 e = ( V - W.q[i] ) * ( 1 / H ) , a = W.a[i]; a = new V3( a.x + ( Cl( e.x , -45 , 45 ) - a.x ) * .30 , a.y + ( Cl( e.y , -45 , 45 ) - a.y ) * .30 , a.z + ( Cl( e.z , -45 , 45 ) - a.z ) * .30 ); W.a[i] = a; W.q[i] = V;
                V3 f = new V3( s * rz.x - dr * V.x - k * a.x , s * rz.y - gg - dr * V.y * .7 - k * a.y , s * rz.z - dr * V.z - k * a.z ); d = W.d[i];
                V3 w = ( W.v[i] + Add( f , d , -Dot( f , d ) ) * H ) * ( 1 - Min( .5 , h.c * H ) ); double wl = w.Length; if ( wl > 8 ) w = w * ( 8 / wl );
                d = Add( d , w , H );
                // it can not swing in through what it hangs from
                if ( !g.set ) { V3 N = A * g.outward; double t1 = Dot( d , N ); if ( t1 < .10 ) { d = Add( d , N , .10 - t1 ); double z = Dot( w , N ); if ( z < 0 ) w = Add( w , N , -z * 1.25 ); } }
                double L = g.cut.L; if ( !wet && P.y < 3 ) { double fl_ = .03 + Under( Add( P , d , L ) ); if ( P.y + d.y * L < fl_ ) { d.y = Max( d.y , Min( .95 , ( fl_ - P.y ) / L ) ); w = new V3( w.x * .93 , w.y < 0 ? w.y * -.2 : w.y , w.z * .93 ); } }
                d = Nrm( d ); W.v[i] = Add( w , d , -Dot( w , d ) );
            }
            W.d[i] = d; W.p[i] = P;
            V3 u1 = A * rel.y; u1 = Add( u1 , d , -Dot( u1 , d ) ); double ul = u1.Length; if ( ul < .05 ) { u1 = Add( rz , d , -Dot( rz , d ) ); ul = u1.Length; if ( ul == 0 ) ul = 1; } u1 = u1 * ( 1 / ul );
            W.M[i] = new M3( Cross( u1 , d ) , u1 , d );
        }
    }
}
}
