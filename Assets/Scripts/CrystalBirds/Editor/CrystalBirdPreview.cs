using UnityEditor;
using UnityEngine;

namespace CrystalBirds
{
// A picture of one crystal bird , in the air and at rest , for an editor window. Drag to turn it.
public class CrystalBirdPreview
{
    public bool old = true;             // it was changed: make it again

    PreviewRenderUtility _view;
    Material _paint;
    Mesh     _open , _shut;
    CrystalBirdSO _of;
    Vector2  _turned = new Vector2( 145f , 24f );

    public void Clear()
    {
        if ( _view != null ) _view.Cleanup();
        _view = null; old = true;
        Object.DestroyImmediate( _paint );  Object.DestroyImmediate( _open );  Object.DestroyImmediate( _shut );
    }

    // true: draw it again soon
    public bool Draw( Rect r , CrystalBirdSO b , GUIStyle background , bool sideBySide )
    {
        Event e = Event.current;
        bool turned = false;
        if ( e.type == EventType.MouseDrag && r.Contains( e.mousePosition ) ) {
            _turned += new Vector2( e.delta.x , e.delta.y ) * .7f;
            _turned.y = Mathf.Clamp( _turned.y , -85f , 85f );
            e.Use();
            turned = true;
        }
        if ( e.type != EventType.Repaint || r.width < 8f || r.height < 8f || b == null ) return turned;

        if ( _view == null ) _view = new PreviewRenderUtility();
        if ( _paint == null ) {
            _paint = new Material( Shader.Find( "Hidden/Internal-Colored" ) ) { hideFlags = HideFlags.HideAndDontSave };
            _paint.SetInt( "_ZWrite" , 1 );
            _paint.SetInt( "_Cull" , 0 );
        }
        if ( old || _of != b || _open == null || _shut == null ) {
            _open = Lit( CrystalBirdMesh.Make( b , false , _open ) );
            _shut = Lit( CrystalBirdMesh.Make( b , true , _shut ) );
            _of = b; old = false;
        }
        Rect first = sideBySide ? new Rect( r.x , r.y , r.width * .5f , r.height ) : new Rect( r.x , r.y , r.width , r.height * .5f );
        Rect then  = sideBySide ? new Rect( r.x + r.width * .5f , r.y , r.width * .5f , r.height ) : new Rect( r.x , r.y + r.height * .5f , r.width , r.height * .5f );
        Show( first , _open , background );
        Show( then , _shut , background );
        return turned;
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
    internal static Mesh Lit( Mesh m )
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
