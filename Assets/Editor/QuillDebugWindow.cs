using System.Linq;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine;

/*

    Quill Debug : a "Quill" button on the Scene view toolbar ( Scene view ⋮ menu → Overlays → Quill Debug ),
    click it for a window of what every quill renderer in the open scenes is drawing :

        strokes in the painting , stroke pieces / chunks / triangles drawn for the last camera ,
        how many chunks sit at each LOD , and the CPU ms to pick LODs + submit ( and to build )

    GPU time is the whole frame's ( per renderer GPU ms comes with the GPU quill renderer ).
    Every camera picks its own LODs : the Camera dropdown says whose numbers you're seeing ( Scene view by default ).

*/
[Overlay( typeof( SceneView ) , "Quill Debug" )]
public class QuillDebugOverlay : ToolbarOverlay
{
    QuillDebugOverlay() : base( QuillDebugButton.id ) { }
}

// opens / closes the window ( green while it's open ) : its Scene view drawing ( BVH , collision .. ) comes and goes with it ,
// the toggles inside are remembered
[EditorToolbarElement( id , typeof( SceneView ) )]
class QuillDebugButton : EditorToolbarToggle
{
    public const string id = "QuillDebug/Open";
    static readonly Color green = new Color( .25f , .6f , .3f );

    public QuillDebugButton()
    {
        text = "Quill";
        tooltip = "Quill Debug : strokes drawn , LODs , render times ( click again to close )";
        UnityEngine.UIElements.INotifyValueChangedExtensions.RegisterValueChangedCallback( this , e => { if ( e.newValue ) QuillDebugWindow.Open(); else QuillDebugWindow.CloseAll(); } );
        QuillDebugWindow.openChanged += Sync;
        RegisterCallback<UnityEngine.UIElements.DetachFromPanelEvent>( _ => QuillDebugWindow.openChanged -= Sync );
        Sync();
    }

    // follow the window ( it's also closed with its own X )
    void Sync()
    {
        bool open = EditorWindow.HasOpenInstances<QuillDebugWindow>();
        SetValueWithoutNotify( open );
        style.backgroundColor = open ? green : new UnityEngine.UIElements.StyleColor( UnityEngine.UIElements.StyleKeyword.Null );
    }
}

public class QuillDebugWindow : EditorWindow
{
    public static event System.Action openChanged;

    public static void Open()
    {
        GetWindow<QuillDebugWindow>( "Quill Debug" ).Show();
    }

    public static void CloseAll()
    {
        foreach (var w in Resources.FindObjectsOfTypeAll<QuillDebugWindow>()) w.Close();
    }

    CurveOptimizedRenderer[] renderers = new CurveOptimizedRenderer[0];
    QuillGPURenderer[] gpuRenderers = new QuillGPURenderer[0];
    Camera[] cameras = new Camera[0]; // every camera that drew a quill renderer in the last couple of seconds
    Camera cam;                       // whose numbers we show
    Vector2 scroll;
    double nextRefresh;
    readonly FrameTiming[] timings = new FrameTiming[1];
    float gpuMs, cpuMs;

    static bool drawChunks
    {
        get => EditorPrefs.GetBool( "QuillDebug.DrawChunks" , true );
        set => EditorPrefs.SetBool( "QuillDebug.DrawChunks" , value );
    }

    static bool drawBvh
    {
        get => EditorPrefs.GetBool( "QuillDebug.DrawBvh" , true );
        set => EditorPrefs.SetBool( "QuillDebug.DrawBvh" , value );
    }

    static bool drawCollision
    {
        get => EditorPrefs.GetBool( "QuillDebug.DrawCollision" , false );
        set => EditorPrefs.SetBool( "QuillDebug.DrawCollision" , value );
    }

    static bool showFade
    {
        get => EditorPrefs.GetBool( "QuillDebug.ShowFade" , false );
        set => EditorPrefs.SetBool( "QuillDebug.ShowFade" , value );
    }

    // -1 = segments ( each stroke piece's own box ) , 0 = clusters , up to the root
    static int bvhLevel
    {
        get => EditorPrefs.GetInt( "QuillDebug.BvhLevel" , 0 );
        set => EditorPrefs.SetInt( "QuillDebug.BvhLevel" , value );
    }

