using System;
using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// another flock , as this one knows it: where it is now , where it lives , and how much it minds company there
public class Neighbor { public double x , z , hx , hz , r , mine; }

// The part above the mood , one for each flock: where it likes to be , what it is looking for , and how it gets from one place to the next.
// It never says what a bird does with its wings. It moves the place the whole flock calls here ( spot ) , says how high that is ( high ) ,
// and what they came to do there ( Act ). The rest is up to them.
// In meters from the corner of the land. The Gemstone birds page has the very same.
public class CrystalRoamer
{
    public struct Point { public double x , z , up; public Point( double x , double z , double up = 0 ) { this.x = x; this.z = z; this.up = up; } }

    public readonly CrystalLand land;
    public Likes  likes; public Want[] wants; public Around around; public Roams roams;
    readonly Func<double> rnd;
    readonly bool wet;                                      // it can only live on water
    readonly Func<double , double , double> allow , homeArea;  // how much it may be there , 0 to 1 , and how much of that is home
    public Func<double , double , bool> within;             // in a cage: is that inside. Whatever is outside isn't there for it
    public Func<double , double , double> away;             // how little somewhere is its own , 0 to 1. It would rather be where that is 0
    public double pulls = 0 , sees = 1;                     // how much that matters to it , 0 to 1. And how much further than others it looks for things
    public List<Point> trips = new List<Point>();           // places further off that it likes to go and see
    public bool   bored;                                    // it has had enough of you , for now
    double fancy = 20;
    public double hurry { get { return roams == Roams.FollowsYou && youAreHere && !bored ? 1 + .9 * Sm( 35 , 110 , Hyp( you.x - p.x , you.z - p.z ) ) : 1; } }
    double Out( double x , double z ) { return away != null ? pulls * away( x , z ) : 0; }
    public readonly List<LandThing> own = new List<LandThing>();                // things only this flock knows about

    // what the world tells it
    public List<Neighbor> others = new List<Neighbor>();
    public bool   youAreHere; public Point you;
    public double rainy , night , food = 1 , scare;
    public bool   task;                                     // its task is done: it may go

    // what it tells the birds
    public Point  home , spot , area , p;
    public double high , going , clock;                     // how high over the land , and how much it is on its way , 0 to 1
    public int    doing = -1 , laps;
    public LandThing thing;
    public bool   found , carry , ended;
    public readonly List<Point> known = new List<Point>();
    public List<Point> road; public bool loop;

    double[] need; readonly double[] slow = new double[3];
    bool wasFar; double t , t2 , rest , stay , moveIn , along , look , over , wasRain;
    int    dir = 1 , at; bool wasDark , hasLast; Point last;
    List<Point> path;
    class Stop { public Point p; public double t; }
    readonly List<Stop> way = new List<Stop>();
    Neighbor whose;

