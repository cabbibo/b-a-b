using System.Collections.Generic;
using CrystalBirds;
using LivingBirds;
using UnityEngine;
using PlantMath = Plants.PlantMath;

namespace Biomes
{
using CrystalShape = CrystalBirds.CrystalShape;     // ( there's another one )

// The crystals that lie about in a biome , in little groups that stand in the ground. Fly into one and it's yours. It grows back
// after a while , when you're not there. The same paint always has them in the same places.
public partial class PaintedBiomes
{
    const float TILE = 60f , FAR = 260f , TAKE = 3.5f , BACK = 180f;

    struct Spot { public Vector3 at; public float size , type; public int seed , gives; public long key; public BiomeSO biome; }
    class Square { public readonly List<Spot> spots = new List<Spot>(); public float used; }
    readonly Dictionary<long , Square> squaresOf = new Dictionary<long , Square>();
    readonly Dictionary<long , float>  taken     = new Dictionary<long , float>();
    CrystalBirdDraw stones;
    int crystalsAt = -1;

    static readonly Cutting[] CUTS = { Cutting.Long , Cutting.Point , Cutting.Diamond , Cutting.Slim };

    void EndCrystals() { stones?.Dispose(); stones = null; squaresOf.Clear(); }

    void Crystals()
    {
        if ( crystalsAt != BiomeSO.Changes ) { crystalsAt = BiomeSO.Changes; squaresOf.Clear(); }
        if ( !brushes.Exists( b => b.biome != null && b.biome.crystalsPer > 0f && b.biome.crystals.Count > 0 ) || !BirdManager.You( out Vector3 you ) ) return;
        IslandData land = Island(); Vector3 size = Size();
        if ( land == null || size.x <= 0f ) return;
        stones ??= new CrystalBirdDraw();
        if ( !stones.Ready() ) return;
        stones.Begin();
        Vector3 l = you - land.transform.position;
        int n = Mathf.CeilToInt( FAR / TILE ) , cx = Mathf.FloorToInt( l.x / TILE ) , cz = Mathf.FloorToInt( l.z / TILE );
        int drawnNow = 0;
        for ( int z = cz - n; z <= cz + n; z++ ) for ( int x = cx - n; x <= cx + n; x++ ) {
            if ( x < 0 || z < 0 || x * TILE >= size.x || z * TILE >= size.z ) continue;
            long key = (long)z << 20 | (uint)x;
            if ( !squaresOf.TryGetValue( key , out Square q ) ) squaresOf[key] = q = Lay( x , z , land , size );
            q.used = Time.time;
            foreach ( Spot s in q.spots ) {
                float d = ( s.at - you ).magnitude;
                if ( d > FAR ) continue;
                float grown = 1f;
                if ( taken.TryGetValue( s.key , out float when ) ) {
                    if ( Time.time - when < BACK || Time.time - when < BACK + 5f && d < 40f ) { if ( d < 40f && Time.time - when > BACK - 5f ) taken[s.key] = Time.time - BACK + 5f; continue; }
                    grown = Mathf.Clamp01( ( Time.time - when - BACK ) / 5f );
                }
                float alive = AliveAt( s.at );
                grown *= Mathf.Clamp01( ( FAR - d ) / 40f ) * alive;
                if ( grown < .02f || drawnNow++ > 1500 ) continue;
                Group( s , grown , d < 45f );
                if ( d < TAKE + s.size && alive > .5f ) Take( s );
            }
        }
        stones.Draw( gameObject.layer );
        if ( squaresOf.Count > 400 ) { var old = new List<long>(); foreach ( var q in squaresOf ) if ( Time.time - q.Value.used > 5f ) old.Add( q.Key ); foreach ( long k in old ) squaresOf.Remove( k ); }
    }

    // only where it's bare are there none before it's alive
    float AliveAt( Vector3 p )
    {
        if ( life == null || pixels == null || deeds.Count == 0 ) return 1f;
        Vector3 l = p - Island().transform.position , s = Size();
        int x = Mathf.Clamp( (int)( l.x / s.x * M ) , 0 , M - 1 ) , z = Mathf.Clamp( (int)( l.z / s.z * M ) , 0 , M - 1 );
        return 1f - pixels[z * M + x].b / 255f;
    }