    void OnEnable()
    {
        EditorApplication.update += Tick;
        SceneView.duringSceneGui += DrawBvh;
        SceneView.duringSceneGui += DrawCollision;
        CurveOptimizedRenderer.debugDrawChunks = drawChunks;
        Shader.SetGlobalFloat( "_QuillFadeDebug" , showFade ? 1 : 0 );
        EditorApplication.delayCall += () => openChanged?.Invoke(); // ( after it counts as open )
        SceneView.RepaintAll();
    }

    void OnDisable()
    {
        EditorApplication.update -= Tick;
        SceneView.duringSceneGui -= DrawBvh;
        SceneView.duringSceneGui -= DrawCollision;
        CurveOptimizedRenderer.debugDrawChunks = false;
        Shader.SetGlobalFloat( "_QuillFadeDebug" , 0 );
        SceneView.RepaintAll();
        EditorApplication.delayCall += () => openChanged?.Invoke(); // ( after it's gone )
    }

    // 4 times a second : find the renderers , read the frame timings , repaint
    void Tick()
    {
        if ( EditorApplication.timeSinceStartup < nextRefresh ) return;
        nextRefresh = EditorApplication.timeSinceStartup + .25;

        renderers = FindObjectsByType<CurveOptimizedRenderer>( FindObjectsInactive.Include , FindObjectsSortMode.None )
                    .OrderBy( r => r.name ).ToArray();

        gpuRenderers = FindObjectsByType<QuillGPURenderer>( FindObjectsInactive.Include , FindObjectsSortMode.None )
                       .OrderBy( r => r.name ).ToArray();

        double now = Time.realtimeSinceStartupAsDouble;
        cameras = renderers.Where( r => r != null )
                           .SelectMany( r => r.cameraStats.Where( kv => kv.Key != null && now - kv.Value.time < 2 ).Select( kv => kv.Key ) )
                           .Concat( gpuRenderers.Where( r => r != null )
                                    .SelectMany( r => r.cameraStats.Where( kv => kv.Key != null && now - kv.Value.time < 2 ).Select( kv => kv.Key ) ) )
                           .Distinct()
                           .OrderBy( c => c.cameraType == CameraType.SceneView ? 0 : 1 ).ThenBy( c => c.name )
                           .ToArray();

        // keep the pick while it's still drawing , else the Scene view ( first )
        if ( cam == null || !cameras.Contains( cam ) ) cam = cameras.FirstOrDefault();

        FrameTimingManager.CaptureFrameTimings();
        if ( FrameTimingManager.GetLatestTimings( 1 , timings ) > 0 ) {
            gpuMs = (float)timings[0].gpuFrameTime;
            cpuMs = (float)timings[0].cpuFrameTime;
        }

        Repaint();
    }

