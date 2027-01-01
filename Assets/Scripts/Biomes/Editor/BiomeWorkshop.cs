using System;
using System.Collections.Generic;
using System.IO;
using LivingBirds;
using UnityEditor;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Biomes
{
// Bird Island > Biomes > Biome workshop
// A flat piece of land with a box of every biome there is , side by side , each with its name in front. A new biome gets the next box.
//
// The first time it makes the scene: a copy of "new birds test" with land of its own. Your other scenes aren't touched. Delete the
// scene and open it again to start over. The boxes are ordinary paint , so you can paint on from there.
public static class BiomeWorkshop
{
    const string FROM = "Assets/Scenes/USEFUL_SCENES/new birds test.unity";
    const string TO   = "Assets/Scenes/USEFUL_SCENES/Biome workshop.unity";
    const string LAND = "Assets/Terrains/Biome workshop terrain.asset";
    const int    N    = 1024;
    const float  BOX = 120f , GAP = 36f , DRY = 12f;       // DRY: how high over the sea the land is

    [MenuItem( "Bird Island/Biomes/Biome workshop" , false , 1 )]
    public static void Open()
    {
        if ( Application.isPlaying ) return;
        TerrainPaintToolWindow.SaveFirst();
        if ( !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;
        if ( !File.Exists( TO ) && !AssetDatabase.CopyAsset( FROM , TO ) ) { Debug.LogError( "[Biomes] couldn't copy " + FROM ); return; }
        // the scenes that were open stay in the hierarchy , unloaded
        var open = EditorSceneManager.GetSceneManagerSetup().Where( s => s.path != "" && s.path != TO ).ToList();
        foreach ( SceneSetup s in open ) s.isLoaded = s.isActive = false;
        open.Add( new SceneSetup { path = TO , isLoaded = true , isActive = true } );
        EditorSceneManager.RestoreSceneManagerSetup( open.ToArray() );
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath( TO );
        BiomeExamples.MakeIfNone();
        try {
            if ( BiomesGUI.Here() == null ) Lay();
            AddMissing();
        } catch ( Exception e ) { Debug.LogException( e ); }
        EditorSceneManager.SaveScene( scene );
        // it can only be played with the wren when it's ticked in Build Settings
        var list = new List<EditorBuildSettingsScene>( EditorBuildSettings.scenes );
        if ( !list.Exists( s => s.path == TO ) ) { list.Add( new EditorBuildSettingsScene( TO , true ) ); EditorBuildSettings.scenes = list.ToArray(); }
        BiomeCreatorWindow.Open( null );
        Look( 0 , true );
    }

    static bool IsOpen => UnityEngine.SceneManagement.SceneManager.GetSceneByPath( TO ).isLoaded;

    // A biome was made just now: if the workshop is open it gets its box straight away , or else the next time it's opened
    public static void Add( BiomeSO b )
    {
        if ( !IsOpen || Application.isPlaying || BiomesGUI.Here() == null ) return;
        TerrainPaintToolWindow.SaveFirst();
        AddMissing();
        Look( Boxes( BiomesGUI.Here() ).childCount - 1 , false );
    }

    // ── the land ─────────────────────────────────────────────────────────────────────────────────
    static void Lay()
    {
        IslandData island = UnityEngine.Object.FindObjectOfType<IslandData>();
        Terrain    t      = island != null ? island.terrain : null;
        if ( t == null ) throw new Exception( "[Biomes] there's no island in " + FROM );
        Birdscape scape = UnityEngine.Object.FindObjectOfType<Birdscape>();
        float     sea   = Crest.OceanRenderer.Instance != null ? Crest.OceanRenderer.Instance.SeaLevel : scape != null ? scape.water : 0f;
        if ( scape != null ) { scape.birds.Clear(); EditorUtility.SetDirty( scape ); }

        // its own copy , so the other scene keeps its hills
        if ( !File.Exists( LAND ) && !AssetDatabase.CopyAsset( AssetDatabase.GetAssetPath( t.terrainData ) , LAND ) ) throw new Exception( "[Biomes] couldn't copy the terrain" );
        var d = AssetDatabase.LoadAssetAtPath<TerrainData>( LAND );
        int n = d.heightmapResolution;
        var h = new float[n , n];
        for ( int z = 0; z < n; z++ ) for ( int x = 0; x < n; x++ ) {
            float u = x / ( n - 1f ) , v = z / ( n - 1f ) , edge = Mathf.Min( Mathf.Min( u , 1f - u ) , Mathf.Min( v , 1f - v ) );
            float y = sea + DRY + ( Mathf.PerlinNoise( u * 14f + 3f , v * 14f + 8f ) - .5f ) * 5f;
            y = Mathf.Lerp( sea - 12f , y , Mathf.SmoothStep( 0f , 1f , edge / .06f ) );      // a beach all round
            h[z , x] = Mathf.Clamp01( ( y - t.transform.position.y ) / d.size.y );
        }
        d.SetHeights( 0 , 0 , h );
        d.treeInstances = new TreeInstance[0];
        EditorUtility.SetDirty( d );
        t.terrainData = d;
        if ( t.GetComponent<TerrainCollider>() is TerrainCollider c ) { c.terrainData = d; EditorUtility.SetDirty( c ); }
        EditorUtility.SetDirty( t );

        // what stood on the old hills would hang in the air ( this is our own copy of the scene )
        foreach ( string gone in new[] { "Winged homes" , "Bat cave" , "Swallow hall" , "Beehive" , "Swarm of bees" , "Under the hall roof" , "In the mouth of the cave" } ) if ( GameObject.Find( gone ) is GameObject g ) UnityEngine.Object.DestroyImmediate( g );
        // you begin in front of the first row , looking at it
        Vector3 start = island.transform.position + new Vector3( d.size.x * .5f , 0f , d.size.z * .5f - BOX * 1.9f - GAP );
        start.y = t.transform.position.y + t.SampleHeight( start ) + 22f;
        foreach ( string name in new[] { "StartPosition" , "Stand-in bird" } ) if ( GameObject.Find( name ) is GameObject g ) g.transform.SetPositionAndRotation( start , Quaternion.identity );
        if ( GameObject.Find( "Ether Gate (1)" ) is GameObject gate ) { Vector3 p = gate.transform.position; p.y = t.transform.position.y + t.SampleHeight( p ); gate.transform.position = p; }

        island.gameObject.name = "Biome workshop island";       // its paint is saved under this name
        island.plantMap1 = island.plantMap2 = island.birdMap1 = island.birdMap2 = island.birdFoodMap = island.birdAreas1 = island.birdAreas2 = null;
        EditorUtility.SetDirty( island );
        AssetDatabase.SaveAssets();
        BiomesGUI.Make( island );
    }

    static Transform Boxes( PaintedBiomes b )
    {
        Transform t = b.transform.Find( "Boxes" );
        if ( t == null ) { t = new GameObject( "Boxes" ).transform; t.SetParent( b.transform , false ); }
        return t;
    }

    // rows from the middle of the near side
    static bool Spot( PaintedBiomes b , int i , out Vector3 middle )
    {
        Vector3 size = b.Size(); float each = BOX + GAP , edge = .08f * size.x;
        int across = Mathf.Max( 1 , Mathf.FloorToInt( ( size.x - edge * 2f ) / each ) ) , rows = Mathf.Max( 1 , Mathf.FloorToInt( ( size.z - edge * 2f ) / each ) );
        int side = Mathf.Min( across , 5 );
        int x = i % side , z = i / side;
        middle = b.Island().transform.position + new Vector3( size.x * .5f + ( x - ( side - 1 ) * .5f ) * each , 0f , size.z * .5f + ( z - 1f ) * each );
        return z - 1 <= rows / 2;
    }

    // ── the boxes ────────────────────────────────────────────────────────────────────────────────
    static void AddMissing()
    {
        PaintedBiomes b = BiomesGUI.Here(); IslandData island = b != null ? b.Island() : null;
        if ( island == null || island.terrain == null ) return;
        Transform boxes = Boxes( b );
        var fresh = new List<( BiomeSO of , int brush , Vector3 at )>();
        foreach ( BiomeSO m in BiomesGUI.All() ) {
            if ( b.Find( m ) >= 0 ) continue;
            if ( !Spot( b , boxes.childCount , out Vector3 at ) ) { Debug.LogWarning( "[Biomes] there's no room left in the workshop for " + m.name + "." ); break; }
            fresh.Add( ( m , b.FindOrAdd( m ) , at ) );
            Sign( boxes , island.terrain , m , at );
        }
        if ( fresh.Count == 0 ) return;

        // every map is written once , however many boxes are in it
        Vector3 from = island.transform.position , size = b.Size();
        var maps = new SortedDictionary<int , float[]>();
        foreach ( var f in fresh ) {
            int nth = ( f.brush - PaintedBiomes.OLD ) / 4 , channel = f.brush % 4;
            if ( !maps.TryGetValue( nth , out float[] p ) ) maps[nth] = p = Read( nth < b.maps.Count ? b.maps[nth] : null );
            float half = BOX * .5f , soft = Mathf.Max( 3f , size.x / N * 1.5f );
            for ( int z = 0; z < N; z++ ) for ( int x = 0; x < N; x++ ) {
                float wx = from.x + ( x + .5f ) / N * size.x , wz = from.z + ( z + .5f ) / N * size.z;
                float d = Mathf.Max( Mathf.Abs( wx - f.at.x ) , Mathf.Abs( wz - f.at.z ) );
                p[( z * N + x ) * 4 + channel] = Mathf.Clamp01( ( half - d ) / soft );      // ( whatever a biome that's gone left behind goes too )
            }
        }
        foreach ( var m in maps ) BiomesGUI.Write( b , m.Key , "Assets/Terrains/Data/" + island.gameObject.name + "_BiomePainter" + ( m.Key + 3 ) + ".exr" , m.Value );
        BiomesGUI.Saved( b );
        foreach ( Plants.PaintedPlants p in UnityEngine.Object.FindObjectsOfType<Plants.PaintedPlants>() ) p.Begin();
        foreach ( var f in fresh ) BiomesGUI.PutOut( b , f.of , false );
        TerrainPaintToolWindow.ReadAgain();
        BiomesGUI.Dirty( b );
    }

    static float[] Read( Texture2D map )
    {
        var p = new float[N * N * 4];
        if ( map == null || !map.isReadable || map.width != N ) return p;
        Color[] c = map.GetPixels();
        for ( int i = 0; i < c.Length; i++ ) { p[i * 4] = c[i].r; p[i * 4 + 1] = c[i].g; p[i * 4 + 2] = c[i].b; p[i * 4 + 3] = c[i].a; }
        return p;
    }

    static void Sign( Transform boxes , Terrain t , BiomeSO m , Vector3 at )
    {
        var go = new GameObject( m.name );
        go.transform.SetParent( boxes , false );
        Vector3 p = at - Vector3.forward * ( BOX * .5f + 8f );
        p.y = t.transform.position.y + t.SampleHeight( p ) + 7f;
        go.transform.position = p;
        TextMesh s = go.AddComponent<TextMesh>();
        s.font = Resources.GetBuiltinResource<Font>( "LegacyRuntime.ttf" );
        go.GetComponent<MeshRenderer>().sharedMaterial = s.font.material;
        s.text = m.name; s.anchor = TextAnchor.MiddleCenter; s.alignment = TextAlignment.Center; s.fontSize = 90; s.characterSize = 1f; s.color = Color.Lerp( m.color , Color.white , .5f );
    }

    static void Look( int box , bool wide )
    {
        SceneView v = SceneView.lastActiveSceneView; PaintedBiomes b = BiomesGUI.Here();
        if ( v == null || b == null || !Spot( b , Mathf.Max( 0 , box ) , out Vector3 at ) ) return;
        if ( wide ) Spot( b , 2 , out at );
        Terrain t = b.Island().terrain;
        at.y = t.transform.position.y + t.SampleHeight( at );
        v.LookAt( at , Quaternion.Euler( 28f , 0f , 0f ) , wide ? 330f : 90f );
    }
}
}