    public CrystalRoamer( CrystalLand land , CrystalBirdSO q , Roams roams , Func<double> rnd , bool wet , Point? start = null , Func<double , double , double> allow = null , List<Point> places = null , List<Point> path = null , List<Neighbor> others = null , Func<double , double , double> homeArea = null , List<LandThing> own = null , Func<double , double , double> away = null , double pulls = 0 , double sees = 1 , List<Point> trips = null )
    {
        this.away = away; this.pulls = pulls; this.sees = sees; if ( trips != null ) this.trips = trips;
        this.land = land; this.rnd = rnd; this.wet = wet; this.allow = allow; this.homeArea = homeArea; this.roams = roams; if ( own != null ) this.own.AddRange( own ); if ( others != null ) this.others = others;
        likes = q.likes; wants = q.lookingFor; around = q.around;
        need = new double[wants.Length]; for ( int k = 0; k < need.Length; k++ ) need[k] = rnd() * .6;
        for ( int i = 0; i < 3; i++ ) slow[i] = rnd() * 99;
        bool given = path != null && path.Count > 1; this.path = given ? path : null;
        home = start ?? ( places != null && places.Count > 0 ? places[0] : given ? path[0] : First() );
        known.Add( home );
        if ( places != null && places.Count > 0 ) { known.Clear(); known.AddRange( places ); }
        else if ( roams == Roams.MakesRounds || roams == Roams.Migrates || roams == Roams.FollowsAPath && !given ) {
            bool far = roams == Roams.Migrates;
            while ( known.Count < Math.Max( 2 , around.placesItKnows ) ) { Point b; if ( !Best( home.x , home.z , far ? land.size : Max( 150 , around.homeSize * 6 ) , known , 60 , out b ) ) break; known.Add( b ); }
            if ( !far && known.Count > 2 ) {
                double X = 0 , Z = 0; foreach ( Point b in known ) { X += b.x / known.Count; Z += b.z / known.Count; }
                known.Sort( ( a , b ) => Math.Atan2( a.z - Z , a.x - X ).CompareTo( Math.Atan2( b.z - Z , b.x - X ) ) );
                at = known.FindIndex( b => Same( b , home ) );
            }
            if ( roams == Roams.FollowsAPath ) this.path = Own();
        }
        area = known[at]; spot = area; stay = Long(); p = area;
        high = Mix( likes.aboveGround.x , likes.aboveGround.y , .5 );
        Route();
    }
    static bool Same( Point a , Point b ) { return a.x == b.x && a.z == b.z; }
    double Long() { return 60 * Mix( around.staysInAPlace.x , around.staysInAPlace.y , rnd() ); }

    // a path of its own , when nobody gave it one: a bent line through the places it likes
    List<Point> Own()
    {
        int n = known.Count; bool round = around.pathEnds == PathEnds.Loops && n > 2;
        if ( n < 2 ) return null;
        var R = new List<Point>();
        Func<int , Point> k = i => known[round ? ( i % n + n ) % n : Math.Max( 0 , Math.Min( n - 1 , i ) )];
        for ( int i = 0; i < ( round ? n : n - 1 ); i++ ) for ( int j = 0; j < 8; j++ ) {
            double u = j / 8.0; Point a = k( i - 1 ) , b = k( i ) , c = k( i + 1 ) , d = k( i + 2 );
            R.Add( new Point( Cl( Bent( a.x , b.x , c.x , d.x , u ) , 0 , land.size ) , Cl( Bent( a.z , b.z , c.z , d.z , u ) , 0 , land.size ) ) );
        }
        if ( !round ) R.Add( new Point( known[n - 1].x , known[n - 1].z ) );
        return R;
    }
    static double Bent( double a , double b , double c , double d , double t ) { return .5 * ( 2 * b + ( c - a ) * t + ( 2 * a - 5 * b + 4 * c - d ) * t * t + ( 3 * b - a - 3 * c + d ) * t * t * t ); }

    // the path as even steps of two meters
    void Route()
    {
        road = null;
        if ( path == null || path.Count < 2 ) return;
        Point a0 = path[0] , a9 = path[path.Count - 1];
        loop = around.pathEnds == PathEnds.Loops && Hyp( a0.x - a9.x , a0.z - a9.z ) < land.size * .5;
        var Q = new List<Point>( path ); if ( loop ) Q.Add( a0 );
        road = new List<Point>(); double left = 0;
        for ( int i = 0; i < Q.Count - 1; i++ ) {
            Point a = Q[i] , b = Q[i + 1]; double d = Hyp( b.x - a.x , b.z - a.z ) , s = left;
            for ( ; s < d; s += 2 ) road.Add( new Point( Mix( a.x , b.x , s / d ) , Mix( a.z , b.z , s / d ) , Mix( a.up , b.up , s / d ) ) );
            left = s - d;
        }
        if ( road.Count < 2 ) road = null;
    }

