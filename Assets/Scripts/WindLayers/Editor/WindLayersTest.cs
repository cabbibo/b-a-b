using System;
using System.Collections.Generic;
using System.IO;
using LivingBirds;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Bird Island > Terrain > Open wind layers test
// The first time it makes the scene : a copy of "new birds test" without the birds , and three layers of wind already painted.
// Your other scenes aren't touched. Delete the scene and open it again to start over.
public static class WindLayersTest
{
    const string From = "Assets/Scenes/USEFUL_SCENES/new birds test.unity";
    const string To   = "Assets/Scenes/USEFUL_SCENES/wind layers test.unity";

    [MenuItem( "Bird Island/Terrain/Open wind layers test" )]
    static void Open()
    {
        if ( Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;
        if ( !File.Exists( To ) && !AssetDatabase.CopyAsset( From , To ) ) {
            Debug.LogError( "[Wind Layers] couldn't copy " + From );
            return;
        }

        var scene = EditorSceneManager.OpenScene( To );
        if ( UnityEngine.Object.FindObjectOfType<WindLayers>() == null ) {
            try { Fill(); } catch ( Exception e ) { Debug.LogException( e ); }
            EditorSceneManager.SaveScene( scene );
        }

        // it can only be played with the wren when it's ticked in Build Settings
        var list = new List<EditorBuildSettingsScene>( EditorBuildSettings.scenes );
        if ( !list.Exists( s => s.path == To ) ) {
            list.Add( new EditorBuildSettingsScene( To , true ) );
            EditorBuildSettings.scenes = list.ToArray();
        }

        WindLayersWindow.Open();
    }

    static void Fill()
    {
        var island = UnityEngine.Object.FindObjectOfType<IslandData>();
        if ( island == null || island.terrain == null ) {
            Debug.LogError( "[Wind Layers] no island in the test scene" );
            return;
        }

        var birds = UnityEngine.Object.FindObjectOfType<Birdscape>();
        if ( birds != null ) birds.birds.Clear();

        island.gameObject.name = "Wind layers island"; // its layers are saved under this name

        var   data = island.terrain.terrainData;
        float peak = island.terrain.transform.position.y + data.bounds.max.y;

        // blowing one way , low enough that the hills poke through it
        Fill( island , "Low : east" , peak * .5f , 32 , ( x , z ) => new Vector3( 1.5f , 0 , 0 ) );

        // and back the other way over the top of them
        Fill( island , "Middle : west" , peak + 60 , 32 , ( x , z ) => new Vector3( -1.5f , 0 , Mathf.Sin( x * 6 ) * .8f ) );

        // a slow whirl with a way up in the middle
        Fill( island , "High : whirl and lift" , peak + 180 , 64 , ( x , z ) => {
            var   from = new Vector2( x - .5f , z - .5f );
            float r    = from.magnitude;
            float lift = Mathf.Clamp01( 1 - r / .22f );
            float spin = Mathf.Clamp01( r / .1f ) * Mathf.Clamp01( ( .5f - r ) / .15f );
            Vector2 round = r > .001f ? new Vector2( -from.y , from.x ) / r : Vector2.zero;
            return new Vector3( round.x * spin * 2 , lift * lift * 10 , round.y * spin * 2 );
        } );
    }

    // wind( across , along ) goes 0 to 1 over the island
    static void Fill( IslandData island , string name , float height , int resolution , Func<float , float , Vector3> wind )
    {
        var map = WindLayersWindow.AddLayer( island , name , height , resolution ).map;
        for ( int z = 0; z < resolution; z++ ) {
            for ( int x = 0; x < resolution; x++ ) {
                map.Set( x , z , wind( ( x + .5f ) / resolution , ( z + .5f ) / resolution ) );
            }
        }

        EditorUtility.SetDirty( map );
        AssetDatabase.SaveAssetIfDirty( map );
    }
}
