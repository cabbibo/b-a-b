using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
// Bird Island > Birds > Open bird manager test
// The first time it makes the scene: a copy of "new birds test" with every kind still in it , a painted flock of starlings ,
// and an oasis whose birds aren't there until you fly up to the pillar in the middle. Your other scenes aren't touched.
// Delete the scene and open it again to start over.
public static class BirdManagerTest
{
    const string FROM = "Assets/Scenes/USEFUL_SCENES/new birds test.unity";
    const string TO   = "Assets/Scenes/USEFUL_SCENES/bird manager test.unity";
    const int    N    = PaintedBirdsTest.N;
    const float  WIDE = 75f;        // the oasis

    [MenuItem( "Bird Island/Birds/Open bird manager test" , false , -19 )]
    static void Open()
    {
        if ( Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;
        if ( !File.Exists( TO ) && !AssetDatabase.CopyAsset( FROM , TO ) ) { Debug.LogError( "[Bird manager] couldn't copy " + FROM ); return; }
        var scene = EditorSceneManager.OpenScene( TO );
        if ( UnityEngine.Object.FindObjectOfType<BirdManager>() == null ) {
            try { Fill(); } catch ( Exception e ) { Debug.LogException( e ); }
            EditorSceneManager.SaveScene( scene );
        }
        // it can only be played with the wren when it's ticked in Build Settings
        var list = new List<EditorBuildSettingsScene>( EditorBuildSettings.scenes );
        if ( !list.Exists( s => s.path == TO ) ) { list.Add( new EditorBuildSettingsScene( TO , true ) ); EditorBuildSettings.scenes = list.ToArray(); }
        BirdManagerWindow.Open();
    }

    static void Fill()
    {
        IslandData island = UnityEngine.Object.FindObjectOfType<IslandData>();
        Terrain    t      = island != null ? island.terrain : Terrain.activeTerrain;
        Birdscape  scape  = UnityEngine.Object.FindObjectOfType<Birdscape>();
        List<LivingBirdSO> all = LivingBirdsMenu.All();
        LivingBirdSO Of( string name ) => all.Find( b => b.kind.name == name );

        var go = new GameObject( "Bird manager" );
        PaintedBirds p = go.AddComponent<PaintedBirds>();
        BirdManager  m = go.AddComponent<BirdManager>();
        p.island = island;
        void Row( string name , int howMany , PaintedOn on ) { if ( Of( name ) != null ) p.birds.Add( new PaintedBirds.Row { bird = Of( name ) , howMany = howMany , paintedOn = on } ); }
        Row( "Starling" , 2000 , PaintedOn.Birds1 );
        Row( "Bee-eater" , 200 , PaintedOn.Area1 );
        Row( "Butterfly" , 300 , PaintedOn.Area1 );
        Row( "Flamingo" , 60 , PaintedOn.Area1 );
        var oasis = new BirdArea { name = "Oasis" , paint = PaintedOn.Area1 };
        m.areas.Add( oasis );
        if ( island == null || t == null ) return;

        island.gameObject.name = "Bird manager test island";        // its paint is saved under this name
        float       sea = scape != null ? scape.water : 0f;
        TerrainData d   = t.terrainData;
        Vector3     at  = t.transform.position , size = d.size;
        float Up( float x , float z ) => at.y + d.GetInterpolatedHeight( ( x - at.x ) / size.x , ( z - at.z ) / size.z );

        // somewhere low , dry and flat , a short flight from where you start
        BirdTestCamera start = UnityEngine.Object.FindObjectOfType<BirdTestCamera>();
        Vector3 from = start != null ? start.transform.position : at + size * .5f , here = from;
        float   best = float.MaxValue;
        for ( int j = 4; j < 60; j++ ) for ( int i = 4; i < 60; i++ ) {
            float x = at.x + size.x * i / 64f , z = at.z + size.z * j / 64f , y = Up( x , z );
            if ( y < sea + 2f ) continue;
            float rough = 0f , far = new Vector2( x - from.x , z - from.z ).magnitude;
            for ( int k = 0; k < 8; k++ ) rough += Mathf.Abs( Up( x + Mathf.Sin( k * .785f ) * WIDE * .6f , z + Mathf.Cos( k * .785f ) * WIDE * .6f ) - y );
            float bad = rough + Mathf.Abs( far - 220f ) * .25f + ( y - sea ) * .3f;
            if ( bad < best ) { best = bad; here = new Vector3( x , y , z ); }
        }

        var birds = new float[N * N * 4];
        var areas = new float[N * N * 4];
        for ( int j = 0; j < N; j++ ) for ( int i = 0; i < N; i++ ) {
            float u = ( i + .5f ) / N , v = ( j + .5f ) / N , x = at.x + u * size.x , z = at.z + v * size.z;
            float up = at.y + d.GetInterpolatedHeight( u , v ) - sea , off = new Vector2( x - here.x , z - here.z ).magnitude;
            int   k  = ( j * N + i ) * 4;
            birds[k] = up > 1f && d.GetSteepness( u , v ) < 28f && off > WIDE * 1.5f ? Mathf.InverseLerp( .5f , .62f , Mathf.PerlinNoise( u * 7f + 3f , v * 7f + 8f ) ) : 0f;
            areas[k] = up > .3f ? Mathf.InverseLerp( WIDE , WIDE * .7f , off ) : 0f;
        }
        island.birdMap1   = PaintedBirdsTest.Write( island.gameObject.name + "_BirdPainter1" , birds );
        island.birdAreas1 = PaintedBirdsTest.Write( island.gameObject.name + "_BirdAreas1" , areas );
        EditorUtility.SetDirty( island );

        // a flock on a curve belongs to the oasis too
        var ring = new List<Vector3>();
        for ( int i = 0; i < 6; i++ ) { float a = i * Mathf.PI / 3f; ring.Add( here + new Vector3( Mathf.Sin( a ) * 110f , 38f + 8f * ( i % 2 ) , Mathf.Cos( a ) * 110f ) ); }
        GameObject geese = PaintedBirdsTest.Curve( "Geese over the oasis" , ring , true , Of( "Goose" ) , 13 , 1 );
        if ( geese != null ) oasis.alsoThese.Add( geese );

        // the switch: a pillar you can see from the air
        var pillar = GameObject.CreatePrimitive( PrimitiveType.Cylinder );
        pillar.name = "Oasis switch";
        UnityEngine.Object.DestroyImmediate( pillar.GetComponent<Collider>() );
        pillar.transform.position   = here + Vector3.up * 14f;
        pillar.transform.localScale = new Vector3( 1.5f , 14f , 1.5f );
        BirdAreaSwitch s = pillar.AddComponent<BirdAreaSwitch>();
        s.area   = "Oasis";
        s.within = 45f;
        EditorUtility.SetDirty( m );
    }
}
}