    // ── how much it likes a square
    double Of( int k ) { switch ( k ) { case 0: return likes.valleysToRidges; case 1: return likes.forests; case 2: return likes.rivers; case 3: return likes.openSea; case 4: return likes.cliffs; case 5: return likes.flowers; case 6: return likes.openFields; case 7: return likes.ruins; default: return likes.shelterToWind; } }
    public double Like( int i )
    {
        double y = land.y[i];
        if ( wet ? y > -.3 : y < .5 ) return -99;
        double s = 0;
        for ( int k = 0; k < 9; k++ ) { double w = Of( k ); s += w * land.F[k][i] * ( w < 0 ? 1.3 : 1 ); }
        double h = Max( 0 , y ) / land.peak;
        s -= 4 * ( Max( 0 , likes.islandHeight.x - h ) + Max( 0 , h - likes.islandHeight.y ) );
        if ( !wet ) s -= 1.2 * Sm( .8 , 1.5 , land.steep[i] ) * ( 1 - Max( 0 , likes.cliffs ) );
        int X = i % CrystalLand.N , Z = i / CrystalLand.N , e = Math.Min( Math.Min( X , CrystalLand.N - 1 - X ) , Math.Min( Z , CrystalLand.N - 1 - Z ) );
        if ( e < 9 ) s -= .25 * ( 9 - e );
        return s;
    }

    double May( double x , double z , bool home ) { return ( allow != null ? allow( x , z ) : 1 ) * ( home && homeArea != null ? homeArea( x , z ) : 1 ); }

    struct Pick { public double x , z , s; }
    readonly List<Pick> P = new List<Pick>();
    bool Draw( double top , double sharp , out Point q )
    {
        double w = 0; foreach ( Pick c in P ) w += Exp( ( c.s - top ) * sharp );
        double u = rnd() * w;
        foreach ( Pick c in P ) { u -= Exp( ( c.s - top ) * sharp ); if ( u <= 0 ) { q = new Point( c.x , c.z ); return true; } }
        q = new Point( P[0].x , P[0].z ); return true;
    }

    // looks at so many places and takes one of the good ones: the pickier , the nearer to the very best
    bool Best( double x , double z , double reach , List<Point> not , int many , out Point q )
    {
        P.Clear(); double top = -1e9;
        for ( int k = 0; k < many; k++ ) {
            double a = rnd() * TAU , d = reach * Sqrt( rnd() ) , X = x + Cos( a ) * d , Z = z + Sin( a ) * d;
            if ( !land.Inside( X , Z ) || within != null && !within( X , Z ) ) continue;
            double s = Like( land.At( X , Z ) );
            if ( s < -50 ) continue;
            double g = May( X , Z , roams <= Roams.Wanders ); if ( g < .02 ) continue; s += g - 1 - 4.5 * Out( X , Z );
            if ( not != null ) foreach ( Point c in not ) s -= 2.2 * Sm( Max( land.size * ( roams == Roams.Migrates ? .42 : .08 ) , around.homeSize * 2 ) , 0 , Hyp( c.x - X , c.z - Z ) );
            foreach ( Neighbor o in others ) s -= ( .25 + 1.6 * o.mine ) * Sm( o.r + around.homeSize , o.r * .4 , Hyp( o.hx - X , o.hz - Z ) );
            if ( youAreHere && likes.nearYou != 0 ) s += 1.4 * likes.nearYou * Sm( 160 , 20 , Hyp( you.x - X , you.z - Z ) );
            P.Add( new Pick { x = X , z = Z , s = s } ); top = Max( top , s );
        }
        if ( P.Count == 0 ) { q = new Point( x , z ); return false; }
        return Draw( top , Mix( 1.6 , 14 , likes.picky ) , out q );
    }
    Point Good( double x , double z , double reach , int many ) { Point q; Best( x , z , reach , null , many , out q ); return q; }

