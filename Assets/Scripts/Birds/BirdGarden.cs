using System;
using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Reads what a piece of ground offers by itself: meadows, shallows, cliffs, warm air over the steep hills.
// With "plants" on it also plants groves and flowers, for "new birds test" and the phone version, so both
// have the same trees. On a real island leave that off: Birdscape reads the trees you painted.

public class GardenTree
{
    public Vector3 pos;
    public float   height;
    public float   spread;
    public bool    bare;                    // a dead one: good for vultures
    public List<Vector3> perches = new List<Vector3>();
    public List<BirdPlace> climbs = new List<BirdPlace>();   // places on the trunk
}

public class GardenFlower
{
    public Vector3 pos;                     // the blossom, not the root
    public float   stem;
    public int     patch;
}

public class BirdGarden
{
    public List<GardenTree>   trees   = new List<GardenTree>();
    public List<GardenFlower> flowers = new List<GardenFlower>();
    public Vector3 heart;                   // the busiest spot

    BirdLand land;
    Dice     dice;
    float x0; float z0; float x1; float z1;

    static float Lerp( float a , float b , float t ) => a + ( b - a ) * t;

    float Slope( float x , float z )
    {
        float dx = land.Ground( x + 2f , z ) - land.Ground( x - 2f , z );
        float dz = land.Ground( x , z + 2f ) - land.Ground( x , z - 2f );
        return Mathf.Sqrt( dx * dx + dz * dz ) / 4f;
    }

    // A spot whose height above the water and slope are in range. Tries, then settles for the best.
    Vector3 Look( float low , float high , float flat , float steep , float cx , float cz , float r )
    {
        Vector3 best = new Vector3( cx , 0f , cz );
        float   bad  = 1e9f;
        for ( int i = 0; i < 160; i++ ) {
            float x;
            float z;
            if ( r > 0f ) {
                float a = dice.Next() * 6.28f;
                float d = Mathf.Sqrt( dice.Next() ) * r;
                x = Mathf.Clamp( cx + Mathf.Sin( a ) * d , x0 , x1 );
                z = Mathf.Clamp( cz + Mathf.Cos( a ) * d , z0 , z1 );
            } else {
                x = dice.Range( x0 , x1 );
                z = dice.Range( z0 , z1 );
            }
            float g = land.Ground( x , z ) - land.water;
            float s = Slope( x , z );
            float w = Mathf.Max( 0f , low - g ) + Mathf.Max( 0f , g - high ) + 20f * ( Mathf.Max( 0f , flat - s ) + Mathf.Max( 0f , s - steep ) );
            if ( w < bad ) { bad = w; best = new Vector3( x , land.Ground( x , z ) , z ); }
            if ( bad <= 0f ) break;
        }
        return best;
    }

    BirdPlace Put( Offer o , Vector3 at , float radius , int room , float refill )
    {
        BirdPlace p = new BirdPlace();
        p.offer  = o;
        p.pos    = at;
        p.radius = radius;
        p.room   = room;
        p.refill = refill;
        land.Add( p );
        return p;
    }

    void Tree( Vector3 at , float h , bool bare )
    {
        foreach ( GardenTree o in trees ) {
            float ox = o.pos.x - at.x;
            float oz = o.pos.z - at.z;
            if ( ox * ox + oz * oz < 20f ) return;
        }
        GardenTree t = new GardenTree();
        t.pos    = at;
        t.height = h;
        t.spread = h * dice.Range( .34f , .46f );
        t.bare   = bare;
        int   n    = bare ? 9 : 8;
        float turn = dice.Next() * 6.28f;
        for ( int i = 0; i < n; i++ ) {
            // round the outside of the crown, and one or two at the very top
            float up = i == 0 ? 1.02f : Lerp( .5f , .96f , ( i + .5f ) / n );
            float r  = i == 0 ? 0f : t.spread * Mathf.Sqrt( Mathf.Max( .05f , 1f - ( up - .62f ) * ( up - .62f ) * 6.2f ) ) * 1.02f;
            float a  = turn + i * 2.4f;
            Vector3 p = new Vector3( at.x + Mathf.Sin( a ) * r , at.y + h * up , at.z + Mathf.Cos( a ) * r );
            t.perches.Add( p );
            Put( Offer.Branch , p , 0f , 1 , 1f );
        }
        // and the trunk, for whoever climbs
        for ( int i = 0; i < 3; i++ ) {
            float   a = turn + 1f + i * 2.1f;
            Vector3 d = new Vector3( Mathf.Sin( a ) , 0f , Mathf.Cos( a ) );
            BirdPlace p = Put( Offer.Trunk , at + d * ( h * .036f + .1f ) + new Vector3( 0f , h * ( .11f + .045f * i ) , 0f ) , 0f , 1 , 20f );
            p.face = -d;
            t.climbs.Add( p );
        }
        trees.Add( t );
    }

