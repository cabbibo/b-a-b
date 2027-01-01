using System.Collections.Generic;
using UnityEngine;

namespace Plants
{
// The plants with "Can be collided with" on , while you play: the ones round you get a collider , the same shape as they are ,
// and it's taken away again behind you. Plants aren't objects , so without this you fly through them.
public partial class PaintedPlants
{
    const float SOLID = 48f;        // this far round you , in units

    class Hard { public int x , z; public readonly List<MeshCollider> all = new List<MeshCollider>(); }
    readonly List<Hard>          solid = new List<Hard>();
    readonly Stack<MeshCollider> spare = new Stack<MeshCollider>();
    GameObject solids;
    bool       solidOld;            // the plants have changed since

    void Update()
    {
        if ( !Application.isPlaying ) return;
        if ( solidOld ) { foreach ( Hard h in solid ) Soften( h ); solid.Clear(); solidOld = false; }
        if ( !ready || roots == null || seeds.Length != plants.Count ) return;
        bool any = false;
        for ( int r = 0; r < plants.Count && !any; r++ ) any = Solid( r );
        if ( !any || !LivingBirds.BirdManager.You( out Vector3 you ) ) return;

        you -= ground.origin;
        for ( int i = solid.Count - 1; i >= 0; i-- ) if ( Away( solid[i].x , solid[i].z , you ) > SOLID + 16f ) { Soften( solid[i] ); solid.RemoveAt( i ); }

        // the nearest square that hasn't got them yet. One a frame is enough
        int   cx = Mathf.FloorToInt( you.x / PlantMath.TILE ) , cz = Mathf.FloorToInt( you.z / PlantMath.TILE ) , n = Mathf.CeilToInt( SOLID / PlantMath.TILE ) , bx = -1 , bz = -1;
        float best = SOLID;
        for ( int z = Mathf.Max( 0 , cz - n ); z <= Mathf.Min( squares - 1 , cz + n ); z++ ) for ( int x = Mathf.Max( 0 , cx - n ); x <= Mathf.Min( squares - 1 , cx + n ); x++ ) {
            float d = Away( x , z , you );
            if ( d >= best ) continue;
            bool has = false;
            foreach ( Hard h in solid ) has |= h.x == x && h.z == z;
            if ( !has ) { best = d; bx = x; bz = z; }
        }
        if ( bx >= 0 ) Harden( bx , bz );
    }

    bool Solid( int row ) => Is( row ) && plants[row].plant.canBeCollidedWith;

    static float Away( int x , int z , Vector3 p )
    {
        const float T = PlantMath.TILE;
        float dx = Mathf.Max( 0f , Mathf.Max( x * T - p.x , p.x - ( x + 1 ) * T ) ) , dz = Mathf.Max( 0f , Mathf.Max( z * T - p.z , p.z - ( z + 1 ) * T ) );
        return Mathf.Sqrt( dx * dx + dz * dz );
    }

    void Harden( int x , int z )
    {
        var h = new Hard { x = x , z = z };
        solid.Add( h );
        room?.Tidy();
        for ( int r = 0; r < plants.Count; r++ ) {
            if ( !Solid( r ) ) continue;
            PlantSO k = plants[r].plant;
            grown.Clear();
            Sow( r , x , z , grown );       // the very ones you see there
            foreach ( PlantOne one in grown ) {
                PlantOne o = one;
                o.size *= plants[r].size;
                Matrix4x4    m = PlantMath.Place( o );
                MeshCollider c = spare.Count > 0 ? spare.Pop() : Fresh();
                c.transform.SetPositionAndRotation( m.GetColumn( 3 ) , Quaternion.LookRotation( m.GetColumn( 2 ) , m.GetColumn( 1 ) ) );
                c.transform.localScale = Vector3.one * ( o.size * k.meshScale );
                c.sharedMesh = k.middleMesh != null ? k.middleMesh : k.mesh;
                c.gameObject.SetActive( true );
                h.all.Add( c );
            }
        }
    }

    void Soften( Hard h )
    {
        foreach ( MeshCollider c in h.all ) if ( c != null ) { c.gameObject.SetActive( false ); spare.Push( c ); }
    }

    MeshCollider Fresh()
    {
        if ( solids == null ) { solids = new GameObject( "Plants you can hit" ) { hideFlags = HideFlags.HideInHierarchy }; DontDestroyOnLoad( solids ); }
        var g = new GameObject( "Plant" );
        g.SetActive( false );
        g.transform.SetParent( solids.transform , false );
        return g.AddComponent<MeshCollider>();
    }

    void EndSolid()
    {
        solid.Clear(); spare.Clear();
        if ( solids != null ) Destroy( solids );
        solids = null;
    }
}
}
