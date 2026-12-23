using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Collision versions : the same Quill GPU renderers' collision built different ways , each kept as a folder of meshes
    ( <bakes folder>/Collision/<version>/<bake>.asset ) , so they can be flipped between in place to compare :
    QuillGPUSwap's "Collision version" dropdown sets every renderer under it ( collisionOverride ) to that version.
    Delete a version's folder to get rid of it.

*/
public static class QuillGPUCollisionVersions
{
    public static string Folder( QuillGPUBake bake , string version ) =>
        Path.GetDirectoryName( AssetDatabase.GetAssetPath( bake ) ).Replace( '\\' , '/' ) + "/Collision/" + version;

    // every version any renderer under the swap has
    public static string[] Versions( QuillGPUSwap swap )
    {
        var names = new SortedSet<string>();
        foreach (var bake in Bakes( swap )) {
            string dir = Path.GetDirectoryName( AssetDatabase.GetAssetPath( bake ) ) + "/Collision";
            if ( Directory.Exists( dir ) ) foreach (var d in Directory.GetDirectories( dir )) names.Add( Path.GetFileName( d ) );
        }
        return names.ToArray();
    }

    static IEnumerable<QuillGPUBake> Bakes( QuillGPUSwap swap ) =>
        swap.GetComponentsInChildren<QuillGPURenderer>( true ).Where( r => r.bake != null ).Select( r => r.bake ).Distinct();

    // build a version : each bake once , with its first renderer's settings changed by configure ( put back after )
    public static void Bake( QuillGPUSwap swap , string version , System.Action<QuillGPURenderer> configure )
    {
        var done = new HashSet<QuillGPUBake>();
        var renderers = swap.GetComponentsInChildren<QuillGPURenderer>( true ).Where( r => r.bake != null ).ToArray();
        try {
            for ( int i = 0; i < renderers.Length; i++ ) {
                var r = renderers[i];
                if ( !done.Add( r.bake ) ) continue;
                EditorUtility.DisplayProgressBar( "Collision version " + version , r.bake.name , (float)i / renderers.Length );

                string keep = EditorJsonUtility.ToJson( r );
                configure( r );
                var mesh = QuillGPUCollision.Build( r.bake , r.CollisionSettings() , r.bake.name + " collision " + version );
                EditorJsonUtility.FromJsonOverwrite( keep , r );
                Save( mesh , r.bake , version );
            }
        } finally {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
        }
    }

    static void Save( Mesh mesh , QuillGPUBake bake , string version )
    {
        string dir = Folder( bake , version );
        if ( !Directory.Exists( dir ) ) { Directory.CreateDirectory( dir ); AssetDatabase.Refresh(); }
        string path = dir + "/" + bake.name + ".asset";

        var old = AssetDatabase.LoadAssetAtPath<Mesh>( path );
        if ( old == null ) { AssetDatabase.CreateAsset( mesh , path ); old = mesh; }
        QuillGPUCollision.WriteAsset( old , mesh.vertices , mesh.triangles ); // ( 16 bit parts , not readable )
        if ( old != mesh ) Object.DestroyImmediate( mesh );
    }

    // triangles the swap's colliders would hold on that version ( copies counted , like physics has them ) . empty = each bake's own
    public static long Triangles( QuillGPUSwap swap , string version )
    {
        long n = 0;
        foreach (var r in swap.GetComponentsInChildren<QuillGPURenderer>( true )) {
            if ( r.bake == null ) continue;
            var m = string.IsNullOrEmpty( version ) ? r.bake.collisionMesh : Load( r.bake , version );
            n += QuillGPUCollision.Triangles( m );
        }
        return n;
    }

    // every version's folder but keep's ( empty = keep none : each bake's own collision is inside its bake , so it stays )
    public static string[] Others( QuillGPUSwap swap , string keep ) =>
        Bakes( swap ).Select( b => Path.GetDirectoryName( AssetDatabase.GetAssetPath( b ) ).Replace( '\\' , '/' ) + "/Collision" ).Distinct()
                     .Where( Directory.Exists ).SelectMany( Directory.GetDirectories ).Select( d => d.Replace( '\\' , '/' ) )
                     .Where( d => Path.GetFileName( d ) != keep ).ToArray();

