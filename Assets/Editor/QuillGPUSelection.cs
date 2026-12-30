using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/*

    Quill GPU renderers have no MeshRenderer , so Unity can't click on them in the Scene view or outline them when they're selected.
    This does both , from the same triangles they draw :

        outline : the selected ones ( and ones under a selected parent ) , in Unity's own outline color. Follows Gizmos → Selection Outline
        click   : draws the few pixels under the mouse , with whatever Unity would have picked there , and the nearest wins

*/
[InitializeOnLoad]
static class QuillGPUSelection
{
    static Material material;
    static Material Mat
    {
        get {
            if ( material == null ) {
                var shader = Shader.Find( "Hidden/QuillGPUSelection" );
                if ( shader != null ) material = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
            }
            return material;
        }
    }

    const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly PropertyInfo outlineOn = typeof( Editor ).Assembly.GetType( "UnityEditor.AnnotationUtility" )?.GetProperty( "showSelectionOutline" , Any );

    // Unity's own picking ( not public ) : a hook asked before it picks ( the public one only gets asked when it found nothing , so
    // never in front of a terrain ) , and the pick itself
    static readonly FieldInfo pickFirst = typeof( HandleUtility ).GetField( "pickClosestGameObjectDelegate" , Any );
    static readonly MethodInfo unityPick = typeof( HandleUtility ).GetMethod( "Internal_GetClosestPickingID" , Any );
    static readonly FieldInfo ignoring = typeof( HandleUtility ).GetField( "s_PickingExclude" , Any ) , only = typeof( HandleUtility ).GetField( "s_PickingInclude" , Any );

    static readonly List<QuillGPURenderer> selected = new List<QuillGPURenderer>();
    static readonly int idProperty = Shader.PropertyToID( "_Id" ) , colorProperty = Shader.PropertyToID( "_OutlineColor" );

    static QuillGPUSelection()
    {
        Selection.selectionChanged += FindSelected;
        EditorApplication.hierarchyChanged += FindSelected;
        EditorApplication.delayCall += FindSelected;
        SceneView.duringSceneGui += DrawOutline;

        if ( pickFirst != null && unityPick != null ) {
            var ours = System.Delegate.CreateDelegate( pickFirst.FieldType , typeof( QuillGPUSelection ).GetMethod( nameof( Pick ) , Any ) );
            if ( pickFirst.GetValue( null ) == null ) pickFirst.SetValue( null , ours );
        }
        else HandleUtility.pickGameObjectCustomPasses += Pick;
    }

    static void FindSelected()
    {
        selected.Clear();
        foreach ( var go in Selection.gameObjects )
            foreach ( var q in go.GetComponentsInChildren<QuillGPURenderer>() )
                if ( !selected.Contains( q ) ) selected.Add( q );
    }

    static bool Shown( QuillGPURenderer q ) => q != null && q.isActiveAndEnabled && !q.hidden && q.CanDraw && !SceneVisibilityManager.instance.IsHidden( q.gameObject );


    // ---------------------------------------------------------------- outline

    static CommandBuffer mask;

    // over the finished view , so after its image effects. ( Camera events don't run for the Scene view's camera )
    static void DrawOutline( SceneView view )
    {
        if ( Event.current.type != EventType.Repaint || selected.Count == 0 || Mat == null ) return;
        if ( outlineOn != null && !(bool)outlineOn.GetValue( null ) ) return;

        var cam = view.camera;
        var target = RenderTexture.GetTemporary( cam.pixelWidth , cam.pixelHeight , 0 , RenderTextureFormat.R8 , RenderTextureReadWrite.Linear );
        target.filterMode = FilterMode.Point;
        var was = RenderTexture.active;

        mask ??= new CommandBuffer { name = "Quill GPU selection outline" };
        mask.Clear();
        mask.SetRenderTarget( target );
        mask.ClearRenderTarget( false , true , Color.clear );
        mask.SetViewProjectionMatrices( cam.worldToCameraMatrix , cam.projectionMatrix );
        Mat.SetVector( idProperty , Vector4.one );

        bool any = false;
        foreach ( var q in selected ) {
            if ( !Shown( q ) || ( Tools.visibleLayers & 1 << q.gameObject.layer ) == 0 ) continue;
            q.PickTriangles( cam ); // ( the mesh has whatever the last camera to draw picked )
            q.DrawWith( mask , Mat , 0 );
            any = true;
        }

        if ( any ) {
            Graphics.ExecuteCommandBuffer( mask );
            RenderTexture.active = was;
            Mat.SetColor( colorProperty , SceneView.selectedOutlineColor );
            Handles.BeginGUI();
            Graphics.DrawTexture( new Rect( 0 , 0 , cam.pixelWidth / EditorGUIUtility.pixelsPerPoint , cam.pixelHeight / EditorGUIUtility.pixelsPerPoint ) , target , Mat , 1 );
            Handles.EndGUI();
        }
        RenderTexture.ReleaseTemporary( target );
    }


    // ---------------------------------------------------------------- click

    const int Around = 5; // pixels across , centered on the mouse ( so thin strokes aren't hard to hit )

