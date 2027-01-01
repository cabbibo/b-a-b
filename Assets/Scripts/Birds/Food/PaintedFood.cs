using System.Collections.Generic;
using Plants;
using UnityEngine;

namespace LivingBirds
{
// The four brushes of the Terrain Painter's Bird Food tab.
public enum BirdFood { Seeds , Nectar , Bugs , Fish }

// Turns painted food into places birds know how to eat at ( BirdPlace ). The Birdscape has one and keeps it going.
//
// Seeds   ground to peck at. Owls find their mice there too
// Nectar  every flower painted there is one to drink from , and where there are none , a spot just above the ground
// Bugs    a cloud of insects over it
// Fish    under water only: wading depth for herons , deeper for whoever dives or dabbles
//
// Painted flowers and grass can feed birds without any of this ( "Feeds" on the mix ).
// Darker paint = more birds fit and it lasts longer. They eat it out , it grows back.
//
// Any other kind of bird can use it: PaintedFood.Nearest( ... ) , then place.food -= whatever it ate.
public class PaintedFood
{
    const float CELL  = PlantMath.TILE;     // the same squares as the plants
    const float NEAR  = 230f;               // food is there for birds this far round you
    const float LEAVE = 300f;

    class Cell
    {
        public readonly List<BirdPlace> places = new List<BirdPlace>();
        public bool stays;                  // where the Birdscape's own birds live
    }

    struct Eaten { public float at; public float[] food; }

    readonly BirdLand  land;
    readonly float     back;
    byte[]   paint;
    int      texels;
    Vector3  origin , size;
    int      nx , nz;
    readonly Dictionary<int , Cell>  awake  = new Dictionary<int , Cell>();
    readonly Dictionary<int , Eaten> eaten  = new Dictionary<int , Eaten>();    // what was left when you flew off
    readonly List<int>               doomed = new List<int>();
    readonly List<Vector3>           found  = new List<Vector3>();
    readonly bool[] painted = new bool[4];
    float look;

    public static PaintedFood It { get; private set; }
    public int Cells => awake.Count;

    // "back" = 1: grows back as fast as ever. 2 = takes twice as long.
    public PaintedFood( BirdLand land , IslandData island , float back )
    {
        this.land = land;
        this.back = Mathf.Max( .05f , back );
        It = this;
        if ( island == null || island.terrain == null ) return;
        origin = island.transform.position;
        size   = island.terrain.terrainData.size;
        nx     = Mathf.CeilToInt( size.x / CELL );
        nz     = Mathf.CeilToInt( size.z / CELL );
        Read( island.birdFoodMap );
    }

    void Read( Texture2D map )
    {
        if ( map == null ) return;
        if ( !map.isReadable ) { Debug.LogWarning( "[Birds] " + map.name + " needs Read/Write ticked in its import settings." , map ); return; }
        texels = map.width;
        Color32[] c = map.GetPixels32( 0 );
        paint = new byte[c.Length * 4];
        for ( int i = 0; i < c.Length; i++ ) {
            paint[i * 4] = c[i].r; paint[i * 4 + 1] = c[i].g; paint[i * 4 + 2] = c[i].b; paint[i * 4 + 3] = c[i].a;
            if ( c[i].r > 5 ) painted[0] = true;
            if ( c[i].g > 5 ) painted[1] = true;
            if ( c[i].b > 5 ) painted[2] = true;
            if ( c[i].a > 5 ) painted[3] = true;
        }
    }

    static bool Grows( BirdFood f )
    {
        PaintedPlants p = PaintedPlants.It;
        return p != null && ( f == BirdFood.Nectar && p.Feeds( PlantFood.Nectar ) || f == BirdFood.Seeds && p.Feeds( PlantFood.Seeds ) || f == BirdFood.Bugs && p.Feeds( PlantFood.Bugs ) );
    }

    // Has any of this been painted , or does anything grow here that has it ?
    public bool Any( BirdFood f ) => painted[(int)f] || Grows( f );
    public bool Any() => Any( BirdFood.Seeds ) || Any( BirdFood.Nectar ) || Any( BirdFood.Bugs ) || Any( BirdFood.Fish );

