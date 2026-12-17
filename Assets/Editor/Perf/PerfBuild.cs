using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

// ------------------------------------------------------------------------------------------------
// PerfBuild : how the game really runs , without the editor.
//
// A normal ( not development ) player of the Build Settings scenes , with only PERF_TOOLS added so
// the overlay ( F10 ) and captures ( F7 ) still work. Then runs it with -perfCaptures pointing at
// <project>/PerfCaptures , so its captures show up in the Perf Captures window like editor ones.
//
// Strips unused Resources / StreamingAssets for the build and restores them after ( BuildStrip ).
// Goes to <project>/Builds/PerfBuild/ ( the first build is slow , later ones are incremental ).
// Note : a player keeps its own PlayerPrefs ( save ) , separate from the editor's.
// ------------------------------------------------------------------------------------------------

public static class PerfBuild
{
    static string Folder  => Path.GetFullPath( Path.Combine( Application.dataPath , "../Builds/PerfBuild" ) );
    static string ExePath => Path.Combine( Folder , PlayerSettings.productName + ".exe" );

    [MenuItem( "Bird Island/Perf Build + Run" )]
    public static void BuildAndRun()
    {
        if ( Build( ExePath , "PERF_TOOLS" , "[PerfBuild]" ) ) {
            Run();
        }
    }


    // a normal player of the Build Settings scenes with one extra define , shared with CaptureBuild
    public static bool Build( string exePath , string define , string tag )
    {
        if ( EditorApplication.isPlaying ) {
            Debug.LogWarning( tag + " Stop play mode first" );
            return false;
        }

        var scenes = EditorBuildSettings.scenes.Where( s => s.enabled ).Select( s => s.path ).ToArray();

        // ask now , not halfway through the build
        if ( !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) {
            return false;
        }

        // Normcore can't build with unloaded scenes , see SteamDemoBuild
        SteamDemoBuild.ApplyAppIcon();
        SteamDemoBuild.ClearBurstLeftovers();
        var opened = SteamDemoBuild.LoadScenesForBuild();

        // leave out unused Resources / StreamingAssets like the Steam builds do , and always put them back
        BuildReport report;
        try {
            BuildStrip.Strip( scenes );
            report = BuildPipeline.BuildPlayer( new BuildPlayerOptions {
                scenes               = scenes,
                locationPathName     = exePath,
                target               = BuildTarget.StandaloneWindows64,
                options              = BuildOptions.None,
                extraScriptingDefines = new[] { define },
            } );
        }
        finally {
            BuildStrip.Restore();
            SteamDemoBuild.PutScenesBack( opened );
        }

        if ( report.summary.result != BuildResult.Succeeded ) {
            Debug.LogError( tag + " Build " + report.summary.result + " , see the console above" );
            return false;
        }

        Debug.Log( tag + " Built in " + report.summary.totalTime.TotalSeconds.ToString( "0" ) + "s , running" );
        return true;
    }

    [MenuItem( "Bird Island/Perf Build Run Last" )]
    public static void Run()
    {
        if ( !File.Exists( ExePath ) ) {
            Debug.LogWarning( "[PerfBuild] No perf build yet , use Perf Build + Run" );
            return;
        }

        Directory.CreateDirectory( PerfCapture.Folder );
        Process.Start( new ProcessStartInfo( ExePath , "-perfCaptures \"" + PerfCapture.Folder + "\"" ) {
            WorkingDirectory = Folder,
            UseShellExecute  = false,
        } );
    }
}
