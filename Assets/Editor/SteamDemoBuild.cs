using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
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
//   DemoDevelopment - the demo exactly , but a development build ( console logs on screen , profiler ,
//             script debugging ) to see what's going wrong in it. Local only , never uploaded
//
// Each build also gets a scripting define (BUILD_DEBUG / BUILD_DEMO / BUILD_RELEASE)
// so game code can tell them apart with #if. DemoDevelopment gets BUILD_DEMO ( so it runs the
// same as the demo ) and BUILD_DEVELOPMENT.
public static class SteamDemoBuild
{
    // ( new ones go on the end : the Build Helper saves the pick as a number )
    public enum BuildType { Debug , Demo , Release , DemoDevelopment }

    public static bool IsDevelopment( BuildType type ) => type == BuildType.Debug || type == BuildType.DemoDevelopment;
    public static bool CanUpload( BuildType type ) => type != BuildType.DemoDevelopment;

    static BuildOptions Options( BuildType type )
    {
        if ( type == BuildType.DemoDevelopment ) {
            return BuildOptions.Development | BuildOptions.AllowDebugging;
        }

        return IsDevelopment( type ) ? BuildOptions.Development : BuildOptions.None;
    }

    static string[] Defines( BuildType type )
    {
        if ( type == BuildType.DemoDevelopment ) {
            return new[] { "BUILD_DEMO" , "BUILD_DEVELOPMENT" };
        }

        return new[] { "BUILD_" + type.ToString().ToUpper() };
    }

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

    [MenuItem( "Bird Island/Build Steam Demo Development (Windows)" )]
    public static void BuildDemoDevelopment()
    {
        if ( Build( BuildType.DemoDevelopment ) ) {
            EditorUtility.RevealInFinder( ExePath( BuildType.DemoDevelopment ) );
        }
    }

    // strip : leave out Resources / StreamingAssets the build scenes don't use (BuildStrip)
    public static bool Build( BuildType type , bool strip = true )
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

        // ask now , like the Build Settings window does , not halfway through the build
        if ( !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) {
            return false;
        }

        string oldProductName = PlayerSettings.productName;
        PlayerSettings.productName = ProductName;

        ClearBurstLeftovers();
        string[][] opened = LoadScenesForBuild();

        try {
            var options = new BuildPlayerOptions {
                scenes = scenes,
                locationPathName = ExePath( type ),
                target = BuildTarget.StandaloneWindows64,
                options = Options( type ),
                extraScriptingDefines = Defines( type )
            };

            if ( strip ) {
                BuildStrip.Strip( scenes );
            }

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
            BuildStrip.Restore();
            PutScenesBack( opened );
            PlayerSettings.productName = oldProductName;
        }
    }


    // Normcore's EasySync pre-build step reads the scenes and throws "The scene is not loaded" on any
    // that aren't , so load every unloaded scene in the hierarchy and every Build Settings scene for the
    // build , then put the hierarchy back how it was ( changes made to them while loaded are dropped ).
    // [0] = were in the hierarchy unloaded , [1] = weren't open at all
    public static string[][] LoadScenesForBuild()
    {
        var unloaded = Enumerable.Range( 0 , EditorSceneManager.sceneCount )
                                 .Select( EditorSceneManager.GetSceneAt )
                                 .Where( s => !s.isLoaded ).Select( s => s.path ).ToList();
        var added = EditorBuildSettings.scenes.Where( s => s.enabled && !EditorSceneManager.GetSceneByPath( s.path ).IsValid() )
                                       .Select( s => s.path ).ToList();

        foreach ( var path in unloaded.Concat( added ) ) {
            EditorSceneManager.OpenScene( path , OpenSceneMode.Additive );
        }
        return new[] { unloaded.ToArray() , added.ToArray() };
    }

    // Burst's output from the last build. Unity deletes it at the start of a build and fails the whole
    // build with "Access is denied" if something ( Google Drive syncing the Desktop , antivirus ) has a
    // file open for a moment , so clear it first and keep trying for a bit
    public static void ClearBurstLeftovers()
    {
        string root = "Library/Bee/artifacts/WinPlayerBuildProgram";
        if ( !Directory.Exists( root ) ) return;

        foreach ( string dir in Directory.GetDirectories( root , "AsyncPluginsFromLinker*" ) ) {
            for ( int tries = 0; Directory.Exists( dir ); tries++ ) {
                try {
                    Directory.Delete( dir , true );
                }
                catch ( System.Exception e ) {
                    if ( tries >= 20 ) {
                        Debug.LogWarning( "SteamDemoBuild: couldn't clear " + dir + " ( " + e.Message + " ), the build may fail. Is Google Drive syncing the project?" );
                        break;
                    }
                    System.Threading.Thread.Sleep( 500 );
                }
            }
        }
    }

    public static void PutScenesBack( string[][] opened )
    {
        foreach ( var path in opened[0] ) {
            EditorSceneManager.CloseScene( EditorSceneManager.GetSceneByPath( path ) , false );
        }
        foreach ( var path in opened[1] ) {
            EditorSceneManager.CloseScene( EditorSceneManager.GetSceneByPath( path ) , true );
        }
    }
}
