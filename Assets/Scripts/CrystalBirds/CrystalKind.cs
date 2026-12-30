using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// One cut stone: a point at the root , a corner on each side , an angled tip , a ridge above and a flatter one below.
// It lies along z. left , right: how far along that corner is and how far out , both as parts of its length.
public class Cut
{
    public readonly double L , T , lz , lx , rz , rx;
    public readonly V3[] P;                         // root , tip , right corner , ridge , left corner , keel

    public Cut( double length , double lz , double lx , double rz , double rx , double thick )
    {
        L = length; T = thick; this.lz = lz; this.lx = lx; this.rz = rz; this.rx = rx;
        double mid = ( lz + rz ) / 2 * L , off = ( rx - lx ) * L * .3;
        P = new[] { V3.zero , new V3( 0 , 0 , L ) , new V3( rx * L , 0 , rz * L ) , new V3( off , T * .62 , mid * .94 ) , new V3( -lx * L , 0 , lz * L ) , new V3( off , -T * .38 , mid ) };
    }
    public Cut Mirror { get { return new Cut( L , rz , rx , lz , lx , T ); } }

    // how far it reaches to a side at some place along it ( t: 0 the root , 1 the tip )
    public double Half( double t , double side ) { double e = side < 0 ? lz : rz , w = side < 0 ? lx : rx; return L * w * ( t < e ? t / e : Max( 0 , 1 - t ) / ( 1 - e + 1e-6 ) ); }
    public double Thick( double t ) { double m = ( lz + rz ) / 2; return T * .5 * ( t < m ? t / m : Max( 0 , 1 - t ) / ( 1 - m + 1e-6 ) ); }
    // the same , as a place: + is right , - is left
    public double Wide( double side , double t ) { V3 E = P[side < 0 ? 4 : 2]; double e = E.z / L; return E.x * ( t < e ? t / e : ( 1 - t ) / ( 1 - e ) ); }

    static readonly int[] _i = { 0 , 0 , 1 , 1 } , _j = { 2 , 3 , 3 , 4 } , _k = { 3 , 4 , 2 , 3 };
    // how high its top is at some place on it
    public double Top( double x , double z )
    {
        for ( int n = 0; n < 4; n++ ) {
            V3 A = P[_i[n]] , B = P[_j[n]] , D = P[_k[n]];
            double d = ( B.z - D.z ) * ( A.x - D.x ) + ( D.x - B.x ) * ( A.z - D.z );
            if ( Abs( d ) < 1e-9 ) continue;
            double u = ( ( B.z - D.z ) * ( x - D.x ) + ( D.x - B.x ) * ( z - D.z ) ) / d , v = ( ( D.z - A.z ) * ( x - D.x ) + ( A.x - D.x ) * ( z - D.z ) ) / d , w = 1 - u - v;
            if ( u >= -1e-4 && v >= -1e-4 && w >= -1e-4 ) return u * A.y + v * B.y + w * D.y;
        }
        return 0;
    }
    public double Ridge( double t ) { V3 R = P[3]; double e = R.z / L; return t < e ? R.x * t / e : R.x * ( 1 - ( t - e ) / ( 1 - e ) ); }
}

public enum Part { Body , Wing , Tail , Trail , Neck , Foot }

// one of the few crystals that are the bird
public class Stone
{
    public Part  part;
    public Cut   cut;
    public Color color;
    public int   wing , j , side = 1;               // which wing , which feather of it , 1 right -1 left
    public int   host = -1;                         // the stone it hangs from
    public bool  arm;                               // others hang from it
    public double along , rich;
    public FeatherK f;
    public TailFeather t;
    public bool  Bodily { get { return part == Part.Body || part == Part.Neck; } }
}

// one of the many that grow on those , from the second level on
public class Gem
{
    public int   i , up = -1 , tier , hangs;        // on which stone , or on which other gem ; at which level it comes ; 1 a link , 2 the drop on it
    public Cut   cut;
    public V3    at;                                // where on it
    public M3    rel;                               // and which way
    public bool  goesIn;                            // one that is put away with the wing , to here
    public V3    inAt;
    public M3    inRel;
    public bool  set , body;                        // set on the feather it hardly moves
    public Color color;
    public V3    outward;                           // it can not swing in past this
}