    // Birdscape puts meadows , bugs and fishing places on the land by itself , anywhere that looks right. Once you've painted a
    // food , it's only where you painted it. Birds still sit and swim in the old places.
    public void InsteadOf( List<BirdPlace> places )
    {
        foreach ( BirdPlace p in places ) {
            if      ( p.offer == Offer.Ground )                               p.eats = !Any( BirdFood.Seeds );
            else if ( p.offer == Offer.Insects )                              p.eats = !Any( BirdFood.Bugs );
            else if ( p.offer == Offer.Shallows || p.offer == Offer.Water )   p.eats = !Any( BirdFood.Fish );
        }
    }

    // The part of the island that's always lived in.
    public void Always( float x0 , float z0 , float x1 , float z1 )
    {
        if ( !Any() && !Sits() ) return;
        for ( int z = CellZ( z0 ); z <= CellZ( z1 ); z++ ) for ( int x = CellX( x0 ); x <= CellX( x1 ); x++ ) { Wake( x , z ); if ( awake.TryGetValue( z * nx + x , out Cell c ) ) c.stays = true; }
    }

    int CellX( float x ) => Mathf.Clamp( Mathf.FloorToInt( ( x - origin.x ) / CELL ) , 0 , nx - 1 );
    int CellZ( float z ) => Mathf.Clamp( Mathf.FloorToInt( ( z - origin.z ) / CELL ) , 0 , nz - 1 );

    float Away( int key , Vector3 p )
    {
        float dx = Mathf.Abs( origin.x + ( key % nx + .5f ) * CELL - p.x ) , dz = Mathf.Abs( origin.z + ( key / nx + .5f ) * CELL - p.z );
        return Mathf.Max( dx , dz );
    }

    // Once a frame. Food wakes up ahead of you , a few squares at a time , and goes back to sleep behind you.
    public void Step( Vector3 around )
    {
        if ( nx == 0 || !Any() && !Sits() ) return;
        look -= 1f;
        if ( look > 0f ) return;
        look = 10f;     // every ten frames
        int left = 24;
        for ( int z = CellZ( around.z - NEAR ); z <= CellZ( around.z + NEAR ) && left > 0; z++ ) for ( int x = CellX( around.x - NEAR ); x <= CellX( around.x + NEAR ) && left > 0; x++ )
            if ( !awake.ContainsKey( z * nx + x ) ) { Wake( x , z ); left--; }

        doomed.Clear();
        foreach ( KeyValuePair<int , Cell> c in awake ) {
            if ( c.Value.stays || Away( c.Key , around ) < LEAVE ) continue;
            // not while somebody's eating there
            bool busy = false;
            foreach ( BirdPlace p in c.Value.places ) if ( p.here.Count > 0 ) busy = true;
            if ( !busy ) doomed.Add( c.Key );
        }
        foreach ( int k in doomed ) Sleep( k );
    }

    void Sleep( int key )
    {
        Cell c = awake[key];
        bool less = false;
        foreach ( BirdPlace p in c.places ) if ( p.food < .99f ) less = true;
        if ( less ) {
            var f = new float[c.places.Count];
            for ( int i = 0; i < f.Length; i++ ) f[i] = c.places[i].food;
            eaten[key] = new Eaten { at = land.time , food = f };
        }
        foreach ( BirdPlace p in c.places ) land.Remove( p );
        awake.Remove( key );
    }

    void Wake( int x , int z )
    {
        int key = z * nx + x;
        if ( awake.ContainsKey( key ) ) return;
        var c = new Cell();
        awake[key] = c;
        for ( int f = 0; f < 4; f++ ) Fill( c , x , z , (BirdFood)f );
        Sit( c , x , z );
        if ( eaten.TryGetValue( key , out Eaten e ) ) {
            for ( int i = 0; i < c.places.Count && i < e.food.Length; i++ ) c.places[i].food = Mathf.Min( 1f , e.food[i] + ( land.time - e.at ) / c.places[i].refill );
            eaten.Remove( key );
        }
    }

