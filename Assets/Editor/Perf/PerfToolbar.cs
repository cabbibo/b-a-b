using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/*

    Perf bits for the top toolbar , just left of the play button :

        [Compile: Default] [Recompile] [Full Screen] [Lite] [Perf: Compact v] [● Rec 12s]  ▶ ❚❚ ▶❚

    Compile   - click round Default / Hot Reload / On Force , Recompile - recompile now , see RecompileMode.cs
    Full Screen - pop the Game view out over the whole monitor ( F1 , again to close ) , see FullscreenGameView.cs
    Lite - while playing the editor does as little as it can on top of the game ( green while on ) , see LiteMode.cs

    Perf - overlay Off / Compact / Full ( kept between plays ) , target fps , record every play ,
           find script markers , open the Perf Captures window , write + copy the latest report , open the folder
    Rec  - start / stop a capture while playing. Stopping writes the csv + the _report.md
    Perf Build - a release player with the perf tools in , run outside the editor , see PerfBuild.cs

*/
[InitializeOnLoad]
public static class PerfToolbar
{
    static readonly Type toolbarType = typeof( Editor ).Assembly.GetType( "UnityEditor.Toolbar" );
    static VisualElement attached;

    static PerfToolbar()
    {
        EditorApplication.update += TryAttach;
    }

    // same trick as StartToolbar : the toolbar has no api in 2022 , and gets rebuilt on layout changes
    static void TryAttach()
    {
        if ( attached != null && attached.panel != null ) {
            return;
        }

        var toolbars = Resources.FindObjectsOfTypeAll( toolbarType );
        if ( toolbars.Length == 0 ) {
            return;
        }

        var root = toolbarType.GetField( "m_Root" , BindingFlags.NonPublic | BindingFlags.Instance )?.GetValue( toolbars[0] ) as VisualElement;
        var zone = root?.Q( "ToolbarZoneLeftAlign" );
        if ( zone == null ) {
            return;
        }

        // fill the left zone and push our buttons to its right end , against the play buttons
        attached = new VisualElement();
        attached.style.flexGrow = 1;
        attached.style.flexDirection = FlexDirection.Row;
        attached.style.justifyContent = Justify.FlexEnd;
        attached.Add( Build() );
        zone.Add( attached );
    }

    static ToolbarMenu   perfMenu;
    static ToolbarButton recButton;
    static ToolbarButton fullButton;
    static ToolbarButton compileButton;
    static ToolbarButton recompileButton;
    static ToolbarButton liteButton;
    static ToolbarButton buildButton;
    static double        nextUpdate;
    static PerfOverlay   appliedTo;

    static readonly string[] modeNames = { "Off" , "Compact" , "Full" };
    static readonly int[]    fpsChoices = { 30 , 60 , 90 , 120 , 144 };

    static PerfOverlay.Mode mode
    {
        get => (PerfOverlay.Mode)EditorPrefs.GetInt( "Perf.OverlayMode" , 0 );
        set => EditorPrefs.SetInt( "Perf.OverlayMode" , (int)value );
    }

    static int targetFps
    {
        get => EditorPrefs.GetInt( "Perf.TargetFps" , 60 );
        set => EditorPrefs.SetInt( "Perf.TargetFps" , value );
    }

    static bool recordEveryPlay
    {
        get => EditorPrefs.GetBool( "Perf.RecordEveryPlay" , false );
        set => EditorPrefs.SetBool( "Perf.RecordEveryPlay" , value );
    }


