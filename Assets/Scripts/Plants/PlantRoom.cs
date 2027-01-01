using System;
using System.Collections.Generic;
using UnityEngine;

namespace Plants
{
// Who was there first. Trees and shrubs take up room ( PlantSO.takesRoom , or what the biome says ) , in the order of the list: the first ones stand where
// they like , the next ones not under those , and everything that takes no room itself , like flowers and grass , under none of them.
//
// Nothing is guessed: it grows the bigger ones of a square the same way as the ones you see , so it's really those that are avoided.
// They're remembered until the paint or the ground changes ( Clear ).
public class PlantRoom
{
    public class Kind
    {
        public float wide;          // half as wide as its crown , at size 1
        public float usual , most;  // that , at its usual and its biggest size
        public float strays;        // how far a clump can pull one from where it began
        public bool  takes;         // others can't stand under it
        public float keeps;         // 0 = grows under them all the same , 1 = just outside their crowns , 2 = twice as far
        public int[] before = new int[0];       // the ones it stays away from
        internal float extra , times;           // of the ones that stay away from this one
        internal int   reach;
    }

    // One kind , of this size , as it grows there. keeps: how much it avoids the others
    public static Kind Of( PlantSO p , float size , in Growing how , float keeps , bool takes )
    {
        if ( p == null || p.mesh == null ) return null;
        Bounds b = p.mesh.bounds;
        float  w = ( b.extents.x + b.extents.z ) * .5f * p.meshScale * size;
        return new Kind { wide = w , usual = w * ( p.size.x + p.size.y ) * .5f , most = w * Mathf.Max( p.size.x , p.size.y ) * PlantMath.Vary( how.sizeNoise , 1f ) , strays = how.selfClumpiness * how.clumpSize * 1.3f , takes = takes , keeps = keeps };
    }

    // Grows all the plants of one kind in one smallest square
    public delegate void Sower( int kind , int tx , int tz , List<PlantOne> into );

    const float T = PlantMath.TILE;
    const int   CELLS = 8;          // a square is cut into so many a side , so only a few have to be looked at
    const int   ENOUGH = 8000;      // squares remembered

    struct Crown { public float x , z , r; }
    class  Block { public Crown[] all; public int[] from , which; }

    readonly Kind[]  kinds;
    readonly Sower   sow;
    readonly Vector3 origin;
    readonly Dictionary<long , Crown[]> standing = new Dictionary<long , Crown[]>();
    readonly Dictionary<long , Block>   blocks   = new Dictionary<long , Block>();
    readonly Stack<List<PlantOne>>      spare    = new Stack<List<PlantOne>>();
    static readonly Crown[] none = new Crown[0];

    public bool Any { get; private set; }       // does anybody avoid anybody ?

    // kinds: in order , null = isn't there
    public PlantRoom( Kind[] kinds , Vector3 origin , Sower sow )
    {
        this.kinds = kinds; this.origin = origin; this.sow = sow;
        var first = new List<int>();
        for ( int k = 0; k < kinds.Length; k++ ) {
            Kind me = kinds[k];
            if ( me == null || me.keeps <= 0f ) continue;
            first.Clear();
            for ( int b = 0; b < ( me.takes ? k : kinds.Length ); b++ ) {
                Kind o = kinds[b];
                if ( b == k || o == null || !o.takes ) continue;
                first.Add( b );
                o.extra = Mathf.Max( o.extra , Own( me ) ); o.times = Mathf.Max( o.times , me.keeps );
            }
            me.before = first.ToArray();
            Any |= first.Count > 0;
        }
        foreach ( Kind o in kinds ) if ( o != null ) o.reach = Mathf.Clamp( Mathf.CeilToInt( ( ( o.most + o.extra ) * o.times + o.strays ) / T ) , 1 , 4 );
    }

    // a shrub is wide itself , so its middle has to be further away. A flower may stand right at the edge
    static float Own( Kind k ) => k.takes ? k.usual : 0f;

    public void Clear() { standing.Clear(); blocks.Clear(); }
    public void Tidy()  { if ( standing.Count + blocks.Count > ENOUGH ) Clear(); }

