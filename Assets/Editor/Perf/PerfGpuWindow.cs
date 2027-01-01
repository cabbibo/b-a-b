using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ------------------------------------------------------------------------------------------------
// Bird Island / GPU Probe
//
// Stand where it gets slow , then :
//
//   Sweep ( play mode ) - REAL gpu milliseconds per shader . For each shader on screen ( or material ,
//     terrain , extra camera , camera image effect ) : measure the gpu , hide those things , measure
//     again , put them back . baseline - hidden = what that shader costs right here . Time is frozen
//     while it runs so the camera stays put . A renderer with two shaders is hidden for both , so
//     its cost shows in both rows .
//
//   Dump frame - every event the Frame Debugger sees this frame : object , shader , pass , verts ,
//     instances , render target , why it broke the batch . No timings ( Unity has none per draw ) ,
//     but it tells you exactly what a shader / object costs in draws and passes ( shadow casters ,
//     depth , forward add lights ... ) and what the image effects are doing .
//
// Both write a .csv + .md into PerfCaptures/ . For true per-draw gpu time use RenderDoc or Nsight
// Graphics on a Perf Build .
// ------------------------------------------------------------------------------------------------

public class PerfGpuWindow : EditorWindow
{
    [MenuItem( "Bird Island/Perf/GPU Probe" )]
    public static void Open()
    {
        GetWindow<PerfGpuWindow>( "GPU Probe" ).Show();
    }

