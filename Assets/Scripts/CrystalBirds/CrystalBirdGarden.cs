using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LivingBirds;
using OceanRenderer = Crest.OceanRenderer;    // only this: Crest has a Range of its own , and [Range] would mean either
using UnityEngine;
using WrenUtils;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Where crystal birds live. Put one in a scene with a terrain and say which kinds.
//
// Each kind gets a home of its own , on flat ground or on the water , whichever it likes , with a few of them living round it. Every one of them
// is the same thing underneath ( CrystalBird ): one mind , one way of being held up by the air , and everything else comes out of its asset.
// Change the asset while the game runs and the ones that are flying change with it.
//
// Menu: Bird Island > Birds > Open crystal birds , or > Put crystal birds in this scene
// They live in the Scene view too , without playing ( CrystalBirdGarden.WhileYouEdit ).
[ExecuteAlways]
public partial class CrystalBirdGarden : MonoBehaviour
{
    public enum Crystals { ByDistance , TheBirdItself , ACornerMore , MoreFeathers , AllOfThem }

    [Header( "Who lives here" )]
    [Tooltip( "Each of these is one kind. Empty: every one in Resources/DesignConfigs/GemBirds." )]
    public List<CrystalBirdSO> kinds = new List<CrystalBirdSO>();
    [Range( 1 , 24 )]
    [Tooltip( "Kinds that fly in a shape ( Flocks ) come this many at a time. The others bring as many as their own Together says , and one more." )]
    public int inAFlock = 7;
    [Range( .1f , 4f )]
    [Tooltip( "At .7 most of them are about three wide." )]
    public float size = .7f;

    [Header( "Where" )]
    [Tooltip( "Empty: the terrain under this object." )]
    public Terrain terrain;
    [Tooltip( "How far from this object they live." )]
    public float reach = 330f;
    [Tooltip( "From one home to the next." )]
    public float apart = 23f;
    [Tooltip( "Height of the sea. The game's own sea is used when there is one." )]
    public float water = 0f;
    public int   seed = 7;
    [Range( 0f , 3f )]
    [Tooltip( "How gusty it is." )]
    public float wind = .75f;

    [Header( "How they live" )]
    [Tooltip( "Off: they all live close together round this object , to look at them. On: each kind goes where it likes on the whole island , looks for what it wants , and wanders , makes rounds or migrates , the way its asset says. That opens the cages too." )]
    public bool goWhereTheyLike = false;
    [Tooltip( "Only the flocks that have a Crystal Bird Place in the scene , like the ones in cages , and the painted ones. Off: one flock of every kind above lives here as well." )]
    public bool onlyPlaces = false;
    [Range( 0f , 1f )]
    [Tooltip( "The game's own rain counts too." )]
    public float rain = 0f;
    [Range( 0f , 1f )]
    [Tooltip( "The game's own night counts too. The faithful ones go home for it." )]
    public float night = 0f;

    [Header( "How many crystals" )]
    [Tooltip( "By distance: the closer , the more of them. Any of the others is for all birds , wherever they are." )]
    public Crystals detail = Crystals.ByDistance;
    [Tooltip( "Closer than this they have all of them , at size 1. Twice as far: one level less , and again." )]
    public float allOfThemWithin = 9f;

    [Header( "Work" )]
    [Tooltip( "Within this their feathers mind each other and they have shadows." )]
    public float near = 55f;
    [Tooltip( "Further than this they are neither moved nor drawn." )]
    public float far = 420f;
    [Tooltip( "Birds that move at once. When there are more within Far , the nearest ones do. This is what costs the CPU." )]
    public int mostAwake = 600;

    [Header( "Seeing" )]
    [Tooltip( "Says who the bird in the middle of your view is , and what is on its mind." )]
    public bool showNames = true;
    [Tooltip( "They notice you , and leave when you come too close." )]
    public bool theyMindYou = true;

    public class Home
    {
        public CrystalBirdSO kind;
        public CrystalFlock  flock;
        public Vector3 at;                          // its ground
        public bool    wet , awake , close;
        public int     steps;                       // to take this frame
        public string  broken;                      // what went wrong , if anything did
        public readonly List<Gone> away = new List<Gone>();                 // those you caught , and those that are in the sea
        public Vector3?  top;                       // the ones that go down the hill live here , and don't move house
        public readonly List<float> shown = new List<float>();              // for each bird: how many crystals , 1 to 4 , on its way there
        public readonly List<Ringed> rings = new List<Ringed>();
        public readonly List<Dropped> drops = new List<Dropped>();
        public readonly List<Bubble> bubbles = new List<Bubble>();

        // the part above the mood. Without it they stay round their home
        public CrystalBirdGarden garden;
        public CrystalBirdPlace  place;
        public PaintedBirds.Crystals paint;         // the row it was painted with , if it was
        public float             scale = 1f;        // how big these are , of what they would be here ( Size )
        public CrystalRoamer     roamer;
        public Neighbor          me;
        public Vector3[]         perches = new Vector3[0];
        public readonly List<CrystalBirdTree.Grip> grips = new List<CrystalBirdTree.Grip>();         // its share of the real trees round here
        public double            high;              // how high over the land they live , this moment , in meters more than they would by themselves
        public Vector3           now;               // where they are
        internal V3              middle;
        internal Vector3         off;               // for those that dive: how far from where they think they are the sea is deep enough
        internal LandThing       at_;
        internal float           since , roosts , bored;
        // in a cage: the middle of it , half its size , and which way it is turned
        public   bool            caged;
        internal Vector3         mid , half;
        internal double          turnC = 1 , turnS;
        internal bool Inside( double x , double z , double room ) { x -= mid.x; z -= mid.z; return Abs( x * turnC - z * turnS ) < half.x - room && Abs( x * turnS + z * turnC ) < half.z - room; }
        public Vector3 Now( float size ) { return roamer != null ? now : at; }
        public int Many { get { return flock.birds.Count + away.Count; } }
    }
    public class Gone { public CrystalBird b; public float ready , seen; }
    public struct Ringed  { public V3 p; public float r , t , T; public double floor; }
    public struct Bubble  { public V3 p , v; public double r , t; }
    public struct Dropped { public V3 p , v; public float t; public double floor; }

    public readonly List<Home> homes = new List<Home>();
    [Header( "When it happens" )]
    [Tooltip( "You caught one. Says which kind and where." )]
    public CaughtOne onCatch = new CaughtOne();
    [Tooltip( "You chased one until it was out of breath , and followed it home." )]
    public CaughtOne onFollowHome = new CaughtOne();
    [Serializable] public class CaughtOne : UnityEngine.Events.UnityEvent<CrystalBirdSO , Vector3> { }
    [NonSerialized] public Transform standIn;       // you , when there's no wren

    CrystalBirdDraw draw;                           // made when it starts: Unity doesn't let a component make these any sooner
    readonly Plane[] seen = new Plane[6];
    float[,] heights; Vector3 origin , ground;      // the terrain , as numbers any thread can read
    int      across;
    double   late;
    Vector3  youWas;
    List<CrystalBirdSO> was = new List<CrystalBirdSO>();
    GUIStyle big , small;

    // the sea and the terrain it found. What you set yourself stays as you set it , or finding them while you edit would change your scene
    public float Sea { get { return seaAt; } }
    float seaAt , waterWas; Terrain landOn , terrainWas;
    float passed , clock;                           // seconds since the last time , and all of them. While you edit Unity's own don't run
    bool  live;                                     // the game runs , and this is part of it

    // ── The land ────────────────────────────────────────────────────────────────────────────────
    void ReadLand()
    {
        seaAt = waterWas = water; landOn = terrainWas = terrain;
        if ( OceanRenderer.Instance != null ) seaAt = OceanRenderer.Instance.SeaLevel;
        if ( landOn == null )
            foreach ( Terrain t in Terrain.activeTerrains ) { Vector3 l = transform.position - t.transform.position; if ( l.x >= 0f && l.z >= 0f && l.x <= t.terrainData.size.x && l.z <= t.terrainData.size.z ) { landOn = t; break; } }
        heights = null;
        if ( landOn == null ) { Debug.LogWarning( "[Crystal birds] no terrain here , so they live on a flat floor as high as this object." , this ); return; }
        TerrainData d = landOn.terrainData;
        across  = d.heightmapResolution;
        heights = d.GetHeights( 0 , 0 , across , across );
        origin  = landOn.transform.position;
        ground  = d.size;
    }

    // how high the land is there , the sea left out
    public double Land( double x , double z )
    {
        if ( heights == null ) return _flat;
        double u = Cl( ( x - origin.x ) / ground.x ) * ( across - 1 ) , w = Cl( ( z - origin.z ) / ground.z ) * ( across - 1 );
        int i = Math.Min( (int)u , across - 2 ) , j = Math.Min( (int)w , across - 2 );
        u -= i; w -= j;
        double y = origin.y + ground.y * Mix( Mix( heights[j , i] , heights[j , i + 1] , u ) , Mix( heights[j + 1 , i] , heights[j + 1 , i + 1] , u ) , w ) , off = Beyond( x , z );
        return off > 0 ? Min( y , seaAt ) - Min( 80 , off * 3 ) : y;
    }
    // how far past the end of the terrain that is. Out there the sea has no floor
    double Beyond( double x , double z ) { return Hyp( Max( 0 , Max( origin.x - x , x - origin.x - ground.x ) ) , Max( 0 , Max( origin.z - z , z - origin.z - ground.z ) ) ); }

    // An island's own sea is often only knee deep. Those that dive live past the end of it then , where it is deep. How far that is from here
    // how big the birds of one flock are: the size of everybody here , and what was asked for these
    public float Size( Home h ) { return size * h.scale; }
    float Needs( CrystalBirdSO q ) { return CrystalBird.Swims( q ) ? ( q.water.deep.y * .7f + 1.6f ) * size : 0f; }
    Vector3 Offshore( Vector3 p , float needs )
    {
        if ( heights == null || needs <= 0f || Land( p.x , p.z ) < seaAt - needs ) return Vector3.zero;
        float out_ = 34f * Mathf.Max( .5f , size ) , w = p.x - origin.x , e = origin.x + ground.x - p.x , s = p.z - origin.z , n = origin.z + ground.z - p.z , near = Mathf.Min( Mathf.Min( w , e ) , Mathf.Min( s , n ) );
        return near == w ? Vector3.left * ( w + out_ ) : near == e ? Vector3.right * ( e + out_ ) : near == s ? Vector3.back * ( s + out_ ) : Vector3.forward * ( n + out_ );
    }
    // the places nearest to this object that are deep enough
    List<Vector3> Deep( List<Vector3> wet , float needs )
    {
        List<Vector3> l = wet.FindAll( p => Land( p.x , p.z ) < seaAt - needs ); if ( l.Count > 0 ) return l;
        Vector3 c = transform.position; float out_ = 34f * Mathf.Max( .5f , size );
        for ( float t = 0f; t <= 1f; t += .02f ) {
            float x = origin.x + ground.x * t , z = origin.z + ground.z * t;
            l.Add( new Vector3( x , seaAt , origin.z - out_ ) ); l.Add( new Vector3( x , seaAt , origin.z + ground.z + out_ ) ); l.Add( new Vector3( origin.x - out_ , seaAt , z ) ); l.Add( new Vector3( origin.x + ground.x + out_ , seaAt , z ) );
        }
        l.Sort( ( a , b ) => Flat2( a - c ).CompareTo( Flat2( b - c ) ) );
        return l;
    }
    double _flat;

    // ── The way down to the sea , for those that slide. The same one the penguins have
    BirdLand hill; readonly List<BirdSlope> slopes = new List<BirdSlope>();
    BirdLand Hill()
    {
        if ( hill != null ) return hill;
        hill = new BirdLand { water = seaAt , groundAt = ( x , z ) => (float)Land( x , z ) };
        if ( landOn != null && heights != null ) foreach ( TreeInstance t in landOn.terrainData.treeInstances ) hill.Add( new LivingBirds.BirdPlace { offer = Offer.Trunk , pos = origin + new Vector3( t.position.x * ground.x , t.position.y * ground.y , t.position.z * ground.z ) } );
        return hill;
    }
    BirdSlope Slope( Vector3 p )
    {
        foreach ( BirdSlope s in slopes ) if ( ( s.middle - p ).sqrMagnitude < 8100f && s.Way( p ).sqrMagnitude > .01f ) return s;
        BirdSlope made = new BirdSlope( Hill() , p , 160f , 4f , 60f ); slopes.Add( made ); return made;
    }
    // Where they live , then: right here if there is a way down , or else the best place to jump from round here
    Vector3 TopOf( BirdSlope s , Vector3 p , bool exactly )
    {
        Vector3 to = exactly && s.Way( p ).sqrMagnitude > .01f && Land( p.x , p.z ) > seaAt + 3 ? p : s.top; to.y = (float)Floor( to.x , to.z ); return to;
    }
    // and what a bird would stand on
    double Floor( double x , double z ) { return Max( Land( x , z ) , seaAt ); }

