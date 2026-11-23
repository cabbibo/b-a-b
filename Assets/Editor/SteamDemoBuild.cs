using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the Windows demo that gets uploaded to Steam.
// Menu: Bird Island > Build Steam Demo (Windows)
// Uses the scenes ticked in Build Settings, writes to Builds/SteamDemo/,
// and removes the Burst debug folder so it never ships to Steam.
public static class SteamDemoBuild
{
    const string ProductName = "Bird Island";
    const string ExeName = "BirdIsland.exe";
    const string OutputDir = "Builds/SteamDemo";

    [MenuItem( "Bird Island/Build Steam Demo (Windows)" )]
    public static void Build()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where( s => s.enabled )
            .Select( s => s.path )
            .ToArray();

        if ( scenes.Length == 0 ) {
            Debug.LogError( "SteamDemoBuild: no scenes are ticked in Build Settings." );
            return;
        }

        if ( Directory.Exists( OutputDir ) ) {
            Directory.Delete( OutputDir , true );
        }

        string oldProductName = PlayerSettings.productName;
        PlayerSettings.productName = ProductName;

        try {
            var options = new BuildPlayerOptions {
                scenes = scenes,
                locationPathName = Path.Combine( OutputDir , ExeName ),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer( options );

            if ( report.summary.result != BuildResult.Succeeded ) {
                Debug.LogError( "SteamDemoBuild: build failed (" + report.summary.result + ")." );
                return;
            }

            foreach ( string dir in Directory.GetDirectories( OutputDir , "*DoNotShip*" ) ) {
                Directory.Delete( dir , true );
            }

            Debug.Log( "SteamDemoBuild: done, " + scenes.Length + " scenes, "
                + ( report.summary.totalSize / ( 1024 * 1024 ) ) + " MB at " + OutputDir );
            EditorUtility.RevealInFinder( Path.Combine( OutputDir , ExeName ) );
        }
        finally {
            PlayerSettings.productName = oldProductName;
        }
    }
}