    static VisualElement Build()
    {
        var box = new VisualElement();
        box.style.flexDirection = FlexDirection.Row;
        box.style.marginRight = 8;

        perfMenu = new ToolbarMenu { tooltip = "Perf overlay ( F10 in game ) and captures" };
        var m = perfMenu.menu;

        for ( int i = 0; i < modeNames.Length; i++ ) {
            var md = (PerfOverlay.Mode)i;
            m.AppendAction( "Overlay " + modeNames[i] , _ => PickMode( md ) ,
                            _ => mode == md ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        }

        m.AppendSeparator();

        foreach (int f in fpsChoices) {
            int fps = f;
            m.AppendAction( "Target fps/" + fps , _ => PickFps( fps ) ,
                            _ => targetFps == fps ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        }

        m.AppendAction( "Record every play" , _ => recordEveryPlay = !recordEveryPlay ,
                        _ => recordEveryPlay ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        m.AppendAction( "Bookmark this moment (F8)" , _ => PerfCapture.Mark() ,
                        _ => PerfCapture.recording ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled );
        m.AppendAction( "Find script markers (Shift+F10)" , _ => PerfOverlay.instance?.FindScriptMarkers() ,
                        _ => Application.isPlaying ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled );

        m.AppendSeparator();

        m.AppendAction( "Open Perf Captures window" , _ => PerfCaptureWindow.Open() );
        m.AppendAction( "Heavy Meshes (what's on screen)" , _ => PerfMeshWindow.Open() );
        m.AppendAction( "Latest report → clipboard" , _ => LatestReport() ,
                        _ => LatestCapture() != null ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled );
        m.AppendAction( "Run last perf build" , _ => PerfBuild.Run() );
        m.AppendAction( "Open captures folder" , _ => {
            Directory.CreateDirectory( PerfCapture.Folder );
            EditorUtility.RevealInFinder( PerfCapture.Folder + "/" );
        } );

        recButton = new ToolbarButton( ToggleRecord ) { tooltip = "Record a perf capture ( F7 in game ). Stopping saves the csv + a readable _report.md" };

        fullButton = new ToolbarButton( () => { FullscreenGameView.Toggle(); Refresh(); } ) { tooltip = "Game view over the whole monitor ( F1 ). Click again / F11 to come back" };

        liteButton = new ToolbarButton( () => { LiteMode.Toggle(); Refresh(); } );

        buildButton = new ToolbarButton( () => EditorApplication.delayCall += PerfBuild.BuildAndRun ) { text = "Perf Build" ,
            tooltip = "Build a release player ( no editor overhead , perf tools still in ) and run it. Its captures land in Perf Captures too" };

        compileButton = new ToolbarButton( () => { RecompileMode.Next(); Refresh(); } );

        recompileButton = new ToolbarButton( RecompileMode.ForceRecompile ) { text = "Recompile" ,
            tooltip = "Pick up whatever's changed and recompile the scripts now , whichever mode" };

        box.Add( compileButton );
        box.Add( recompileButton );
        box.Add( fullButton );
        box.Add( liteButton );
        box.Add( perfMenu );
        box.Add( recButton );
        box.Add( buildButton );
        box.Add( HaltMcp.Button() );

        EditorApplication.update -= Update;
        EditorApplication.update += Update;
        Refresh();
        return box;
    }


    static void PickMode( PerfOverlay.Mode md )
    {
        mode = md;
        if ( PerfOverlay.instance != null ) {
            PerfOverlay.instance.mode = md;
        }

        Refresh();
    }

    static void PickFps( int fps )
    {
        targetFps = fps;
        if ( PerfOverlay.instance != null ) {
            PerfOverlay.instance.targetFps = fps;
        }
    }

    static void ToggleRecord()
    {
        if ( Application.isPlaying ) {
            PerfCapture.Toggle();
        }

        Refresh();
    }


    // keeps the rec timer ticking , and hands our settings to the overlay each time play starts
    static void Update()
    {
        if ( EditorApplication.timeSinceStartup < nextUpdate ) {
            return;
        }

        nextUpdate = EditorApplication.timeSinceStartup + 0.25;

        var o = PerfOverlay.instance;
        if ( Application.isPlaying && o != null && o != appliedTo ) {
            appliedTo   = o;
            o.mode      = mode;
            o.targetFps = targetFps;

            if ( recordEveryPlay && !PerfCapture.recording ) {
                PerfCapture.Start();
            }
        }

        // F10 in game changes the overlay , keep the menu in step
        if ( Application.isPlaying && o != null && o.mode != mode ) {
            mode = o.mode;
        }

        Refresh();
    }


    static void Refresh()
    {
        if ( perfMenu == null ) {
            return;
        }

        perfMenu.text = "Perf: " + modeNames[(int)mode];
        compileButton.text = "Compile: " + RecompileMode.names[(int)RecompileMode.mode];
        compileButton.style.color = RecompileMode.mode == RecompileMode.Mode.HotReload && RecompileMode.HotReloadRunning ? new Color( 1f , .55f , .25f )
                                  : RecompileMode.mode == RecompileMode.Mode.OnForce ? new Color( 1f , .85f , .3f ) : StyleKeyword.Null;
        compileButton.tooltip = "Click to go round :\n" +
                                "Default : saving a script recompiles ( Unity's Auto Refresh ) , Hot Reload stopped\n" +
                                "Hot Reload : Hot Reload's server patches code as you save ( Auto Refresh off )" +
                                ( RecompileMode.HotReloadInstalled ? "" : " - not found" ) + "\n" +
                                "On Force : nothing recompiles till you press Recompile";

        fullButton.text = FullscreenGameView.isOpen ? "Exit Full Screen" : "Full Screen";

        // green while on , yellow while the C# is Debug ( slower , Lite can't change that while playing )
        liteButton.text = LiteMode.on && LiteMode.debugCode ? "Lite ⚠" : "Lite";
        liteButton.style.color = !LiteMode.on ? StyleKeyword.Null
                               : LiteMode.debugCode ? new Color( 1f , .85f , .3f ) : new Color( .4f , 1f , .45f );
        liteButton.tooltip = "Lite : while playing , no scene view drawing , no gizmos / stats , nothing selected , " +
                             "no profiler , no log stack traces , no job checks . Put back when play stops" +
                             ( LiteMode.debugCode ? "\n\n⚠ C# is in Debug mode ( slower ) : bug icon bottom right → Release , before playing" : "" );

        if ( PerfCapture.recording ) {
            recButton.text = "● Rec " + PerfCapture.seconds.ToString( "0" ) + "s";
            recButton.style.color = new Color( 1f , 0.35f , 0.3f );
        } else {
            recButton.text = "● Rec";
            recButton.style.color = StyleKeyword.Null;
        }

        recButton.SetEnabled( Application.isPlaying );
        buildButton.SetEnabled( !Application.isPlaying );
    }


    static string LatestCapture()
    {
        string folder = PerfCapture.Folder;
        return Directory.Exists( folder )
            ? Directory.GetFiles( folder , "*.csv" ).OrderByDescending( File.GetLastWriteTime ).FirstOrDefault()
            : null;
    }

    static void LatestReport()
    {
        string csv = LatestCapture();
        if ( csv != null ) {
            PerfCaptureWindow.ReportFor( csv , targetFps );
        }
    }
}
