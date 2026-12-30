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
// Bird Island > Birds > Put crystal birds in this scene: the same birds , on any land.
// Bird Island > Birds > Put a flock of crystal birds here: one flock where you are looking , with a home , places and a path you can give it.
// Bird Island > Birds > Put a cage of crystal birds here: a box with 33 of them in it , like the ones in "crystal birds". Drop another bird on its Kind.
// Bird Island > Birds > Tell crystal birds what is here: a river , a forest , ruins , a nest , anything the land can't say itself.
// Bird Island > Birds > Bring back missing crystal birds: every bird from the Gemstone birds page is one asset. The ones you threw away come back as they were , yours stay as you left them.
[InitializeOnLoad]
public static class CrystalBirdMenu
{
    const string FOLDER = "Assets/Resources/DesignConfigs/GemBirds" , LIST = "Assets/Scripts/CrystalBirds/Editor/CrystalBirds.txt" , SCENE = "Assets/Scenes/USEFUL_SCENES/crystal birds.unity" , CAGE = "Assets/Prefabs/Activities/Area Crystal Birds.prefab";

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
        if ( Application.isPlaying && GUILayout.Button( "Settle again" ) ) g.Settle();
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
