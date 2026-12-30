using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrystalBirds
{
// Bird Island > Birds > Open crystal birds: the scene with all of them in it.
// Bird Island > Birds > Put crystal birds in this scene: the same birds , on any land.
// Bird Island > Birds > Bring back missing crystal birds: every bird from the Gemstone birds page is one asset. The ones you threw away come back as they were , yours stay as you left them.
[InitializeOnLoad]
public static class CrystalBirdMenu
{
    const string FOLDER = "Assets/Resources/DesignConfigs/GemBirds" , LIST = "Assets/Scripts/CrystalBirds/Editor/CrystalBirds.txt" , SCENE = "Assets/Scenes/USEFUL_SCENES/crystal birds.unity";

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
    static void OpenScene()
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

    // in the order of the page , and then the ones you made
    public static List<CrystalBirdSO> All()
    {
        List<string> order = File.Exists( LIST ) ? File.ReadAllLines( LIST ).Where( l => l.Trim().Length > 0 ).Select( l => JsonUtility.FromJson<Called>( l ).name ).ToList() : new List<string>();
        // an older menu put them in another folder: of two with the same name , the one in here
        return AssetDatabase.FindAssets( "t:CrystalBirdSO" ).Select( id => AssetDatabase.GUIDToAssetPath( id ) ).OrderBy( p => p.StartsWith( FOLDER ) ? 0 : 1 ).Select( p => AssetDatabase.LoadAssetAtPath<CrystalBirdSO>( p ) ).Where( b => b != null )
            .GroupBy( b => b.name ).Select( g => g.First() )
            .OrderBy( b => order.IndexOf( b.name ) < 0 ? 9999 : order.IndexOf( b.name ) ).ThenBy( b => b.name ).ToList();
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
                JsonUtility.FromJsonOverwrite( line , b );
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
    PreviewRenderUtility _view;
    Material _paint;
    Mesh     _open , _shut;
    Vector2  _turned = new Vector2( 145f , 24f );
    bool     _old = true;

    void OnEnable()  { Undo.undoRedoPerformed += Again; }
    void Again()     { _old = true;  Repaint(); }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= Again;
        if ( _view != null ) _view.Cleanup();
        _view = null;
        DestroyImmediate( _paint );  DestroyImmediate( _open );  DestroyImmediate( _shut );
    }

    public override void OnInspectorGUI()
    {
        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        if ( EditorGUI.EndChangeCheck() ) _old = true;
    }

    public override bool HasPreviewGUI() { return true; }
    public override GUIContent GetPreviewTitle() { return new GUIContent( target.name ); }

    public override void OnPreviewGUI( Rect r , GUIStyle background )
    {
        Event e = Event.current;
        if ( e.type == EventType.MouseDrag && r.Contains( e.mousePosition ) ) {
            _turned += new Vector2( e.delta.x , e.delta.y ) * .7f;
            _turned.y = Mathf.Clamp( _turned.y , -85f , 85f );
            e.Use();
            Repaint();
        }
        if ( e.type != EventType.Repaint || r.width < 8f || r.height < 8f ) return;

        if ( _view == null ) _view = new PreviewRenderUtility();
        if ( _paint == null ) {
            _paint = new Material( Shader.Find( "Hidden/Internal-Colored" ) ) { hideFlags = HideFlags.HideAndDontSave };
            _paint.SetInt( "_ZWrite" , 1 );
            _paint.SetInt( "_Cull" , 0 );
        }
        if ( _old || _open == null || _shut == null ) {
            CrystalBirdSO b = (CrystalBirdSO)target;
            _open = Lit( CrystalBirdMesh.Make( b , false , _open ) );
            _shut = Lit( CrystalBirdMesh.Make( b , true , _shut ) );
            _old  = false;
        }
        Rect top = new Rect( r.x , r.y , r.width , r.height * .5f ) , low = new Rect( r.x , r.y + r.height * .5f , r.width , r.height * .5f );
        Show( top , _open , background );
        Show( low , _shut , background );
    }

    void Show( Rect r , Mesh m , GUIStyle background )
    {
        Bounds b = m.bounds;
        float away = b.extents.magnitude / Mathf.Sin( 15f * Mathf.Deg2Rad ) * .82f;
        Quaternion q = Quaternion.Euler( _turned.y , _turned.x , 0f );
        _view.BeginPreview( r , background );
        _view.camera.fieldOfView    = 30f;
        _view.camera.nearClipPlane  = .05f;
        _view.camera.farClipPlane   = away * 4f + 10f;
        _view.camera.clearFlags     = CameraClearFlags.SolidColor;
        _view.camera.backgroundColor = new Color( .93f , .88f , .78f );
        _view.camera.transform.position = b.center - q * Vector3.forward * away;
        _view.camera.transform.rotation = q;
        _view.DrawMesh( m , Matrix4x4.identity , _paint , 0 );
        _view.camera.Render();
        GUI.DrawTexture( r , _view.EndPreview() , ScaleMode.StretchToFill , false );
    }

    // flat facets , the sun over one shoulder
    static Mesh Lit( Mesh m )
    {
        Vector3[] n = m.normals;
        Color[]   c = m.colors;
        Vector3   sun = new Vector3( .45f , .8f , .4f ).normalized;
        for ( int i = 0; i < c.Length; i++ ) {
            float l = .68f + .36f * Vector3.Dot( n[i] , sun );
            c[i] = new Color( Mathf.Min( 1f , c[i].r * l ) , Mathf.Min( 1f , c[i].g * l ) , Mathf.Min( 1f , c[i].b * l ) , 1f );
        }
        m.colors = c;
        return m;
    }
}
}
