using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
public class CrystalBirdGarden : MonoBehaviour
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
        public readonly List<float> shown = new List<float>();              // for each bird: how many crystals , 1 to 4 , on its way there
        public readonly List<Ringed> rings = new List<Ringed>();
        public readonly List<Dropped> drops = new List<Dropped>();
    }
    public struct Ringed  { public V3 p; public float r , t , T; public double floor; }
    public struct Dropped { public V3 p , v; public float t; public double floor; }

    public readonly List<Home> homes = new List<Home>();
    [NonSerialized] public Transform standIn;       // you , when there's no wren

    CrystalBirdDraw draw;                           // made when it starts: Unity doesn't let a component make these any sooner
    readonly Plane[] seen = new Plane[6];
    float[,] heights; Vector3 origin , ground;      // the terrain , as numbers any thread can read
    int      across;
    double   late;
    Vector3  youWas;
    List<CrystalBirdSO> was = new List<CrystalBirdSO>();
    GUIStyle big , small;

    // ── The land ────────────────────────────────────────────────────────────────────────────────
    void ReadLand()
    {
        if ( OceanRenderer.Instance != null ) water = OceanRenderer.Instance.SeaLevel;
        if ( terrain == null )
            foreach ( Terrain t in Terrain.activeTerrains ) { Vector3 l = transform.position - t.transform.position; if ( l.x >= 0f && l.z >= 0f && l.x <= t.terrainData.size.x && l.z <= t.terrainData.size.z ) { terrain = t; break; } }
        heights = null;
        if ( terrain == null ) { Debug.LogWarning( "[Crystal birds] no terrain here , so they live on a flat floor as high as this object." , this ); return; }
        TerrainData d = terrain.terrainData;
        across  = d.heightmapResolution;
        heights = d.GetHeights( 0 , 0 , across , across );
        origin  = terrain.transform.position;
        ground  = d.size;
    }

    // how high the land is there , the sea left out
    public double Land( double x , double z )
    {
        if ( heights == null ) return _flat;
        double u = Cl( ( x - origin.x ) / ground.x ) * ( across - 1 ) , w = Cl( ( z - origin.z ) / ground.z ) * ( across - 1 );
        int i = Math.Min( (int)u , across - 2 ) , j = Math.Min( (int)w , across - 2 );
        u -= i; w -= j;
        return origin.y + ground.y * Mix( Mix( heights[j , i] , heights[j , i + 1] , u ) , Mix( heights[j + 1 , i] , heights[j + 1 , i + 1] , u ) , w );
    }
    double _flat;
    // and what a bird would stand on
    double Floor( double x , double z ) { return Max( Land( x , z ) , water ); }

    double Steep( double x , double z , double s ) { return Hyp( Land( x + s , z ) - Land( x - s , z ) , Land( x , z + s ) - Land( x , z - s ) ) / ( 2 * s ); }

    // ── Homes ───────────────────────────────────────────────────────────────────────────────────
    // looks over the land and gives everybody a place: dry and flat , or open water. The first ones live nearest to this object
    public void Settle()
    {
        homes.Clear();
        _flat = transform.position.y;
        ReadLand();
        was = new List<CrystalBirdSO>( kinds );
        List<CrystalBirdSO> who = kinds.FindAll( k => k != null );
        if ( who.Count == 0 ) who.AddRange( Resources.LoadAll<CrystalBirdSO>( "DesignConfigs/GemBirds" ) );
        if ( who.Count == 0 ) { Debug.LogWarning( "[Crystal birds] nobody lives here: Kinds is empty and there are none in Resources/DesignConfigs/GemBirds." , this ); return; }

        List<Vector3> dry = Spots( false ) , wet = Spots( true );
        var taken = new List<Vector3>();
        System.Random dice = new System.Random( seed );
        for ( int i = 0; i < who.Count; i++ ) {
            bool swims = CrystalBird.Wet( who[i] );
            Vector3 at = Free( swims ? wet : dry , taken );
            taken.Add( at );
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
            bool ok = heights == null || ( wet ? y < water - .3 : y > water + .5 && Steep( X , Z , r * .5 ) < .5 );
            for ( int k = 0; ok && heights != null && k < 8; k++ ) {
                double e = Land( X + Mathf.Sin( k * .785f ) * r , Z + Mathf.Cos( k * .785f ) * r );
                ok = wet ? e < water - .1 : e > water + .2 && Abs( e - y ) < r * .8;
            }
            if ( ok ) l.Add( new Vector3( X , (float)Max( y , water ) , Z ) );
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

    Home MoveIn( CrystalBirdSO kind , Vector3 at , bool wet , int luck )
    {
        CrystalFlock S = new CrystalFlock( luck ) { wet = wet };
        Home h = new Home { kind = kind , at = at , wet = wet , flock = S };
        S.planted = t => t.floor = Stands( h , t.c ) + CrystalTree.AT[(int)t.k].low * size;
        S.digs = c => .4 + Min( 5 , ( Stands( h , c ) - Around( h , c , 3 , false ) ) / size );
        S.under  = b => Under( h , b );
        S.better = p => Better( h , p );
        Func<V3> any = S.somewhere;
        S.somewhere  = () => { V3 p = any(); for ( int i = 0; i < 9 && !Good( h , p ); i++ ) p = any(); return p; };
        S.onRing = ( p , r , T ) => { if ( h.close && h.rings.Count < 24 ) h.rings.Add( new Ringed { p = p , r = (float)r , T = (float)T , floor = Floor( h.at.x + p.x * size , h.at.z + p.z * size ) } ); };
        S.onDrop = ( p , v ) => { if ( h.close && h.drops.Count < 60 ) h.drops.Add( new Dropped { p = p , v = v , floor = Floor( h.at.x + p.x * size , h.at.z + p.z * size ) } ); };
        S.Furnish();
        int n = CrystalFlock.Shaped( kind.flocks ) ? inAFlock : 1 + kind.mind.together;
        for ( int i = 0; i < n; i++ ) {
            double a = ( i * 137 + 40 ) * RAD , far1 = i == 0 ? 0 : 3.4 + .9 * i; bool down = i % 3 != 2 && !CrystalFlock.Shaped( kind.flocks );
            V3 p = new V3( far1 * Cos( a ) , down ? 0 : 5 + .4 * i , far1 * Sin( a ) );
            S.Add( kind , p , S.chance.Next() * 360 , down , luck + 31 * i );
            h.shown.Add( 1f );
        }
        return h;
    }

    // ── What the real ground is like. The birds only know a flat one , so it is lifted under each of them to where the land is. These three run on other threads
    void Under( Home h , CrystalBird b )
    {
        if ( b.Perched ) { InATree( h , b ); return; }
        double s = size , x = h.at.x + b.p.x * s , z = h.at.z + b.p.z * s , is_ = Floor( x , z ) , up = b.p.y - b.lift;
        if ( b.floor == 0 && b.air == 0 ) b.floor = b.air = is_;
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
    // a tree stands a little higher where the hill rises next to it , so what hangs from it isn't in the hill
    double Stands( Home h , V3 c ) { double at = Floor( h.at.x + c.x * size , h.at.z + c.z * size ); return at + .8 * ( Around( h , c , 1.5 , true ) - at ); }
    double Around( Home h , V3 c , double r , bool high )
    {
        double to = Floor( h.at.x + c.x * size , h.at.z + c.z * size );
        for ( int i = 0; i < 12; i++ ) { double a = i * Math.PI / 6 , y = Floor( h.at.x + ( c.x + Math.Cos( a ) * r ) * size , h.at.z + ( c.z + Math.Sin( a ) * r ) * size ); to = high ? Max( to , y ) : Min( to , y ); }
        return to;
    }
    // one that comes down in a tree thinks the ground is higher , by as much as it takes to get there. Near the tree it goes by how high the land is under that
    void InATree( Home h , CrystalBird b )
    {
        double s = size , x = h.at.x + b.p.x * s , z = h.at.z + b.p.z * s , low = CrystalTree.AT[(int)b.q.sits].low * s , to = Floor( x , z );
        if ( !b.down ) for ( int i = 1; i < 4; i++ ) to = Max( to , Floor( x + b.v.x * s * .3 * i , z + b.v.z * s * .3 * i ) );
        if ( b.floor == 0 && b.air == 0 ) { b.air = to; b.floor = to + low; }
        b.air += ( to - b.air ) * Ease( to > b.air ? 3.4 : 1.3 );
        double near1 = b.tree == null ? 0 : b.down ? 1 : Sm( 11 , 3 , ( b.tree.c - b.p ).Flat );
        b.floor += ( Mix( b.air + low , b.tree != null ? b.tree.floor : 0 , near1 ) - b.floor ) * Ease( b.down ? 12 : 7 );
        // and never into a hill that rises faster than that
        if ( !b.down ) b.floor = Max( b.floor , Floor( x , z ) + low - .6 * ( low + Max( 0 , b.p.y - b.lift ) * s ) );
        b.slopeX = b.slopeZ = 0;
    }
    bool Good( Home h , V3 p )
    {
        if ( heights == null ) return true;
        double x = h.at.x + p.x * size , z = h.at.z + p.z * size , y = Land( x , z );
        return h.wet ? y < water - .05 : y > water + .1 && Steep( x , z , Max( .4 , size ) ) < .8;
    }
    // round and round from where it wanted to be , until there is somewhere it can stand
    V3 Better( Home h , V3 p )
    {
        if ( Good( h , p ) ) return p;
        for ( int i = 1; i < 40; i++ ) { double a = i * 2.4 , r = .8 * Sqrt( i ) * 1.6; V3 q = new V3( p.x + r * Sin( a ) , p.y , p.z + r * Cos( a ) ); if ( Good( h , q ) ) return q; }
        return h.flock.home;
    }

    // ── Living ──────────────────────────────────────────────────────────────────────────────────
    void OnEnable()  { draw = new CrystalBirdDraw(); Settle(); }
    void OnDisable() { if ( draw != null ) draw.Dispose(); draw = null; }

    // where a bird is in the world
    public Vector3 Where( Home h , CrystalBird b ) { V3 p = b.p + ( b.before - b.p ) * ( 1 - late / H ); return new Vector3( h.at.x + (float)( p.x * size ) , (float)( b.floor + ( p.y + b.raised ) * size ) , h.at.z + (float)( p.z * size ) ); }

    void Update()
    {
        if ( kinds.Count != was.Count || !Same() ) Settle();
        Camera cam = Camera.main;
        Vector3 eye = cam != null ? cam.transform.position : transform.position;

        late += Mathf.Min( Time.deltaTime , .1f );
        int n = Math.Min( 4 , (int)( late / H ) );
        late = n == 4 ? 0 : late - n * H;

        // you
        Vector3 you = Vector3.zero , go = Vector3.zero; bool here = false;
        if ( theyMindYou ) {
            if ( Wren() ) { you = God.wren.transform.position; here = true; }
            else if ( standIn != null ) { you = standIn.position; here = true; }
            if ( Time.deltaTime > 0f ) go = ( you - youWas ) / Time.deltaTime;
            youWas = you;
        }

        // told to land on water now , or not any more: it moves house
        for ( int i = 0; i < homes.Count; i++ ) if ( CrystalBird.Wet( homes[i].kind ) != homes[i].wet ) {
            Home h = homes[i]; var others = new List<Vector3>();
            foreach ( Home o in homes ) if ( o != h ) others.Add( o.at );
            homes[i] = MoveIn( h.kind , Free( Spots( !h.wet ) , others ) , !h.wet , seed + 97 * i );
        }

        foreach ( Home h in homes ) {
            CrystalKind.Of( h.kind );               // made again here if you changed something , not on all the threads at once
            float d = ( h.at - eye ).magnitude;
            h.awake = d < far && h.broken == null;
            h.close = d < near;
            h.steps = h.awake ? n : 0;
            h.flock.wind = wind;
            if ( !h.awake ) continue;
            You( h , here , you , go );
            for ( int i = 0; i < h.flock.birds.Count; i++ ) {
                CrystalBird b = h.flock.birds[i];
                float to = Wanted( b , h.shown[i] , ( Where( h , b ) - eye ).magnitude );
                h.shown[i] = Mathf.MoveTowards( h.shown[i] , to , Time.deltaTime * 1.7f );
                b.level   = Mathf.Clamp( Mathf.CeilToInt( h.shown[i] - .001f ) , 1 , 4 );
                b.careful = h.close;
            }
        }

        // each home by itself , on as many threads as there are
        if ( n > 0 ) Parallel.ForEach( homes , h => {
            try { for ( int i = 0; i < h.steps; i++ ) h.flock.Step(); }
            catch ( Exception e ) { h.broken = e.ToString(); }
        } );
        foreach ( Home h in homes ) if ( h.broken != null && h.awake ) { h.awake = false; Debug.LogError( "[Crystal birds] " + h.kind.name + " stopped: " + h.broken , h.kind ); }
    }
    // asked once a second , because looking for it is slow when it isn't there
    bool  game;
    float ask;
    bool Wren()
    {
        if ( !game && Time.unscaledTime > ask ) { ask = Time.unscaledTime + 1f; game = God.instance != null; if ( game && OceanRenderer.Instance != null && Mathf.Abs( OceanRenderer.Instance.SeaLevel - water ) > .05f ) Settle(); }
        return game && God.instance != null && God.wren != null;
    }
    bool Same() { for ( int i = 0; i < kinds.Count; i++ ) if ( kinds[i] != was[i] ) return false; return true; }

    float Wanted( CrystalBird b , float shown , float d )
    {
        if ( detail != Crystals.ByDistance ) return (int)detail;
        float one = allOfThemWithin * size * ( shown > 1.5f ? 1.12f : 1f ) * Mathf.Max( .7f , (float)b.q.halfWide / 2.5f );     // a little further on the way out , so it doesn't flicker
        return d < one ? 4f : d < one * 2f ? 3f : d < one * 4f ? 2f : 1f;
    }

    void You( Home h , bool here , Vector3 you , Vector3 go )
    {
        CrystalFlock S = h.flock;
        V3 p = new V3( ( you.x - h.at.x ) / size , ( you.y - h.at.y ) / size - CrystalTree.AT[(int)h.kind.sits].low , ( you.z - h.at.z ) / size );
        if ( !here || p.Length > 27 ) { S.you = null; return; }
        if ( S.you == null ) S.you = new Visitor();
        float dt = Time.deltaTime;
        S.you.p = p; S.you.v = Math.Min( 9 , go.magnitude / size * .5 ); S.you.t += dt;
        S.you.trust = Cl( S.you.trust + ( S.you.v < 2.5 ? dt / 9 : -dt / 14 ) );       // sit still and they get used to you
    }

    void LateUpdate()
    {
        if ( draw == null || !draw.Ready() ) return;
        Camera cam = Camera.main;
        if ( cam != null ) GeometryUtility.CalculateFrustumPlanes( cam , seen );
        draw.Begin();
        double back = 1 - late / H;
        float  dt   = Time.deltaTime;
        foreach ( Home h in homes ) {
            if ( !h.awake ) continue;
            for ( int i = 0; i < h.flock.birds.Count; i++ ) {
                CrystalBird b = h.flock.birds[i];
                if ( cam != null && !InView( Where( h , b ) , (float)Max( b.q.halfWide , b.q.halfLong + b.q.trail.length ) * size + ( h.close ? 6f : 1f ) ) ) continue;
                draw.Bird( b , h.at , size , back , h.shown[i] , h.close );
            }
            foreach ( CrystalTree t in h.flock.trees )
                if ( cam == null || InView( new Vector3( h.at.x + (float)t.c.x * size , (float)t.floor + size * 2f , h.at.z + (float)t.c.z * size ) , 8f * size ) ) draw.Tree( t , h.at , size , h.kind.lines , (int)h.kind.drawn , h.close );
            Color foam = h.wet ? new Color( .96f , .99f , 1f ) : new Color( .97f , .93f , .82f ) , ink = h.kind.lines;
            for ( int i = h.rings.Count - 1; i >= 0; i-- ) {
                Ringed r = h.rings[i]; r.t += dt; h.rings[i] = r;
                if ( r.t >= r.T ) { h.rings.RemoveAt( i ); continue; }
                float u = r.t / r.T;
                draw.Ring( new Vector3( h.at.x + (float)r.p.x * size , (float)r.floor + .03f , h.at.z + (float)r.p.z * size ) , r.r * size * ( .15f + .85f * ( 1f - ( 1f - u ) * ( 1f - u ) ) ) , 1f - u , foam , ink );
            }
            for ( int i = h.drops.Count - 1; i >= 0; i-- ) {
                Dropped d = h.drops[i]; d.t += dt; d.p = Add( d.p , d.v , dt ); d.v.y -= 9 * dt; h.drops[i] = d;
                if ( d.t > 1.2f || d.p.y < -.1 ) { h.drops.RemoveAt( i ); continue; }
                draw.Chip( new Vector3( h.at.x + (float)d.p.x * size , (float)( d.floor + d.p.y * size ) , h.at.z + (float)d.p.z * size ) , d.v.ToUnity + Vector3.up * .01f , new Vector3( .3f , .2f , 1f ) , .22f * size , foam , ink );
            }
            if ( h.close ) Things( h , ink );
        }
        draw.Draw( gameObject.layer );
    }
    bool InView( Vector3 p , float r ) { for ( int i = 0; i < 6; i++ ) if ( seen[i].GetDistanceToPoint( p ) < -r ) return false; return true; }

    // what there is to eat , and the something new
    void Things( Home h , Color ink )
    {
        for ( int i = 0; i < h.flock.food.Count; i++ ) for ( int j = 0; j < 5; j++ ) {
            Crumbs f = h.flock.food[i]; CrystalBird b1 = i < h.flock.birds.Count ? h.flock.birds[i] : null;
            if ( f.left <= j * .22 ) continue;
            // whoever sits on a branch has its own up there. Hanging ones don't come down for any
            bool tree = CrystalTree.Off( h.kind.sits ); if ( tree && ( h.kind.sits != Perch.OnABranch || b1 == null || !b1.down || b1.tree == null || j > 1 ) ) continue;
            float a = j * 2.4f , r = tree ? .05f * j : .16f + .13f * j; Vector3 p = Out( h , f.p + new V3( r * Mathf.Cos( a ) , 0 , r * Mathf.Sin( a ) ) ); if ( tree ) p.y = (float)b1.tree.floor;
            draw.Chip( p + Vector3.up * .02f * size , new Vector3( Mathf.Cos( j * 2.4f ) , .5f , Mathf.Sin( j * 2.4f ) ) , Vector3.up , .26f * size , new Color( .91f , .635f , .227f ) , ink );
        }
        Bright b = h.flock.bright;
        if ( b == null ) return;
        float t = (float)h.flock.clock;
        draw.Chip( Out( h , b.p ) + Vector3.up * ( .10f + .05f * Mathf.Sin( t * 1.7f ) ) * size , Vector3.up , new Vector3( Mathf.Cos( t * .8f ) , 0f , Mathf.Sin( t * .8f ) ) , .62f * size , new Color( 1f , .992f , .957f ) , ink );
    }
    Vector3 Out( Home h , V3 p ) { float x = h.at.x + (float)p.x * size , z = h.at.z + (float)p.z * size; return new Vector3( x , (float)Floor( x , z ) , z ); }

    // ── Who is that ─────────────────────────────────────────────────────────────────────────────
    public Home middle; public CrystalBird middleBird;
    void OnGUI()
    {
        if ( !showNames || Event.current.type != EventType.Repaint ) return;
        Camera cam = Camera.main;
        if ( cam == null ) return;
        middle = null; middleBird = null;
        float close = .3f;
        foreach ( Home h in homes ) if ( h.awake && ( h.at - cam.transform.position ).sqrMagnitude < 90f * 90f )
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
        GUI.Label( new Rect( x , y + 27f , 520f , 20f ) , "flies: " + Words( q.flies ) + "   lands: " + Words( q.landing ) + ( CrystalTree.Off( q.sits ) ? "   sits: " + Words( q.sits ) + " , " + Words( q.holdsOn ) : "   walks: " + Words( q.walk ) ) , small );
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
        foreach ( Home h in homes ) { Gizmos.color = h.wet ? new Color( .3f , .7f , 1f ) : new Color( 1f , .7f , .3f ); Gizmos.DrawWireSphere( h.at , 20f * size ); }
    }
}
}
