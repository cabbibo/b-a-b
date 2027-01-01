using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

// ------------------------------------------------------------------------------------------------
// CaptureBuild : a build for making videos ( LiveCapture ).
//
// A normal player of the Build Settings scenes with BUILD_CAPTURE added , so F1 - F10 record shots
// straight to MP4 ( see LiveCapture for the list ). Built like the perf build ( PerfBuild.Build :
// strips , then restores ) , then ffmpeg.exe is copied next to the game so it can encode.
// Videos land in Builds/CaptureBuild/Captures/.
//
// Live Capture In Play Mode : the same F keys in the editor , for trying shots without building.
// ( F7 / F10 are also the perf overlay keys in the editor. )
// ------------------------------------------------------------------------------------------------

public static class CaptureBuild
{
    static string Folder  => Path.GetFullPath( Path.Combine( Application.dataPath , "../Builds/CaptureBuild" ) );
    static string ExePath => Path.Combine( Folder , PlayerSettings.productName + ".exe" );

    [MenuItem( "Bird Island/Build/Capture Build + Run" )]
    public static void BuildAndRun()
    {
        string ffmpeg = LiveCapture.FindFfmpeg();

        if ( ffmpeg == null ) {
            Debug.LogError( "[CaptureBuild] ffmpeg.exe isn't on PATH , the capture build needs it to make videos" );
            return;
        }

        if ( !PerfBuild.Build( ExePath , "BUILD_CAPTURE" , "[CaptureBuild]" ) ) {
            return;
        }

        File.Copy( ffmpeg , Path.Combine( Folder , "ffmpeg.exe" ) , true );
        Run();
    }

    [MenuItem( "Bird Island/Build/Capture Build Run Last" )]
    public static void Run()
    {
        if ( !File.Exists( ExePath ) ) {
            Debug.LogWarning( "[CaptureBuild] No capture build yet , use Capture Build + Run" );
            return;
        }

        Process.Start( new ProcessStartInfo( ExePath ) { WorkingDirectory = Folder , UseShellExecute = false } );
    }

    [MenuItem( "Bird Island/Build/Capture Build Show Videos" )]
    public static void ShowVideos()
    {
        string videos = Path.Combine( Folder , "Captures" );
        Directory.CreateDirectory( videos );
        EditorUtility.RevealInFinder( videos + "/" );
    }

    [MenuItem( "Bird Island/Capture/Live Capture In Play Mode" )]
    static void ToggleInEditor()
    {
        EditorPrefs.SetBool( LiveCapture.EditorPrefKey , !EditorPrefs.GetBool( LiveCapture.EditorPrefKey , false ) );
    }

    [MenuItem( "Bird Island/Capture/Live Capture In Play Mode" , true )]
    static bool ToggleInEditorCheck()
    {
        Menu.SetChecked( "Bird Island/Capture/Live Capture In Play Mode" , EditorPrefs.GetBool( LiveCapture.EditorPrefKey , false ) );
        return true;
    }
}