    public static void ClearOthers( QuillGPUSwap swap , string keep )
    {
        foreach (var d in Others( swap , keep )) AssetDatabase.DeleteAsset( d );
        AssetDatabase.Refresh();
    }

    public static Mesh Load( QuillGPUBake bake , string version ) =>
        string.IsNullOrEmpty( version ) ? null : AssetDatabase.LoadAssetAtPath<Mesh>( Folder( bake , version ) + "/" + bake.name + ".asset" );

    // every renderer under the swap onto that version ( empty = its bake's own collision )
    public static void Use( QuillGPUSwap swap , string version )
    {
        swap.collisionVersion = version ?? "";
        EditorUtility.SetDirty( swap );
        foreach (var r in swap.GetComponentsInChildren<QuillGPURenderer>( true )) {
            if ( r.bake == null ) continue;
            r.collisionOverride = Load( r.bake , version );
            r.SyncCollider();
            EditorUtility.SetDirty( r );
        }
        SceneView.RepaintAll();
    }

    // a version without the triangles buried inside other strokes : just off each one's front ( its middle + near its corners )
    // every ray out its front side hits something , mostly from inside ( back faces ) , in every copy of its bake.
    // Nothing outside can reach those , so collision from outside stays the same. Long : 100s of millions of rays
    public static string RemoveBuried( QuillGPUSwap swap , string from , string to , System.Action<string> log = null )
    {
        const int Layer = 31;          // ( unused ) the stand-ins alone
        const float Eps = .02f;        // meters off the front
        const float Back = .7f;        // of the rays , hitting from inside
        var renderers = swap.GetComponentsInChildren<QuillGPURenderer>( true ).Where( r => r.bake != null && r.isActiveAndEnabled ).ToArray();
        var root = new GameObject( "buried test" ) { hideFlags = HideFlags.HideAndDontSave };
        var t0 = System.DateTime.Now;
        long before = 0, after = 0, rays = 0;

        // 26 directions ( a cube's faces , edges , corners ) , turned off the axes
        var dirs = new List<Vector3>();
        var turn = Quaternion.Euler( 17 , 31 , 7 );
        for ( int x = -1; x <= 1; x++ ) for ( int y = -1; y <= 1; y++ ) for ( int z = -1; z <= 1; z++ )
            if ( x != 0 || y != 0 || z != 0 ) dirs.Add( turn * new Vector3( x , y , z ).normalized );

        try {
            // the version's meshes where the renderers are , on a layer nothing else uses
            foreach (var r in renderers) {
                var m = Load( r.bake , from );
                if ( m == null ) continue;
                var go = new GameObject( r.name ) { hideFlags = HideFlags.HideAndDontSave , layer = Layer };
                go.transform.SetParent( root.transform , false );
                go.transform.SetPositionAndRotation( r.transform.position , r.transform.rotation );
                go.transform.localScale = r.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = m;
            }
            Physics.SyncTransforms();
            var cols = root.GetComponentsInChildren<MeshCollider>();
            var bounds = cols[0].bounds;
            foreach (var c in cols) bounds.Encapsulate( c.bounds );
            float reach = bounds.size.magnitude;
            var query = new QueryParameters( 1 << Layer , false , QueryTriggerInteraction.Ignore , true );

            // which of these points ( each off a face with this normal ) are buried
            bool[] Buried( List<Vector3> pts , List<Vector3> normals )
            {
                var result = new bool[pts.Count];
                const int Chunk = 2000000;
                var cmds = new List<RaycastCommand>();
                var owner = new List<int>();
                int start = 0;
                while ( start < pts.Count ) {
                    cmds.Clear(); owner.Clear();
                    int end = start;
                    for ( ; end < pts.Count && cmds.Count < Chunk; end++ )
                        foreach (var d in dirs)
                            if ( Vector3.Dot( d , normals[end] ) > .1f ) { cmds.Add( new RaycastCommand( pts[end] , d , query , reach ) ); owner.Add( end ); }

                    var c = new Unity.Collections.NativeArray<RaycastCommand>( cmds.ToArray() , Unity.Collections.Allocator.TempJob );
                    var h = new Unity.Collections.NativeArray<RaycastHit>( cmds.Count , Unity.Collections.Allocator.TempJob );
                    RaycastCommand.ScheduleBatch( c , h , 64 , 1 ).Complete();
                    rays += cmds.Count;

                    var total = new int[end - start]; var back = new int[end - start]; var miss = new int[end - start];
                    for ( int i = 0; i < cmds.Count; i++ ) {
                        int k = owner[i] - start;
                        total[k]++;
                        var n = h[i].normal;
                        if ( n.sqrMagnitude < 1e-6f ) miss[k]++;
                        else if ( Vector3.Dot( n , cmds[i].direction ) > 0 ) back[k]++;
                    }
                    for ( int k = 0; k < end - start; k++ ) result[start + k] = total[k] > 0 && miss[k] == 0 && back[k] >= Back * total[k];
                    c.Dispose(); h.Dispose();
                    start = end;
                }
                return result;
            }

            foreach (var group in renderers.GroupBy( r => r.bake )) {
                var mesh = Load( group.Key , from );
                if ( mesh == null ) continue;
                var v = mesh.vertices;
                var t = mesh.triangles;
                int n = t.Length / 3;
                var buried = Enumerable.Repeat( true , n ).ToArray(); // till a copy shows it
                var idx = new List<int>(); var pts = new List<Vector3>(); var nrm = new List<Vector3>();

                foreach (var r in group) {
                    var M = r.transform.localToWorldMatrix;
                    for ( int sample = 0; sample < 4; sample++ ) { // middle , then near each corner
                        idx.Clear(); pts.Clear(); nrm.Clear();
                        for ( int i = 0; i < n; i++ ) {
                            if ( !buried[i] ) continue;
                            Vector3 a = M.MultiplyPoint3x4( v[t[i * 3]] ), b = M.MultiplyPoint3x4( v[t[i * 3 + 1]] ), c = M.MultiplyPoint3x4( v[t[i * 3 + 2]] );
                            var normal = Vector3.Cross( b - a , c - a );
                            if ( normal.sqrMagnitude < 1e-12f ) continue; // flat : goes if its neighbours do
                            normal.Normalize();
                            Vector3 mid = ( a + b + c ) / 3;
                            Vector3 p = sample == 0 ? mid : Vector3.Lerp( mid , sample == 1 ? a : sample == 2 ? b : c , .8f );
                            idx.Add( i ); pts.Add( p + normal * Eps ); nrm.Add( normal );
                        }
                        if ( idx.Count == 0 ) break;
                        var res = Buried( pts , nrm );
                        for ( int k = 0; k < idx.Count; k++ ) if ( !res[k] ) buried[idx[k]] = false;
                    }
                }

                // keep the rest
                var keepT = new List<int>();
                for ( int i = 0; i < n; i++ ) if ( !buried[i] ) { keepT.Add( t[i * 3] ); keepT.Add( t[i * 3 + 1] ); keepT.Add( t[i * 3 + 2] ); }
                var remap = new Dictionary<int , int>(); var keepV = new List<Vector3>();
                for ( int i = 0; i < keepT.Count; i++ ) {
                    if ( !remap.TryGetValue( keepT[i] , out int j ) ) { j = keepV.Count; remap[keepT[i]] = j; keepV.Add( v[keepT[i]] ); }
                    keepT[i] = j;
                }
                var outMesh = new Mesh { name = group.Key.name + " collision " + to };
                QuillGPUCollision.Write( outMesh , keepV , keepT );
                Save( outMesh , group.Key , to );
                before += n; after += keepT.Count / 3;
                log?.Invoke( $"{group.Key.name} {n:N0} -> {keepT.Count / 3:N0} ( {rays:N0} rays so far , {( System.DateTime.Now - t0 ).TotalSeconds:0}s )" );
            }
        } finally {
            Object.DestroyImmediate( root );
            AssetDatabase.SaveAssets();
        }
        return $"{from} -> {to} : {before:N0} -> {after:N0} triangles ( {100.0 * ( before - after ) / Mathf.Max( 1 , before ):0}% buried ) , {rays:N0} rays , {( System.DateTime.Now - t0 ).TotalSeconds:0}s";
    }

