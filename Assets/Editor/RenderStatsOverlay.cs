using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

/*

    Render Stats : a panel over the Scene view ( Scene view ⋮ menu → Overlays → Render Stats ) of what the Scene camera sees

        live    : renderers in view , their materials + triangles , and the heaviest ones ( click = select ).
                  Counted from bounds , so nothing drawn straight from a script ( Graphics.DrawProcedural etc ) is in these ,
                  except Quill GPU renderers : theirs are the triangles the GPU really picked for the Scene camera
        Measure : really draws the view , and counts everything in it , scripts' draws too , listed by shader.
                  Unity only counts Game view frames , so this draws a copy of the Scene camera inside a few of those
                  ( Game view needs to be open ) with the Frame Debugger's list on. Takes a few seconds

*/
[Overlay( typeof( SceneView ) , "Render Stats" )]
public class RenderStatsOverlay : Overlay
{
    public override VisualElement CreatePanelContent() => new RenderStatsPanel( () => containerWindow as SceneView );
}

class RenderStatsPanel : VisualElement
{
    const int Heaviest = 8;

    readonly Func<SceneView> view;
    readonly Label live , measured;
    readonly VisualElement heavy , direct;
    readonly Button button;
    RenderStatsMeasure showing;

    public RenderStatsPanel( Func<SceneView> view )
    {
        this.view = view;
        style.width = 290;
        style.paddingLeft = style.paddingRight = style.paddingTop = style.paddingBottom = 4;

        Add( live = new Label() );
        Add( Title( "Heaviest in view" ) );
        Add( heavy = new VisualElement() );
        Add( button = new Button( () => RenderStatsMeasure.Start( view() ) ) { text = "Measure draw calls" , tooltip = "Counts every draw the Scene camera makes , procedural ones too ( needs the Game view open , takes a few seconds )" } );
        Add( measured = new Label() );
        measured.style.whiteSpace = WhiteSpace.Normal;
        Add( direct = new ScrollView() );
        direct.style.maxHeight = 260;

        Refresh();
        schedule.Execute( Refresh ).Every( 500 ); // ( stops by itself while the panel's hidden )
    }

    static Label Title( string text )
    {
        var l = new Label( text );
        l.style.unityFontStyleAndWeight = FontStyle.Bold;
        l.style.marginTop = 6;
        return l;
    }

    static VisualElement Row( string left , string right , Action click = null )
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        var a = new Label( left ) { tooltip = left };
        a.style.flexGrow = 1; a.style.flexShrink = 1; a.style.flexBasis = 0;
        a.style.overflow = Overflow.Hidden;
        a.style.textOverflow = TextOverflow.Ellipsis;
        row.Add( a );
        row.Add( new Label( right ) );
        if ( click != null ) row.RegisterCallback<ClickEvent>( _ => click() );
        return row;
    }

    public static string N( long n ) => n >= 1000000 ? ( n / 1e6 ).ToString( "0.00" ) + "M" : n >= 10000 ? ( n / 1e3 ).ToString( "0.0" ) + "k" : n.ToString( "N0" );

    void Refresh()
    {
        var sv = view();
        if ( sv == null || sv.camera == null ) return;

        var s = RenderStatsInView.Count( sv.camera , Heaviest );
        live.text = $"Renderers in view   {s.seen:N0} / {s.total:N0}\nQuill GPU in view   {s.quills:N0} / {s.quillTotal:N0}   ·   {N( s.quillTriangles )} tris\nMeshes / materials   {s.meshes:N0} / {s.materials:N0}\nMaterial slots   {s.slots:N0}\nTriangles   {N( s.triangles )}  ( quills too )";

        heavy.Clear();
        foreach ( var h in s.heaviest ) {
            var go = h.go;
            heavy.Add( Row( h.quill ? go.name + "  ( quill )" : go.name , N( h.triangles ) , () => { if ( go != null ) { Selection.activeGameObject = go; EditorGUIUtility.PingObject( go ); } } ) );
        }

        var m = RenderStatsMeasure.last;
        button.SetEnabled( m == null || m.done );
        if ( m == null ) return;
        if ( !m.done ) { measured.text = m.status; showing = null; direct.Clear(); return; }
        if ( showing == m ) return;
        showing = m;
        measured.text = m.status;
        direct.Clear();
        foreach ( var g in m.Groups() ) {
            direct.Add( Title( g.title + "   " + g.rows.Sum( r => r.draws ).ToString( "N0" ) + ( g.rows.Sum( r => r.draws ) == 1 ? " draw" : " draws" ) ) );
            foreach ( var r in g.rows.OrderByDescending( r => r.triangles ).Take( 40 ) ) direct.Add( Row( r.name , r.draws + ( r.triangles > 0 ? "  ·  " + N( r.triangles ) + " tris" : "" ) ) );
        }
    }
}

