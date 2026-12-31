using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace CrystalBirds
{
// Bird Island > Birds > How to make birds: a window that shows how , and does it ( CrystalBirdGuide ).
// Bird Island > Birds > Open crystal birds: the scene with all of them in it.
// Bird Island > Birds > Crystal birds fly while you edit: in the Scene view , without playing. On or off , for all scenes.
// Bird Island > Birds > Put crystal birds in this scene: the same birds , on any land.
// Bird Island > Birds > Put a flock of crystal birds here: one flock where you are looking , with a home , places and a path you can give it.
// Bird Island > Birds > Put a cage of crystal birds here: a box with 33 of them in it , like the ones in "crystal birds". Drop another bird on its Kind.
// Bird Island > Birds > Put a tree they can land in here: a fantasy tree. Birds that share its cage , or live near it , land in it.
// Bird Island > Birds > Put geese in the sky here: Vs that cross the sky , one after another.
// Bird Island > Birds > Put giants on a curve here: very big birds with a draft you can ride , and a crowd you can catch.
// Bird Island > Birds > Put rising air with vultures here: an updraft , and slow birds that go round in it.
// Bird Island > Birds > Put a spine to eat here: the big vertebrae , one by one.
// Bird Island > Birds > Tell crystal birds what is here: a river , a forest , ruins , a nest , anything the land can't say itself.
// Bird Island > Birds > Bring back missing crystal birds: every bird from the Gemstone birds page is one asset. The ones you threw away come back as they were , yours stay as you left them.
[InitializeOnLoad]
public static class CrystalBirdMenu
{
    const string FOLDER = "Assets/Resources/DesignConfigs/GemBirds" , LIST = "Assets/Scripts/CrystalBirds/Editor/CrystalBirds.txt" , SCENE = "Assets/Scenes/USEFUL_SCENES/CrystalBirds.unity" , CAGE = "Assets/Prefabs/Activities/Area Crystal Birds.prefab" , TREE = "Assets/Prefabs/Enviornment/Tree to land in 1.prefab";

    [System.Serializable] class Called { public string name = ""; }

    // The toolbar's "Open Scene" can only play scenes that are ticked in Build Settings , so tick this one , once
    static CrystalBirdMenu() { EditorApplication.delayCall += Tick; }
    static void Tick()
    {
        if ( Application.isPlaying || !File.Exists( SCENE ) || EditorBuildSettings.scenes.Any( s => s.path == SCENE ) ) return;
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append( new EditorBuildSettingsScene( SCENE , true ) ).ToArray();
        Debug.Log( "[Crystal birds] added \"crystal birds\" to Build Settings , so it can be played with the wren." );
    }

    [MenuItem( "Bird Island/Birds/Open crystal birds" , false , -18 )]
    public static void OpenScene()
    {
        if ( Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;
        EditorSceneManager.OpenScene( SCENE );
    }

    const string EDIT = "Bird Island/Birds/Crystal birds fly while you edit";
    [MenuItem( EDIT , false , -17 )] static void Edit() { CrystalBirdGarden.FlyWhileYouEdit = !CrystalBirdGarden.FlyWhileYouEdit; }
    [MenuItem( EDIT , true )]        static bool EditTick() { Menu.SetChecked( EDIT , CrystalBirdGarden.FlyWhileYouEdit ); return !Application.isPlaying; }

    [MenuItem( "Bird Island/Birds/Put crystal birds in this scene" , false , 39 )]
    static void PutHere()
    {
        var go = new GameObject( "Crystal birds" );
        CrystalBirdGarden g = go.AddComponent<CrystalBirdGarden>();
        Terrain t = Terrain.activeTerrain;
        if ( t != null ) {
            go.transform.position = t.transform.position + Vector3.Scale( t.terrainData.size , new Vector3( .5f , 0f , .5f ) );
            g.terrain = t;
            g.reach   = Mathf.Min( 330f , t.terrainData.size.x * .5f );
        }
        g.kinds = All();
        Undo.RegisterCreatedObjectUndo( go , "Crystal birds" );
        Selection.activeObject = go;
    }

    [MenuItem( "Bird Island/Birds/Put a flock of crystal birds here" , false , 41 )]
    static void PutFlock() { PutFlock( Selection.activeObject as CrystalBirdSO ); }
    public static CrystalBirdPlace PutFlock( CrystalBirdSO kind )
    {
        // the bird you have selected , or the first one
        if ( kind == null ) kind = All().FirstOrDefault();
        var go = new GameObject( "Crystal birds: " + ( kind != null ? kind.name : "none yet" ) );
        go.transform.position = Here();
        CrystalBirdPlace p = go.AddComponent<CrystalBirdPlace>();
        p.kind = kind; p.homeIsHere = true;
        Placed( go , "A flock of crystal birds" );
        return p;
    }

    // a flock with a loop to follow , that you can bend with Unity's own spline tool
    public static void PutOnAPath( CrystalBirdSO kind )
    {
        CrystalBirdPlace p = PutFlock( kind );
        var way = new GameObject( "Path" );
        way.transform.SetParent( p.transform , false );
        way.transform.localPosition = Vector3.up * 12f;
        var c = way.AddComponent<SplineContainer>();
        c.Spline.Clear();
        for ( int i = 0; i < 6; i++ ) { float a = i * Mathf.PI / 3f , r = i % 2 == 0 ? 55f : 40f; c.Spline.Add( new BezierKnot( new Vector3( Mathf.Sin( a ) * r , i % 3 * 3f , Mathf.Cos( a ) * r ) ) , TangentMode.AutoSmooth ); }
        c.Spline.Closed = true;
        p.spline = c;
        EditorUtility.SetDirty( p );
        Selection.activeObject = way;
    }

    // in the island's scene , also when BaseScene is open too
    static void Placed( GameObject go , string what )
    {
        IslandData i = Object.FindObjectOfType<IslandData>();
        if ( i != null && go.scene != i.gameObject.scene ) EditorSceneManager.MoveGameObjectToScene( go , i.gameObject.scene );
        Undo.RegisterCreatedObjectUndo( go , what );
        EditorSceneManager.MarkSceneDirty( go.scene );
        Selection.activeObject = go;
        EditorGUIUtility.PingObject( go );
    }

    [MenuItem( "Bird Island/Birds/Put a cage of crystal birds here" , false , 42 )]
    static void PutCage() { PutCage( Selection.activeObject as CrystalBirdSO ); }
    public static void PutCage( CrystalBirdSO kind )
    {
        var cage = AssetDatabase.LoadAssetAtPath<GameObject>( CAGE );
        if ( cage == null ) { Debug.LogWarning( "Crystal birds: " + CAGE + " isn't there." ); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab( cage );
        go.transform.position = Here();
        if ( kind != null ) go.GetComponent<CrystalBirdPlace>().Change( kind );
        Placed( go , "A cage of crystal birds" );
    }

    [MenuItem( "Bird Island/Birds/Put a tree they can land in here" , false , 42 )]
    static void PutTree()
    {
        var tree = AssetDatabase.LoadAssetAtPath<GameObject>( TREE );
        if ( tree == null ) { Debug.LogWarning( "Crystal birds: " + TREE + " isn't there." ); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab( tree );
        go.transform.position = Here();
        Placed( go , "A tree to land in" );
    }

    // ── Up in the air ───────────────────────────────────────────────────────────────────────────
    static CrystalBirdSO Kind( string name ) { return AssetDatabase.LoadAssetAtPath<CrystalBirdSO>( FOLDER + "/" + name + ".asset" ); }
    static T InTheAir<T>( string name , float high ) where T : Component
    {
        var go = new GameObject( name ); go.transform.position = Here() + Vector3.up * high; go.SetActive( false );      // it starts when it has everything
        return go.AddComponent<T>();
    }

    [MenuItem( "Bird Island/Birds/Put geese in the sky here" , false , 44 )]
    static void PutGeese()
    {
        CrystalSkein s = InTheAir<CrystalSkein>( "Geese in the sky" , 120f );
        s.kind = Selection.activeObject as CrystalBirdSO; if ( s.kind == null ) s.kind = Kind( "Snow goose" );
        s.gameObject.SetActive( true ); Placed( s.gameObject , "Geese in the sky" );
    }

    [MenuItem( "Bird Island/Birds/Put giants on a curve here" , false , 45 )]
    static void PutGiants()
    {
        CrystalGiant g = InTheAir<CrystalGiant>( "Giants on a curve" , 45f ); var c = g.GetComponent<SplineContainer>();
        c.Spline.Clear();
        for ( int i = 0; i < 8; i++ ) { float a = i * Mathf.PI / 4f; c.Spline.Add( new BezierKnot( new Vector3( Mathf.Sin( a ) * 220f , i % 2 * 8f , Mathf.Cos( a ) * 180f ) ) , TangentMode.AutoSmooth ); }
        c.Spline.Closed = true;
        g.kind = Selection.activeObject as CrystalBirdSO; if ( g.kind == null ) g.kind = Kind( "Wide and patient" );
        foreach ( string n in new[] { "Scissor swallow" , "Skitter" , "Bounding" } ) if ( Kind( n ) != null ) g.crowd.Add( Kind( n ) );
        g.gameObject.SetActive( true ); Placed( g.gameObject , "Giants on a curve" );
    }

    const string UPDRAFT = "Assets/Prefabs/Enviornment/Updraft.prefab" , NEST = "Assets/Prefabs/Enviornment/Nests/Nest to live in ";
    [MenuItem( "Bird Island/Birds/Put an updraft here" , false , 46 )]
    static void PutUpdraft() { Placed( NewUpdraft( Here() ) , "An updraft" ); }
    static GameObject NewUpdraft( Vector3 at )
    {
        var made = AssetDatabase.LoadAssetAtPath<GameObject>( UPDRAFT ); GameObject go;
        if ( made != null ) go = (GameObject)PrefabUtility.InstantiatePrefab( made ); else { go = new GameObject( "Updraft" ); go.AddComponent<UpdraftZone>(); go.AddComponent<Updraft>(); }
        go.transform.position = at; return go;
    }

    // seven of them in an arc , facing in. Drag them where you want them
    [MenuItem( "Bird Island/Birds/Put swallows' nests here" , false , 46 )]
    static void PutNests()
    {
        CrystalNests c = InTheAir<CrystalNests>( "Swallows' nests" , 0f ); c.kind = Selection.activeObject as CrystalBirdSO; if ( c.kind == null ) c.kind = Kind( "Scissor swallow" );
        for ( int i = 0; i < 7; i++ ) {
            var made = AssetDatabase.LoadAssetAtPath<GameObject>( NEST + ( i % 7 + 1 ) + ".prefab" ); GameObject n = made != null ? (GameObject)PrefabUtility.InstantiatePrefab( made ) : new GameObject( "Nest" );
            if ( n.GetComponent<CrystalNest>() == null ) n.AddComponent<CrystalNest>(); float a = ( i - 3 ) * .32f; n.transform.SetParent( c.transform , false ); n.transform.localPosition = new Vector3( Mathf.Sin( a ) * 12f , 7f + i % 3 * 2.2f , -Mathf.Cos( a ) * 12f ); n.transform.localRotation = Quaternion.Euler( 0f , -a * Mathf.Rad2Deg , 0f );
        }
        c.gameObject.SetActive( true ); Placed( c.gameObject , "Swallows' nests" );
    }

    [MenuItem( "Bird Island/Birds/Put soaring birds here" , false , 46 )]
    static void PutThermal()
    {
        CrystalThermal t = InTheAir<CrystalThermal>( "Soaring birds" , 0f );
        t.kind = Selection.activeObject as CrystalBirdSO; if ( t.kind == null ) t.kind = Kind( "Shape 18" );
        // they need at least one updraft
        if ( !Updraft.All.Any( u => ( u.transform.position - t.transform.position ).magnitude < t.goesAsFarAs ) ) Placed( NewUpdraft( t.transform.position ) , "An updraft" );
        t.gameObject.SetActive( true ); Placed( t.gameObject , "Soaring birds" );
    }

    [MenuItem( "Bird Island/Birds/Put a spine to eat here" , false , 47 )]
    static void PutSpine()
    {
        CrystalSpine s = InTheAir<CrystalSpine>( "Spine to eat" , 35f ); s.transform.localScale = new Vector3( 90f , 30f , 90f );
        s.mesh     = AssetDatabase.LoadAllAssetsAtPath( AssetDatabase.GUIDToAssetPath( "63492a964e2dde445aa1f9530c18e395" ) ).OfType<Mesh>().FirstOrDefault();       // the Bad Boy's
        s.material = AssetDatabase.LoadAssetAtPath<Material>( AssetDatabase.GUIDToAssetPath( "c33a757f06a119a429b583ea3d79e914" ) );
        s.gameObject.SetActive( true ); Placed( s.gameObject , "A spine to eat" );
    }

    [MenuItem( "Bird Island/Birds/Tell crystal birds what is here" , false , 43 )]
    static void PutMark() { PutMark( MarkOf.Flowers ); }
    public static void PutMark( MarkOf what )
    {
        var go = new GameObject( "Here: " + ObjectNames.NicifyVariableName( what.ToString() ).ToLower() );
        go.transform.position = Here();
        go.AddComponent<CrystalBirdMark>().what = what;
        Placed( go , "What is here" );
    }

    // on the land , in the middle of what you're looking at
    static Vector3 Here()
    {
        SceneView v = SceneView.lastActiveSceneView;
        if ( v == null ) return Vector3.zero;
        RaycastHit hit;
        if ( v.camera != null && Physics.Raycast( v.camera.transform.position , v.camera.transform.forward , out hit , 5000f ) ) return hit.point;
        Vector3 p = v.pivot;
        Terrain t = Terrain.activeTerrain;
        if ( t != null ) p.y = t.transform.position.y + t.SampleHeight( p );
        return p;
    }

    // in the order of the page , and then the ones you made
    public static List<CrystalBirdSO> All()
    {
        List<string> order = File.Exists( LIST ) ? File.ReadAllLines( LIST ).Where( l => l.Trim().Length > 0 ).Select( l => JsonUtility.FromJson<Called>( l ).name ).ToList() : new List<string>();
        // an older menu put them in another folder: of two with the same name , the one in here
        return AssetDatabase.FindAssets( "t:CrystalBirdSO" ).Select( id => AssetDatabase.GUIDToAssetPath( id ) ).OrderBy( p => p.StartsWith( FOLDER ) ? 0 : 1 ).Select( p => AssetDatabase.LoadAssetAtPath<CrystalBirdSO>( p ) ).Where( b => b != null )
            .GroupBy( b => b.name ).Select( g => g.First() )
            .OrderBy( b => order.IndexOf( b.name ) < 0 ? 9999 : order.IndexOf( b.name ) ).ThenBy( b => b.name ).ToList();
    }

    // one of your own , like this one
    public static CrystalBirdSO Copy( CrystalBirdSO from , string name )
    {
        name = string.Join( "" , name.Split( Path.GetInvalidFileNameChars() ) ).Trim();
        if ( name == "" ) name = from.name + " cousin";
        Directory.CreateDirectory( FOLDER );
        CrystalBirdSO b = Object.Instantiate( from );
        string path = AssetDatabase.GenerateUniqueAssetPath( FOLDER + "/" + name + ".asset" );
        b.name = Path.GetFileNameWithoutExtension( path );
        AssetDatabase.CreateAsset( b , path );
        AssetDatabase.SaveAssets();
        Selection.activeObject = b;
        return b;
    }

    // how one of the first 96 was made. Nothing for the ones that are yours
    public static string FirstMade( CrystalBirdSO b )
    {
        return File.Exists( LIST ) ? File.ReadAllLines( LIST ).FirstOrDefault( l => l.Trim().Length > 0 && JsonUtility.FromJson<Called>( l ).name == b.name ) : null;
    }

    [MenuItem( "Bird Island/Birds/Bring back missing crystal birds" , false , 40 )]
    static void MakeAll()
    {
        Directory.CreateDirectory( FOLDER );
        AssetDatabase.Refresh();
        int made = 0;
        AssetDatabase.StartAssetEditing();
        try {
            foreach ( string line in File.ReadAllLines( LIST ) ) {
                if ( line.Trim().Length == 0 ) continue;
                string path = FOLDER + "/" + JsonUtility.FromJson<Called>( line ).name + ".asset";
                if ( File.Exists( path ) ) continue;            // yours stay as you left them. Throw one away to get it back as it was
                CrystalBirdSO b = ScriptableObject.CreateInstance<CrystalBirdSO>();
                b.DoesNothingAboutYou(); JsonUtility.FromJsonOverwrite( line , b );
                AssetDatabase.CreateAsset( b , path );
                made++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        Debug.Log( "Crystal birds: made " + made + " , in " + FOLDER );
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>( FOLDER );
    }
}

[CustomEditor( typeof( CrystalBirdGarden ) )]
public class CrystalBirdGardenEditor : Editor
{
    int _all;
    void OnEnable() { _all = CrystalBirdMenu.All().Count; }

    public override void OnInspectorGUI()
    {
        CrystalBirdGarden g = (CrystalBirdGarden)target;
        EditorGUILayout.HelpBox( "Open one of the kinds and change anything: the ones that are flying change with it. Changes to an asset stay when you stop playing." , MessageType.None );
        DrawDefaultInspector();
        GUILayout.Space( 6 );
        if ( GUILayout.Button( "Everybody there is ( " + _all + " kinds )" ) ) { Undo.RecordObject( g , "Everybody" ); g.kinds = CrystalBirdMenu.All(); EditorUtility.SetDirty( g ); }
        if ( GUILayout.Button( "Settle again" ) ) { if ( Application.isPlaying ) g.Settle(); else CrystalBirdGarden.Again(); }
        if ( !Application.isPlaying ) CrystalBirdGarden.FlyWhileYouEdit = EditorGUILayout.ToggleLeft( new GUIContent( "Fly while you edit" , "In the Scene view , without playing. For all scenes , on this computer." ) , CrystalBirdGarden.FlyWhileYouEdit );
    }
}

// the bird under its numbers: flying above , standing below. Drag to turn it , and it changes as you change them
[CustomEditor( typeof( CrystalBirdSO ) )]
public class CrystalBirdEditor : Editor
{
    readonly CrystalBirdPreview _picture = new CrystalBirdPreview();

    void OnEnable()  { Undo.undoRedoPerformed += Again; }
    void Again()     { _picture.old = true;  Repaint(); }
    void OnDisable() { Undo.undoRedoPerformed -= Again; _picture.Clear(); }

    public override void OnInspectorGUI()
    {
        if ( GUILayout.Button( "How to make birds" ) ) CrystalBirdGuide.Open( (CrystalBirdSO)target );
        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        if ( EditorGUI.EndChangeCheck() ) _picture.old = true;
    }

    public override bool HasPreviewGUI() { return true; }
    public override GUIContent GetPreviewTitle() { return new GUIContent( target.name ); }
    public override void OnPreviewGUI( Rect r , GUIStyle background ) { if ( _picture.Draw( r , (CrystalBirdSO)target , background , false ) ) Repaint(); }
}
}
