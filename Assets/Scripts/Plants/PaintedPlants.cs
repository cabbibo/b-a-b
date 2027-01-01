using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Plants
{
// Flowers and grass grow where you've painted them: Bird Island > Terrain > Terrain Painter > Flowers / Grass.
// Each of the eight brushes is a mix: as many kinds as you like , each with its own amount.
//
// Only what's near you exists. The ground is cut into squares , small ones close and big ones far , and each grows its plants
// from the paint when you come near ( PlantMath ) and forgets them behind you. Close ones are meshes , far ones imposters ,
// and with distance fewer and bigger ones stand in for the rest , so a field keeps its color to the horizon.
//
// Menu: Bird Island > Terrain > Flowers and grass
[ExecuteAlways]
public partial class PaintedPlants : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public PlantSO plant;
        [Tooltip( "Which of the eight brushes it's in. Several plants on one brush = a mix. 8 to 15 are the eight biomes: it grows wherever that biome is painted." )]
        [Range( 0 , 15 )] public int brush;
        [Tooltip( "1 = as many as this plant likes." )]
        [Min( 0f )] public float amount = 1f;
        [Range( .25f , 3f )] public float size = 1f;
        [Tooltip( "Birds find on these what the plant feeds them: nectar , seeds or bugs. Off = just to look at , unless you paint Bird Food on them." )]
        public bool feeds = true;
        [Tooltip( "It grows its own way here , not as the plant itself says." )]
        public bool    own;
        public Growing growing;
        public Growing Grows => own ? growing : plant.Grows();
        [HideInInspector] public int  also;     // in a biome: the brush with how much more or less of just this there is. 0 = none
        [HideInInspector] public float avoids;  // how much it stays out from under trees and shrubs ( PlantRoom )
        [HideInInspector] public TakesSpace space;  // in a biome: do the others keep out from under it
        [HideInInspector] public bool made;     // by a biome ( PaintedBiomes ) , which keeps it up to date
    }

    public List<Row> plants = new List<Row>();
    [Tooltip( "What you call the eight brushes. Empty = named after what's in them." )]
    public string[]  names = new string[8];
    [Tooltip( "How thick each of the eight mixes ( and then the eight biomes ) grows where its paint is full. 1 = as its plants' own amounts say." )]
    public float[]   density = { 1f , 1f , 1f , 1f , 1f , 1f , 1f , 1f };

    [Header( "All of them" )]
    [Range( 0f , 2f )] public float amount = 1f;
    [Tooltip( "How far they lean when a bird flies by , while you play. 0 = off." )]
    [Range( 0f , 2f )] public float bends = 1f;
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
    ushort[][]  paint;          // [ map ] , 4 a texel , PlantMath.ONE = 1 ( can be thicker )
    int         texels = 1024;
    ushort[][]  most;           // [ brush ][ square ] : the strongest paint in each smallest square
    int         squares;        // a side
    Tile[]      roots;
    int         rootsAside;
    float       seaNow;
    uint[]      seeds;
    float       farthest;
    [NonSerialized] bool ready;     // ( or it would still be true after a recompile , when the paint is gone )
    bool        clumps;
    PlantRoom   room;               // null = nobody avoids anybody
    int         changes;
    float       lookAgain , cleaned;

    readonly List<Want>     wants = new List<Want>();
    readonly List<PlantOne> grown = new List<PlantOne>();
    readonly Plane[]        planes = new Plane[6];

    MaterialPropertyBlock props;
    readonly float[]      rankNow = new float[BATCH];
    class Close { public Matrix4x4[] place = new Matrix4x4[BATCH]; public float[] rank = new float[BATCH]; public int n; }
    Close[]               close;      // the ones near enough to be meshes , by row , and after those the ones that are a middle mesh

    static readonly int Rank   = Shader.PropertyToID( "_FieldRank" );
    static readonly int GrowId = Shader.PropertyToID( "_FieldGrow" );
    static readonly int Switch = Shader.PropertyToID( "_FieldSwitch" );
    static readonly int From   = Shader.PropertyToID( "_FieldFrom" );
    static readonly int Eye    = Shader.PropertyToID( "_FieldEye" );
    static readonly int Bend   = Shader.PropertyToID( "_FieldBend" );

    public bool Began => ready;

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
        EndSolid();
        roots = null; paint = null; most = null; ready = false;
    }

    void OnValidate() { if ( ready ) Regrow(); }

    // ── The paint ────────────────────────────────────────────────────────────────────────────────

    // Reads the island's paint again , from its saved maps.
    [ContextMenu( "Read the paint again" )]
    public void Begin()
    {
        ready = false; roots = null; mixed.Clear();
        IslandData i = Island();
        if ( i == null || i.terrain == null || i.terrain.terrainData == null ) return;
        terrain = i.terrain;
        ground  = new TerrainGround( terrain , i.transform.position );
        paint   = new ushort[MIXED * 2][]; // flowers and grass 1 and 2 , biomes 1 and 2 , then all the other biomes'
        most    = new ushort[MIXED * 8][];
        read    = new bool[MIXED];
        squares = Mathf.CeilToInt( Mathf.Max( ground.size.x , ground.size.z ) / PlantMath.TILE );
        Need( i , 0 );
        Need( i , 1 );
        ReadBiomes( i );
        ready = true;
        Regrow();
    }

    // the biomes are only read when something grows in them
    void ReadBiomes( IslandData i )
    {
        from = new int[plants.Count];
        var fresh = new List<int>();
        for ( int r = 0; r < plants.Count; r++ ) {
            Row w = plants[r];
            if ( w.brush / 4 >= MIXED || w.also / 4 >= MIXED ) continue;
            Need( i , w.brush / 4 );
            from[r] = w.brush;
            if ( w.brush < 16 && w.also == 0 ) continue;
            if ( w.also > 0 ) Need( i , w.also / 4 );
            int k = mixed.IndexOf( ( w.brush , w.also ) );
            if ( k < 0 ) {
                if ( mixed.Count == MIXED * 4 ) { Debug.LogWarning( "[Plants] too many different biomes painted on one island." , this ); continue; }
                k = mixed.Count;
                mixed.Add( ( w.brush , w.also ) );
                if ( !fresh.Contains( k / 4 ) ) fresh.Add( k / 4 );
            }
            from[r] = MIXED * 4 + k;
        }
        foreach ( int d in fresh ) Mix( d );
    }

    // What grows in a biome gets its paint mixed: the biome's own , and what's painted more or less of just that thing. Those come
    // after the real maps , at MIXED. from: the channel each row really grows from.
    const int MIXED = 64;
    readonly List<( int whole , int also )> mixed = new List<( int , int )>();
    int[]  from;
    bool[] read;

    void Need( IslandData i , int m )
    {
        if ( read[m] ) return;
        read[m]  = true;
        paint[m] = Read( m == 0 ? i.plantMap1 : m == 1 ? i.plantMap2 : m == 2 ? i.biomeMap1 : m == 3 ? i.biomeMap2 : Biomes.PaintedBiomes.MapAfter( i , m - 4 ) , Less( m ) );
        if ( m < 4 ) Strongest( m , null );
    }

    // the maps after the first four can also say less than nothing , so they're kept one higher
    static float Less( int map ) => map < 4 ? 0f : 1f;

    void Mix( int d )
    {
        ushort[] was = paint[MIXED + d];
        var      now = new ushort[texels * texels * 4];
        for ( int c = 0; c < 4 && d * 4 + c < mixed.Count; c++ ) {
            ( int whole , int also ) = mixed[d * 4 + c];
            ushort[] a = paint[whole / 4] , b = also > 0 ? paint[also / 4] : null;
            if ( a != null && a.Length != now.Length ) a = null;
            if ( b != null && b.Length != now.Length ) b = null;
            int ka = whole % 4 , kb = also % 4 , oa = (int)( Less( whole / 4 ) * PlantMath.ONE ) , ob = (int)( Less( also / 4 ) * PlantMath.ONE );
            for ( int k = 0; k < now.Length; k += 4 ) {
                int v = ( a != null ? a[k + ka] - oa : 0 ) + ( b != null ? b[k + kb] - ob : 0 );
                now[k + c] = (ushort)( v < 0 ? 0 : v > 65535 ? 65535 : v );
            }
        }
        paint[MIXED + d] = now;
        Strongest( MIXED + d , was );
    }

    IslandData Island()
    {
        if ( island != null ) return island;
        foreach ( IslandData i in FindObjectsOfType<IslandData>() ) if ( i.gameObject.scene == gameObject.scene ) return i;
        return null;
    }

    ushort[] Read( Texture2D map , float more )
    {
        if ( map == null ) return null;
        if ( !map.isReadable ) { Debug.LogWarning( "[Plants] " + map.name + " needs Read/Write ticked in its import settings." , this ); return null; }
        Color[] c;
        if ( texels == 0 || texels == map.width || paint[0] == null && paint[1] == null && paint[2] == null ) { texels = map.width; c = map.GetPixels( 0 ); }
        else { c = new Color[texels * texels]; for ( int z = 0; z < texels; z++ ) for ( int x = 0; x < texels; x++ ) c[z * texels + x] = map.GetPixelBilinear( ( x + .5f ) / texels , ( z + .5f ) / texels ); }       // all of them the same size
        var b = new ushort[c.Length * 4];
        for ( int k = 0; k < c.Length; k++ ) { b[k * 4] = Paint( c[k].r + more ); b[k * 4 + 1] = Paint( c[k].g + more ); b[k * 4 + 2] = Paint( c[k].b + more ); b[k * 4 + 3] = Paint( c[k].a + more ); }
        return b;
    }

    static ushort Paint( float v ) => (ushort)( Mathf.Clamp( v , 0f , 65535f / PlantMath.ONE ) * PlantMath.ONE + .5f );
    const  int    SOME = (int)( 2f / 255f * PlantMath.ONE );    // less than this is nothing

    // From the Terrain Painter while you paint , before anything is saved. Only the squares you touched grow again.
    public void Painted( int map , float[] data )
    {
        if ( !ready ) Begin();
        if ( !ready ) return;
        if ( map >= MIXED ) return;
        texels = Mathf.RoundToInt( Mathf.Sqrt( data.Length / 4 ) );
        ushort[] was = paint[map];
        var      now = new ushort[data.Length];
        for ( int k = 0; k < now.Length; k++ ) now[k] = Paint( data[k] + Less( map ) );
        paint[map] = now;
        read[map]  = true;
        if ( map < 4 ) Strongest( map , was );
        for ( int d = 0; d * 4 < mixed.Count; d++ ) for ( int c = d * 4; c < Mathf.Min( mixed.Count , d * 4 + 4 ); c++ ) if ( mixed[c].whole / 4 == map || mixed[c].also > 0 && mixed[c].also / 4 == map ) { Mix( d ); break; }
    }

    // The strongest paint in every smallest square , and which squares changed.
    void Strongest( int map , ushort[] was )
    {
        ushort[] now = paint[map];
        room?.Clear();
        for ( int c = 0; c < 4; c++ ) most[map * 4 + c] = new ushort[squares * squares];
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
            most[map * 4][s] = (ushort)r; most[map * 4 + 1][s] = (ushort)g; most[map * 4 + 2][s] = (ushort)b; most[map * 4 + 3][s] = (ushort)a;
            if ( ( changed || was == null || was.Length != now.Length ) && roots != null ) Touched( x , z , map );
        }
    }

    // where they clump , a square's plants can stand up to two further on. And the ones that avoid those are next to them
    void Touched( int x , int z , int map )
    {
        solidOld = true; holds.Clear();
        int n = room != null ? clumps ? 4 : 1 : clumps ? 2 : 0;
        for ( int b = Mathf.Max( 0 , z - n ); b <= Mathf.Min( squares - 1 , z + n ); b++ ) for ( int a = Mathf.Max( 0 , x - n ); a <= Mathf.Min( squares - 1 , x + n ); a++ ) Old( a , b , map );
    }

    void Old( int x , int z , int map )
    {
        int at = ( z >> TOP ) * rootsAside + ( x >> TOP );
        if ( at >= roots.Length ) return;
        for ( Tile t = roots[at]; t != null; ) {
            for ( int r = 0; r < t.patches.Length; r++ ) if ( map < 0 || from[r] / 4 == map || room != null && room.Minds( r , b => from[b] / 4 == map ) ) { t.patches[r].old = true; t.patches[r].has = -1; }
            if ( t.kids == null ) break;
            int half = t.level - 1;
            t = t.kids[( x >> half & 1 ) + ( z >> half & 1 ) * 2];
        }
    }

