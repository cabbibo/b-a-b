using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Plants
{
// Flowers and grass grow where you've painted them: Bird Island > Terrain Painter > Flowers / Grass.
// Each of the eight brushes is a mix: as many kinds as you like , each with its own amount.
//
// Only what's near you exists. The ground is cut into squares , small ones close and big ones far , and each grows its plants
// from the paint when you come near ( PlantMath ) and forgets them behind you. Close ones are meshes , far ones imposters ,
// and with distance fewer and bigger ones stand in for the rest , so a field keeps its color to the horizon.
//
// Menu: Bird Island > Flowers and grass
[ExecuteAlways]
public class PaintedPlants : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public PlantSO plant;
        [Tooltip( "Which of the eight brushes it's in. Several plants on one brush = a mix. 8 to 15 are the eight biomes: it grows wherever that biome is painted." )]
        [Range( 0 , 15 )] public int brush;
        [Tooltip( "1 = as many as this plant likes." )]
        [Range( 0f , 4f )] public float amount = 1f;
        [Range( .25f , 3f )] public float size = 1f;
        [Tooltip( "Birds find on these what the plant feeds them: nectar , seeds or bugs. Off = just to look at , unless you paint Bird Food on them." )]
        public bool feeds = true;
    }

    public List<Row> plants = new List<Row>();
    [Tooltip( "What you call the eight brushes. Empty = named after what's in them." )]
    public string[]  names = new string[8];
    [Tooltip( "How thick each of the eight mixes ( and then the eight biomes ) grows where its paint is full. 1 = as its plants' own amounts say." )]
    public float[]   density = { 1f , 1f , 1f , 1f , 1f , 1f , 1f , 1f };

    [Header( "All of them" )]
    [Range( 0f , 2f )] public float amount = 1f;
    [Tooltip( "How far out everything goes , on top of each plant's own numbers and the quality level's detail." )]
    [Range( .25f , 2f )] public float howFar = 1f;
    public bool shadows = true;
    [Tooltip( "Milliseconds a frame for growing new squares while you fly. They grow far ahead of you , so a little is enough." )]
    [Range( .2f , 5f )] public float work = 1f;

    [Header( "Where" )]
    [Tooltip( "Empty = the island in this scene." )]
    public IslandData island;
    [Tooltip( "Height of the sea , when the game's own sea isn't loaded." )]
    public float sea = 0f;
    public int   seed = 3;

    public static PaintedPlants It { get; private set; }
    public int Drawn     { get; private set; }
    public int Triangles { get; private set; }
    public int Calls     { get; private set; }
    public int Kept      { get; private set; }      // in memory
    public int Waiting   { get; private set; }      // squares still to grow

    public const int   BATCH = 450;                 // one instanced draw
    const        int   TOP   = 4;                   // the biggest squares are TILE * 2 ^ TOP
    const        float FINE  = 1.2f;                // cut a square in four when you're closer than this many of its sides

    class Patch
    {
        public float made = -1f;                    // the share of its plants it has. -1 = not looked at yet
        public bool  old;                           // painted over since
        public int   has = -1;                      // any paint here ? -1 = don't know
        public float used;
        public int   count;
        public Matrix4x4[][] place;                 // in batches , the last to go first
        public float[][]     rank;
        public Vector3       middle;
    }

    class Tile
    {
        public int     level , x , z;
        public Bounds  bounds;
        public Patch[] patches;
        public Tile[]  kids;
    }

    struct Want { public Tile tile; public int row; public float share , near; }

    Terrain     terrain;
    PlantGround ground;
    byte[][]    paint;          // [ map ] , 4 a texel
    int         texels = 1024;
    byte[][]    most;           // [ brush ][ square ] : the strongest paint in each smallest square
    int         squares;        // a side
    Tile[]      roots;
    int         rootsAside;
    float       seaNow;
    uint[]      seeds;
    float       farthest;
    bool        ready;
    float       lookAgain , cleaned;

    readonly List<Want>     wants = new List<Want>();
    readonly List<PlantOne> grown = new List<PlantOne>();
    readonly Plane[]        planes = new Plane[6];

    MaterialPropertyBlock props;
    readonly float[]      rankNow = new float[BATCH];
    class Close { public Matrix4x4[] place = new Matrix4x4[BATCH]; public float[] rank = new float[BATCH]; public int n; }
    Close[]               close;      // the ones near enough to be meshes , by row

    static readonly int Rank   = Shader.PropertyToID( "_FieldRank" );
    static readonly int GrowId = Shader.PropertyToID( "_FieldGrow" );
    static readonly int Switch = Shader.PropertyToID( "_FieldSwitch" );
    static readonly int Eye    = Shader.PropertyToID( "_FieldEye" );

    static float Now => Time.realtimeSinceStartup;

    void OnEnable()
    {
        It = this;
        Begin();
        Camera.onPreCull += Draw;
#if UNITY_EDITOR
        TerrainCallbacks.heightmapChanged += Sculpted;
#endif
    }

    void OnDisable()
    {
        if ( It == this ) It = null;
        Camera.onPreCull -= Draw;
#if UNITY_EDITOR
        TerrainCallbacks.heightmapChanged -= Sculpted;
#endif
        roots = null; paint = null; most = null; ready = false;
    }

    void OnValidate() { if ( ready ) Regrow(); }

    // ── The paint ────────────────────────────────────────────────────────────────────────────────

    // Reads the island's paint again , from its saved maps.
    [ContextMenu( "Read the paint again" )]
    public void Begin()
    {
        ready = false;
        IslandData i = Island();
        if ( i == null || i.terrain == null || i.terrain.terrainData == null ) return;
        terrain = i.terrain;
        ground  = new TerrainGround( terrain , i.transform.position );
        paint   = new byte[4][];         // flowers and grass 1 and 2 , biomes 1 and 2
        most    = new byte[16][];
        squares = Mathf.CeilToInt( Mathf.Max( ground.size.x , ground.size.z ) / PlantMath.TILE );
        paint[0] = Read( i.plantMap1 );
        paint[1] = Read( i.plantMap2 );
        for ( int m = 0; m < 2; m++ ) Strongest( m , null );
        Biomes( i );
        ready = true;
        Regrow();
    }

    // the biomes are only read when something grows in them
    void Biomes( IslandData i )
    {
        for ( int m = 2; m < 4; m++ ) if ( most[m * 4] == null && plants.Exists( r => r.brush / 4 == m ) ) { paint[m] = Read( m == 2 ? i.biomeMap1 : i.biomeMap2 ); Strongest( m , null ); }
    }

    IslandData Island()
    {
        if ( island != null ) return island;
        foreach ( IslandData i in FindObjectsOfType<IslandData>() ) if ( i.gameObject.scene == gameObject.scene ) return i;
        return null;
    }

    byte[] Read( Texture2D map )
    {
        if ( map == null ) return null;
        if ( !map.isReadable ) { Debug.LogWarning( "[Plants] " + map.name + " needs Read/Write ticked in its import settings." , this ); return null; }
        Color32[] c;
        if ( texels == 0 || texels == map.width || paint[0] == null && paint[1] == null && paint[2] == null ) { texels = map.width; c = map.GetPixels32( 0 ); }
        else { c = new Color32[texels * texels]; for ( int z = 0; z < texels; z++ ) for ( int x = 0; x < texels; x++ ) c[z * texels + x] = map.GetPixelBilinear( ( x + .5f ) / texels , ( z + .5f ) / texels ); }       // all of them the same size
        var b = new byte[c.Length * 4];
        for ( int k = 0; k < c.Length; k++ ) { b[k * 4] = c[k].r; b[k * 4 + 1] = c[k].g; b[k * 4 + 2] = c[k].b; b[k * 4 + 3] = c[k].a; }
        return b;
    }

    // From the Terrain Painter while you paint , before anything is saved. Only the squares you touched grow again.
    public void Painted( int map , float[] data )
    {
        if ( !ready ) Begin();
        if ( !ready ) return;
        texels = Mathf.RoundToInt( Mathf.Sqrt( data.Length / 4 ) );
        byte[] was = paint[map];
        var    now = new byte[data.Length];
        for ( int k = 0; k < now.Length; k++ ) now[k] = (byte)( Mathf.Clamp01( data[k] ) * 255f + .5f );
        paint[map] = now;
        Strongest( map , was );
    }

    // The strongest paint in every smallest square , and which squares changed.
    void Strongest( int map , byte[] was )
    {
        byte[] now = paint[map];
        for ( int c = 0; c < 4; c++ ) most[map * 4 + c] = new byte[squares * squares];
        if ( now == null ) return;
        float tx = PlantMath.TILE / ground.size.x * texels , tz = PlantMath.TILE / ground.size.z * texels;
        for ( int z = 0; z < squares; z++ ) for ( int x = 0; x < squares; x++ ) {
            // a texel more all round , because the paint is smooth between them
            int  i0 = Mathf.Clamp( Mathf.FloorToInt( x * tx ) - 1 , 0 , texels - 1 ) , i1 = Mathf.Clamp( Mathf.CeilToInt( ( x + 1 ) * tx ) , 0 , texels - 1 );
            int  j0 = Mathf.Clamp( Mathf.FloorToInt( z * tz ) - 1 , 0 , texels - 1 ) , j1 = Mathf.Clamp( Mathf.CeilToInt( ( z + 1 ) * tz ) , 0 , texels - 1 );
            int  r = 0 , g = 0 , b = 0 , a = 0;
            bool changed = false;
            for ( int j = j0; j <= j1; j++ ) for ( int k = ( j * texels + i0 ) * 4 , e = ( j * texels + i1 ) * 4; k <= e; k += 4 ) {
                if ( now[k] > r ) r = now[k];
                if ( now[k + 1] > g ) g = now[k + 1];
                if ( now[k + 2] > b ) b = now[k + 2];
                if ( now[k + 3] > a ) a = now[k + 3];
                if ( was != null && was.Length == now.Length && ( was[k] != now[k] || was[k + 1] != now[k + 1] || was[k + 2] != now[k + 2] || was[k + 3] != now[k + 3] ) ) changed = true;
            }
            int s = z * squares + x;
            most[map * 4][s] = (byte)r; most[map * 4 + 1][s] = (byte)g; most[map * 4 + 2][s] = (byte)b; most[map * 4 + 3][s] = (byte)a;
            if ( ( changed || was == null || was.Length != now.Length ) && roots != null ) Old( x , z , map );
        }
    }

    void Old( int x , int z , int map )
    {
        int at = ( z >> TOP ) * rootsAside + ( x >> TOP );
        if ( at >= roots.Length ) return;
        for ( Tile t = roots[at]; t != null; ) {
            for ( int r = 0; r < t.patches.Length; r++ ) if ( map < 0 || plants[r].brush / 4 == map ) { t.patches[r].old = true; t.patches[r].has = -1; }
            if ( t.kids == null ) break;
            int half = t.level - 1;
            t = t.kids[( x >> half & 1 ) + ( z >> half & 1 ) * 2];
        }
    }

