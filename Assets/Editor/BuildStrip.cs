using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Strip For Build

    Unity already leaves out scene assets nothing uses, but it ships every Resources
    folder and all of StreamingAssets whole. So before a Steam build this works out what
    the scenes ticked in Build Settings need, parks everything else in Assets/_StrippedForBuild,
    and moves it all back after the build. The moves are AssetDatabase moves, so GUIDs and
    references never change.

        Resources        kept if a build scene uses it, if code loads it by name (KeepResources),
                         or if it's code / shader (Shader.Find). Plugins' Resources are left alone,
                         except SebClouds' saved "<scene>_*Noise" for scenes not in the build.

        StreamingAssets  DNA/<saveName>.dna kept if a Form in a build scene ( or its prefabs , or a Resources prefab )
                         reads it ( DnaAuditWindow.UsedBy : alwaysRemake Forms never read theirs ).
                         Terrain/*.dna always left out : only TerrainPainter reads it , in the editor.
                         Everything else in StreamingAssets is left alone.

    Bird Island > Build > Strip For Build (Dry Run)        logs what would be left out, moves nothing.
    Bird Island > Build > Restore Stripped Build Assets    puts everything back if Unity died mid-build
                                                   ( the moves are listed in StrippedForBuild.txt ).

*/
public static class BuildStrip
{
    const string ParkFolder = "Assets/_StrippedForBuild";
    const string ManifestPath = "StrippedForBuild.txt";

    // Resources.Load( "..." ) paths used by game code. Add to this when code loads something new by name.
    static readonly string[] KeepResources = {
        "God",
        "IslandCrystalsNeeded",
        "PerfController",
        "BirdCapture/", // BirdCapture's gamepad overlay art
        "ColorMaps/GlobalColorMap",
        "Shaders/CrystalDropShaders/",
        "Shaders/Debug/BuildShardGrid",
        "XTRAS/Texturina-VariableFont_opsz,wght SDF",
        "XTRAS/GUI TEXT",
        "Prefabs/God",                              // Portal
        "postProcessing/Clouds/",                   // CloudsEffect's default 3D noise
        "postProcessing/LUTs/",                     // PostParameters lutPreset
        "ISLANDS/Mountain/Textures/snowNormalMap",  // MemoriesEffect's default normal map
        "WrenMain",                                 // Realtime.Instantiate( WrenMaker.AvatarPrefabName ) , Normcore loads by name
        "TargetMark",                               // Realtime.Instantiate( WrenTargetingSystem.guidePrefabName )
    };

    // never parked : code, and shaders that get found by name
    static readonly string[] KeepExtensions = { ".cs" , ".asmdef" , ".shader" , ".compute" , ".cginc" , ".hlsl" , ".shadergraph" , ".shadersubgraph" };


    [MenuItem( "Bird Island/Build/Strip For Build (Dry Run)" )]
    public static void DryRun()
    {
        List<string> park = ParkList( BuildScenes() );

        foreach ( var group in park.GroupBy( p => Path.GetDirectoryName( p ).Replace( '\\' , '/' ) ).OrderBy( g => g.Key ) ) {
            Debug.Log( "BuildStrip would leave out " + group.Count() + " files, " + MB( group ) + " MB : " + group.Key
                + "\n" + string.Join( "\n" , group.Select( p => Path.GetFileName( p ) ) ) );
        }

        Debug.Log( "BuildStrip dry run : " + park.Count + " files, " + MB( park ) + " MB would be left out of the build." );
    }


    public static void Strip( string[] scenes )
    {
        Restore();  // anything left over from a build that died

        // never write a new list over one that still has files to put back
        if ( File.Exists( ManifestPath ) ) {
            throw new System.Exception( "BuildStrip: files from the last build aren't all back yet , see the errors above. Not building." );
        }

        List<string> park = ParkList( scenes );
        long mb = MB( park );
        var moves = park.Select( p => new[] { p , ParkFolder + p.Substring( "Assets".Length ).Replace( "/Resources/" , "/_Resources/" ) } ).ToList();

        foreach ( var m in moves ) {
            Directory.CreateDirectory( Path.GetDirectoryName( m[1] ) );
        }
        AssetDatabase.Refresh();

        // written first, so Restore can undo a half finished strip
        File.WriteAllLines( ManifestPath , moves.Select( m => m[0] + "\t" + m[1] ) );
        Move( moves , 0 , 1 );

        Debug.Log( "BuildStrip: left out " + park.Count + " files, " + mb + " MB." );
    }


