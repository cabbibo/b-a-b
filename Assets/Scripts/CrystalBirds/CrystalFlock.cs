using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// A few birds of one kind and the bit of world they live in: what there is to eat , the air , whatever is new , and you.
// Their ground is at 0. Where that is in the real world is up to whoever made them ( CrystalBirdGarden ).
public class CrystalFlock
{
    public readonly List<CrystalBird> birds = new List<CrystalBird>();          // the first one leads
    public readonly List<Crumbs> food = new List<Crumbs>();
    public V3      home;
    public Bright  bright;
    public Visitor you;                     // null when you're nowhere near
    public bool    wet;
    public double  clock , wind = .75 , keepUp;

    // What the part above the mood wants of them ( CrystalRoamer ). All of it 0: they live round their home and that is that
    public readonly double[] lean = new double[7];      // on each of the seven moods
    public double going , fast = 1 , settle;            // on their way , 0 to 1 , and how much quicker then. settle: above 0 they would like to sit down here
    public Spot   round;                                // what they go round

    public class Gust { public double t , k; public V3 d , o; public bool set; }
    public readonly List<Gust> gusts = new List<Gust>();

    // Where all this is in the real world , for those that go off down the hill: where 0 is , how big a meter of theirs is , the land and the way down it. And you , wherever you are
    public UnityEngine.Vector3 at , youAt;
    public double size = 1 , youFast;
    public bool   youHere , caged;
    public UnityEngine.Vector3 youGo;       // how you go
    public System.Func<UnityEngine.Vector3 , bool> inside;     // where they may go and hunt. Empty: anywhere
    public volatile bool preyCaught;        // one of them got it
    public bool   preyHere;                 // for those that hunt birds: one of another flock
    public UnityEngine.Vector3 preyAt , preyGo;
    public LivingBirds.BirdLand  hill;
    public LivingBirds.BirdSlope slope;

    // for whoever draws them: a ring on the ground or the water ( how wide , for how long ) , drops thrown up , a single drop
    public System.Action<V3 , double , double> onRing;
    public System.Action<V3 , V3> onDrop;
    public int hush;                        // above 0: whoever moves now is not on the ground , so there are no rings
    public void Ring( V3 p , double r , double T ) { if ( onRing != null && hush == 0 ) onRing( p , r , T ); }
    public void Drop( V3 p , V3 v ) { if ( onDrop != null ) onDrop( p , v ); }
    // air , let go of under the water: how many , how far apart , and which way they start out
    public System.Action<V3 , V3 , double> onBubble;
    readonly Chance loose = new Chance( 77 );
    public void Bubbles( V3 p , int n , double r , V3 v )
    {
        if ( onBubble == null ) return;
        for ( int i = 0; i < n; i++ ) { double a = loose.Next(); onBubble( new V3( p.x + ( loose.Next() - .5 ) * r , System.Math.Min( -.1 , p.y + ( loose.Next() - .5 ) * r ) , p.z + ( loose.Next() - .5 ) * r ) , v * ( .35 * loose.Next() ) , .05 + .10 * a * a ); }
    }
    public void Splash( V3 p , int n , double h )
    {
        Ring( p , 2.4 , 1.5 ); Ring( p , 1.5 , 1.2 );
        for ( int i = 0; i < n; i++ ) { double f = (double)i / n * TAU + Hash( i ); Drop( new V3( p.x , .05 , p.z ) , new V3( Cos( f ) * 1.6 , h + 2.4 * Hash( i * 3 + 1 ) , Sin( f ) * 1.6 ) ); }
    }
    static double Hash( double n ) { double x = Sin( n * 78.233 + 1.7 ) * 43758.5453; return x - Floor( x ); }

    // The real ground isn't flat. Whoever knows it can say , before each bird moves , how it lies under that one ( floor , slopeX , slopeZ ) ,
    // and find somewhere better for a bird that means to come down where it can't. Both may be left empty: a flat floor
    public System.Action<CrystalBird> under;
    public System.Func<V3 , V3>       better;