    // The painted plants that birds can sit on or hold on to ( ticked on the plant ). A few in each square
    static bool Sits() { PaintedPlants p = PaintedPlants.It; return p != null && ( p.Offers( HoldKind.Sit ) || p.Offers( HoldKind.Trunk ) ); }
    void Sit( Cell c , int x , int z )
    {
        if ( !Sits() ) return;
        List<PlantHold> on = PaintedPlants.It.Holds( x , z , HoldKind.Sit ) , up = PaintedPlants.It.Holds( x , z , HoldKind.Trunk );
        for ( int i = 0; i < on.Count && i < 8; i++ ) Put( c , new BirdPlace { offer = Offer.Branch , pos = on[i].at } );
        for ( int i = 0; i < up.Count && i < 4; i++ ) {
            float   a = i * 2.1f + x + z;
            Vector3 o = new Vector3( Mathf.Sin( a ) , 0f , Mathf.Cos( a ) );
            Put( c , new BirdPlace { offer = Offer.Trunk , pos = up[i].at + o * up[i].thick , face = -o , refill = 20f } );
        }
    }
    void Put( Cell c , BirdPlace p ) { land.Add( p ); c.places.Add( p ); }

    float At( float x , float z , BirdFood f ) => PlantMath.Paint( paint , texels , (int)f , ( x - origin.x ) / size.x , ( z - origin.z ) / size.z );

    BirdPlace Put( Cell c , Offer o , Vector3 at , float radius , float room , float refill )
    {
        var p = new BirdPlace { painted = true , offer = o , pos = at , radius = radius , room = Mathf.Max( 1 , Mathf.RoundToInt( room ) ) , refill = refill * back };
        land.Add( p );
        c.places.Add( p );
        return p;
    }

    void Fill( Cell c , int x , int z , BirdFood f )
    {
        float x0 = origin.x + x * CELL , z0 = origin.z + z * CELL;
        uint  s  = PlantMath.Mix( (uint)( z * nx + x ) * 31u + (uint)f * 7919u + 77u );

        // how much is painted in this square , and the best few spots
        float all = 0f , top = 0f , next = 0f;
        Vector3 a = Vector3.zero , b = Vector3.zero;
        if ( painted[(int)f] ) for ( int j = 0; j < 4; j++ ) for ( int i = 0; i < 4; i++ ) {
            float px = x0 + ( i + .15f + .7f * PlantMath.Luck( s + (uint)( j * 8 + i * 2 ) ) ) * CELL * .25f , pz = z0 + ( j + .15f + .7f * PlantMath.Luck( s + (uint)( j * 8 + i * 2 + 1 ) ) ) * CELL * .25f;
            float v  = At( px , pz , f );
            if ( v < .02f || !Good( px , pz , f ) ) continue;
            all += v / 16f;
            v *= .8f + .4f * PlantMath.Luck( s + 40u + (uint)( j * 4 + i ) );      // not always the middle
            Vector3 p = new Vector3( px , 0f , pz );
            if ( v > top ) { if ( ( p - a ).sqrMagnitude > 150f ) { next = top; b = a; } top = v; a = p; }
            else if ( v > next && ( p - a ).sqrMagnitude > 150f ) { next = v; b = p; }
        }

        if ( f == BirdFood.Nectar ) {
            // the painted flowers themselves
            found.Clear();
            if ( PaintedPlants.It != null ) PaintedPlants.It.In( x , z , PlantFood.Nectar , all > .1f , 14 , found );
            foreach ( Vector3 p in found ) Put( c , Offer.Flower , p , 0f , 1 , 11f );
            if ( found.Count == 0 && top > 0f ) { Flower( c , a ); if ( next > 0f ) Flower( c , b ); }
            return;
        }

        PlantFood grows = f == BirdFood.Seeds ? PlantFood.Seeds : f == BirdFood.Bugs ? PlantFood.Bugs : PlantFood.Nothing;
        if ( grows != PlantFood.Nothing && PaintedPlants.It != null ) {
            found.Clear();
            PaintedPlants.It.In( x , z , grows , false , 12 , found );
            if ( found.Count > 0 && found.Count / 14f > all ) {
                if ( top <= 0f ) { a = found[0]; top = .5f; }
                foreach ( Vector3 p in found ) if ( next <= 0f && ( p - a ).sqrMagnitude > 150f ) { b = p; next = .5f; }
                all = found.Count / 14f;
            }
        }
        if ( top <= 0f ) return;
        Spot( c , a , f , all );
        if ( next > 0f && f != BirdFood.Bugs ) Spot( c , b , f , all );
    }