// a feather , worked out
public class FeatherK
{
    public double L , a , e , u , rip;
    public V3     root , sits , hangsAt , shutAt , bump;
    public Vector2 own , shutOwn;
    public int    on = -1;                          // the feather that carries it
    public double de , t , spread;
    public bool   shut , arm;
    public double sa , sp , lean , late , give , via;
    public double g0 , g1 , g2 , g3;                // the older way to fold
}

public class WingK
{
    public Wing   so;
    public double a0 , a1 , up , droop , flap , lag , off , tw , open , back , wrist , give , w0 , w1 , z , sag , over;
    public FeatherK[] f;
}

// where a feather goes when it sits like something else. az: round from the front , el: up from level , rt: how far out it starts , ro: how high , late: when it goes
public struct Petal { public double az , el , rt , ro , late; }

// Everything that can be worked out once for one CrystalBirdSO. Every bird of that kind shares it , and it is made again when you change the asset.
public class CrystalKind
{
    public readonly CrystalBirdSO so;
    public readonly WingK[] wings;
    public readonly List<Stone> stones = new List<Stone>();
    public readonly List<Gem>   gems   = new List<Gem>();
    public int[] count = new int[5];                // how many crystals at each level
    public int[] wingAt;                            // which stone is the first one of a wing. Then each feather , right and left
    public Vector2Int[] pairs;                      // which of them could get in each other's way
    public bool[] free , firm;                      // which of them give way , and which only when they must
    public Petal[] lily , cluster , standing;
    public double tailWide;
    public readonly CrystalFigure figure;           // a bird made stone by stone. Then it has none of the above
    public readonly Seat          seat;             // how it holds on to where it sits

    static readonly Dictionary<CrystalBirdSO , CrystalKind> _all = new Dictionary<CrystalBirdSO , CrystalKind>();
    int _version;

    public static CrystalKind Of( CrystalBirdSO so )
    {
        CrystalKind k;
        if ( _all.TryGetValue( so , out k ) && k._version == so.changed ) return k;
        return _all[so] = new CrystalKind( so );
    }