    // how close the swap's GPU collision ( as it is now ) lands to the original's : the same rays at both , first hit each
    // ( a grid straight down over it all + random rays in from round it ) . gpu - original distance : + = the GPU one is deeper
    public static string Score( QuillGPUSwap swap , int grid = 120 , int random = 4000 , string reference = null )
    {
        var src = swap.original;
        var gpuCols = swap.GetComponentsInChildren<MeshCollider>( true ).Where( c => c.enabled && c.sharedMesh != null ).ToArray();
        if ( src == null || gpuCols.Length == 0 ) return "nothing to compare";

        // set again : after a script reload the editor's colliders can sit empty till they're touched
        foreach (var c in gpuCols) { var m = c.sharedMesh; c.sharedMesh = null; c.sharedMesh = m; }
        Physics.SyncTransforms();

        var bounds = gpuCols[0].bounds;
        foreach (var c in gpuCols) bounds.Encapsulate( c.bounds );
        long tris = gpuCols.Sum( c => QuillGPUCollision.Triangles( c.sharedMesh ) );

        // against another version instead of the original : its meshes on stand-in colliders where the renderers are
        GameObject refRoot = null;
        if ( !string.IsNullOrEmpty( reference ) ) {
            refRoot = new GameObject( "collision reference" ) { hideFlags = HideFlags.HideAndDontSave };
            foreach (var r in swap.GetComponentsInChildren<QuillGPURenderer>( true )) {
                var m = r.bake != null ? Load( r.bake , reference ) : null;
                if ( m == null || !r.isActiveAndEnabled ) continue;
                var go = new GameObject( r.name ) { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent( refRoot.transform , false );
                go.transform.SetPositionAndRotation( r.transform.position , r.transform.rotation );
                go.transform.localScale = r.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = m;
            }
            src = refRoot.transform;
        }

        bool wasActive = src.gameObject.activeSelf;
        var cols = src.GetComponentsInChildren<Collider>( true );
        var was = cols.Select( c => c.enabled ).ToArray();
        var diffs = new List<float>();
        int both = 0, holes = 0, extra = 0;
        double gpuMs = 0;
        try {
            src.gameObject.SetActive( true );
            foreach (var c in cols) c.enabled = true;
            Physics.SyncTransforms();

            void Ray( Vector3 o , Vector3 d , float len )
            {
                float gd = float.MaxValue, od = float.MaxValue;
                foreach (var h in Physics.RaycastAll( o , d , len )) {
                    if ( h.collider.transform.IsChildOf( swap.transform ) ) gd = Mathf.Min( gd , h.distance );
                    else if ( h.collider is MeshCollider && h.collider.transform.IsChildOf( src ) ) od = Mathf.Min( od , h.distance ); // ( not boxes like "Cover" : no strokes for those )
                }
                bool g = gd < float.MaxValue, og = od < float.MaxValue;
                if ( g && og ) { both++; diffs.Add( gd - od ); } else if ( og ) holes++; else if ( g ) extra++;
            }

            var b = bounds;
            for ( int x = 0; x < grid; x++ )
                for ( int z = 0; z < grid; z++ )
                    Ray( new Vector3( Mathf.Lerp( b.min.x , b.max.x , ( x + .5f ) / grid ) , b.max.y + 10 , Mathf.Lerp( b.min.z , b.max.z , ( z + .5f ) / grid ) ) , Vector3.down , b.size.y + 20 );

            var rnd = new System.Random( 7 );
            float R = b.extents.magnitude * 1.2f;
            Vector3 Rand() => new Vector3( (float)rnd.NextDouble() * 2 - 1 , (float)rnd.NextDouble() * 2 - 1 , (float)rnd.NextDouble() * 2 - 1 );
            var rays = new List<(Vector3, Vector3)>();
            for ( int i = 0; i < random; i++ ) {
                Vector3 o = b.center + Rand().normalized * R;
                Vector3 at = b.center + Vector3.Scale( Rand() , b.extents * .6f );
                rays.Add( ( o , ( at - o ).normalized ) );
                Ray( o , ( at - o ).normalized , R * 2 );
            }

            // query cost : the GPU collision alone , plain raycasts
            foreach (var c in cols) c.enabled = false;
            Physics.SyncTransforms();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var (o , d) in rays) Physics.Raycast( o , d , R * 2 );
            gpuMs = sw.Elapsed.TotalMilliseconds;
        } finally {
            for ( int i = 0; i < cols.Length; i++ ) cols[i].enabled = was[i];
            src.gameObject.SetActive( wasActive );
            if ( refRoot != null ) Object.DestroyImmediate( refRoot );
            Physics.SyncTransforms();
        }

        if ( diffs.Count == 0 ) return "no rays hit both";
        var abs = diffs.Select( Mathf.Abs ).OrderBy( d => d ).ToList();
        diffs.Sort();
        float P( List<float> l , float p ) => l[Mathf.Clamp( (int)( p * l.Count ) , 0 , l.Count - 1 )];
        string Within( float m ) => ( 100f * abs.Count( d => d <= m ) / abs.Count ).ToString( "0" ) + "%";
        return $"tris {tris:N0} | rays both {both} , holes ( original only ) {holes} , extra ( gpu only ) {extra} | " +
               $"|off| median {P( abs , .5f ):0.00} p75 {P( abs , .75f ):0.00} p90 {P( abs , .9f ):0.00} m | " +
               $"within .25m {Within( .25f )} .5m {Within( .5f )} 1m {Within( 1 )} 2m {Within( 2 )} | " +
               $"signed p10 {P( diffs , .1f ):0.00} median {P( diffs , .5f ):0.00} p90 {P( diffs , .9f ):0.00} | {random} raycasts {gpuMs:0.0} ms";
    }
}