// the live half : every MeshRenderer / SkinnedMeshRenderer / QuillGPURenderer whose bounds are in the camera's view
static class RenderStatsInView
{
    public struct Heavy { public GameObject go; public long triangles; public bool quill; }

    public class Result
    {
        public int seen , total , quills , quillTotal , slots , meshes , materials; // ( seen + total : without the quills , the rest with )
        public long triangles , quillTriangles;
        public List<Heavy> heaviest = new List<Heavy>();
    }

    static Renderer[] all;
    static QuillGPURenderer[] allQuills;
    static double nextFind;
    static readonly Plane[] planes = new Plane[6];
    static readonly List<Material> mats = new List<Material>();
    static readonly HashSet<UnityEngine.Object> meshes = new HashSet<UnityEngine.Object>();
    static readonly HashSet<Material> materials = new HashSet<Material>();

    [InitializeOnLoadMethod]
    static void Watch() => EditorApplication.hierarchyChanged += () => nextFind = Math.Min( nextFind , EditorApplication.timeSinceStartup + 1 );

    public static Result Count( Camera cam , int heaviest )
    {
        if ( all == null || EditorApplication.timeSinceStartup > nextFind ) {
            all = UnityEngine.Object.FindObjectsByType<Renderer>( FindObjectsSortMode.None ).Where( r => r is MeshRenderer || r is SkinnedMeshRenderer ).ToArray();
            allQuills = UnityEngine.Object.FindObjectsByType<QuillGPURenderer>( FindObjectsSortMode.None );
            nextFind = EditorApplication.timeSinceStartup + 5;
        }

        var result = new Result();
        meshes.Clear();
        materials.Clear();
        GeometryUtility.CalculateFrustumPlanes( cam , planes );
        int layers = cam.cullingMask & Tools.visibleLayers;
        var hiding = SceneVisibilityManager.instance;
        var seen = new List<Heavy>();

        foreach ( var r in all ) {
            if ( r == null || !r.enabled || r.forceRenderingOff ) continue;
            var go = r.gameObject;
            if ( !go.activeInHierarchy ) continue;
            result.total++;

            // isVisible : also drops LODs that aren't picked + occluded ones ( it's "any camera" , so the bounds check too )
            if ( !r.isVisible || ( layers & 1 << go.layer ) == 0 || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly ) continue;
            if ( !GeometryUtility.TestPlanesAABB( planes , r.bounds ) || hiding.IsHidden( go ) ) continue;

            Mesh mesh = null;
            if ( r is SkinnedMeshRenderer skinned ) mesh = skinned.sharedMesh;
            else if ( r.TryGetComponent( out MeshFilter f ) ) mesh = f.sharedMesh;
            if ( mesh == null ) continue;

            r.GetSharedMaterials( mats );
            int first = r is MeshRenderer mr && r.isPartOfStaticBatch ? mr.subMeshStartIndex : 0; // ( batched : the mesh is everyone's )
            long tris = 0;
            for ( int i = 0; i < mats.Count; i++ ) {
                if ( mats[i] != null ) materials.Add( mats[i] );
                int sub = Mathf.Min( first + i , mesh.subMeshCount - 1 );
                if ( sub >= 0 && mesh.GetTopology( sub ) == MeshTopology.Triangles ) tris += mesh.GetIndexCount( sub ) / 3;
            }

            result.seen++;
            result.slots += mats.Count;
            result.triangles += tris;
            meshes.Add( mesh );
            seen.Add( new Heavy { go = go , triangles = tris } );
        }

        foreach ( var q in allQuills ) {
            if ( q == null || !q.isActiveAndEnabled || q.hidden || q.bake == null || q.material == null ) continue;
            result.quillTotal++;
            // ( no eye icon check : those still draw. CanDraw : false while it's loading )
            if ( !q.CanDraw || ( layers & 1 << q.gameObject.layer ) == 0 || !GeometryUtility.TestPlanesAABB( planes , WorldBounds( q ) ) ) continue;

            // what the GPU said it picked , last time this camera drew ( LODs + strokes too small to draw are already out )
            long tris = q.cameraStats.TryGetValue( cam , out var drew ) ? Math.Max( 0 , drew.indices - drew.overflow ) / 3 : 0;

            result.quills++;
            result.quillTriangles += tris;
            result.triangles += tris;
            result.slots++;
            materials.Add( q.material );
            meshes.Add( q.shareMesh ? q.bake : q ); // ( one mesh each , or one for every copy of a bake )
            seen.Add( new Heavy { go = q.gameObject , triangles = tris , quill = true } );
        }

        result.meshes = meshes.Count;
        result.materials = materials.Count;
        result.heaviest = seen.OrderByDescending( h => h.triangles ).Take( heaviest ).ToList();
        return result;
    }

