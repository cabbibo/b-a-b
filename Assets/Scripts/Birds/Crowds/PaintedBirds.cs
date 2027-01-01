using System;
using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Birds live where you've painted. Pick a bird , say how many the whole island has , and paint where they are:
// Bird Island > Terrain > Terrain Painter > Birds. Darker paint = more of them. Your old Food and Biome paint works too.
//
// Close to you they're real: they see you , run , and can be eaten. Further off each flock moves as one thing and the
// graphics card puts the birds round it , so an island can have hundreds of thousands.
//
// Menu: Bird Island > Birds > Paint birds on this island
public class PaintedBirds : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public LivingBirdSO bird;
        [Tooltip( "Which paint it lives in." )]
        public PaintedOn paintedOn = PaintedOn.Birds1;
        [Tooltip( "On the whole island. Painting more ground spreads them out , it doesn't add more." )]
        public int howMany = 1000;
        [Tooltip( "Birds in a flock. 0 = what this kind likes." )]
        public int together = 0;
        [Tooltip( "1 = as big as its asset says." )] [Min( 0f )]
        public float size = 1f;
        public float Size => size > 0f ? size : 1f;
        [Tooltip( "Each flock its own size. 0 = all alike. 1 = from half as big to twice , 2 = from a quarter to four times." )] [Min( 0f )]
        public float sizeNoise = 0f;
        [Tooltip( "They get out of your way when you fly up to them." )]
        public bool runsFromYou = true;
        [Tooltip( "Close to you they live like the birds in \"new birds test\": hungry , tired , curious , landing in trees. Needs a Birdscape in the scene ( its own list of birds can be empty )." )]
        public bool wantsThings = true;
        [HideInInspector] public bool made;     // by a biome ( PaintedBiomes ) , which keeps it up to date
    }

    [Tooltip( "New: crystal birds. Each of these flies as the crystal bird that behaves most like it ( or the one under Crystal on its asset ). Older: the painted ones. With a Birdscape in the scene , that one says." )]
    public Birdscape.Who who = Birdscape.Who.TheNewCrystalBirds;

    public List<Row> birds = new List<Row>();

    // Crystal birds live in the paint too. Every one of them is alive all the time it's near you , so it's tens or a few hundred
    // of them on an island , where the ones above can be thousands.
    [Serializable]
    public class Crystals
    {
        public CrystalBirds.CrystalBirdSO bird;
        [Tooltip( "Which paint it lives in. It makes its homes in there , and wanders , makes rounds or migrates inside it , the way its asset says." )]
        public PaintedOn paintedOn = PaintedOn.Birds1;
        [Tooltip( "On the whole island." )]
        public int howMany = 40;
        [Tooltip( "Birds in a flock. 0 = what this kind likes." )]
        public int together = 0;
        [Tooltip( "1 = as big as crystal birds are here." )] [Min( 0f )]
        public float size = 1f;
        public float Size => size > 0f ? size : 1f;
        [Tooltip( "Each flock its own size. 0 = all alike. 1 = from half as big to twice , 2 = from a quarter to four times." )] [Min( 0f )]
        public float sizeNoise = 0f;
        [Range( 0f , 1f )] [Tooltip( "1: they never leave their paint. In between: it's home , they go out and come back , the lower the further and the longer. 0: they begin here and go wherever they like." )]
        public float staysInPaint = .75f;
        [Tooltip( "How they get about. AsItsKind: the way its asset says. Migrates: from one end of the island to the other and back. FollowsYou: they come along for a while , until they've had enough." )]
        public GetsAbout getsAbout = GetsAbout.AsItsKind;
        [Tooltip( "For FollowsTheCurve: the curve." )]
        public UnityEngine.Splines.SplineContainer curve;
        [Tooltip( "Other paint they go and visit , and land in: a biome , or somebody else's area. The lower Stays In Paint , the more often." )]
        public List<PaintedOn> visits = new List<PaintedOn>();
        [HideInInspector] public bool made;     // by a biome ( PaintedBiomes ) , which keeps it up to date
    }
    public enum GetsAbout { AsItsKind , StaysPut , Wanders , MakesRounds , Migrates , FollowsYou , FollowsTheCurve }

    public List<Crystals> crystals = new List<Crystals>();

    [Header( "One limit for the island" )]
    [Tooltip( "Birds that can be near you and real at once. The nearest flocks get in first. This is what costs the CPU." )]
    [Range( 0 , 1500 )] public int mostNear = 400;
    [Tooltip( "Of those , how many can have wants and land in trees. These cost the most." )]
    [Range( 0 , 400 )] public int mostWithWants = 80;
    [Tooltip( "Far birds drawn at once. This is what costs the graphics card." )]
    public int mostDrawn = 60000;
    [Tooltip( "Nobody is drawn further away than this." )]
    public float farthest = 4000f;

    [Header( "When you eat one" )]
    [Tooltip( "Seconds until its flock has a new one. Only while you're not near , so you never see it appear." )]
    public float newBirdAfter = 90f;

    [Header( "Where" )]
    [Tooltip( "Empty = the island in this scene." )]
    public IslandData island;
    [Tooltip( "Empty = the island's terrain , or the one under this object." )]
    public Terrain terrain;
    public int seed = 5;

    [Header( "Seeing" )]
    [Tooltip( "Says how many birds there are , and how many are real right now." )]
    public bool showCount = false;

    public static PaintedBirds It { get; private set; }
    [NonSerialized] public int version;
    static int changes;

    private void OnEnable()   { It = this; version = ++changes; BirdCrowds.Wake(); }
    private void Start()      { if ( crystals.Count > 0 && Where( out Terrain t , out _ ) ) CrystalBirds.CrystalBirdGarden.For( this , t ); }      // somebody has to look after those
    private void OnDisable()  { if ( It == this ) It = null; }
    private void OnValidate() { version = ++changes; }
    public void Changed()     { version = ++changes; }      // when code has changed the list

    // The island the paint belongs to. The painter lays its map out from the island's own position.
    public bool Where( out Terrain t , out IslandData i )
    {
        i = island != null ? island : FindObjectOfType<IslandData>();
        t = terrain != null ? terrain : i != null && i.terrain != null ? i.terrain : Terrain.activeTerrain;
        return t != null;
    }

    public static Texture2D Map( IslandData i , PaintedOn on , out int channel )
    {
        int n = (int)on;
        channel = n % 4;
        if ( i == null ) return null;
        if ( n < 4 )  return i.birdMap1;
        if ( n < 8 )  return i.birdMap2;
        if ( n < 12 ) return i.birdAreas1;
        if ( n < 16 ) return i.birdAreas2;
        if ( n < 32 ) return i.foodMap;
        if ( n < 36 ) return i.biomeMap1;
        if ( n < 40 ) return i.biomeMap2;
        if ( n >= 100 ) return Biomes.PaintedBiomes.MapFor( i , n - 100 , out channel );      // the biomes after the first eight
        return null;
    }

    // What it's called in the painter , or the name you gave the area.
    public static string PaintName( PaintedOn on )
    {
        int n = (int)on;
        if ( n < 8 ) return "Birds " + ( n + 1 );
        if ( Biomes.PaintedBiomes.BrushOf( on ) >= 0 && Biomes.PaintedBiomes.It != null ) return Biomes.PaintedBiomes.It.NameOf( Biomes.PaintedBiomes.BrushOf( on ) );
        if ( !BirdArea.IsArea( on ) ) return on.ToString();
        BirdManager m = BirdManager.Here;
        BirdArea    a = m != null ? m.areas.Find( q => q.paint == on ) : null;
        return a != null ? a.name : "Area " + ( n - 7 );
    }

    // One channel of paint at CrowdPaint.N a side. A smaller copy of the texture is read when it has one.
    // asItIs: also under 0 and over 1
    public static float[] Paint( IslandData i , PaintedOn on ) => (int)on >= 100 ? Biomes.PaintedBiomes.PaintFor( i , (int)on - 100 ) : Read( Map( i , on , out int c ) , c );
    public static float[] Read( Texture2D map , int channel , bool asItIs = false )
    {
        const int N = CrowdPaint.N;
        var p = new float[N * N];
        if ( map == null ) { for ( int i = 0; i < p.Length; i++ ) p[i] = 1f; return p; }
        int mip = 0 , w = map.width;
        while ( w > N && mip < map.mipmapCount - 1 ) { w >>= 1; mip++; }
        if ( w == N && map.height >> mip == N ) {
            Color[] c = map.GetPixels( mip );
            for ( int i = 0; i < p.Length; i++ ) p[i] = asItIs ? c[i][channel] : Mathf.Clamp01( c[i][channel] );
        } else {
            for ( int j = 0; j < N; j++ ) for ( int i = 0; i < N; i++ ) { float v = map.GetPixelBilinear( ( i + .5f ) / N , ( j + .5f ) / N )[channel]; p[j * N + i] = asItIs ? v : Mathf.Clamp01( v ); }
        }
        return p;
    }

    public List<CrowdFlock> Flocks( Row r , uint number , CrowdLand land , float water , Vector3 origin , Vector3 size )
    {
        if ( r.bird == null || r.howMany <= 0 ) return new List<CrowdFlock>();
        int channel = 0;
        Texture2D map = r.paintedOn == PaintedOn.Everywhere ? null : Map( island != null ? island : FindObjectOfType<IslandData>() , r.paintedOn , out channel );
        if ( map == null && r.paintedOn != PaintedOn.Everywhere ) return new List<CrowdFlock>();       // nothing painted yet
        if ( map != null && !map.isReadable ) { Debug.LogWarning( "[PaintedBirds] " + map.name + " needs Read/Write ticked in its import settings." , this ); return new List<CrowdFlock>(); }
        BirdKind kind = r.bird.kind.Sized( r.Size );
        List<CrowdFlock> list = CrowdPaint.Flocks( map == null ? Read( null , 0 ) : Paint( island != null ? island : FindObjectOfType<IslandData>() , r.paintedOn ) , kind , CrowdWays.Of( kind , r.bird.body , r.together ) , r.howMany ,
                                                   (uint)Mathf.Max( 1 , seed ) * 131u + number * 17u , land , water , origin , size , PaintedFood.For( r.bird.kind , island != null ? island : FindObjectOfType<IslandData>() ) );
        foreach ( CrowdFlock f in list ) {
            f.runs = r.runsFromYou; f.owner = r;
            if ( r.sizeNoise <= 0f ) continue;
            f.mind = r.bird.kind.Sized( r.Size * Plants.PlantMath.Vary( r.sizeNoise , f.Seed01( 5 ) ) );
            f.ways = CrowdWays.Of( f.mind , r.bird.body , r.together );
            f.Roughly();
        }
        return list;
    }
}
}