    void Flower( Cell c , Vector3 at ) => Put( c , Offer.Flower , new Vector3( at.x , land.Ground( at.x , at.z ) + 1.2f , at.z ) , 0f , 1 , 11f );

    bool Good( float x , float z , BirdFood f )
    {
        float up = land.Ground( x , z ) - land.water;
        return f == BirdFood.Fish ? up < -.1f : up > .3f || f == BirdFood.Bugs;
    }

    void Spot( Cell c , Vector3 at , BirdFood f , float much )
    {
        float g = land.Ground( at.x , at.z );
        much = Mathf.Clamp01( much );
        if ( f == BirdFood.Seeds ) Put( c , Offer.Ground , new Vector3( at.x , g , at.z ) , Mathf.Lerp( 3f , 9f , much ) , 5f + 30f * much , 40f );
        else if ( f == BirdFood.Bugs ) Put( c , Offer.Insects , new Vector3( at.x , Mathf.Max( g , land.water ) + 4.5f , at.z ) , Mathf.Lerp( 7f , 15f , much ) , 5f + 20f * much , 30f );
        else if ( land.water - g < .8f ) Put( c , Offer.Shallows , new Vector3( at.x , g , at.z ) , Mathf.Lerp( 4f , 8f , much ) , 3f + 8f * much , 30f );
        else Put( c , Offer.Water , new Vector3( at.x , g , at.z ) , Mathf.Lerp( 7f , 15f , much ) , 8f + 32f * much , 30f );
    }

    // ── For everybody else ───────────────────────────────────────────────────────────────────────

    public static Offer OfferOf( BirdFood f ) => f == BirdFood.Seeds ? Offer.Ground : f == BirdFood.Nectar ? Offer.Flower : f == BirdFood.Bugs ? Offer.Insects : Offer.Water;

    // The nearest of this food with something left on it. For birds that aren't LivingBirds. Only round you: null further away.
    public static BirdPlace Nearest( BirdFood f , Vector3 from , float reach )
    {
        BirdPlace best = null;
        if ( It == null ) return null;
        float d2 = reach * reach;
        foreach ( Cell c in It.awake.Values ) foreach ( BirdPlace p in c.places ) {
            if ( p.food < .25f || p.here.Count >= p.room || ( p.offer != OfferOf( f ) && !( f == BirdFood.Fish && p.offer == Offer.Shallows ) ) ) continue;
            float d = ( p.pos - from ).sqrMagnitude;
            if ( d < d2 ) { d2 = d; best = p; }
        }
        return best;
    }

    // Where a kind would find something to eat , for the flocks that are too far away to have minds: they come down there.
    // CrowdPaint.N a side. Null = nothing painted that it eats.
    public static float[] For( BirdKind k , IslandData island )
    {
        if ( island == null || island.birdFoodMap == null || !island.birdFoodMap.isReadable ) return null;
        float[] sum = null;
        for ( int f = 0; f < 4; f++ ) {
            if ( ( k.eats & EatenBy( (BirdFood)f ) ) == 0 ) continue;
            float[] p = PaintedBirds.Read( island.birdFoodMap , f );
            bool any = false;
            foreach ( float v in p ) if ( v > .02f ) { any = true; break; }
            if ( !any ) continue;
            if ( sum == null ) sum = p; else for ( int i = 0; i < p.Length; i++ ) sum[i] = Mathf.Max( sum[i] , p[i] );
        }
        return sum;
    }

    // who eats what
    public static Food EatenBy( BirdFood f )
    {
        switch ( f ) {
            case BirdFood.Seeds:  return Food.PeckGround | Food.PounceOnMeadow;
            case BirdFood.Nectar: return Food.SipFlowers;
            case BirdFood.Bugs:   return Food.CatchInsects;
            default:              return Food.WadeShallows | Food.DiveForFish | Food.DabbleWater;
        }
    }
}
}
