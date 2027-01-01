using System;
using System.Collections.Generic;
using System.IO;
using LivingBirds;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Plants
{
// Bird Island > Terrain > Flowers and grass > Open the painting test
// The first time it makes the scene: a copy of "new birds test" with flowers , grass and bird food already painted , and a few
// birds that eat it. Your other scenes aren't touched. Delete the scene and open it again to start over.
public static class PlantsTest
{
    const string FROM = "Assets/Scenes/USEFUL_SCENES/new birds test.unity";
    const string TO   = "Assets/Scenes/USEFUL_SCENES/flowers grass and food test.unity";
    const int    N    = PaintedBirdsTest.N;

    [MenuItem( "Bird Island/Terrain/Flowers and grass/Open the painting test" )]
    static void Open()
    {
        if ( Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;
        if ( !File.Exists( TO ) && !AssetDatabase.CopyAsset( FROM , TO ) ) { Debug.LogError( "[Plants] couldn't copy " + FROM ); return; }
        var scene = EditorSceneManager.OpenScene( TO );
        if ( PlantsGUI.Here() == null ) {
            try { Fill(); } catch ( Exception e ) { Debug.LogException( e ); }
            EditorSceneManager.SaveScene( scene );
        }
        // it can only be played with the wren when it's ticked in Build Settings
        var list = new List<EditorBuildSettingsScene>( EditorBuildSettings.scenes );
        if ( !list.Exists( s => s.path == TO ) ) { list.Add( new EditorBuildSettingsScene( TO , true ) ); EditorBuildSettings.scenes = list.ToArray(); }
        TerrainPaintToolWindow.OpenPlants( 0 );
    }

    static void Fill()
    {
        IslandData island = UnityEngine.Object.FindObjectOfType<IslandData>();
        Terrain    t      = island != null ? island.terrain : null;
        Birdscape  scape  = UnityEngine.Object.FindObjectOfType<Birdscape>();
        if ( t == null ) { Debug.LogError( "[Plants] no island in " + FROM ); return; }

        // birds you can watch eat: some for every food
        if ( scape != null ) {
            var eaters = new Dictionary<string , int> { { "Starling" , 30 } , { "Finch" , 12 } , { "Butterfly" , 24 } , { "Hummingbird" , 8 } , { "Swallow" , 16 } , { "Heron" , 4 } , { "Goose" , 9 } };
            scape.birds.Clear();
            foreach ( LivingBirdSO b in LivingBirdsMenu.All() ) if ( eaters.TryGetValue( b.kind.name , out int n ) ) scape.birds.Add( new Birdscape.Living { bird = b , howMany = n } );
            EditorUtility.SetDirty( scape );
        }

        island.gameObject.name = "Flowers grass and food island";      // its paint is saved under this name
        float       sea = scape != null ? scape.water : 0f;
        TerrainData d   = t.terrainData;
        float       at  = t.transform.position.y;
        var a = new float[N * N * 4];
        var b2 = new float[N * N * 4];
        var food = new float[N * N * 4];
        Ready( a , b2 , food , ( u , v ) => at + d.GetInterpolatedHeight( u , v ) - sea , ( u , v ) => d.GetSteepness( u , v ) );
        string name = island.gameObject.name;
        island.plantMap1   = PaintedBirdsTest.Write( name + "_PlantPainter1" , a );
        island.plantMap2   = PaintedBirdsTest.Write( name + "_PlantPainter2" , b2 );
        island.birdFoodMap = PaintedBirdsTest.Write( name + "_BirdFood" , food );
        EditorUtility.SetDirty( island );
        PlantsGUI.Make( island );
    }

    // Something to look at before you've painted anything. "up" is height over the sea.
    static void Ready( float[] a , float[] b , float[] food , Func<float , float , float> up , Func<float , float , float> steep )
    {
        float Patch( float u , float v , float often , float seed , float from , float to ) =>
            Mathf.SmoothStep( 0f , 1f , Mathf.InverseLerp( from , to , Mathf.PerlinNoise( u * often + seed , v * often + seed * 1.7f ) * .75f + Mathf.PerlinNoise( u * often * 3.1f + seed * 2.3f , v * often * 3.1f + seed ) * .25f ) );
        for ( int j = 0; j < N; j++ ) for ( int i = 0; i < N; i++ ) {
            float u = ( i + .5f ) / N , v = ( j + .5f ) / N , h = up( u , v ) , s = steep( u , v );
            float land = Mathf.InverseLerp( 1f , 3f , h ) , gentle = Mathf.InverseLerp( 42f , 32f , s );
            int   k    = ( j * N + i ) * 4;
            float straw = land * gentle * Patch( u , v , 9f , 5.2f , .52f , .58f );
            float open  = land * gentle * ( 1f - straw );
            a[k]        = open * Patch( u , v , 8f , 1.3f , .42f , .5f );                                             // meadow
            a[k + 1]    = open * Patch( u , v , 10f , 11.4f , .58f , .64f );                                            // pink
            a[k + 2]    = land * Mathf.InverseLerp( 18f , 30f , h ) * gentle * Patch( u , v , 12f , 21.9f , .4f , .48f );      // fire on the hills
            a[k + 3]    = open * Mathf.InverseLerp( 14f , 5f , h ) * Patch( u , v , 12f , 31.7f , .48f , .55f );         // purple near the shore
            b[k]        = open * Patch( u , v , 8f , 41.1f , .3f , .42f );                                            // green grass
            b[k + 1]    = straw;
            b[k + 2]    = land * Mathf.InverseLerp( 24f , 32f , s ) * Mathf.InverseLerp( 54f , 46f , s ) * Patch( u , v , 12f , 51.3f , .4f , .5f );      // gold on the steep
            b[k + 3]    = Mathf.InverseLerp( .8f , 1.6f , h ) * Mathf.InverseLerp( 7f , 4f , h ) * Patch( u , v , 14f , 61.9f , .5f , .6f );               // pale along the beach
            food[k]     = straw;                                                                                       // seeds in the straw
            food[k + 1] = 0f;                                                                                          // nectar: the flowers have it
            food[k + 2] = open * Patch( u , v , 11f , 71.2f , .54f , .6f );                                             // clouds of bugs
            food[k + 3] = Mathf.InverseLerp( -9f , -6f , h ) * Mathf.InverseLerp( 0f , -.3f , h ) * Patch( u , v , 12f , 81.5f , .58f , .64f );            // fish off some of the beaches
        }
    }
}
}