    void OnEnable()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    void OnDisable()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        StopSweep( false );
        StopDump( "window closed" );
    }

    void OnPlayMode( PlayModeStateChange s )
    {
        if ( s == PlayModeStateChange.ExitingPlayMode ) { StopSweep( false ); StopDump( "left play mode" ); }
    }

    void Tick()
    {
        if ( step != Step.Idle ) SweepTick();
        if ( dumping ) DumpTick();
    }


    // ---------------------------------------------------------------- sweep

    class Group
    {
        public string kind , name;
        public readonly List<Renderer>  renderers  = new List<Renderer>();
        public readonly List<Behaviour> behaviours = new List<Behaviour>();
        public readonly SortedSet<string> objects  = new SortedSet<string>();
        public float baseMs , offMs;
        public bool  done;
        public float Saved => baseMs - offMs;
        public int   Count => renderers.Count + behaviours.Count;
    }

    enum Step { Idle , Baseline , Off }

    readonly List<Group>     groups  = new List<Group>();
    readonly List<float>     samples = new List<float>();
    readonly List<Renderer>  hiddenR = new List<Renderer>();
    readonly List<Behaviour> hiddenB = new List<Behaviour>();

    Step   step;
    int    groupIndex , warm , lastFrame;
    float  savedTimeScale = 1;
    bool   byMaterial;
    bool   freezeTime    = true;
    int    warmFrames    = 15;
    int    measureFrames = 60;
    string lastFile , status = "";
    Vector2 scroll;

    static bool DrawsOnCamera( Type t )
    {
        const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach ( var n in new[] { "OnRenderImage" , "OnPostRender" , "OnPreRender" , "OnRenderObject" } ) {
            try { if ( t.GetMethod( n , f ) != null ) return true; } catch ( AmbiguousMatchException ) { return true; }
        }
        return false;
    }

    Group NewGroup( string kind , string name )
    {
        var g = new Group { kind = kind , name = name };
        groups.Add( g );
        return g;
    }

    void Gather()
    {
        groups.Clear();

        // every visible renderer , by the shaders ( or materials ) it draws with
        var byKey = new Dictionary<string , Group>();
        foreach ( var r in Object.FindObjectsOfType<Renderer>() ) {
            if ( !r.enabled || !r.isVisible ) continue;
            foreach ( var m in r.sharedMaterials ) {
                if ( m == null || m.shader == null ) continue;
                string key = byMaterial ? m.name + "  ( " + m.shader.name + " )" : m.shader.name;
                if ( !byKey.TryGetValue( key , out var g ) ) byKey[key] = g = NewGroup( byMaterial ? "material" : "shader" , key );
                if ( g.renderers.Count == 0 || g.renderers[g.renderers.Count - 1] != r ) { g.renderers.Add( r ); g.objects.Add( r.name ); }
            }
        }

        foreach ( var t in Object.FindObjectsOfType<Terrain>() ) {
            if ( t.enabled ) NewGroup( "terrain" , t.name ).behaviours.Add( t );
        }

        // extra cameras ( depth / reflection / capture cams ) and whatever draws on a camera ( image effects )
        var main = Camera.main;
        foreach ( var cam in Camera.allCameras ) {
            if ( cam != main ) NewGroup( "camera" , cam.name ).behaviours.Add( cam );
            foreach ( var mb in cam.GetComponents<MonoBehaviour>() ) {
                if ( mb != null && mb.enabled && DrawsOnCamera( mb.GetType() ) ) {
                    NewGroup( "camera fx" , cam.name + " / " + mb.GetType().Name ).behaviours.Add( mb );
                }
            }
        }
    }

    void StartSweep()
    {
        Gather();
        if ( groups.Count == 0 ) { status = "nothing visible to sweep"; return; }
        Perf.RequestCollect();
        if ( freezeTime ) { savedTimeScale = Time.timeScale; Time.timeScale = 0; }
        groupIndex = 0;
        Begin( Step.Baseline );
    }

    void Begin( Step s )
    {
        step = s;
        samples.Clear();
        warm      = warmFrames;
        lastFrame = Perf.frameCount;
    }

    void SweepTick()
    {
        if ( !EditorApplication.isPlaying ) { StopSweep( false ); return; }
        if ( Perf.frameCount == lastFrame ) return;
        lastFrame = Perf.frameCount;
        if ( warm > 0 ) { warm--; return; }

        float gpu = Perf.gpuMs != null ? Perf.gpuMs.value : 0;
        if ( gpu > 0 ) samples.Add( gpu );
        if ( samples.Count < measureFrames ) return;

        var g = groups[groupIndex];
        if ( step == Step.Baseline ) {
            g.baseMs = Median( samples );
            Hide( g );
            Begin( Step.Off );
        } else {
            g.offMs = Median( samples );
            g.done  = true;
            Restore();
            if ( ++groupIndex >= groups.Count ) { StopSweep( true ); return; }
            Begin( Step.Baseline );
        }
        Repaint();
    }

    void StopSweep( bool finished )
    {
        if ( step == Step.Idle ) return;
        Restore();
        step = Step.Idle;
        Perf.ReleaseCollect();
        if ( freezeTime ) Time.timeScale = savedTimeScale;
        status = finished ? "sweep done" : "sweep stopped";
        if ( finished ) WriteSweep();
        Repaint();
    }

    void Hide( Group g )
    {
        foreach ( var r in g.renderers )  if ( r != null && r.enabled ) { r.enabled = false; hiddenR.Add( r ); }
        foreach ( var b in g.behaviours ) if ( b != null && b.enabled ) { b.enabled = false; hiddenB.Add( b ); }
    }

    void Restore()
    {
        foreach ( var r in hiddenR ) if ( r != null ) r.enabled = true;
        foreach ( var b in hiddenB ) if ( b != null ) b.enabled = true;
        hiddenR.Clear();
        hiddenB.Clear();
    }

    static float Median( List<float> v )
    {
        var s = v.OrderBy( x => x ).ToList();
        return s.Count == 0 ? 0 : s[s.Count / 2];
    }


    // ---------------------------------------------------------------- frame dump ( Frame Debugger , by reflection )

    class DrawRow
    {
        public int    index;
        public string type , obj , shader , pass , rt , breakCause;
        public long   verts , indices , instances , calls;
    }

    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static Type fdu;
    static Type FDU => fdu ?? ( fdu = typeof( Editor ).Assembly.GetTypes().FirstOrDefault( t => t.Name == "FrameDebuggerUtility" ) );

    readonly List<DrawRow> draws = new List<DrawRow>();
    bool       dumping , wasPaused , noData , dataByRef;
    int        dumpIndex , timeouts , found;
    double     dumpStart , eventStart;
    Array      dumpEvents;
    MethodInfo getData;
    object     dataObj;
    string[]   breakCauses;

    static object Call( string name , params object[] args )
    {
        var m = FDU.GetMethods( Any ).FirstOrDefault( x => x.Name == name && x.GetParameters().Length == args.Length );
        return m != null ? m.Invoke( null , args ) : null;
    }

    static object GetStatic( string name )                => FDU.GetProperty( name , Any )?.GetValue( null );
    static void   SetStatic( string name , object value ) => FDU.GetProperty( name , Any )?.SetValue( null , value );

    static object Get( object o , string name )
    {
        if ( o == null ) return null;
        var t  = o.GetType();
        var fi = t.GetField( name , Any );
        if ( fi != null ) return fi.GetValue( o );
        var pi = t.GetProperty( name , Any );
        return pi != null ? pi.GetValue( o ) : null;
    }

    static string S( object o , string name ) => Get( o , name )?.ToString() ?? "";

    static long L( object o , string name )
    {
        var v = Get( o , name );
        try { return v != null ? Convert.ToInt64( v ) : 0; } catch { return 0; }
    }

    void StartDump()
    {
        if ( FDU == null ) { status = "this Unity has no FrameDebuggerUtility"; return; }
        getData = FDU.GetMethods( Any ).FirstOrDefault( m => m.Name == "GetFrameEventData" && m.GetParameters().Length == 2 );
        if ( getData != null ) {
            var p = getData.GetParameters()[1].ParameterType;
            dataByRef = p.IsByRef;
            dataObj   = dataByRef ? null : Activator.CreateInstance( p , true );
        }
        breakCauses = Call( "GetBatchBreakCauseStrings" ) as string[];

        draws.Clear();
        dumpEvents = null;
        noData     = getData == null;
        timeouts   = found = 0;
        wasPaused  = EditorApplication.isPaused;
        if ( EditorApplication.isPlaying ) EditorApplication.isPaused = true;
        Call( "SetEnabled" , true , UnityEditorInternal.ProfilerDriver.connectedProfiler );
        dumpStart = EditorApplication.timeSinceStartup;
        dumping   = true;
        status    = "waiting for the Frame Debugger ...";
    }

    object TryData( int i )
    {
        var args = new object[] { i , dataObj };
        var ok   = getData.Invoke( null , args );
        var d    = args[1];
        if ( ok is bool b && !b ) return null;
        if ( d == null ) return null;
        var at = Get( d , "m_FrameEventIndex" );
        if ( at != null && Convert.ToInt32( at ) != i ) return null;
        return d;
    }

    void DumpTick()
    {
        double now = EditorApplication.timeSinceStartup;
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

        if ( dumpEvents == null ) {
            int n = Convert.ToInt32( GetStatic( "count" ) ?? 0 );
            if ( n <= 0 ) {
                if ( now - dumpStart > 10 ) StopDump( "the Frame Debugger gave no events ( is the Game view visible ? )" );
                return;
            }
            dumpEvents = Call( "GetFrameEvents" ) as Array;
            if ( dumpEvents == null ) { StopDump( "couldn't read the frame's events" ); return; }
            dumpIndex = 0;
            SetStatic( "limit" , 1 );
            eventStart = now;
            return;
        }

        // the debugger replays the frame up to "limit" , then hands over that event's details
        while ( dumpIndex < dumpEvents.Length ) {
            object d = null;
            if ( !noData ) {
                d = TryData( dumpIndex );
                if ( d == null ) {
                    if ( now - eventStart < 1.5 ) break;      // not ready yet , next tick
                    if ( ++timeouts >= 5 && found == 0 ) noData = true;
                } else found++;
            }

            draws.Add( MakeRow( dumpIndex , dumpEvents.GetValue( dumpIndex ) , d ) );
            dumpIndex++;
            if ( dumpIndex < dumpEvents.Length ) SetStatic( "limit" , dumpIndex + 1 );
            eventStart = now;
            if ( !noData ) break;                             // one event per tick while reading details
        }

        if ( dumpIndex >= dumpEvents.Length ) {
            SetStatic( "limit" , dumpEvents.Length );
            WriteDump();
            StopDump( noData ? "dumped events , but the debugger gave no details ( shader guessed from materials )" : "frame dumped" );
            return;
        }

        if ( EditorUtility.DisplayCancelableProgressBar( "GPU Probe" , "frame event " + dumpIndex + " / " + dumpEvents.Length , dumpIndex / (float)dumpEvents.Length ) ) {
            StopDump( "dump cancelled" );
        }
    }

    DrawRow MakeRow( int i , object ev , object d )
    {
        var o   = Get( ev , "m_Obj" ) as Object;
        var row = new DrawRow {
            index     = i ,
            type      = S( ev , "m_Type" ) ,
            obj       = o != null ? o.name : "" ,
            shader    = S( d , "m_RealShaderName" ) ,
            pass      = S( d , "m_PassName" ) ,
            verts     = L( d , "m_VertexCount" ) ,
            indices   = L( d , "m_IndexCount" ) ,
            instances = L( d , "m_InstanceCount" ) ,
            calls     = L( d , "m_DrawCallCount" ) ,
            rt        = d != null ? S( d , "m_RenderTargetName" ) + " " + L( d , "m_RenderTargetWidth" ) + "x" + L( d , "m_RenderTargetHeight" ) : "" ,
            breakCause = "" ,
        };

        if ( row.shader == "" && S( d , "m_ComputeShaderName" ) != "" ) row.shader = S( d , "m_ComputeShaderName" ) + " : " + S( d , "m_ComputeShaderKernelName" );
        if ( row.pass == "" && d != null ) row.pass = "#" + L( d , "m_ShaderPassIndex" );

        int cause = (int)L( d , "m_BatchBreakCause" );
        if ( breakCauses != null && cause > 0 && cause < breakCauses.Length ) row.breakCause = breakCauses[cause];

        // no details : guess the shader from the object's materials
        if ( row.shader == "" && o is Renderer r ) {
            row.shader = string.Join( " | " , r.sharedMaterials.Where( m => m != null && m.shader != null ).Select( m => m.shader.name ).Distinct() ) + " ( guessed )";
        }
        return row;
    }

    void StopDump( string why )
    {
        if ( !dumping ) return;
        dumping = false;
        EditorUtility.ClearProgressBar();
        Call( "SetEnabled" , false , UnityEditorInternal.ProfilerDriver.connectedProfiler );
        if ( EditorApplication.isPlaying ) EditorApplication.isPaused = wasPaused;
        status = why;
        Repaint();
    }


    // ---------------------------------------------------------------- files

    static string Csv( string s ) => "\"" + ( s ?? "" ).Replace( "\"" , "'" ) + "\"";

    static string FilePath( string what , string ext )
    {
        Directory.CreateDirectory( PerfCapture.Folder );
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        return Path.Combine( PerfCapture.Folder , what + "_" + DateTime.Now.ToString( "yyyyMMdd_HHmmss" ) + "_" + scene + ext );
    }

    static string Context()
    {
        var cam = Camera.main;
        return "- scene : " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "\n" +
               "- camera : " + ( cam != null ? cam.transform.position.ToString( "F1" ) + " looking " + cam.transform.forward.ToString( "F2" ) : "none" ) + "\n" +
               "- quality : " + QualitySettings.names[QualitySettings.GetQualityLevel()] + " , " + Screen.width + "x" + Screen.height + "\n\n";
    }

    void WriteSweep()
    {
        var sorted = groups.Where( g => g.done ).OrderByDescending( g => g.Saved ).ToList();
        string csv = FilePath( "gpusweep" , ".csv" );

        var sb = new StringBuilder( "kind,name,count,base_ms,hidden_ms,cost_ms,objects\n" );
        foreach ( var g in sorted ) {
            sb.Append( g.kind ).Append( ',' ).Append( Csv( g.name ) ).Append( ',' ).Append( g.Count ).Append( ',' )
              .Append( g.baseMs.ToString( "F2" ) ).Append( ',' ).Append( g.offMs.ToString( "F2" ) ).Append( ',' ).Append( g.Saved.ToString( "F2" ) ).Append( ',' )
              .Append( Csv( string.Join( " ; " , g.objects ) ) ).Append( '\n' );
        }
        File.WriteAllText( csv , sb.ToString() );

        var md = new StringBuilder( "# GPU sweep\n\n" + Context() );
        md.Append( "cost = gpu ms with it shown - gpu ms with it hidden ( median of " + measureFrames + " frames each )\n\n" );
        md.Append( "| cost ms | base | hidden | kind | name | count | objects |\n|---|---|---|---|---|---|---|\n" );
        foreach ( var g in sorted ) {
            md.Append( "| " ).Append( g.Saved.ToString( "F2" ) ).Append( " | " ).Append( g.baseMs.ToString( "F2" ) ).Append( " | " ).Append( g.offMs.ToString( "F2" ) )
              .Append( " | " ).Append( g.kind ).Append( " | " ).Append( g.name ).Append( " | " ).Append( g.Count ).Append( " | " )
              .Append( string.Join( ", " , g.objects.Take( 6 ) ) ).Append( g.objects.Count > 6 ? " +" + ( g.objects.Count - 6 ) : "" ).Append( " |\n" );
        }
        File.WriteAllText( Path.ChangeExtension( csv , null ) + "_report.md" , md.ToString() );
        lastFile = csv;
    }

    void WriteDump()
    {
        string csv = FilePath( "framedump" , ".csv" );

        var sb = new StringBuilder( "index,type,object,shader,pass,verts,indices,instances,drawcalls,target,batch_break\n" );
        foreach ( var d in draws ) {
            sb.Append( d.index ).Append( ',' ).Append( d.type ).Append( ',' ).Append( Csv( d.obj ) ).Append( ',' ).Append( Csv( d.shader ) ).Append( ',' )
              .Append( Csv( d.pass ) ).Append( ',' ).Append( d.verts ).Append( ',' ).Append( d.indices ).Append( ',' ).Append( d.instances ).Append( ',' )
              .Append( d.calls ).Append( ',' ).Append( Csv( d.rt ) ).Append( ',' ).Append( Csv( d.breakCause ) ).Append( '\n' );
        }
        File.WriteAllText( csv , sb.ToString() );

        var md = new StringBuilder( "# Frame dump\n\n" + Context() );
        md.Append( draws.Count + " events\n\n## by event type\n\n| type | events |\n|---|---|\n" );
        foreach ( var t in draws.GroupBy( d => d.type ).OrderByDescending( x => x.Count() ) ) md.Append( "| " + t.Key + " | " + t.Count() + " |\n" );

        md.Append( "\n## by shader ( heaviest verts first )\n\n| shader | events | verts | instances | passes | objects |\n|---|---|---|---|---|---|\n" );
        foreach ( var s in draws.Where( d => d.shader != "" ).GroupBy( d => d.shader ).OrderByDescending( x => x.Sum( d => d.verts ) ) ) {
            md.Append( "| " + s.Key + " | " + s.Count() + " | " + s.Sum( d => d.verts ).ToString( "N0" ) + " | " + s.Sum( d => d.instances ) +
                       " | " + string.Join( ", " , s.Select( d => d.pass ).Distinct() ) + " | " + string.Join( ", " , s.Select( d => d.obj ).Where( n => n != "" ).Distinct().Take( 5 ) ) + " |\n" );
        }

        md.Append( "\n## render targets , in order ( the frame's passes )\n\n| first event | target | events |\n|---|---|---|\n" );
        for ( int i = 0; i < draws.Count; ) {
            int j = i;
            while ( j < draws.Count && draws[j].rt == draws[i].rt ) j++;
            md.Append( "| " + draws[i].index + " | " + draws[i].rt + " | " + ( j - i ) + " |\n" );
            i = j;
        }

        md.Append( "\n## heaviest single events\n\n| index | object | shader | pass | verts | instances | target |\n|---|---|---|---|---|---|---|\n" );
        foreach ( var d in draws.OrderByDescending( d => d.verts ).Take( 40 ) ) {
            md.Append( "| " + d.index + " | " + d.obj + " | " + d.shader + " | " + d.pass + " | " + d.verts.ToString( "N0" ) + " | " + d.instances + " | " + d.rt + " |\n" );
        }

        File.WriteAllText( Path.ChangeExtension( csv , null ) + "_report.md" , md.ToString() );
        lastFile = csv;
    }


    // ---------------------------------------------------------------- gui

    void OnGUI()
    {
        EditorGUILayout.HelpBox( "Stand where it gets slow. Sweep = real gpu ms per shader ( play mode , takes ~2 s per row ). Dump frame = every draw the Frame Debugger sees , with shader / pass / verts.", MessageType.None );

        using ( new EditorGUILayout.HorizontalScope( EditorStyles.toolbar ) ) {
            using ( new EditorGUI.DisabledScope( step != Step.Idle || dumping ) ) {
                byMaterial = GUILayout.Toggle( byMaterial , "by material" , EditorStyles.toolbarButton , GUILayout.Width( 80 ) );
                freezeTime = GUILayout.Toggle( freezeTime , "freeze time" , EditorStyles.toolbarButton , GUILayout.Width( 80 ) );
                GUILayout.Label( "frames" , GUILayout.Width( 42 ) );
                measureFrames = Mathf.Max( 10 , EditorGUILayout.IntField( measureFrames , EditorStyles.toolbarTextField , GUILayout.Width( 36 ) ) );
            }
            GUILayout.FlexibleSpace();
            if ( Perf.collecting && Perf.gpuMs != null ) GUILayout.Label( "gpu " + Perf.gpuMs.value.ToString( "F2" ) + " ms" );

            if ( step != Step.Idle ) {
                if ( GUILayout.Button( "Stop" , EditorStyles.toolbarButton , GUILayout.Width( 60 ) ) ) StopSweep( false );
            } else using ( new EditorGUI.DisabledScope( !EditorApplication.isPlaying || dumping ) ) {
                if ( GUILayout.Button( "Sweep" , EditorStyles.toolbarButton , GUILayout.Width( 60 ) ) ) StartSweep();
            }
            using ( new EditorGUI.DisabledScope( step != Step.Idle || dumping ) ) {
                if ( GUILayout.Button( "Dump frame" , EditorStyles.toolbarButton , GUILayout.Width( 80 ) ) ) StartDump();
            }
        }

        if ( step != Step.Idle && groupIndex < groups.Count ) {
            GUILayout.Label( "row " + ( groupIndex + 1 ) + " / " + groups.Count + " : " + groups[groupIndex].name + ( step == Step.Off ? "  ( hidden )" : "  ( baseline )" ) , EditorStyles.boldLabel );
        } else if ( status != "" ) {
            GUILayout.Label( status , EditorStyles.miniLabel );
        }

        if ( lastFile != null ) {
            using ( new EditorGUILayout.HorizontalScope() ) {
                GUILayout.Label( Path.GetFileName( lastFile ) , EditorStyles.miniLabel );
                if ( GUILayout.Button( "show" , EditorStyles.miniButton , GUILayout.Width( 50 ) ) ) EditorUtility.RevealInFinder( lastFile );
            }
        }

        using ( new EditorGUILayout.HorizontalScope( EditorStyles.toolbar ) ) {
            GUILayout.Label( "cost ms" , GUILayout.Width( 60 ) );
            GUILayout.Label( "base"    , GUILayout.Width( 45 ) );
            GUILayout.Label( "kind"    , GUILayout.Width( 70 ) );
            GUILayout.Label( "count"   , GUILayout.Width( 45 ) );
            GUILayout.Label( "name" );
        }

        scroll = EditorGUILayout.BeginScrollView( scroll );
        foreach ( var g in groups.Where( g => g.done ).OrderByDescending( g => g.Saved ) ) {
            using ( new EditorGUILayout.HorizontalScope() ) {
                GUILayout.Label( g.Saved.ToString( "F2" ) , EditorStyles.boldLabel , GUILayout.Width( 60 ) );
                GUILayout.Label( g.baseMs.ToString( "F1" ) , GUILayout.Width( 45 ) );
                GUILayout.Label( g.kind , GUILayout.Width( 70 ) );
                GUILayout.Label( g.Count.ToString() , GUILayout.Width( 45 ) );
                var tip = new GUIContent( g.name , string.Join( "\n" , g.objects.Take( 30 ) ) );
                if ( GUILayout.Button( tip , EditorStyles.label ) ) {
                    Object first = g.renderers.FirstOrDefault( r => r != null );
                    if ( first == null ) first = g.behaviours.FirstOrDefault( b => b != null );
                    if ( first != null ) { Selection.activeObject = first; EditorGUIUtility.PingObject( first ); }
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }
}
