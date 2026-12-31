using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// A real tree crystal birds can be in. Put it on any fantasy tree and it finds the places itself: along the branches , and up the trunk.
// Stand the tree in a cage , or near a flock's home , and the ones that live in trees ( Sits , on their asset ) use it: some sit on the
// branches , the bat hangs under them , the moth holds on to the trunk. Without one they still grow their own out of crystal.
//
// Move a tree while you edit and they settle again. While the game runs it has to be switched off and on again before they notice.
//
// Menu: Bird Island > Birds > Put a tree they can land in here
[ExecuteAlways]
public class CrystalBirdTree : MonoBehaviour
{
    // a place to hold on to , in the world: the middle of the wood , which way it grows , and how far it is from there to the bark
    public struct Grip { public Vector3 at , along; public float thick; public bool trunk; }

    [Range( .5f , 6f )]
    [Tooltip( "How far apart they sit , in meters." )]
    public float apart = 1.6f;
    [Range( .005f , .2f )]
    [Tooltip( "Nobody sits on a twig thinner than this , in meters." )]
    public float thinnest = .018f;
    [Tooltip( "Nobody sits lower than this over its foot , in meters." )]
    public float lowest = 1.8f;

    static readonly List<CrystalBirdTree> all = new List<CrystalBirdTree>();
    public static IReadOnlyList<CrystalBirdTree> All { get { return all; } }
    void OnEnable()  { all.Add( this ); CrystalBirdGarden.Again(); }
    void OnDisable() { all.Remove( this ); CrystalBirdGarden.Again(); }

    List<Grip> grips; Matrix4x4 was;
    public List<Grip> Grips() { if ( grips == null || was != transform.localToWorldMatrix ) { was = transform.localToWorldMatrix; grips = Find(); } return grips; }

    // FantasyTree.Tree writes its bark a ring at a time , from the foot of each branch to its tip. uv: round and along it. uv2: the middle of the ring
    List<Grip> Find()
    {
        var to = new List<Grip>(); MeshFilter f = GetComponent<MeshFilter>(); Mesh m = f != null ? f.sharedMesh : null;
        if ( m == null || !m.isReadable ) { Debug.LogWarning( "[Crystal birds] " + name + ( m == null ? " has no mesh" : " needs Read/Write on its mesh" ) + " , so nobody can land in it." , this ); return to; }
        var at = new List<Vector3>(); var uv = new List<Vector2>(); var mid = new List<Vector3>(); m.GetVertices( at ); m.GetUVs( 0 , uv ); m.GetUVs( 1 , mid );
        int n = m.GetSubMesh( 0 ).vertexCount;
        if ( uv.Count < n || mid.Count < n ) { Debug.LogWarning( "[Crystal birds] " + name + " isn't a fantasy tree , so nobody can land in it." , this ); return to; }
        return Find( at , uv , mid , n , transform.localToWorldMatrix , transform.position.y + lowest , apart , thinnest );
    }
    public static List<Grip> Find( List<Vector3> at , List<Vector2> uv , List<Vector3> mid , int n , Matrix4x4 w , float foot , float apart , float thinnest )
    {
        var to = new List<Grip>(); var rings = new List<Grip>(); var first = new List<bool>();
        for ( int i = 0; i < n; ) {
            int j = i; float thick = 0f; Vector3 c = w.MultiplyPoint3x4( mid[i] );
            while ( j < n && uv[j].y == uv[i].y && ( j == i || uv[j].x > uv[j - 1].x ) ) { thick += ( w.MultiplyPoint3x4( at[j] ) - c ).magnitude; j++; }
            rings.Add( new Grip { at = c , thick = thick / ( j - i ) } ); first.Add( uv[i].y < 1e-6f ); i = j;
        }
        for ( int i = 0; i < rings.Count; i++ ) {
            int a = first[i] ? i : i - 1 , b = i + 1 < rings.Count && !first[i + 1] ? i + 1 : i; Grip g = rings[i]; g.along = ( rings[b].at - rings[a].at ).normalized; rings[i] = g;
        }
        // the thickest first , and then whatever still has room
        rings.Sort( ( a , b ) => b.thick.CompareTo( a.thick ) );
        foreach ( Grip r in rings ) {
            Grip g = r; float up = Mathf.Abs( g.along.y ); if ( g.at.y < foot || g.along == Vector3.zero ) continue;
            if ( up > .8f && g.thick > .3f ) g.trunk = true; else if ( up > .85f || g.thick > .45f || g.thick < thinnest ) continue;
            bool room = true; foreach ( Grip o in to ) if ( ( o.at - g.at ).sqrMagnitude < apart * apart ) { room = false; break; }
            if ( room ) to.Add( g );
        }
        return to;
    }

    void OnDrawGizmosSelected()
    {
        foreach ( Grip g in Grips() ) { Gizmos.color = g.trunk ? new Color( .5f , .8f , 1f ) : new Color( 1f , .8f , .4f ); Gizmos.DrawWireSphere( g.at , Mathf.Max( .12f , g.thick ) ); Gizmos.DrawRay( g.at - g.along * .5f , g.along ); }
    }
}
}
