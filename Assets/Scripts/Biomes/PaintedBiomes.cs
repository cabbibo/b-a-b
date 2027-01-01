using System;
using System.Collections.Generic;
using CrystalBirds;
using LivingBirds;
using Plants;
using UnityEngine;

namespace Biomes
{
// The biomes painted on this island: Bird Island > Terrain Painter > Biome. As many as you like.
//
// Every brush is one channel of paint. The first eight are the two biome maps the island always had ( biomeMap1 and 2 , which the
// terrain's shader and the crystals still read ) , the ones after that are in maps of their own , four in each. A brush paints a whole
// biome , or one thing in it: how much more or less of that there is than the biome has there. So there's always one number for how much
// of a thing is somewhere: the biome's paint and its own together ( PaintOf ).
//
// Nothing here draws plants or flies birds. It hands the paint to the ones that do: PaintedPlants and PaintedBirds get rows for it
// ( marked "made" , so yours stay as they are ).      .Life: before and after what there is to do.  .Crystals  .Sounds  .Ground: its colors
[ExecuteAlways]
[DefaultExecutionOrder( -150 )]         // before the plants and the birds read their rows
public partial class PaintedBiomes : MonoBehaviour , ISerializationCallbackReceiver
{
    public const int OLD = 8;           // brushes in the island's own two maps
    public enum What { Whole , Plant , Bird , Crystals }

    [Serializable]
    public class Brush
    {
        public BiomeSO biome;                   // none: free , or one of the old eight without a preset
        public What    what;                    // Whole , or one thing in it:
        public UnityEngine.Object thing;        // the plant or the bird
        public float   type;                    // the crystals
        public bool Is( BiomeSO b , What w , UnityEngine.Object t , float ty ) => biome == b && what == w && ( w == What.Whole || ( w == What.Crystals ? Mathf.Approximately( type , ty ) : thing == t ) );
    }

    public List<Brush>     brushes = new List<Brush>();
    public List<Texture2D> maps    = new List<Texture2D>();
    [Tooltip( "Empty = the island in this scene." )] public IslandData island;
    public int seed = 3;

    public static readonly List<PaintedBiomes> All = new List<PaintedBiomes>();
    public static PaintedBiomes It => All.Count > 0 ? All[0] : null;
    public static PaintedBiomes In( UnityEngine.SceneManagement.Scene s ) { foreach ( PaintedBiomes b in All ) if ( b.gameObject.scene == s ) return b; return null; }

    int synced = -1;
    bool started;

    void ISerializationCallbackReceiver.OnBeforeSerialize() {}
    void ISerializationCallbackReceiver.OnAfterDeserialize() { while ( brushes.Count < OLD ) brushes.Add( new Brush() ); synced = -1; }

    private void OnEnable()
    {
        while ( brushes.Count < OLD ) brushes.Add( new Brush() );
        All.Add( this );
        started = false;
        Sync();
        // the plants were quicker: then they haven't seen our maps yet
        foreach ( PaintedPlants p in FindObjectsOfType<PaintedPlants>() ) if ( p.Began && p.gameObject.scene == gameObject.scene ) p.Begin();
        BeginLife();
    }

    private void OnDisable()
    {
        All.Remove( this );
        EndLife(); EndCrystals(); EndSounds(); EndGround();
    }

    private void Update()
    {
        if ( synced != BiomeSO.Changes ) Sync();
        Life();
        if ( Application.isPlaying ) { Crystals(); Sounds(); }
    }

    // ── The paint ────────────────────────────────────────────────────────────────────────────────
    public IslandData Island()
    {
        if ( island != null ) return island;
        foreach ( IslandData i in FindObjectsOfType<IslandData>() ) if ( i.gameObject.scene == gameObject.scene ) return island = i;
        return null;
    }