    public void Plant( BirdLand l , float minX , float minZ , float maxX , float maxZ , uint seed , float much , bool plants )
    {
        land = l;
        dice = new Dice( seed );
        x0 = minX; z0 = minZ; x1 = maxX; z1 = maxZ;
        heart = Look( 5f , 20f , 0f , .35f , ( minX + maxX ) * .5f , ( minZ + maxZ ) * .5f , ( maxX - minX ) * .3f );

        int groves = plants ? (int)Mathf.Floor( 9f * much ) : 0;
        for ( int i = 0; i < groves; i++ ) {
            Vector3 c = i < groves / 3f ? Look( 2.5f , 45f , 0f , .8f , heart.x , heart.z , 90f ) : Look( 2.5f , 45f , 0f , .8f , 0f , 0f , 0f );
            int n = (int)Mathf.Floor( dice.Range( 6f , 13f ) );
            for ( int k = 0; k < n; k++ ) Tree( Look( 2.2f , 60f , 0f , .9f , c.x , c.z , 26f ) , dice.Range( 7f , 15f ) , false );
        }
        for ( int i = 0; plants && i < 5f * much; i++ ) Tree( Look( 6f , 90f , 0f , 1.2f , 0f , 0f , 0f ) , dice.Range( 8f , 13f ) , true );

        int meadows = (int)Mathf.Floor( 10f * much );
        for ( int i = 0; i < meadows; i++ ) {
            Vector3 c = i < meadows / 2f ? Look( 2f , 34f , 0f , .4f , heart.x , heart.z , 80f ) : Look( 2f , 34f , 0f , .4f , 0f , 0f , 0f );
            int n = (int)Mathf.Floor( dice.Range( 12f , 24f ) );
            for ( int k = 0; plants && k < n; k++ ) {
                float a = k * 2.4f;
                float r = 1.6f * Mathf.Sqrt( k + .4f ) * dice.Range( .8f , 1.25f );
                Vector3 p = new Vector3( c.x + Mathf.Sin( a ) * r , 0f , c.z + Mathf.Cos( a ) * r );
                float   g = land.Ground( p.x , p.z );
                if ( g < land.water + .6f ) continue;
                GardenFlower f = new GardenFlower();
                f.stem  = dice.Range( .8f , 1.7f );
                f.pos   = new Vector3( p.x , g + f.stem , p.z );
                f.patch = i;
                flowers.Add( f );
                Put( Offer.Flower , f.pos , 0f , 1 , 11f );
            }
            Put( Offer.Ground , new Vector3( c.x , land.Ground( c.x , c.z ) , c.z ) , 12f , 60 , 40f );
            if ( i % 2 == 0 ) Put( Offer.Insects , new Vector3( c.x , land.Surface( c.x , c.z ) + 5f , c.z ) , 15f , 24 , 30f );
        }
        for ( int i = 0; i < 8f * much; i++ ) Put( Offer.Ground , Look( 1.2f , 40f , 0f , .35f , 0f , 0f , 0f ) , 13f , 60 , 40f );
        for ( int i = 0; i < 12f * much; i++ ) {
            Vector3 s = Look( -.75f , -.12f , 0f , .5f , i < 4 ? heart.x : 0f , i < 4 ? heart.z : 0f , i < 4 ? 160f : 0f );
            Put( Offer.Shallows , s , 7f , 9 , 30f );
            if ( i % 2 == 0 ) Put( Offer.Insects , new Vector3( s.x , land.water + 3.5f , s.z ) , 15f , 24 , 30f );
        }
        for ( int i = 0; i < 5f * much; i++ ) Put( Offer.Water , Look( -99f , -1f , 0f , .4f , 0f , 0f , 0f ) , 14f , 40 , 30f );
        for ( int i = 0; i < 6f * much; i++ ) Put( Offer.RisingAir , Look( 14f , 200f , .3f , 3f , 0f , 0f , 0f ) , 18f , 14 , 1f );
        for ( int i = 0; i < 24f * much; i++ ) {
            Vector3 c = Look( 26f , 200f , .45f , 3f , 0f , 0f , 0f );
            c.y += .3f;
            Put( Offer.Cliff , c , 0f , 1 , 1f );
        }
        for ( int i = 0; i < 2; i++ ) Put( Offer.Carrion , Look( 4f , 40f , 0f , .3f , 0f , 0f , 0f ) , 3f , 7 , 90f );
    }