#if UNITY_EDITOR
    void Sculpted( Terrain t , RectInt where , bool done )
    {
        if ( !ready || t != terrain || roots == null ) return;
        room?.Clear();
        float k = 1f / ( t.terrainData.heightmapResolution - 1 );
        int x0 = Mathf.FloorToInt( where.xMin * k * ground.size.x / PlantMath.TILE ) , x1 = Mathf.FloorToInt( where.xMax * k * ground.size.x / PlantMath.TILE );
        int z0 = Mathf.FloorToInt( where.yMin * k * ground.size.z / PlantMath.TILE ) , z1 = Mathf.FloorToInt( where.yMax * k * ground.size.z / PlantMath.TILE );
        for ( int z = Mathf.Max( 0 , z0 ); z <= Mathf.Min( squares - 1 , z1 ); z++ ) for ( int x = Mathf.Max( 0 , x0 ); x <= Mathf.Min( squares - 1 , x1 ); x++ ) Touched( x , z , -1 );
    }
#endif

    // Forget every plant and grow them again. Call it after changing the list from code.
    public void Regrow()
    {
        roots = null; solidOld = true; holds.Clear();
        if ( !ready ) return;
        IslandData here = Island(); if ( here != null ) ReadBiomes( here );
        seaNow     = Sea();
        rootsAside = ( squares + ( 1 << TOP ) - 1 ) >> TOP;
        seeds      = new uint[plants.Count];
        close      = new Close[plants.Count * 2];
        farthest   = 0f;
        clumps     = false;
        changes    = PlantSO.Changes;
        for ( int r = 0; r < plants.Count; r++ ) {
            close[r] = new Close(); close[plants.Count + r] = new Close();
            if ( plants[r].plant == null ) continue;
            seeds[r] = PlantMath.Mix( PlantMath.Name( plants[r].plant.name ) + (uint)plants[r].brush * 7919u + (uint)seed * 104729u );
            farthest = Mathf.Max( farthest , plants[r].plant.endsAt );
            clumps  |= plants[r].Grows.selfClumpiness > 0f;
        }
        var kinds = new PlantRoom.Kind[plants.Count];
        for ( int r = 0; r < plants.Count; r++ ) if ( Is( r ) ) kinds[r] = PlantRoom.Of( plants[r].plant , plants[r].size , plants[r].Grows , plants[r].avoids , plants[r].plant.Takes( plants[r].space ) );
        room = new PlantRoom( kinds , ground.origin , Sow );
        if ( !room.Any ) room = null;
        roots = new Tile[rootsAside * rootsAside];
        for ( int z = 0; z < rootsAside; z++ ) for ( int x = 0; x < rootsAside; x++ ) roots[z * rootsAside + x] = Make( TOP , x , z );
    }

    // all of one row in one smallest square , for the ones that keep away from them
    void Sow( int r , int x , int z , List<PlantOne> into )
    {
        ushort[] m = most[from[r]];
        if ( m == null || x < 0 || z < 0 || x >= squares || z >= squares || m[z * squares + x] <= SOME ) return;
        PlantMath.Grow( plants[r].plant , Amount( r ) , seeds[r] , paint[from[r] / 4] , texels , from[r] % 4 , ground , seaNow , x , z , 1f , into , Thick( m[z * squares + x] ) , plants[r].Grows , room , r );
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
        ushort[] m = most[from[row]]; if ( m == null ) return false;
        int x0 = t.x << t.level , z0 = t.z << t.level , x1 = Mathf.Min( squares , x0 + ( 1 << t.level ) ) , z1 = Mathf.Min( squares , z0 + ( 1 << t.level ) );
        for ( int z = z0; z < z1; z++ ) for ( int x = x0; x < x1; x++ ) if ( m[z * squares + x] > SOME ) return true;
        return false;
    }

    static float Thick( ushort most ) => Mathf.Max( 1f , most / PlantMath.ONE );    // painted over 1 = that many times as thick

    public float Density( int brush ) => density != null && brush < density.Length ? Mathf.Max( 0f , density[brush] ) : 1f;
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
        room?.Tidy();
        if ( Has( t , w.row ) ) {
            ushort[] m = most[from[w.row]];
            Growing how = r.Grows;
            int n = 1 << t.level , x0 = t.x << t.level , z0 = t.z << t.level;
            for ( int z = z0; z < Mathf.Min( squares , z0 + n ); z++ ) for ( int x = x0; x < Mathf.Min( squares , x0 + n ); x++ )
                if ( m[z * squares + x] > SOME ) PlantMath.Grow( r.plant , Amount( w.row ) , seeds[w.row] , paint[from[w.row] / 4] , texels , from[w.row] % 4 , ground , seaNow , x , z , share , grown , Thick( m[z * squares + x] ) , how , room , w.row );
        }
        if ( grown.Count == 0 ) return;
        if ( t.level > 0 ) grown.Sort( ByRank );

        int batches = ( grown.Count + BATCH - 1 ) / BATCH;
        p.count = grown.Count;
        p.place = new Matrix4x4[batches][];
        p.rank  = new float[batches][];
        Vector3 lo = t.bounds.min , hi = t.bounds.max;      // clumps can pull some over the edge of the square
        for ( int b = 0; b < batches; b++ ) {
            int many = Mathf.Min( BATCH , grown.Count - b * BATCH );
            p.place[b] = new Matrix4x4[many];
            p.rank[b]  = new float[many];
            for ( int i = 0; i < many; i++ ) {
                PlantOne o = grown[b * BATCH + i];
                o.size *= r.size;
                p.place[b][i] = PlantMath.Place( o );
                p.rank[b][i]  = o.rank;
                Vector3 at = p.place[b][i].GetColumn( 3 );
                lo = Vector3.Min( lo , at - Vector3.up ); hi = Vector3.Max( hi , at + Vector3.up );
            }
        }
        t.bounds.SetMinMax( lo , hi );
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
        if ( roots == null || seeds.Length != plants.Count || changes != PlantSO.Changes || Mathf.Abs( Sea() - seaNow ) > .1f ) Regrow();

        if ( bends > 0f ) PlantPush.Wanted();
        cam   = c;
        eye   = c.transform.position;
        reach = howFar * ( Application.isPlaying ? Mathf.Clamp( PerfController.detail , .25f , 2f ) : 1f );
        drawn = triangles = calls = 0;
        props ??= new MaterialPropertyBlock();
        GeometryUtility.CalculateFrustumPlanes( c , planes );

        foreach ( Tile t in roots ) Visit( t );
        for ( int r = 0; r < plants.Count; r++ ) { if ( close[r].n > 0 ) SendClose( r , false ); if ( close[plants.Count + r].n > 0 ) SendClose( r , true ); }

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
        PlantSO k = plants[row].plant;
        // round where the meshes change over there are both , and the shader dissolves one into the other
        float scale = k.meshScale , d2 = within * within , mid = k.middleMesh != null ? Middle( k ) : 1e7f , band = Band( mid ) * .5f , to2 = ( mid + band ) * ( mid + band ) , from2 = ( mid - band ) * ( mid - band );
        for ( int b = 0; b < p.place.Length; b++ ) for ( int i = 0; i < p.place[b].Length; i++ ) {
            Matrix4x4 m = p.place[b][i];
            float x = m.m03 - eye.x , y = m.m13 - eye.y , z = m.m23 - eye.z;
            float away = x * x + y * y + z * z;
            if ( away > d2 ) continue;
            if ( scale != 1f ) {
                m.m00 *= scale; m.m01 *= scale; m.m02 *= scale;
                m.m10 *= scale; m.m11 *= scale; m.m12 *= scale;
                m.m20 *= scale; m.m21 *= scale; m.m22 *= scale;
            }
            if ( away < to2 )   Put( row , false , m , p.rank[b][i] );
            if ( away > from2 ) Put( row , true , m , p.rank[b][i] );
        }
    }

    static float Band( float at ) => Mathf.Max( 3f , at * .25f );
    // never so far out that it's still dissolving when the imposter comes
    static float Middle( PlantSO k ) => Mathf.Clamp( k.middleAt , 2f , Mathf.Max( 2f , k.swapAt * .7f ) );

    void Put( int row , bool middle , in Matrix4x4 m , float rank )
    {
        Close q = close[middle ? plants.Count + row : row];
        q.place[q.n] = m;
        q.rank[q.n]  = rank;
        if ( ++q.n == BATCH ) SendClose( row , middle );
    }

    void SendClose( int row , bool middle )
    {
        Close   q = close[middle ? plants.Count + row : row];
        PlantSO k = plants[row].plant;
        Send( k , q.place , q.rank , q.n , new Bounds( eye , Vector3.one * ( k.imposterQuad != null ? k.swapAt * 2f + 60f : k.endsAt * 2f ) ) , middle ? k.middleMesh : k.mesh , k.meshMaterial , shadows , (int)( middle ? k.middleMesh : k.mesh ).GetIndexCount( 0 ) / 3 , middle ? 1 : k.middleMesh != null ? 2 : 0 );
        q.n = 0;
    }

    void Send( PlantSO k , Matrix4x4[] place , float[] rank , int n , Bounds where , Mesh mesh , Material material , bool shadow , int tris , int lod = 0 )     // lod: 1 the middle mesh , 2 the near one when there is a middle
    {
        if ( material == null ) return;
        bool far = k.imposterQuad != null && k.imposterMaterial != null;
        where.Expand( 24f );
        props.SetFloatArray( Rank , rank );
        props.SetVector( GrowId , new Vector4( k.growFrom , k.grow , k.biggest , k.thinOut ) );
        float mid = Middle( k );
        props.SetVector( Switch , lod == 2 ? new Vector4( mid , Band( mid ) , k.farCutoff , k.endsAt * reach ) : new Vector4( far ? k.swapAt : 1e7f , Mathf.Max( 6f , k.swapAt * .25f ) , k.farCutoff , k.endsAt * reach ) );
        props.SetVector( From , lod == 1 ? new Vector4( mid , Band( mid ) ) : Vector4.zero );
        props.SetVector( Eye , eye );
        props.SetFloat( Bend , k.canBeCollidedWith ? 0f : bends * k.bends );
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
            int brush = from[r];
            if ( !Is( r ) || most[brush] == null || k.feeds != what || ( !plants[r].feeds && !every ) || most[brush][z * squares + x] <= SOME ) continue;
            grown.Clear();
            float share = Mathf.Clamp( atMost * 2f / Mathf.Max( 1f , k.perHundred * Amount( r ) * ( PlantMath.TILE * PlantMath.TILE / 10000f ) ) , .02f , 1f );
            PlantMath.Grow( k , Amount( r ) , seeds[r] , paint[brush / 4] , texels , brush % 4 , ground , seaNow , x , z , share , grown , Thick( most[brush][z * squares + x] ) , plants[r].Grows , room , r );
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
