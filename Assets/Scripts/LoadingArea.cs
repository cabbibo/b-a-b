using UnityEngine;
using UnityEngine.UI;
using WrenUtils;


/*
 *
 * Where the camera waits while the next island loads. Lives in BaseScene.
 *
 * Put this on an object that stays ON, and put everything you want to see (the cube, lights,
 * the loading bar) under `contents`, which is switched on only while loading.
 *
 * The portal flow (SceneController.PortalTransition) :
 *   wormhole in -> camera here, old island unloaded -> wormhole out -> load next island
 *   (bar fills) -> wormhole in -> island switched on, bird + camera placed -> wormhole out
 *
 * If there is no LoadingArea in the scene, portals use the old lerp + fade.
 *
 */
public class LoadingArea : MonoBehaviour
{
    public static LoadingArea instance;

    [Tooltip( "Switched on while loading, off otherwise. The cube, lights, bar, etc go in here." )]
    public GameObject contents;

    [Tooltip( "Where the camera sits while loading." )]
    public Transform cameraTarget;

    [Tooltip( "What the camera looks at (the cube for now). Empty = use cameraTarget's own rotation." )]
    public Transform lookAt;

    [Tooltip( "Stay here at least this long, so a fast load doesn't just flash past. Raise it to trade time for smoothness." )]
    public float minimumTime = 2f;

    [Header( "Smooth loading" )]
    [Tooltip( "How much of each frame Unity may spend loading. Low = 2 ms, BelowNormal = 4, Normal = 10, High = 50. Lower is smoother but slower." )]
    public ThreadPriority loadingPriority = ThreadPriority.BelowNormal;

    [Tooltip( "Texture / mesh upload buffer while loading (MB). Anything bigger than this uploads all in one frame and hitches. Costs that much memory while loading." )]
    public int uploadBufferMB = 64;

    [Tooltip( "Milliseconds per frame spent uploading textures / meshes while loading. Lower is smoother but slower." )]
    public int uploadTimeSliceMs = 2;

    [Tooltip( "Build the island's IMMATERIA simulations a few per frame instead of all in the frame the island switches on." )]
    public bool buildSimulationsGradually = true;

    [Tooltip( "Milliseconds per frame the simulations may spend building. Lower = smoother, slower." )]
    public float buildBudgetMs = 6f;

    [Tooltip( "How much of the bar is loading files; the rest is building the island." )]
    [Range( 0 , 1 )] public float loadingShareOfBar = .6f;

    [Tooltip( "How long to sit on the full bar before leaving." )]
    public float holdWhenDone = .4f;

    [Tooltip( "Only shown while actually loading, hidden when we're just here for the menu (put the bar in here)." )]
    public GameObject loadingOnly;

    [Header( "Loading bar (either, both or neither)" )]
    [Tooltip( "A 3D bar : this transform's local X scale goes 0 -> its starting X scale. Pivot it at its left end (parent it under an empty at the left edge)." )]
    public Transform barFill;

    [Tooltip( "A UI bar : an Image set to Filled, fillAmount goes 0 -> 1." )]
    public Image barImage;

    [Tooltip( "How quickly the shown bar catches up to the real progress (per second)." )]
    public float barSpeed = 1.5f;

    [Header( "Look while here" )]
    [Tooltip( "Post processing while at the loading area. Empty = keep whatever the island had." )]
    public PostParameters postParameters;

    [Tooltip( "Skybox while at the loading area. Empty = keep the island's." )]
    public Material skybox;

    [Header( "Arriving (hides the hitch of a fresh island)" )]
    [Tooltip( "After the island switches on, stay blown out until this many frames in a row are quick..." )]
    public int settleStableFrames = 10;

    [Tooltip( "...where quick means under this many milliseconds..." )]
    public float settleFrameMs = 34f;

    [Tooltip( "...but never wait longer than this (seconds)." )]
    public float settleMaxTime = 4f;

    [Header( "Wormhole speeds (per frame, like PostController)" )]
    public float wormholeInSpeed  = .03f;
    public float wormholeOutSpeed = .03f;

    [Tooltip( "During the first wormhole in, the camera also slides this far (0-1) toward the portal it hit." )]
    [Range( 0 , 1 )] public float slideIntoPortal = .6f;

    [System.NonSerialized] public float shownProgress;

    Vector3 barFullScale;
    bool    haveBarScale;


    void Awake()
    {
        instance = this;

        if ( barFill != null ) {
            barFullScale = barFill.localScale;
            haveBarScale = true;
        }

        if ( contents != null ) {
            contents.SetActive( false );
        }
    }


    void OnEnable()
    {
        instance = this;
    }


    void OnDisable()
    {
        if ( instance == this ) {
            instance = null;
        }
    }