    public Texture2D Map( int brush , out int channel )
    {
        channel = brush % 4;
        IslandData i = Island();
        if ( brush < 0 ) return null;
        if ( brush < OLD ) return i == null ? null : brush < 4 ? i.biomeMap1 : i.biomeMap2;
        int m = ( brush - OLD ) / 4;
        return m < maps.Count ? maps[m] : null;
    }

    // How PaintedBirds calls a brush: the old eight as it always did
    public static PaintedOn On( int brush ) => (PaintedOn)( brush < OLD ? (int)PaintedOn.Biome1 + brush : 100 + brush );
    public static int BrushOf( PaintedOn on ) { int n = (int)on; return n >= 100 ? n - 100 : n >= 32 && n < 40 ? n - 32 : -1; }
    // and PaintedPlants: after its own eight mixes
    public static int PlantBrush( int brush ) => 8 + brush;

    // One of the maps that aren't the island's own two , for whoever only knows an island. k: 0 is the first of those
    public static Texture2D MapAfter( IslandData i , int k )
    {
        foreach ( PaintedBiomes b in All ) if ( b.Island() == i ) return k >= 0 && k < b.maps.Count ? b.maps[k] : null;
        return null;
    }
    public static int MapsAfter( IslandData i ) { foreach ( PaintedBiomes b in All ) if ( b.Island() == i ) return b.maps.Count; return 0; }

    public string NameOf( int brush )
    {
        Brush b = brush >= 0 && brush < brushes.Count ? brushes[brush] : null;
        if ( b == null || b.biome == null ) return "Biome " + ( brush + 1 );
        return b.what == What.Whole ? b.biome.name : b.biome.name + " , " + ( b.what == What.Crystals ? "crystals " + b.type : b.thing != null ? b.thing.name : "of nothing" );
    }

    public int Find( BiomeSO b , What w = What.Whole , UnityEngine.Object t = null , float type = 0f ) => b == null ? -1 : brushes.FindIndex( q => q.Is( b , w , t , type ) );

    // The brush for that , or the first free one after the old eight. ( Its map may still have to be made. )
    public int FindOrAdd( BiomeSO b , What w = What.Whole , UnityEngine.Object t = null , float type = 0f )
    {
        int i = Find( b , w , t , type );
        if ( i >= 0 ) return i;
        for ( i = OLD; i < brushes.Count; i++ ) if ( brushes[i].biome == null ) break;
        if ( i == brushes.Count ) brushes.Add( new Brush() );
        brushes[i] = new Brush { biome = b , what = w , thing = t , type = type };
        return i;
    }

    // For the birds , who only know an island and a number
    static PaintedBiomes Of( IslandData i ) { foreach ( PaintedBiomes b in All ) if ( b.Island() == i ) return b; return null; }
    public static float[]   PaintFor( IslandData i , int brush ) { PaintedBiomes b = Of( i ); return b == null ? null : b.PaintOf( brush , out _ ); }
    // the biome's own map , also for one thing in it
    public static Texture2D MapFor( IslandData i , int brush , out int channel ) { PaintedBiomes b = Of( i ); channel = 0; return b == null ? null : b.Map( b.WholeOf( brush ) , out channel ); }
    int WholeOf( int brush ) => brush >= 0 && brush < brushes.Count && brushes[brush].what != What.Whole ? Find( brushes[brush].biome ) : brush;