    // position : the camera's pixels , y up. Null = Unity picks as usual
    static GameObject Pick( Camera cam , int layers , Vector2 position , GameObject[] ignore , GameObject[] filter , out int materialIndex )
    {
        materialIndex = -1;
        if ( Mat == null || !SystemInfo.supportsComputeShaders ) return null;

        var ray = cam.ScreenPointToRay( position );
        var under = new List<QuillGPURenderer>();
        var hiding = SceneVisibilityManager.instance;
        foreach ( var q in Object.FindObjectsByType<QuillGPURenderer>( FindObjectsSortMode.None ) ) {
            var go = q.gameObject;
            int layer = 1 << go.layer;
            if ( !Shown( q ) || ( layers & layer ) == 0 || ( Tools.lockedLayers & layer ) != 0 || hiding.IsPickingDisabled( go ) ) continue;
            if ( ignore != null && System.Array.IndexOf( ignore , go ) >= 0 || filter != null && filter.Length > 0 && System.Array.IndexOf( filter , go ) < 0 ) continue;

            var bounds = q.bake.bounds;
            bounds.Expand( bounds.size.magnitude * .02f );
            var toLocal = q.transform.worldToLocalMatrix;
            if ( bounds.IntersectRay( new Ray( toLocal.MultiplyPoint3x4( ray.origin ) , toLocal.MultiplyVector( ray.direction ) ) ) ) under.Add( q );
        }
        if ( under.Count == 0 ) return null;

        // what Unity would pick there : a mesh gets drawn too , to hide the quills behind it. A terrain : how far it is.
        // Anything else ( a gizmo's icon .. ) wins
        var other = UnityPick( cam , layers , position );
        Renderer hides = null;
        float terrain = float.MaxValue;
        if ( other != null && !other.TryGetComponent( out hides ) ) {
            if ( !other.TryGetComponent( out TerrainCollider ground ) ) return null;
            if ( ground.Raycast( ray , out var hit , float.MaxValue ) ) terrain = Vector3.Dot( hit.point - cam.transform.position , cam.transform.forward );
        }

        var target = RenderTexture.GetTemporary( Around , Around , 24 , RenderTextureFormat.ARGBFloat , RenderTextureReadWrite.Linear );
        var was = RenderTexture.active;
        var read = new Texture2D( Around , Around , TextureFormat.RGBAFloat , false , true );
        var cmd = new CommandBuffer();
        var ids = new MaterialPropertyBlock();
        Material drop = null;
        try {
            // the projection , zoomed in on just those pixels
            float w = cam.pixelWidth , h = cam.pixelHeight;
            var zoom = Matrix4x4.TRS( new Vector3( ( w - 2 * position.x ) / Around , ( h - 2 * position.y ) / Around , 0 ) , Quaternion.identity , new Vector3( w / Around , h / Around , 1 ) );

            cmd.SetRenderTarget( target );
            cmd.ClearRenderTarget( true , true , Color.clear );
            cmd.SetViewProjectionMatrices( cam.worldToCameraMatrix , zoom * cam.projectionMatrix );

            if ( hides != null ) {
                var none = new Material( Mat ) { hideFlags = HideFlags.HideAndDontSave }; // ( DrawRenderer takes no property block )
                none.SetVector( idProperty , Vector4.zero );
                for ( int i = 0; i < hides.sharedMaterials.Length; i++ ) cmd.DrawRenderer( hides , none , i , 0 );
                drop = none;
            }
            for ( int i = 0; i < under.Count; i++ ) {
                under[i].PickTriangles( cam );
                ids.SetVector( idProperty , new Vector4( i + 1 , 0 , 0 , 0 ) );
                under[i].DrawWith( cmd , Mat , 0 , ids );
            }
            Graphics.ExecuteCommandBuffer( cmd );

            RenderTexture.active = target;
            read.ReadPixels( new Rect( 0 , 0 , Around , Around ) , 0 , 0 , false );
            var pixels = read.GetPixelData<Vector4>( 0 );

            int best = 0; float nearest = float.MaxValue;
            for ( int i = 0; i < pixels.Length; i++ ) {
                int id = Mathf.RoundToInt( pixels[i].x );
                float d = new Vector2( i % Around - Around / 2 , i / Around - Around / 2 ).sqrMagnitude;
                if ( id > 0 && pixels[i].y < terrain && d < nearest ) { nearest = d; best = id; }
            }
            return best > 0 ? under[best - 1].gameObject : null;
        }
        finally {
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary( target );
            Object.DestroyImmediate( read );
            cmd.Dispose();
            if ( drop != null ) Object.DestroyImmediate( drop );
        }
    }

    static GameObject UnityPick( Camera cam , int layers , Vector2 position )
    {
        if ( unityPick == null ) return null;
        var args = new object[] { cam , layers , position , AsArray( ignoring ) , AsArray( only ) , SceneView.lastActiveSceneView != null && SceneView.lastActiveSceneView.drawGizmos , 0 , false };
        uint id = (uint)unityPick.Invoke( null , args );
        if ( id == 0 || (bool)args[7] ) return null; // ( an entity )
        var picked = EditorUtility.InstanceIDToObject( (int)id );
        return picked is Component c ? c.gameObject : picked as GameObject;
    }

    static object AsArray( FieldInfo list )
    {
        var l = list?.GetValue( null );
        return l?.GetType().GetMethod( "ToArray" ).Invoke( l , null );
    }
}
