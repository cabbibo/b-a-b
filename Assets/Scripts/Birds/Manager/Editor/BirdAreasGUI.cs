using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
// The painted areas that switch on and off: their name , who lives there , and whether they're on. Shown in the bird manager's
// window , in its inspector , and in the Terrain Painter under the brush.
public static class BirdAreasGUI
{
    static readonly HashSet<string> open = new HashSet<string>();

    public static BirdManager Manager() => Object.FindObjectOfType<BirdManager>();

    // The scene's bird manager , made if there is none. On the same object as its painted birds.
    public static BirdManager Make()
    {
        BirdManager m = Manager();
        PaintedBirds p = Object.FindObjectOfType<PaintedBirds>();
        if ( m == null ) {
            GameObject go = p != null ? p.gameObject : null;
            if ( go == null ) {
                go = new GameObject( "Bird manager" );
                IslandData i = Object.FindObjectOfType<IslandData>();
                if ( i != null ) EditorSceneManager.MoveGameObjectToScene( go , i.gameObject.scene );
                Undo.RegisterCreatedObjectUndo( go , "Bird manager" );
            }
            m = Undo.AddComponent<BirdManager>( go );
        }
        if ( p == null ) Undo.AddComponent<PaintedBirds>( m.gameObject );
        EditorSceneManager.MarkSceneDirty( m.gameObject.scene );
        return m;
    }

    public static BirdArea Add( BirdManager m , PaintedOn paint )
    {
        Undo.RecordObject( m , "New bird area" );
        string name = "Oasis";
        for ( int n = 2; m.areas.Exists( a => a.Is( name ) ); n++ ) name = "Area " + n;
        var area = new BirdArea { name = name , paint = paint };
        m.areas.Add( area );
        Dirty( m );
        return area;
    }

    static PaintedOn? Free( BirdManager m )
    {
        for ( PaintedOn p = PaintedOn.Area1; p <= PaintedOn.Area8; p++ ) if ( !m.areas.Exists( a => a.paint == p ) ) return p;
        return null;
    }

    static void Dirty( Component c )
    {
        EditorUtility.SetDirty( c );
        if ( PrefabUtility.IsPartOfPrefabInstance( c ) ) PrefabUtility.RecordPrefabInstancePropertyModifications( c );
        if ( !Application.isPlaying ) EditorSceneManager.MarkSceneDirty( c.gameObject.scene );
    }

    // ── in the Terrain Painter ───────────────────────────────────────────────────────────────────
    public static void BrushNames( List<string> names )
    {
        BirdManager m = Manager();
        for ( int i = 0; i < names.Count && i < 8; i++ ) {
            BirdArea a = m != null ? m.areas.Find( q => q.paint == PaintedOn.Area1 + i ) : null;
            names[i] = a != null ? ( i + 1 ) + "  " + a.name : ( i + 1 ) + "  ( no name yet )";
        }
    }

    public static void UnderTheBrush( int brush )
    {
        BirdManager m = Manager();
        PaintedOn   p = PaintedOn.Area1 + Mathf.Clamp( brush , 0 , 7 );
        BirdArea    a = m != null ? m.areas.Find( q => q.paint == p ) : null;
        if ( a != null ) { One( m , a , true ); return; }
        EditorGUILayout.HelpBox( "An area's birds aren't there until the game switches it on." , MessageType.None );
        using ( new EditorGUI.DisabledScope( Application.isPlaying ) )
            if ( GUILayout.Button( "Make this brush an area" ) ) Add( Make() , p );
    }

    // ── all of them ──────────────────────────────────────────────────────────────────────────────
    public static void All()
    {
        BirdManager m = Manager();
        if ( m == null || m.areas.Count == 0 ) EditorGUILayout.HelpBox( "An area is a painted place , like an oasis , whose birds aren't there until the game switches it on. After that they stay." , MessageType.None );
        if ( m != null ) for ( int i = 0; i < m.areas.Count; i++ ) One( m , m.areas[i] , false );

        PaintedOn? free = m != null ? Free( m ) : PaintedOn.Area1;
        using ( new EditorGUI.DisabledScope( Application.isPlaying || free == null ) )
            if ( GUILayout.Button( free == null ? "All eight areas are taken" : "New area" ) ) Add( Make() , free.Value );
    }