    // loading = false is the menu : same place, no bar
    public void Show( bool loading = true )
    {
        shownProgress = 0;
        SetBar( 0 );

        if ( contents != null ) {
            contents.SetActive( true );
        }

        if ( loadingOnly != null ) {
            loadingOnly.SetActive( loading );
        }
    }


    public void Hide()
    {
        if ( contents != null ) {
            contents.SetActive( false );
        }
    }


    // the island's look, saved when we arrive so the menu can put it back
    PostParameters savedPost;
    Material       savedSkybox;
    bool           setPost;

    // loading = false is the menu : the Menu Controller's Menu Post Parameters if it has one
    public void ApplyLook( bool loading = true )
    {
        savedPost = God.postController.currentPostParameterRef;
        savedSkybox = RenderSettings.skybox;

        if ( skybox != null ) {
            God.skyboxUpdater.UpdateSkybox( skybox );
        }

        var menu = God.sceneController != null ? God.sceneController.menuController : null;
        var post = !loading && menu != null && menu.menuPostParameters != null ? menu.menuPostParameters : postParameters;
        setPost = post != null;
        if ( setPost ) {
            God.postController.SetPostParameters( post , false );
        }
    }

    // back to the island's look (the menu closing; a new island sets its own instead)
    public void RestoreLook()
    {
        if ( skybox != null && savedSkybox != null ) {
            God.skyboxUpdater.UpdateSkybox( savedSkybox );
        }

        if ( setPost && savedPost != null ) {
            God.postController.SetPostParameters( savedPost , false );
        }
    }


    // where the camera goes
    public void GetCameraPose( out Vector3 position , out Quaternion rotation )
    {
        Transform from = cameraTarget != null ? cameraTarget : transform;
        position = from.position;
        rotation = from.rotation;

        if ( lookAt != null && ( lookAt.position - position ).sqrMagnitude > .0001f ) {
            rotation = Quaternion.LookRotation( lookAt.position - position , Vector3.up );
        }
    }


    // target 0-1, eases the shown bar toward it
    public void UpdateBar( float target )
    {
        shownProgress = Mathf.MoveTowards( shownProgress , Mathf.Clamp01( target ) , barSpeed * Time.unscaledDeltaTime );
        SetBar( shownProgress );
    }


    void SetBar( float v )
    {
        if ( barFill != null && haveBarScale ) {
            barFill.localScale = new Vector3( barFullScale.x * v , barFullScale.y , barFullScale.z );
        }

        if ( barImage != null ) {
            barImage.fillAmount = v;
        }
    }


#if UNITY_EDITOR
    /*
        ⋮ menu > Create UI Loading Bar
        Builds a 2D bar on screen (overlay canvas, bottom middle) under loadingOnly, hooks it
        up as barImage and switches the 3D bar off. Undo puts it all back.
    */
    [ContextMenu( "Create UI Loading Bar" )]
    void CreateUIBar()
    {
        var parent = loadingOnly != null ? loadingOnly.transform : contents != null ? contents.transform : transform;
        var sprite = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>( "UI/Skin/UISprite.psd" );

        var canvasGO = new GameObject( "Loading Bar Canvas" , typeof( Canvas ) , typeof( CanvasScaler ) );
        UnityEditor.Undo.RegisterCreatedObjectUndo( canvasGO , "Create UI Loading Bar" );
        canvasGO.transform.SetParent( parent , false );
        canvasGO.layer = LayerMask.NameToLayer( "UI" );

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2( 1920 , 1080 );
        scaler.matchWidthOrHeight = .5f;

        // background : bottom middle of the screen
        var back = NewImage( "Bar Background" , canvasGO.transform , sprite , new Color( 1 , 1 , 1 , .2f ) );
        var backRect = back.rectTransform;
        backRect.anchorMin = backRect.anchorMax = backRect.pivot = new Vector2( .5f , 0 );
        backRect.sizeDelta = new Vector2( 600 , 12 );
        backRect.anchoredPosition = new Vector2( 0 , 120 );

        // fill : stretches over the background, fills left to right
        var fill = NewImage( "Bar Fill" , back.transform , sprite , Color.white );
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.sizeDelta = Vector2.zero;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1;

        UnityEditor.Undo.RecordObject( this , "Create UI Loading Bar" );
        barImage = fill;

        if ( barFill != null ) {
            UnityEditor.Undo.RecordObject( barFill.gameObject , "Create UI Loading Bar" );
            barFill.gameObject.SetActive( false );
            barFill = null;
        }

        UnityEditor.Selection.activeGameObject = canvasGO;
    }

    static Image NewImage( string name , Transform parent , Sprite sprite , Color color )
    {
        var go = new GameObject( name , typeof( RectTransform ) , typeof( Image ) );
        go.transform.SetParent( parent , false );
        go.layer = parent.gameObject.layer;

        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
#endif
}