    double Steep( double x , double z , double s ) { return Hyp( Land( x + s , z ) - Land( x - s , z ) , Land( x , z + s ) - Land( x , z - s ) ) / ( 2 * s ); }

    // ── What the land has to offer ──────────────────────────────────────────────────────────────
    public CrystalLand land;
    Vector3 corner;                                 // of the land , at the height of the sea
    IslandData island;

    public Vector3 World( CrystalRoamer.Point p ) { float x = corner.x + (float)p.x , z = corner.z + (float)p.z; return new Vector3( x , (float)Floor( x , z ) , z ); }
    CrystalRoamer.Point Down( Vector3 v ) { return new CrystalRoamer.Point( v.x - corner.x , v.z - corner.z , Max( 0 , v.y - Floor( v.x , v.z ) ) ); }

    // looks at all of it once: the hills , the water , the trees , what you painted and what you marked
    void ReadIsland()
    {
        const int N = CrystalLand.N;
        double wide = heights != null ? Math.Max( ground.x , ground.z ) : reach * 2;
        corner = heights != null ? new Vector3( origin.x , seaAt , origin.z ) : new Vector3( transform.position.x - reach , seaAt , transform.position.z - reach );
        double[] y = new double[N * N]; double c = wide / N;
        for ( int j = 0; j < N; j++ ) for ( int i = 0; i < N; i++ ) {
            double x = corner.x + ( i + .5 ) * c , z = corner.z + ( j + .5 ) * c;
            bool off = heights != null && ( x > origin.x + ground.x || z > origin.z + ground.z );
            double s = 0; for ( int k = 0; k < 4; k++ ) s += Land( x + ( k % 2 - .5 ) * c * .5 , z + ( k / 2 - .5 ) * c * .5 );
            y[j * N + i] = off ? -30 : heights == null ? 5 : s / 4 - seaAt;
        }
        var marks = new List<LandMark>();
        foreach ( CrystalBirdMark m in FindObjectsOfType<CrystalBirdMark>() ) marks.Add( new LandMark { what = m.what , x = m.transform.position.x - corner.x , z = m.transform.position.z - corner.z , r = m.radius } );
        foreach ( PerchPoint  p in FindObjectsOfType<PerchPoint>()  ) marks.Add( new LandMark { what = MarkOf.Perch , x = p.transform.position.x - corner.x , z = p.transform.position.z - corner.z , r = 1 } );
        foreach ( UpdraftZone u in FindObjectsOfType<UpdraftZone>() ) marks.Add( new LandMark { what = MarkOf.RisingAir , x = u.transform.position.x - corner.x , z = u.transform.position.z - corner.z , r = u.radius } );
        foreach ( CrystalBirdTree t in CrystalBirdTree.All ) if ( t != null ) marks.Add( new LandMark { what = MarkOf.Perch , x = t.transform.position.x - corner.x , z = t.transform.position.z - corner.z , r = 3 } );
        island = null; foreach ( IslandData i in FindObjectsOfType<IslandData>() ) if ( island == null || i.terrain == landOn && landOn != null ) island = i;
        if ( landOn != null ) {
            // where three of the terrain's trees stand in one square there is a forest
            int[] many = new int[N * N];
            foreach ( TreeInstance t in landOn.terrainData.treeInstances ) { int i = (int)( t.position.x * ground.x / c ) , j = (int)( t.position.z * ground.z / c ); if ( i >= 0 && j >= 0 && i < N && j < N ) many[j * N + i]++; }
            Spread( many.Length , k => many[k] >= 3 ? 1f : 0f , N , c , MarkOf.Forest , marks , 7 );
        }
        if ( island != null && landOn != null ) {
            Painted( island.birdFoodMap , 0 , MarkOf.Food , marks ); Painted( island.birdFoodMap , 1 , MarkOf.Flowers , marks ); Painted( island.birdFoodMap , 2 , MarkOf.Food , marks ); Painted( island.birdFoodMap , 3 , MarkOf.Food , marks );
            Plants.PaintedPlants plants = FindObjectOfType<Plants.PaintedPlants>();
            if ( plants != null ) foreach ( Plants.PaintedPlants.Row w in plants.plants )
                if ( w.plant != null && ( w.plant.feeds == Plants.PlantFood.Nectar || w.plant.name.ToLowerInvariant().Contains( "flower" ) ) ) {
                    if ( w.brush >= 16 ) Painted( Biomes.PaintedBiomes.PaintFor( island , ( w.also > 0 ? w.also : w.brush ) - 8 ) , MarkOf.Flowers , marks );
                    else Painted( w.brush < 4 ? island.plantMap1 : w.brush < 8 ? island.plantMap2 : w.brush < 12 ? island.biomeMap1 : island.biomeMap2 , w.brush % 4 , MarkOf.Flowers , marks );
                }
        }
        land = new CrystalLand( y , wide , marks );
    }
    void Painted( Texture2D map , int channel , MarkOf what , List<LandMark> marks )
    {
        if ( map != null && map.isReadable ) Painted( PaintedBirds.Read( map , channel ) , what , marks );
    }
    void Painted( float[] p , MarkOf what , List<LandMark> marks )
    {
        if ( p == null ) return;
        const int N = 48; int m = CrowdPaint.N;
        Vector3 off = island.transform.position - corner; double cx = ground.x / N , cz = ground.z / N;
        for ( int j = 0 , k = 0; j < N; j++ ) for ( int i = 0; i < N; i++ ) {
            float most = 0f; for ( int b = j * m / N; b < ( j + 1 ) * m / N; b++ ) for ( int a = i * m / N; a < ( i + 1 ) * m / N; a++ ) most = Mathf.Max( most , p[b * m + a] );
            if ( most > .15f ) marks.Add( new LandMark { what = what , x = off.x + ( i + .5 ) * cx , z = off.z + ( j + .5 ) * cz , r = cx * .75 , quiet = k++ % 4 != 0 } );
        }
    }
    static void Spread( int n , Func<int , float> on , int N , double c , MarkOf what , List<LandMark> marks , int every )
    {
        for ( int k = 0 , q = 0; k < n; k++ ) if ( on( k ) > 0f ) marks.Add( new LandMark { what = what , x = ( k % N + .5 ) * c , z = ( k / N + .5 ) * c , r = c * .8 , quiet = q++ % every != 0 } );
    }
    // how much paint there is at a spot of the land
    Func<double , double , double> Paint( PaintedOn on )
    {
        if ( on == PaintedOn.Everywhere || landOn == null ) return null;
        int channel; Texture2D map = PaintedBirds.Map( island , on , out channel );
        if ( map == null || !map.isReadable ) { Debug.LogWarning( "[Crystal birds] " + PaintedBirds.PaintName( on ) + ( map == null ? " isn't painted on this island." : " needs Read/Write ticked in its import settings." ) , this ); return null; }
        float[] p = PaintedBirds.Paint( island , on ); int m = CrowdPaint.N; Vector3 off = island.transform.position - corner; Vector3 g = ground;
        return ( x , z ) => { int i = (int)Math.Floor( ( x - off.x ) / g.x * m ) , j = (int)Math.Floor( ( z - off.z ) / g.z * m ); return i < 0 || j < 0 || i >= m || j >= m ? 0 : p[j * m + i]; };
    }

    // a flock that finds its own way
    Home Free( CrystalBirdSO kind , CrystalBirdPlace place , int luck , int howMany , double part = 0 , Func<double , double , double> paint = null , Vector3 home = default( Vector3 ) , bool dry = false , PaintedBirds.Crystals row = null , List<CrystalRoamer.Point> trips = null )
    {
        bool wet = !dry && CrystalBird.Wet( kind ); Chance dice = new Chance( luck );
        var known = new List<Neighbor>(); foreach ( Home o in homes ) if ( o.me != null ) known.Add( o.me );
        Func<double , double , double> homeArea = null , allow = null; CrystalRoamer.Point? start = null;
        List<CrystalRoamer.Point> places = null , path = null; List<LandThing> own = null; Roams roams = kind.around.roams;
        bool downhill = CrystalBird.Downhill( kind );
        if ( place != null ) {
            roams = place.Way; homeArea = Paint( place.homeArea );
            if ( place.homeIsHere ) start = Down( place.transform.position );
            var no = new List<Func<double , double , double>>(); foreach ( PaintedOn a in place.avoids ) { var f = a == PaintedOn.Everywhere ? null : Paint( a ); if ( f != null ) no.Add( f ); }
            if ( no.Count > 0 ) allow = ( x , z ) => { double g = 1; foreach ( var f in no ) g *= 1 - Cl( f( x , z ) * 1.4 ); return g; };
            foreach ( Transform t in place.places ) if ( t != null ) ( places ?? ( places = new List<CrystalRoamer.Point>() ) ).Add( Down( t.position ) );
            Vector3[] b = place.Points(); if ( b != null && b.Length > 1 ) { path = new List<CrystalRoamer.Point>(); int every = Math.Max( 1 , b.Length / 400 ); for ( int i = 0; i < b.Length; i += every ) path.Add( Down( b[i] ) ); if ( part > 0 && roams == Roams.FollowsAPath ) start = path[(int)( part * ( path.Count - 1 ) )]; }
            foreach ( Transform t in place.perches ) if ( t != null ) ( own ?? ( own = new List<LandThing>() ) ).Add( new LandThing { what = Thing.APerch , x = t.position.x - corner.x , z = t.position.z - corner.z , r = 1 } );
        }
        Home cage = new Home(); if ( place != null ) Measure( cage , place );
        Func<double , double , bool> within = null;
        double stays = row != null ? row.staysInPaint : 1; bool never = stays >= .99; Func<double , double , double> away = null;
        if ( paint != null ) {
            start = Down( home ); if ( never ) { allow = paint; within = ( x , z ) => paint( x , z ) > 0; }       // it never leaves the paint
            else away = ( x , z ) => 1 - paint( x , z );
        }
        if ( row != null && row.getsAbout != PaintedBirds.GetsAbout.AsItsKind ) roams = (Roams)( (int)row.getsAbout == 6 ? (int)Roams.FollowsAPath : (int)row.getsAbout == 5 ? (int)Roams.FollowsYou : (int)row.getsAbout - 1 );
        if ( row != null && row.getsAbout == PaintedBirds.GetsAbout.FollowsTheCurve && row.curve != null && row.curve.Spline != null && row.curve.Spline.Count > 1 ) {
            path = new List<CrystalRoamer.Point>(); for ( int i = 0; i < 200; i++ ) path.Add( Down( (Vector3)row.curve.EvaluatePosition( i / 199f ) ) ); start = path[(int)( part * 199 )];
        }
        if ( cage.caged ) {
            // anywhere in it , the small flocks apart from each other
            within = ( x , z ) => cage.Inside( corner.x + x , corner.z + z , Room( cage ) );
            double a = part * TAU * 2.618 * 3 + luck , far1 = .62 * Sqrt( part ) , u = cage.half.x * far1 * Cos( a ) , w = cage.half.z * far1 * Sin( a );
            start = Down( new Vector3( cage.mid.x + (float)( u * cage.turnC + w * cage.turnS ) , 0f , cage.mid.z + (float)( w * cage.turnC - u * cage.turnS ) ) ); if ( wet && Land( cage.mid.x , cage.mid.z ) > seaAt - .6 ) wet = false;        // no water in here: then it does what the others do
        }
        CrystalRoamer r = new CrystalRoamer( land , kind , roams , dice.Next , wet , start , allow , places , path , known , homeArea , own , away , never ? 0 : stays , row != null ? 1 + 2.5 * ( 1 - stays ) : 1 , trips ) { within = within };
        if ( part > 0 ) r.From( part );
        if ( r.nowhere ) {
            if ( place == null ) return null;       // this island has no place for it
            Debug.LogWarning( "[Crystal birds] " + kind.name + " finds no place to live in what is painted for it , so it lives here." , place );
            r = new CrystalRoamer( land , kind , roams , dice.Next , wet , Down( place.transform.position ) , allow , places , path , known , homeArea , own );
        }
        Vector3 at = World( r.p ) , off = place == null && paint == null ? Offshore( at , Needs( kind ) ) : Vector3.zero; at += off;
        if ( place != null && part == 0 && !wet && CrystalBird.Swims( kind ) ) Debug.LogWarning( "[Crystal birds] there is no water where " + kind.name + " lives , so it only flies." , place );
        else if ( place != null && part == 0 && heights != null && Land( at.x , at.z ) > seaAt - Needs( kind ) && Needs( kind ) > 0f ) Debug.LogWarning( "[Crystal birds] the water is only " + ( seaAt - Land( at.x , at.z ) ).ToString( "0.0" ) + " deep where " + kind.name + " lives. It would like " + Needs( kind ).ToString( "0.0" ) + " , so it stays close under the top." , place );
        if ( downhill ) at = TopOf( Slope( at ) , at , place != null && place.homeIsHere || paint != null );
        Home h = MoveIn( kind , at , wet , luck , howMany , place , row != null ? row.Size * Plants.PlantMath.Vary( row.sizeNoise , CrowdMath.Luck( (uint)luck ) ) : 1f ); h.off = off; if ( downhill ) h.top = at;
        h.garden = this; h.place = place; h.roamer = r; h.now = at;
        h.paint = row; if ( paint != null && never ) h.flock.inside = p => paint( p.x - corner.x , p.z - corner.z ) > 0;
        if ( place != null ) Measure( h , place );
        Roosts( h ); foreach ( CrystalBird b in h.flock.birds ) b.StartInATree();
        h.me = new Neighbor { x = r.p.x , z = r.p.z , hx = r.home.x , hz = r.home.z , r = kind.around.homeSize , mine = kind.around.territorial };
        for ( int i = 1; i < h.flock.birds.Count; i++ ) { double a = i * 2.4; h.flock.birds[i].strays = new V3( Sin( a ) , 0 , Cos( a ) ) * ( ( 1 - kind.around.travelsTogether ) * Min( 60 , kind.around.homeSize ) / Size( h ) * ( .3 + .7 * dice.Next() ) ); }
        if ( place != null ) { if ( place.homes.Count == 0 ) place.home = h; place.homes.Add( h ); }
        homes.Add( h );
        return h;
    }