    CrystalKind( CrystalBirdSO b )
    {
        so = b; _version = b.changed;
        if ( b.figure.stones.Length > 0 ) figure = new CrystalFigure( b );
        seat = new Seat( b , figure , CrystalTree.Off( b.sits ) ? b.sits : CrystalBird.OnWater( b ) ? Perch.OnTheWater : Perch.OnTheGround );
        if ( figure != null ) {
            wings = new WingK[0]; wingAt = new int[0]; pairs = new Vector2Int[0]; free = firm = new bool[0]; lily = cluster = standing = new Petal[0];
            for ( int l = 1; l <= 4; l++ ) count[l] = figure.all.Sum( e => 1 + ( e.L > .62 ? CrystalFigure.FAN.Count( f => f.tier <= l && figure.Grows( f , e.L ) ) : 0 ) );
            return;
        }
        wings = b.wings.Select( Read ).ToArray();

        Body m = b.body;
        stones.Add( new Stone { part = Part.Body , cut = new Cut( m.length , m.back.x , m.back.y , m.front.x , m.front.y , m.thick ) , color = m.color , rich = m.ornate } );
        wingAt = new int[wings.Length];
        for ( int w = 0; w < wings.Length; w++ ) {
            wingAt[w] = stones.Count;
            for ( int j = 0; j < wings[w].f.Length; j++ ) {
                Feather f = b.wings[w].feathers[j];
                Cut right = new Cut( f.length , f.front.x , f.front.y , f.back.x , f.back.y , f.thick );
                for ( int s = 1; s >= -1; s -= 2 )
                    stones.Add( new Stone { part = Part.Wing , cut = s > 0 ? right : right.Mirror , color = s < 0 && f.colorLeft.a > 0f ? f.colorLeft : f.color , wing = w , j = j , side = s , rich = f.ornate , f = wings[w].f[j] , arm = wings[w].f[j].arm } );
            }
        }
        for ( int j = 0; j < b.tail.Length; j++ ) {
            TailFeather t = b.tail[j];
            stones.Add( new Stone { part = Part.Tail , cut = new Cut( t.length , t.back.x , t.back.y , t.front.x , t.front.y , t.thick ) , color = t.color , j = j , t = t , rich = t.ornate } );
        }
        if ( Trails )
            foreach ( int e in Sides )
                for ( int j = 0; j < b.trail.stones.Length; j++ ) {
                    TrailStone t = b.trail.stones[j];
                    stones.Add( new Stone { part = Part.Trail , cut = new Cut( t.length , t.widest , t.wide , t.widest , t.wide , t.thick ) , color = t.color , j = j , side = e , along = t.along , rich = t.ornate } );
                }
        for ( int j = 0; j < b.neck.Length; j++ ) {
            NeckStone t = b.neck[j];
            stones.Add( new Stone { part = Part.Neck , cut = new Cut( t.length , t.back.x , t.back.y , t.front.x , t.front.y , t.thick ) , color = t.color , j = j , rich = t.ornate } );
        }
        if ( b.feet.show )
            for ( int s = 1; s >= -1; s -= 2 )
                stones.Add( new Stone { part = Part.Foot , cut = new Cut( b.feet.length , .40 , b.feet.wide , .52 , b.feet.wide * .9 , b.feet.length * b.feet.wide * 1.4 ) , color = b.feet.color , side = s } );

        foreach ( Stone s in stones )
            if ( s.part == Part.Wing && s.f.on >= 0 ) s.host = stones.FindIndex( x => x.part == Part.Wing && x.wing == s.wing && x.side == s.side && x.j == s.f.on );

        for ( int i = 0; i < stones.Count; i++ ) {
            if ( stones[i].part == Part.Foot ) continue;
            if ( stones[i].part == Part.Wing && stones[i].side < 0 ) Mirror( i - 1 , i );
            else CrystalGrowth.On( this , i , gems , null );
        }
        foreach ( Gem g in gems ) {
            Cut c = g.up >= 0 ? gems[g.up].cut : stones[g.i].cut;
            double z = g.at.z / c.L , w = c.L * Max( c.lx , c.rx );
            if ( w == 0 ) w = 1;
            g.body    = stones[g.i].Bodily;
            g.outward = Nrm( g.body ? new V3( g.at.x / w * .6 , .9 , 0 ) : new V3( g.at.x / w * 1.5 , g.at.y / ( c.T == 0 ? 1 : c.T ) * .5 , z > .93 ? 1.1 : .12 ) );
        }

        int n = stones.Count;
        free = stones.Select( s => s.part == Part.Wing || s.part == Part.Tail ).ToArray();
        firm = stones.Select( ( s , i ) => s.part == Part.Wing && s.f.shut && stones.Any( x => x.host == i ) ).ToArray();
        var two = new List<Vector2Int>();
        for ( int i = 0; i < n; i++ )
            for ( int j = i + 1; j < n; j++ ) {
                Stone s = stones[i] , x = stones[j];
                if ( s.part == Part.Foot || x.part == Part.Foot || s.part == Part.Trail || x.part == Part.Neck && s.part != Part.Wing || s.part == Part.Body && x.part != Part.Wing || x.part == Part.Trail && ( s.part != Part.Wing || x.j > 1 ) ) continue;
                if ( x.part == Part.Wing && x.f.shut && x.host == i ) continue;
                two.Add( new Vector2Int( i , j ) );
            }
        pairs = two.ToArray();
        foreach ( TailFeather t in b.tail ) tailWide = Max( tailWide , Abs( t.angle ) );
        lily = Petals( 0 ); cluster = Petals( 1 ); standing = Petals( 2 );

        for ( int l = 1; l <= 4; l++ ) count[l] = stones.Count + gems.Count( g => g.tier <= l );
    }

