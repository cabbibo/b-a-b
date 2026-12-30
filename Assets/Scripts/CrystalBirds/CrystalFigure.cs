using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// A bird that is made stone by stone , worked out once for all of its kind. Every crystal has a place in the air and one at rest , and goes with a beat , a brake and a step in a way of its own.
// Nothing in here knows which bird it is: a lantern , a palm tree , a pinecone and a moth are the same few numbers , filled in differently.
public class CrystalFigure
{
    // a turn about an axis , as one arrow whose length is how far. And which way it goes
    public class Goes { public V3 w , p; }
    public class One
    {
        public FigureStone so;
        public double L , W , H , late;
        public int    side , on; public V3 at; public bool by , head;
        public V3     p , d , u , p1 , d1 , u1 , mp , md , mu;
        public Goes   up , dn , ve , br , hid , s0 , sc , ss; public Goes[] cy;
        public Color[] hue;                             // what grows on it at the second , third and fourth level
        public int    whenAir , whenDown;               // which of the moments ago is its own
    }
    // what the body is doing , as one stone sees it
    public struct Sign { public double k , beat , vel , amp , br , late , wa , step , ph; }

    public readonly Figure so;
    public readonly One[]  all;
    public readonly int[]  order , heads;               // whoever carries comes before whoever hangs
    public readonly double[] air , down;                // how long ago , each of them once
    public readonly double lift;

    public CrystalFigure( CrystalBirdSO b )
    {
        so = b.figure; lift = b.ground.height;
        all = so.stones.Select( Read ).ToArray();
        int n = all.Length;
        for ( int i = 0; i < n; i++ ) if ( all[i].on >= n || all[i].on == i ) all[i].on = -1;
        var done = new HashSet<int>(); var l = new List<int>();
        for ( int round = 0; l.Count < n; round++ )
            for ( int i = 0; i < n; i++ ) if ( !done.Contains( i ) && ( all[i].on < 0 || done.Contains( all[i].on ) || round > n ) ) { if ( round > n ) all[i].on = -1; done.Add( i ); l.Add( i ); }
        order = l.ToArray();
        heads = Enumerable.Range( 0 , n ).Where( i => all[i].head ).ToArray();
        air   = Moments( so.follows , ( e , k ) => e.whenAir = k );
        down  = Moments( 0 , ( e , k ) => e.whenDown = k );
    }

    // those that come within half a thousandth of a second of each other share one
    double[] Moments( double follows , System.Action<One , int> tell )
    {
        var l = new List<double>(); var at = new Dictionary<int , int>();
        foreach ( int i in order ) {
            double t = follows > 0 ? all[i].late : all[i].late * ( so.late == 0 ? 1 : so.late ); int key = (int)Round( t * 2000 ) , k;
            if ( !at.TryGetValue( key , out k ) ) { at[key] = k = l.Count; l.Add( t ); }
            tell( all[i] , k );
        }
        return l.ToArray();
    }

    static Color Tint( Color a , Color b , float k ) { return new Color( a.r + ( b.r - a.r ) * k , a.g + ( b.g - a.g ) * k , a.b + ( b.b - a.b ) * k , 1f ); }
    static One Read( FigureStone s )
    {
        One e = new One { so = s , L = s.length , W = s.wide , H = s.thick , late = s.late , side = s.side , on = s.hangsFrom , at = new V3( s.hangsAt ) , by = s.byItsTip , head = s.head ,
            p = new V3( s.flying.at ) , p1 = new V3( s.resting.at ) , mp = new V3( s.wayAt ) , md = new V3( s.wayPoints ) , mu = new V3( s.wayTop ) };
        M3 f = Frame( Nrm( new V3( s.flying.points ) ) , new V3( s.flying.top ) ) , g = Frame( Nrm( new V3( s.resting.points ) ) , new V3( s.resting.top ) );
        e.d = f.z; e.u = f.y; e.d1 = g.z; e.u1 = g.y;
        foreach ( FigureMove m in s.moves ) {
            Goes o = new Goes { w = new V3( m.turn ) , p = new V3( m.shift ) };
            switch ( m.when ) {
                case When.WingsUp:        e.up  = o; break;
                case When.WingsDown:      e.dn  = o; break;
                case When.QuickInTheBeat: e.ve  = o; break;
                case When.Braking:        e.br  = o; break;
                case When.NotShutYet:     e.hid = o; break;
                case When.Walking:        e.s0  = o; break;
                case When.Stepping:       e.sc  = o; break;
                case When.SteppingLater:  e.ss  = o; break;
                default: if ( e.cy == null ) e.cy = new Goes[4]; e.cy[(int)m.when - (int)When.RoundOnce] = o; break;
            }
        }
        Color white = new Color( 1f , 1f , 1f ) , warm = new Color( 1f , .949f , .816f );
        e.hue = new[] { Tint( s.color , white , .20f ) , Tint( s.color , warm , .30f ) , Tint( s.color , white , .40f ) };
        return e;
    }

