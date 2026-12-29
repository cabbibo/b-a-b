using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
// Under the brush in the Terrain Painter's Bird Food tab: what it is , and who here eats it.
public static class BirdFoodGUI
{
    static readonly string[] what = {
        "On dry ground. They walk about on it and peck. Owls hunt mice there." ,
        "Every flower under the paint is one to drink from. Where there are no flowers they drink from thin air , so paint some." ,
        "In the air just above. Swallows sweep through it." ,
        "Only under water. Herons and geese wade where it's shallow , the rest dive or dabble further out." };

    [MenuItem( "Bird Island/Birds/Paint what birds eat" )]
    static void Open() => TerrainPaintToolWindow.OpenFood( 0 );

    public static void UnderTheBrush( int brush , IslandData island )
    {
        var f = (BirdFood)Mathf.Clamp( brush , 0 , 3 );
        EditorGUILayout.HelpBox( what[(int)f] , MessageType.None );

        Birdscape    b = Object.FindObjectOfType<Birdscape>();
        PaintedBirds p = Object.FindObjectOfType<PaintedBirds>();
        var kinds = new List<BirdKind>();
        if ( b != null ) kinds.AddRange( b.birds.Where( l => l.bird != null && l.howMany > 0 ).Select( l => l.bird.kind ) );
        if ( p != null ) kinds.AddRange( p.birds.Where( r => r.bird != null && r.howMany > 0 ).Select( r => r.bird.kind ) );
        string who = string.Join( " , " , kinds.Where( k => ( k.eats & PaintedFood.EatenBy( f ) ) != 0 ).Select( k => k.name ).Distinct().OrderBy( n => n ) );
        EditorGUILayout.LabelField( "Who eats it here" , who != "" ? who : "nobody yet" , EditorStyles.wordWrappedLabel );

        if ( b == null ) {
            EditorGUILayout.HelpBox( "Birds only get hungry in a scene with a Birdscape." , MessageType.Warning );
            if ( GUILayout.Button( "Add one ( no birds of its own )" ) ) {
                var go = new GameObject( "Living birds" );
                EditorSceneManager.MoveGameObjectToScene( go , island.gameObject.scene );
                Undo.RegisterCreatedObjectUndo( go , "Living birds" );
                b = go.AddComponent<Birdscape>();
                b.terrain = island.terrain;
                go.transform.position = island.transform.position + Vector3.Scale( island.terrain.terrainData.size , new Vector3( .5f , 0f , .5f ) );
                b.reach = Mathf.Min( 300f , island.terrain.terrainData.size.x * .5f );
                EditorSceneManager.MarkSceneDirty( go.scene );
            }
            return;
        }
        EditorGUI.BeginChangeCheck();
        float back = EditorGUILayout.Slider( new GUIContent( "Grows back" , "1 = about 40 seconds for seeds , 10 for a flower. 2 = twice as long." ) , b.foodGrowsBack , .1f , 5f );
        bool  only = EditorGUILayout.Toggle( new GUIContent( "Only what's painted" , "Off: they also find food wherever the land looks right for it." ) , b.onlyPaintedFood );
        if ( EditorGUI.EndChangeCheck() ) {
            Undo.RecordObject( b , "Bird food" );
            b.foodGrowsBack = back; b.onlyPaintedFood = only;
            EditorUtility.SetDirty( b );
            if ( !Application.isPlaying ) EditorSceneManager.MarkSceneDirty( b.gameObject.scene );
        }
    }
}
}