    // ── Painted ones ( PaintedBirds , the Birds and Bird Areas tabs of the Terrain Painter ) ───────
    // spread evenly over the paint , darker paint gets more of them , as small flocks. Only where that bird can live: a swimmer needs water under the paint , the others land
    void Sow( PaintedBirds.Crystals r , int number )
    {
        if ( r.bird == null || r.howMany <= 0 ) return;
        if ( landOn == null || island == null ) { Debug.LogWarning( "[Crystal birds] " + r.bird.name + " is painted , but there is no island with a terrain here." , painted ); return; }
        const int N = CrowdPaint.N; int channel = 0; bool all = r.paintedOn == PaintedOn.Everywhere;
        Texture2D map = all ? null : PaintedBirds.Map( island , r.paintedOn , out channel );
        if ( !all && ( map == null || !map.isReadable ) ) { Debug.LogWarning( "[Crystal birds] " + PaintedBirds.PaintName( r.paintedOn ) + ( map == null ? " isn't painted on this island , so there's no " + r.bird.name + "." : " needs Read/Write ticked in its import settings." ) , painted ); return; }
        float[] p = all ? PaintedBirds.Read( null , 0 ) : PaintedBirds.Paint( island , r.paintedOn ); Vector3 from = island.transform.position; bool wet = CrystalBird.Wet( r.bird ); float needs = Needs( r.bird ) * r.Size;
        float[] fits = Fits( p , from , wet , needs > 0f ? needs : .3f ); if ( fits == null && needs > 0f ) fits = Fits( p , from , wet , .3f );
        if ( fits == null && wet && needs <= 0f ) { wet = false; fits = Fits( p , from , false , 0 ); }         // it would like water. Without any it makes do with land
        if ( fits == null ) { Debug.LogWarning( "[Crystal birds] there's no " + ( wet ? "water" : "dry land" ) + " under the paint of " + r.bird.name + " , so it has no place to live." , painted ); return; }
        Vector3 off = from - corner; Vector3 g = ground;
        Func<double , double , double> paint = ( x , z ) => { int i = (int)Math.Floor( ( x - off.x ) / g.x * N ) , j = (int)Math.Floor( ( z - off.z ) / g.z * N ); return i < 0 || j < 0 || i >= N || j >= N || fits[j * N + i] <= .02f ? 0 : .3 + .7 * Math.Min( 1f , fits[j * N + i] ); };
        // the other places they go and see: a few spots in each , where they can come down
        var trips = new List<CrystalRoamer.Point>(); if ( r.visits != null ) for ( int k = 0; k < r.visits.Count; k++ ) {
            int c1; Texture2D m1 = r.visits[k] == PaintedOn.Everywhere ? null : PaintedBirds.Map( island , r.visits[k] , out c1 ); if ( m1 == null || !m1.isReadable ) continue; PaintedBirds.Map( island , r.visits[k] , out c1 );
            float[] there = Fits( PaintedBirds.Paint( island , r.visits[k] ) , from , wet , needs > 0f ? needs : .3f ); if ( there == null ) continue;
            foreach ( Vector3 v in CrowdPaint.Settle( there , 4 , (uint)( seed * 77 + number * 13 + k * 5 + 3 ) , from , ground ).at ) trips.Add( Down( v ) );
        }
        int each = r.together > 0 ? r.together : CrystalFlock.Shaped( r.bird.flocks ) ? inAFlock : 1 + r.bird.mind.together , left = r.howMany;
        List<Vector3> at = CrowdPaint.Settle( fits , ( r.howMany + each - 1 ) / each , (uint)( seed * 131 + number * 17 + 1 ) , from , ground ).at;
        for ( int i = 0; i < at.Count; i++ ) {
            int n = Math.Max( 1 , left / ( at.Count - i ) ); left -= n;
            Vector3 v = at[i]; v.y = (float)Floor( v.x , v.z );
            Free( r.bird , null , seed + number * 1009 + i * 31 + 1 , n , r.getsAbout == PaintedBirds.GetsAbout.FollowsTheCurve ? ( i + .001 ) / at.Count : 0 , paint , v , !wet , r , trips );
        }
    }
    float[] Fits( float[] p , Vector3 from , bool wet , double deep )
    {
        const int N = CrowdPaint.N; var to = new float[N * N]; bool any = false;
        for ( int j = 0; j < N; j++ ) for ( int i = 0; i < N; i++ ) {
            float v = p[j * N + i]; if ( v <= .02f ) continue;
            double y = Land( from.x + ( i + .5 ) / N * ground.x , from.z + ( j + .5 ) / N * ground.z );
            if ( wet ? y < seaAt - deep : y > seaAt + .4 ) { to[j * N + i] = v; any = true; }
        }
        return any ? to : null;
    }
    PaintedBirds painted; int sown;
    // so that it notices when you change who lives in the paint
    int Rows() { if ( painted == null ) return 0; int h = 17; foreach ( PaintedBirds.Crystals r in painted.crystals ) unchecked { h = h * 31 + ( r.bird != null ? r.bird.GetInstanceID() : 0 ); h = h * 31 + (int)r.paintedOn; h = h * 31 + r.howMany; h = h * 31 + r.together; h = h * 31 + (int)( r.Size * 1000f ); h = h * 31 + (int)( r.sizeNoise * 1000f ); h = h * 31 + (int)( r.staysInPaint * 1000f ); h = h * 31 + (int)r.getsAbout; h = h * 31 + ( r.curve != null ? r.curve.GetInstanceID() : 0 ); if ( r.visits != null ) foreach ( PaintedOn o in r.visits ) h = h * 31 + (int)o + 1; } return h; }

    // The one that looks after the crystal birds of somebody's scene. Made when there is none
    public static CrystalBirdGarden For( Component who , Terrain on )
    {
        foreach ( CrystalBirdGarden g in FindObjectsOfType<CrystalBirdGarden>() ) if ( g.gameObject.scene == who.gameObject.scene ) { if ( who is PaintedBirds && g.painted != who ) Again(); return g; }
        var go = new GameObject( "Crystal birds ( made by itself )" ); go.SetActive( false );
        if ( !Application.isPlaying ) go.hideFlags = HideFlags.DontSave;           // while you edit it is only there to look at
        if ( go.scene != who.gameObject.scene ) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene( go , who.gameObject.scene );         // it goes when they go
        go.transform.position = who.transform.position;
        CrystalBirdGarden made = go.AddComponent<CrystalBirdGarden>(); made.onlyPlaces = true; made.showNames = false; made.terrain = on;
        if ( on != null && OceanRenderer.Instance == null ) made.water = on.transform.position.y - 1f;         // no sea here: then all of it is land
        go.SetActive( true );
        return made;
    }

    // everybody who lives at a place: one flock , or as many small ones as it takes
    void Fill( CrystalBirdPlace p , System.Random dice )
    {
        p.homes.Clear(); p.home = null;
        int all = p.howMany , each = p.inAFlock > 0 ? p.inAFlock : all;
        if ( all <= each ) { Free( p.kind , p , dice.Next( 1 , 100000 ) , all ); return; }
        int flocks = ( all + each - 1 ) / each;
        for ( int i = 0; i < flocks; i++ ) Free( p.kind , p , dice.Next( 1 , 100000 ) , Math.Min( each , all - i * each ) , (double)i / flocks );
    }
    void Meet() { foreach ( Home h in homes ) if ( h.roamer != null ) { h.roamer.others.Clear(); foreach ( Home o in homes ) if ( o != h && o.me != null ) h.roamer.others.Add( o.me ); } }
    // another bird at that place , or more of them. Nobody else notices
    void Refill( CrystalBirdPlace p )
    {
        homes.RemoveAll( h => h.place == p );
        Fill( p , new System.Random( seed + p.kind.name.Length * 31 + homes.Count ) );
        Meet();
    }
    // could it live in that place: those that need water need it there , the others would rather not
    public bool Suits( CrystalBirdSO q , CrystalBirdPlace p )
    {
        Vector3 c = p.Caged ? p.box.position : p.transform.position; double deep = seaAt - Land( c.x , c.z );
        return CrystalBird.Wet( q ) ? deep > Max( .3 , Needs( q ) ) : deep < 0;
    }

    // ── Cages ───────────────────────────────────────────────────────────────────────────────────
    void Measure( Home h , CrystalBirdPlace p )
    {
        h.caged = p.Caged && !goWhereTheyLike; if ( !h.caged ) return;
        h.mid = p.box.position; Vector3 s = p.box.lossyScale; h.half = new Vector3( Mathf.Abs( s.x ) , Mathf.Abs( s.y ) , Mathf.Abs( s.z ) ) * .5f;
        double a = p.box.eulerAngles.y * RAD; h.turnC = Cos( a ); h.turnS = Sin( a );
    }
    // how near the glass they go by themselves
    double Room( Home h ) { return Min( Min( h.half.x , h.half.z ) * .3 , 9 * Math.Max( .5f , Size( h ) ) ); }
    // It sees the glass coming and turns away from it in time , the way it would from a cliff. This runs on other threads
    void Inside( Home h , CrystalBird b )
    {
        float size = Size( h );
        double x = h.at.x + b.p.x * size - h.mid.x , z = h.at.z + b.p.z * size - h.mid.z , vx = b.v.x * size , vz = b.v.z * size , c = h.turnC , s = h.turnS;
        double body = b.q.halfWide * size , room = Max( Room( h ) , body * 1.5 );
        double u = x * c - z * s , w = x * s + z * c , a = Glass( u , vx * c - vz * s , h.half.x , room ) , e = Glass( w , vx * s + vz * c , h.half.z , room ) , k = Max( Abs( a ) , Abs( e ) );
        if ( k <= 0 ) return;
        V3 n = Nrm( new V3( a * c + e * s , 0 , e * c - a * s ) );
        if ( !b.down ) { double to = YawTo( n ); b.head += Wrap( to - b.head ) * Ease( 2.6 * k ); b.mind.psi += Wrap( to - b.mind.psi ) * Ease( 3 * k ); }
        // and if that wasn't enough , it slides along it
        double over = Max( Abs( u ) - ( h.half.x - body ) , Abs( w ) - ( h.half.z - body ) );
        if ( over > 0 ) b.p = Add( b.p , n , Min( over , 14 * H ) / size );
    }
    static double Glass( double at , double v , double half , double room ) { double to = at + v * .8 , k = Sm( half - room , half , Abs( to ) ); return to > 0 ? -k : k; }

    public void Send( Home h , Vector3 to ) { if ( h.roamer != null ) h.roamer.Go( Down( to ) ); }

    static int changes; int settled = -1;
    bool stale { get { return settled != changes; } }
    public static void Again() { changes++; }    // the flocks in the scene are not the same ones any more

