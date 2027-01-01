using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CrystalBirds;
using LivingBirds;
using Plants;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Biomes
{
// Biomes in the Terrain Painter , their files , and putting out what there is to do.
public static class BiomesGUI
{
    public static List<BiomeSO> All() => AssetDatabase.FindAssets( "t:BiomeSO" ).Select( g => AssetDatabase.LoadAssetAtPath<BiomeSO>( AssetDatabase.GUIDToAssetPath( g ) ) ).Where( b => b != null ).OrderBy( b => b.name ).ToList();
    public static PaintedBiomes Here() => Object.FindObjectOfType<PaintedBiomes>();

    // The scene's biomes , and somebody to grow the plants and fly the birds.
    public static PaintedBiomes Make( IslandData island )
    {
        if ( Here() is PaintedBiomes had ) return had;
        if ( island == null ) island = Object.FindObjectOfType<IslandData>();
        if ( island == null ) return null;
        var go = new GameObject( "Biomes" );
        EditorSceneManager.MoveGameObjectToScene( go , island.gameObject.scene );
        Undo.RegisterCreatedObjectUndo( go , "Biomes" );
        if ( PlantsGUI.Here() == null ) PlantsGUI.Make( island );
        PaintedBirdsEditor.Make();
        go.SetActive( false );
        PaintedBiomes b = go.AddComponent<PaintedBiomes>();
        b.island = island;
        go.SetActive( true );
        Dirty( b );
        return b;
    }

    public static void Dirty( PaintedBiomes b )
    {
        b.Sync();
        if ( Application.isPlaying ) return;
        foreach ( Object o in new Object[] { b , PlantsGUI.Here() , Object.FindObjectOfType<PaintedBirds>() } ) if ( o != null ) { EditorUtility.SetDirty( o ); if ( PrefabUtility.IsPartOfPrefabInstance( o ) ) PrefabUtility.RecordPrefabInstancePropertyModifications( o ); }
        EditorSceneManager.MarkSceneDirty( b.gameObject.scene );
        SceneView.RepaintAll();
    }

    // ── in the Terrain Painter ───────────────────────────────────────────────────────────────────
    // Everything there is in a biome that has its own value where it's painted
    public class Thing { public PaintedBiomes.What what; public Object thing; public float type , part; public string name; public Color color; }
    public static List<Thing> Things( BiomeSO m )
    {
        var l = new List<Thing>();
        void Add( PaintedBiomes.What w , Object t , float type , string name , float part )
        {
            if ( !l.Exists( q => q.what == w && q.thing == t && q.type == type ) ) l.Add( new Thing { what = w , thing = t , type = type , name = name , part = part , color = Color.HSVToRGB( Mathf.Repeat( .08f + l.Count * .381966f , 1f ) , .7f , 1f ) } );
        }
        foreach ( BiomeSO.Grows g in m.plants )  if ( g.plant != null ) Add( PaintedBiomes.What.Plant , g.plant , 0f , g.plant.name , m.Part( g ) );
        foreach ( BiomeSO.Lives v in m.birds )   if ( v.bird != null )  Add( PaintedBiomes.What.Bird , v.bird , 0f , v.bird.name , m.Part( v ) );
        foreach ( BiomeSO.Gems g in m.crystals ) Add( PaintedBiomes.What.Crystals , null , g.type , "Crystals " + g.type , m.Part( g ) );
        return l;
    }

    static List<BiomeSO> known; static double looked;
    static readonly HashSet<BiomeSO> open = new HashSet<BiomeSO>();

    // Every biome you've made , with what's in it under each. Picking one that isn't on this island yet puts it there.
    // brush: -1 = none. cleared: the brushes whose paint has to go
    public static int Pick( PaintedBiomes b , IslandData island , int brush , out List<int> cleared )
    {
        cleared = new List<int>();
        PaintedBiomes.Brush now = b != null && brush >= 0 && brush < b.brushes.Count ? b.brushes[brush] : null;
        if ( known == null || Event.current.type == EventType.Layout && EditorApplication.timeSinceStartup - looked > 2.0 ) { known = All(); looked = EditorApplication.timeSinceStartup; }

        int Choose( BiomeSO m , PaintedBiomes.What w , Object t , float type )
        {
            int has = b != null ? b.Find( m , w , t , type ) : -1;
            if ( has >= 0 ) return has;
            if ( Application.isPlaying ) return brush;
            if ( b == null ) b = Make( island );
            if ( b == null ) return brush;
            Undo.RecordObject( b , "Paint a biome" );
            b.FindOrAdd( m );
            has = b.FindOrAdd( m , w , t , type );
            Dirty( b );
            return has;
        }

        GUILayout.Label( "Your biomes" , EditorStyles.boldLabel );
        foreach ( BiomeSO m in known ) {
            if ( m == null ) continue;
            bool here = b != null && b.Find( m ) >= 0 , mine = now != null && now.biome == m;
            using ( new EditorGUILayout.HorizontalScope() ) {
                bool was = open.Contains( m ) , shows = GUILayout.Toggle( was , GUIContent.none , EditorStyles.foldout , GUILayout.Width( 14 ) );
                if ( shows != was ) { if ( shows ) open.Add( m ); else open.Remove( m ); }
                Chip( m.color );
                bool on = mine && now.what == PaintedBiomes.What.Whole;
                if ( GUILayout.Toggle( on , new GUIContent( m.name + ( here ? "" : "   ( not on this island yet )" ) , "Paint all of it at once" ) , EditorStyles.miniButton , GUILayout.Height( 20 ) ) && !on ) { brush = Choose( m , PaintedBiomes.What.Whole , null , 0f ); open.Add( m ); }
                if ( GUILayout.Button( new GUIContent( "Change" , "What it's made of , in the Biome creator" ) , EditorStyles.miniButton , GUILayout.Width( 56 ) ) ) BiomeCreatorWindow.Open( m );
                using ( new EditorGUI.DisabledScope( !here || Application.isPlaying ) ) if ( GUILayout.Button( new GUIContent( "x" , "Off this island , with all of its paint" ) , EditorStyles.miniButton , GUILayout.Width( 22 ) ) && EditorUtility.DisplayDialog( "Biomes" , "Take " + m.name + " and all of its paint off this island? The biome itself stays , for other islands." , "Take it off" , "Keep it" ) ) {
                    Undo.RecordObject( b , "Biome off the island" );
                    for ( int k = 0; k < b.brushes.Count; k++ ) if ( b.brushes[k].biome == m ) { b.brushes[k] = new PaintedBiomes.Brush(); cleared.Add( k ); }
                    Dirty( b );
                    return mine ? -1 : brush;
                }
            }
            if ( !open.Contains( m ) ) continue;
            foreach ( Thing t in Things( m ) ) using ( new EditorGUILayout.HorizontalScope() ) {
                GUILayout.Space( 32 );
                Chip( t.color );
                bool on = mine && now.Is( m , t.what , t.thing , t.type ) , own = b != null && b.Find( m , t.what , t.thing , t.type ) >= 0;
                if ( GUILayout.Toggle( on , new GUIContent( t.name + ( own ? "  *" : "" ) , "Paint only this. The rest of the biome stays as it is" + ( own ? ".  * = it has paint of its own" : "" ) ) , EditorStyles.miniButton ) && !on ) brush = Choose( m , t.what , t.thing , t.type );
                GUILayout.Label( Mathf.RoundToInt( t.part * 100f ) + "%" , EditorStyles.miniLabel , GUILayout.Width( 34 ) );
            }
            if ( here && m.activities.Count > 0 ) using ( new EditorGUILayout.HorizontalScope() ) {
                GUILayout.Space( 32 );
                using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) if ( GUILayout.Button( new GUIContent( "Put out what there is to do" , "Places its activities in the paint , as objects you can move. Save your painting first." ) , EditorStyles.miniButton ) ) PutOut( b , m , true );
            }
        }
        if ( GUILayout.Button( "Make a new biome" ) ) { BiomeCreatorWindow.Open( BiomeCreatorWindow.New() ); known = null; GUIUtility.ExitGUI(); }
        return brush;
    }

    internal static void Chip( Color c ) { Rect r = GUILayoutUtility.GetRect( 14 , 18 , GUILayout.Width( 14 ) ); EditorGUI.DrawRect( new Rect( r.x + 1 , r.y + 3 , 12 , 12 ) , c ); }

    // ── files ────────────────────────────────────────────────────────────────────────────────────

    // One of the biome maps after the first two: an .exr , and what it's kept in. Half floats , because one thing can have more or less than its biome.
    public static void Write( PaintedBiomes b , int nth , string exr , float[] data )
    {
        int n = Mathf.RoundToInt( Mathf.Sqrt( data.Length / 4 ) );
        var c = new Color[n * n];
        for ( int i = 0; i < c.Length; i++ ) c[i] = new Color( data[i * 4] , data[i * 4 + 1] , data[i * 4 + 2] , data[i * 4 + 3] );
        var tex = new Texture2D( n , n , TextureFormat.RGBAFloat , true );
        tex.SetPixels( c );
        Directory.CreateDirectory( Path.GetDirectoryName( exr ) );
        File.WriteAllBytes( exr , tex.EncodeToEXR( Texture2D.EXRFlags.CompressZIP ) );
        Object.DestroyImmediate( tex );
        AssetDatabase.ImportAsset( exr );
        if ( AssetImporter.GetAtPath( exr ) is TextureImporter m && ( !m.isReadable || m.GetDefaultPlatformTextureSettings().format != TextureImporterFormat.RGBAHalf ) ) {
            m.isReadable = true; m.sRGBTexture = false; m.wrapMode = TextureWrapMode.Clamp; m.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings f = m.GetDefaultPlatformTextureSettings(); f.format = TextureImporterFormat.RGBAHalf; m.SetPlatformTextureSettings( f );
            m.SaveAndReimport();
        }
        while ( b.maps.Count <= nth ) b.maps.Add( null );
        b.maps[nth] = AssetDatabase.LoadAssetAtPath<Texture2D>( exr );
        EditorUtility.SetDirty( b );
        EditorSceneManager.MarkSceneDirty( b.gameObject.scene );
    }

    // The painter has saved: count the birds again , and let them move in
    public static void Saved( PaintedBiomes b )
    {
        b.PaintChanged();
        Dirty( b );
        if ( Object.FindObjectOfType<PaintedBirds>() is PaintedBirds p ) p.Changed();
        CrystalBirdGarden.Again();
    }

    // ── what there is to do ──────────────────────────────────────────────────────────────────────
    public static void PutOut( PaintedBiomes b , BiomeSO m , bool ask )
    {
        string name = "To do in " + m.name;
        Transform had = b.transform.Find( name );
        if ( had != null && had.childCount > 0 && ask && !EditorUtility.DisplayDialog( "Biomes" , "There are already " + had.childCount + " things to do in " + m.name + ". Take those away and put out new ones? ( Ctrl+Z brings them back )" , "Put out new ones" , "Leave them" ) ) return;
        int brush = b.Find( m ); IslandData island = b.Island();
        float[] paint = b.PaintOf( brush , out float full );
        if ( paint == null || full <= 0f || island == null ) { if ( ask ) EditorUtility.DisplayDialog( "Biomes" , m.name + " isn't painted here yet , or it isn't saved ( Set To Current )." , "OK" ); return; }
        if ( had != null ) Undo.DestroyObjectImmediate( had.gameObject );
        if ( m.activities.Count == 0 || m.activitiesPer <= 0f ) return;

        var parent = new GameObject( name );
        Undo.RegisterCreatedObjectUndo( parent , "Things to do" );
        parent.transform.SetParent( b.transform , false );
        int     many = Mathf.Clamp( Mathf.RoundToInt( b.Area( brush ) / 1e6f * m.activitiesPer ) , 1 , 60 );
        Terrain t    = island.terrain;
        List<Vector3> at = CrowdPaint.Settle( paint , many , (uint)( b.seed * 7919 + brush * 31 + 1 ) , island.transform.position , b.Size() ).at;
        // as many of each as its share says , not only on average
        var owed = m.activities.Select( a => 0f ).ToArray();
        for ( int i = 0; i < at.Count; i++ ) {
            int best = 0;
            for ( int k = 0; k < owed.Length; k++ ) { owed[k] += m.Part( m.activities[k] ); if ( owed[k] > owed[best] ) best = k; }
            owed[best] -= 1f;
            Vector3 p = at[i];
            p.y = t.transform.position.y + t.SampleHeight( p );
            GameObject from = m.activities[best].prefab;
            var go = from != null ? (GameObject)PrefabUtility.InstantiatePrefab( from , parent.transform ) : new GameObject( "Wakes up " + ( i + 1 ) );
            go.transform.SetParent( parent.transform , false );
            float big = m.activities[best].size * Plants.PlantMath.Vary( m.activities[best].sizeNoise , CrowdMath.Luck( (uint)( b.seed * 7919 + brush * 31 + i * 977 + 3 ) ) );
            go.transform.localScale *= big;
            go.transform.position = p + Vector3.up * ( from != null ? 0f : 4f );
            if ( go.GetComponentInChildren<Activity>( true ) == null && go.GetComponentInChildren<Race>( true ) == null && go.GetComponentInChildren<BiomeTask>( true ) == null ) {
                BiomeTask k = go.AddComponent<BiomeTask>();
                k.wakesWithin *= big;
                k.saveID = m.name + " " + GUID.Generate().ToString().Substring( 0 , 8 );
            }
        }
        b.PaintChanged();
        EditorSceneManager.MarkSceneDirty( b.gameObject.scene );
    }
}