    static Bounds WorldBounds( QuillGPURenderer q )
    {
        var b = q.bake.bounds;
        var m = q.transform.localToWorldMatrix;
        Vector3 x = m.GetColumn( 0 ) * b.extents.x , y = m.GetColumn( 1 ) * b.extents.y , z = m.GetColumn( 2 ) * b.extents.z;
        var half = new Vector3( Mathf.Abs( x.x ) + Mathf.Abs( y.x ) + Mathf.Abs( z.x ) , Mathf.Abs( x.y ) + Mathf.Abs( y.y ) + Mathf.Abs( z.y ) , Mathf.Abs( x.z ) + Mathf.Abs( y.z ) + Mathf.Abs( z.z ) );
        return new Bounds( m.MultiplyPoint3x4( b.center ) , half * 2 );
    }
}

// the Measure half : see the top
class RenderStatsMeasure
{
    public class Row { public string name; public int draws; public long triangles; }
    public class Group { public string title; public List<Row> rows; }

    public static RenderStatsMeasure last;

    const string Marker = "RenderStats.SceneCopy";
    const int MaxLookedAt = 250;    // draws to ask about , one frame each
    const double MaxSeconds = 25;
    const double StuckSeconds = 4;  // no Game view frame for this long : give up

    public string status = "Measuring ...";
    public bool done;

    enum Step { Without , With , List , Look }

    struct Draw { public int index; public string type , pass; public bool effect; }

    Step step;
    Camera copy;
    RenderTexture target;
    SceneView scene;
    EditorWindow game;
    bool drawCopy , drawing , wasPaused , debugging;
    int frames , waitFrom , at;
    double started , lastFrame;
    int calls , passes , batches;
    long triangles;
    string totals = "";
    readonly List<Draw> look = new List<Draw>();
    readonly Dictionary<string , Dictionary<string , Row>> groups = new Dictionary<string , Dictionary<string , Row>>();

    // the Frame Debugger's insides ( not public )
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly Type debugger = typeof( Editor ).Assembly.GetType( "UnityEditorInternal.FrameDebuggerInternal.FrameDebuggerUtility" ) ?? Find( "UnityEditorInternal.FrameDebuggerInternal.FrameDebuggerUtility" );
    static readonly Type dataType = Find( "UnityEditorInternal.FrameDebuggerInternal.FrameDebuggerEventData" );
    static Type Find( string name ) => AppDomain.CurrentDomain.GetAssemblies().Select( a => a.GetType( name ) ).FirstOrDefault( t => t != null );
    static object Ask( string method , params object[] args ) => debugger.GetMethod( method , Any ).Invoke( null , args );
    static void Debugging( bool on ) => Ask( "SetEnabled" , on , Ask( "GetRemotePlayerGUID" ) );
    static T Get<T>( object from , string field ) => (T)from.GetType().GetField( field , Any ).GetValue( from );

    public static void Start( SceneView scene )
    {
        if ( scene == null || last != null && !last.done ) return;
        last = new RenderStatsMeasure { scene = scene };
        last.Begin();
    }

    void Begin()
    {
        if ( FrameDebugger.enabled ) { done = true; status = "Turn the Frame Debugger off first."; return; }

        wasPaused = EditorApplication.isPaused;
        if ( EditorApplication.isPlaying ) EditorApplication.isPaused = true; // ( so every frame is the same one )

        var go = new GameObject( "Render Stats scene camera copy" ) { hideFlags = HideFlags.HideAndDontSave };
        copy = go.AddComponent<Camera>();
        copy.enabled = false;
        var from = scene.camera;
        copy.CopyFrom( from );
        copy.enabled = false;
        copy.cameraType = CameraType.SceneView;
        copy.transform.SetPositionAndRotation( from.transform.position , from.transform.rotation );
        copy.cullingMask = from.cullingMask & Tools.visibleLayers;
        target = new RenderTexture( Mathf.Max( 16 , from.pixelWidth ) , Mathf.Max( 16 , from.pixelHeight ) , 24 , from.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default ) { hideFlags = HideFlags.HideAndDontSave };
        copy.targetTexture = target;

        game = EditorWindow.GetWindow( typeof( Editor ).Assembly.GetType( "UnityEditor.GameView" ) , false , null , true );
        started = lastFrame = EditorApplication.timeSinceStartup;
        Camera.onPostRender += OnPostRender;
        EditorApplication.update += Tick;
        AssemblyReloadEvents.beforeAssemblyReload += End;
        Next( Step.Without );
    }

