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

[EditorToolbarElement( id , typeof( SceneView ) )]
class QuillDebugButton : EditorToolbarButton
{
    public const string id = "QuillDebug/Open";

    public QuillDebugButton()
    {
        text = "Quill";
        tooltip = "Quill Debug : strokes drawn , LODs , render times";
        clicked += QuillDebugWindow.Open;
    }
}

public class QuillDebugWindow : EditorWindow
{
    public static void Open()
    {
        GetWindow<QuillDebugWindow>( "Quill Debug" ).Show();
    }

    CurveOptimizedRenderer[] renderers = new CurveOptimizedRenderer[0];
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

    void OnEnable()
    {
        EditorApplication.update += Tick;
        CurveOptimizedRenderer.debugDrawChunks = drawChunks;
    }

    void OnDisable()
    {
        EditorApplication.update -= Tick;
        CurveOptimizedRenderer.debugDrawChunks = false;
        SceneView.RepaintAll();
    }

    // 4 times a second : find the renderers , read the frame timings , repaint
    void Tick()
    {
        if ( EditorApplication.timeSinceStartup < nextRefresh ) return;
        nextRefresh = EditorApplication.timeSinceStartup + .25;

        renderers = FindObjectsByType<CurveOptimizedRenderer>( FindObjectsInactive.Include , FindObjectsSortMode.None )
                    .OrderBy( r => r.name ).ToArray();

        double now = Time.realtimeSinceStartupAsDouble;
        cameras = renderers.Where( r => r != null )
                           .SelectMany( r => r.cameraStats.Where( kv => kv.Key != null && now - kv.Value.time < 2 ).Select( kv => kv.Key ) )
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

        int pick = System.Array.IndexOf( cameras , cam );
        int newPick = EditorGUILayout.Popup( "Camera" , Mathf.Max( 0 , pick ) , cameras.Select( CameraLabel ).ToArray() );
        if ( newPick != pick && newPick < cameras.Length ) cam = cameras[newPick];

        bool draw = EditorGUILayout.Toggle( new GUIContent( "Draw chunks" , "Every renderer's chunk boxes in the Scene view , green = full res -> red = lowest LOD" ) , drawChunks );
        if ( draw != drawChunks ) {
            drawChunks = draw;
            CurveOptimizedRenderer.debugDrawChunks = draw;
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

    // this renderer's numbers for the picked camera ( false if it didn't draw for it lately )
    bool Stats( CurveOptimizedRenderer r , out CurveOptimizedRenderer.CameraStats s )
    {
        s = null;
        return cam != null && r.cameraStats.TryGetValue( cam , out s ) && Time.realtimeSinceStartupAsDouble - s.time < 2;
    }

    static string CameraLabel( Camera c ) => c.cameraType == CameraType.SceneView ? "Scene view" : c.cameraType + " : " + c.name;

    static string Percent( int a , int b ) => b > 0 ? ( 100f * a / b ).ToString( "0" ) + "%" : "-";
}