    // how many of the things it looks for it would find round there
    double Finds( double x , double z )
    {
        double reach = roams == Roams.StaysPut ? Max( around.homeSize * 2 , 30 ) : around.homeSize * 4 + 60 , s = 0;
        for ( int k = 0; k < wants.Length; k++ ) foreach ( LandThing t in land.things ) if ( t.what == wants[k].what && Hyp( t.x - x , t.z - z ) < reach + t.r ) { s += wants[k].howMuch; break; }
        if ( own.Count > 0 ) foreach ( LandThing t in own ) if ( Hyp( t.x - x , t.z - z ) < reach + t.r ) { s += .4; break; }
        return s;
    }
    // where home is: it looks at all of the land once
    Point First()
    {
        P.Clear(); double c = land.cell;
        for ( int j = 1; j < CrystalLand.N - 1; j += 2 ) for ( int i = 1; i < CrystalLand.N - 1; i += 2 ) {
            double x = ( i + rnd() ) * c , z = ( j + rnd() ) * c , s = Like( land.At( x , z ) );
            if ( s < -50 ) continue;
            double g = May( x , z , true ); if ( g < .02 ) continue; s += g - 1;
            foreach ( Neighbor o in others ) s -= ( .25 + 1.6 * o.mine ) * Sm( o.r + around.homeSize , o.r * .4 , Hyp( o.hx - x , o.hz - z ) );
            P.Add( new Pick { x = x , z = z , s = s } );
        }
        P.Sort( ( a , b ) => a.s != b.s ? b.s.CompareTo( a.s ) : a.x.CompareTo( b.x ) );
        if ( P.Count > 180 ) P.RemoveRange( 180 , P.Count - 180 );
        double top = -1e9;
        for ( int i = 0; i < P.Count; i++ ) { Pick b = P[i]; b.s += .45 * Finds( b.x , b.z ); P[i] = b; top = Max( top , b.s ); }
        if ( P.Count == 0 ) { nowhere = true; return new Point( land.size / 2 , land.size / 2 ); }
        Point q; Draw( top , Mix( 4 , 16 , likes.picky ) , out q ); return q;
    }
    public bool nowhere;                                    // there is no place on this land it can live

    // ── where to next
    void Next()
    {
        if ( roams == Roams.StaysPut || roams == Roams.FollowsYou ) return;
        Point here = area; Point? to = null;
        if ( night > .5 && around.faithful > rnd() ) to = home;
        if ( to == null && ( roams == Roams.MakesRounds || roams == Roams.Migrates ) ) { at = ( at + 1 ) % known.Count; to = known[at]; }
        // out of its own place: back , sooner or later. In it: every now and then off to see somewhere else
        if ( to == null && Out( here.x , here.z ) > .5 * rnd() + .1 ) to = home;
        if ( to == null && trips.Count > 0 && rnd() < .30 + .5 * ( 1 - pulls ) ) to = trips[(int)Floor( rnd() * .9999 * trips.Count )];
        if ( to == null && rnd() < around.faithful * .5 && !Same( here , home ) ) to = home;
        if ( to == null ) {
            List<Point> old = known.FindAll( c => !Same( c , here ) && Hyp( c.x - here.x , c.z - here.z ) < Max( 220 , around.homeSize * 8 ) * sees );
            if ( known.Count >= around.placesItKnows && old.Count > 0 && rnd() < .7 ) to = old[(int)Floor( rnd() * old.Count )];
            else {
                Point b; Best( here.x , here.z , Max( 110 , around.homeSize * 5 ) * sees , new List<Point> { here } , 50 , out b );
                to = b; known.Add( b );
                if ( known.Count > around.placesItKnows ) { int k = known.FindIndex( c => !Same( c , b ) && !Same( c , home ) ); if ( k >= 0 ) known.RemoveAt( k ); }
            }
        }
        Head( to.Value );
    }
    void Head( Point to )
    {
        double d = Hyp( to.x - p.x , to.z - p.z ); way.Clear();
        if ( d > 90 && rnd() < around.stopsOnTheWay ) {
            double u = .35 + .3 * rnd() , v = .35 + .3 * rnd();
            Point q = Good( Mix( p.x , to.x , u ) , Mix( p.z , to.z , v ) , d * .22 , 24 );
            way.Add( new Stop { p = q , t = 60 * around.staysInAPlace.x * ( .25 + .35 * rnd() ) } );
        }
        laps++; area = to; stay = Long(); Drop(); moveIn = 0; spot = way.Count > 0 ? way[0].p : to;
    }
    void Drop() { doing = -1; thing = null; found = false; whose = null; }
    // begin somewhere along the path , 0 to 1 , so that a second flock isn't on top of the first
    public void From( double u ) { if ( road == null ) return; along = u * ( road.Count - 1 ); spot = area = road[(int)along]; }
    // go there now , whatever it was going to do
    public void Go( Point to ) { Head( to ); }