    void End()
    {
        Camera.onPostRender -= OnPostRender;
        EditorApplication.update -= Tick;
        AssemblyReloadEvents.beforeAssemblyReload -= End;
        if ( debugging ) { debugging = false; Debugging( false ); }
        if ( copy != null ) UnityEngine.Object.DestroyImmediate( copy.gameObject );
        if ( target != null ) UnityEngine.Object.DestroyImmediate( target );
        if ( EditorApplication.isPlaying ) EditorApplication.isPaused = wasPaused;
        done = true;
        if ( scene != null ) scene.Focus(); // ( back on top , if the Game view shares its tab )
    }

    void Stop( string why ) { status = totals + why; End(); }

    void Next( Step s ) { step = s; waitFrom = frames; }

    // the first Game camera of a frame draws our copy too
    void OnPostRender( Camera cam )
    {
        if ( drawing || cam.cameraType != CameraType.Game || cam.targetTexture != null && cam != Camera.main || cam == copy ) return;
        if ( firstCam == null ) firstCam = cam;
        if ( cam != firstCam ) return;
        frames++;
        lastFrame = EditorApplication.timeSinceStartup;
        if ( !drawCopy ) return;

        drawing = true;
        try {
            using ( var cmd = new CommandBuffer { name = Marker } ) { // ( everything drawn in between is listed under its name )
                cmd.BeginSample( Marker );
                Graphics.ExecuteCommandBuffer( cmd );
                copy.Render();
                cmd.Clear();
                cmd.EndSample( Marker );
                Graphics.ExecuteCommandBuffer( cmd );
            }
        }
        finally { drawing = false; }
    }
    Camera firstCam;

    void Tick()
    {
        try { Work(); }
        catch ( Exception e ) { Debug.LogException( e ); Stop( "\nStopped : " + e.GetType().Name + " ( in the Console )" ); }
    }

    void Work()
    {
        double now = EditorApplication.timeSinceStartup;
        if ( now - lastFrame > StuckSeconds ) { Stop( "\nThe Game view isn't drawing : it needs to be open , with a camera in the scene." ); return; }

        bool ready = frames - waitFrom >= 3; // ( counts are a frame or two late )
        switch ( step ) {
            case Step.Without :
                if ( !ready ) break;
                calls = UnityStats.drawCalls; passes = UnityStats.setPassCalls; batches = UnityStats.batches; triangles = UnityStats.triangles;
                drawCopy = true;
                Next( Step.With );
                break;

            case Step.With :
                if ( !ready ) break;
                totals = $"Draw calls   {Mathf.Max( 0 , UnityStats.drawCalls - calls ):N0}\nBatches   {Mathf.Max( 0 , UnityStats.batches - batches ):N0}\nSetPass   {Mathf.Max( 0 , UnityStats.setPassCalls - passes ):N0}\n" +
                         $"Triangles   {RenderStatsPanel.N( Math.Max( 0 , UnityStats.triangles - triangles ) )}  ( with shadows + every pass )";
                debugging = true;
                Debugging( true );
                Next( Step.List );
                break;

            case Step.List :
                if ( !ready ) break;
                ReadList();
                if ( look.Count == 0 && groups.Count == 0 && !UnityEditorInternal.InternalEditorUtility.isApplicationActive && now - started < MaxSeconds ) {
                    status = totals + "\nClick on Unity to list the draws ( it only does that while it's the app in front )";
                    waitFrom = frames;
                    break;
                }
                if ( look.Count == 0 && groups.Count == 0 && frames - waitFrom < 60 ) break; // ( our copy takes some frames to show up in the list )
                if ( look.Count == 0 && groups.Count == 0 ) { Stop( "\n( Unity didn't list the draws this time : try again )" ); return; }
                if ( look.Count == 0 ) { Stop( "" ); return; }
                status = totals + "\nListing draws ...";
                LookAt( 0 );
                break;

            case Step.Look :
                var data = Activator.CreateInstance( dataType );
                bool got = frames > waitFrom && (bool)Ask( "GetFrameEventData" , look[at].index , data ) && Get<int>( data , "m_FrameEventIndex" ) == look[at].index;
                if ( !got && frames - waitFrom < 8 ) break;
                Add( look[at] , got ? data : null );
                if ( at + 1 >= look.Count ) { Stop( "" ); return; }
                if ( at + 1 >= MaxLookedAt || now - started > MaxSeconds ) {
                    int left = look.Count - at - 1;
                    for ( int i = at + 1; i < look.Count; i++ ) Add( look[i] , null );
                    Stop( $"\n( ran out of time to look at {left} of the draws : they're the ? ones )" );
                    return;
                }
                LookAt( at + 1 );
                break;
        }

        game.Repaint();
        if ( !EditorApplication.isPlaying ) EditorApplication.QueuePlayerLoopUpdate(); // ( scripts hand in their draws in Update )
    }