    // ── Homes ───────────────────────────────────────────────────────────────────────────────────
    // looks over the land and gives everybody a place: dry and flat , or open water. The first ones live nearest to this object
    public void Settle()
    {
        homes.Clear(); slopes.Clear(); hill = null;
        settled = changes;
        _flat = transform.position.y;
        ReadLand();
        land = null;
        var flocks = new List<CrystalBirdPlace>(); foreach ( CrystalBirdPlace p in CrystalBirdPlace.All ) if ( p != null && p.kind != null && p.gameObject.scene == gameObject.scene ) flocks.Add( p );
        painted = null; foreach ( PaintedBirds p in FindObjectsOfType<PaintedBirds>() ) if ( p.gameObject.scene == gameObject.scene ) { painted = p; break; }
        sown = Rows(); bool sow = painted != null && painted.crystals.Exists( r => r.bird != null && r.howMany > 0 );
        lived = goWhereTheyLike; alone = onlyPlaces;
        was = new List<CrystalBirdSO>( kinds );
        List<CrystalBirdSO> who = kinds.FindAll( k => k != null );
        if ( onlyPlaces || who.Count == 0 && ( flocks.Count > 0 || sow ) ) who.Clear();
        else if ( who.Count == 0 ) who.AddRange( Resources.LoadAll<CrystalBirdSO>( "DesignConfigs/GemBirds" ) );
        if ( who.Count == 0 && flocks.Count == 0 && !sow ) { if ( onlyPlaces ) return; Debug.LogWarning( "[Crystal birds] nobody lives here: Kinds is empty and there are none in Resources/DesignConfigs/GemBirds." , this ); return; }

        System.Random dice = new System.Random( seed );
        if ( goWhereTheyLike || flocks.Count > 0 || sow ) ReadIsland();
        foreach ( CrystalBirdPlace p in flocks ) Fill( p , dice );
        if ( sow ) for ( int i = 0; i < painted.crystals.Count; i++ ) Sow( painted.crystals[i] , i );
        if ( goWhereTheyLike ) {
            var none = new List<string>();
            foreach ( CrystalBirdSO k in who ) if ( Free( k , null , dice.Next( 1 , 100000 ) , 0 ) == null ) none.Add( k.name );
            if ( none.Count > 0 ) Debug.Log( "[Crystal birds] no place on this island for " + string.Join( " , " , none ) + ". They need open water." , this );
        }
        Meet();
        if ( goWhereTheyLike ) return;

        List<Vector3> dry = Spots( false ) , wet = Spots( true );
        var taken = new List<Vector3>();
        for ( int i = 0; i < who.Count; i++ ) {
            bool swims = CrystalBird.Wet( who[i] );
            float needs = Needs( who[i] );
            Vector3 at = Free( !swims ? dry : needs > 0f && heights != null ? Deep( wet , needs ) : wet , taken );
            taken.Add( at );
            if ( CrystalBird.Downhill( who[i] ) ) at = TopOf( Slope( at ) , at , false );
            homes.Add( MoveIn( who[i] , at , swims , dice.Next( 1 , 100000 ) ) );
        }
    }

    List<Vector3> Spots( bool wet )
    {
        var l = new List<Vector3>();
        Vector3 c = transform.position;
        float step = Mathf.Max( 3f , apart * .2f ) , r = Mathf.Max( 2f , 9f * size );
        for ( float z = -reach; z <= reach; z += step ) for ( float x = -reach; x <= reach; x += step ) {
            if ( x * x + z * z > reach * reach ) continue;
            float X = c.x + x , Z = c.z + z;
            if ( heights != null && ( X < origin.x + r || Z < origin.z + r || X > origin.x + ground.x - r || Z > origin.z + ground.z - r ) ) continue;
            double y = Land( X , Z );
            bool ok = heights == null || ( wet ? y < seaAt - .3 : y > seaAt + .5 && Steep( X , Z , r * .5 ) < .5 );
            for ( int k = 0; ok && heights != null && k < 8; k++ ) {
                double e = Land( X + Mathf.Sin( k * .785f ) * r , Z + Mathf.Cos( k * .785f ) * r );
                ok = wet ? e < seaAt - .1 : e > seaAt + .2 && Abs( e - y ) < r * .8;
            }
            if ( ok ) l.Add( new Vector3( X , (float)Max( y , seaAt ) , Z ) );
        }
        l.Sort( ( a , b ) => Flat2( a - c ).CompareTo( Flat2( b - c ) ) );
        return l;
    }
    static float Flat2( Vector3 v ) { return v.x * v.x + v.z * v.z; }

    // the first one that has room round it. When there is none left they live closer together
    Vector3 Free( List<Vector3> spots , List<Vector3> taken )
    {
        for ( float room = apart; room > 2f; room *= .8f )
            foreach ( Vector3 p in spots ) {
                bool ok = true;
                for ( int i = 0; ok && i < taken.Count; i++ ) ok = Flat2( p - taken[i] ) > room * room;
                if ( ok ) return p;
            }
        // no such place on this land: in a spiral round this object , then
        float a = taken.Count * 2.4f , r = apart * .7f * Mathf.Sqrt( taken.Count );
        Vector3 at = transform.position + new Vector3( Mathf.Sin( a ) * r , 0f , Mathf.Cos( a ) * r );
        at.y = (float)Floor( at.x , at.z );
        return at;
    }

    // ── Trees that stand here ( CrystalBirdTree ) ─────────────────────────────────────────────────
    // The ones in its cage , or near its home. Flocks that live together share them out , so no two birds want the same place
    void Trees( Home h , CrystalBirdPlace p )
    {
        h.grips.Clear(); if ( p == null || !CrystalBird.InTrees( h.kind ) ) return;
        bool trunk = h.kind.sits == Perch.OnATrunk; int all = p.howMany , each = p.inAFlock > 0 ? p.inAFlock : all , flocks = all > each ? ( all + each - 1 ) / each : 1 , i = p.homes.Count;
        Home cage = new Home(); Measure( cage , p );
        foreach ( CrystalBirdTree t in CrystalBirdTree.All ) {
            Vector3 at = t.transform.position;
            if ( cage.caged ? !cage.Inside( at.x , at.z , 0 ) : Flat2( at - p.transform.position ) > 3600f ) continue;
            foreach ( CrystalBirdTree.Grip g in t.Grips() ) if ( g.trunk == trunk && ( !cage.caged || cage.Inside( g.at.x , g.at.z , 0 ) ) )
                for ( int k = 0; k < ( trunk ? 4 : 1 ); k++ ) {      // four can be round a trunk
                    if ( i++ % flocks != 0 ) continue;
                    CrystalBirdTree.Grip a = g; if ( trunk ) a.along = new Vector3( k == 0 ? 1f : k == 1 ? -1f : 0f , 0f , k == 2 ? 1f : k == 3 ? -1f : 0f ); h.grips.Add( a );
                }
        }
        Holds( h );
    }
    // Those that go about use the trees where they are now. Which place is whose stays the same as long as that tree is near
    void Roosts( Home h )
    {
        if ( h.caged || h.roamer == null || !CrystalBird.InTrees( h.kind ) || h.place != null && h.roamer.roams == Roams.StaysPut ) return;
        bool trunk = h.kind.sits == Perch.OnATrunk; Vector3 spot = World( h.roamer.spot ); const float R = 70f * 70f; roost.Clear(); var l = roost;
        foreach ( CrystalBirdTree t in CrystalBirdTree.All ) {
            Vector3 at = t.transform.position; if ( Flat2( at - h.now ) > R && Flat2( at - spot ) > R ) continue;
            foreach ( CrystalBirdTree.Grip g in t.Grips() ) if ( g.trunk == trunk ) for ( int k = 0; k < ( trunk ? 4 : 1 ); k++ ) { CrystalBirdTree.Grip a = g; if ( trunk ) a.along = new Vector3( k == 0 ? 1f : k == 1 ? -1f : 0f , 0f , k == 2 ? 1f : k == 3 ? -1f : 0f ); l.Add( a ); }
        }
        // and the painted trees that are ticked for it. Once it has found some it doesn't grow its own any more
        Plants.HoldKind how = trunk ? Plants.HoldKind.Trunk : h.kind.sits == Perch.OnABranch ? Plants.HoldKind.Sit : Plants.HoldKind.Hang; Plants.PaintedPlants grow = Plants.PaintedPlants.It;
        bool has = grow != null && h.kind.sits != Perch.UnderARoof && grow.gameObject.scene == ( painted != null ? painted.gameObject.scene : gameObject.scene ) && grow.Offers( how );
        if ( has ) {
            held.Clear(); grow.Holds( h.now , 70f , how , held ); if ( Flat2( spot - h.now ) > 100f ) { int n = held.Count; Vector3 now = h.now; grow.Holds( spot , 70f , how , held ); for ( int i = held.Count - 1; i >= n; i-- ) if ( Flat2( held[i].at - now ) < R ) held.RemoveAt( i ); }
            foreach ( Plants.PlantHold g in held ) for ( int k = 0; k < ( trunk ? 4 : 1 ); k++ ) l.Add( new CrystalBirdTree.Grip { at = g.at , along = trunk ? new Vector3( k == 0 ? 1f : k == 1 ? -1f : 0f , 0f , k == 2 ? 1f : k == 3 ? -1f : 0f ) : g.along , thick = g.thick , trunk = trunk } );
        }
        h.flock.onlyReal = has && ( h.flock.onlyReal || held.Count > 0 );
        // not where one of another flock sits , or is about to
        foreach ( Home o in homes ) { if ( o == h || o.grips.Count == 0 || Flat2( o.now - h.now ) > 4f * R ) continue; foreach ( CrystalBird b in o.flock.birds ) { if ( b.tree == null || !b.tree.real ) continue; int i = o.flock.real.IndexOf( b.tree ); if ( i >= 0 && i < o.grips.Count ) { Vector3 at = o.grips[i].at; l.RemoveAll( g => ( g.at - at ).sqrMagnitude < 1f ); } } }
        if ( l.Count > 90 ) { l.Sort( ( a , b ) => Flat2( a.at - spot ).CompareTo( Flat2( b.at - spot ) ) ); l.RemoveRange( 90 , l.Count - 90 ); }
        bool same = l.Count == h.grips.Count; for ( int i = 0; same && i < l.Count; i++ ) same = l[i].at == h.grips[i].at && l[i].along == h.grips[i].along; if ( same ) return;
        var old = new List<CrystalTree>( h.flock.real ); var were = new List<CrystalBirdTree.Grip>( h.grips ); h.grips.Clear(); h.grips.AddRange( l ); Holds( h );
        for ( int i = 0; i < l.Count; i++ ) for ( int j = 0; j < were.Count && j < old.Count; j++ ) if ( were[j].at == l[i].at && were[j].along == l[i].along ) { h.flock.real[i] = old[j]; break; }
    }
    readonly List<Plants.PlantHold> held = new List<Plants.PlantHold>();
    readonly List<CrystalBirdTree.Grip> roost = new List<CrystalBirdTree.Grip>();
    // where those are for the birds: seen from their ground , and as high as whoever holds on there needs it
    void Holds( Home h )
    {
        float size = Size( h );
        CrystalFlock S = h.flock; Perch k = h.kind.sits; S.real.Clear();
        foreach ( CrystalBirdTree.Grip g in h.grips ) {
            Vector3 at = g.at; double yaw , floor;
            if ( k == Perch.OnATrunk ) { at -= g.along * ( g.thick - .35f * size ); yaw = YawTo( new V3( g.along ) ); floor = at.y - CrystalTree.AT[(int)k].high * size; }        // along: which way it looks , at the trunk
            else { yaw = YawTo( new V3( g.along.z , 0 , -g.along.x ) ); floor = k == Perch.OnABranch ? at.y + g.thick + .04 * size : at.y - g.thick - ( CrystalTree.AT[(int)k].high + ( k == Perch.UnderARoof ? .085 : -.18 ) ) * size; }
            S.real.Add( new CrystalTree( k , new V3( ( at.x - h.at.x ) / size , 0 , ( at.z - h.at.z ) / size ) , yaw , floor ) );
        }
    }
    // further off the higher it is , so that it climbs to it and isn't lifted
    double Climb( double from , double high ) { return Cl( from + 1.6 * ( high / size - 3 ) , from , 36 ); }

    double Bed( Home h ) { return h.wet && CrystalBird.Swims( h.kind ) ? h.kind.water.deep.y + 2.7 : 0; }

    Home MoveIn( CrystalBirdSO kind , Vector3 at , bool wet , int luck , int howMany = 0 , CrystalBirdPlace place = null , float scale = 1f )
    {
        CrystalFlock S = new CrystalFlock( luck ) { wet = wet , at = at , size = size * scale };
        S.hill = Hill(); if ( CrystalBird.Downhill( kind ) ) S.slope = Slope( at );
        Home h = new Home { kind = kind , at = at , wet = wet , flock = S , scale = scale };
        S.bed = Bed( h ); S.depth = p => Depth( h , p );
        S.planted = t => t.floor = Stands( h , t.c ) + CrystalTree.AT[(int)t.k].low * Size( h );
        S.digs = c => .4 + Min( 5 , ( Stands( h , c ) - Around( h , c , 3 , false ) ) / Size( h ) );
        S.under  = b => Under( h , b );
        S.better = p => Better( h , p );
        Func<V3> any = S.somewhere;
        S.somewhere  = () => { V3 p = any(); for ( int i = 0; i < 9 && !Good( h , p ); i++ ) p = any(); return p; };
        S.onRing = ( p , r , T ) => { if ( h.close && h.rings.Count < 24 ) h.rings.Add( new Ringed { p = p , r = (float)r , T = (float)T , floor = Floor( h.at.x + p.x * Size( h ) , h.at.z + p.z * Size( h ) ) } ); };
        S.onDrop = ( p , v ) => { if ( h.close && h.drops.Count < 60 ) h.drops.Add( new Dropped { p = p , v = v , floor = Floor( h.at.x + p.x * Size( h ) , h.at.z + p.z * Size( h ) ) } ); };
        S.onBubble = ( p , v , r ) => { if ( h.close && h.bubbles.Count < 70 ) h.bubbles.Add( new Bubble { p = p , v = v , r = r , t = p.x * 7 + p.z * 3 } ); };
        S.Furnish(); Trees( h , place );
        int n = howMany > 0 ? howMany : CrystalFlock.Shaped( kind.flocks ) ? inAFlock : 1 + kind.mind.together;
        for ( int i = 0; i < n; i++ ) {
            double a = ( i * 137 + 40 ) * RAD , far1 = i == 0 ? 0 : 3.4 + .9 * i; bool down = kind.wakes != Wakes.ByItself || i % 3 != 2 && !CrystalFlock.Shaped( kind.flocks );
            if ( kind.wakes != Wakes.ByItself ) far1 = Math.Min( far1 , 2.2 * Math.Sqrt( i ) * Math.Max( .6 , kind.halfWide * .5 ) );
            V3 p = new V3( far1 * Cos( a ) , down ? 0 : 5 + .4 * i , far1 * Sin( a ) );
            CrystalBird b = S.Add( kind , p , S.chance.Next() * 360 , down , luck + 31 * i );
            b.StartInATree();
            if ( S.bed > 0 ) { b.bed = Min( S.bed , Depth( h , b.p ) ); b.Begin(); }        // these begin under the water
            h.shown.Add( 1f );
        }
        return h;
    }