    // ── what they hold on to
    public readonly List<CrystalTree> trees = new List<CrystalTree>();
    public readonly List<CrystalTree> real = new List<CrystalTree>();           // places in trees that stand there already. They like those better than growing one
    public bool onlyReal;                                                       // there are painted ones to land in round here: it grows none of its own
    public System.Action<CrystalTree> planted;                  // whoever knows the land says how high it is there
    public System.Func<V3 , double> digs;                       // and how deep it has to go , so nothing stands on air where it is steep
    public CrystalTree Plant( CrystalBirdSO q , Perch k , V3 c , double yaw ) { CrystalTree t = new CrystalTree( q , k , c , yaw , digs != null ? digs( c ) : .2 ); if ( planted != null ) planted( t ); trees.Add( t ); return t; }
    // one that nobody wants any more goes back into the ground , when there are enough of them
    void Tend()
    {
        foreach ( CrystalTree t in real ) t.Grow( clock );
        bool many = trees.Count >= System.Math.Max( 7 , birds.Count + 3 );
        for ( int i = trees.Count - 1; i >= 0; i-- ) {
            CrystalTree t = trees[i]; bool used = false; foreach ( CrystalBird b in birds ) used |= b.tree == t;
            if ( used ) t.gone = 0; else if ( t.gone > 0 || many || onlyReal || birds.Count > 0 && ( t.c - birds[0].p ).Flat >= 30 || birds.Count > 0 && !birds[0].Perched ) t.gone += H / 1.2;
            t.Grow( clock ); if ( t.gone >= 1 ) trees.RemoveAt( i );
        }
    }

    // where something can be put down
    public System.Func<V3> somewhere;
    // How deep the water is , for those that go in. 0: they don't. Whoever knows the land can say how deep it is somewhere
    public double bed;
    public System.Func<V3 , double> depth;
    void Sinks( Crumbs f ) { if ( bed > 0 ) f.deep = System.Math.Min( -.5 , -( 1.2 + ( ( depth != null ? System.Math.Min( bed , depth( f.p ) ) : bed ) - 3 ) * chance.Next() ) ); }
    public readonly Chance chance;
    double brightIn;

    public CrystalFlock( int seed )
    {
        chance = new Chance( seed );
        somewhere = () => { double f = chance.Next() * TAU , d = 3 + 9 * chance.Next(); return home + new V3( d * Cos( f ) , 0 , d * Sin( f ) ); };
    }

    // two heaps of crumbs , and something new every now and then
    public void Furnish() { food.Clear(); for ( int i = 0; i < 2; i++ ) food.Add( new Crumbs { p = somewhere() } ); foreach ( Crumbs f in food ) Sinks( f ); brightIn = 9 + 12 * chance.Next(); }

    public CrystalBird Add( CrystalBirdSO kind , V3 p , double yaw , bool down , int seed , bool alike = false )
    {
        CrystalBird b = new CrystalBird( kind , this , p , yaw , down , seed );
        b.bed = bed; birds.Add( b );
        if ( !alike ) b.Differ( chance );
        return b;
    }

    // one sixtieth of a second for all of them
    public void Step()
    {
        clock += H;
        for ( int i = gusts.Count - 1; i >= 0; i-- ) if ( ( gusts[i].t += H ) >= 2.4 ) gusts.RemoveAt( i );
        foreach ( Crumbs f in food ) if ( f.left <= 0 ) { if ( f.wait == 0 ) f.wait = 6 + 8 * chance.Next(); f.wait -= H; if ( f.wait < 0 ) { f.p = somewhere(); f.left = 1.2; f.wait = 0; Sinks( f ); } }
        if ( bright != null ) { bright.seen += birds.Count > 0 && birds[0].mind.look == Gaze.Bright ? H : H * .15; if ( ( bright.t += H ) > 34 ) bright = null; }
        else if ( brightIn > 0 && ( brightIn -= H ) <= 0 ) { brightIn = 14 + 22 * chance.Next(); bright = new Bright { p = somewhere() }; Ring( bright.p , 1 , 1 ); }
        for ( int i = 0; i < birds.Count; i++ ) { if ( birds[i].paused ) { birds[i].HoldStill(); continue; } if ( under != null ) under( birds[i] ); birds[i].Tick(); }
        Tend();
    }

    // they moved on: what there was to eat stays behind
    public void Leave( double far )
    {
        foreach ( Crumbs f in food ) if ( ( f.p - home ).Flat > far ) { bool near = false; foreach ( CrystalBird b in birds ) near |= ( b.p - f.p ).Flat < 8; if ( !near ) { f.p = somewhere(); f.left = 1.2; f.wait = 0; Sinks( f ); } }
        if ( bright != null && ( bright.p - home ).Flat > far ) bright = null;
    }

    // a push from outside: which way , how hard
    public void Blow( V3 d , double k ) { gusts.Add( new Gust { d = d , k = k } ); }

    // ── the road the first one flew: a point every so often , with how far along it is and which way it went
    struct Mark { public V3 p; public double h , s; }
    readonly List<Mark> _road = new List<Mark>();
    public bool HasRoad { get { return _road.Count >= 4; } }

