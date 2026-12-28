using LivingBirds;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Bird Island > Birds > Feathered. Birds made the way your bird is made.
public static class FeatherBirdMenu
{
    const string LOOKS = "Assets/Resources/DesignConfigs/BirdBodies/Feathered/" , BODIES = "Assets/Resources/DesignConfigs/BirdBodies/" , BIRDS = "Assets/Resources/DesignConfigs/LivingBirds/";

    [MenuItem( "Bird Island/Birds/Feathered/Put hoopoes in this scene" )]
    static void Hoopoes() { Put( "Hoopoe" , 12 ); }

    // four of every kind that has a look in the Feathered folder , and a mind of the same name
    [MenuItem( "Bird Island/Birds/Feathered/Put four of every kind in this scene" )]
    static void Everybody() { foreach ( string g in AssetDatabase.FindAssets( "t:FeatherBirdSO" , new[] { LOOKS.TrimEnd( '/' ) } ) ) Put( System.IO.Path.GetFileNameWithoutExtension( AssetDatabase.GUIDToAssetPath( g ) ) , 4 ); }

    static void Put( string name , int howMany )
    {
        LivingBirdSO bird = AssetDatabase.LoadAssetAtPath<LivingBirdSO>( BIRDS + name + ".asset" );
        if ( bird == null ) return;
        Birdscape b = Object.FindObjectOfType<Birdscape>();
        if ( b == null ) {
            var go = new GameObject( "Living birds" );
            Undo.RegisterCreatedObjectUndo( go , "Feathered birds" );
            b = go.AddComponent<Birdscape>();
            Terrain t = Terrain.activeTerrain;
            if ( t != null ) { b.terrain = t; go.transform.position = t.transform.position + Vector3.Scale( t.terrainData.size , new Vector3( .5f , 0f , .5f ) ); b.reach = Mathf.Min( 300f , t.terrainData.size.x * .5f ); }
        }
        if ( b.birds.Find( l => l.bird == bird ) == null ) { Undo.RecordObject( b , "Feathered birds" ); b.birds.Add( new Birdscape.Living { bird = bird , howMany = howMany } ); EditorUtility.SetDirty( b ); }
        if ( !Application.isPlaying ) EditorSceneManager.MarkSceneDirty( b.gameObject.scene );
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<FeatherBirdSO>( LOOKS + name + ".asset" );
    }

    [MenuItem( "Bird Island/Birds/Feathered/Burst them all" )]
    static void Burst() { FeatherBirds.BurstAll(); }
    [MenuItem( "Bird Island/Birds/Feathered/Burst them all" , true )]
    static bool CanBurst() { return Application.isPlaying; }

    // a new kind needs three things of the same name: how it looks , how it flies , what it wants
    internal static void Another( FeatherBirdSO from )
    {
        string name = from.name + " cousin";
        for ( int i = 2; AssetDatabase.LoadAssetAtPath<Object>( LOOKS + name + ".asset" ) != null; i++ ) name = from.name + " cousin " + i;
        BirdSpeciesSO body = null;
        foreach ( string g in AssetDatabase.FindAssets( from.name + " t:BirdSpeciesSO" , new[] { BODIES.TrimEnd( '/' ) } ) ) { BirdSpeciesSO s = AssetDatabase.LoadAssetAtPath<BirdSpeciesSO>( AssetDatabase.GUIDToAssetPath( g ) ); if ( s.name == from.name ) body = s; }
        if ( body == null ) { Debug.LogWarning( "[FeatherBirds] no species called " + from.name + " to copy." ); return; }
        FeatherBirdSO look = Object.Instantiate( from );
        AssetDatabase.CreateAsset( look , LOOKS + name + ".asset" );
        AssetDatabase.CreateFolder( BODIES.TrimEnd( '/' ) , name );
        BirdSpeciesSO fly = Object.Instantiate( body );
        AssetDatabase.CreateAsset( fly , BODIES + name + "/" + name + ".asset" );
        LivingBirdSO old = AssetDatabase.LoadAssetAtPath<LivingBirdSO>( BIRDS + from.name + ".asset" );
        LivingBirdSO bird = old != null ? Object.Instantiate( old ) : ScriptableObject.CreateInstance<LivingBirdSO>();
        bird.body = fly; bird.kind.name = name;
        AssetDatabase.CreateAsset( bird , BIRDS + name + ".asset" );
        AssetDatabase.SaveAssets();
        Selection.activeObject = look;
    }
}

[CustomEditor( typeof( FeatherBirdSO ) )]
public class FeatherBirdSOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space( 8 );
        if ( Application.isPlaying && GUILayout.Button( "Burst them all" ) ) FeatherBirds.BurstAll();
        if ( GUILayout.Button( "Make another kind like this" ) ) FeatherBirdMenu.Another( (FeatherBirdSO)target );
    }
}
