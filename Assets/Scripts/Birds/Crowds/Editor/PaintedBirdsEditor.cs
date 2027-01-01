using System.Collections.Generic;
using System.Linq;
using CrystalBirds;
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
            string who = string.Join( " + " , p.birds.Where( r => r.bird != null && (int)r.paintedOn == i ).Select( r => r.bird.kind.name ).Concat( p.crystals.Where( r => r.bird != null && (int)r.paintedOn == i ).Select( r => r.bird.name ) ) );
            if ( who != "" ) names[i] = who;
            else names[i] += "  ( nobody yet )";
        }
    }

    // ── Crystal birds in the paint ───────────────────────────────────────────────────────────────

    // The island's painted birds , made if there are none. Nobody lives in it yet
    public static PaintedBirds Make()
    {
        PaintedBirds p = FindObjectOfType<PaintedBirds>();
        if ( p != null ) return p;
        var go = new GameObject( "Painted birds" );
        IslandData i = FindObjectOfType<IslandData>();
        if ( i != null && go.scene != i.gameObject.scene ) EditorSceneManager.MoveGameObjectToScene( go , i.gameObject.scene );
        Undo.RegisterCreatedObjectUndo( go , "Painted birds" );
        p = go.AddComponent<PaintedBirds>();
        EditorSceneManager.MarkSceneDirty( go.scene );
        return p;
    }

    // a brush nobody has yet. Birds 1 when they're all taken: two kinds can share one
    public static PaintedOn FreeBrush( PaintedBirds p )
    {
        for ( int n = 0; n < 8; n++ ) if ( !p.birds.Exists( r => (int)r.paintedOn == n ) && !p.crystals.Exists( r => (int)r.paintedOn == n ) ) return (PaintedOn)n;
        return PaintedOn.Birds1;
    }

    public static PaintedBirds.Crystals AddCrystals( PaintedBirds p , CrystalBirdSO bird , int howMany , PaintedOn on )
    {
        Undo.RecordObject( p , "Painted crystal birds" );
        var r = new PaintedBirds.Crystals { bird = bird , howMany = howMany , paintedOn = on };
        p.crystals.Add( r );
        Dirty( p );
        return r;
    }

    static void Dirty( PaintedBirds p )
    {
        p.Changed();
        EditorUtility.SetDirty( p );
        if ( PrefabUtility.IsPartOfPrefabInstance( p ) ) PrefabUtility.RecordPrefabInstancePropertyModifications( p );
        if ( !Application.isPlaying ) EditorSceneManager.MarkSceneDirty( p.gameObject.scene );
    }

    // One line for each: who , how many , and off to paint. Only the ones of one brush , or everybody
    public static void CrystalRows( PaintedBirds p , PaintedOn? of )
    {
        for ( int i = 0; i < p.crystals.Count; i++ ) {
            PaintedBirds.Crystals r = p.crystals[i];
            if ( r.made || of != null && r.paintedOn != of ) continue;      // ( a biome's own are changed in the Biome creator )
            using ( new EditorGUILayout.HorizontalScope() ) {
                EditorGUI.BeginChangeCheck();
                var bird = (CrystalBirdSO)EditorGUILayout.ObjectField( r.bird , typeof( CrystalBirdSO ) , false );
                int many = EditorGUILayout.DelayedIntField( r.howMany , GUILayout.Width( 50 ) );
                PaintedOn on = of == null ? (PaintedOn)EditorGUILayout.EnumPopup( r.paintedOn , GUILayout.Width( 90 ) ) : r.paintedOn;
                bool changed = EditorGUI.EndChangeCheck();
                if ( of == null ) using ( new EditorGUI.DisabledScope( (int)r.paintedOn >= 16 || Application.isPlaying ) )
                    if ( GUILayout.Button( "Paint" , GUILayout.Width( 50 ) ) ) TerrainPaintToolWindow.OpenBirds( (int)r.paintedOn );
                bool gone = GUILayout.Button( "x" , GUILayout.Width( 22 ) );
                if ( !changed && !gone ) continue;
                Undo.RecordObject( p , "Painted crystal birds" );
                r.bird = bird; r.howMany = Mathf.Clamp( many , 0 , 2000 ); r.paintedOn = on;
                if ( gone ) p.crystals.RemoveAt( i );
                Dirty( p );
                if ( gone ) GUIUtility.ExitGUI();
            }
            using ( new EditorGUI.IndentLevelScope() ) {
                EditorGUI.BeginChangeCheck();
                float stays = EditorGUILayout.Slider( new GUIContent( "Stays in its paint" , "1: never leaves it. In between: it's home , they go out and come back. 0: they begin here and go where they like." ) , r.staysInPaint , 0f , 1f );
                var about = r.getsAbout; var curve = r.curve; List<PaintedOn> visits = r.visits;
                using ( new EditorGUILayout.HorizontalScope() ) {
                    about = (PaintedBirds.GetsAbout)EditorGUILayout.EnumPopup( new GUIContent( "Gets about" , "AsItsKind: the way its asset says. Migrates: across the whole island and back. FollowsYou: comes along until it has had enough." ) , r.getsAbout );
                    if ( about == PaintedBirds.GetsAbout.FollowsTheCurve ) curve = (SplineContainer)EditorGUILayout.ObjectField( r.curve , typeof( SplineContainer ) , true );
                }
                // other paint it goes and sees
                using ( new EditorGUILayout.HorizontalScope() ) {
                    EditorGUILayout.PrefixLabel( new GUIContent( "Also visits" , "Other paint they go and land in: a biome , or somebody else's area. The less they stay in their own , the more often." ) );
                    int had = EditorGUI.indentLevel; EditorGUI.indentLevel = 0;
                    for ( int k = 0; k < r.visits.Count; k++ ) if ( GUILayout.Button( new GUIContent( Short( r.visits[k] ) + "  x" , "Not there any more" ) , EditorStyles.miniButton ) ) { visits = new List<PaintedOn>( r.visits ); visits.RemoveAt( k ); }
                    int add = EditorGUILayout.Popup( 0 , VISITS , GUILayout.Width( 70 ) ); if ( add > 0 ) { visits = new List<PaintedOn>( r.visits ); PaintedOn v = add <= 8 ? (PaintedOn)( 31 + add ) : (PaintedOn)( add - 9 ); if ( !visits.Contains( v ) ) visits.Add( v ); }
                    EditorGUI.indentLevel = had;
                }
                if ( EditorGUI.EndChangeCheck() ) { Undo.RecordObject( p , "Painted crystal birds" ); r.staysInPaint = stays; r.getsAbout = about; r.curve = curve; r.visits = visits; Dirty( p ); }
            }
            GUILayout.Space( 3 );
        }
    }
    public static readonly string[] BIOMES = { "Mountain" , "Temple" , "Desert" , "Forest" , "Lighthouse" , "Cave" , "City" , "Extra" };
    static readonly string[] VISITS = new[] { "Add" }.Concat( BIOMES.Select( b => "Biome/" + b ) ).Concat( Enumerable.Range( 1 , 8 ).Select( i => "Birds/Birds " + i ) ).ToArray();
    static string Short( PaintedOn on ) { int n = (int)on; return n >= 32 && n < 40 ? BIOMES[n - 32] : PaintedBirds.PaintName( on ); }

    // In the Terrain Painter's Birds tab: who lives in this brush
    public static void UnderTheBrush( int brush )
    {
        PaintedBirds p = FindObjectOfType<PaintedBirds>();
        LivesIn( p , (PaintedOn)Mathf.Clamp( brush , 0 , 7 ) );
    }
    // the same in the Biome tab: who lives in this biome
    public static void InTheBiome( int brush ) { LivesIn( FindObjectOfType<PaintedBirds>() , (PaintedOn)( 32 + Mathf.Clamp( brush , 0 , 7 ) ) ); }
    static void LivesIn( PaintedBirds p , PaintedOn on )
    {
        if ( p != null ) {
            CrystalRows( p , on );
            string others = string.Join( " , " , p.birds.Where( r => r.bird != null && r.paintedOn == on ).Select( r => r.howMany.ToString( "N0" ) + " " + r.bird.kind.name ) );
            if ( others != "" ) using ( new EditorGUILayout.HorizontalScope() ) {
                GUILayout.Label( others );
                if ( GUILayout.Button( "Change" , GUILayout.Width( 60 ) ) ) { Selection.activeGameObject = p.gameObject; EditorGUIUtility.PingObject( p ); }
            }
        }
        using ( new EditorGUILayout.HorizontalScope() ) using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) {
            if ( GUILayout.Button( "Add a crystal bird" ) ) AddCrystals( Make() , CrystalBirdMenu.All().FirstOrDefault() , 40 , on );
            if ( GUILayout.Button( "How to make birds" ) ) CrystalBirdGuide.Open( null );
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
            var taken = new HashSet<int>( p.birds.Select( q => (int)q.paintedOn ).Concat( p.crystals.Select( q => (int)q.paintedOn ) ) );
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
        GUILayout.Label( "Crystal birds" , EditorStyles.boldLabel );
        CrystalRows( p , null );
        if ( GUILayout.Button( "Add a crystal bird" ) ) { serializedObject.ApplyModifiedProperties(); AddCrystals( p , CrystalBirdMenu.All().FirstOrDefault() , 40 , FreeBrush( p ) ); serializedObject.Update(); }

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