    public static V3 Spin( V3 w , V3 v )
    {
        double a = w.Length; if ( a < 1e-6 ) return v;
        V3 k = w * ( 1 / a ) , x = Cross( k , v ); double c = Cos( a ) , s = Sin( a ) , d = Dot( k , v ) * ( 1 - c );
        return new V3( v.x * c + x.x * s + k.x * d , v.y * c + x.y * s + k.y * d , v.z * c + x.z * s + k.z * d );
    }
    static void Go( Goes o , double k , ref V3 w , ref V3 p ) { if ( o != null && k != 0 ) { w = Add( w , o.w , k ); p = Add( p , o.p , k ); } }

    // where one stone is , seen from the bird , at one moment
    public static void Pose( One e , ref Sign s , out V3 p , out V3 d , out V3 u )
    {
        V3 w = V3.zero; p = e.p;
        if ( e.cy != null ) { double t = s.ph * TAU , A = s.amp; Go( e.cy[0] , Cos( t ) * A , ref w , ref p ); Go( e.cy[1] , Sin( t ) * A , ref w , ref p ); Go( e.cy[2] , Cos( 2 * t ) * A , ref w , ref p ); Go( e.cy[3] , Sin( 2 * t ) * A , ref w , ref p ); }
        else { if ( s.beat > 0 ) Go( e.up , s.beat , ref w , ref p ); else Go( e.dn , -s.beat , ref w , ref p ); Go( e.ve , s.vel * 4 , ref w , ref p ); }
        Go( e.br , s.br , ref w , ref p );
        d = Spin( w , e.d ); u = Spin( w , e.u );
        double k = s.k; if ( Abs( k ) < 1e-4 ) return;
        V3 w1 = V3.zero , p1 = e.p1; Go( e.hid , 1 - s.late , ref w1 , ref p1 );
        if ( s.wa > .01 && e.s0 != null ) { double t = s.step * TAU; Go( e.s0 , s.wa , ref w1 , ref p1 ); Go( e.sc , Cos( t ) * s.wa , ref w1 , ref p1 ); Go( e.ss , Sin( t ) * s.wa , ref w1 , ref p1 ); }
        V3 d1 = Spin( w1 , e.d1 ) , u1 = Spin( w1 , e.u1 ); double q = Cl( k ) , m = 4 * q * ( 1 - q );
        p = Add( Mix( p , p1 , k ) , e.mp , m );
        d = Nrm( Add( Mix( d , d1 , q ) , e.md , m ) + new V3( .004 , .006 , .003 ) );
        u = Nrm( Add( Mix( u , u1 , q ) , e.mu , m ) + new V3( .003 , .004 , .006 ) );
    }

    // ── the finer levels: more feathers of the same cut , smaller and smaller , each beside or upon the one it came from. tier , turned , how long , where along it , on top of it
    public struct Fan { public int tier , up; public double a , k , z; public Fan( int t , double a0 , double k0 , double z0 , int u0 ) { tier = t; a = a0; k = k0; z = z0; up = u0; } }
    public static readonly Fan[] FAN = {
        new Fan( 2 , .30 , .64 , .10 , 0 ) , new Fan( 2 , -.30 , .64 , .10 , 0 ) , new Fan( 3 , .54 , .42 , .05 , 0 ) , new Fan( 3 , -.54 , .42 , .05 , 0 ) , new Fan( 3 , .15 , .40 , .34 , 1 ) , new Fan( 3 , -.15 , .40 , .34 , 1 ) ,
        new Fan( 4 , .20 , .27 , .58 , 1 ) , new Fan( 4 , -.20 , .27 , .58 , 1 ) , new Fan( 4 , 0 , .30 , .12 , 2 ) , new Fan( 4 , .42 , .24 , .24 , 1 ) , new Fan( 4 , -.42 , .24 , .24 , 1 ) , new Fan( 4 , .10 , .17 , .76 , 1 ) , new Fan( 4 , -.10 , .17 , .76 , 1 ) , new Fan( 4 , .26 , .18 , .42 , 2 ) , new Fan( 4 , -.26 , .18 , .42 , 2 ) };
    public bool Grows( Fan f , double L ) { return !( f.tier == 4 && L < .8 || all.Length > 60 && f.tier > 2 && L < .9 ); }
}
}