    static void One( BirdManager m , BirdArea a , bool inPainter )
    {
        using ( new EditorGUILayout.VerticalScope( EditorStyles.helpBox ) ) {
            // name , and on or off
            using ( new EditorGUILayout.HorizontalScope() ) {
                EditorGUI.BeginChangeCheck();
                string name = EditorGUILayout.DelayedTextField( a.name );
                if ( EditorGUI.EndChangeCheck() && name.Trim() != "" && !m.areas.Exists( q => q != a && q.Is( name ) ) ) { Undo.RecordObject( m , "Bird area" ); a.name = name.Trim(); Dirty( m ); }
                if ( Application.isPlaying ) {
                    Color was = GUI.backgroundColor;
                    if ( a.on ) GUI.backgroundColor = new Color( .4f , 1f , .5f );
                    if ( GUILayout.Button( a.on ? "On" : "Off" , GUILayout.Width( 60 ) ) ) { if ( a.on ) BirdManager.Deactivate( a.name ); else BirdManager.Activate( a.name ); }
                    GUI.backgroundColor = was;
                } else if ( !inPainter && GUILayout.Button( "Paint" , GUILayout.Width( 60 ) ) ) TerrainPaintToolWindow.OpenBirds( (int)a.paint );
            }

            using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) {
                EditorGUI.BeginChangeCheck();
                var starts = (BirdArea.Starts)EditorGUILayout.Popup( "Starts" , (int)a.starts , new[] { "Off , until the game activates it" , "On" , "Off , until the main task is done" } );
                if ( EditorGUI.EndChangeCheck() ) { Undo.RecordObject( m , "Bird area" ); a.starts = starts; Dirty( m ); }
            }
            int saved = a.remember ? m.Saved( a ) : -1;
            if ( saved >= 0 ) using ( new EditorGUILayout.HorizontalScope() ) {
                EditorGUILayout.LabelField( "Saved" , saved == 1 ? "On: it was activated in this save" : "Off: it was switched off in this save" );
                if ( GUILayout.Button( "Forget" , GUILayout.Width( 60 ) ) ) m.ForgetSaved( a );
            }

            Who( m , a );

            bool more = EditorGUILayout.Foldout( open.Contains( a.name ) , "More" , true );
            if ( more ) open.Add( a.name ); else open.Remove( a.name );
            if ( !more ) return;
            var so = new SerializedObject( m );
            SerializedProperty s = so.FindProperty( "areas" ).GetArrayElementAtIndex( m.areas.IndexOf( a ) );
            foreach ( string n in new[] { "remember" , "alsoThese" , "onActivated" } ) EditorGUILayout.PropertyField( s.FindPropertyRelative( n ) , true );
            so.ApplyModifiedProperties();
            string call = "BirdManager.Activate( \"" + a.name + "\" );";
            using ( new EditorGUILayout.HorizontalScope() ) {
                EditorGUILayout.SelectableLabel( call , EditorStyles.textField , GUILayout.Height( 18 ) );
                if ( GUILayout.Button( "Copy" , GUILayout.Width( 60 ) ) ) EditorGUIUtility.systemCopyBuffer = "LivingBirds." + call;
            }
            using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) {
                if ( GUILayout.Button( "Put a switch in the scene ( fly up to it )" ) ) PutSwitch( a.name );
                if ( GUILayout.Button( "Remove this area ( its paint stays )" ) ) { Undo.RecordObject( m , "Remove bird area" ); m.areas.Remove( a ); Dirty( m ); GUIUtility.ExitGUI(); }
            }
        }
    }

    // the painted birds that live in it
    static void Who( BirdManager m , BirdArea a )
    {
        PaintedBirds p = Object.FindObjectOfType<PaintedBirds>();
        if ( p != null ) for ( int i = 0; i < p.birds.Count; i++ ) {
            PaintedBirds.Row r = p.birds[i];
            if ( r.paintedOn != a.paint ) continue;
            using ( new EditorGUILayout.HorizontalScope() ) {
                EditorGUI.BeginChangeCheck();
                var bird = (LivingBirdSO)EditorGUILayout.ObjectField( r.bird , typeof( LivingBirdSO ) , false );
                int many = EditorGUILayout.DelayedIntField( r.howMany , GUILayout.Width( 60 ) );
                bool gone = GUILayout.Button( "x" , GUILayout.Width( 22 ) );
                if ( EditorGUI.EndChangeCheck() || gone ) {
                    Undo.RecordObject( p , "Bird area" );
                    r.bird = bird; r.howMany = Mathf.Max( 0 , many );
                    if ( gone ) p.birds.RemoveAt( i );
                    p.Changed();
                    Dirty( p );
                    if ( gone ) GUIUtility.ExitGUI();
                }
            }
        }
        if ( p != null ) PaintedBirdsEditor.CrystalRows( p , a.paint );
        bool some , crystal;
        using ( new EditorGUILayout.HorizontalScope() ) { some = GUILayout.Button( "Add a bird" ); crystal = GUILayout.Button( "Add a crystal bird" ); }
        if ( crystal ) { PaintedBirdsEditor.AddCrystals( p != null ? p : Undo.AddComponent<PaintedBirds>( m.gameObject ) , CrystalBirds.CrystalBirdMenu.All().FirstOrDefault() , 40 , a.paint ); return; }
        if ( !some ) return;
        if ( p == null ) p = Undo.AddComponent<PaintedBirds>( m.gameObject );
        Undo.RecordObject( p , "Bird area" );
        p.birds.Add( new PaintedBirds.Row { bird = LivingBirdsMenu.All().Find( b => b.kind.name == "Finch" ) , howMany = 200 , paintedOn = a.paint } );
        p.Changed();
        Dirty( p );
    }

    static void PutSwitch( string area )
    {
        var go = new GameObject( area + " switch" );
        Undo.RegisterCreatedObjectUndo( go , "Bird area switch" );
        Vector3 at = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        Terrain t = Terrain.activeTerrain;
        if ( t != null ) at.y = t.transform.position.y + t.SampleHeight( at ) + 5f;
        go.transform.position = at;
        go.AddComponent<BirdAreaSwitch>().area = area;
        EditorSceneManager.MarkSceneDirty( go.scene );
        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject( go );
    }

    // for the switch's inspector
    public static string Pick( string label , string now )
    {
        BirdManager m = Manager();
        string[] names = m != null ? m.areas.Select( a => a.name ).ToArray() : new string[0];
        if ( names.Length == 0 ) return EditorGUILayout.TextField( label , now );
        int i = System.Array.FindIndex( names , n => string.Equals( n , now , System.StringComparison.OrdinalIgnoreCase ) );
        if ( i < 0 ) { names = names.Append( now + "  ( not there )" ).ToArray(); i = names.Length - 1; }
        int picked = EditorGUILayout.Popup( label , i , names );
        return picked == i ? now : names[picked];
    }
}

[CustomEditor( typeof( BirdManager ) )]
public class BirdManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if ( GUILayout.Button( "Open the bird manager" , GUILayout.Height( 24 ) ) ) BirdManagerWindow.Open();
        GUILayout.Space( 4 );
        GUILayout.Label( "Areas that switch on" , EditorStyles.boldLabel );
        BirdAreasGUI.All();
        if ( Application.isPlaying ) Repaint();
    }
}

[CustomEditor( typeof( BirdAreaSwitch ) )]
public class BirdAreaSwitchEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty a = serializedObject.FindProperty( "area" );
        a.stringValue = BirdAreasGUI.Pick( "Area" , a.stringValue );
        EditorGUILayout.PropertyField( serializedObject.FindProperty( "within" ) );
        serializedObject.ApplyModifiedProperties();
    }
}
}
