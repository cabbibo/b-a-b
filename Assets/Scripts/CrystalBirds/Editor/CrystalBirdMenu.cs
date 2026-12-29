using System.IO;
using UnityEditor;
using UnityEngine;

namespace CrystalBirds
{
// Bird Island > Birds > Make the crystal birds: every bird from the Gemstone birds page , each as one asset.
public static class CrystalBirdMenu
{
    const string FOLDER = "Assets/Resources/DesignConfigs/CrystalBirds" , LIST = "Assets/Scripts/CrystalBirds/Editor/CrystalBirds.txt";

    [System.Serializable] class Called { public string name = ""; }

    [MenuItem( "Bird Island/Birds/Make the crystal birds" , false , 40 )]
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
