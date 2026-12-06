using System.Collections.Generic;
using System.Linq;
using MagicCurve;
using UnityEditor;
using UnityEngine;

/*
    Fit Magic Curve To Mesh : a Magic Curve laid along a mesh that's a path ( a tube / ribbon, a Quill stroke ... ),
    as a child "<name> Curve" ( done again : replaced ).

    Works from the shape, not the vertex order : the vertices go into a coarse grid, the walk along it ( through
    neighbouring cells, gaps bridged ) from one end finds the other end and how far along every cell is, then it's
    cut into slices by that distance, each slice's middle is a point on the centre line ( smoothed ), and the curve's
    points go evenly along that, handles a third of the way to the next, width the path's thickness there.

    Tools / Curves / Fit Magic Curve To Selected Meshes
    Tools / Curves / Fit Magic Curves To Ether Paths    ( everything named orangepath_0000... / yellowpath_0000... )
*/
public static class FitCurveToMesh
{
    const int GridCells    = 150; // across the mesh's longest diagonal
    const int Reach        = 2;   // cells either way that count as next to each other
    const int Slices       = 64;  // along the path, for the centre line
    const int MinPoints    = 5;
    const int MaxPoints    = 24;

    [MenuItem( "Tools/Curves/Fit Magic Curve To Selected Meshes" )]
    static void FitSelected() => FitAll( Selection.gameObjects );

    [MenuItem( "Tools/Curves/Fit Magic Curves To Ether Paths" )]
    static void FitEtherPaths()
    {
        var paths = Object.FindObjectsOfType<MeshFilter>( true )
            .Where( mf => mf.name.StartsWith( "orangepath_0000" ) || mf.name.StartsWith( "yellowpath_0000" ) )
            .Select( mf => mf.gameObject ).Distinct().ToArray();

        FitAll( paths );
    }

    static void FitAll( GameObject[] objects )
    {
        if ( objects.Length == 0 ) {
            Debug.LogWarning( "[FitCurveToMesh] Nothing to fit ( select meshes, or open the Ether )" );
            return;
        }

        int done = 0;
        foreach (var go in objects) {
            if ( Fit( go , out string result ) ) done++;
            Debug.Log( "[FitCurveToMesh] " + go.name + " : " + result , go );
        }

        Debug.Log( $"[FitCurveToMesh] {done} / {objects.Length} curves made" );
    }