    // ── What the real ground is like. The birds only know a flat one , so it is lifted under each of them to where the land is. These three run on other threads
    void Under( Home h , CrystalBird b )
    {
        if ( h.caged && !( b.down && b.Perched ) ) Inside( h , b );
        if ( b.OnItsWay || b.Busy ) return;                   // it knows where the ground is
        if ( b.AtSea ) { Afloat( h , b ); return; }
        Below( h , b );
        if ( h.roamer != null ) Aloft( h , b );
    }
    // how deep the water is somewhere , in the birds' own meters
    double Depth( Home h , V3 p ) { return heights == null ? 99 : Max( .1 , ( seaAt - Land( h.at.x + p.x * Size( h ) , h.at.z + p.z * Size( h ) ) ) / Size( h ) ); }
    // Those that swim. The top of the sea is their 0. They feel the ground come up before they get there , and where it gets shallow they turn back to the deep
    void Afloat( Home h , CrystalBird b )
    {
        float size = Size( h );
        double to = Depth( h , b.p ) , here = to;
        for ( int i = 1; i < 8; i++ ) to = Min( to , Depth( h , Add( b.p , b.v , .4 * i ) ) + 1.7 * .4 * i );         // what is further off it still has time for
        if ( b.floor == 0 && b.air == 0 ) b.floor = seaAt;
        if ( b.bed == 0 ) b.bed = to;
        b.floor += ( seaAt - b.floor ) * Ease( 6 ); b.air = b.top = b.under = b.floor; b.aloft = 0; b.rises -= b.rises * Ease( 3 ); b.slopeX = b.slopeZ = 0; b.coming = false; b.branch = -1;
        b.bed = to < b.bed ? Max( to , b.bed - 5 * H ) : b.bed + ( to - b.bed ) * Ease( 1.4 ); if ( here < b.bed - .2 ) b.bed += ( here - b.bed ) * Ease( 14 );
        double k = Sm( 2.6 , .9 , to ); if ( k <= 0 ) return;
        double e = Max( 1 , 3 / size ); V3 n = new V3( Depth( h , b.p + new V3( e , 0 , 0 ) ) - Depth( h , b.p - new V3( e , 0 , 0 ) ) , 0 , Depth( h , b.p + new V3( 0 , 0 , e ) ) - Depth( h , b.p - new V3( 0 , 0 , e ) ) );
        if ( n.Flat < 1e-4 ) n = ( h.flock.home - b.p ).OnGround; n = Nrm( n );
        b.head += Wrap( YawTo( n ) - b.head ) * Ease( 3.4 * k ); b.mind.psi += Wrap( YawTo( n ) - b.mind.psi ) * Ease( 3 ); b.p = Add( b.p , n , ( 1.2 * k + 5 * Sm( 1.2 , .3 , here ) ) * H );
    }
    void Below( Home h , CrystalBird b )
    {
        float size = Size( h );
        if ( b.Perched ) { InATree( h , b ); return; }
        double s = size , x = h.at.x + b.p.x * s , z = h.at.z + b.p.z * s , is_ = Floor( x , z ) , up = b.p.y - b.lift;
        // one of the branches you gave them: it picks one nobody has , aims for it , and the last bit is the branch's
        if ( b.floor == 0 && b.air == 0 ) b.floor = b.air = is_;
        if ( b.branch >= 0 && ( b.branch >= h.perches.Length || !b.down && b.mind.set < .3 ) ) b.branch = -1;
        if ( b.branch < 0 && h.perches.Length > 0 && !b.down && b.mind.spot != null ) b.branch = Branch( h , b );
        if ( b.branch >= 0 ) {
            Vector3 w = h.perches[b.branch]; V3 at = new V3( ( w.x - h.at.x ) / s , 0 , ( w.z - h.at.z ) / s ) , d = ( at - b.p ).OnGround; double l = d.Flat;
            if ( b.mind.spot != null ) b.mind.spot.p = at;
            if ( b.down && l > 2.5 ) { b.branch = -1; b.mind.go = Max( b.mind.go , .9 ); }
            else {
                double pull = b.down ? Ease( 7 ) : Ease( 3 ) * Sm( 3.5 , .8 , b.p.y - b.lift ) * Sm( 7 , 3 , l );
                b.p = Add( b.p , d , Min( pull , l > 0 ? 5 * H / l : 0 ) );
                double near1 = b.down ? 1 : Sm( 14 , 3 , l );
                b.floor += ( Mix( is_ , Max( is_ , w.y ) , near1 ) - b.floor ) * Ease( b.down ? 12 : 5 ); b.air = b.floor; b.slopeX = b.slopeZ = 0; return;
            }
        }
        if ( b.down && h.perches.Length > 0 && b.floor > is_ + .3 ) { b.floor = Max( is_ , b.floor - 6 * H ); b.air = b.floor; return; }
        if ( b.down ) b.floor = b.air = is_;
        else {
            // in the air it follows the land softly , and looks ahead for what is coming up
            double to = is_;
            for ( int i = 1; i < 4; i++ ) to = Max( to , Floor( x + b.v.x * s * .3 * i , z + b.v.z * s * .3 * i ) );
            b.air += ( to - b.air ) * Ease( to > b.air ? 3.4 : 1.3 );
            b.floor = Max( Mix( is_ , b.air , Sm( .3 , 3 , up ) ) , is_ - .4 * Max( 0 , up ) * s );
        }
        double k = Sm( 4 , 1.4 , up ) , e = Max( .3 , s * 1.3 );
        b.slopeX = k > 0 ? Cl( ( Floor( x + e , z ) - Floor( x - e , z ) ) / ( 2 * e ) , -1.2 , 1.2 ) * k : 0;
        b.slopeZ = k > 0 ? Cl( ( Floor( x , z + e ) - Floor( x , z - e ) ) / ( 2 * e ) , -1.2 , 1.2 ) * k : 0;
    }
    // How high it lives. It flies the way it always does , and all of that happens further up. It sees a hill coming and starts to climb in time.
    // To land it comes down first , and no faster than it could
    void Aloft( Home h , CrystalBird b )
    {
        float size = Size( h );
        b.coming = b.mind.set > ( b.coming ? .10 : .30 );        // once it starts down it means it
        double x = h.at.x + b.p.x * size , z = h.at.z + b.p.z * size , ground = Floor( x , z ) , f = b.Perched || b.branch >= 0 || b.coming ? b.floor : ground , was = b.top;
        if ( b.down ) { b.aloft = Max( 0 , b.aloft - 3 * H ); b.top = b.floor + b.aloft; b.under = b.floor; b.rises -= b.rises * Ease( 3 ); return; }
        if ( b.top == 0 ) { was = b.top = f + h.high * ( h.awake ? 0 : 1 ); b.under = b.floor; }
        bool lands = b.coming;
        double up = Max( 1.5 , b.q.flight.fastestUp ) * size , dn = Max( 2 , b.q.flight.fastestDown ) * size + Min( 12 , Max( 0 , b.aloft ) * .30 ) , to = lands ? f : Max( f , b.air ) + h.high , v = Cl( ( to - b.top ) * .8 , -dn , up );
        double s = Max( 2 , b.s0 ) * size , fx = Sin( b.head * RAD ) , fz = Cos( b.head * RAD );
        for ( int k = 1; k < ( lands ? 2 : 7 ); k++ ) { double t = k * .7 , need = ( Floor( x + fx * s * t , z + fz * s * t ) + ( lands ? -.5 : 1.5 ) - b.top ) / t; if ( need > v ) v = Min( need , 26 ); }
        double lo = Max( ground - b.top , Min( ( f - b.top ) * Ease( 5 ) , 16 * H ) );        // onto a branch , or up a bank , it eases
        double with = lands ? Sm( 9 , 3 , b.aloft ) : 0;        // low down it goes with the land under it , the way it always lands
        b.top += Mix( Max( v * H , lo ) , b.floor - b.under + ( b.aloft > 0 ? Max( -b.aloft , -dn * H ) : Min( -b.aloft , up * H ) ) , with ); b.under = b.floor; if ( b.top < ground ) b.top = ground; b.aloft = b.top - b.floor;
        b.rises += ( Cl( Math.Atan2( ( b.top - was ) / H , s ) / RAD * .6 , -28 , 34 ) - b.rises ) * Ease( 2 );
    }
    // is there one of your branches right here , and how high is it
    int Branch( Home h , CrystalBird b )
    {
        float size = Size( h );
        int to = -1; double best = 26; V3 p = b.mind.spot.p;
        for ( int i = 0; i < h.perches.Length; i++ ) {
            Vector3 w = h.perches[i]; if ( w.y < -999f ) continue;
            double d = ( new V3( ( w.x - h.at.x ) / size , 0 , ( w.z - h.at.z ) / size ) - p ).Flat; if ( d >= best ) continue;
            bool taken = false; foreach ( CrystalBird o in h.flock.birds ) taken |= o != b && o.branch == i;
            if ( !taken ) { best = d; to = i; }
        }
        return to;
    }
    // a tree stands a little higher where the hill rises next to it , so what hangs from it isn't in the hill
    double Stands( Home h , V3 c ) { double at = Floor( h.at.x + c.x * Size( h ) , h.at.z + c.z * Size( h ) ); return at + .8 * ( Around( h , c , 1.5 , true ) - at ); }
    double Around( Home h , V3 c , double r , bool high )
    {
        float size = Size( h );
        double to = Floor( h.at.x + c.x * size , h.at.z + c.z * size );
        for ( int i = 0; i < 12; i++ ) { double a = i * Math.PI / 6 , y = Floor( h.at.x + ( c.x + Math.Cos( a ) * r ) * size , h.at.z + ( c.z + Math.Sin( a ) * r ) * size ); to = high ? Max( to , y ) : Min( to , y ); }
        return to;
    }
    // one that comes down in a tree thinks the ground is higher , by as much as it takes to get there. Near the tree it goes by how high the land is under that
    void InATree( Home h , CrystalBird b )
    {
        float size = Size( h );
        double s = size , x = h.at.x + b.p.x * s , z = h.at.z + b.p.z * s , low = CrystalTree.AT[(int)b.q.sits].low * s , to = Floor( x , z );
        if ( !b.down ) for ( int i = 1; i < 4; i++ ) to = Max( to , Floor( x + b.v.x * s * .3 * i , z + b.v.z * s * .3 * i ) );
        if ( b.floor == 0 && b.air == 0 ) { b.air = to; b.floor = to + low; }
        bool real = h.flock.real.Count > 0;          // up into a real tree is a long way: it flies there
        b.air += ( to - b.air ) * Ease( to > b.air ? 3.4 : 1.3 );
        double near1 = b.tree == null ? 0 : ( b.tree.c - b.p ).Flat; near1 = b.tree == null ? 0 : b.down && near1 < 3.2 ? 1 : Sm( b.tree.real ? Climb( 11 , ( b.tree.floor - low - Floor( x , z ) ) / h.scale ) : 11 , 3 , near1 );
        double up = ( Mix( b.air + low , b.tree != null ? b.tree.floor : 0 , near1 ) - b.floor ) * Ease( b.down ? 12 : 7 ); b.floor += b.down || real ? Cl( up , -8 * H , 8 * H ) : up;
        // and never into a hill that rises faster than that
        if ( !b.down ) b.floor = Max( b.floor , Floor( x , z ) + low - .6 * ( low + Max( 0 , b.p.y - b.lift ) * s ) );
        b.slopeX = b.slopeZ = 0;
    }
    bool Good( Home h , V3 p )
    {
        float size = Size( h );
        if ( heights == null ) return true;
        double x = h.at.x + p.x * size , z = h.at.z + p.z * size , y = Land( x , z );
        if ( h.caged && !h.Inside( x , z , Room( h ) * .5 ) ) return false;
        return h.wet ? y < seaAt - ( h.flock.bed > 0 ? 1.4 * size : .05 ) : y > seaAt + .1 && Steep( x , z , Max( .4 , size ) ) < .8;
    }
    // round and round from where it wanted to be , until there is somewhere it can stand
    V3 Better( Home h , V3 p )
    {
        if ( Good( h , p ) ) return p;
        for ( int i = 1; i < 40; i++ ) { double a = i * 2.4 , r = .8 * Sqrt( i ) * 1.6; V3 q = new V3( p.x + r * Sin( a ) , p.y , p.z + r * Cos( a ) ); if ( Good( h , q ) ) return q; }
        return h.flock.home;
    }

