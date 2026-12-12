using System.Collections.Generic;
using System.Linq;
using MagicCurve;
using UnityEditor;
using UnityEngine;

/*
    Fit Portal Curve To Collider : a portal's closed curve ( the one its ClosedCurveFlatMesh builds the portal from )
    put back round the outside of its MeshCollider's mesh, for when the collider's in the right place and the curve
    isn't.

    The collider mesh's outline : its vertices flattened onto the plane they lie in, and in each slice round its
    middle the one farthest out. The curve's points go evenly round that ( as many as it had ), handles a third of
    the way to the next, same width, same way round as before ( so the mesh faces the same way ). Undoable.

    Tools / Curves / Fit Portal Curves To Colliders   ( the selected objects, and everything under them )
*/
public static class FitPortalCurveToCollider
{
    const int Slices    = 128; // round the middle, for the outline
    const int MinPoints = 8;

    [MenuItem( "Tools/Curves/Fit Portal Curves To Colliders" )]
    static void FitSelected()
    {
        var meshes = Selection.gameObjects
                              .SelectMany( g => g.GetComponentsInChildren<ClosedCurveFlatMesh>( true ) )
                              .Distinct().ToArray();

        if ( meshes.Length == 0 ) {
            Debug.LogWarning( "[FitPortalCurveToCollider] Select a portal ( or its mesh ) : nothing with a ClosedCurveFlatMesh under the selection" );
            return;
        }

        int done = 0;
        foreach (var m in meshes) {
            if ( Fit( m , out string result ) ) done++;
            Debug.Log( "[FitPortalCurveToCollider] " + m.name + " : " + result , m );
        }

        Debug.Log( $"[FitPortalCurveToCollider] {done} / {meshes.Length} curves fitted" );
    }

    [MenuItem( "Tools/Curves/Fit Portal Curves To Colliders" , true )]
    static bool CanFit() => Selection.gameObjects.Length > 0;


    static bool Fit( ClosedCurveFlatMesh flat , out string result )
    {
        var curve = flat.GetComponent<Curve>();
        var collider = flat.GetComponent<MeshCollider>();

        if ( curve == null || collider == null || collider.sharedMesh == null ) {
            result = "needs a Curve and a MeshCollider ( with a mesh ) on it";
            return false;
        }

        // the collider's vertices in world space ( same spot twice = once : two sided )
        var m = collider.transform.localToWorldMatrix;
        var mesh = collider.sharedMesh;
        var verts = mesh.vertices.Select( v => m.MultiplyPoint3x4( v ) ).ToList();

        if ( verts.Count < 3 ) {
            result = "collider mesh has no shape";
            return false;
        }

        // the plane it's in : its triangles' normals, all turned the same way
        Vector3 normal = Vector3.zero;
        var tris = mesh.triangles;
        for ( int i = 0; i + 2 < tris.Length; i += 3 ) {
            Vector3 n = Vector3.Cross( verts[tris[i + 1]] - verts[tris[i]] , verts[tris[i + 2]] - verts[tris[i]] );
            normal += Vector3.Dot( n , normal ) < 0 ? -n : n;
        }

        if ( normal.sqrMagnitude < 1e-12f ) {
            result = "collider mesh is flat to nothing";
            return false;
        }

        normal.Normalize();

        var bounds = new Bounds( verts[0] , Vector3.zero );
        foreach (var v in verts) bounds.Encapsulate( v );
        Vector3 centre = bounds.center;

        Vector3 u = Vector3.Cross( normal , Mathf.Abs( Vector3.Dot( normal , Vector3.up ) ) > .99f ? Vector3.forward : Vector3.up ).normalized;
        Vector3 w = Vector3.Cross( normal , u );

        // the outline : farthest out in each slice round the middle
        var far = new float[Slices];
        var farPoint = new Vector3[Slices];

        foreach (var v in verts) {
            Vector3 d = v - centre;
            float x = Vector3.Dot( d , u ) , y = Vector3.Dot( d , w );
            float r = x * x + y * y;
            int s = Mathf.Clamp( (int)( ( Mathf.Atan2( y , x ) / ( 2 * Mathf.PI ) + .5f ) * Slices ) , 0 , Slices - 1 );
            if ( r > far[s] ) {
                far[s] = r;
                farPoint[s] = v;
            }
        }

        var outline = new List<Vector3>();
        for ( int s = 0; s < Slices; s++ ) if ( far[s] > 0 ) outline.Add( farPoint[s] );

        if ( outline.Count < 3 ) {
            result = "couldn't find an outline";
            return false;
        }

        // same way round as the old curve ( else the mesh it builds faces the other way )
        if ( curve.positions != null && curve.positions.Count >= 3 && Winding( curve.positions , normal ) != Winding( outline , normal ) ) {
            outline.Reverse();
        }

        int count = Mathf.Max( MinPoints , curve.positions != null ? curve.positions.Count : 0 );
        var points = ResampleClosed( outline , count );

        float width = curve.powers != null && curve.powers.Count > 0 ? curve.powers[0].z : 1;

        Undo.RecordObject( curve , "Fit Portal Curve To Collider" );

        curve.closed = true;
        curve.positions = new List<Vector3>( points );
        curve.rotations = new List<Quaternion>();
        curve.powers = new List<Vector3>();

        for ( int i = 0; i < count; i++ ) {
            Vector3 next = points[( i + 1 ) % count] , last = points[( i - 1 + count ) % count];
            curve.rotations.Add( Quaternion.LookRotation( ( next - last ).normalized , normal ) );
            curve.powers.Add( new Vector3( Vector3.Distance( points[i] , next ) / 3 , Vector3.Distance( points[i] , last ) / 3 , width ) );
        }

        curve.UpdateMatrices(); // ( remembers them relative to its transform )
        curve.FullBake();       // ( the ClosedCurveFlatMesh rebuilds off this )

        EditorUtility.SetDirty( curve );
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty( curve.gameObject.scene );

        result = $"{count} points round {outline.Count} outline points";
        return true;
    }

    // which way round, looking down the normal
    static bool Winding( List<Vector3> loop , Vector3 normal )
    {
        Vector3 area = Vector3.zero;
        for ( int i = 0; i < loop.Count; i++ ) area += Vector3.Cross( loop[i] , loop[( i + 1 ) % loop.Count] );
        return Vector3.Dot( area , normal ) > 0;
    }

    // count points evenly round a closed loop
    static List<Vector3> ResampleClosed( List<Vector3> loop , int count )
    {
        int n = loop.Count;
        float length = 0;
        for ( int i = 0; i < n; i++ ) length += Vector3.Distance( loop[i] , loop[( i + 1 ) % n] );

        var result = new List<Vector3>();
        int seg = 0;
        float segStart = 0;

        for ( int k = 0; k < count; k++ ) {
            float want = length * k / count;

            while (seg < n - 1 && segStart + Vector3.Distance( loop[seg] , loop[( seg + 1 ) % n] ) < want) {
                segStart += Vector3.Distance( loop[seg] , loop[( seg + 1 ) % n] );
                seg++;
            }

            float segLength = Mathf.Max( 1e-6f , Vector3.Distance( loop[seg] , loop[( seg + 1 ) % n] ) );
            result.Add( Vector3.Lerp( loop[seg] , loop[( seg + 1 ) % n] , Mathf.Clamp01( ( want - segStart ) / segLength ) ) );
        }

        return result;
    }
}
