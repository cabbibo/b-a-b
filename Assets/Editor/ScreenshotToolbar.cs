using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/*

    [Screenshot] [📁] right of the play button.

    Screenshot - a high quality PNG of what the game camera sees ( God's camera , or Camera.main ;
                 the Scene view's camera if there's neither ) , edit mode or playing. 4K tall
                 ( the camera's own shape ) , rendered at twice that and shrunk for smooth edges ,
                 post processing and all. Saved in Captures/ next to Assets , like the capture build's.
    📁         - opens the Captures folder.

    Clicking a PS4 / PS5 controller's touchpad takes a Screenshot too.

    Unity 2022 has no toolbar API, so this hooks into the toolbar's UI by reflection ( like StartToolbar ).

*/
[InitializeOnLoad]
public static class ScreenshotToolbar
{
    const int ShortSide   = 2160;
    const int SuperSample = 2;

    static readonly Type toolbarType = typeof( Editor ).Assembly.GetType( "UnityEditor.Toolbar" );

    static VisualElement box;

    static string Folder => Path.GetFullPath( Path.Combine( Application.dataPath , ".." , "Captures" ) );


    static ScreenshotToolbar()
    {
        EditorApplication.update += TryAttach;
        EditorApplication.update += PollTouchpad;
    }


    // a PS4 / PS5 controller's touchpad click takes one too ( edit mode or playing ). Read straight off
    // the Input System ( the game's Rewired doesn't have an action for it ) , pressed this update , not last
    static bool touchpadWasDown;

    static void PollTouchpad()
    {
        bool down = false;

        foreach ( var pad in UnityEngine.InputSystem.Gamepad.all ) {
            if ( pad is UnityEngine.InputSystem.DualShock.DualShockGamepad ds && ds.touchpadButton.isPressed ) down = true;
        }

        if ( down && !touchpadWasDown ) EditorApplication.delayCall += Take;
        touchpadWasDown = down;
    }


    // The toolbar isn't there straight away (and gets rebuilt on layout changes), so keep checking
    static void TryAttach()
    {
        if ( box != null && box.panel != null ) return;

        var toolbars = Resources.FindObjectsOfTypeAll( toolbarType );
        if ( toolbars.Length == 0 ) return;

        var rootField = toolbarType.GetField( "m_Root" , BindingFlags.NonPublic | BindingFlags.Instance );
        var root      = rootField?.GetValue( toolbars[0] ) as VisualElement;
        var zone      = root?.Q( "ToolbarZoneRightAlign" );
        if ( zone == null ) return;

        box = new VisualElement();
        box.style.flexDirection = FlexDirection.Row;
        box.style.marginLeft    = 8;

        box.Add( new ToolbarButton( () => EditorApplication.delayCall += Take ) {
            text    = "Screenshot" ,
            tooltip = "A 4K PNG of the game camera ( edit mode too ) into the Captures folder"
        } );
        box.Add( new ToolbarButton( OpenFolder ) { text = "📁" , tooltip = "Open the Captures folder" } );

        zone.Insert( 0 , box );
    }


    static void OpenFolder()
    {
        Directory.CreateDirectory( Folder );
        EditorUtility.RevealInFinder( Folder + Path.DirectorySeparatorChar );
    }


    static Camera PickCamera()
    {
        Camera cam = CaptureRig.GameCamera();
        if ( cam != null ) return cam;

        return SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null;
    }


    [MenuItem( "Bird Island/Capture/Take Screenshot" )]
    public static void Take()
    {
        Camera cam = PickCamera();

        if ( cam == null ) {
            Debug.LogWarning( "[Screenshot] No camera to take it with" );
            return;
        }

        // the camera's shape , 4K on the short side , even
        float aspect = cam.aspect;
        int   w      = aspect >= 1 ? Mathf.RoundToInt( ShortSide * aspect ) : ShortSide;
        int   h      = aspect >= 1 ? ShortSide : Mathf.RoundToInt( ShortSide / aspect );
        w &= ~1;
        h &= ~1;

        int ss = Mathf.Max( 1 , Mathf.Min( SuperSample , 8192 / Mathf.Max( w , h ) ) );

        // the camera itself into a big target ( so its post processing comes too ) , then shrunk
        var big   = new RenderTexture( w * ss , h * ss , 24 , RenderTextureFormat.ARGB32 ) { antiAliasing = 1 };
        var small = new RenderTexture( w , h , 0 , RenderTextureFormat.ARGB32 );

        RenderTexture oldTarget = cam.targetTexture;
        RenderTexture oldActive = RenderTexture.active;

        try {
            cam.targetTexture = big;
            cam.Render();
            cam.targetTexture = oldTarget;

            Graphics.Blit( big , small );

            RenderTexture.active = small;
            var tex = new Texture2D( w , h , TextureFormat.RGB24 , false );
            tex.ReadPixels( new Rect( 0 , 0 , w , h ) , 0 , 0 );
            tex.Apply();

            Directory.CreateDirectory( Folder );
            string path = Path.Combine( Folder , DateTime.Now.ToString( "yyyyMMdd_HHmmss_fff" ) + "_Screenshot.png" );
            File.WriteAllBytes( path , tex.EncodeToPNG() );
            UnityEngine.Object.DestroyImmediate( tex );

            Debug.Log( "[Screenshot] " + w + "x" + h + " from " + cam.name + " : " + path );
            ShowNotification( "Screenshot saved  " + w + "x" + h );
        }
        finally {
            cam.targetTexture    = oldTarget;
            RenderTexture.active = oldActive;
            big.Release();
            small.Release();
            UnityEngine.Object.DestroyImmediate( big );
            UnityEngine.Object.DestroyImmediate( small );
        }
    }


    // a little toast on the Game view ( or the Scene view )
    static void ShowNotification( string text )
    {
        var gameViewType = typeof( Editor ).Assembly.GetType( "UnityEditor.GameView" );
        var objs         = gameViewType != null ? Resources.FindObjectsOfTypeAll( gameViewType ) : new UnityEngine.Object[0];
        EditorWindow win = objs.Length > 0 ? objs[0] as EditorWindow : SceneView.lastActiveSceneView;

        if ( win != null ) win.ShowNotification( new GUIContent( text ) , 2 );
    }
}
