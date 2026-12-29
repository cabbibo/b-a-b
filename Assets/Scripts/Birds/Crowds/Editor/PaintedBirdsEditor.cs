using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace LivingBirds
{
// Painting birds , and flocks on curves. Bird Island > Birds.
[CustomEditor( typeof( PaintedBirds ) )]
public class PaintedBirdsEditor : Editor
{
    // The painter's brushes , called after the birds that live in them.
    public static void BrushNames( List<string> names )
    {
        PaintedBirds p = FindObjectOfType<PaintedBirds>();
        if ( p == null ) return;
        for ( int i = 0; i < names.Count && i < 8; i++ ) {
            string who = string.Join( " + " , p.birds.Where( r => r.bird != null && (int)r.paintedOn == i ).Select( r => r.bird.kind.name ) );
            if ( who != "" ) names[i] = who;
            else names[i] += "  ( nobody yet )";
        }
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        PaintedBirds p = (PaintedBirds)target;
        SerializedProperty rows = serializedObject.FindProperty( "birds" );

        EditorGUILayout.HelpBox( "Pick a bird , say how many the whole island has , press Paint and paint where they live. Darker paint = more of them." , MessageType.None );
        if ( !p.Where( out Terrain t , out IslandData island ) ) EditorGUILayout.HelpBox( "No terrain here." , MessageType.Warning );
        else if ( island == null ) EditorGUILayout.HelpBox( "No IslandData here , so there's nothing to keep the paint in. Only \"Everywhere\" will work." , MessageType.Warning );

        int drop = -1;
        for ( int i = 0; i < rows.arraySize; i++ ) {
            SerializedProperty r = rows.GetArrayElementAtIndex( i );
            using ( new EditorGUILayout.VerticalScope( EditorStyles.helpBox ) ) {
                using ( new EditorGUILayout.HorizontalScope() ) {
                    EditorGUILayout.PropertyField( r.FindPropertyRelative( "bird" ) , GUIContent.none );
                    int on = r.FindPropertyRelative( "paintedOn" ).intValue;
                    using ( new EditorGUI.DisabledScope( on >= 16 || island == null || Application.isPlaying ) )
                        if ( GUILayout.Button( "Paint" , GUILayout.Width( 60 ) ) ) { serializedObject.ApplyModifiedProperties(); TerrainPaintToolWindow.OpenBirds( on ); }
                    if ( GUILayout.Button( "x" , GUILayout.Width( 22 ) ) ) drop = i;
                }
                EditorGUILayout.PropertyField( r.FindPropertyRelative( "howMany" ) );
                r.isExpanded = EditorGUILayout.Foldout( r.isExpanded , "More" , true );
                if ( r.isExpanded ) foreach ( string n in new[] { "paintedOn" , "together" , "runsFromYou" , "wantsThings" } ) EditorGUILayout.PropertyField( r.FindPropertyRelative( n ) );
            }
        }
        if ( drop >= 0 ) rows.DeleteArrayElementAtIndex( drop );
        if ( GUILayout.Button( "Add a bird" ) ) {
            var taken = new HashSet<int>( p.birds.Select( q => (int)q.paintedOn ) );
            rows.arraySize++;
            SerializedProperty r = rows.GetArrayElementAtIndex( rows.arraySize - 1 );
            r.FindPropertyRelative( "bird" ).objectReferenceValue = null;
            r.FindPropertyRelative( "paintedOn" ).intValue = Enumerable.Range( 0 , 8 ).FirstOrDefault( n => !taken.Contains( n ) );
            r.FindPropertyRelative( "howMany" ).intValue = 1000;
            r.FindPropertyRelative( "together" ).intValue = 0;
            r.FindPropertyRelative( "runsFromYou" ).boolValue = true;
            r.FindPropertyRelative( "wantsThings" ).boolValue = true;
        }

        GUILayout.Space( 6 );
        foreach ( string n in new[] { "mostNear" , "mostWithWants" , "mostDrawn" , "farthest" , "newBirdAfter" , "island" , "terrain" , "seed" , "showCount" } ) EditorGUILayout.PropertyField( serializedObject.FindProperty( n ) );
        serializedObject.ApplyModifiedProperties();

        if ( Application.isPlaying ) {
            EditorGUILayout.HelpBox( BirdCrowds.Total.ToString( "N0" ) + " birds in " + BirdCrowds.Flocks.Count.ToString( "N0" ) + " flocks\nDrawn " + BirdCrowds.Drawn.ToString( "N0" ) + "\nReal " + BirdCrowds.Real + " , with wants " + BirdCrowds.Living , MessageType.None );
            Repaint();
        }
    }

    [MenuItem( "Bird Island/Birds/Paint birds on this island" )]
    static void Paint()
    {
        PaintedBirds p = FindObjectOfType<PaintedBirds>();
        if ( p == null ) {
            var go = new GameObject( "Painted birds" );
            Undo.RegisterCreatedObjectUndo( go , "Painted birds" );
            p = go.AddComponent<PaintedBirds>();
            string[] first = { "Starling" , "Swallow" , "Butterfly" , "Goose" };
            int[]    many  = { 4000 , 1500 , 2000 , 400 };
            List<LivingBirdSO> all = LivingBirdsMenu.All();
            for ( int i = 0; i < first.Length; i++ ) {
                LivingBirdSO b = all.Find( q => q.kind.name == first[i] );
                if ( b != null ) p.birds.Add( new PaintedBirds.Row { bird = b , howMany = many[i] , paintedOn = (PaintedOn)i } );
            }
            EditorSceneManager.MarkSceneDirty( go.scene );
        }
        Selection.activeGameObject = p.gameObject;
        EditorGUIUtility.PingObject( p );
    }

    [MenuItem( "Bird Island/Birds/New flock on a curve" )]
    static void Route()
    {
        // on the curve you've selected , or a new one round what you're looking at
        GameObject go = Selection.activeGameObject;
        if ( go == null || go.GetComponent<SplineContainer>() == null || go.GetComponent<BirdRoute>() != null ) {
            go = new GameObject( "Flock on a curve" );
            Undo.RegisterCreatedObjectUndo( go , "Flock on a curve" );
            Vector3 at = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            Terrain t = Terrain.activeTerrain;
            if ( t != null ) at.y = t.transform.position.y + t.SampleHeight( at );
            go.transform.position = at + Vector3.up * 50f;
            var c = go.AddComponent<SplineContainer>();
            Spline s = c.Spline;
            s.Clear();
            for ( int i = 0; i < 6; i++ ) { float a = i * Mathf.PI / 3f , r = i % 2 == 0 ? 160f : 120f; s.Add( new BezierKnot( new Vector3( Mathf.Sin( a ) * r , i % 3 * 8f , Mathf.Cos( a ) * r ) ) , TangentMode.AutoSmooth ); }
            s.Closed = true;
        }
        BirdRoute b = Undo.AddComponent<BirdRoute>( go );
        b.bird = LivingBirdsMenu.All().Find( q => q.kind.name == "Goose" );
        EditorSceneManager.MarkSceneDirty( go.scene );
        Selection.activeGameObject = go;
    }
}
}
