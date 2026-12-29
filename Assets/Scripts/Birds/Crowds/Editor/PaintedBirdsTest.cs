using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace LivingBirds
{
// Bird Island > Birds > Open painted birds test
// The first time it makes the scene: a copy of "new birds test" with its birds taken out , some paint already on the land ,
// geese on two curves. Your other scenes aren't touched. Delete the scene and open it again to start over.
public static class PaintedBirdsTest
{
    const string FROM = "Assets/Scenes/USEFUL_SCENES/new birds test.unity";
    const string TO   = "Assets/Scenes/USEFUL_SCENES/painted birds test.unity";
    internal const int N = 1024;       // the painter's size

    [MenuItem( "Bird Island/Birds/Open painted birds test" )]
    static void Open()
    {
        if ( Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;
        if ( !File.Exists( TO ) && !AssetDatabase.CopyAsset( FROM , TO ) ) { Debug.LogError( "[Painted birds] couldn't copy " + FROM ); return; }
        var scene = EditorSceneManager.OpenScene( TO );
        if ( UnityEngine.Object.FindObjectOfType<PaintedBirds>() == null ) {
            try { Fill(); } catch ( Exception e ) { Debug.LogException( e ); }
            EditorSceneManager.SaveScene( scene );
        }
        Selection.activeObject = UnityEngine.Object.FindObjectOfType<PaintedBirds>();
        // it can only be played with the wren when it's ticked in Build Settings
        var list = new List<EditorBuildSettingsScene>( EditorBuildSettings.scenes );
        if ( !list.Exists( s => s.path == TO ) ) { list.Add( new EditorBuildSettingsScene( TO , true ) ); EditorBuildSettings.scenes = list.ToArray(); }
    }

    static void Fill()
    {
        IslandData island = UnityEngine.Object.FindObjectOfType<IslandData>();
        Terrain    t      = island != null ? island.terrain : Terrain.activeTerrain;
        Birdscape  scape  = UnityEngine.Object.FindObjectOfType<Birdscape>();
        if ( scape != null ) scape.birds.Clear();
        List<LivingBirdSO> all = LivingBirdsMenu.All();
        LivingBirdSO Of( string name ) => all.Find( b => b.kind.name == name );

        PaintedBirds p = new GameObject( "Painted birds" ).AddComponent<PaintedBirds>();
        p.island    = island;
        p.showCount = true;
        void Row( string name , int howMany , int brush ) { if ( Of( name ) != null ) p.birds.Add( new PaintedBirds.Row { bird = Of( name ) , howMany = howMany , paintedOn = (PaintedOn)brush } ); }
        Row( "Starling" , 20000 , 0 );
        Row( "Swallow" , 3000 , 1 );
        Row( "Butterfly" , 3000 , 2 );
        Row( "Goose" , 300 , 3 );
        if ( island == null || t == null ) return;

        island.gameObject.name = "Painted birds island";        // its paint is saved under this name
        float sea = scape != null ? scape.water : 0f;
        TerrainData d = t.terrainData;
        var data = new float[N * N * 4];
        for ( int j = 0; j < N; j++ ) for ( int i = 0; i < N; i++ ) {
            float u = ( i + .5f ) / N , v = ( j + .5f ) / N;
            float up    = t.transform.position.y + d.GetInterpolatedHeight( u , v ) - sea , steep = d.GetSteepness( u , v );
            float patch = Mathf.PerlinNoise( u * 7f + 3f , v * 7f + 8f ) , patch2 = Mathf.PerlinNoise( u * 9f + 31f , v * 9f + 17f );
            float land  = Mathf.InverseLerp( .5f , 4f , up );
            int   k     = ( j * N + i ) * 4;
            data[k]     = land * Mathf.InverseLerp( 38f , 22f , steep ) * Mathf.InverseLerp( .48f , .62f , patch );      // starlings: patches of open ground
            data[k + 1] = land * Mathf.InverseLerp( 28f , 42f , steep );                                                 // swallows: steep places
            data[k + 2] = land * Mathf.InverseLerp( 26f , 14f , steep ) * Mathf.InverseLerp( .52f , .66f , patch2 );     // butterflies: other patches
            data[k + 3] = Mathf.InverseLerp( -9f , -2f , up ) * Mathf.InverseLerp( 6f , 2f , up );                       // geese: the shore
        }
        island.birdMap1 = Write( island.gameObject.name + "_BirdPainter1" , data );
        EditorUtility.SetDirty( island );

        // geese round the island , and geese that cross it and are gone
        Vector3 at = t.transform.position , size = d.size;
        float   high = 0f;
        for ( int j = 0; j < 40; j++ ) for ( int i = 0; i < 40; i++ ) high = Mathf.Max( high , at.y + d.GetInterpolatedHeight( ( i + .5f ) / 40f , ( j + .5f ) / 40f ) );
        var ring = new List<Vector3>();
        for ( int i = 0; i < 8; i++ ) {
            float a = i * Mathf.PI / 4f;
            var   q = new Vector3( at.x + size.x * ( .5f + .33f * Mathf.Sin( a ) ) , 0f , at.z + size.z * ( .5f + .33f * Mathf.Cos( a ) ) );
            q.y = Mathf.Max( sea , at.y + t.SampleHeight( q ) ) + 45f + 12f * ( i % 2 );
            ring.Add( q );
        }
        Curve( "Geese round the island" , ring , true , Of( "Goose" ) , 17 , 2 );
        var across = new List<Vector3>();
        for ( int i = 0; i < 4; i++ ) across.Add( new Vector3( at.x + size.x * ( -.25f + .5f * i ) , high + 30f + ( i % 2 ) * 20f , at.z + size.z * ( .2f + .18f * i ) ) );
        Curve( "Geese crossing the sky" , across , false , Of( "Goose" ) , 31 , 2 );
    }

    internal static GameObject Curve( string name , List<Vector3> points , bool round , LivingBirdSO bird , int howMany , int flocks )
    {
        if ( bird == null ) return null;
        var go = new GameObject( name );
        var c  = go.AddComponent<SplineContainer>();
        c.Spline.Clear();
        foreach ( Vector3 q in points ) c.Spline.Add( new BezierKnot( q ) , TangentMode.AutoSmooth );
        c.Spline.Closed = round;
        BirdRoute r = go.AddComponent<BirdRoute>();
        r.bird = bird; r.howMany = howMany; r.flocks = flocks;
        r.Bake();
        return go;
    }

    // The same two files the Terrain Painter saves , so you can carry on painting from here.
    internal static Texture2D Write( string name , float[] data )
    {
        string dna = Application.dataPath + "/StreamingAssets/Terrain/" + name + ".dna" , exr = "Assets/Terrains/Data/" + name + ".exr";
        Directory.CreateDirectory( Path.GetDirectoryName( dna ) );
        Directory.CreateDirectory( Path.GetDirectoryName( exr ) );
        using ( var s = new FileStream( dna , FileMode.Create ) ) new BinaryFormatter().Serialize( s , data );
        var c = new Color[N * N];
        for ( int i = 0; i < c.Length; i++ ) c[i] = new Color( data[i * 4] , data[i * 4 + 1] , data[i * 4 + 2] , data[i * 4 + 3] );
        var tex = new Texture2D( N , N , TextureFormat.RGBAFloat , true );
        tex.SetPixels( c );
        tex.Apply( true );
        File.WriteAllBytes( exr , tex.EncodeToEXR( Texture2D.EXRFlags.OutputAsFloat ) );
        UnityEngine.Object.DestroyImmediate( tex );
        AssetDatabase.ImportAsset( exr );
        if ( AssetImporter.GetAtPath( exr ) is TextureImporter m ) {
            m.isReadable = true; m.sRGBTexture = false; m.wrapMode = TextureWrapMode.Clamp; m.textureCompression = TextureImporterCompression.Uncompressed;
            m.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>( exr );
    }
}
}
