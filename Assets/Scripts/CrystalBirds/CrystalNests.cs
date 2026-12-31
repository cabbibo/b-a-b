using System.Collections.Generic;
using LivingBirds;
using UnityEngine;

namespace CrystalBirds
{
// A town of cliff swallows. Every one has its own nest ( CrystalNest: game objects you put where you like ). They look out of the door , tip out and drop , swoop about
// between the walls , chase each other , fly along with you for a bit , and climb home from underneath. Some nests are empty , and now and then somebody moves.
// Come too close and they all go at once.
//
// The nests are the ones under this object , and any others close enough. What they think is the older cliff swallows' mind ( LivingBirds.CliffSwallow ) , with a crystal body.
//
// Menu: Bird Island > Birds > Put swallows' nests here
public class CrystalNests : CrystalSky
{
    [Header( "Who" )]
    public CrystalBirdSO kind;
    [Range( .3f , 4f )] public float size = 1f;
    [Range( 0f , 1f )] [Tooltip( "How many of the nests have somebody in them. The empty ones are for moving to." )] public float livedIn = .7f;
    [Range( 0f , 1f )] [Tooltip( "How often one that leaves its nest comes home to another one." )] public float moves = .35f;

    [Header( "Where" )]
    [Tooltip( "Nests that aren't under this object belong to it as well within this many meters." )] public float alsoWithin = 40f;
    [Tooltip( "How far out they go for flies , in meters." )] public float roam = 38f;

    readonly List<CrystalNest> mine = new List<CrystalNest>(); SwallowTown town; Wilds wild; System.Random dice; Vector3 middle; float reach; uint seed;
    SwallowAct[] was = new SwallowAct[0]; bool[] eaten = new bool[0];
    protected override Vector3 Middle { get { return town != null ? middle : transform.position; } }
    protected override float Reach { get { return reach; } }

    void Find()
    {
        mine.Clear(); foreach ( CrystalNest n in CrystalNest.All ) {
            if ( n == null ) continue; CrystalNests of = n.GetComponentInParent<CrystalNests>(); if ( of == this ) { mine.Add( n ); continue; }
            if ( of == null && ( n.transform.position - transform.position ).magnitude < alsoWithin ) mine.Add( n );
        }
    }
    protected override int Says()
    {
        Find(); unchecked { int h = ( kind != null ? kind.GetInstanceID() : 0 ) * 31 + (int)( size * 1000f ) + (int)( livedIn * 100f ) * 977 + (int)( roam * 10f ) * 131; foreach ( CrystalNest n in mine ) h = h * 31 + n.GetInstanceID() + n.Door.GetHashCode() * 7 + n.Looks.GetHashCode(); return h; }
    }
    protected override void Make()
    {
        town = null; was = new SwallowAct[0]; if ( kind == null || mine.Count == 0 ) return; dice = new System.Random( 3 ); seed = 7;
        Bounds b = new Bounds( mine[0].Door , Vector3.zero ); Vector3 looks = Vector3.zero; foreach ( CrystalNest n in mine ) { b.Encapsulate( n.Door ); looks += n.Looks; } looks.y = 0f; looks = looks.magnitude > .15f * mine.Count ? looks.normalized : Vector3.zero;
        middle = b.center; reach = roam + b.extents.magnitude;
        wild = new Wilds { groundAt = Ground , air = Feel( b ) };
        town = new SwallowTown { wild = wild , middle = b.center + looks * 9f , half = b.extents + new Vector3( 8f , 3f , 8f ) , outside = b.center + looks * roam * .8f , roam = roam };
        foreach ( CrystalNest n in mine ) town.nests.Add( new SwallowNest { door = n.Door , face = n.Looks } );
        // who lives where
        var order = new List<SwallowNest>( town.nests ); for ( int i = order.Count - 1; i > 0; i-- ) { int j = dice.Next( i + 1 ); SwallowNest t = order[i]; order[i] = order[j]; order[j] = t; }
        int many = Mathf.Clamp( Mathf.RoundToInt( order.Count * livedIn ) , 1 , order.Count ); was = new SwallowAct[many]; eaten = new bool[many];
        for ( int i = 0; i < many; i++ ) { town.birds.Add( New( order[i] ) ); Add( kind , size * town.birds[i].span / (float)( 2 * System.Math.Max( .4 , kind.halfWide ) ) ); was[i] = town.birds[i].act; }
        wild.all.AddRange( town.birds );
    }
    CliffSwallow New( SwallowNest n ) { CliffSwallow s = new CliffSwallow( town , n , seed += 13 ); n.owner = s; return s; }