    // Drop some birds of one kind in, near the middle of things. The land must already be planted.
    public static void Release( BirdLand land , BirdKind kind , int count , Vector3 around , float spread , Dice dice )
    {
        bool together = kind.company == Company.Murmuration || kind.company == Company.Line || kind.company == Company.Crowd || kind.company == Company.Pair;
        BirdFlock flock = null;
        Vector3   at    = around;
        for ( int i = 0; i < count; i++ ) {
            bool first = kind.company == Company.Pair ? i % 2 == 0 : i == 0;
            if ( first || !together ) {
                for ( int t = 0; t < 30; t++ ) {
                    float a = dice.Next() * 6.28f;
                    float r = Mathf.Sqrt( dice.Next() ) * spread;
                    at = new Vector3( around.x + Mathf.Sin( a ) * r , 0f , around.z + Mathf.Cos( a ) * r );
                    at.y = land.Surface( at.x , at.z );
                    if ( land.Ground( at.x , at.z ) > land.water + 1.5f ) break;
                }
                // sea birds live over the sea
                bool sea = ( (int)kind.restsOn & (int)RestOn.Water ) != 0 || ( (int)kind.eats & (int)( Food.DiveForFish | Food.DabbleWater ) ) != 0;
                if ( sea ) {
                    float close = 1e9f;
                    foreach ( BirdPlace w in land.places ) {
                        if ( w.offer != Offer.Water ) continue;
                        float d = ( w.pos - around ).magnitude * ( .5f + dice.Next() );
                        if ( d < close ) { close = d; at = new Vector3( w.pos.x , land.Surface( w.pos.x , w.pos.z ) , w.pos.z ); }
                    }
                }
                // birds that can't fly live at the top of a slope , with something to jump off
                if ( kind.flight == FlightStyle.Hop ) {
                    float most = 0f;
                    for ( int t = 0; t < 60; t++ ) {
                        float   a = dice.Next() * 6.28f;
                        float   r = Mathf.Sqrt( dice.Next() ) * spread;
                        float   x = around.x + Mathf.Sin( a ) * r;
                        float   z = around.z + Mathf.Cos( a ) * r;
                        float   y = land.Ground( x , z );
                        if ( y < land.water + 3f ) continue;
                        float   flat = Mathf.Abs( y - land.Ground( x + 2f , z ) ) + Mathf.Abs( y - land.Ground( x , z + 2f ) );
                        float   low  = y;
                        for ( int q = 0; q < 8; q++ ) {
                            float below = land.Ground( x + Mathf.Sin( q * .785f ) * 18f , z + Mathf.Cos( q * .785f ) * 18f );
                            if ( below > land.water && below < low ) low = below;
                        }
                        float good = Mathf.Min( y - low , 14f ) - flat * 3f;
                        if ( good > most ) { most = good; at = new Vector3( x , y , z ); }
                    }
                }
            }
            if ( first && together ) { flock = new BirdFlock( kind , at , dice.Next() ); land.flocks.Add( flock ); }
            bool    hop = kind.flight == FlightStyle.Hop;
            float   g   = 1f + Mathf.Sqrt( count ) * kind.wingspan * .8f;
            Vector3 p   = new Vector3( at.x + dice.Range( -g , g ) , 0f , at.z + dice.Range( -g , g ) );
            p.y = land.Surface( p.x , p.z ) + ( hop ? 0f : dice.Range( 5f , 12f ) );
            BirdMind b = new BirdMind( kind , land , p , (uint)( land.birds.Count + 1 ) );
            b.flock = flock;
            b.home  = at;
            if ( hop ) { b.act = Act.Hop; b.vel = new Vector3( 0f , 0f , 0f ); }
            land.birds.Add( b );
            if ( flock != null ) flock.birds.Add( b );
        }
    }
}
}