    static bool Fit( GameObject go , out string result )
    {
        // every vertex, in world space ( not any curve's own )
        var verts = new List<Vector3>();
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>( true )) {
            if ( mf.sharedMesh == null || mf.GetComponentInParent<Curve>() != null ) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) verts.Add( m.MultiplyPoint3x4( v ) );
        }

        if ( verts.Count < 4 ) {
            result = "no mesh";
            return false;
        }

        // into a grid : each cell's middle + how many vertices it has
        var bounds = new Bounds( verts[0] , Vector3.zero );
        foreach (var v in verts) bounds.Encapsulate( v );
        float cell = Mathf.Max( bounds.size.magnitude / GridCells , 1e-4f );

        var index = new Dictionary<Vector3Int , int>();
        var keys = new List<Vector3Int>();
        var sums = new List<Vector3>();
        var counts = new List<int>();

        foreach (var v in verts) {
            var k = Vector3Int.FloorToInt( v / cell );
            if ( !index.TryGetValue( k , out int i ) ) {
                i = keys.Count;
                index[k] = i;
                keys.Add( k );
                sums.Add( Vector3.zero );
                counts.Add( 0 );
            }

            sums[i] += v;
            counts[i]++;
        }

        int n = keys.Count;
        var centres = new Vector3[n];
        for ( int i = 0; i < n; i++ ) centres[i] = sums[i] / counts[i];

        var near = new List<int>[n];
        for ( int i = 0; i < n; i++ ) {
            near[i] = new List<int>();
            for ( int x = -Reach; x <= Reach; x++ )
            for ( int y = -Reach; y <= Reach; y++ )
            for ( int z = -Reach; z <= Reach; z++ ) {
                if ( ( x | y | z ) == 0 ) continue;
                if ( index.TryGetValue( keys[i] + new Vector3Int( x , y , z ) , out int j ) ) near[i].Add( j );
            }
        }

        // one end : the farthest along from anywhere. Then from there : how far along everything is, and the other end
        var fromAny = Along( 0 , centres , near );
        int end = 0;
        for ( int i = 1; i < n; i++ ) if ( fromAny[i] > fromAny[end] ) end = i;

        var along = Along( end , centres , near );
        float length = along.Max();

        if ( length <= cell * 2 ) {
            result = "too small / not a path";
            return false;
        }

        // slices along it : each one's middle ( weighted by its vertices ) and how thick it is there
        var sliceSum = new Vector3[Slices];
        var sliceWeight = new float[Slices];

        for ( int i = 0; i < n; i++ ) {
            int s = Mathf.Min( Slices - 1 , (int)( along[i] / length * Slices ) );
            sliceSum[s] += centres[i] * counts[i];
            sliceWeight[s] += counts[i];
        }

        var line = new List<Vector3>();
        for ( int s = 0; s < Slices; s++ ) if ( sliceWeight[s] > 0 ) line.Add( sliceSum[s] / sliceWeight[s] );

        var sliceRadius = new float[Slices];
        var sliceRadiusWeight = new float[Slices];
        for ( int i = 0; i < n; i++ ) {
            int s = Mathf.Min( Slices - 1 , (int)( along[i] / length * Slices ) );
            if ( sliceWeight[s] <= 0 ) continue;
            sliceRadius[s] += Vector3.Distance( centres[i] , sliceSum[s] / sliceWeight[s] ) * counts[i];
            sliceRadiusWeight[s] += counts[i];
        }

        float radius = 0;
        int radiusCount = 0;
        for ( int s = 0; s < Slices; s++ ) {
            if ( sliceRadiusWeight[s] <= 0 ) continue;
            radius += sliceRadius[s] / sliceRadiusWeight[s];
            radiusCount++;
        }

        radius = Mathf.Max( cell * .5f , radiusCount > 0 ? radius / radiusCount : cell );

        // smoothed ( the ends stay put )
        for ( int pass = 0; pass < 3; pass++ ) {
            var smooth = new List<Vector3>( line );
            for ( int i = 1; i < line.Count - 1; i++ ) smooth[i] = ( line[i - 1] + line[i] * 2 + line[i + 1] ) / 4;
            line = smooth;
        }

        if ( line.Count < 2 ) {
            result = "couldn't find a line through it";
            return false;
        }

        // the curve's points, evenly along the line
        float lineLength = 0;
        for ( int i = 1; i < line.Count; i++ ) lineLength += Vector3.Distance( line[i - 1] , line[i] );

        int count = Mathf.Clamp( Mathf.RoundToInt( lineLength / ( radius * 8 ) ) , MinPoints , MaxPoints );
        var points = Resample( line , count , lineLength );

        MakeCurve( go , points , radius );
        result = $"{count} points , {lineLength:0.#} long , {radius:0.##} thick";
        return true;
    }

    // how far along ( walking cell to cell ) every cell is from start. Pieces that don't touch get joined on at their
    // nearest cell, so a path in bits still comes out as one
    static float[] Along( int start , Vector3[] centres , List<int>[] near )
    {
        int n = centres.Length;
        var dist = Enumerable.Repeat( float.MaxValue , n ).ToArray();
        var queue = new SortedSet<(float d , int i)>();
        dist[start] = 0;
        queue.Add( (0 , start) );
        int reached = 0;

        while (true) {
            while (queue.Count > 0) {
                var (d , i) = queue.Min;
                queue.Remove( queue.Min );
                if ( d > dist[i] ) continue;
                reached++;

                foreach (int j in near[i]) {
                    float nd = d + Vector3.Distance( centres[i] , centres[j] );
                    if ( nd < dist[j] ) {
                        if ( dist[j] != float.MaxValue ) queue.Remove( (dist[j] , j) );
                        dist[j] = nd;
                        queue.Add( (nd , j) );
                    }
                }
            }

            if ( reached >= n ) break;

            // a gap : the nearest cell not reached yet, joined on from the nearest one that is
            float best = float.MaxValue;
            int from = -1 , to = -1;
            for ( int u = 0; u < n; u++ ) {
                if ( dist[u] != float.MaxValue ) continue;
                for ( int r = 0; r < n; r++ ) {
                    if ( dist[r] == float.MaxValue ) continue;
                    float g = ( centres[u] - centres[r] ).sqrMagnitude;
                    if ( g < best ) {
                        best = g;
                        from = r;
                        to = u;
                    }
                }
            }

            if ( to < 0 ) break;
            dist[to] = dist[from] + Mathf.Sqrt( best );
            queue.Add( (dist[to] , to) );
        }

        for ( int i = 0; i < n; i++ ) if ( dist[i] == float.MaxValue ) dist[i] = 0;
        return dist;
    }

    static List<Vector3> Resample( List<Vector3> line , int count , float length )
    {
        var result = new List<Vector3>();
        int seg = 0;
        float segStart = 0;

        for ( int k = 0; k < count; k++ ) {
            float want = length * k / ( count - 1 );

            while (seg < line.Count - 2 && segStart + Vector3.Distance( line[seg] , line[seg + 1] ) < want) {
                segStart += Vector3.Distance( line[seg] , line[seg + 1] );
                seg++;
            }

            float segLength = Mathf.Max( 1e-6f , Vector3.Distance( line[seg] , line[seg + 1] ) );
            result.Add( Vector3.Lerp( line[seg] , line[seg + 1] , Mathf.Clamp01( ( want - segStart ) / segLength ) ) );
        }

        return result;
    }

    // a child Magic Curve through the points ( the old one replaced ) : each pointing along the line, handles a third of
    // the way to its neighbours, width the path's thickness
    static void MakeCurve( GameObject go , List<Vector3> points , float width )
    {
        string name = go.name + " Curve";
        var old = go.transform.Find( name );
        if ( old != null && old.GetComponent<Curve>() != null ) Undo.DestroyObjectImmediate( old.gameObject );

        var holder = new GameObject( name );
        Undo.RegisterCreatedObjectUndo( holder , "Fit Magic Curve" );
        holder.transform.SetParent( go.transform , false );

        var curve = Undo.AddComponent<Curve>( holder );

        int n = points.Count;
        curve.positions = new List<Vector3>( points );
        curve.rotations = new List<Quaternion>();
        curve.powers = new List<Vector3>();

        for ( int i = 0; i < n; i++ ) {
            Vector3 fwd = ( points[Mathf.Min( i + 1 , n - 1 )] - points[Mathf.Max( i - 1 , 0 )] ).normalized;
            Vector3 up = Mathf.Abs( Vector3.Dot( fwd , Vector3.up ) ) > .99f ? Vector3.forward : Vector3.up;
            curve.rotations.Add( Quaternion.LookRotation( fwd , up ) );

            float toNext = i < n - 1 ? Vector3.Distance( points[i] , points[i + 1] ) : Vector3.Distance( points[i] , points[i - 1] );
            float toLast = i > 0 ? Vector3.Distance( points[i] , points[i - 1] ) : toNext;
            curve.powers.Add( new Vector3( toNext / 3 , toLast / 3 , width ) );
        }

        curve.UpdateMatrices(); // ( remembers them relative to its transform )
        curve.FullBake();

        EditorUtility.SetDirty( curve );
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty( go.scene );
    }
}