[CustomEditor( typeof( PaintedBiomes ) )]
public class PaintedBiomesEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var b = (PaintedBiomes)target;
        for ( int i = 0; i < b.brushes.Count; i++ ) if ( b.brushes[i].biome != null ) using ( new EditorGUILayout.HorizontalScope() ) {
            BiomesGUI.Chip( b.brushes[i].biome.color );
            GUILayout.Label( b.NameOf( i ) );
            if ( Application.isPlaying && b.brushes[i].what == PaintedBiomes.What.Whole ) GUILayout.Label( Mathf.RoundToInt( b.Alive( b.brushes[i].biome ) * 100f ) + "% alive" , EditorStyles.miniLabel , GUILayout.Width( 70 ) );
            using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) if ( GUILayout.Button( "Paint" , GUILayout.Width( 50 ) ) ) TerrainPaintToolWindow.OpenBiome( i );
        }
        if ( GUILayout.Button( "Biome creator" ) ) BiomeCreatorWindow.Open( null );
        PaintedBiomes.ShowBefore = EditorGUILayout.ToggleLeft( "Show how it is before anything's done ( while you edit )" , PaintedBiomes.ShowBefore );
        if ( Application.isPlaying ) Repaint();
        serializedObject.Update();
        EditorGUILayout.PropertyField( serializedObject.FindProperty( "island" ) );
        EditorGUILayout.PropertyField( serializedObject.FindProperty( "seed" ) );
        serializedObject.ApplyModifiedProperties();
    }
}
}