    // looks round for one of those
    LandThing Seek( int k )
    {
        Want w = wants[k]; LandThing b = null; double s = 1e9 , leash = roams == Roams.StaysPut ? Max( around.homeSize * 2 , 30 ) : 1e9; Neighbor of = null;
        Action<double , double , double , Neighbor> one = ( x , z , r , o ) => {
            double d = Hyp( x - p.x , z - p.z );
            if ( within != null && !within( x , z ) ) return;
            if ( d > w.seesFrom * sees + r || Hyp( x - area.x , z - area.z ) > leash + r ) return;
            double e = d * ( .75 + .5 * rnd() ) + ( hasLast && Hyp( x - last.x , z - last.z ) < 6 ? 60 : 0 ) + 140 * Out( x , z );
            if ( e < s ) { s = e; b = new LandThing { x = x , z = z , r = r , what = w.what }; of = o; }
        };
        if ( w.what == Thing.You ) { if ( youAreHere ) one( you.x , you.z , 4 , null ); }
        else if ( w.what == Thing.Company ) { foreach ( Neighbor o in others ) one( o.x , o.z , 6 , o ); }
        else foreach ( LandThing o in land.things ) if ( o.what == w.what ) {
            if ( wet && land.y[land.At( o.x , o.z )] > .5 ) continue;
            double a = rnd() * TAU , r = Min( o.r , 40 ) * Sqrt( rnd() ) * .8; one( o.x + Cos( a ) * r , o.z + Sin( a ) * r , Min( o.r , 30 ) , null );
        }
        foreach ( LandThing o in own ) if ( o.what == w.what ) one( o.x , o.z , o.r , null );
        whose = of;
        return b;
    }

    double S1( int i ) { return .5 + .5 * Sin( slow[i] * TAU ) * Cos( slow[i] * 2.7 + i ); }
    static readonly double[] SLOW = { .021 , .034 , .013 };