    // ── Living ──────────────────────────────────────────────────────────────────────────────────
    internal static readonly List<CrystalBirdGarden> living = new List<CrystalBirdGarden>();
    void OnEnable()  { living.Remove( this ); living.Add( this ); Begin(); }
    void OnDisable()
    {
        living.Remove( this );
#if UNITY_EDITOR
        edited.Remove( this );
#endif
        if ( draw != null ) draw.Dispose(); draw = null; live = false;
    }
    // Also when you press play or stop: this project doesn't load the scene again for that , so what was here before still is
    void Begin()
    {
        if ( draw == null ) draw = new CrystalBirdDraw();
        live = Application.IsPlaying( gameObject ); settled = -1; late = 0; passed = clock = pickAgain = ask = 0f; caughtAt = -9f; game = false;
#if UNITY_EDITOR
        edited.Remove( this ); if ( !live ) { homes.Clear(); edited.Add( this ); return; }          // it settles when somebody looks
#endif
        Settle();
    }

    // where a bird is in the world
    public Vector3 Where( Home h , CrystalBird b ) { V3 p = b.p + ( b.before - b.p ) * ( 1 - late / H ); return new Vector3( h.at.x + (float)( p.x * Size( h ) ) , (float)( b.floor + ( b.floorWas - b.floor ) * ( 1 - late / H ) + b.aloft + ( p.y + b.raised ) * Size( h ) ) + b.swell , h.at.z + (float)( p.z * Size( h ) ) ); }

    bool lived , alone;
    public double livingMs , drawingMs;             // what the last frame took , smoothed a little
    readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
    void Update()     { if ( !live ) { if ( !Application.IsPlaying( gameObject ) ) return; Begin(); } CrystalTargets.Wake(); passed = Time.deltaTime; clock = Time.time; watch.Restart(); Lives( Camera.main ); livingMs  += ( watch.Elapsed.TotalMilliseconds - livingMs ) * .1; }
    void LateUpdate() { if ( !live ) return; watch.Restart(); Shows( Camera.main , null ); drawingMs += ( watch.Elapsed.TotalMilliseconds - drawingMs ) * .1; }
    // when there are more of them near than may move at once: how far that goes , then
    float reachNow = 420f; int count;
    readonly List<Vector2> about = new List<Vector2>();
    void Crowded( Vector3 eye )
    {
        about.Clear(); reachNow = far; int n = 0;
        foreach ( Home h in homes ) { float d = ( h.Now( size ) - eye ).magnitude; if ( d < far ) { about.Add( new Vector2( d , h.flock.birds.Count ) ); n += h.flock.birds.Count; } }
        if ( n <= mostAwake ) return;
        about.Sort( ( a , b ) => a.x.CompareTo( b.x ) ); n = 0;
        foreach ( Vector2 a in about ) { n += (int)a.y; if ( n > mostAwake ) { reachNow = Mathf.Max( near , a.x ); return; } }
    }
    void Lives( Camera cam )
    {
        if ( stale || sown != Rows() || kinds.Count != was.Count || !Same() || lived != goWhereTheyLike || alone != onlyPlaces || water != waterWas || terrain != terrainWas ) Settle();
        Vector3 eye = cam != null ? cam.transform.position : transform.position;

        late += Mathf.Min( passed , .1f );
        int n = Math.Min( 4 , (int)( late / H ) );
        late = n == 4 ? 0 : late - n * H;

        // you
        Vector3 you = Vector3.zero , go = Vector3.zero; bool here = false;
        if ( theyMindYou && live ) {
            if ( Wren() ) { you = God.wren.transform.position; here = true; }
            else if ( standIn != null ) { you = standIn.position; here = true; }
            if ( passed > 0f ) go = ( you - youWas ) / passed;
            youWas = you; if ( here ) youGo = game && God.wren != null && God.wren.physics != null && God.wren.physics.rb != null ? God.wren.physics.rb.velocity : passed > 0f ? Vector3.Lerp( youGo , Vector3.ClampMagnitude( go , 60f ) , .3f ) : youGo;
        }

        // another bird in that place , or more of them
        for ( int i = 0; i < CrystalBirdPlace.All.Count; i++ ) {
            CrystalBirdPlace p = CrystalBirdPlace.All[i]; if ( p.kind == null || p.homes.Count == 0 || p.homes[0].garden != this ) continue;
            int all = 0; foreach ( Home h in p.homes ) all += h.Many;
            if ( p.kind != p.homes[0].kind || p.howMany > 0 && ( all != p.howMany || p.homes[0].Many != ( p.inAFlock > 0 ? Math.Min( p.inAFlock , p.howMany ) : p.howMany ) ) ) { p.Say(); Refill( p ); }
            else if ( p.Caged != p.homes[0].caged && !goWhereTheyLike ) Refill( p );
        }

        // told to slide down to the sea now , or not any more: somebody has to look at the hill
        foreach ( Home h in homes ) if ( CrystalBird.Downhill( h.kind ) != ( h.flock.slope != null ) ) { if ( h.place != null ) Refill( h.place ); else Again(); break; }

        // told to land on water now , or not any more: it moves house
        for ( int i = 0; i < homes.Count; i++ ) if ( homes[i].roamer == null && CrystalBird.Wet( homes[i].kind ) != homes[i].wet ) {
            Home h = homes[i]; var others = new List<Vector3>();
            foreach ( Home o in homes ) if ( o != h ) others.Add( o.at );
            homes[i] = MoveIn( h.kind , Free( Spots( !h.wet ) , others ) , !h.wet , seed + 97 * i );
        }

        if ( --count < 0 ) { count = 20; Crowded( eye ); }
        bool pausing = BirdManager.Pausing;
        foreach ( Home h in homes ) {
            CrystalKind.Of( h.kind );               // made again here if you changed something , not on all the threads at once
            if ( h.roamer != null && !( pausing && BirdManager.Paused( h.kind.name , null ) ) ) Live( h , here , you );
            float d = ( h.Now( size ) - eye ).magnitude;
            h.awake = d < reachNow && h.broken == null && ( h.paint == null || painted == null || BirdManager.Allows( h.paint.paintedOn , painted.gameObject.scene ) ) && ( h.place == null || h.place.homeArea == PaintedOn.Everywhere || BirdManager.Allows( h.place.homeArea , h.place.gameObject.scene ) );
            h.close = d < near;
            h.steps = h.awake && h.flock.birds.Count > 0 ? n : 0;
            h.flock.at = h.at; h.flock.size = Size( h ); h.flock.youHere = here; h.flock.youAt = you; h.flock.youGo = Vector3.ClampMagnitude( go , 60f ); h.flock.caged = h.caged; if ( passed > 0f ) h.flock.youFast += ( Math.Min( 60 , go.magnitude ) - h.flock.youFast ) * Math.Min( 1 , passed * 6 );
            if ( h.away.Count > 0 ) Returns( h , here , you , cam );
            h.flock.wind = wind; h.flock.bed = Bed( h );
            if ( !h.awake ) continue;
            You( h , here , you , go );
            for ( int i = 0; i < h.flock.birds.Count; i++ ) {
                CrystalBird b = h.flock.birds[i];
                float to = Wanted( h , b , h.shown[i] , ( Where( h , b ) - eye ).magnitude );
                h.shown[i] = Mathf.MoveTowards( h.shown[i] , to , passed * 1.7f );
                b.level   = Mathf.Clamp( Mathf.CeilToInt( h.shown[i] - .001f ) , 1 , 4 );
                b.careful = h.close;
                b.paused  = pausing && BirdManager.Paused( h.kind.name , b );
            }
        }

        // each home by itself , on as many threads as there are
        if ( n > 0 ) Parallel.ForEach( homes , h => {
            try { for ( int i = 0; i < h.steps; i++ ) h.flock.Step(); }
            catch ( Exception e ) { h.broken = e.ToString(); }
        } );
        foreach ( Home h in homes ) if ( h.awake ) Leavers( h , here , you , cam );
        Waves( eye , passed );
        Falcons();
        foreach ( Home h in homes ) if ( h.awake ) foreach ( CrystalBird b in h.flock.birds ) if ( b.ledYou ) { b.ledYou = false; Gives( h.kind.chase.crystalsAtHome , h.kind.caught , Where( h , b ) ); onFollowHome.Invoke( h.kind , Where( h , b ) ); }
        if ( here ) Catch( you );
        foreach ( Home h in homes ) if ( h.broken != null && h.awake ) { h.awake = false; Debug.LogError( "[Crystal birds] " + h.kind.name + " stopped: " + h.broken , h.kind ); }
    }
    // ── Those that are gone. In the sea , at the bottom , or in your beak
    static bool Seen( Camera cam , Vector3 p ) { if ( cam == null ) return false; Vector3 v = cam.WorldToViewportPoint( p ); return v.z > 0f && v.z < 260f && v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f; }
    void Away( Home h , CrystalBird b , float wait )
    {
        int i = h.flock.birds.IndexOf( b ); if ( i < 0 ) return;
        h.flock.birds.RemoveAt( i ); h.shown.RemoveAt( i ); h.away.Add( new Gone { b = b , ready = clock + wait } );
    }
    void Leavers( Home h , bool here , Vector3 you , Camera cam )
    {
        for ( int i = h.flock.birds.Count - 1; i >= 0; i-- ) {
            CrystalBird b = h.flock.birds[i]; if ( !b.gone ) continue;
            Vector3 p = Where( h , b );
            if ( b.down && here && ( p - you ).magnitude < 70f && Seen( cam , p ) ) continue;       // no sea here: it stands at the bottom until you've gone
            Away( h , b , 5f );
        }
    }
    void Returns( Home h , bool here , Vector3 you , Camera cam )
    {
        float size = Size( h );
        Vector3 home = h.top ?? h.Now( size );
        for ( int i = h.away.Count - 1; i >= 0; i-- ) {
            Gone g = h.away[i]; if ( clock < g.ready ) continue;
            if ( here && ( you - home ).magnitude > h.kind.caught.backWithin * ( g.seen > 0f ? 1.2f : 1f ) ) { g.seen = 0f; continue; }        // and not until you are near enough to be worth it
            double a = g.b.luck * 40 , r = ( 1 + 5 * g.b.luck ) * size * Max( .6 , h.kind.halfWide * .5 ); Vector3 to = home + new Vector3( (float)( Sin( a ) * r ) , 0f , (float)( Cos( a ) * r ) ); 
            if ( h.wet && h.flock.bed > 0 ) to.y = seaAt; else to.y = (float)Floor( to.x , to.z );
            // out of your sight. If you just keep looking it makes an entrance
            if ( Seen( cam , to ) && ( to - you ).magnitude < 200f && ( g.seen += passed ) < 4f ) continue;
            h.away.RemoveAt( i ); h.flock.birds.Add( g.b ); h.shown.Add( 1f ); g.b.Back( to );
            if ( h.flock.bed > 0 ) { g.b.bed = Min( h.flock.bed , Depth( h , g.b.p ) ); g.b.Begin(); }
        }
    }
    // Up you go! Everybody this close to there. The ones that slide , slide
    public void TakeOff( Vector3 from , float within )
    {
        foreach ( Home h in homes ) if ( h.awake ) foreach ( CrystalBird b in h.flock.birds ) if ( b.down && !b.OnItsWay && ( Where( h , b ) - from ).magnitude < within ) b.GoUp();
    }
    float caughtAt = -9f;
    // one at a time , so flying through a flock isn't forty birds at once
    void Catch( Vector3 you )
    {
        if ( clock - caughtAt < .45f ) return;
        foreach ( Home h in homes ) {
            Caught c = h.kind.caught; if ( !h.awake || !c.canBe || ( h.Now( size ) - you ).sqrMagnitude > 250f * 250f ) continue;
            float near1 = c.within + (float)h.kind.halfWide * Size( h ) * .35f;
            foreach ( CrystalBird b in h.flock.birds ) {
                Vector3 p = Where( h , b ); if ( b.gone || b.grown < 1 || ( p - you ).sqrMagnitude > near1 * near1 ) continue;
                caughtAt = clock; Take( h , b , p ); return;
            }
        }
    }
    static void Gives( int crystals , Caught c , Vector3 at ) { if ( crystals > 0 && God.instance != null && God.wren != null ) God.wren.shards.CollectShards( crystals , c.crystalType , at ); }