    // How much there is of a biome or of one thing in it , CrowdPaint.N a side , read again only when it was painted
    class Paint { public Texture2D map , whole; public uint stamp; public float[] at; public float full , most; }     // full: how many cells' worth of full paint
    readonly Dictionary<int , Paint> paints = new Dictionary<int , Paint>();
    public float[] PaintOf( int brush , out float full )
    {
        Texture2D map = Map( brush , out int channel ) , whole = null; int first = WholeOf( brush ) , ch = 0;
        full = 0f;
        if ( first != brush ) whole = Map( first , out ch );
        if ( map != null && !map.isReadable ) map = null;
        if ( whole != null && !whole.isReadable ) whole = null;
        if ( map == null && whole == null ) return null;
        uint stamp = ( map != null ? map.updateCount : 0 ) + ( whole != null ? whole.updateCount : 0 );
        if ( !paints.TryGetValue( brush , out Paint p ) || p.map != map || p.whole != whole || p.stamp != stamp ) {
            p = new Paint { map = map , whole = whole , stamp = stamp };
            if ( first == brush ) p.at = PaintedBirds.Read( map , channel );
            else {
                p.at = whole != null ? PaintedBirds.Read( whole , ch ) : new float[CrowdPaint.N * CrowdPaint.N];
                if ( map != null ) { float[] own = PaintedBirds.Read( map , channel , true ); for ( int k = 0; k < own.Length; k++ ) p.at[k] = Mathf.Max( 0f , p.at[k] + own[k] ); }
            }
            foreach ( float v in p.at ) { p.full += v; p.most = Mathf.Max( p.most , v ); }
            paints[brush] = p;
        }
        full = p.full;
        return p.at;
    }
    // how much there is of a thing: its own brush , or else the biome's
    int BrushFor( int whole , What w , UnityEngine.Object t , float type = 0f ) { int i = Find( brushes[whole].biome , w , t , type ); return i >= 0 ? i : whole; }
    public Vector3 Size() { IslandData i = Island(); return i != null && i.terrain != null && i.terrain.terrainData != null ? i.terrain.terrainData.size : Vector3.zero; }
    // square units of full paint
    public float Area( int brush ) { PaintOf( brush , out float full ); Vector3 s = Size(); return full * s.x * s.z / ( CrowdPaint.N * CrowdPaint.N ); }

    public float At( int brush , Vector3 p )
    {
        float[] a = PaintOf( brush , out _ ); IslandData i = Island();
        return a == null || i == null ? 0f : CrowdPaint.At( a , p.x , p.z , i.transform.position , Size() );
    }

    // ── The ones that do the work ────────────────────────────────────────────────────────────────
    public void PaintChanged() { paints.Clear(); synced = -1; BeginLife(); }

    // Gives the plants and the birds their rows. True when that changed something.
    public bool Sync()
    {
        synced = BiomeSO.Changes;
        bool any = false;
        foreach ( PaintedPlants p in FindObjectsOfType<PaintedPlants>( true ) ) if ( p.gameObject.scene == gameObject.scene ) { any |= Plants( p ); break; }
        foreach ( PaintedBirds p in FindObjectsOfType<PaintedBirds>( true ) )   if ( p.gameObject.scene == gameObject.scene ) { any |= Birds( p );  break; }
        Ground();
        return any;
    }

    bool Plants( PaintedPlants p )
    {
        var rows = new List<PaintedPlants.Row>();
        for ( int i = 0; i < brushes.Count; i++ ) {
            Brush b = brushes[i];
            if ( b.biome == null || b.what != What.Whole ) continue;
            foreach ( BiomeSO.Grows g in b.biome.plants ) {
                if ( g.plant == null ) continue;
                int   own    = BrushFor( i , What.Plant , g.plant );
                float amount = Mathf.Max( 0f , b.biome.plantDensity * b.biome.Part( g ) );
                if ( amount > 0f ) rows.Add( new PaintedPlants.Row { plant = g.plant , brush = PlantBrush( i ) , also = own != i ? PlantBrush( own ) : 0 , amount = amount , size = g.size , feeds = g.feeds , own = g.own , growing = g.growing , space = g.space , avoids = g.growsUnder ? 0f : b.biome.avoidLarger , made = true } );
            }
        }
        int k = 0; bool same = p.plants.FindAll( r => r.made ).Count == rows.Count;
        if ( same ) foreach ( PaintedPlants.Row r in p.plants ) if ( r.made ) { PaintedPlants.Row n = rows[k++]; same &= r.plant == n.plant && r.brush == n.brush && r.also == n.also && Mathf.Abs( r.amount - n.amount ) < 1e-4f && r.size == n.size && r.feeds == n.feeds && r.own == n.own && r.space == n.space && r.avoids == n.avoids && ( !r.own || r.growing.Equals( n.growing ) ); }
        if ( same ) return false;
        p.plants.RemoveAll( r => r.made );
        p.plants.AddRange( rows );
        p.Regrow();
        return true;
    }