#if UNITY_EDITOR
    void Sculpted( Terrain t , RectInt where , bool done )
    {
        if ( !ready || t != terrain || roots == null ) return;
        float k = 1f / ( t.terrainData.heightmapResolution - 1 );
        int x0 = Mathf.FloorToInt( where.xMin * k * ground.size.x / PlantMath.TILE ) , x1 = Mathf.FloorToInt( where.xMax * k * ground.size.x / PlantMath.TILE );
        int z0 = Mathf.FloorToInt( where.yMin * k * ground.size.z / PlantMath.TILE ) , z1 = Mathf.FloorToInt( where.yMax * k * ground.size.z / PlantMath.TILE );
        for ( int z = Mathf.Max( 0 , z0 ); z <= Mathf.Min( squares - 1 , z1 ); z++ ) for ( int x = Mathf.Max( 0 , x0 ); x <= Mathf.Min( squares - 1 , x1 ); x++ ) Old( x , z , -1 );
    }
#endif

    // Forget every plant and grow them again. Call it after changing the list from code.
    public void Regrow()
    {
        roots = null;
        if ( !ready ) return;
        IslandData here = Island(); if ( here != null ) Biomes( here );
        seaNow     = Sea();
        rootsAside = ( squares + ( 1 << TOP ) - 1 ) >> TOP;
        seeds      = new uint[plants.Count];
        close      = new Close[plants.Count];
        farthest   = 0f;
        for ( int r = 0; r < plants.Count; r++ ) {
            close[r] = new Close();
            if ( plants[r].plant == null ) continue;
            seeds[r] = PlantMath.Mix( PlantMath.Name( plants[r].plant.name ) + (uint)plants[r].brush * 7919u + (uint)seed * 104729u );
            farthest = Mathf.Max( farthest , plants[r].plant.endsAt );
        }
        roots = new Tile[rootsAside * rootsAside];
        for ( int z = 0; z < rootsAside; z++ ) for ( int x = 0; x < rootsAside; x++ ) roots[z * rootsAside + x] = Make( TOP , x , z );
    }

    float Sea() => Crest.OceanRenderer.Instance != null ? Crest.OceanRenderer.Instance.SeaLevel : sea;

    // ── The squares ──────────────────────────────────────────────────────────────────────────────

    static float Side( int level ) => PlantMath.TILE * ( 1 << level );

    Tile Make( int level , int x , int z )
    {
        var t = new Tile { level = level , x = x , z = z , patches = new Patch[plants.Count] };
        for ( int r = 0; r < plants.Count; r++ ) t.patches[r] = new Patch();
        // roughly how high the ground is there , until its plants say better
        float s = Side( level ) , lo = 1e9f , hi = -1e9f;
        for ( int j = 0; j <= 4; j++ ) for ( int i = 0; i <= 4; i++ ) {
            float h = ground.Height( ground.origin.x + Mathf.Min( ground.size.x , ( x + i * .25f ) * s ) , ground.origin.z + Mathf.Min( ground.size.z , ( z + j * .25f ) * s ) );
            lo = Mathf.Min( lo , h ); hi = Mathf.Max( hi , h );
        }
        float more = 6f + ( hi - lo ) * .25f;
        t.bounds = new Bounds( new Vector3( ground.origin.x + ( x + .5f ) * s , ( lo + hi ) * .5f , ground.origin.z + ( z + .5f ) * s ) , new Vector3( s , hi - lo + more * 2f , s ) );
        return t;
    }

    bool Has( Tile t , int row )
    {
        Patch p = t.patches[row];
        if ( p.has < 0 ) p.has = Look( t , row ) ? 1 : 0;
        return p.has == 1;
    }

    bool Look( Tile t , int row )
    {
        byte[] m = most[plants[row].brush]; if ( m == null ) return false;
        int x0 = t.x << t.level , z0 = t.z << t.level , x1 = Mathf.Min( squares , x0 + ( 1 << t.level ) ) , z1 = Mathf.Min( squares , z0 + ( 1 << t.level ) );
        for ( int z = z0; z < z1; z++ ) for ( int x = x0; x < x1; x++ ) if ( m[z * squares + x] > 2 ) return true;
        return false;
    }

    public float Density( int brush ) => density != null && brush < density.Length ? Mathf.Clamp( density[brush] , 0f , 4f ) : 1f;
    float Amount( int row ) => plants[row].amount * amount * Density( plants[row].brush );
    bool Is( int row ) => plants[row].plant != null && plants[row].plant.mesh != null && Amount( row ) > 0f;

    // Everything it could have to show at this distance has been grown , however roughly.
    bool Grown( Tile t , float near )
    {
        for ( int r = 0; r < t.patches.Length; r++ ) if ( t.patches[r].made < 0f && Is( r ) && near < Ends( r ) ) return false;
        return true;
    }

    float reach = 1f;
    float Ends( int row ) => plants[row].plant.endsAt * reach;

    void Ask( Tile t , float near )
    {
        for ( int r = 0; r < t.patches.Length; r++ ) {
            Patch p = t.patches[r];
            if ( !Is( r ) || near > Ends( r ) ) continue;
            p.used = Now;
            float need = Mathf.Min( 1f , plants[r].plant.KeepAt( near ) );
            if ( p.made < need || p.old ) wants.Add( new Want { tile = t , row = r , share = need , near = near } );
        }
    }

    void Grow( Want w )
    {
        Tile  t = w.tile;
        Patch p = t.patches[w.row];
        Row   r = plants[w.row];
        // in steps , with some to spare , so it isn't grown again for every meter you come closer
        float share = 1f;
        while ( share * .7f > w.share * 1.1f ) share *= .7f;
        p.old  = false;
        p.made = share;
        Kept  -= p.count;
        p.count = 0; p.place = null; p.rank = null;
        grown.Clear();
        if ( Has( t , w.row ) ) {
            byte[] m = most[r.brush];
            int n = 1 << t.level , x0 = t.x << t.level , z0 = t.z << t.level;
            for ( int z = z0; z < Mathf.Min( squares , z0 + n ); z++ ) for ( int x = x0; x < Mathf.Min( squares , x0 + n ); x++ )
                if ( m[z * squares + x] > 2 ) PlantMath.Grow( r.plant , Amount( w.row ) , seeds[w.row] , paint[r.brush / 4] , texels , r.brush % 4 , ground , seaNow , x , z , share , grown );
        }
        if ( grown.Count == 0 ) return;
        if ( t.level > 0 ) grown.Sort( ByRank );

        int batches = ( grown.Count + BATCH - 1 ) / BATCH;
        p.count = grown.Count;
        p.place = new Matrix4x4[batches][];
        p.rank  = new float[batches][];
        float lo = t.bounds.min.y , hi = t.bounds.max.y;
        for ( int b = 0; b < batches; b++ ) {
            int many = Mathf.Min( BATCH , grown.Count - b * BATCH );
            p.place[b] = new Matrix4x4[many];
            p.rank[b]  = new float[many];
            for ( int i = 0; i < many; i++ ) {
                PlantOne o = grown[b * BATCH + i];
                o.size *= r.size;
                p.place[b][i] = PlantMath.Place( o );
                p.rank[b][i]  = o.rank;
                lo = Mathf.Min( lo , o.pos.y - 1f ); hi = Mathf.Max( hi , o.pos.y + 1f );
            }
        }
        t.bounds.SetMinMax( new Vector3( t.bounds.min.x , lo , t.bounds.min.z ) , new Vector3( t.bounds.max.x , hi , t.bounds.max.z ) );
        Kept += p.count;
    }

    static readonly Comparison<PlantOne> ByRank = ( a , b ) => a.rank.CompareTo( b.rank );
    static readonly Comparison<Want>     ByNear = ( a , b ) => a.near.CompareTo( b.near );
    readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

    // Grow what's missing , nearest first , for as long as there's time this frame.
    void Work()
    {
        Waiting = wants.Count;
        if ( wants.Count == 0 ) return;
        wants.Sort( ByNear );
        double most = Application.isPlaying ? work : 12.0;
        watch.Restart();
        foreach ( Want w in wants ) {
            Grow( w );
            if ( watch.Elapsed.TotalMilliseconds > most ) break;
        }
        wants.Clear();
#if UNITY_EDITOR
        if ( !Application.isPlaying ) { UnityEditor.EditorApplication.QueuePlayerLoopUpdate(); UnityEditor.SceneView.RepaintAll(); }
#endif
    }

    // Forget what nobody has looked at for a while.
    void Clean()
    {
        if ( Now - cleaned < 3f ) return;
        cleaned = Now;
        foreach ( Tile t in roots ) Clean( t );
    }

    bool Clean( Tile t )
    {
        bool used = false;
        if ( t.kids != null ) {
            foreach ( Tile k in t.kids ) used |= Clean( k );
            if ( !used ) t.kids = null;
        }
        foreach ( Patch p in t.patches ) {
            if ( p.made < 0f ) continue;
            if ( Now - p.used < 15f ) { used = true; continue; }
            Kept -= p.count;
            p.count = 0; p.place = null; p.rank = null; p.made = -1f;
        }
        return used;
    }

    // ── Drawing ──────────────────────────────────────────────────────────────────────────────────
    Vector3 eye;
    Camera  cam;
    int     drawn , triangles , calls;

    void Draw( Camera c )
    {
        if ( ( c.cullingMask & ( 1 << gameObject.layer ) ) == 0 || c.cameraType == CameraType.Preview ) return;
        if ( !ready && Now > lookAgain ) { lookAgain = Now + 1f; Begin(); }
        if ( !ready || terrain == null || plants.Count == 0 ) return;
        if ( roots == null || seeds.Length != plants.Count || Mathf.Abs( Sea() - seaNow ) > .1f ) Regrow();

        cam   = c;
        eye   = c.transform.position;
        reach = howFar * ( Application.isPlaying ? Mathf.Clamp( PerfController.detail , .25f , 2f ) : 1f );
        drawn = triangles = calls = 0;
        props ??= new MaterialPropertyBlock();
        GeometryUtility.CalculateFrustumPlanes( c , planes );

        foreach ( Tile t in roots ) Visit( t );
        for ( int r = 0; r < plants.Count; r++ ) if ( close[r].n > 0 ) SendClose( r );

        bool main = c.CompareTag( "MainCamera" );
        if ( main ) { Drawn = drawn; Triangles = triangles; Calls = calls; }
        if ( main || !Application.isPlaying ) { Work(); Clean(); } else wants.Clear();
    }

    void Visit( Tile t )
    {
        float near = Mathf.Sqrt( t.bounds.SqrDistance( eye ) );
        if ( near > farthest * reach ) return;
        bool any = false;
        for ( int r = 0; r < t.patches.Length && !any; r++ ) any = Is( r ) && near < Ends( r ) && ( t.patches[r].count > 0 || Has( t , r ) );
        if ( !any ) return;

        float side = Side( t.level );
        if ( t.level > 0 && near < side * FINE ) {
            t.kids ??= new[] { Make( t.level - 1 , t.x * 2 , t.z * 2 ) , Make( t.level - 1 , t.x * 2 + 1 , t.z * 2 ) , Make( t.level - 1 , t.x * 2 , t.z * 2 + 1 ) , Make( t.level - 1 , t.x * 2 + 1 , t.z * 2 + 1 ) };
            // the same plants are in both , so changing over can't be seen. Until the small ones have grown , the big one stays
            bool all = true;
            if ( Grown( t , near ) ) foreach ( Tile k in t.kids ) {
                float d = Mathf.Sqrt( k.bounds.SqrDistance( eye ) );
                if ( !Grown( k , d ) ) { all = false; Ask( k , d ); }
            }
            if ( all ) { foreach ( Tile k in t.kids ) Visit( k ); return; }
        } else {
            if ( !Grown( t , near ) && t.kids != null ) {
                Ask( t , near );
                foreach ( Tile k in t.kids ) Show( k , Mathf.Sqrt( k.bounds.SqrDistance( eye ) ) );
                return;
            }
            Ask( t , near );
        }
        Show( t , near );
    }

    void Show( Tile t , float near )
    {
        // grown ones stick out further. Close ones out of view can still throw a shadow into it
        Bounds b = t.bounds;
        b.Expand( 24f );
        bool seen = GeometryUtility.TestPlanesAABB( planes , b );
        if ( !seen && near > 40f ) return;
        float away = ( t.bounds.center - eye ).magnitude + t.bounds.extents.magnitude;

        for ( int r = 0; r < t.patches.Length; r++ ) {
            Patch p = t.patches[r];
            if ( p.count == 0 || !Is( r ) || near > Ends( r ) ) continue;
            p.used = Now;
            PlantSO k = plants[r].plant;
            float band = Mathf.Max( 6f , k.swapAt * .25f ) , keep = k.KeepAt( near );
            bool  far  = k.imposterQuad != null && k.imposterMaterial != null;
            if ( near < k.swapAt + band * .5f || !far ) Pick( r , p , far ? k.swapAt + band * .5f : Ends( r ) );
            if ( !far || !seen || away < k.swapAt - band * .5f ) continue;
            for ( int i = 0; i < p.place.Length && p.rank[i][0] < keep; i++ ) {
                float[] rank = p.rank[i];
                int n = keep >= 1f ? rank.Length : Array.BinarySearch( rank , keep );
                if ( n < 0 ) n = ~n;
                if ( n == 0 ) break;
                Array.Copy( rank , rankNow , rank.Length );
                Send( k , p.place[i] , rankNow , n , t.bounds , k.imposterQuad , k.imposterMaterial , shadows && near < k.shadowsTo , 6 );
            }
        }
    }

    // the ones close enough to be meshes , picked one by one so no triangle is spent on the others
    void Pick( int row , Patch p , float within )
    {
        Close q = close[row];
        float scale = plants[row].plant.meshScale , d2 = within * within;
        for ( int b = 0; b < p.place.Length; b++ ) for ( int i = 0; i < p.place[b].Length; i++ ) {
            Matrix4x4 m = p.place[b][i];
            float x = m.m03 - eye.x , y = m.m13 - eye.y , z = m.m23 - eye.z;
            if ( x * x + y * y + z * z > d2 ) continue;
            if ( scale != 1f ) {
                m.m00 *= scale; m.m01 *= scale; m.m02 *= scale;
                m.m10 *= scale; m.m11 *= scale; m.m12 *= scale;
                m.m20 *= scale; m.m21 *= scale; m.m22 *= scale;
            }
            q.place[q.n] = m;
            q.rank[q.n]  = p.rank[b][i];
            if ( ++q.n == BATCH ) SendClose( row );
        }
    }

    void SendClose( int row )
    {
        Close   q = close[row];
        PlantSO k = plants[row].plant;
        Send( k , q.place , q.rank , q.n , new Bounds( eye , Vector3.one * ( k.imposterQuad != null ? k.swapAt * 2f + 60f : k.endsAt * 2f ) ) , k.mesh , k.meshMaterial , shadows , (int)k.mesh.GetIndexCount( 0 ) / 3 );
        q.n = 0;
    }

    void Send( PlantSO k , Matrix4x4[] place , float[] rank , int n , Bounds where , Mesh mesh , Material material , bool shadow , int tris )
    {
        if ( material == null ) return;
        bool far = k.imposterQuad != null && k.imposterMaterial != null;
        where.Expand( 24f );
        props.SetFloatArray( Rank , rank );
        props.SetVector( GrowId , new Vector4( k.growFrom , k.grow , k.biggest , k.thinOut ) );
        props.SetVector( Switch , new Vector4( far ? k.swapAt : 1e7f , Mathf.Max( 6f , k.swapAt * .25f ) , k.farCutoff , k.endsAt * reach ) );
        props.SetVector( Eye , eye );
        var p = new RenderParams( material ) {
            camera            = cam ,
            layer             = gameObject.layer ,
            matProps          = props ,
            worldBounds       = where ,
            shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off ,
            receiveShadows    = true ,
            lightProbeUsage   = LightProbeUsage.Off ,
        };
        Graphics.RenderMeshInstanced( p , mesh , 0 , place , n );
        drawn += n; triangles += n * tris; calls++;
    }

    // ── For birds , bees and anybody else who wants a flower ─────────────────────────────────────

    // Is there anything painted here that feeds this ?
    public bool Feeds( PlantFood what )
    {
        for ( int r = 0; r < plants.Count; r++ ) if ( Is( r ) && plants[r].feeds && plants[r].plant.feeds == what ) return true;
        return false;
    }

    // The plants of one smallest square ( PlantMath.TILE , counted from the island's corner ): the very ones you see there.
    // At most this many , and the ones that are still there from far away. "every" = also the ones with Feeds off.
    public void In( int x , int z , PlantFood what , bool every , int atMost , List<Vector3> into )
    {
        if ( !ready ) Begin();
        if ( !ready || x < 0 || z < 0 || x >= squares || z >= squares ) return;
        if ( seeds == null || seeds.Length != plants.Count ) Regrow();
        for ( int r = 0; r < plants.Count && into.Count < atMost; r++ ) {
            PlantSO k = plants[r].plant;
            int brush = plants[r].brush;
            if ( !Is( r ) || most[brush] == null || k.feeds != what || ( !plants[r].feeds && !every ) || most[brush][z * squares + x] <= 2 ) continue;
            grown.Clear();
            float share = Mathf.Clamp( atMost * 2f / Mathf.Max( 1f , k.perHundred * Amount( r ) * ( PlantMath.TILE * PlantMath.TILE / 10000f ) ) , .02f , 1f );
            PlantMath.Grow( k , Amount( r ) , seeds[r] , paint[brush / 4] , texels , brush % 4 , ground , seaNow , x , z , share , grown );
            for ( int i = 0; i < grown.Count && into.Count < atMost; i++ ) {
                PlantOne o = grown[i];
                o.size *= plants[r].size;
                into.Add( PlantMath.On( o , k.feedsAt ) );
            }
        }
    }

    // Painted blossoms round a place , for whoever asks once and keeps them , like a beehive.
    public static List<Vector3> Blossoms( Vector3 at , float round , int atMost )
    {
        var found = new List<Vector3>();
        if ( It == null ) return found;
        if ( !It.ready ) It.Begin();
        if ( !It.ready ) return found;
        Vector3 l = at - It.ground.origin;
        const float T = PlantMath.TILE;
        int n = Mathf.CeilToInt( round / T );
        var some = new List<Vector3>();
        for ( int z = Mathf.FloorToInt( l.z / T ) - n; z <= Mathf.FloorToInt( l.z / T ) + n; z++ ) for ( int x = Mathf.FloorToInt( l.x / T ) - n; x <= Mathf.FloorToInt( l.x / T ) + n; x++ ) {
            some.Clear();
            It.In( x , z , PlantFood.Nectar , false , 16 , some );
            foreach ( Vector3 p in some ) if ( found.Count < atMost && ( p - at ).sqrMagnitude < round * round ) found.Add( p );
        }
        return found;
    }
}

