using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;

/*

    MENU GUI POST : post processing on just the GUI . On the Menu ( next to the Menu Controller ) , or on any other
    overlay canvas ( the tutorials' ) : they all use the Menu Controller's GUI Post Profile / Weight . An overlay
    canvas is drawn after every camera ( post too ) , so while the canvas is showing ( the Menu : the menu's up ,
    any other : something in it can be seen ; edit mode : its canvas is on ) :

        the canvas        -> Screen Space Camera , drawn by its own camera ( only the canvas's layer ; the tutorials'
                             parked far away so it sees nothing else ) into its own see-through texture
        that camera       -> its own PostProcessLayer , looking only at a volume on a spare layer ( an unnamed one ,
                             taken out of the main camera's post layers ) with the GUI Post Profile on it
        the texture       -> laid over the screen ( premultiplied : what the post adds outside the letters , glow ,
                             grain , shows too ) on an overlay canvas in the menu's place

    Off : the canvas back to overlay , the camera off . The camera ( "GUI Post" , in the Menu / next to the others ) is made the first
    time and never saved . The canvas is put back before every save , so the scene always keeps overlay .
    Only the Menu's also brings the loading area's look in edit mode ( EditLook ) .

*/
[ExecuteAlways]
public class MenuGuiPost : MonoBehaviour
{
    const int VolumeLayer = 31; // ( unnamed , nothing uses it )

    MenuController menu;        // ( the GUI Post Profile's )
    bool           isMenu;      // on the Menu itself
    Canvas         canvas;
    UnityEngine.UI.Graphic[] graphics; // not the Menu : what's in it , to tell whether anything's showing
    float          graphicsAt;
    Camera         mainCam;

    GameObject        root;
    Camera            cam;
    PostProcessVolume volume;
    RenderTexture     texture;
    RenderTexture     mask;      // the menu before the post : how solid it is ( posts don't all keep that )
    UnityEngine.Rendering.CommandBuffer maskCopy;
    Canvas            overlay;
    UnityEngine.UI.RawImage image;

    bool       on;
    RenderMode modeWas;
    Camera     cameraWas;
    float      planeWas;

#if UNITY_EDITOR
    void OnEnable()
    {
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
    }

    void OnSceneSaving( UnityEngine.SceneManagement.Scene scene , string path )
    {
        if ( scene == gameObject.scene ) { Off(); if ( isMenu ) EditLook( false ); } // ( on again next frame )
    }

    // edit mode : the menu's canvas on -> the menu's look and place ( the loading area's , like the menu in play :
    // its post , its contents showing , the main camera at its camera spot ) , off -> all back as it was
    LoadingArea editArea;
    bool        editLook;
    Transform   editCam;
    Vector3     editCamPos;
    Quaternion  editCamRot;
    bool        editContentsWas;
    bool        editLoadingOnlyWas;

    void EditLook( bool show )
    {
        if ( show == editLook ) return;
        if ( editArea == null ) editArea = FindObjectOfType<LoadingArea>( true );
        if ( editArea == null || God.instance == null || God.postController == null ) return;
        editLook = show;
        if ( show ) {
            editArea.ApplyLook( false );
            if ( editArea.contents != null ) editContentsWas = editArea.contents.activeSelf;
            if ( editArea.loadingOnly != null ) editLoadingOnlyWas = editArea.loadingOnly.activeSelf;
            editArea.Show( false );
            var c = Camera.main;
            editCam = c != null ? c.transform : null;
            if ( editCam != null ) {
                editCamPos = editCam.position;
                editCamRot = editCam.rotation;
                editArea.GetCameraPose( out var p , out var r );
                editCam.SetPositionAndRotation( p , r );
            }
        }
        else {
            editArea.RestoreLook();
            if ( editArea.contents != null ) editArea.contents.SetActive( editContentsWas );
            if ( editArea.loadingOnly != null ) editArea.loadingOnly.SetActive( editLoadingOnlyWas );
            if ( editCam != null ) editCam.SetPositionAndRotation( editCamPos , editCamRot );
        }
    }
#endif