    // ── Those that hunt the others. Who they are after , and what the others think of it
    readonly Dictionary<Home , CrystalBird> after = new Dictionary<Home , CrystalBird>(); readonly Dictionary<Home , Home> afterOf = new Dictionary<Home , Home>(); float pickAgain;
    // butterflies , moths , and whatever else flies like one
    public static bool Flutters( CrystalBirdSO q ) { return ( q.flies == Fly.FluttersAllNerves || q.flies == Fly.CirclesALight || q.flies == Fly.Flits ) && !CrystalBird.Swims( q ); }
    void Falcons()
    {
        bool pick = clock > pickAgain; if ( pick ) pickAgain = clock + 1.5f;
        foreach ( Home h in homes ) {
            bool small = h.kind.hunts == Hunts.HuntsButterflies; if ( h.kind.hunts != Hunts.HuntsBirds && !small ) { h.flock.preyHere = false; continue; }
            CrystalBird b; Home o; bool busy = false; foreach ( CrystalBird f in h.flock.birds ) busy |= f.Busy;
            // got it
            if ( h.flock.preyCaught ) { h.flock.preyCaught = false; if ( after.TryGetValue( h , out b ) & afterOf.TryGetValue( h , out o ) && o.flock.birds.Contains( b ) ) { Away( o , b , 18f + 20f * UnityEngine.Random.value ); foreach ( CrystalBird s in o.flock.birds ) if ( ( s.p - b.p ).Flat < 9 ) { s.mind.shock = Math.Max( s.mind.shock , 1.1 ); s.mind.from = b.p; s.mind.hasFrom = true; } } after.Remove( h ); }
            bool any = after.TryGetValue( h , out b ) & afterOf.TryGetValue( h , out o ) && o.awake && !b.down && !b.gone && o.flock.birds.Contains( b ) && ( h.flock.inside == null || h.flock.inside( Where( o , b ) ) );
            if ( h.awake && ( !any || pick && !busy ) ) {
                // the flock with the most in it that is near , and one out of that
                any = false; float best = 0f; Vector3 me = h.now;
                foreach ( Home e in homes ) {
                    if ( e == h || !e.awake || e.caged || e.wet && CrystalBird.Swims( e.kind ) || e.kind.hunts == Hunts.HuntsBirds || small && !Flutters( e.kind ) || e.kind.halfWide * e.kind.halfLong > h.kind.halfWide * h.kind.halfLong * 1.7 || e.flock.birds.Count == 0 ) continue;
                    CrystalBird one = e.flock.birds[(int)( UnityEngine.Random.value * .999f * e.flock.birds.Count )]; if ( one.down || one.gone ) continue;
                    Vector3 w1 = Where( e , one ); float d = ( w1 - me ).magnitude; if ( d > ( small ? 110f : 260f ) || h.flock.inside != null && !h.flock.inside( w1 ) ) continue;
                    float k = ( 1f + .25f * e.flock.birds.Count ) * ( .5f + UnityEngine.Random.value ) / ( 1f + d / 130f ); if ( k > best ) { best = k; b = one; o = e; any = true; }
                }
                if ( any ) { after[h] = b; afterOf[h] = o; }
            }
            h.flock.preyHere = any && !h.caged; if ( !any ) continue;
            h.flock.preyAt = Where( o , b ); h.flock.preyGo = b.Busy ? b.Heading : ( b.v * Size( o ) ).ToUnity;
            // it comes down through them , and they open like a hand
            foreach ( CrystalBird f in h.flock.birds ) if ( f.Stooping ) {
                Vector3 at = Where( h , f );
                foreach ( Home e in homes ) if ( e != h && e.awake && ( e.now - at ).sqrMagnitude < 3600f ) foreach ( CrystalBird s in e.flock.birds ) {
                    Vector3 d = Where( e , s ) - at; if ( d.sqrMagnitude > 170f || s.mind.shock > .9 ) continue;
                    s.mind.shock = Math.Max( s.mind.shock , 1.25 ); s.mind.from = s.p - ( new V3( d ) * ( 1 / Size( e ) ) ).OnGround; s.mind.hasFrom = true;
                }
            }
        }
    }
    int taken; Vector3 youGo;                       // how you go
    void Take( Home h , CrystalBird b , Vector3 p )
    {
        float size = Size( h );
        Caught c = h.kind.caught;
        // into the crystals it is made of , that go on the way you were going and then come to you. They are what you get , when they are there
        CrystalBurst.standIn = standIn;
        CrystalBurst.Of( b , h.at , size , 1 - late / H , Mathf.Max( 2f , h.shown[Math.Max( 0 , h.flock.birds.IndexOf( b ) )] ) , youGo , c.crystals , c.crystalType );
        if ( God.instance != null ) {
            if ( God.particleSystems != null ) { ParticleSystem ps = God.particleSystems.Get( GodParticleType.Eat ); if ( ps != null ) { ps.transform.position = p; ps.Play(); } }
            if ( God.audio != null && God.sounds != null ) God.audio.Play( God.sounds.eatClip );
            if ( God.wren != null && c.fullness > 0f ) God.wren.stats.FullnessAdd( c.fullness );
        }
        var d = new Chance( seed + ++taken );
        foreach ( CrystalBird o in h.flock.birds ) if ( o != b ) { o.mind.shock = Math.Max( o.mind.shock , 1.1 ); o.mind.from = b.p; o.mind.hasFrom = true; o.WakeUp( .05 + .4 * d.Next() ); }
        Away( h , b , c.backAfter * ( .7f + .7f * (float)d.Next() ) );
        onCatch.Invoke( h.kind , p );
    }

    // ── The part above the mood , once a frame
    static double RainNow() { return Application.isPlaying && God.instance != null && God.weatherManager != null ? God.weatherManager.Rain : 0; }
    static double NightNow() { Light sun = Application.isPlaying && God.instance != null && God.weatherManager != null && God.weatherManager.sunManager != null ? God.weatherManager.sunManager.sun : null; return sun != null ? Sm( -.02 , .12 , sun.transform.forward.y ) : 0; }
    void Live( Home h , bool here , Vector3 you )
    {
        float size = Size( h );
        CrystalFlock S = h.flock; CrystalRoamer r = h.roamer; CrystalBirdSO q = h.kind; double dt = Min( passed , .25f );
        // changed while it runs
        if ( h.caged ) Measure( h , h.place );
        r.likes = q.likes; r.wants = q.lookingFor; r.around = q.around;
        if ( h.place != null ) { if ( h.perches.Length != h.place.perches.Length ) h.perches = new Vector3[h.place.perches.Length]; for ( int i = 0; i < h.perches.Length; i++ ) h.perches[i] = h.place.perches[i] != null ? h.place.perches[i].position : Vector3.down * 9999f; }

        double speed = q.flight.speed * size * ( 1 + ( q.around.travelSpeed - 1 ) * r.going ) * ( S.bed > 0 ? Max( .3 , q.water.swimSpeed ) : 1 ) , left = 0 , fear = 0 , up = 0;
        if ( h.awake ) {
            V3 m = V3.zero; double k = 1.0 / Math.Max( 1 , S.birds.Count );
            int with = 0; foreach ( CrystalBird b in S.birds ) if ( !b.Busy ) with++;          // one that is off after something doesn't take the others along
            if ( with > 0 ) k = 1.0 / with;
            foreach ( CrystalBird b in S.birds ) if ( with == 0 || !b.Busy ) { m = Add( m , b.p , k ); fear += b.mind.x[CrystalMind.SCARED] * k; up += b.aloft * k; }
            if ( with > 0 ) h.middle = m;
        }
        else if ( h.top == null ) {
            // nobody looks: they go on , only simpler
            Vector3 to = World( r.spot ) + h.off , c = h.at + new Vector3( (float)( h.middle.x * size ) , 0f , (float)( h.middle.z * size ) ); to.y = c.y = 0f;
            Vector3 d = Vector3.MoveTowards( c , to , (float)( speed * .8 * dt ) ) - c; d.y = 0f;
            if ( d.sqrMagnitude > 0f ) {
                h.at += d; h.at.y = (float)Floor( h.at.x , h.at.z ); S.trees.Clear(); S.bright = null; Holds( h );
                foreach ( CrystalBird b in S.birds ) { b.Elsewhere(); if ( !b.down ) { b.aloft = h.high; } b.StartInATree(); }
            }
        }
        foreach ( Crumbs f in S.food ) left += Max( 0 , f.left ) / 1.2 / Math.Max( 1 , S.food.Count );
        Vector3 now = h.at + new Vector3( (float)( h.middle.x * size ) , 0f , (float)( h.middle.z * size ) );
        now.y = (float)( Floor( now.x , now.z ) + ( h.awake ? up : h.high ) ); h.now = now;
        r.youAreHere = here; r.you = Down( you ); r.rainy = Max( rain , RainNow() ); double dark = Max( night , NightNow() ); r.night = q.upWhen == UpWhen.ByDay ? dark : q.upWhen == UpWhen.ByNight ? 1 - dark : 0; r.food = left; r.scare = Max( r.scare * Math.Exp( -dt / 3 ) , fear );
        if ( ( h.roosts -= (float)dt ) < 0f ) { h.roosts = 1.6f + .8f * UnityEngine.Random.value; Roosts( h ); }
        WhenFound? did = r.Act; r.Step( dt , new CrystalRoamer.Point( now.x - h.off.x - corner.x , now.z - h.off.z - corner.z ) , speed );
        h.me.x = now.x - h.off.x - corner.x; h.me.z = now.z - h.off.z - corner.z;
        h.high = h.flock.bed > 0 ? 0 : Max( 0 , r.high - q.flight.height * size );
        if ( h.caged ) h.high = Max( 0 , Min( h.high , h.mid.y + h.half.y - Floor( now.x , now.z ) - ( q.flight.height + 4 + 2 * q.halfWide ) * size ) );         // and the lid

        // where they are drawn to: never so far ahead that they lose each other
        if ( S.bed > 0 && h.place == null ) { Vector3 to = Offshore( World( r.spot ) , Needs( q ) * h.scale ); h.off = Vector3.MoveTowards( h.off , to , 6f * (float)dt ); }
        V3 want = new V3( ( corner.x + r.spot.x + h.off.x - h.at.x ) / size , 0 , ( corner.z + r.spot.z + h.off.z - h.at.z ) / size ) , go = ( want - h.middle ).OnGround; double far1 = go.Flat , lead = 26 + 10 * r.going;
        S.home = far1 > lead ? Add( h.middle.OnGround , go , lead / far1 ) : want;
        if ( h.top != null ) { S.home = new V3( ( h.top.Value.x - h.at.x ) / size , 0 , ( h.top.Value.z - h.at.z ) / size ); h.high = 0; }
        S.going = r.going; S.fast = q.around.travelSpeed * r.hurry;
        // they sat long enough. One after the other they go up again , only because
        if ( did == WhenFound.SitsOnIt && r.Act == null ) h.bored = 7f; h.bored -= (float)dt;
        if ( h.awake && h.bored > 0f ) foreach ( CrystalBird b in S.birds ) if ( b.down && !b.OnItsWay && UnityEngine.Random.value < dt * .45 ) b.GoUp();
        if ( ( h.since += (float)dt ) > 1f ) { h.since = 0f; if ( r.going < .6 ) S.Leave( 36 ); }

        // what they came for leans on what they feel. What they do about it is up to them
        for ( int i = 0; i < 7; i++ ) S.lean[i] = 0;
        S.settle = 0; S.round = null;
        V3 at = r.thing != null ? new V3( ( corner.x + r.thing.x + h.off.x - h.at.x ) / size , 0 , ( corner.z + r.thing.z + h.off.z - h.at.z ) / size ) : V3.zero;
        switch ( r.Act ) {
            case WhenFound.EatsIt:       S.lean[CrystalMind.HUNGRY] += .55; S.settle = .45; if ( h.at_ != r.thing ) for ( int i = 0; i < S.food.Count; i++ ) { S.food[i].p = Add( at , Fwd( i * 137 ) , i * 1.6 ); S.food[i].left = 1.2; S.food[i].wait = 0; } break;
            case WhenFound.SitsOnIt:     S.lean[CrystalMind.TIRED] += .22; S.lean[CrystalMind.RESTLESS] -= .30; S.settle = .85; break;
            case WhenFound.CirclesIt:    S.lean[CrystalMind.CURIOUS] += .50; S.settle = -.7; S.round = new Spot { p = at }; break;
            case WhenFound.CollectsIt:   S.lean[CrystalMind.CURIOUS] += .35; S.settle = .55; break;
            case WhenFound.HidesInIt:    S.lean[CrystalMind.TIRED] += .32; S.lean[CrystalMind.RESTLESS] -= .40; S.lean[CrystalMind.PLAYFUL] -= .30; S.settle = .85; break;
            case WhenFound.PlaysWithIt:  S.lean[CrystalMind.PLAYFUL] += .55; S.lean[CrystalMind.LONELY] += .15; break;
        }
        h.at_ = r.Act != null ? r.thing : null;
        if ( h.bored > 0f ) { S.lean[CrystalMind.RESTLESS] += .7; S.lean[CrystalMind.TIRED] -= .4; S.settle = Min( S.settle , -.5 ); }
        else if ( r.bored ) { S.lean[CrystalMind.TIRED] += .25; S.settle = Max( S.settle , .6 ); }
        S.lean[CrystalMind.RESTLESS] += .45 * r.going + .30 * r.rainy * q.likes.rain; S.lean[CrystalMind.TIRED] += .28 * r.night * ( 1 - r.going ) - .15 * r.going; if ( q.likes.rain > 0 ) S.lean[CrystalMind.PLAYFUL] += .35 * r.rainy * q.likes.rain;
    }
    // asked once a second , because looking for it is slow when it isn't there
    bool  game;
    float ask;
    bool Wren()
    {
        if ( !game && Time.unscaledTime > ask ) { ask = Time.unscaledTime + 1f; game = God.instance != null; if ( game && OceanRenderer.Instance != null && Mathf.Abs( OceanRenderer.Instance.SeaLevel - seaAt ) > .05f ) Settle(); }
        return game && God.instance != null && God.wren != null;
    }
    bool Same() { for ( int i = 0; i < kinds.Count; i++ ) if ( kinds[i] != was[i] ) return false; return true; }