    // what is solid round here , felt out once. Not the nests themselves
    AirSpace Feel( Bounds b )
    {
        b.Expand( 26f ); float cell = Mathf.Max( 1f , Mathf.Pow( b.size.x * b.size.y * b.size.z / 120000f , 1f / 3f ) );
        var o = new GameObject( "feels" ) { hideFlags = HideFlags.HideAndDontSave }; ClosedSpace c = o.AddComponent<ClosedSpace>(); o.transform.position = b.center; c.size = b.size; c.cell = cell; c.solid = ~( 1 << 10 | 1 << 2 );
        foreach ( CrystalNest n in mine ) c.ignore.AddRange( n.GetComponentsInChildren<Collider>() ); AirSpace a = c.Feel(); if ( Application.isPlaying ) Destroy( o ); else DestroyImmediate( o ); return a;
    }

    protected override void Fly( float dt )
    {
        if ( town == null ) return; Vector3 you , go; wild.time = (float)clock; wild.youAreHere = You( out you , out go ) && Application.isPlaying; wild.you = you; wild.yourVelocity = go; wild.marks.Clear();
        for ( int i = 0; i < town.birds.Count; i++ ) {
            CliffSwallow s = town.birds[i]; One o = all[i];
            // caught: somebody new looks out of that nest a while later
            if ( o.away > 0f ) { if ( !eaten[i] ) { eaten[i] = true; Forget( s ); } continue; }
            if ( eaten[i] ) { eaten[i] = false; SwallowNest n = s.nest; int k = 0; do s = New( n ); while ( s.act != SwallowAct.Nest && ++k < 30 ); town.birds[i] = s; wild.all[i] = s; Jump( o ); }
            s.Step( dt ); if ( s.act == SwallowAct.Drop && was[i] != SwallowAct.Drop && dice.NextDouble() < moves ) Moves( s ); was[i] = s.act;
            o.pos = s.pos; o.vel = s.vel; o.fwd = s.fwd; o.up = s.up; o.phase = s.phase - .25f; o.beat = s.beat; o.shut = ( s.foldL + s.foldR ) * .5f; o.rests = o.shut > .8f && s.beat < .1f ? 1f : 0f; o.look = s.act == SwallowAct.Nest ? s.look : 0f;
        }
    }
    void Forget( CliffSwallow s ) { foreach ( CliffSwallow b in town.birds ) { if ( b.after == s ) b.after = null; if ( b.by == s ) b.by = null; } s.after = s.by = null; }
    // to one that is empty , rather close by
    void Moves( CliffSwallow s )
    {
        SwallowNest best = null; float b1 = 1e9f; foreach ( SwallowNest n in town.nests ) { if ( n.owner != null ) continue; float d = ( n.door - s.nest.door ).magnitude * ( .4f + (float)dice.NextDouble() ); if ( d < b1 ) { b1 = d; best = n; } }
        if ( best == null ) return; s.nest.owner = null; s.nest = best; best.owner = s;
    }

    public int AtHome { get { int n = 0; if ( town != null ) foreach ( CliffSwallow s in town.birds ) if ( s.act == SwallowAct.Nest || s.act == SwallowAct.Cling ) n++; return n; } }
    void OnDrawGizmosSelected() { Gizmos.color = new Color( .3f , .7f , 1f ); Find(); foreach ( CrystalNest n in mine ) Gizmos.DrawLine( transform.position , n.Door ); }
}
}
