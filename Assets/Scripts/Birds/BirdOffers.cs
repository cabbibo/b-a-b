using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Put this on anything to tell birds what it's good for: a branch to sit on , a flower to drink from ,
// a nest box , a warm vent. Birdscape finds painted trees , meadows , shallows and cliffs by itself ,
// so you only need this for things you placed by hand.
public class BirdOffers : MonoBehaviour
{
    public Offer offer = Offer.Branch;

    [Tooltip( "0 = this exact point. More = anywhere on the ground this far round it." )]
    public float radius = 0f;
    [Tooltip( "How many birds fit." )]
    public int   room   = 1;
    [Tooltip( "Seconds for food to grow back." )]
    public float refill = 14f;
    [Tooltip( "Finds this many places to stand on the mesh under this object , instead of one point. For trees , rocks and ruins." )]
    [Range( 0 , 24 )] public int spotsOnMesh = 0;

    public void AddTo( BirdLand land )
    {
        if ( spotsOnMesh <= 0 ) { Add( land , transform.position ); return; }
        foreach ( Vector3 v in BirdPerches.On( gameObject , spotsOnMesh ) ) Add( land , transform.TransformPoint( v ) );
    }

    void Add( BirdLand land , Vector3 at )
    {
        BirdPlace p = new BirdPlace();
        p.offer  = offer;
        p.pos    = at;
        p.radius = spotsOnMesh > 0 ? 0f : radius;
        p.room   = Mathf.Max( 1 , room );
        p.refill = refill;
        land.Add( p );
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Birdscape.ColorOf( offer );
        if ( radius > 0f ) Gizmos.DrawWireSphere( transform.position , radius );
        Gizmos.DrawSphere( transform.position , .25f );
    }
}

// Finds good places to stand on a mesh: on the outside , in the upper part , flat enough to hold a foot ,
// and not all next to each other.
public static class BirdPerches
{
    public static List<Vector3> On( GameObject go , int count )
    {
        var all  = new List<Vector3>();
        var box  = new Bounds();
        bool any = false;

        foreach ( MeshFilter mf in Filters( go ) ) {
            Mesh m = mf.sharedMesh;
            if ( m == null ) continue;
            Matrix4x4 to = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for ( int c = 0; c < 8; c++ ) {
                Vector3 corner = m.bounds.center + Vector3.Scale( m.bounds.extents , new Vector3( ( c & 1 ) * 2 - 1 , ( c & 2 ) - 1 , ( c & 4 ) / 2 - 1 ) );
                corner = to.MultiplyPoint3x4( corner );
                if ( !any ) { box = new Bounds( corner , Vector3.zero ); any = true; } else box.Encapsulate( corner );
            }
            if ( !m.isReadable ) continue;
            Vector3[] v = m.vertices , n = m.normals;
            if ( n.Length != v.Length ) continue;
            int step = Mathf.Max( 1 , v.Length / 4000 );
            for ( int i = 0; i < v.Length; i += step ) if ( to.MultiplyVector( n[i] ).normalized.y > .35f ) all.Add( to.MultiplyPoint3x4( v[i] ) );
        }

        var spots = new List<Vector3>();
        if ( !any ) return spots;
        all.RemoveAll( p => p.y < box.min.y + box.size.y * .4f );

        if ( all.Count == 0 ) {
            // the mesh isn't readable: a ring round the outside , and the top
            spots.Add( new Vector3( box.center.x , box.max.y , box.center.z ) );
            for ( int i = 1; i < count; i++ ) {
                float a = i * 2.4f;
                spots.Add( new Vector3( box.center.x + Mathf.Sin( a ) * box.extents.x * .8f , box.min.y + box.size.y * Mathf.Lerp( .5f , .85f , (float)i / count ) , box.center.z + Mathf.Cos( a ) * box.extents.z * .8f ) );
            }
            return spots;
        }

        // the highest , then always the one furthest from all those already picked
        Vector3 next = all[0];
        foreach ( Vector3 p in all ) if ( p.y > next.y ) next = p;
        var far = new float[all.Count];
        for ( int i = 0; i < far.Length; i++ ) far[i] = 1e9f;
        while ( spots.Count < count ) {
            spots.Add( next );
            float best = 0f;
            Vector3 last = next;
            for ( int i = 0; i < far.Length; i++ ) {
                far[i] = Mathf.Min( far[i] , ( all[i] - last ).sqrMagnitude );
                if ( far[i] > best ) { best = far[i]; next = all[i]; }
            }
            if ( best < box.size.sqrMagnitude * .004f ) break;
        }
        return spots;
    }

    static MeshFilter[] Filters( GameObject go )
    {
        LODGroup lods = go.GetComponentInChildren<LODGroup>();
        if ( lods == null || lods.lodCount == 0 ) return go.GetComponentsInChildren<MeshFilter>();
        var found = new List<MeshFilter>();
        foreach ( Renderer r in lods.GetLODs()[0].renderers ) if ( r != null && r.TryGetComponent( out MeshFilter mf ) ) found.Add( mf );
        return found.ToArray();
    }
}
}