    public const int MOST = 300 , MOSTLIVING = 100000;       // of one kind: of the crystal ones , that are always alive , and of the others

    // How many of these there are on this island , for as much as is painted. wants: without the limit
    public int Many( int whole , BiomeSO.Lives l , out float wants )
    {
        BiomeSO b = brushes[whole].biome;
        wants = l.bird == null ? 0f : b.birdsPer * b.Part( l ) * Area( BrushFor( whole , What.Bird , l.bird ) ) / 1e6f;
        return wants <= 0f ? 0 : Mathf.Max( 1 , Mathf.RoundToInt( Mathf.Min( wants , l.bird is CrystalBirdSO ? MOST : MOSTLIVING ) ) );
    }

    bool Birds( PaintedBirds p )
    {
        var old = new List<PaintedBirds.Row>(); var crystal = new List<PaintedBirds.Crystals>();
        for ( int i = 0; i < brushes.Count; i++ ) {
            Brush b = brushes[i];
            if ( b.biome == null || b.what != What.Whole ) continue;
            foreach ( BiomeSO.Lives l in b.biome.birds ) {
                if ( l.bird == null ) continue;
                int   own  = BrushFor( i , What.Bird , l.bird );
                int   many = Many( i , l , out _ );
                if ( many == 0 ) continue;
                if ( l.bird is CrystalBirdSO c ) crystal.Add( new PaintedBirds.Crystals { bird = c , paintedOn = On( own ) , howMany = many , size = l.size , sizeNoise = l.sizeNoise , made = true } );
                else if ( l.bird is LivingBirdSO v ) old.Add( new PaintedBirds.Row { bird = v , paintedOn = On( own ) , howMany = many , size = l.size , sizeNoise = l.sizeNoise , made = true } );
            }
        }
        List<PaintedBirds.Row> had = p.birds.FindAll( r => r.made ); List<PaintedBirds.Crystals> hadC = p.crystals.FindAll( r => r.made );
        bool same = had.Count == old.Count && hadC.Count == crystal.Count;
        for ( int i = 0; same && i < had.Count; i++ )  same = had[i].bird == old[i].bird && had[i].paintedOn == old[i].paintedOn && had[i].howMany == old[i].howMany && had[i].size == old[i].size && had[i].sizeNoise == old[i].sizeNoise;
        for ( int i = 0; same && i < hadC.Count; i++ ) same = hadC[i].bird == crystal[i].bird && hadC[i].paintedOn == crystal[i].paintedOn && hadC[i].howMany == crystal[i].howMany && hadC[i].size == crystal[i].size && hadC[i].sizeNoise == crystal[i].sizeNoise;
        if ( same ) return false;
        p.birds.RemoveAll( r => r.made );    p.birds.AddRange( old );
        p.crystals.RemoveAll( r => r.made ); p.crystals.AddRange( crystal );
        p.Changed();
        return true;
    }

    // Can the birds painted with this be here yet ?
    public static bool Allows( PaintedOn paint , UnityEngine.SceneManagement.Scene of )
    {
        if ( !Application.isPlaying && !ShowBefore ) return true;       // while you edit it's alive , unless you ask for how it is before
        int i = BrushOf( paint );
        PaintedBiomes p = i < 0 ? null : In( of ) ?? It;
        if ( p == null || i >= p.brushes.Count || p.brushes[i].biome == null ) return true;
        BiomeSO b = p.brushes[i].biome;
        return !b.birdsWait || b.before == BeforeLook.AsItIs || p.Alive( b ) > .5f;
    }
}
}