class TerrainGround : PlantGround
{
    readonly TerrainData d;
    readonly Vector3     from;
    readonly bool[,]     solid;     // null = no holes in this one
    readonly int         holes;
    public TerrainGround( Terrain t , Vector3 paintedFrom )
    {
        d      = t.terrainData;
        from   = t.transform.position;
        origin = paintedFrom;
        size   = d.size;
        holes  = d.holesResolution;
        solid  = d.GetHoles( 0 , 0 , holes , holes );
        foreach ( bool b in solid ) if ( !b ) return;
        solid  = null;
    }
    public override float   Height( float x , float z ) => from.y + d.GetInterpolatedHeight( ( x - from.x ) / size.x , ( z - from.z ) / size.z );
    public override Vector3 Normal( float x , float z ) => d.GetInterpolatedNormal( ( x - from.x ) / size.x , ( z - from.z ) / size.z );
    public override bool    Hole( float x , float z )
    {
        if ( solid == null ) return false;
        int i = Mathf.Clamp( Mathf.FloorToInt( ( x - from.x ) / size.x * holes ) , 0 , holes - 1 ) , j = Mathf.Clamp( Mathf.FloorToInt( ( z - from.z ) / size.z * holes ) , 0 , holes - 1 );
        return !solid[j , i];
    }
}
}