    // dt: seconds. at: where the flock is , speed: how fast it flies , in meters
    public void Step( double dt , Point now , double speed )
    {
        p = now; clock += dt;
        for ( int i = 0; i < 3; i++ ) slow[i] += dt * SLOW[i];

        // along a path , or after you
        if ( roams == Roams.FollowsYou && youAreHere ) {
            // not forever: after a while it has had enough , sits down somewhere , and comes after you again later. And when you are too far off it doesn't bother
            bool far0 = Hyp( you.x - p.x , you.z - p.z ) > 320 * sees;
            if ( ( fancy -= dt ) < 0 || far0 != wasFar ) {
                bored = far0 || fancy < 0 && !bored; fancy = bored ? 25 + 35 * rnd() : 40 + 70 * rnd(); wasFar = far0;
                if ( bored ) { Point q; if ( far0 || !Best( p.x , p.z , 45 , null , 24 , out q ) ) q = home; spot = area = q; Drop(); }
            }
        }
        if ( roams == Roams.FollowsYou && youAreHere && !bored ) {
            area = new Point( you.x , you.z ); double a = slow[1] * TAU , r = around.homeSize * ( .35 + .4 * S1( 0 ) );
            if ( doing < 0 ) spot = new Point( you.x + Cos( a ) * r , you.z + Sin( a ) * r );
        }
        if ( roams == Roams.FollowsAPath && road != null && !ended ) {
            int n = road.Count;
            if ( rest > 0 ) { rest -= dt; if ( rest <= 0 ) t2 = 0; }
            else {
                double lead = Max( 9 , speed * 1.4 ) , gap = Hyp( spot.x - p.x , spot.z - p.z );
                along += dir * speed * dt / 2 * Cl( ( lead * 2.2 - gap ) / lead , 0 , 1.5 );
                if ( along >= n || along < 0 ) {
                    laps++;
                    if ( loop ) along = ( along % n + n ) % n;
                    else if ( around.pathEnds == PathEnds.Once ) { ended = true; along = n - 1; }
                    else { dir = -dir; along = Cl( along , 0 , n - 1 ); }
                }
                int i = (int)Cl( Floor( along ) , 0 , n - 1 ); Point a = road[i] , b = road[(int)Cl( i + 4 * dir , 0 , n - 1 )];
                double d = Hyp( b.x - a.x , b.z - a.z ); if ( d == 0 ) d = 1;
                double off = ( 1 - around.holdsToPath ) * Max( 10 , around.homeSize * .6 ) * 2 * ( S1( 1 ) - .5 );
                spot = new Point( a.x - ( b.z - a.z ) / d * off * dir , a.z + ( b.x - a.x ) / d * off * dir ); area = spot; over = a.up; t2 += dt;
                if ( around.stopsOnTheWay > 0 && t2 > 45 && rnd() < dt * around.stopsOnTheWay / 40 ) rest = 60 * around.staysInAPlace.x * ( .3 + .5 * rnd() );
            }
        }
        double D = Hyp( spot.x - p.x , spot.z - p.z ); bool onPath = roams == Roams.FollowsAPath && road != null && !ended && !( rest > 0 );

        // on the way , or there
        double size = around.homeSize , far = onPath ? 1 : Sm( size * .4 + 14 , size * .4 + 42 , D );
        going += ( far - going ) * ( 1 - Exp( -dt * 1.5 ) );
        if ( way.Count > 0 && D < 14 ) { Stop w = way[0]; w.t -= dt; if ( w.t <= 0 ) { way.RemoveAt( 0 ); spot = area; } }
        bool here = way.Count == 0 && Hyp( area.x - p.x , area.z - p.z ) < size + 25;
        if ( here && !onPath ) {
            stay -= dt; moveIn -= dt;
            if ( doing < 0 && moveIn <= 0 && roams != Roams.FollowsYou ) {
                moveIn = 14 + 34 * rnd();
                if ( size > 16 ) { Point q; if ( Best( area.x , area.z , size , new List<Point> { p } , 14 , out q ) ) spot = q; } else spot = area;
            }
            if ( roams != Roams.StaysPut && roams < Roams.FollowsAPath && !carry ) {
                bool atHome = Same( area , home ) && around.faithful > .25; double late1 = -60 * around.staysInAPlace.y; bool go = false;
                switch ( around.leavesWhen ) {
                    case LeavesWhen.TimeIsUp:     go = stay <= 0; break;
                    case LeavesWhen.FoodRunsOut:  go = food < .15 || stay < late1; break;
                    case LeavesWhen.WeatherTurns: go = rainy > .5 != wasRain > .5 || stay < late1; break;
                    case LeavesWhen.ItGetsScared: go = scare > .6 || stay < late1; break;
                    default:                      go = task || stay < 2 * late1; break;
                }
                if ( go && !( night > .5 && atHome ) ) { task = false; scare = 0; food = 1; Next(); }
            }
        }
        wasRain = rainy;
        bool dark = night > .5;
        if ( dark && !wasDark && roams != Roams.FollowsAPath && roams != Roams.FollowsYou && !Same( area , home ) && rnd() < around.faithful ) Head( home );
        wasDark = dark;

        // what it is looking for. Each of them grows until it is worth looking , and is gone for a while once it was found
        if ( need.Length != wants.Length ) { need = new double[wants.Length]; Drop(); }
        for ( int k = 0; k < wants.Length; k++ ) if ( k != doing ) need[k] = Cl( need[k] + dt / Max( 5 , wants[k].againAfter ) * ( wants[k].what == Thing.Shelter ? 1 + 3 * rainy * Max( 0 , -likes.rain ) : 1 ) , 0 , 1.2 );
        if ( carry && Hyp( home.x - p.x , home.z - p.z ) < 12 ) { carry = false; spot = area; moveIn = 4; }
        if ( doing < 0 && !carry && !onPath && going < .5 ) {
            int b = -1; double s = .72;
            for ( int k = 0; k < wants.Length; k++ ) { double v = need[k] * ( .55 + .6 * wants[k].howMuch ); if ( v > s ) { s = v; b = k; } }
            if ( b >= 0 && ( look -= dt ) <= 0 ) {
                look = 2 + 3 * rnd(); LandThing o = Seek( b );
                if ( o != null ) { doing = b; thing = o; spot = new Point( o.x , o.z ); found = false; t = Mix( wants[b].staysFor.x , wants[b].staysFor.y , rnd() ); } else need[b] *= .8;
            }
        }
        if ( doing >= 0 ) {
            Want w = wants[doing];
            if ( w.what == Thing.You && youAreHere ) { thing.x = you.x; thing.z = you.z; spot = new Point( thing.x , thing.z ); }
            else if ( w.what == Thing.Company && whose != null ) { thing.x = whose.x; thing.z = whose.z; spot = new Point( thing.x , thing.z ); }
            if ( !found && D < 9 + Min( thing.r , 8 ) ) found = true;
            t -= found ? dt : dt * .12;
            if ( t <= 0 || w.what == Thing.You && !youAreHere ) {
                bool got = found; need[doing] = got ? 0 : .35; last = new Point( thing.x , thing.z ); hasLast = true;
                Drop();
                if ( got && w.whenFound == WhenFound.CollectsIt ) { carry = true; spot = home; } else { spot = area; moveIn = 6; }
            }
        }

        // how high over the land
        Want on = doing >= 0 && found ? wants[doing] : null; bool rise = on != null && on.what == Thing.RisingAir;
        double lo = likes.aboveGround.x , hi = likes.aboveGround.y , h = Mix( lo , hi , S1( 2 ) ) , fly = Mix( around.travelHeight.x , around.travelHeight.y , S1( 0 ) );
        if ( onPath && over > 1 ) fly = over;
        if ( rise ) h = Max( h , Mix( hi , hi * 1.6 + 20 , Cl( 1 - t / Max( 1 , on.staysFor.y ) ) ) );
        if ( on != null && on.whenFound != WhenFound.CirclesIt && !rise ) h = Min( h , lo );
        high += ( Mix( h , fly , going ) - high ) * ( 1 - Exp( -dt * .5 ) );
    }