    float Wanted( Home h , CrystalBird b , float shown , float d )
    {
        if ( detail != Crystals.ByDistance ) return (int)detail;
        float one = allOfThemWithin * Size( h ) * ( shown > 1.5f ? 1.12f : 1f ) * Mathf.Max( .7f , (float)b.q.halfWide / 2.5f );     // a little further on the way out , so it doesn't flicker
        return d < one ? 4f : d < one * 2f ? 3f : d < one * 4f ? 2f : 1f;
    }

    void You( Home h , bool here , Vector3 you , Vector3 go )
    {
        float size = Size( h );
        CrystalFlock S = h.flock;
        V3 p = new V3( ( you.x - h.at.x ) / size , ( you.y - h.at.y ) / size - ( CrystalBird.InTrees( h.kind ) ? CrystalTree.AT[(int)h.kind.sits].low : 0 ) , ( you.z - h.at.z ) / size );
        if ( h.roamer != null ) p.y = ( you.y - h.now.y ) / size;
        if ( !here || ( p - S.home.OnGround ).Length > 27 ) { S.you = null; return; }
        if ( S.you == null ) S.you = new Visitor();
        float dt = passed;
        S.you.p = p; S.you.v = Math.Min( 9 , go.magnitude / size * .5 ); S.you.t += dt;
        S.you.trust = Cl( S.you.trust + ( S.you.v < 2.5 ? dt / 9 : -dt / 14 ) );       // sit still and they get used to you
    }

    // only: just for that camera. Nothing: for all there are
    void Shows( Camera cam , Camera only )
    {
        if ( draw == null || !draw.Ready() ) return;
        if ( cam != null ) GeometryUtility.CalculateFrustumPlanes( cam , seen );
        draw.Begin();
        double back = 1 - late / H;
        float  dt   = passed;
        bool   picky = BirdManager.Filtering;       // the bird manager only wants to see some of them
        foreach ( Home h in homes ) {
            if ( !h.awake ) continue;
            float size = Size( h );
            for ( int i = 0; i < h.flock.birds.Count; i++ ) {
                CrystalBird b = h.flock.birds[i];
                if ( picky && !BirdManager.Shows( h.kind.name , b ) ) continue;
                if ( cam != null && !InView( Where( h , b ) , (float)Max( b.q.halfWide , b.q.halfLong + b.q.trail.length ) * size + ( h.close ? 6f : 1f ) ) ) continue;
                draw.Bird( b , h.at , size , back , h.shown[i] , h.close );
            }
            foreach ( CrystalTree t in h.flock.trees )
                if ( cam == null || InView( new Vector3( h.at.x + (float)t.c.x * size , (float)t.floor + size * 2f , h.at.z + (float)t.c.z * size ) , 8f * size ) ) draw.Tree( t , h.at , size , h.kind.lines , (int)h.kind.drawn , h.close );
            Color spray = new Color( .96f , .99f , 1f ) , sand = new Color( .97f , .93f , .82f ) , ink = h.kind.lines;
            for ( int i = h.rings.Count - 1; i >= 0; i-- ) {
                Ringed r = h.rings[i]; r.t += dt; h.rings[i] = r;
                if ( r.t >= r.T ) { h.rings.RemoveAt( i ); continue; }
                float u = r.t / r.T;
                draw.Ring( new Vector3( h.at.x + (float)r.p.x * size , (float)r.floor + .03f + Swell( h , r.p , r.floor ) , h.at.z + (float)r.p.z * size ) , r.r * size * ( .15f + .85f * ( 1f - ( 1f - u ) * ( 1f - u ) ) ) , 1f - u , r.floor <= seaAt + .05 ? spray : sand , ink );
            }
            for ( int i = h.drops.Count - 1; i >= 0; i-- ) {
                Dropped d = h.drops[i]; d.t += dt; d.p = Add( d.p , d.v , dt ); d.v.y -= 9 * dt; h.drops[i] = d;
                if ( d.t > 1.2f || d.p.y < -.1 ) { h.drops.RemoveAt( i ); continue; }
                draw.Chip( new Vector3( h.at.x + (float)d.p.x * size , (float)( d.floor + d.p.y * size ) + Swell( h , d.p , d.floor ) , h.at.z + (float)d.p.z * size ) , d.v.ToUnity + Vector3.up * .01f , new Vector3( .3f , .2f , 1f ) , .22f * size , d.floor <= seaAt + .05 ? spray : sand , ink );
            }
            // what is loose in the water goes up , wavering , and is gone at the top
            for ( int i = h.bubbles.Count - 1; i >= 0; i-- ) {
                Bubble u = h.bubbles[i]; u.t += dt; double rises = .9 + 5 * u.r , k = 1 - Math.Exp( -3 * dt ) , slow = Math.Exp( -2.4 * dt );
                u.v = new V3( u.v.x * slow + 1.5 * Math.Sin( u.t * 5.1 ) * dt , u.v.y + ( rises - u.v.y ) * k , u.v.z * slow + 1.5 * Math.Cos( u.t * 4.3 ) * dt ); u.p = Add( u.p , u.v , dt ); h.bubbles[i] = u;
                if ( u.p.y > -.04 ) { h.bubbles.RemoveAt( i ); if ( u.r > .09 && h.rings.Count < 24 ) h.rings.Add( new Ringed { p = u.p.OnGround , r = .35f , T = .7f , floor = seaAt } ); continue; }
                draw.Chip( new Vector3( h.at.x + (float)u.p.x * size , seaAt + (float)( u.p.y - u.r ) * size + Swell( h , u.p , seaAt ) , h.at.z + (float)u.p.z * size ) , new Vector3( .25f * Mathf.Sin( (float)u.t * 4f ) , 1f , .25f * Mathf.Cos( (float)u.t * 3.3f ) ) , new Vector3( .3f , .2f , 1f ) , (float)u.r * 2f * size , spray , ink );
            }
            if ( h.close ) Things( h , ink );
        }
        draw.Draw( gameObject.layer , only );
    }
    bool InView( Vector3 p , float r ) { for ( int i = 0; i < 6; i++ ) if ( seen[i].GetDistanceToPoint( p ) < -r ) return false; return true; }

    // what there is to eat , and the something new
    void Things( Home h , Color ink )
    {
        float size = Size( h );
        for ( int i = 0; i < h.flock.food.Count; i++ ) for ( int j = 0; j < 5; j++ ) {
            Crumbs f = h.flock.food[i]; CrystalBird b1 = i < h.flock.birds.Count ? h.flock.birds[i] : null;
            if ( f.left <= j * .22 ) continue;
            // whoever sits on a branch has its own up there. Hanging ones don't come down for any
            bool tree = CrystalBird.InTrees( h.kind ); if ( tree && ( h.kind.sits != Perch.OnABranch || b1 == null || !b1.down || b1.tree == null || j > 1 ) ) continue;
            float a = j * 2.4f , r = tree ? .05f * j : .16f + .13f * j; Vector3 p = Out( h , f.p + new V3( r * Mathf.Cos( a ) , 0 , r * Mathf.Sin( a ) ) ); if ( tree ) p.y = (float)b1.tree.floor; else if ( f.deep != null ) p.y = seaAt + (float)( f.deep.Value + .25 * Math.Sin( j * 2.1 + h.flock.clock * .8 ) ) * size;
            draw.Chip( p + Vector3.up * .02f * size , new Vector3( Mathf.Cos( j * 2.4f ) , .5f , Mathf.Sin( j * 2.4f ) ) , Vector3.up , .26f * size , new Color( .91f , .635f , .227f ) , ink );
        }
        Bright b = h.flock.bright;
        if ( b == null ) return;
        float t = (float)h.flock.clock;
        draw.Chip( Out( h , b.p ) + Vector3.up * ( .10f + .05f * Mathf.Sin( t * 1.7f ) ) * size , Vector3.up , new Vector3( Mathf.Cos( t * .8f ) , 0f , Mathf.Sin( t * .8f ) ) , .62f * size , new Color( 1f , .992f , .957f ) , ink );
    }
    Vector3 Out( Home h , V3 p ) { float x = h.at.x + (float)p.x * Size( h ) , z = h.at.z + (float)p.z * Size( h ); return new Vector3( x , (float)Floor( x , z ) , z ); }

    // ── Who is that ─────────────────────────────────────────────────────────────────────────────
    public Home middle; public CrystalBird middleBird;
    void OnGUI()
    {
        if ( !live || !showNames || Event.current.type != EventType.Repaint ) return;
        Camera cam = Camera.main;
        if ( cam == null ) return;
        middle = null; middleBird = null;
        float close = .3f;
        foreach ( Home h in homes ) if ( h.awake && ( h.Now( size ) - cam.transform.position ).sqrMagnitude < 90f * 90f )
            foreach ( CrystalBird b in h.flock.birds ) {
                Vector3 v = cam.WorldToViewportPoint( Where( h , b ) );
                if ( v.z < 0f || v.z > 80f ) continue;
                float d = new Vector2( ( v.x - .5f ) * cam.aspect , v.y - .5f ).magnitude + v.z * .004f;
                if ( d < close ) { close = d; middle = h; middleBird = b; }
            }
        if ( middle == null ) return;
        if ( big == null ) {
            big   = new GUIStyle( GUI.skin.label ) { fontSize = 22 , fontStyle = FontStyle.Bold };
            small = new GUIStyle( GUI.skin.label ) { fontSize = 13 };
        }
        CrystalBirdSO q = middle.kind;
        Vector3 s = cam.WorldToScreenPoint( Where( middle , middleBird ) );
        float   x = s.x + 60f , y = Screen.height - s.y - 60f;
        GUI.Label( new Rect( x , y , 420f , 30f ) , q.name , big );
        GUI.Label( new Rect( x , y + 27f , 520f , 20f ) , "flies: " + Words( q.flies ) + "   lands: " + Words( q.landing ) + ( CrystalTree.Off( q.sits ) ? "   sits: " + Words( q.sits ) + " , " + Words( q.holdsOn ) : q.swims != Swim.StaysOnTop ? "   in the water: " + Words( q.swims ) + ( middleBird.sub ? " , " + middleBird.InTheWaterItIs : "" ) : "   walks: " + Words( q.walk ) ) , small );
        if ( middle.roamer != null ) { GUI.Label( new Rect( x , y + 45f , 520f , 20f ) , middle.roamer.Says() , small ); y += 17f; }
        for ( int i = 0; i < 7; i++ ) {
            GUI.Label( new Rect( x , y + 47f + i * 15f , 70f , 20f ) , CrystalMind.names[i] , small );
            GUI.DrawTexture( new Rect( x + 68f , y + 54f + i * 15f , 90f * (float)middleBird.mind.x[i] , 5f ) , Texture2D.whiteTexture );
        }
    }
    // SkisOnWater: skis on water
    static readonly Dictionary<Enum , string> said = new Dictionary<Enum , string>();
    static string Words( Enum e )
    {
        string w;
        if ( said.TryGetValue( e , out w ) ) return w;
        var o = new System.Text.StringBuilder();
        foreach ( char c in e.ToString() ) { if ( char.IsUpper( c ) && o.Length > 0 ) o.Append( ' ' ); o.Append( char.ToLower( c ) ); }
        return said[e] = o.ToString();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( 1f , .8f , .4f , .6f );
        Gizmos.DrawWireSphere( transform.position , reach );
        foreach ( Home h in homes ) { Gizmos.color = h.wet ? new Color( .3f , .7f , 1f ) : new Color( 1f , .7f , .3f ); Gizmos.DrawWireSphere( h.Now( Size( h ) ) , 20f * Size( h ) ); }
    }
}
}