    void LookAt( int i )
    {
        at = i;
        debugger.GetProperty( "limit" , Any ).SetValue( null , look[i].index + 1 );
        Next( Step.Look );
    }

    // ones Unity names an object for are renderers : just counted. The rest get looked at one by one
    void ReadList()
    {
        var events = (Array)Ask( "GetFrameEvents" );
        for ( int i = 0; i < events.Length; i++ ) {
            string path = (string)Ask( "GetFrameEventInfoName" , i ) ?? "";
            if ( !path.Contains( Marker ) ) continue;
            var e = events.GetValue( i );
            string type = Get<object>( e , "m_Type" ).ToString();
            if ( type.StartsWith( "Clear" ) || type.Contains( "Resolve" ) || type.Contains( "Compute" ) || type.Contains( "RayTracing" ) || type.Contains( "BeginSubpass" ) || type.Contains( "GenerateMips" ) || type.Contains( "CopyTexture" ) ) continue;
            var owner = Get<UnityEngine.Object>( e , "m_Obj" );
            var d = new Draw { index = i , type = type , pass = path.Contains( "RenderShadowMap" ) ? "  ( shadow )" : path.Contains( "UpdateDepth" ) ? "  ( depth )" : "" ,
                               effect = path.Contains( "ImageEffects" ) || path.Contains( "RenderSkybox" ) || path.Contains( "CollectShadows" ) };
            if ( owner != null ) Count( "Renderers" , "one object each" + d.pass , 0 );
            else look.Add( d );
        }
    }

    const string QuillMesh = " (quill gpu)"; // how QuillGPURenderer names its meshes

    void Add( Draw d , object data )
    {
        // ( DrawProcedural is listed as a mesh without a mesh )
        var mesh = data != null ? Get<Mesh>( data , "m_Mesh" ) : null;
        bool quill = mesh != null && mesh.name.EndsWith( QuillMesh );
        string title = quill ? "Quill GPU"
                     : d.effect ? "Sky + image effects"
                     : d.type.Contains( "Procedural" ) || data != null && mesh == null && ( d.type == "Mesh" || d.type == "InstancedMesh" ) ? "Procedural"
                     : d.type.Contains( "Instanced" ) ? "Instanced"
                     : d.type.Contains( "Dynamic" ) || d.type.Contains( "Batch" ) ? "Batched together"
                     : "Drawn by scripts";
        if ( data == null ) { Count( title , "?" + d.pass , 0 ); return; }

        int indices = Get<int>( data , "m_IndexCount" ) , vertices = Get<int>( data , "m_VertexCount" );
        string name = Get<string>( data , "m_OriginalShaderName" );
        if ( quill ) name = mesh.name.Substring( 0 , mesh.name.Length - QuillMesh.Length ); // ( the object's name. Its triangles : with the empty ones it keeps as room to grow )
        else if ( mesh != null && !string.IsNullOrEmpty( mesh.name ) ) name += "  ·  " + mesh.name;
        long tris = ( indices > 0 ? indices : vertices ) / 3L; // ( every instance is already in there )
        Count( title , name + d.pass , tris );
    }

    void Count( string title , string name , long tris )
    {
        if ( !groups.TryGetValue( title , out var rows ) ) groups[title] = rows = new Dictionary<string , Row>();
        if ( !rows.TryGetValue( name , out var row ) ) rows[name] = row = new Row { name = name };
        row.draws++;
        row.triangles += tris;
    }

    static readonly string[] order = { "Quill GPU" , "Procedural" , "Instanced" , "Drawn by scripts" , "Batched together" , "Renderers" , "Sky + image effects" };
    public IEnumerable<Group> Groups() => order.Where( groups.ContainsKey ).Select( t => new Group { title = t , rows = groups[t].Values.ToList() } );
}