    [MenuItem( "Bird Island/Build/Restore Stripped Build Assets" )]
    public static void Restore()
    {
        if ( !File.Exists( ManifestPath ) ) return;

        var moves = File.ReadAllLines( ManifestPath ).Select( l => l.Split( '\t' ) ).ToList();
        Move( moves , 1 , 0 );

        // only delete the park folder once nothing but folders are left in it
        bool empty = !Directory.Exists( ParkFolder ) || Directory.GetFiles( ParkFolder , "*" , SearchOption.AllDirectories ).All( f => f.EndsWith( ".meta" ) );

        if ( empty ) {
            AssetDatabase.DeleteAsset( ParkFolder );
            File.Delete( ManifestPath );
            Debug.Log( "BuildStrip: restored " + moves.Count + " files." );
        } else {
            Debug.LogError( "BuildStrip: some files are still in " + ParkFolder + ", see warnings above. " + ManifestPath + " is kept so you can try again." );
        }
    }


    static List<string> ParkList( string[] scenes )
    {
        var all = AssetDatabase.GetAllAssetPaths().Where( p => p.StartsWith( "Assets/" ) && !AssetDatabase.IsValidFolder( p ) ).ToList();

        // Plugins' own Resources are left alone , and so is the folder Normcore makes and deletes during a build
        var resources = all.Where( p => p.Contains( "/Resources/" ) && !p.StartsWith( "Assets/Plugins/" ) && !p.Contains( "/Editor/" )
                                        && !p.StartsWith( "Assets/NormcoreProjectSettingsBuildProcessor/" ) ).ToList();
        var used = new HashSet<string>( AssetDatabase.GetDependencies( scenes.Concat( resources.Where( Keep ) ).ToArray() , true ) );
        var dna = DnaAuditWindow.UsedBy( scenes );

        var park = resources.Where( p => !used.Contains( p ) ).ToList();
        park.AddRange( all.Where( p => p.StartsWith( "Assets/StreamingAssets/DNA/" ) && !dna.Contains( Path.GetFileNameWithoutExtension( p ) ) ) );
        // Terrain/*.dna is TerrainPainter's editable data , only read in the editor ( runInPlayMode is off ) : never shipped
        park.AddRange( all.Where( p => p.StartsWith( "Assets/StreamingAssets/Terrain/" ) ) );
        // SebClouds' saved noise is Resources.Load'ed as "<active scene>_ShapeNoise" : only the build's scenes' noise is ever read
        var sceneNames = scenes.Select( s => Path.GetFileNameWithoutExtension( s ) + "_" ).ToArray();
        park.AddRange( all.Where( p => p.StartsWith( "Assets/Plugins/SebClouds/Resources/" ) && p.EndsWith( "Noise.asset" )
                                       && !sceneNames.Any( n => Path.GetFileName( p ).StartsWith( n ) ) ) );
        return park;
    }


    static bool Keep( string path )
    {
        if ( KeepExtensions.Contains( Path.GetExtension( path ).ToLower() ) ) return true;

        string inResources = path.Substring( path.LastIndexOf( "/Resources/" ) + "/Resources/".Length );
        inResources = Path.ChangeExtension( inResources , null );
        return KeepResources.Any( k => inResources.StartsWith( k ) );
    }


    static void Move( List<string[]> moves , int from , int to )
    {
        // a folder can be gone by now ( Normcore deletes its own after a build ) , and MoveAsset won't make one
        bool madeFolders = false;
        foreach ( var m in moves ) {
            string dir = Path.GetDirectoryName( m[to] );
            if ( File.Exists( m[from] ) && !Directory.Exists( dir ) ) {
                Directory.CreateDirectory( dir );
                madeFolders = true;
            }
        }
        if ( madeFolders ) AssetDatabase.Refresh();

        AssetDatabase.StartAssetEditing();
        try {
            foreach ( var m in moves ) {
                if ( !File.Exists( m[from] ) ) continue;
                // something remade the parked file while it was away ( a Form rewriting its DNA ) : if it is the same , drop the parked copy
                if ( File.Exists( m[to] ) && File.ReadAllBytes( m[to] ).SequenceEqual( File.ReadAllBytes( m[from] ) ) ) { AssetDatabase.DeleteAsset( m[from] ); continue; }
                string error = AssetDatabase.MoveAsset( m[from] , m[to] );
                if ( !string.IsNullOrEmpty( error ) ) Debug.LogWarning( "BuildStrip: " + error );
            }
        }
        finally {
            AssetDatabase.StopAssetEditing();
        }
    }


    static string[] BuildScenes() => EditorBuildSettings.scenes.Where( s => s.enabled ).Select( s => s.path ).ToArray();

    static long MB( IEnumerable<string> paths ) => paths.Where( File.Exists ).Sum( p => new FileInfo( p ).Length ) / ( 1024 * 1024 );
}