[CustomEditor( typeof( QuillGPUSwap ) )]
public class QuillGPUSwapEditor : Editor
{
    string[] versions, labels;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var swap = (QuillGPUSwap)target;
        // ( again when a version's been added or deleted )
        if ( versions == null || Event.current.type == EventType.Layout && QuillGPUCollisionVersions.Versions( swap ).Length != versions.Length ) {
            var tris = QuillGPUCollisionVersions.Versions( swap ).ToDictionary( v => v , v => QuillGPUCollisionVersions.Triangles( swap , v ) );
            versions = tris.Keys.OrderByDescending( v => tris[v] ).ToArray(); // most triangles first
            string Tris( long n ) => "   ( " + ( n / 1e6 ).ToString( "0.00" ) + "M tris )";
            labels = new[] { "Each bake's own" + Tris( QuillGPUCollisionVersions.Triangles( swap , "" ) ) }.Concat( versions.Select( v => v + Tris( tris[v] ) ) ).ToArray();
        }

        EditorGUILayout.Space();
        int pick = string.IsNullOrEmpty( swap.collisionVersion ) ? 0 : System.Array.IndexOf( versions , swap.collisionVersion ) + 1;
        int now = EditorGUILayout.Popup( new GUIContent( "Collision version" , "Flip every renderer under this to a collision version" ) , Mathf.Max( 0 , pick ) , labels );
        if ( now != pick ) QuillGPUCollisionVersions.Use( swap , now == 0 ? "" : versions[now - 1] );
        if ( GUILayout.Button( "Refresh versions" ) ) versions = null;
        if ( GUILayout.Button( "Clear other bakes" ) ) {
            var others = QuillGPUCollisionVersions.Others( swap , swap.collisionVersion );
            string keeping = string.IsNullOrEmpty( swap.collisionVersion ) ? "each bake's own" : swap.collisionVersion;
            if ( others.Length == 0 ) EditorUtility.DisplayDialog( "Clear other bakes" , "Nothing but " + keeping + " to clear." , "OK" );
            else if ( EditorUtility.DisplayDialog( "Clear other bakes" , "Delete these collision versions ( keeping " + keeping + " ) ?\n\n" +
                                                   string.Join( "\n" , others.Select( Path.GetFileName ) ) , "Delete" , "Cancel" ) ) {
                QuillGPUCollisionVersions.ClearOthers( swap , swap.collisionVersion );
                versions = null;
            }
        }
        if ( GUILayout.Button( "Score this collision vs the original ( console )" ) )
            Debug.Log( "[QuillGPU collision] " + ( string.IsNullOrEmpty( swap.collisionVersion ) ? "each bake's own" : swap.collisionVersion ) + " : " + QuillGPUCollisionVersions.Score( swap ) , swap );
    }
}