    void Take( Spot s )
    {
        taken[s.key] = Time.time;
        Vector3 go = WrenUtils.God.instance != null && WrenUtils.God.wren != null ? WrenUtils.God.wren.physics.vel : Vector3.up * 4f;
        CrystalBurst.Plain( s.at + Vector3.up * s.size , s.size * 1.6f , CrystalBurst.Typed( s.type ) , go , s.gives , s.type , 10 );
    }

    Square Lay( int x , int z , IslandData land , Vector3 size )
    {
        var     q    = new Square();
        Vector3 from = land.transform.position;
        Terrain t    = land.terrain;
        float   sea  = Crest.OceanRenderer.Instance != null ? Crest.OceanRenderer.Instance.SeaLevel : -1e9f;
        for ( int i = 0; i < brushes.Count; i++ ) {
            Brush b = brushes[i];
            if ( b.biome == null || b.what != What.Whole || b.biome.crystals.Count == 0 || b.biome.crystalsPer <= 0f ) continue;
            int nth = 0 , of = 0;
            foreach ( BiomeSO.Gems g in b.biome.crystals ) {
            int     own   = BrushFor( i , What.Crystals , null , g.type );
            float[] paint = PaintOf( own , out float full );
            of++;
            if ( paint == null || full <= 0f ) continue;
            float most = Mathf.Max( 1f , paints[own].most );       // where there's more than all of it , more tries
            uint  luck = PlantLuck( x , z , i ) + (uint)of * 7919u;
            float want = b.biome.crystalsPer * b.biome.Part( g ) * most * TILE * TILE / 1e4f;
            int   many = Mathf.FloorToInt( want + CrowdMath.Luck( luck++ ) );
            for ( int t1 = 0; t1 < many; t1++ ) {
                int     k = nth++;
                Vector3 p = new Vector3( from.x + ( x + CrowdMath.Luck( luck++ ) ) * TILE , 0f , from.z + ( z + CrowdMath.Luck( luck++ ) ) * TILE );
                float   a = CrowdMath.Luck( luck++ ) * most , big = CrowdMath.Luck( luck++ );
                if ( a >= CrowdPaint.At( paint , p.x , p.z , from , size ) ) continue;
                p.y = t.transform.position.y + t.SampleHeight( p );
                if ( p.y < sea + .3f ) continue;
                q.spots.Add( new Spot { at = p , type = g.type , biome = b.biome , size = Mathf.Lerp( b.biome.crystalSize.x , b.biome.crystalSize.y , big ) * g.size * PlantMath.Vary( g.sizeNoise , CrowdMath.Luck( luck ^ 0x5bd1e995u ) ) , gives = Mathf.Max( 1 , b.biome.crystalGives ) , seed = (int)( luck & 0xffff ) , key = ( (long)i << 48 ) | ( (long)z << 30 ) | ( (long)x << 12 ) | (uint)k } );
            }
            }
        }
        return q;
    }

    uint PlantLuck( int x , int z , int i ) => (uint)( x * 73856093 ^ z * 19349663 ^ i * 83492791 ^ seed * 2654435 ) * 7u + 11u;

    void Group( Spot s , float grown , bool close ) => Group( stones , s.at , s.size * grown , s.type , s.seed , close );

    // One group. The creator's picture draws them with this too.
    public static void Group( CrystalBirdDraw into , Vector3 at , float size , float type , int seed , bool close )
    {
        Color c = CrystalBurst.Typed( type );
        uint  u = (uint)seed * 31u + 5u;
        int   n = 3 + (int)( CrowdMath.Luck( u++ ) * 3f );
        for ( int k = 0; k < n; k++ ) {
            float   turn = CrowdMath.Luck( u++ ) * 6.2831853f , tip = k == 0 ? .08f : .25f + .5f * CrowdMath.Luck( u++ ) , l = size * ( k == 0 ? 1f : .35f + .4f * CrowdMath.Luck( u++ ) );
            var     way  = new Vector3( Mathf.Cos( turn ) * tip , 1f , Mathf.Sin( turn ) * tip ).normalized;
            Color   q    = Color.Lerp( c , Color.white , .15f + .35f * CrowdMath.Luck( u++ ) );
            into.Stone( close , at - way * l * .15f , way , turn , new Vector3( l * .34f , l * .3f , l * 1.15f ) , CUTS[( seed + k ) % CUTS.Length] , close ? CrystalShape.NaturalCrystal : CrystalShape.LowPoly , seed + k , q , new Color( .2f , .1f , .3f ) );
        }
    }
}
}
