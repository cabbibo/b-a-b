using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/*
    Colour maps ( Resources/ColorMaps ) : one per scene ( ColorMap_<scene>.png, bright on the left, dark on the right ),
    and GlobalColorMap.png with all of them, a 16px band each ( scene i at v = ( i + .5 ) / 16 ), which shaders read
    through SampleColorMap ( Shaders/Chunks/ColorMap.cginc ).

      Bird Island > Misc > Color Maps > Rebuild Global Color Map : after painting any of the scene ones
      import settings for them : no mips, clamped, bilinear, uncompressed ( clean gradients )
      edit mode : sets the global map + the open scene's row, so shaders show the right colours without playing
                  ( playing, God does it )
*/
[InitializeOnLoad]
public class ColorMapTools : AssetPostprocessor
{
    const string Folder = "Assets/Resources/ColorMaps/";
    const int    Rows = 16 , Band = 16 , Width = 256;

    static readonly string[] FallbackScenes = {
        "TheEther" , "TutorialIsland" , "MountainIsland" , "CanyonIsland" , "DesertIsland" , "TreeIsland" , "IslandIsland" ,
        "CaveIsland" , "ValleyIsland" , "ValhallaIsland" , "wholeIsland" , "Activities" , "EmptyScene"
    };

    // the scene order : God's SceneController ( its rows are the scene IDs )
    internal static string[] Scenes()
    {
        var god = AssetDatabase.LoadAssetAtPath<GameObject>( "Assets/Resources/Prefabs/God.prefab" );
        var controller = god != null ? god.GetComponentInChildren<SceneController>( true ) : null;
        return controller != null && controller.scenes != null && controller.scenes.Length > 0 ? controller.scenes : FallbackScenes;
    }

    void OnPreprocessTexture()
    {
        if ( !assetPath.Replace( '\\' , '/' ).StartsWith( Folder ) ) return;

        var importer = (TextureImporter)assetImporter;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.sRGBTexture = true;
        importer.npotScale = TextureImporterNPOTScale.None;
    }

    [MenuItem( "Bird Island/Misc/Color Maps/Rebuild Global Color Map" )]
    public static void RebuildGlobal()
    {
        var scenes = Scenes();
        var atlas = new Texture2D( Width , Rows * Band , TextureFormat.RGB24 , false );
        var grey = new Color[Width];
        for ( int x = 0; x < Width; x++ ) grey[x] = Color.Lerp( Color.white , Color.black , x / ( Width - 1f ) );

        for ( int r = 0; r < Rows; r++ ) {
            Color[] row = grey;

            if ( r < scenes.Length ) {
                string path = Folder + "ColorMap_" + scenes[r] + ".png";

                if ( File.Exists( path ) ) {
                    var tex = new Texture2D( 2 , 2 );
                    tex.LoadImage( File.ReadAllBytes( path ) ); // ( straight from the file : it needn't be readable )
                    row = new Color[Width];
                    for ( int x = 0; x < Width; x++ ) row[x] = tex.GetPixelBilinear( ( x + .5f ) / Width , .5f );
                    Object.DestroyImmediate( tex );
                } else {
                    Debug.LogWarning( "[ColorMaps] No " + path + " : " + scenes[r] + " gets grey" );
                }
            }

            for ( int y = 0; y < Band; y++ ) atlas.SetPixels( 0 , r * Band + y , Width , 1 , row ); // ( row 0 at the bottom : v 0 )
        }

        atlas.Apply();
        File.WriteAllBytes( Folder + "GlobalColorMap.png" , atlas.EncodeToPNG() );
        Object.DestroyImmediate( atlas );

        AssetDatabase.ImportAsset( Folder + "GlobalColorMap.png" );
        Debug.Log( "[ColorMaps] Rebuilt GlobalColorMap from " + Mathf.Min( Rows , scenes.Length ) + " scenes" );
        SetEditModeGlobals();
    }


    /*
        Edit mode : the open scene's colours
    */

    static double nextCheck;

    static ColorMapTools()
    {
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if ( EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.timeSinceStartup < nextCheck ) return;
        nextCheck = EditorApplication.timeSinceStartup + .5;
        SetEditModeGlobals();
    }

    // the toolbar's pick ( StartToolbar ) : a scene's colours over the open scene's, -1 = none. Remembered
    const string OverrideKey = "Wren.ColorMapOverride";

    public static int Override
    {
        get => EditorPrefs.GetInt( OverrideKey , -1 );
        set {
            EditorPrefs.SetInt( OverrideKey , value );
            WrenUtils.God.colorMapOverride = value;
            SetEditModeGlobals();
        }
    }

    static void SetEditModeGlobals()
    {
        WrenUtils.God.colorMapOverride = Override; // ( playing, God uses it )
        if ( Application.isPlaying ) return;

        // picked on the toolbar : that scene's, whatever's open
        if ( Override >= 0 ) {
            Shader.SetGlobalTexture( "_GlobalColorMap" , Resources.Load<Texture>( "ColorMaps/GlobalColorMap" ) );
            Shader.SetGlobalFloat( "_ColorMapRow" , Override );
            return;
        }

        // a scene saying which colours it wants ( SceneColorMap ) : those, the active scene's first
        SceneColorMap chosen = null;
        foreach (var c in Object.FindObjectsOfType<SceneColorMap>()) {
            if ( chosen == null || c.gameObject.scene == SceneManager.GetActiveScene() ) chosen = c;
        }

        if ( chosen != null && chosen.customColorMap != null ) {
            Shader.SetGlobalTexture( "_GlobalColorMap" , chosen.customColorMap ); // ( one map : every row the same )
            Shader.SetGlobalFloat( "_ColorMapRow" , 0 );
            return;
        }

        Shader.SetGlobalTexture( "_GlobalColorMap" , Resources.Load<Texture>( "ColorMaps/GlobalColorMap" ) );

        if ( chosen != null ) {
            Shader.SetGlobalFloat( "_ColorMapRow" , (int)chosen.colors );
            return;
        }

        // the active scene if it's one of the game's, else the first open one that is
        var scenes = Scenes();
        int row = System.Array.IndexOf( scenes , SceneManager.GetActiveScene().name );

        for ( int i = 0; i < SceneManager.sceneCount && row < 0; i++ ) {
            row = System.Array.IndexOf( scenes , SceneManager.GetSceneAt( i ).name );
        }

        Shader.SetGlobalFloat( "_ColorMapRow" , Mathf.Max( 0 , row ) );
    }
}