    // Does this kind avoid something that comes from there ?
    public bool Minds( int kind , Predicate<int> there ) => kinds[kind] != null && Array.Exists( kinds[kind].before , there );

    // Can this kind stand here ? x and z from the island's corner
    public bool Free( int kind , float x , float z )
    {
        Kind me = kinds[kind];
        if ( me == null || me.before.Length == 0 ) return true;
        int   tx = Mathf.FloorToInt( x / T ) , tz = Mathf.FloorToInt( z / T );
        int   c  = Mathf.Min( CELLS - 1 , (int)( ( z / T - tz ) * CELLS ) ) * CELLS + Mathf.Min( CELLS - 1 , (int)( ( x / T - tx ) * CELLS ) );
        float own = Own( me );
        foreach ( int b in me.before ) {
            Block k = At( b , tx , tz );
            if ( k.all.Length == 0 ) continue;
            for ( int i = k.from[c]; i < k.from[c + 1]; i++ ) {
                Crown o = k.all[k.which[i]];
                float r = ( o.r + own ) * me.keeps , dx = o.x - x , dz = o.z - z;
                if ( dx * dx + dz * dz < r * r ) return false;
            }
        }
        return true;
    }

    static long Key( int kind , int x , int z ) => ( (long)kind << 40 ) | ( (long)( z + 16 ) << 20 ) | (uint)( x + 16 );

    // the ones that began in this square
    Crown[] Standing( int kind , int x , int z )
    {
        long key = Key( kind , x , z );
        if ( standing.TryGetValue( key , out Crown[] had ) ) return had;
        List<PlantOne> l = spare.Count > 0 ? spare.Pop() : new List<PlantOne>();
        l.Clear();
        sow( kind , x , z , l );
        Crown[] c = l.Count == 0 ? none : new Crown[l.Count];
        for ( int i = 0; i < c.Length; i++ ) c[i] = new Crown { x = l[i].pos.x - origin.x , z = l[i].pos.z - origin.z , r = l[i].size * kinds[kind].wide };
        spare.Push( l );
        return standing[key] = c;
    }

    // the ones that reach into this square , wherever they began
    Block At( int kind , int x , int z )
    {
        long key = Key( kind , x , z );
        if ( blocks.TryGetValue( key , out Block had ) ) return had;
        Kind  k = kinds[kind];
        var   all = new List<Crown>();
        float x0 = x * T , z0 = z * T;
        for ( int b = z - k.reach; b <= z + k.reach; b++ ) for ( int a = x - k.reach; a <= x + k.reach; a++ ) foreach ( Crown o in Standing( kind , a , b ) ) {
            float r = ( o.r + k.extra ) * k.times;
            if ( o.x + r > x0 && o.x - r < x0 + T && o.z + r > z0 && o.z - r < z0 + T ) all.Add( o );
        }
        var to = new Block { all = all.Count == 0 ? none : all.ToArray() };
        if ( to.all.Length > 0 ) {
            to.from = new int[CELLS * CELLS + 1];
            for ( int pass = 0; pass < 2; pass++ ) {        // count them , then put them in
                for ( int i = 0; i < to.all.Length; i++ ) {
                    Crown o = to.all[i]; float r = ( o.r + k.extra ) * k.times;
                    int i0 = Cell( o.x - r - x0 ) , i1 = Cell( o.x + r - x0 ) , j0 = Cell( o.z - r - z0 ) , j1 = Cell( o.z + r - z0 );
                    for ( int j = j0; j <= j1; j++ ) for ( int h = i0; h <= i1; h++ ) { int c = j * CELLS + h; if ( pass == 0 ) to.from[c + 1]++; else to.which[to.from[c]++] = i; }
                }
                if ( pass == 0 ) { for ( int c = 0; c < CELLS * CELLS; c++ ) to.from[c + 1] += to.from[c]; to.which = new int[to.from[CELLS * CELLS]]; }
                else { for ( int c = CELLS * CELLS; c > 0; c-- ) to.from[c] = to.from[c - 1]; to.from[0] = 0; }
            }
        }
        return blocks[key] = to;
    }
    static int Cell( float v ) => Mathf.Clamp( Mathf.FloorToInt( v / T * CELLS ) , 0 , CELLS - 1 );
}
}