    // what it does at the thing it found , this moment
    public WhenFound? Act { get { return doing >= 0 && found ? wants[doing].whenFound : (WhenFound?)null; } }

    // in words
    static readonly string[] SOME = { "something to eat" , "water" , "a place to sit" , "a nest" , "flowers" , "company" , "somewhere to hide" , "rising air" , "something shiny" , "you" };
    static readonly string[] THE  = { "food" , "the water" , "its perch" , "the nest" , "the flowers" , "the others" , "its hiding place" , "the rising air" , "something shiny" , "you" };
    static readonly string[] DOES = { "Eating at " , "Sitting at " , "Circling " , "Picking up " , "Hiding at " , "Playing with " };
    public string Says()
    {
        if ( carry ) return "Carrying something home";
        if ( doing >= 0 ) { Want w = wants[doing]; return found ? DOES[(int)w.whenFound] + THE[(int)w.what] : "Off to find " + SOME[(int)w.what]; }
        if ( roams == Roams.FollowsAPath && road != null ) return ended ? "At the end of its path" : rest > 0 ? "Resting along its path" : "Following its path";
        if ( roams == Roams.FollowsYou ) return bored ? "Had enough of you for now" : youAreHere ? "Keeping near you" : "Looking for you";
        if ( way.Count > 0 ) return going > .5 ? "Stopping on the way" : "Resting on the way";
        bool atHome = Same( area , home );
        if ( going > .5 ) return atHome && roams != Roams.StaysPut ? "On its way home" : roams == Roams.Migrates ? "Migrating" : "Off to the next place";
        return atHome ? "At home" : "Staying a while";
    }
}
}