    // the longest lie lowest: the longest one at the side , the next ones to either hand of it , so that it is widest across
    static readonly double[] _el = { 74 , 38 , 60 , 27 , 82 , 48 , 66 } , _az = { 70 , 118 , 24 , 152 , 100 , 48 , 136 };
    Petal[] Petals( int like )
    {
        Petal[] O = new Petal[stones.Count];
        var all = new List<Vector2Int>();
        for ( int w = 0; w < wings.Length; w++ ) for ( int j = 0; j < wings[w].f.Length; j++ ) all.Add( new Vector2Int( w , j ) );
        all = all.OrderByDescending( x => wings[x.x].f[x.y].L ).ToList();
        int n = all.Count , m = (int)System.Math.Ceiling( n * .6 );
        for ( int r = 0; r < n; r++ ) {
            bool low = r < m; int c = low ? m : n - m , i = low ? r : r - m; double L = wings[all[r].x].f[all[r].y].L;
            Petal P = new Petal { az = 90 + ( i % 2 != 0 ? -1 : 1 ) * System.Math.Ceiling( i / 2.0 ) * ( 180.0 / c ) * .94 };
            if ( like == 0 )      { P.el = ( low ? 11 + 5 * i : 46 + 9 * i ) + ( n < 3 ? 14 * ( 3 - n ) : 0 ); P.rt = low ? .20 : .12; P.ro = low ? -.02 : .10; P.late = Cl( P.az / 180 ) * .55 + ( low ? .25 : 0 ); }
            else if ( like == 1 ) { P.el = _el[r % 7]; P.az = _az[r % 7]; P.rt = .16; P.ro = -.05; P.late = (double)r / n; }
            else                  { P.az = n < 2 ? 90 : 22 + 138.0 * r / ( n - 1 ); P.el = 86; P.rt = Min( 1.6 , .62 + L * .22 + ( r % 2 ) * .34 ); P.late = (double)r / n; }
            int at = wingAt[all[r].x] + all[r].y * 2;
            O[at] = O[at + 1] = P;
        }
        return O;
    }

    public bool  Trails { get { return so.trail.length > 0f; } }
    public int[] Sides  { get { return so.trail.two > 0f ? _two : _one; } }
    static readonly int[] _two = { 1 , -1 } , _one = { 0 };

    static WingK Read( Wing w )
    {
        WingK k = new WingK { so = w , a0 = w.from , a1 = w.to , up = w.held , droop = w.droop , flap = w.deep , lag = w.ripple , off = w.behind , tw = w.twist , open = w.opens , back = w.drawsIn , wrist = w.wrist , give = w.bends , w0 = w.stiffFront , w1 = w.stiffBack , z = w.settles , sag = w.sags , over = w.over };
        k.f = w.feathers.Select( f => new FeatherK {
            L = f.length , a = f.angle , e = f.turn , u = f.order , rip = f.ripple , root = new V3( f.root ) , sits = new V3( f.sits ) , own = f.otherSide ,
            on = f.hangsFrom < w.feathers.Length ? f.hangsFrom : -1 , hangsAt = new V3( f.hangsAt ) , de = f.hangsAngle , t = f.hangsAlong , spread = f.hangsSpread ,
            shut = f.foldsLikeAnArm , sa = f.shut.angle , sp = f.shut.slope , lean = f.shut.onEdge , late = f.shut.late , give = f.shut.give , via = f.shut.over , shutOwn = f.shut.otherSide , bump = new V3( f.shut.aside ) , shutAt = new V3( f.shut.at ) ,
            g0 = f.oldFold.x , g1 = f.oldFold.y , g2 = f.oldFold.z , g3 = f.oldFold.w } ).ToArray();
        foreach ( FeatherK f in k.f ) if ( f.on >= 0 ) k.f[f.on].arm = true;
        return k;
    }

    // what grows on the left is what grows on the right , in a mirror. A wing with colors of its own grows its own colors too
    void Mirror( int from , int to )
    {
        List<Gem> own = null;
        if ( so.wings[stones[to].wing].feathers[stones[to].j].colorLeft.a > 0f ) { own = new List<Gem>(); CrystalGrowth.On( this , from , own , f => f.colorLeft.a > 0f ? f.colorLeft : f.color ); }
        var where = new Dictionary<int , int>();
        int n = gems.Count , k = 0;
        for ( int i = 0; i < n; i++ ) {
            Gem g = gems[i];
            if ( g.i != from ) continue;
            where[i] = gems.Count;
            gems.Add( new Gem { i = to , up = g.up >= 0 ? where[g.up] : -1 , tier = g.tier , hangs = g.hangs , cut = g.cut.Mirror , at = Flip( g.at ) , rel = g.rel.Mirror , goesIn = g.goesIn , inAt = Flip( g.inAt ) , inRel = g.inRel.Mirror , set = g.set , color = own != null && k < own.Count ? own[k].color : g.color } );
            k++;
        }
    }
    static V3 Flip( V3 v ) { return new V3( -v.x , v.y , v.z ); }
}
}
