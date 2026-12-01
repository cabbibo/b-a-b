using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the Windows game that gets uploaded to Steam, as a debug, demo or release build.
// Pick the type in Bird Island > Build Helper (BuildHelperWindow), or
// Menu: Bird Island > Build Steam Demo (Windows) for the demo straight away.
// Uses the scenes ticked in Build Settings, writes to Builds/Steam<Type>/,
// and removes the Burst debug folder so it never ships to Steam.
//
//   Debug   - development build (profiler, console logs on screen). Steam branch "debug"
//   Demo    - Steam's default branch, what everyone gets
//   Release - Steam branch "release"
//
// Each build also gets a scripting define (BUILD_DEBUG / BUILD_DEMO / BUILD_RELEASE)
// so game code can tell them apart with #if.
public static class SteamDemoBuild
{
    public enum BuildType { Debug , Demo , Release }

    const string ProductName = "Bird Island";
    const string ExeName = "BirdIsland.exe";

    public static string OutputDir( BuildType type ) => "Builds/Steam" + type;
    public static string ExePath( BuildType type ) => Path.Combine( OutputDir( type ) , ExeName );

    [MenuItem( "Bird Island/Build Steam Demo (Windows)" )]
    public static void BuildDemo()
    {
        if ( Build( BuildType.Demo ) ) {
            EditorUtility.RevealInFinder( ExePath( BuildType.Demo ) );
        }
    }

    public static bool Build( BuildType type )
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where( s => s.enabled )
            .Select( s => s.path )
            .ToArray();

        if ( scenes.Length == 0 ) {
            Debug.LogError( "SteamDemoBuild: no scenes are ticked in Build Settings." );
            return false;
        }

        string outputDir = OutputDir( type );

        if ( Directory.Exists( outputDir ) ) {
            Directory.Delete( outputDir , true );
        }

        string oldProductName = PlayerSettings.productName;
        PlayerSettings.productName = ProductName;

        try {
            var options = new BuildPlayerOptions {
                scenes = scenes,
                locationPathName = ExePath( type ),
                target = BuildTarget.StandaloneWindows64,
                options = type == BuildType.Debug ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = new[] { "BUILD_" + type.ToString().ToUpper() }
            };

            BuildReport report = BuildPipeline.BuildPlayer( options );

            if ( report.summary.result != BuildResult.Succeeded ) {
                Debug.LogError( "SteamDemoBuild: " + type + " build failed (" + report.summary.result + ")." );
                return false;
            }

            foreach ( string dir in Directory.GetDirectories( outputDir , "*DoNotShip*" ) ) {
                Directory.Delete( dir , true );
            }

            Debug.Log( "SteamDemoBuild: " + type + " done, " + scenes.Length + " scenes, "
                + ( report.summary.totalSize / ( 1024 * 1024 ) ) + " MB at " + outputDir );
            return true;
        }
        finally {
            PlayerSettings.productName = oldProductName;
        }
    }
}