    void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
        if ( isMenu ) EditLook( false );
#endif
        Off();
        if ( root != null ) DestroyImmediate( root );
        if ( overlay != null ) DestroyImmediate( overlay.gameObject );
        if ( texture != null ) { texture.Release(); DestroyImmediate( texture ); }
        if ( mask != null ) { mask.Release(); DestroyImmediate( mask ); }
    }

    // the Menu's canvas and controller , or this canvas and the Menu Controller wherever it is
    void Find()
    {
        if ( menu == null ) {
            menu = GetComponent<MenuController>();
            isMenu = menu != null;
            if ( !isMenu ) menu = God.instance != null && God.sceneController != null && God.sceneController.menuController != null
                                ? God.sceneController.menuController : FindObjectOfType<MenuController>( true );
        }
        if ( canvas == null ) canvas = isMenu ? ( menu != null ? menu.canvas : null ) : GetComponent<Canvas>();
    }

    // not the Menu : anything in the canvas that can be seen ( its own and its groups' alpha )
    bool Showing()
    {
        if ( graphics == null || Time.realtimeSinceStartup - graphicsAt > 2 ) {
            graphics = canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>( true );
            graphicsAt = Time.realtimeSinceStartup;
        }
        foreach (var g in graphics) {
            if ( g != null && g.isActiveAndEnabled && g.color.a * g.canvasRenderer.GetInheritedAlpha() > .001f ) return true;
        }
        return false;
    }

    void LateUpdate()
    {
        Find();

#if UNITY_EDITOR
        if ( isMenu && !Application.isPlaying ) EditLook( canvas != null && canvas.enabled && canvas.gameObject.activeInHierarchy );
#endif

        bool want = canvas != null && canvas.enabled && canvas.gameObject.activeInHierarchy && menu != null && menu.guiPostProfile != null &&
                    ( !Application.isPlaying || ( isMenu ? menu.menuOn : Showing() ) );

        if ( !want ) {
            if ( on ) Off();
            return;
        }

        if ( root == null && !Make() ) return;

        if ( !on ) {
            modeWas = canvas.renderMode;
            cameraWas = canvas.worldCamera;
            planeWas = canvas.planeDistance;
            root.SetActive( true );
            overlay.gameObject.SetActive( true );
            on = true;
        }

        // the screen's size ( a resize remakes it )
        int w = mainCam != null ? Mathf.Max( mainCam.pixelWidth , 1 ) : Screen.width;
        int h = mainCam != null ? Mathf.Max( mainCam.pixelHeight , 1 ) : Screen.height;
        if ( texture == null || texture.width != w || texture.height != h ) {
            if ( texture != null ) { texture.Release(); DestroyImmediate( texture ); }
            texture = new RenderTexture( w , h , 24 , RenderTextureFormat.ARGBHalf ) { name = "GUI Post" , hideFlags = HideFlags.DontSave };
            cam.targetTexture = texture;
            image.texture = texture;

            // after the menu's drawn , before the post : a copy , for how solid each pixel is
            if ( mask != null ) { mask.Release(); DestroyImmediate( mask ); }
            mask = new RenderTexture( w , h , 0 , RenderTextureFormat.ARGB32 ) { name = "GUI Post Mask" , hideFlags = HideFlags.DontSave };
            if ( maskCopy != null ) cam.RemoveCommandBuffer( UnityEngine.Rendering.CameraEvent.AfterForwardAlpha , maskCopy );
            maskCopy = new UnityEngine.Rendering.CommandBuffer { name = "Menu GUI Post Mask" };
            maskCopy.Blit( UnityEngine.Rendering.BuiltinRenderTextureType.CurrentActive , mask );
            cam.AddCommandBuffer( UnityEngine.Rendering.CameraEvent.AfterForwardAlpha , maskCopy );
            image.material.SetTexture( "_Mask" , mask );
        }

        cam.cullingMask = 1 << canvas.gameObject.layer;
        volume.sharedProfile = menu.guiPostProfile;
        volume.weight = menu.guiPostWeight;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1;
        overlay.sortingOrder = canvas.sortingOrder;

        // the Menu : the camera's in the canvas ( a canvas doesn't follow a camera inside it ) , so right behind where the
        // canvas already is . The others : next to their canvas , parked far from everything ( each its own spot : two
        // canvases on one layer don't see each other ) , the canvas comes to it
        if ( isMenu ) {
            var ct = canvas.transform;
            cam.transform.SetPositionAndRotation( ct.position - ct.forward * canvas.planeDistance , ct.rotation );
        }
        // ( not far : the canvas is scaled to ~.001 , and far out floats are too coarse for it , the letters squashed and uneven )
        else cam.transform.SetPositionAndRotation( new Vector3( ( GetInstanceID() & 15 ) * 10 , -500 , 0 ) , Quaternion.identity );
    }

    public void Off()
    {
        on = false;
        if ( canvas != null && cam != null && canvas.worldCamera == cam ) {
            canvas.renderMode = modeWas;
            canvas.worldCamera = cameraWas;
            canvas.planeDistance = planeWas;
        }
        if ( root != null ) root.SetActive( false );
        if ( overlay != null ) overlay.gameObject.SetActive( false );
    }

    bool Make()
    {
        mainCam = Application.isPlaying && God.instance != null && God.camera != null ? God.camera : Camera.main;
        var mainLayer = mainCam != null ? mainCam.GetComponent<PostProcessLayer>() : null;
        var resources = mainLayer != null ? typeof( PostProcessLayer ).GetField( "m_Resources" , System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance )?.GetValue( mainLayer ) as PostProcessResources : null;
        if ( resources == null ) {
            Debug.LogWarning( "MenuGuiPost : no PostProcessLayer ( with its resources ) on the main camera to copy , no GUI post" , this );
            return false;
        }

        // the main camera's post never sees the menu's volume
        if ( ( mainLayer.volumeLayer.value & ( 1 << VolumeLayer ) ) != 0 ) mainLayer.volumeLayer &= ~( 1 << VolumeLayer );

        // made off , so the PostProcessLayer has its resources before it first switches on
        root = new GameObject( "GUI Post" ) { hideFlags = HideFlags.DontSave };
        root.SetActive( false );
        // the Menu : in it . The others : next to their canvas ( in it , the canvas wouldn't follow it to where it's parked )
        if ( isMenu || canvas.transform.parent == null ) {
            if ( isMenu ) root.transform.SetParent( transform , false );
            else UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene( root , gameObject.scene );
        }
        else {
            root.transform.SetParent( canvas.transform.parent , false );
            root.transform.SetSiblingIndex( canvas.transform.GetSiblingIndex() + 1 );
        }

        cam = root.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color( 0 , 0 , 0 , 0 );
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 10;
        cam.allowHDR = true;
        cam.allowMSAA = false;
        cam.depth = 100;

        var layer = root.AddComponent<PostProcessLayer>();
        layer.Init( resources );
        layer.volumeTrigger = root.transform;
        layer.volumeLayer = 1 << VolumeLayer;
        layer.antialiasingMode = PostProcessLayer.Antialiasing.None;

        var v = new GameObject( "Volume" ) { hideFlags = HideFlags.DontSave };
        v.layer = VolumeLayer;
        v.transform.SetParent( root.transform , false );
        volume = v.AddComponent<PostProcessVolume>();
        volume.isGlobal = true;
        volume.priority = 100;

        // laid over the screen ( its own root canvas , hidden : one inside the menu's would go Screen Space Camera with it )
        var o = new GameObject( "GUI Post Overlay" ) { hideFlags = HideFlags.HideAndDontSave };
        o.SetActive( false );
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene( o , gameObject.scene );
        overlay = o.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        var img = new GameObject( "Image" , typeof( RectTransform ) ) { hideFlags = HideFlags.DontSave };
        img.transform.SetParent( o.transform , false );
        image = img.AddComponent<UnityEngine.UI.RawImage>();
        image.raycastTarget = false;
        image.material = new Material( Shader.Find( "Hidden/MenuGuiComposite" ) ) { hideFlags = HideFlags.DontSave };
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return true;
    }
}