    public void Lay()
    {
        CrystalBird b = birds[0];
        if ( b.down ) { _road.Clear(); return; }
        int n = _road.Count;
        if ( n > 0 && ( b.p - _road[n - 1].p ).Length <= .18 ) return;
        Mark l = n > 0 ? _road[n - 1] : new Mark();
        double e = n > 0 ? ( b.p - l.p ).Flat : 0;
        if ( e > 3 ) _road.Clear();
        _road.Add( new Mark { p = b.p , h = n > 0 ? l.h + Wrap( b.head - l.h ) : b.head , s = l.s + e } );
        if ( _road.Count > 420 ) _road.RemoveAt( 0 );
    }

    // asked for further ahead than it has flown , it goes on straight
    public V3 OnRoad( double back , out double heading )
    {
        CrystalBird b = birds[0];
        Mark L = _road[_road.Count - 1]; double e = L.s - back;
        if ( e >= L.s ) { heading = L.h; return Add( b.p , Fwd( b.head ) , e - L.s ); }
        int i = _road.Count - 2;
        while ( i > 0 && _road[i].s > e ) i--;
        Mark a = _road[i] , c = _road[i + 1];
        if ( e < a.s ) { heading = a.h; return Add( a.p , Fwd( a.h ) , e - a.s ); }
        double w = c.s - a.s , t = ( e - a.s ) / ( w == 0 ? 1 : w );
        heading = Mix( a.h , c.h , t );
        return Mix( a.p , c.p , t );
    }
    static V3 Add( V3 a , V3 b , double k ) { return CM.Add( a , b , k ); }

    // Where each one belongs , behind and beside the one in front , in widths of the bird
    public static bool Shaped( Flock f ) { return f != Flock.Loosely; }
    public static V3 Place( Flock f , int i , double t , int n )
    {
        int r = ( i + 1 ) >> 1 , s = i % 2 != 0 ? 1 : -1;
        switch ( f ) {
            case Flock.InAV:         return new V3( s * r * .78 , -.08 * r , -r * .92 );
            case Flock.InALine:      return new V3( .12 * s , -.05 * i , -i * 1.05 );
            case Flock.SideBySide:   return new V3( s * r * .92 , .10 * ( i % 2 ) , -.16 * r );
            case Flock.StackedHigh:  return new V3( .30 * Sin( i * 2.1 ) , i * .60 , -.30 - .22 * ( i % 2 ) );
            case Flock.AsOneSheet:   { int R = ( i + 1 ) / 3 , c = ( i + 1 ) % 3 - 1; return new V3( c * 1.0 + ( R % 2 ) * .5 , -.04 * R , -R * .92 ); }
            case Flock.InPairs:      return new V3( i % 2 != 0 ? 1.1 : 0 , 0 , -( i >> 1 ) * 1.25 );
            case Flock.WindingRound: { double a = i * 1.05 + t * .75; return new V3( .85 * Cos( a ) , .85 * Sin( a ) + .5 , -i * .75 ); }
            case Flock.InARing:      { double a = (double)i / n * TAU + t * .22 , R = .36 * n / 2.2; return new V3( R * Sin( a ) , .35 * Sin( a * 2 + t ) , R * ( Cos( a ) - 1 ) ); }
            case Flock.Swirling:     { double a = i * 2.4 + t * .6 , R = .8 + .36 * ( i % 4 ); return new V3( R * Cos( a ) , .8 * Sin( i * 1.9 + t * .8 ) , R * Sin( a ) ); }
            case Flock.InACloud:     { double y = 1 - 2 * ( i + .5 ) / n , R = Sqrt( 1 - y * y ) , a = i * 2.4 + t * .4; return new V3( 1.75 * R * Cos( a ) + .3 * Sin( t * 1.7 + i ) , 1.05 * y + .25 * Sin( t * 1.3 + i * 2 ) , 1.75 * R * Sin( a ) + .3 * Cos( t * 1.5 + i ) ); }
            case Flock.ScatteredWide: return new V3( ( Hash( i * 3 + 1 ) - .5 ) * 5.6 + .35 * Sin( t * .9 + i ) , ( Hash( i * 5 + 2 ) - .5 ) * 2 + .25 * Sin( t * 1.2 + i * 2 ) , -Hash( i * 7 + 3 ) * 4.4 + .4 * Sin( t * .7 + i * 3 ) );
        }
        return V3.zero;
    }
}
}