    void OnGUI()
    {
        // totals over every renderer that's on
        int strokes = 0, pieces = 0, chunks = 0, tris = 0, fullTris = 0;
        float drawMs = 0;
        bool piecesKnown = true;

        foreach (var r in renderers) {
            if ( r == null || !r.isActiveAndEnabled ) continue;
            strokes += r.quill != null ? r.quill.StrokeCount : 0;
            fullTris += r.fullResTriangles;
            if ( !Stats( r , out var s ) ) continue;
            if ( s.strokePieces < 0 ) piecesKnown = false; else pieces += s.strokePieces;
            chunks += s.chunks;
            tris += s.triangles;
            drawMs += s.ms;
        }

        // the gpu renderers too : segments count as stroke pieces
        foreach (var r in gpuRenderers) {
            if ( r == null || !r.isActiveAndEnabled || r.bake == null ) continue;
            strokes += r.bake.strokeCount;
            fullTris += r.capacity / 3;
            if ( !Stats( r , out var s ) ) continue;
            pieces += s.segments;
            tris += s.indices / 3;
            drawMs += s.ms;
        }

        int pick = System.Array.IndexOf( cameras , cam );
        int newPick = EditorGUILayout.Popup( "Camera" , Mathf.Max( 0 , pick ) , cameras.Select( CameraLabel ).ToArray() );
        if ( newPick != pick && newPick < cameras.Length ) cam = cameras[newPick];

        bool draw = EditorGUILayout.Toggle( new GUIContent( "Draw chunks" , "Every renderer's chunk boxes in the Scene view , green = full res -> red = lowest LOD" ) , drawChunks );
        if ( draw != drawChunks ) {
            drawChunks = draw;
            CurveOptimizedRenderer.debugDrawChunks = draw;
            SceneView.RepaintAll();
        }

        int levels = gpuRenderers.Where( r => r != null && r.bake != null ).Select( r => r.bake.LevelCount ).DefaultIfEmpty( 0 ).Max();
        bool bvh = EditorGUILayout.Toggle( new GUIContent( "Draw BVH" , "Quill GPU renderers' boxes , coloured by how much of the Scene view they cover : " +
                                                           "white > 10% , green > 1% , yellow > the renderer's cull size , red = culled" ) , drawBvh );
        int level = bvhLevel;
        if ( bvh && levels > 0 ) {
            level = EditorGUILayout.IntSlider( new GUIContent( "BVH level" , "-1 = every segment ( stroke piece ) , 0 = clusters , higher = bigger boxes up to the root" ) ,
                                               Mathf.Clamp( bvhLevel , -1 , levels - 1 ) , -1 , levels - 1 );
            EditorGUILayout.LabelField( " " , level < 0 ? "segments ( each stroke piece , nearest 6000 )" : level == 0 ? "clusters ( 64 segments each )" : level == levels - 1 ? "root" : "bvh level " + level , EditorStyles.miniLabel );
        }
        if ( bvh != drawBvh || level != bvhLevel ) {
            drawBvh = bvh;
            bvhLevel = level;
            SceneView.RepaintAll();
        }

        bool col = EditorGUILayout.Toggle( new GUIContent( "Draw collision" , "Quill GPU renderers' MeshColliders in the Scene view : orange fill + wire" ) , drawCollision );
        if ( col ) {
            int colTris = gpuRenderers.Where( r => r != null && r.isActiveAndEnabled )
                                      .Select( r => r.GetComponent<MeshCollider>() )
                                      .Where( m => m != null && m.enabled && m.sharedMesh != null )
                                      .Sum( m => (int)QuillGPUCollision.Triangles( m.sharedMesh ) );
            EditorGUILayout.LabelField( " " , colTris.ToString( "N0" ) + " collision triangles" , EditorStyles.miniLabel );
        }
        if ( col != drawCollision ) {
            drawCollision = col;
            SceneView.RepaintAll();
        }

        bool fade = EditorGUILayout.Toggle( new GUIContent( "Show fade band" , "Quill GPU strokes dithering in / out tint magenta ( more faded = more magenta ) . " +
                                                            "Materials with Shaders/Chunks/QuillGPUFade.cginc's QuillFadeTint : CanyonTempleShader . Band width : each renderer's Fade Band" ) , showFade );
        if ( fade != showFade ) {
            showFade = fade;
            Shader.SetGlobalFloat( "_QuillFadeDebug" , fade ? 1 : 0 );
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField( "Frame" , EditorStyles.boldLabel );
        EditorGUILayout.LabelField( "GPU" , gpuMs > 0 ? gpuMs.ToString( "0.00" ) + " ms" : "n/a ( Frame Timing Stats off / not supported )" );
        EditorGUILayout.LabelField( "CPU" , cpuMs > 0 ? cpuMs.ToString( "0.00" ) + " ms" : "n/a" );

        EditorGUILayout.Space();
        EditorGUILayout.LabelField( "All quill renderers" , EditorStyles.boldLabel );
        EditorGUILayout.LabelField( "Strokes in paintings" , strokes.ToString( "N0" ) );
        EditorGUILayout.LabelField( "Stroke pieces drawn" , piecesKnown ? pieces.ToString( "N0" ) : pieces.ToString( "N0" ) + " + ? ( old bake : bake again )" );
        EditorGUILayout.LabelField( "Chunks drawn" , chunks.ToString( "N0" ) );
        EditorGUILayout.LabelField( "Triangles drawn" , $"{tris:N0} of {fullTris:N0} full res ( {Percent( tris , fullTris )} )" );
        EditorGUILayout.LabelField( "CPU draw" , drawMs.ToString( "0.000" ) + " ms" );

        EditorGUILayout.Space();
        EditorGUILayout.LabelField( "Each renderer" , EditorStyles.boldLabel );

        if ( renderers.Length == 0 ) {
            EditorGUILayout.HelpBox( "No CurveOptimizedRenderer in the open scenes" , MessageType.Info );
        }

        scroll = EditorGUILayout.BeginScrollView( scroll );

        foreach (var r in renderers) {
            if ( r == null ) continue;
            DrawRenderer( r );
        }

        foreach (var r in gpuRenderers) {
            if ( r == null ) continue;
            DrawGpuRenderer( r );
        }

        EditorGUILayout.EndScrollView();
    }

    void DrawRenderer( CurveOptimizedRenderer r )
    {
        bool on = r.isActiveAndEnabled;

        EditorGUILayout.BeginVertical( EditorStyles.helpBox );
        EditorGUILayout.BeginHorizontal();

        if ( GUILayout.Button( r.name , EditorStyles.boldLabel ) ) {
            Selection.activeObject = r;
            EditorGUIUtility.PingObject( r );
        }

        bool drew = Stats( r , out var s );

        GUILayout.FlexibleSpace();
        GUILayout.Label( !on ? "off" : drew ? r.lodMetric.ToString() : "not drawn for this camera" , EditorStyles.miniLabel );
        using ( new EditorGUI.DisabledScope( !on || r.baked != null ) ) {
            if ( GUILayout.Button( new GUIContent( "Rebuild" , r.baked != null ? "Drawing a bake : Bake again on the renderer instead" : "Re-cut the chunks + LOD meshes from the strokes" ) , EditorStyles.miniButton , GUILayout.Width( 60 ) ) ) {
                r.Rebuild();
                SceneView.RepaintAll();
            }
        }
        EditorGUILayout.EndHorizontal();

        if ( on ) {
            string src = r.quill != null ? r.quill.name + " , " + r.quill.StrokeCount.ToString( "N0" ) + " strokes" : r.source.ToString();
            EditorGUILayout.LabelField( "Source" , src + ( r.baked != null ? " ( baked )" : "" ) );
            EditorGUILayout.LabelField( "Last build" , r.baked != null ? r.buildMs.ToString( "0.0" ) + " ms ( loaded bake )" : r.buildMs.ToString( "0.0" ) + " ms" );
        }

        if ( on && drew ) {
            string pieces = s.strokePieces < 0 ? "? ( old bake : bake again )"
                          : $"{s.strokePieces:N0} of {r.fullResStrokePieces:N0} ( {Percent( s.strokePieces , r.fullResStrokePieces )} )";
            EditorGUILayout.LabelField( "Stroke pieces drawn" , pieces );
            EditorGUILayout.LabelField( "Chunks drawn" , $"{s.chunks:N0} of {r.chunkCount:N0}" );
            EditorGUILayout.LabelField( "Triangles drawn" , $"{s.triangles:N0} of {r.fullResTriangles:N0} ( {Percent( s.triangles , r.fullResTriangles )} )" );
            EditorGUILayout.LabelField( "Chunks per LOD" , s.perLod.Length == 0 ? "-" : string.Join( "  " , s.perLod.Select( ( n , i ) => $"L{i}:{n}" ) ) );
            EditorGUILayout.LabelField( "CPU draw" , s.ms.ToString( "0.000" ) + " ms" );
        }

        EditorGUILayout.EndVertical();
    }

    void DrawGpuRenderer( QuillGPURenderer r )
    {
        bool on = r.isActiveAndEnabled;
        var b = r.bake;

        EditorGUILayout.BeginVertical( EditorStyles.helpBox );
        EditorGUILayout.BeginHorizontal();

        if ( GUILayout.Button( r.name + "  ( GPU )" , EditorStyles.boldLabel ) ) {
            Selection.activeObject = r;
            EditorGUIUtility.PingObject( r );
        }

        GUILayout.FlexibleSpace();
        if ( GUILayout.Button( new GUIContent( "Bake" , "Cut the strokes into segments / clusters / bvh again with the renderer's Bake settings" ) , EditorStyles.miniButton , GUILayout.Width( 50 ) ) ) {
            r.Bake();
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();

        if ( b == null ) {
            EditorGUILayout.HelpBox( "No bake yet : press Bake" , MessageType.Info );
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUILayout.LabelField( "Bake" , $"{b.strokeCount:N0} strokes -> {b.segmentCount:N0} segments -> {b.clusterCount:N0} clusters , {b.LevelCount} bvh levels" );
        EditorGUILayout.LabelField( "LODs" , string.Join( "  " , Enumerable.Range( 0 , b.lodCount ).Select( l => $"L{l}:{b.lodError[l] * 1000:0.#}mm/{b.lodRadial[l]}" ) ) );

        if ( on && r.vertexCount > 0 ) {
            EditorGUILayout.LabelField( "Loaded" , $"{r.vertexCount:N0} verts , {r.gpuBytes / ( 1024f * 1024f ):0.0} MB GPU , {r.loadMs:0} ms" );

            if ( cam != null && r.cameraStats.TryGetValue( cam , out var s ) && Time.realtimeSinceStartupAsDouble - s.time < 2 ) {
                int fullTris = r.capacity / 3;
                EditorGUILayout.LabelField( "Segments drawn" , $"{s.segments:N0} of {b.segmentCount:N0} ( {Percent( s.segments , b.segmentCount )} )" );
                EditorGUILayout.LabelField( "Clusters drawn" , $"{s.clusters:N0} of {b.clusterCount:N0}" );
                EditorGUILayout.LabelField( "Triangles drawn" , $"{s.indices / 3:N0} of {fullTris:N0} full res ( {Percent( s.indices / 3 , fullTris )} )" );
                EditorGUILayout.LabelField( "Mesh draws" , $"{r.limit / 3:N0} triangles ( room to grow , the rest are empty )" + ( s.overflow > 0 ? $" , {s.overflow / 3:N0} didn't fit" : "" ) );
                EditorGUILayout.LabelField( "CPU" , s.ms.ToString( "0.000" ) + " ms ( dispatch + draw )" );
            } else {
                EditorGUILayout.LabelField( "Not drawn for this camera" );
            }
        } else if ( !on ) {
            EditorGUILayout.LabelField( "off" );
        }

        EditorGUILayout.EndVertical();
    }

    // Quill GPU renderers' bvh / clusters / segments in the Scene view , coloured by how much of that view they cover
    static readonly Color[] bucketColors = { Color.white , new Color( .3f , 1 , .4f ) , new Color( 1 , .85f , .2f ) , new Color( 1 , .25f , .2f , .6f ) };
    readonly System.Collections.Generic.List<Vector3>[] bucketLines = { new() , new() , new() , new() };

    void DrawBvh( SceneView sv )
    {
        if ( !drawBvh || Event.current.type != EventType.Repaint ) return;
        var c = sv.camera;
        float viewPerMeter = c.orthographic ? 0 : 2 * Mathf.Tan( c.fieldOfView * .5f * Mathf.Deg2Rad );
        var planes = GeometryUtility.CalculateFrustumPlanes( c );

        foreach (var r in gpuRenderers) {
            if ( r == null || !r.isActiveAndEnabled || r.bake == null || r.bake.LevelCount == 0 ) continue;
            var b = r.bake;
            var m = r.transform.localToWorldMatrix;
            float scale = r.transform.lossyScale.x;
            foreach (var l in bucketLines) l.Clear();

            void Box( Vector3 center , Vector3 extents , float size )
            {
                Vector3 wc = m.MultiplyPoint3x4( center );
                float rad = extents.magnitude * scale;
                float d = Mathf.Max( 1e-4f , Vector3.Distance( wc , c.transform.position ) - rad );
                float frac = size * scale / ( viewPerMeter > 0 ? d * viewPerMeter : c.orthographicSize * 2 );
                int bucket = frac > .1f ? 0 : frac > .01f ? 1 : frac >= r.cullPercent / 100 ? 2 : 3;
                AddBox( bucketLines[bucket] , m , center , extents );
            }

            int level = Mathf.Clamp( bvhLevel , -1 , b.LevelCount - 1 );

            if ( level < 0 ) {
                // each segment : the nearest few thousand in view ( more is too slow to draw )
                var segs = b.Segments();
                var camLocal = r.transform.InverseTransformPoint( c.transform.position );
                foreach (int i in Enumerable.Range( 0 , segs.Length )
                                            .Where( i => GeometryUtility.TestPlanesAABB( planes , new Bounds( m.MultiplyPoint3x4( segs[i].center ) , segs[i].extents * 2 * scale ) ) )
                                            .OrderBy( i => ( segs[i].center - camLocal ).sqrMagnitude ).Take( 6000 )) {
                    Box( segs[i].center , segs[i].extents , segs[i].strokeSize );
                }
            } else {
                // nodes : their size on screen is their box's ( the biggest stroke for clusters )
                var clusters = level == 0 ? b.Clusters() : null;
                for ( int i = b.levelStarts[level]; i < b.levelStarts[level + 1]; i++ ) {
                    var n = b.nodes[i];
                    float size = clusters != null ? clusters[i].maxStrokeSize : n.extents.magnitude * 2;
                    Box( n.center , n.extents , size );
                }
            }

            for ( int k = 0; k < bucketLines.Length; k++ ) {
                if ( bucketLines[k].Count == 0 ) continue;
                Handles.color = bucketColors[k];
                Handles.DrawLines( bucketLines[k].ToArray() );
            }
        }
    }

    // Quill GPU renderers' MeshColliders : a see-through fill + wireframe , drawn straight from the collider's mesh
    static Material collisionMat;

    void DrawCollision( SceneView sv )
    {
        if ( !drawCollision || Event.current.type != EventType.Repaint ) return;
        if ( collisionMat == null ) {
            collisionMat = new Material( Shader.Find( "Hidden/Internal-Colored" ) ) { hideFlags = HideFlags.HideAndDontSave };
            collisionMat.SetInt( "_SrcBlend" , (int)UnityEngine.Rendering.BlendMode.SrcAlpha );
            collisionMat.SetInt( "_DstBlend" , (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha );
            collisionMat.SetInt( "_Cull" , (int)UnityEngine.Rendering.CullMode.Back );
            collisionMat.SetInt( "_ZWrite" , 0 );
            collisionMat.SetInt( "_ZTest" , (int)UnityEngine.Rendering.CompareFunction.LessEqual );
        }

        foreach (var r in gpuRenderers) {
            if ( r == null || !r.isActiveAndEnabled ) continue;
            var mc = r.GetComponent<MeshCollider>();
            if ( mc == null || !mc.enabled || mc.sharedMesh == null ) continue;
            var m = mc.transform.localToWorldMatrix;

            collisionMat.SetColor( "_Color" , new Color( 1 , .5f , .1f , .25f ) );
            collisionMat.SetPass( 0 );
            Graphics.DrawMeshNow( mc.sharedMesh , m );

            collisionMat.SetColor( "_Color" , new Color( 1 , .7f , .2f , .6f ) );
            collisionMat.SetPass( 0 );
            GL.wireframe = true;
            Graphics.DrawMeshNow( mc.sharedMesh , m );
            GL.wireframe = false;
        }
    }

    static void AddBox( System.Collections.Generic.List<Vector3> lines , Matrix4x4 m , Vector3 c , Vector3 e )
    {
        Vector3 P( float x , float y , float z ) => m.MultiplyPoint3x4( c + Vector3.Scale( e , new Vector3( x , y , z ) ) );
        Vector3 a = P( -1 , -1 , -1 ), b = P( 1 , -1 , -1 ), cc = P( 1 , -1 , 1 ), d = P( -1 , -1 , 1 );
        Vector3 e2 = P( -1 , 1 , -1 ), f = P( 1 , 1 , -1 ), g = P( 1 , 1 , 1 ), h = P( -1 , 1 , 1 );
        lines.AddRange( new[] { a , b , b , cc , cc , d , d , a , e2 , f , f , g , g , h , h , e2 , a , e2 , b , f , cc , g , d , h } );
    }

    // this renderer's numbers for the picked camera ( false if it didn't draw for it lately )
    bool Stats( QuillGPURenderer r , out QuillGPURenderer.CameraStats s )
    {
        s = null;
        return cam != null && r.cameraStats.TryGetValue( cam , out s ) && Time.realtimeSinceStartupAsDouble - s.time < 2;
    }

    bool Stats( CurveOptimizedRenderer r , out CurveOptimizedRenderer.CameraStats s )
    {
        s = null;
        return cam != null && r.cameraStats.TryGetValue( cam , out s ) && Time.realtimeSinceStartupAsDouble - s.time < 2;
    }

    static string CameraLabel( Camera c ) => c.cameraType == CameraType.SceneView ? "Scene view" : c.cameraType + " : " + c.name;

    static string Percent( int a , int b ) => b > 0 ? ( 100f * a / b ).ToString( "0" ) + "%" : "-";
}
