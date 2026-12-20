#if BUILD_CAPTURE || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using God = WrenUtils.God;

/*
 *
 * BIRD CAPTURE. Videos , screenshots and stills while you fly , from the game camera and the angles
 * around the bird. Replaces LiveCapture. Always there in the editor ( play mode ) and in the capture
 * build ( BUILD_CAPTURE ).
 *
 *     F12   the menu : what's in the frame , sizes , encoder , the angles , the overlay ...
 *           ( in edit mode F12 opens the same settings in a window , BirdCaptureWindow )
 *     PS    the controller's PS button : tap = screenshot , hold = start / stop recording ,
 *           double tap = free cam ( all changeable in the menu )
 *     Enter   screenshot      F6  start / stop recording      F5  free cam on / off
 *     ( F11 is GameStateMenu's , F9 PostEditMenu's )
 *
 * WHAT'S IN THE FRAME. One angle , or a triptych of three : stacked ( three 16:9 panels , a tall frame )
 * or side by side ( three 9:16 panels , a wide one ). The angles :
 *
 *     Game              the game camera ( the free cam , while it's on )
 *     Tripod A / B      places you put with the free cam ( 1 / 2 , or d-pad left / right ) , locked
 *                       off where you pointed them , or turning to watch the bird go by and zooming
 *                       in so it stays big in the frame ( like the flyby )
 *     Top Down          straight above the bird looking down , close , the top of the frame its heading
 *     Side              off the bird's right , looking at it , a bit ahead or behind
 *     Loose Follow      lags behind the bird from whatever angle you set , loosely
 *     Flyby ( auto )    a following tripod that picks its own spots ahead of the bird ( CaptureCamera.Flyby )
 *
 * FREE CAM freezes the world ( time stops , the bird's pose and the game's input are held ) and hands
 * the game camera to CaptureFreeCam , so screenshots through it are the real camera , post and all.
 *
 * HOW IT STAYS LIGHT. Each angle renders through CaptureRig.RenderShot ( a stripped copy of the game
 * camera , same post ) , frames are turned into the encoder's own format ( NV12 , 1.5 bytes a pixel ,
 * BirdCaptureYuv ) on the GPU , come off it without waiting ( AsyncGPUReadback ) , and get piped raw to
 * ffmpeg on another thread , which hands them to the graphics card's own encoder ( NVENC ) : the CPU
 * only copies bytes. Stills are encoded on other threads too. "Take the
 * screen" for the Game angle copies what the game already drew instead of drawing it again.
 *
 * Files land in Captures/ next to Assets ( next to the game in a build ).
 *
 */
[DefaultExecutionOrder( -1000 )] // early LateUpdate : a frozen bird's pose goes back before Wren poses it
public class BirdCapture : MonoBehaviour
{
    public static BirdCapture instance;

    public BirdCaptureSettings settings;

    public bool Recording => recording;
    public bool FreeCamOn => freeCamOn;

    // one per BirdCaptureSettings.AngleNames
    const int Game = 0 , TripodA = 1 , TripodB = 2 , TopDown = 3 , Side = 4 , Loose = 5 , FlybyAuto = 6;

    // more than this many frames waiting for ffmpeg and new ones get dropped ( or , locked timing , waited for ).
    // A second's worth ( up to ~500MB ) : ffmpeg starting the encoder , or any hitch , takes longer than a few frames
    int MaxQueued { get { var s = video.Size(); return Mathf.Clamp( 500000000 / Mathf.Max( 1 , s.x * s.y * 3 / 2 ) , 12 , settings.frameRate ); } }

    const float HoldTime = .5f , DoubleTapTime = .3f;

    CaptureCamera[] angles;
    CaptureShot     video , still , preview;

    CaptureGamepadOverlay overlay;
    readonly CaptureFreeCam freeCam = new CaptureFreeCam();

    // ---- recording
    bool                                     recording;
    float                                    startTime;
    int                                      framesQueued , dropped , savedCaptureFramerate;
    double                                   lockedNext; // locked timing : the real time the next frame may start
    Process                                  ffmpeg;
    Thread                                   writer;
    BlockingCollection<(byte[] buf , int n)> queue;
    ConcurrentBag<byte[]>                    pool;
    string                                   outPath;
    RenderTexture                            yuv;
    BirdCaptureAudio                         audioTap;
    string                                   audioPath;
    Material                                 yuvMat;

    // ---- stills
    bool   screenshotRequested , stillPending;
    float  nextStill;
    string stillsFolder;

    // ---- the screen , for "Take the screen"
    RenderTexture screen;
    CommandBuffer screenCmd;
    Camera        screenHost;
    RenderTexture sized;    // recording : what the game camera draws into , at its panel's size
    Camera        sizedCam;

    // ---- free cam and freezing
    bool         freeCamOn , frozen , haveFrozenFrame;
    float        savedTimeScale = 1f;
    CaptureFrame frozenFrame = new CaptureFrame();
    Behaviour    heldInput;
    Vector3      camSavedPosition;
    Quaternion   camSavedRotation;
    float        camSavedFov;

    // where the free cam was when it last went off , so it ( or the bird ) can go back there for more takes
    bool         haveOldFreeCam;
    Vector3      oldFreeCamPosition;
    Quaternion   oldFreeCamRotation;
    float        oldFreeCamFov;

    // ---- tripods and the flyby spot , per scene
    [Serializable]
    public class Spot
    {
        public Vector3    position;
        public Quaternion rotation = Quaternion.identity;
        public float      fov      = 40f;
        public bool       set;
    }

    [Serializable]
    class Spots { public Spot[] spots = { new Spot() , new Spot() }; } // tripod A , tripod B

    Spots  spots = new Spots();
    string spotsScene;

    static readonly string[] SpotNames = { "Tripod A" , "Tripod B" };

    // ---- PS button
    bool  psDown , psHoldDone , tapWaiting;
    float psDownAt , tapAt;

    // ---- menu
    bool           menuOpen , previewOn;
    Vector2        menuScroll;
    CursorLockMode savedLock;
    bool           savedVisible;
    static float   lastToggle = -1f;

    string status;
    float  statusUntil;


    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Create()
    {
        var go = new GameObject( "Bird Capture" );
        DontDestroyOnLoad( go );
        go.AddComponent<BirdCapture>();
    }


    public static string Folder => LiveCapture.Folder;


    // ================================================================== setup

    void Awake()
    {
        instance = this;
        settings = BirdCaptureSettings.Load();
        lastToggle = -1f; // statics outlive play mode here ( Reload Domain is off ) , and the clock starts again

        Camera.onPostRender += ShowSized;

        angles = new CaptureCamera[BirdCaptureSettings.AngleNames.Length];

        for ( int i = 0; i < angles.Length; i++ ) {
            var go = new GameObject( "Angle " + BirdCaptureSettings.AngleNames[i] );
            go.transform.SetParent( transform , false );
            angles[i] = go.AddComponent<CaptureCamera>();
        }

        video   = new CaptureShot { name = "Video" };
        still   = new CaptureShot { name = "Screenshot" };
        preview = new CaptureShot { name = "Preview" };

        overlay = new CaptureGamepadOverlay();

        gameObject.AddComponent<BirdCaptureLate>().capture = this;

        // a recording left part way ( stopped too soon , scripts reloaded ) : carried on with here too , not just back in the editor
        FinishLeftovers();

        Say( "Bird Capture : F12 menu , PS button tap = screenshot , hold = record , double tap = free cam" , 6f );
    }


    void OnDestroy()
    {
        if ( recording ) Stop();
        if ( freeCamOn ) SetFreeCam( false );

        overlay?.Release();
        Camera.onPostRender -= ShowSized;
        SizeScreen( null , default );
        TapScreen( null );

        foreach ( var s in new[] { video , still , preview } ) FreeTargets( s );
        Free( ref yuv );
        Free( ref screen );
        if ( yuvMat != null ) Destroy( yuvMat );

        if ( instance == this ) instance = null;
    }


    void OnApplicationQuit()
    {
        settings.Save();

        if ( recording ) {
            Stop();
            writer?.Join( 5000 );
        }
    }


    // the rig does the rendering ; there's one in BaseScene , else we bring our own
    CaptureRig Rig()
    {
        if ( CaptureRig.instance == null ) gameObject.AddComponent<CaptureRig>();
        return CaptureRig.instance;
    }


    // ================================================================== frame

    void Update()
    {
        UpdateTrailerText();

        var kb = Keyboard.current;

        // typing into the menu ( the trailer text ) : the keys are the text's , not the shortcuts
        bool typing = menuOpen && GUIUtility.keyboardControl != 0;
        Typing = typing;

        if ( menuOpen ) UpdateTrailerGizmo();

        if ( kb != null && kb.f12Key.wasPressedThisFrame ) ToggleMenu(); // ( closing the menu works while typing too )

        if ( kb != null && !typing ) {
            if ( kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame ) Do( BirdCaptureSettings.Action.Screenshot );
            if ( kb.f6Key.wasPressedThisFrame ) Do( BirdCaptureSettings.Action.Record );
            if ( kb.f5Key.wasPressedThisFrame ) {
                if ( freeCamOn && kb.shiftKey.isPressed ) SetFreeCam( false , true );
                else Do( BirdCaptureSettings.Action.FreeCam );
            }

            if ( freeCamOn ) {
                if ( kb.digit1Key.wasPressedThisFrame ) PlaceSpot( 0 );
                if ( kb.digit2Key.wasPressedThisFrame ) PlaceSpot( 1 );
            }
        }

        var pad = Gamepad.current;

        if ( freeCamOn && pad != null ) {
            if ( pad.dpad.left.wasPressedThisFrame ) PlaceSpot( 0 );
            if ( pad.dpad.right.wasPressedThisFrame ) PlaceSpot( 1 );
        }

        PsButton();
    }


    // early LateUpdate , before Wren.LateUpdate poses the body : frozen , the bird goes back exactly
    // how it was ( the game's input would otherwise keep moving its wings )
    void LateUpdate()
    {
        if ( !frozen || !haveFrozenFrame ) return;

        Wren w = CaptureRig.Bird();
        if ( w != null ) CaptureRig.ApplyFrame( w , frozenFrame );
    }


    // from BirdCaptureLate.Update : after everyone else's Update , so nothing ( TimeScaler ... ) starts time again
    public void HoldFreeze()
    {
        if ( frozen ) Time.timeScale = 0f;
    }


    // from BirdCaptureLate.LateUpdate : everything's posed , so move the cameras and render
    public void LateTick()
    {
        Camera main = CaptureRig.GameCamera();

        if ( freeCamOn && main != null ) {
            freeCam.Tick( settings , Mathf.Min( Time.unscaledDeltaTime , .1f ) );
            main.transform.SetPositionAndRotation( freeCam.viewPosition , freeCam.viewRotation );
            main.fieldOfView = freeCam.fov;
        }

        LoadSpots();
        SetUpAngles();

        if ( !Context( out var c ) ) return;

        EvaluateAngles( c );

        bool useScreen = settings.gameSource == 1 && UsesGame();
        SizeScreen( useScreen && recording ? main : null , useScreen && recording ? GamePanelSize( video ) : default );
        TapScreen( useScreen ? main : null );

        if ( screenshotRequested ) {
            screenshotRequested = false;
            Screenshot();
        }

        if ( recording ) RecordFrame();

        bool stillsOn = settings.stillsMode == 2 || ( settings.stillsMode == 1 && recording );

        if ( stillsOn && Time.unscaledTime >= nextStill ) {
            nextStill = Time.unscaledTime + Mathf.Max( .1f , settings.stillsEvery );
            IntervalStill();
        }

        // override the screen : the capture , made every frame even when not recording ( recording makes it anyway )
        if ( settings.overrideScreen && !recording ) {
            PlaceMissingSpots();
            BuildShot( video , settings.videoSide );
            Render( video , 1 , settings.msaa );
        } else if ( menuOpen && previewOn && !recording ) {
            BuildShot( preview , settings.videoSide );
            Render( preview , 1 , 1 , .3f );
        }
    }


    // ================================================================== the PS button

    void PsButton()
    {
        bool down = false;

        foreach ( var pad in Gamepad.all ) {
            var b = CaptureGamepadOverlay.PsButton( pad );
            if ( b != null && b.isPressed ) down = true;
        }

        float now = Time.unscaledTime;

        if ( down && !psDown ) {
            psDownAt   = now;
            psHoldDone = false;
        }

        if ( down && !psHoldDone && settings.psHold != BirdCaptureSettings.Action.Nothing && now - psDownAt > HoldTime ) {
            psHoldDone = true;
            tapWaiting = false;
            Do( settings.psHold );
        }

        if ( !down && psDown && !psHoldDone ) {
            if ( settings.psDouble == BirdCaptureSettings.Action.Nothing ) {
                Do( settings.psTap );
            } else if ( tapWaiting && now - tapAt < DoubleTapTime ) {
                tapWaiting = false;
                Do( settings.psDouble );
            } else {
                tapWaiting = true;
                tapAt      = now;
            }
        }

        if ( tapWaiting && !down && now - tapAt >= DoubleTapTime ) {
            tapWaiting = false;
            Do( settings.psTap );
        }

        psDown = down;
    }


    public void Do( BirdCaptureSettings.Action a )
    {
        switch ( a ) {
            case BirdCaptureSettings.Action.Screenshot: screenshotRequested = true; break;
            case BirdCaptureSettings.Action.Record:     if ( recording ) Stop(); else Begin(); break;
            case BirdCaptureSettings.Action.FreeCam:    SetFreeCam( !freeCamOn ); break;
        }
    }


    // ================================================================== the angles

    // the settings onto the CaptureCameras , every frame ( cheap , and the menu can change them any time )
    void SetUpAngles()
    {
        var s = settings;

        angles[Game].mode = CaptureCamera.Mode.GameCamera;


        for ( int i = 0; i < 2; i++ ) {
            CaptureCamera a = angles[TripodA + i];
            Spot          p = spots.spots[i];
            a.mode      = CaptureCamera.Mode.Tripod;
            a.trackBird = s.tripodTrack;
            a.transform.SetPositionAndRotation( p.position , p.rotation );

            // following : the flyby's zoom . Locked off : the lens you placed it with
            Zooms( a , s );
            a.autoZoom = s.tripodTrack;
            if ( !s.tripodTrack ) a.fieldOfView = p.fov;
        }

        // straight above the bird , topDistance up
        var top = angles[TopDown];
        top.mode           = CaptureCamera.Mode.Drone;
        top.offsetSpace    = CaptureCamera.OffsetSpace.World;
        top.fieldOfView    = s.topFov;
        top.droneOffset    = Vector3.up * s.topDistance;
        top.droneSpeed     = 8f;
        top.droneOverswing = 0f;
        top.lookSpeed      = 12f;
        top.overswing      = 0f;
        top.leadTheBird    = true;  // stays right over a fast bird , at topDistance , instead of trailing it
        top.keepAboveGround = false; // it's above the bird already , and the ground check hits anything solid overhead

        var side = angles[Side];
        side.mode           = CaptureCamera.Mode.Drone;
        side.offsetSpace    = CaptureCamera.OffsetSpace.BirdHeading;
        side.droneOffset    = new Vector3( s.sideDistance , s.sideHeight , s.sideForward );
        side.fieldOfView    = s.sideFov;
        side.droneSpeed     = 5f;
        side.droneOverswing = .15f;
        side.lookSpeed      = 8f;
        side.overswing      = .15f;

        var loose = angles[Loose];
        loose.mode           = CaptureCamera.Mode.Drone;
        loose.offsetSpace    = CaptureCamera.OffsetSpace.BirdHeading;
        loose.droneOffset    = Quaternion.Euler( -s.looseElevation , s.looseAngle , 0f ) * Vector3.forward * s.looseDistance;
        loose.fieldOfView    = s.looseFov;
        loose.droneSpeed     = Mathf.Lerp( 6f , .6f , s.looseLooseness );
        loose.droneOverswing = .3f;
        loose.lookSpeed      = Mathf.Lerp( 10f , 1.5f , s.looseLooseness );
        loose.overswing      = .35f;

        var auto = angles[FlybyAuto];
        auto.mode      = CaptureCamera.Mode.Flyby;
        auto.flybySide = s.flybySide;
        Zooms( auto , s );
    }


    static void Zooms( CaptureCamera a , BirdCaptureSettings s )
    {
        a.autoZoom       = true;
        a.subjectSize    = s.birdSize;
        a.frameFill      = s.flybyFill;
        a.minFieldOfView = 2f;
        a.maxFieldOfView = s.flybyMaxFov;
        a.fieldOfView    = s.flybyMaxFov;
        a.lookSpeed      = 5f;
        a.overswing      = .3f;
    }


    void EvaluateAngles( CaptureCamera.Context c )
    {
        for ( int i = 0; i < settings.PanelCount; i++ ) {
            int a = settings.panels[i];

            bool again = false;
            for ( int j = 0; j < i; j++ ) again |= settings.panels[j] == a;

            if ( again ) continue;

            // the tripods and the flyby aim off the bird by the look offsets , along its heading
            angles[a].targetOffset = a == TripodA || a == TripodB || a == FlybyAuto
                    ? CaptureCamera.Heading( c ) * new Vector3( settings.lookSide , 0f , settings.lookAhead )
                    : Vector3.zero;

            angles[a].Evaluate( c , Time.deltaTime );
        }
    }


    void SnapAngles()
    {
        foreach ( var a in angles ) a.Snap();
    }


    bool UsesGame()
    {
        for ( int i = 0; i < settings.PanelCount; i++ ) {
            if ( settings.panels[i] == Game ) return true;
        }

        return false;
    }


    // ================================================================== tripods and the flyby spot

    void LoadSpots()
    {
        string scene = SceneManager.GetActiveScene().name;
        if ( scene == spotsScene ) return;

        spotsScene = scene;
        spots      = new Spots();

        string json = PlayerPrefs.GetString( "BirdCapture.Spots." + scene , "" );
        if ( json != "" ) {
            try { JsonUtility.FromJsonOverwrite( json , spots ); }
            catch { }
        }
    }


    void SaveSpots()
    {
        PlayerPrefs.SetString( "BirdCapture.Spots." + spotsScene , JsonUtility.ToJson( spots ) );
        PlayerPrefs.Save();
    }


    // where the game camera is now ( the free cam , while it's on )
    public void PlaceSpot( int i )
    {
        Camera cam = CaptureRig.GameCamera();
        if ( cam == null ) return;

        LoadSpots();
        spots.spots[i] = new Spot { position = cam.transform.position , rotation = cam.transform.rotation , fov = cam.fieldOfView , set = true };
        SaveSpots();
        angles[TripodA + i].Snap();

        Say( SpotNames[i] + " placed here" );
    }


    // a tripod in the frame that was never placed goes where the game camera is now
    void PlaceMissingSpots()
    {
        for ( int i = 0; i < settings.PanelCount; i++ ) {
            int a = settings.panels[i];
            int s = a == TripodA ? 0 : a == TripodB ? 1 : -1;

            if ( s >= 0 && !spots.spots[s].set ) {
                PlaceSpot( s );
                Say( SpotNames[s] + " wasn't placed ( free cam , then " + ( s + 1 ) + " ) , so it's where the camera is" );
            }
        }

        SetUpAngles();
    }


    // ================================================================== rendering

    // the shot's shape and angles , from the settings . side = short side of the whole frame : a
    // triptych's panels are only as big as their slice of it
    void BuildShot( CaptureShot s , int side )
    {
        var st = settings;

        s.camera  = angles[st.panels[0]];
        s.cameraB = angles[st.panels[1]];
        s.cameraC = angles[st.panels[2]];
        s.gap     = st.layout == BirdCaptureSettings.Layout.Single ? 0 : st.gap;

        if ( st.layout == BirdCaptureSettings.Layout.Single ) {
            s.layout    = CaptureShot.Layout.Single;
            s.aspect    = (CaptureShot.Aspect)st.singleAspect;
            s.shortSide = side;
        } else {
            bool stacked = st.layout == BirdCaptureSettings.Layout.Stacked;
            int  across  = Mathf.Max( 16 , side - s.gap * 2 );               // the panel's side along the frame's short side
            int  along   = Mathf.RoundToInt( across * 9f / 16f ) & ~1;      // and the other one ( 16:9 stacked , 9:16 side by side )

            s.layout      = CaptureShot.Layout.TriptychAngles;
            s.arrangement = stacked ? CaptureShot.Arrangement.Stacked : CaptureShot.Arrangement.SideBySide;
            s.aspect      = CaptureShot.Aspect.Custom;
            s.border      = true; // the gap round the outside too
            s.customSize  = stacked ? new Vector2Int( side , along * 3 + s.gap * 4 ) : new Vector2Int( along * 3 + s.gap * 4 , side );
        }

        // no bigger than a texture can be
        Vector2Int size = s.Size();
        float      over = Mathf.Max( size.x , size.y ) / 16384f;

        if ( over > 1f ) {
            s.shortSide  = Mathf.FloorToInt( s.shortSide / over );
            s.customSize = new Vector2Int( Mathf.FloorToInt( s.customSize.x / over ) , Mathf.FloorToInt( s.customSize.y / over ) );
        }
    }


    /*
     * One frame of the shot into s.output : every panel through its lens ( or the screen , for the Game
     * angle with "Take the screen" ) , then the gamepad overlay.
     */
    void Render( CaptureShot s , int superSample , int msaa , float scale = 1f )
    {
        CaptureRig rig  = Rig();
        Camera     main = CaptureRig.GameCamera();

        if ( rig == null || main == null ) return;

        int ssWas = rig.superSample , msWas = rig.msaa;
        rig.superSample = superSample;
        rig.msaa        = msaa;

        Vector2Int full = s.Size();
        Vector2Int size = scale >= .999f
                ? full
                : new Vector2Int( Mathf.Max( 16 , Mathf.RoundToInt( full.x * scale ) ) & ~1 , Mathf.Max( 16 , Mathf.RoundToInt( full.y * scale ) ) & ~1 );

        // ---- the overlay , drawn fresh , and under the post if that's wanted
        bool    withOverlay = settings.overlay && overlay.Ready;
        int     op          = Mathf.Clamp( settings.overlayPanel , 0 , s.PanelCount - 1 );
        RectInt panel       = s.PanelRect( op , size );
        Rect    place       = withOverlay ? overlay.Place( new Vector2Int( panel.width , panel.height ) , settings ) : default;
        bool    screenPanel = settings.gameSource == 1 && s.PanelCamera( op ) == angles[Game];

        if ( withOverlay ) overlay.Draw( settings );

        if ( withOverlay && settings.overlayPost ) {
            if ( screenPanel ) {
                // the screen's own camera ( so it's on screen too ) , placed on the whole screen
                var screenSize = new Vector2Int( main.pixelWidth , main.pixelHeight );
                overlay.AttachTo( main , overlay.Place( screenSize , settings ) , screenSize , settings.overlayOpacity );
            } else {
                if ( s.lenses == null || s.lenses.Length != 3 ) s.lenses = new Camera[3];
                if ( s.lenses[op] == null ) s.lenses[op] = rig.MakeLens( main , s.name + " " + op );
                overlay.AttachTo( s.lenses[op] , place , new Vector2Int( panel.width , panel.height ) , settings.overlayOpacity );
            }
        } else {
            overlay.AttachTo( null , default , Vector2Int.one , 0f );
        }

        // ---- the panels
        bool screenAny = settings.gameSource == 1 && screen != null && UsesGame();

        if ( !screenAny ) {
            rig.RenderShot( s , scale , -1 );
        } else {
            EnsureOutput( s , size );

            RenderTexture was = RenderTexture.active;
            RenderTexture.active = s.output;
            GL.Clear( true , true , s.gapColor );
            RenderTexture.active = was;

            for ( int i = 0; i < s.PanelCount; i++ ) {
                if ( s.PanelCamera( i ) == angles[Game] ) CopyScreen( s , i , size );
                else rig.RenderShot( s , scale , i );
            }
        }

        // ---- the overlay over the finished frame
        if ( withOverlay && !settings.overlayPost ) {
            overlay.Composite( s.output , new Rect( panel.x + place.x , panel.y + place.y , place.width , place.height ) , settings.overlayOpacity );
        }

        rig.superSample = ssWas;
        rig.msaa        = msWas;
    }


    void EnsureOutput( CaptureShot s , Vector2Int size )
    {
        if ( s.output != null && s.output.width == size.x && s.output.height == size.y ) return;

        Free( ref s.output );
        s.output = new RenderTexture( size.x , size.y , 0 , RenderTextureFormat.ARGB32 ) { name = s.name + " output" , hideFlags = HideFlags.DontSave };
        s.output.Create();
    }


    /*
     * "Take the screen" : a copy of what the game camera drew , straight after it drew it ( so one frame
     * behind the other panels , which nobody will see ) , instead of drawing it again.
     */
    void TapScreen( Camera cam )
    {
        if ( cam != null ) {
            int w = cam.pixelWidth , h = cam.pixelHeight;

            if ( screen == null || screen.width != w || screen.height != h ) {
                Free( ref screen );
                screen = new RenderTexture( w , h , 0 , RenderTextureFormat.ARGB32 ) { name = "Bird Capture screen" , hideFlags = HideFlags.DontSave };
                screen.Create();
                screenHost = null; // the command has to point at the new texture
            }
        }

        if ( screenHost == cam ) return;

        if ( screenHost != null && screenCmd != null ) screenHost.RemoveCommandBuffer( CameraEvent.AfterEverything , screenCmd );
        screenHost = cam;
        if ( cam == null ) return;

        screenCmd ??= new CommandBuffer { name = "Bird Capture screen" };
        screenCmd.Clear();
        screenCmd.Blit( BuiltinRenderTextureType.CurrentActive , screen );
        cam.AddCommandBuffer( CameraEvent.AfterEverything , screenCmd );
    }


    /*
     * recording with "Take the screen" : the game camera draws at its panel's size in the video ( 1440p
     * records a 1440p game , whatever the window is ) , and that's put on the window , under the UI.
     */
    void SizeScreen( Camera cam , Vector2Int size )
    {
        if ( cam == null || size.x <= 0 || size.y <= 0 ) {
            if ( sizedCam != null ) sizedCam.targetTexture = null;
            sizedCam = null;
            Free( ref sized );
            return;
        }

        if ( sized == null || sized.width != size.x || sized.height != size.y ) {
            if ( sizedCam != null ) sizedCam.targetTexture = null;
            Free( ref sized );
            // HDR : a camera drawing into a texture only renders HDR if the texture is , and the bloom and astigma
            // need the values over 1
            sized = new RenderTexture( size.x , size.y , 24 , RenderTextureFormat.DefaultHDR ) {
                name = "Bird Capture sized screen" , hideFlags = HideFlags.DontSave , antiAliasing = Mathf.Max( 1 , QualitySettings.antiAliasing ) };
            sized.Create();
        }

        if ( sizedCam != null && sizedCam != cam ) sizedCam.targetTexture = null;
        sizedCam = cam;
        cam.targetTexture = sized;
    }


    // the sized screen onto the window ( stretched if the window's another shape )
    void ShowSized( Camera c )
    {
        if ( c == sizedCam && sized != null && c.targetTexture == sized ) Graphics.Blit( sized , (RenderTexture)null );
    }


    // the game angle's panel , in pixels ( zero if it isn't in the shot )
    Vector2Int GamePanelSize( CaptureShot s )
    {
        Vector2Int size = s.Size();

        for ( int i = 0; i < s.PanelCount; i++ ) {
            if ( s.PanelCamera( i ) == angles[Game] ) {
                RectInt r = s.PanelRect( i , size );
                return new Vector2Int( r.width , r.height );
            }
        }

        return Vector2Int.zero;
    }


    // the screen , cropped to the panel's shape from the middle , into panel i
    void CopyScreen( CaptureShot s , int i , Vector2Int size )
    {
        RectInt r = s.PanelRect( i , size );

        float panelAspect  = (float)r.width / r.height;
        float screenAspect = (float)screen.width / screen.height;

        Vector2 scale = screenAspect > panelAspect ? new Vector2( panelAspect / screenAspect , 1f ) : new Vector2( 1f , screenAspect / panelAspect );
        Vector2 offset = ( Vector2.one - scale ) * .5f;

        // the screen comes back upside down on DirectX ( Flip in the menu turns that round , for anything else ) ;
        // drawn into the sized screen ( recording ) it's the right way up already
        bool upsideDown = SystemInfo.graphicsUVStartsAtTop && sizedCam == null;
        if ( upsideDown != settings.flipScreen ) {
            offset.y += scale.y;
            scale.y   = -scale.y;
        }

        RenderTexture tmp = RenderTexture.GetTemporary( r.width , r.height , 0 , RenderTextureFormat.ARGB32 );
        Graphics.Blit( screen , tmp , scale , offset );

        // CopyTexture counts y up from the bottom , PanelRect down from the top
        Graphics.CopyTexture( tmp , 0 , 0 , 0 , 0 , r.width , r.height , s.output , 0 , 0 , r.x , size.y - r.y - r.height );
        RenderTexture.ReleaseTemporary( tmp );
    }


    // ================================================================== video

    void Begin()
    {
        if ( Rig() == null || !Context( out _ ) ) { Say( "No bird or game camera yet , can't record" ); return; }

        string exe = LiveCapture.FindFfmpeg();
        if ( exe == null ) { Say( "ffmpeg.exe not found next to the game or on PATH" ); return; }

        PlaceMissingSpots();
        BuildShot( video , settings.videoSide );
        SnapAngles();

        Vector2Int size = video.Size();
        int        fps  = settings.frameRate;

        Directory.CreateDirectory( Path.Combine( Folder , "Video" ) );
        outPath = Path.Combine( Folder , "Video" , DateTime.Now.ToString( "yyyyMMdd_HHmmss" ) + "_" + Describe() + ".mp4" );

        string codec = Codec( size );

        // encode after : lossless now , then compressed with the real encoder and quality ( at its slowest , best
        // preset , nothing's waiting on it ) once it's stopped , and the lossless one thrown away
        string finalPath = null , finalCodec = null;
        if ( settings.encodeAfter && codec.Contains( "nvenc" ) && !codec.Contains( "lossless" ) ) {
            finalPath  = outPath;
            finalCodec = codec.Replace( "-preset p5" , "-preset p7" ) + " -g " + fps;
            outPath    = Path.ChangeExtension( outPath , null ) + "_lossless.mp4";
            codec      = "-c:v hevc_nvenc -preset p5 -tune lossless -tag:v hvc1";
        }

        string args  = "-y -loglevel error -f rawvideo -pix_fmt nv12 -s " + size.x + "x" + size.y + " -r " + fps +
                      " -i - " + codec + " -g " + fps +
                      " -color_range tv -colorspace bt709 -color_primaries bt709 -color_trc bt709 \"" + outPath + "\"";

        var log = new StringBuilder();
        ffmpeg = new Process {
            StartInfo = new ProcessStartInfo( exe , args ) {
                UseShellExecute       = false,
                RedirectStandardInput = true,
                RedirectStandardError = true,
                CreateNoWindow        = true,
            }
        };
        ffmpeg.ErrorDataReceived += ( o , e ) => { if ( e.Data != null ) lock ( log ) log.AppendLine( e.Data ); };

        try {
            ffmpeg.Start();
            ffmpeg.BeginErrorReadLine();
        }
        catch ( Exception e ) {
            Say( "Couldn't start ffmpeg : " + e.Message );
            return;
        }

        queue        = new BlockingCollection<(byte[] , int)>();
        pool         = new ConcurrentBag<byte[]>();
        recording    = true;
        startTime    = Time.unscaledTime;
        framesQueued = 0;
        dropped      = 0;
        nextStill    = 0f;
        stillsFolder = null;

        if ( settings.lockedTiming ) {
            savedCaptureFramerate = Time.captureFramerate;
            Time.captureFramerate = fps;
            lockedNext            = 0;
        }

        // the game's sound , off whatever's listening ( not with locked timing : the game runs slower than
        // the sound then , so it wouldn't line up )
        audioPath = null;
        var listener = settings.audio && !settings.lockedTiming ? FindObjectOfType<AudioListener>() : null;
        if ( listener != null ) {
            audioTap = listener.GetComponent<BirdCaptureAudio>();
            if ( audioTap == null ) audioTap = listener.gameObject.AddComponent<BirdCaptureAudio>();
            audioPath = outPath + ".audio.raw";
            audioTap.Begin( audioPath );
        }

        Process p     = ffmpeg;
        var     q     = queue;
        var     bufs  = pool;
        string  path  = outPath;
        string  sound = audioPath;
        var     tap   = audioTap;
        bool    hevc  = codec.Contains( "hevc" );
        writer = new Thread( () => Write( p , q , bufs , path , log , exe , sound , tap , hevc , finalPath , finalCodec ) ) { IsBackground = true , Name = "BirdCapture ffmpeg" };
        writer.Start();

        Say( "REC  " + size.x + "x" + size.y + "  " + fps + "fps" , 0f );
    }


    /*
     * NVIDIA : the card's own encoder ( NVENC ) takes the RGBA frames as they are and does the colour
     * conversion itself , so the CPU does nothing but copy. Anything else : x264 at its fastest preset
     * ( big files , re-encode later ). H.264 on NVENC stops at 4096 , so bigger goes to HEVC.
     */
    string Codec( Vector2Int size )
    {
        bool nvidia = SystemInfo.graphicsDeviceVendor.ToUpper().Contains( "NVIDIA" );
        int  codec  = settings.codec;

        if ( codec < 3 && !nvidia ) {
            codec = 3;
            Say( "Not an NVIDIA card , encoding on the CPU instead" );
        }

        if ( codec == 1 && Mathf.Max( size.x , size.y ) > 4096 ) codec = 0;

        string q = settings.quality.ToString();

        switch ( codec ) {
            case 0:  return "-c:v hevc_nvenc -preset p5 -tune hq -rc vbr -cq " + q + " -b:v 0 -tag:v hvc1";
            case 1:  return "-c:v h264_nvenc -preset p5 -tune hq -rc vbr -cq " + q + " -b:v 0";
            case 2:  return "-c:v hevc_nvenc -preset p5 -tune lossless -tag:v hvc1";
            default: return "-c:v libx264 -preset ultrafast -crf " + q + " -pix_fmt yuv420p";
        }
    }


    string Describe()
    {
        var s = settings;
        if ( s.layout == BirdCaptureSettings.Layout.Single ) return Clean( BirdCaptureSettings.AngleNames[s.panels[0]] );

        string list = "";
        for ( int i = 0; i < 3; i++ ) list += ( i > 0 ? "-" : "" ) + Clean( BirdCaptureSettings.AngleNames[s.panels[i]] );
        return ( s.layout == BirdCaptureSettings.Layout.Stacked ? "Vertical_" : "Horizontal_" ) + list;
    }


    static string Clean( string s ) => s.Replace( "( " , "" ).Replace( " )" , "" ).Replace( ' ' , '_' );


    void RecordFrame()
    {
        // video frames due by now : 0 when the game runs faster than the video , more than 1 when slower.
        // Locked timing : always 1 , the game's clock steps exactly one video frame
        int due = settings.lockedTiming ? 1 : Mathf.FloorToInt( ( Time.unscaledTime - startTime ) * settings.frameRate ) + 1 - framesQueued;
        if ( due <= 0 ) return;

        Render( video , settings.superSample , settings.msaa );
        framesQueued += due;

        // locked : wait for the encoder rather than lose a frame
        if ( settings.lockedTiming ) {
            float giveUp = Time.realtimeSinceStartup + 2f;
            while ( queue.Count >= MaxQueued && Time.realtimeSinceStartup < giveUp ) Thread.Sleep( 1 );

            // and never faster than real time : every frame steps the game 1 / fps , so a machine
            // running faster than the video would fly the bird in fast forward
            double wait;
            while ( ( wait = lockedNext - Time.realtimeSinceStartupAsDouble ) > 0 ) Thread.Sleep( wait > .002 ? 1 : 0 );
            lockedNext = Math.Max( lockedNext , Time.realtimeSinceStartupAsDouble - .5 / settings.frameRate ) + 1.0 / settings.frameRate;
        }

        // into NV12 , the right way up , on the GPU ( 1.5 bytes a pixel to bring back instead of 4 )
        Vector2Int size = video.Size();
        if ( yuv == null || yuv.width != size.x || yuv.height != size.y * 3 / 2 ) {
            Free( ref yuv );
            yuv = new RenderTexture( size.x , size.y * 3 / 2 , 0 , RenderTextureFormat.R8 , RenderTextureReadWrite.Linear ) { name = "Bird Capture NV12" , hideFlags = HideFlags.DontSave };
            yuv.Create();
        }
        if ( yuvMat == null ) yuvMat = new Material( Shader.Find( "Hidden/BirdCaptureYuv" ) ) { hideFlags = HideFlags.DontSave };
        Graphics.Blit( video.output , yuv , yuvMat );

        var q = queue;
        AsyncGPUReadback.Request( yuv , 0 , TextureFormat.R8 , r => OnFrame( r , due , q ) );
    }


    void OnFrame( AsyncGPUReadbackRequest r , int copies , BlockingCollection<(byte[] , int)> q )
    {
        if ( r.hasError || q.IsAddingCompleted ) return;

        if ( q.Count >= MaxQueued ) {
            dropped += copies;
            return;
        }

        var    data = r.GetData<byte>();
        byte[] buf  = pool.TryTake( out var b ) && b.Length == data.Length ? b : new byte[data.Length];
        data.CopyTo( buf );
        q.Add( ( buf , copies ) );
    }


    void Stop()
    {
        if ( !recording ) return;

        if ( settings.lockedTiming ) Time.captureFramerate = savedCaptureFramerate;

        if ( audioPath != null ) audioTap?.End(); // the sound file's finished before the writer goes to use it

        AsyncGPUReadback.WaitAllRequests(); // the last few frames are still on their way back
        queue.CompleteAdding();             // the writer finishes the file on its own

        float seconds = Time.unscaledTime - startTime;
        Say( "Saving " + Path.GetFileName( outPath ) + "  " + seconds.ToString( "0.0" ) + "s" +
             ( dropped > 0 ? "  ( " + dropped + " frames dropped , the encoder couldn't keep up )" : "" ) );

        recording = false;
    }


    // the writer thread : frames to ffmpeg , then close it so it finishes the mp4
    void Write( Process p , BlockingCollection<(byte[] buf , int n)> q , ConcurrentBag<byte[]> bufs , string path , StringBuilder log ,
                string exe , string sound , BirdCaptureAudio tap , bool hevc , string final , string finalCodec )
    {
        Stream stdin = p.StandardInput.BaseStream;

        try {
            foreach ( var frame in q.GetConsumingEnumerable() ) {
                for ( int i = 0; i < frame.n; i++ ) stdin.Write( frame.buf , 0 , frame.buf.Length );
                bufs.Add( frame.buf );
            }
        }
        catch ( IOException ) { } // ffmpeg stopped early , its log says why
        finally {
            try { stdin.Close(); } catch { }
            p.WaitForExit();
        }

        if ( p.ExitCode == 0 ) {
            var todo = new Todo {
                exe = exe , video = path , sound = tap != null ? sound : null , final = final , finalCodec = finalCodec ,
                rate = tap != null ? tap.sampleRate : 0 , channels = tap != null ? tap.channels : 0 , hevc = hevc
            };

            if ( final != null ) {
                status      = "Compressing " + Path.GetFileName( final ) + " ...";
                statusUntil = float.MaxValue;
            }

            path = Finish( todo , todo.sound != null || todo.final != null ? HoldTodo( todo ) : null );
            Debug.Log( "[BirdCapture] Saved " + path );
            status = "Saved " + Path.GetFileName( path );
        } else {
            Debug.LogError( "[BirdCapture] ffmpeg failed on " + path + "\n" + log );
            status = "ffmpeg failed , see the log";
        }
        statusUntil = float.MaxValue; // set from this thread , OnGUI times it out
    }


    /*
     * What's left once the recording's whole : the sound in , then ( encode after ) the compress. Written down
     * first ( <video>.todo ) and held open ( locked ) while it's done , so if play stops or the scripts reload
     * part way , BirdCaptureFinisher ( editor ) finds it after and does the rest. Never in a finally : a reload
     * aborts the thread , and that runs finally blocks , which would throw away the note
     */
    [Serializable]
    public class Todo
    {
        public string exe , video , sound , final , finalCodec;
        public int    rate , channels , pid; // pid : the compressing ffmpeg , so one left running can be stopped
        public bool   hevc;
    }

    static FileStream HoldTodo( Todo t )
    {
        try {
            var held = new FileStream( t.video + ".todo" , FileMode.Create , FileAccess.ReadWrite , FileShare.Read );
            WriteTodo( held , t );
            return held;
        }
        catch ( Exception e ) {
            Debug.LogWarning( "[BirdCapture] Couldn't write " + t.video + ".todo ( it won't be picked up if this stops part way ) : " + e.Message );
            return null;
        }
    }

    static void WriteTodo( FileStream held , Todo t )
    {
        if ( held == null ) return;
        byte[] json = Encoding.UTF8.GetBytes( JsonUtility.ToJson( t ) );
        held.SetLength( 0 );
        held.Write( json , 0 , json.Length );
        held.Flush( true );
    }

    static string Finish( Todo t , FileStream held )
    {
        string path = t.video;

        if ( t.sound != null ) AddSound( t.exe , t.video , t.sound , t.rate , t.channels , t.hevc );
        if ( t.final != null ) path = Compress( t.exe , t.video , t.final , t.finalCodec , pid => { t.pid = pid; WriteTodo( held , t ); } );

        if ( held != null ) {
            string note = held.Name;
            held.Dispose();
            try { File.Delete( note ); } catch { }
        }

        return path;
    }

    /*
     * Starting up ( play , or a capture build ) and the editor back out of play ( or reloaded ) : finish any
     * recording nobody's holding the note for , one after another on a thread
     */
    public static void FinishLeftovers()
    {
        string dir = Path.Combine( Folder , "Video" );
        if ( !Directory.Exists( dir ) ) return;

        var claimed = new System.Collections.Generic.List<(Todo t , FileStream held)>();

        foreach ( string note in Directory.GetFiles( dir , "*.todo" ) ) {
            FileStream held;
            try { held = new FileStream( note , FileMode.Open , FileAccess.ReadWrite , FileShare.None ); }
            catch ( IOException ) { continue; } // still being worked on

            Todo t = null;
            try {
                byte[] b = new byte[held.Length];
                held.Read( b , 0 , b.Length );
                t = JsonUtility.FromJson<Todo>( Encoding.UTF8.GetString( b ) );
            }
            catch { }

            if ( t == null || string.IsNullOrEmpty( t.video ) || !File.Exists( t.video ) ) { // nothing left to do with it
                held.Dispose();
                try { File.Delete( note ); } catch { }
                continue;
            }

            // the ffmpeg that was compressing it , if it's still going on its own : stopped , and it's done again from the start
            if ( t.pid > 0 ) {
                try {
                    var old = Process.GetProcessById( t.pid );
                    if ( old.ProcessName.ToLower().Contains( "ffmpeg" ) ) { old.Kill(); old.WaitForExit( 5000 ); }
                }
                catch { }
            }

            claimed.Add( ( t , held ) );
        }

        if ( claimed.Count == 0 ) return;

        new Thread( () => {
            foreach ( var ( t , held ) in claimed ) {
                Debug.Log( "[BirdCapture] Finishing " + Path.GetFileName( t.video ) + " ( left part way last time ) ..." );
                Debug.Log( "[BirdCapture] Saved " + Finish( t , held ) );
            }
        } ) { IsBackground = true , Name = "BirdCapture finish leftovers" }.Start();
    }


    /*
     * Encode after : the lossless recording ( and its sound , copied ) into the final one . Behind the game
     * ( below normal priority ) so flying on doesn't stutter . If it fails the lossless one is kept
     */
    static string Compress( string exe , string lossless , string final , string codecArgs , Action<int> started = null )
    {
        string args = "-y -loglevel error -i \"" + lossless + "\" -map 0 " + codecArgs + " -c:a copy" +
                      " -color_range tv -colorspace bt709 -color_primaries bt709 -color_trc bt709 \"" + final + "\"";

        try {
            using var c = Process.Start( new ProcessStartInfo( exe , args ) { UseShellExecute = false , CreateNoWindow = true , RedirectStandardError = true } );
            try { c.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            started?.Invoke( c.Id );
            string err = c.StandardError.ReadToEnd();
            c.WaitForExit();

            if ( c.ExitCode != 0 ) {
                Debug.LogError( "[BirdCapture] Couldn't compress " + lossless + " ( kept it )\n" + err );
                return lossless;
            }

            // something ( Drive , the indexer ) can still have the new file open for a moment : wait for it
            for ( int tries = 0; ; tries++ ) {
                try { File.Delete( lossless ); break; }
                catch ( IOException e ) {
                    if ( tries < 40 ) { System.Threading.Thread.Sleep( 250 ); continue; }
                    Debug.LogWarning( "[BirdCapture] Compressed " + final + " , but couldn't delete the lossless one : " + e.Message );
                    break;
                }
            }
            return final;
        }
        catch ( Exception e ) {
            Debug.LogError( "[BirdCapture] Couldn't compress " + lossless + " ( kept it ) : " + e.Message );
            return lossless;
        }
    }


    /*
     * The sound into the finished video : the video's copied as it is ( nothing re-encoded ) , the sound
     * goes in as AAC. If it fails the video and the raw sound are both kept.
     */
    static void AddSound( string exe , string video , string sound , int rate , int channels , bool hevc )
    {
        if ( !File.Exists( sound ) || new FileInfo( sound ).Length == 0 ) return;

        string both = video + ".muxing.mp4";
        string args = "-y -loglevel error -i \"" + video + "\" -f f32le -ar " + rate + " -ac " + channels + " -i \"" + sound + "\"" +
                      " -map 0:v -map 1:a -c:v copy" + ( hevc ? " -tag:v hvc1" : "" ) + " -c:a aac -b:a 320k -shortest \"" + both + "\"";

        try {
            using var mux = Process.Start( new ProcessStartInfo( exe , args ) { UseShellExecute = false , CreateNoWindow = true , RedirectStandardError = true } );
            string err = mux.StandardError.ReadToEnd();
            mux.WaitForExit();

            if ( mux.ExitCode != 0 ) {
                Debug.LogError( "[BirdCapture] Couldn't add the sound to " + video + " ( kept it as " + sound + " )\n" + err );
                return;
            }

            File.Delete( video );
            File.Move( both , video );
            File.Delete( sound );
        }
        catch ( Exception e ) {
            Debug.LogError( "[BirdCapture] Couldn't add the sound : " + e.Message );
        }
    }


    // ================================================================== screenshots and stills

    /*
     * The whole frame at screenshot size , supersampled ( no MSAA then : the supersampling smooths the
     * edges , and MSAA on a huge HDR target costs gigabytes ). The big targets are thrown away after.
     */
    void Screenshot()
    {
        if ( stillPending ) return; // the last one's still coming back off the GPU

        PlaceMissingSpots();
        BuildShot( still , settings.shotSide );

        int ss = settings.shotSuperSample;
        Render( still , ss , ss > 1 ? 1 : 8 );

        if ( still.output == null ) return;

        Directory.CreateDirectory( Path.Combine( Folder , "Screenshots" ) );
        string path = Path.Combine( Folder , "Screenshots" , DateTime.Now.ToString( "yyyyMMdd_HHmmss_fff" ) + "_" + Describe() + ( settings.shotJpg ? ".jpg" : ".png" ) );

        stillPending = true;
        Say( "Screenshot " + still.output.width + "x" + still.output.height + " ..." );
        Save( still.output , path , settings.shotJpg , () => { FreeTargets( still ); stillPending = false; } );
    }


    // every so often : the video frame ( or a fresh one at video size ) , shrunk to stillsWidth
    void IntervalStill()
    {
        if ( !recording ) {
            PlaceMissingSpots();
            BuildShot( video , settings.videoSide );
            Render( video , settings.superSample , settings.msaa );
        }

        if ( video.output == null ) return;

        if ( stillsFolder == null ) {
            stillsFolder = Path.Combine( Folder , "Stills" , DateTime.Now.ToString( "yyyyMMdd_HHmmss" ) + "_" + Describe() );
            Directory.CreateDirectory( stillsFolder );
        }

        int w = Mathf.Min( settings.stillsWidth , video.output.width );
        int h = Mathf.Max( 2 , Mathf.RoundToInt( w * (float)video.output.height / video.output.width ) );

        RenderTexture small = RenderTexture.GetTemporary( w , h , 0 , RenderTextureFormat.ARGB32 );
        Graphics.Blit( video.output , small );

        string path = Path.Combine( stillsFolder , DateTime.Now.ToString( "HHmmss_fff" ) + ( settings.stillsJpg ? ".jpg" : ".png" ) );
        Save( small , path , settings.stillsJpg , () => RenderTexture.ReleaseTemporary( small ) );
    }


    // off the GPU without waiting , encoded on another thread
    void Save( RenderTexture rt , string path , bool jpg , Action done )
    {
        int w = rt.width , h = rt.height;

        AsyncGPUReadback.Request( rt , 0 , TextureFormat.RGBA32 , r => {
            byte[] px = r.hasError ? null : r.GetData<byte>().ToArray();
            done?.Invoke();

            if ( px == null ) { Say( "Couldn't save " + Path.GetFileName( path ) ); return; }

            new Thread( () => {
                for ( int i = 3; i < px.Length; i += 4 ) px[i] = 255; // opaque
                var format = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB;
                File.WriteAllBytes( path , jpg ? ImageConversion.EncodeArrayToJPG( px , format , (uint)w , (uint)h , 0 , 95 )
                                               : ImageConversion.EncodeArrayToPNG( px , format , (uint)w , (uint)h ) );
                status      = "Saved " + Path.GetFileName( path );
                statusUntil = float.MaxValue;
            } ) { IsBackground = true , Name = "BirdCapture still" }.Start();
        } );
    }


    // ================================================================== free cam and freezing

    public void SetFreeCam( bool on , bool birdHere = false )
    {
        if ( on == freeCamOn ) return;

        Camera cam = CaptureRig.GameCamera();
        if ( on && cam == null ) { Say( "No game camera to fly" ); return; }

        freeCamOn = on;

        if ( on ) {
            camSavedPosition = cam.transform.position;
            camSavedRotation = cam.transform.rotation;
            camSavedFov      = cam.fieldOfView;
            freeCam.Begin( cam.transform , cam.fieldOfView );

            if ( settings.freezeWithFreeCam ) Freeze( true );
            Say( "Free cam : WASD / sticks , right mouse to look , 1 2 ( d-pad left right ) place Tripod A , B" , 6f );
        } else {
            haveOldFreeCam     = true;
            oldFreeCamPosition = freeCam.position;
            oldFreeCamRotation = freeCam.rotation;
            oldFreeCamFov      = freeCam.fov;

            if ( cam != null ) {
                cam.transform.SetPositionAndRotation( camSavedPosition , camSavedRotation );
                cam.fieldOfView = camSavedFov;
            }

            Freeze( false ); // first , or the frozen frame would put the bird back

            if ( birdHere ) BirdTo( freeCam.position , freeCam.rotation );
            Say( birdHere ? "Free cam off , bird here" : "Free cam off" );
        }
    }


    // back to where the free cam was when it last went off
    void FreeCamToOld()
    {
        if ( !haveOldFreeCam ) return;

        if ( !freeCamOn ) SetFreeCam( true );
        if ( !freeCamOn ) return;

        freeCam.Begin( oldFreeCamPosition , oldFreeCamRotation , oldFreeCamFov );
        Say( "Free cam : back to the old spot" );
    }

    // the bird to where the free cam was when it last went off ( same as shift F5 did there ) , for another take
    void BirdToOld()
    {
        if ( !haveOldFreeCam ) return;

        if ( freeCamOn ) SetFreeCam( false );
        else Freeze( false );

        BirdTo( oldFreeCamPosition , oldFreeCamRotation );
        Say( "Bird back at the old free cam spot" );
    }


    // the bird and everything it drags ( feathers , tail , trails , the game camera ) jump to p , facing r ,
    // keeping its speed along the new heading
    void BirdTo( Vector3 p , Quaternion r )
    {
        Wren w = CaptureRig.Bird();
        if ( w == null || w.physics == null || w.physics.rb == null ) return;

        Quaternion turn = r * Quaternion.Inverse( w.physics.rb.rotation );

        w.physics.TransportToPosition( p , turn * w.physics.rb.velocity );
        w.physics.rb.rotation = r;
        w.transform.rotation  = r;
        w.lerpedForward       = turn * w.lerpedForward;
        w.lerpedVelocity      = turn * w.lerpedVelocity;

        if ( w.state != null && w.state.onGround ) w.state.TakeOff();

        w.bird.ResetAtLocation( p );
        foreach ( TrailRenderer t in w.GetComponentsInChildren<TrailRenderer>( true ) ) t.Clear();
        w.cameraWork.Reset();
    }


    /*
     * Time stops ( so the physics , the feathers , the trails and the world's sims all hold : they run
     * off Time.deltaTime ) , the game stops reading the controller ( God.input , so the sticks only fly
     * the free cam ) , and the bird's pose is put back every frame ( LateUpdate ).
     */
    void Freeze( bool on )
    {
        if ( on == frozen ) return;

        frozen = on;

        if ( on ) {
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            Wren w = CaptureRig.Bird();
            haveFrozenFrame = w != null;
            if ( haveFrozenFrame ) CaptureRig.Fill( w , frozenFrame );

            heldInput = null;
            try { heldInput = God.input; } catch { }
            if ( heldInput != null ) heldInput.enabled = false;
        } else {
            Time.timeScale = savedTimeScale;

            if ( heldInput != null ) heldInput.enabled = true;
            heldInput = null;
        }
    }


    // ================================================================== bits

    static bool Context( out CaptureCamera.Context c )
    {
        c = default;

        Wren   w   = CaptureRig.Bird();
        Camera cam = CaptureRig.GameCamera();

        if ( w == null || cam == null ) return false;

        Transform t = CaptureRig.BirdTransform( w );
        c.birdPosition    = t.position;
        c.birdRotation    = t.rotation;
        c.birdVelocity    = w.physics != null ? w.physics.vel : Vector3.zero;
        c.gameCamPosition = cam.transform.position;
        c.gameCamRotation = cam.transform.rotation;
        c.gameCamFov      = cam.fieldOfView;
        c.time            = Time.time;
        c.future          = null;
        return true;
    }


    static void Free( ref RenderTexture rt )
    {
        if ( rt == null ) return;
        rt.Release();
        Destroy( rt );
        rt = null;
    }


    // a shot's textures ( not its lenses , they're cheap and get used again )
    static void FreeTargets( CaptureShot s )
    {
        Free( ref s.output );

        for ( int i = 0; i < 3; i++ ) {
            if ( s.panelRender != null ) Free( ref s.panelRender[i] );
            if ( s.panelFinal != null ) Free( ref s.panelFinal[i] );
        }
    }


    void Say( string message , float seconds = 4f )
    {
        status      = message;
        statusUntil = seconds > 0f ? Time.unscaledTime + seconds : float.MaxValue;
        Debug.Log( "[BirdCapture] " + message );
    }


    static void OpenFolder()
    {
        Directory.CreateDirectory( Folder );
        Process.Start( "explorer.exe" , "\"" + Folder + "\"" );
    }


    // ================================================================== the F12 menu

    // F12 in the game , and the editor's F12 menu item while playing ( both can see the same press )
    public void ToggleMenu()
    {
        if ( Time.realtimeSinceStartup - lastToggle < .25f ) return;
        lastToggle = Time.realtimeSinceStartup;

        menuOpen = !menuOpen;

        if ( menuOpen ) {
            savedLock        = Cursor.lockState;
            savedVisible     = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        } else {
            Cursor.lockState = savedLock;
            Cursor.visible   = savedVisible;
            settings.Save();
        }
    }


    // ---- trailer text : the "trailer" text in the base scene ( any text with trailer in its name , or under
    // something that has ) . Hidden unless Trailer Text is on . Placed in front of the camera , what it says
    // and its size set here

    TMPro.TMP_Text trailerText;
    GameObject     trailerRoot;
    Vector3        trailerBaseScale = Vector3.one;
    Vector3        trailerFrom;                          // where the camera was when it was placed
    Quaternion     trailerFacing = Quaternion.identity;
    bool           trailerPlaced;
    float          trailerNextFind;

    void UpdateTrailerText()
    {
        if ( trailerText == null && Time.unscaledTime >= trailerNextFind ) {
            trailerNextFind = Time.unscaledTime + 1f; // ( scenes load in later , keep looking now and then )
            FindTrailerText();
        }
        ApplyTrailerText();
    }

    bool TrailerOnScreen => settings.trailerMode == 1;

    string TrailerMessage => !string.IsNullOrEmpty( settings.trailerMessage ) ? settings.trailerMessage
                           : trailerText != null ? trailerText.text : "TRAILER";

    // on screen : its own text on an overlay canvas , drawn after everything ( the post too ) , in the trailer
    // text's font and look
    Canvas                 trailerCanvas;
    TMPro.TextMeshProUGUI  trailerGui;

    void ApplyScreenText( bool on )
    {
        if ( !on ) {
            if ( trailerCanvas != null && trailerCanvas.gameObject.activeSelf ) trailerCanvas.gameObject.SetActive( false );
            return;
        }

        if ( trailerCanvas == null ) {
            var go = new GameObject( "Trailer Text ( on screen )" );
            DontDestroyOnLoad( go );
            trailerCanvas = go.AddComponent<Canvas>();
            trailerCanvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            trailerCanvas.sortingOrder = 32000;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode         = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2( 1920 , 1080 );
            scaler.matchWidthOrHeight  = 1; // ( the same size against the height , whatever the window )

            var t = new GameObject( "Text" , typeof( RectTransform ) );
            t.transform.SetParent( go.transform , false );
            trailerGui = t.AddComponent<TMPro.TextMeshProUGUI>();
            trailerGui.alignment          = TMPro.TextAlignmentOptions.Center;
            trailerGui.enableWordWrapping = false;
            trailerGui.overflowMode       = TMPro.TextOverflowModes.Overflow;
            trailerGui.raycastTarget      = false;
            trailerGui.fontSize           = 72;
        }

        // the scene's trailer text's font and material , once it's found
        if ( trailerText != null && trailerGui.font != trailerText.font ) {
            trailerGui.font               = trailerText.font;
            trailerGui.fontSharedMaterial = trailerText.fontSharedMaterial;
            trailerGui.color              = trailerText.color;
        }

        trailerCanvas.gameObject.SetActive( true );
        if ( trailerGui.text != TrailerMessage ) trailerGui.text = TrailerMessage;
        SetTrailerLightness( trailerGui );

        RectTransform rt = trailerGui.rectTransform;
        rt.anchorMin = rt.anchorMax = settings.trailerScreenPos;
        rt.pivot            = new Vector2( .5f , .5f );
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta        = Vector2.zero;
        rt.localScale       = Vector3.one * settings.trailerScale;
    }

    // Lightness : the opal's body from white to black . On the text's own copy of its material ( fontMaterial ) ,
    // so the font's material asset is left alone
    void SetTrailerLightness( TMPro.TMP_Text t )
    {
        if ( t == null || !t.fontSharedMaterial.HasProperty( "_OpalBody" ) ) return;
        float l = settings.trailerLightness;
        Material m = t.fontMaterial;
        if ( m.GetColor( "_OpalBody" ) != new Color( l , l , l , 1 ) ) m.SetColor( "_OpalBody" , new Color( l , l , l , 1 ) );
        if ( m.HasProperty( "_ColorMultiplier" ) && m.GetFloat( "_ColorMultiplier" ) != settings.trailerColorMultiplier ) m.SetFloat( "_ColorMultiplier" , settings.trailerColorMultiplier );
    }

    // the on screen text's box , in GUI pixels
    Rect TrailerGuiRect()
    {
        Bounds b = trailerGui.textBounds;
        Vector3 lo = trailerGui.rectTransform.TransformPoint( b.min ) , hi = trailerGui.rectTransform.TransformPoint( b.max );
        return Rect.MinMaxRect( lo.x , Screen.height - hi.y , hi.x , Screen.height - lo.y );
    }

    bool FindTrailerText()
    {
        foreach ( var t in Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>() ) {
            if ( !t.gameObject.scene.IsValid() ) continue; // ( a prefab or asset , not in a scene )

            // the highest thing , it or above it , with trailer in its name
            GameObject root = null;
            for ( Transform p = t.transform; p != null; p = p.parent ) {
                if ( p.name.IndexOf( "trailer" , StringComparison.OrdinalIgnoreCase ) >= 0 ) root = p.gameObject;
            }
            if ( root == null ) continue;

            trailerText      = t;
            trailerRoot      = root;
            trailerBaseScale = root.transform.localScale;

            // one line , as wide as it needs ( no wrapping round at the box's edge )
            t.enableWordWrapping = false;
            t.overflowMode       = TMPro.TextOverflowModes.Overflow;
            t.alignment          = TMPro.TextAlignmentOptions.Center; // ( the lines centred on each other , and on where it's placed )
            return true;
        }
        return false;
    }

    void ApplyTrailerText()
    {
        ApplyScreenText( settings.trailerText && TrailerOnScreen );
        if ( trailerRoot == null ) return;

        bool world = settings.trailerText && !TrailerOnScreen;
        if ( trailerRoot.activeSelf != world ) trailerRoot.SetActive( world );
        if ( !world ) return;

        if ( !string.IsNullOrEmpty( settings.trailerMessage ) && trailerText.text != settings.trailerMessage ) {
            trailerText.text = settings.trailerMessage;
        }

        trailerRoot.transform.localScale = trailerBaseScale * settings.trailerScale;
        SetTrailerLightness( trailerText );

        if ( trailerPlaced ) {
            trailerRoot.transform.SetPositionAndRotation( trailerFrom + trailerFacing * Vector3.forward * settings.trailerDistance , trailerFacing );
        }
    }

    // in front of the camera , facing the way it looks ( so it reads the right way round from here )
    public void PlaceTrailerText()
    {
        if ( TrailerOnScreen ) {
            settings.trailerText      = true;
            settings.trailerScreenPos = new Vector2( .5f , .5f ); // ( the middle of the screen )
            Say( "Trailer text placed in the middle of the screen" );
            return;
        }

        Camera cam = CaptureRig.GameCamera();
        if ( cam == null ) return;
        if ( trailerText == null && !FindTrailerText() ) { Say( "No trailer text in the scene ( a text with trailer in its name )" ); return; }

        settings.trailerText = true;
        trailerFrom   = cam.transform.position;
        trailerFacing = cam.transform.rotation;
        trailerPlaced = true;
        ApplyTrailerText();
        Say( "Trailer text placed" );
    }

    void DrawTrailerText()
    {
        GUILayout.Space( 6 );
        GUILayout.BeginHorizontal();
        settings.trailerText = GUILayout.Toggle( settings.trailerText , " Trailer text" , GUILayout.Width( 110 ) );
        if ( GUILayout.Button( "Place trailer text here" ) ) PlaceTrailerText();
        GUILayout.EndHorizontal();

        if ( !settings.trailerText ) return;

        GUILayout.BeginHorizontal();
        GUILayout.Label( "Where" , GUILayout.Width( 150 ) );
        if ( GUILayout.Toggle( settings.trailerMode == 0 , "In the world" , GUI.skin.button ) ) settings.trailerMode = 0;
        if ( GUILayout.Toggle( settings.trailerMode == 1 , "On screen ( over everything , after the post )" , GUI.skin.button ) ) settings.trailerMode = 1;
        GUILayout.EndHorizontal();

        if ( trailerText == null ) GUILayout.Label( TrailerOnScreen ? "( no trailer text in the scene : a plain font until there is )" : "( no text with trailer in its name found yet )" );

        GUILayout.Label( "What it says  ( empty = as it is in the scene )" );
        settings.trailerMessage = GUILayout.TextArea( settings.trailerMessage ?? "" , GUILayout.MinHeight( 48 ) );

        GUILayout.BeginHorizontal();
        GUILayout.Label( "Size  " + settings.trailerScale.ToString( "0.000" ) , GUILayout.Width( 150 ) );
        // log : the small sizes get as much of the slider as the big ones
        settings.trailerScale = Mathf.Exp( GUILayout.HorizontalSlider( Mathf.Log( Mathf.Max( settings.trailerScale , .005f ) ) , Mathf.Log( .005f ) , Mathf.Log( 10f ) ) );
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label( "Lightness  " + settings.trailerLightness.ToString( "0.00" ) , GUILayout.Width( 150 ) );
        settings.trailerLightness = GUILayout.HorizontalSlider( settings.trailerLightness , 0f , 1f );
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label( "Color multiplier  " + settings.trailerColorMultiplier.ToString( "0.00" ) , GUILayout.Width( 150 ) );
        settings.trailerColorMultiplier = GUILayout.HorizontalSlider( settings.trailerColorMultiplier , 0f , 2f );
        GUILayout.EndHorizontal();

        if ( !TrailerOnScreen ) {
            GUILayout.BeginHorizontal();
            GUILayout.Label( "Distance  " + settings.trailerDistance.ToString( "0.0" ) + " m" , GUILayout.Width( 150 ) );
            settings.trailerDistance = GUILayout.HorizontalSlider( settings.trailerDistance , .5f , 100f );
            GUILayout.EndHorizontal();
        }
    }


    // ---- the trailer text's gizmo , while the menu's open : click the text to pick it , then drag
    //   the arrows  move it along its own axes ( red x , green y , blue z )
    //   the rings   turn it round them
    //   the text , or the white handle in its middle    move it across the screen
    // on screen only ( OnGUI ) , never in a capture

    public static bool Typing; // the menu has the keys ( CaptureFreeCam leaves them alone )

    const float GizmoPx = 90f; // how long the arrows are on screen

    Rect    menuScreenRect;
    bool    trailerSelected;
    int     trailerDrag = -1; // 0 - 2 an arrow , 3 - 5 a ring , 6 the text itself
    Vector2 trailerLastMouse;

    static readonly Color[] AxisColors = { new( 1f , .3f , .3f ) , new( .4f , 1f , .4f ) , new( .4f , .6f , 1f ) };

    Vector3 TrailerAxis( int i ) => trailerRoot.transform.rotation * ( i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward );

    // the world length that's GizmoPx on screen , there
    static float GizmoWorldLength( Camera cam , Vector3 at )
    {
        float d = Mathf.Max( .01f , Vector3.Dot( at - cam.transform.position , cam.transform.forward ) );
        return d * Mathf.Tan( cam.fieldOfView * .5f * Mathf.Deg2Rad ) * 2f * GizmoPx / Screen.height;
    }

    // world -> GUI pixels ( y down ) , and whether it's in front of the camera
    static Vector2 ToGui( Camera cam , Vector3 w , out bool front )
    {
        Vector3 s = cam.WorldToScreenPoint( w );
        front = s.z > 0;
        return new Vector2( s.x , Screen.height - s.y );
    }

    static Vector2 ToGui( Camera cam , Vector3 w ) => ToGui( cam , w , out _ );

    static float DistToSegment( Vector2 p , Vector2 a , Vector2 b )
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01( Vector2.Dot( p - a , ab ) / Mathf.Max( ab.sqrMagnitude , .0001f ) );
        return Vector2.Distance( p , a + ab * t );
    }

    Vector3 RingPoint( Vector3 center , int axis , float radius , float angle )
    {
        Vector3 u = TrailerAxis( ( axis + 1 ) % 3 ) , v = TrailerAxis( ( axis + 2 ) % 3 );
        return center + ( u * Mathf.Cos( angle ) + v * Mathf.Sin( angle ) ) * radius;
    }

    // the text's corners on screen
    Rect TrailerScreenRect( Camera cam )
    {
        Bounds b = trailerText.textBounds;
        Vector2 min = new( float.MaxValue , float.MaxValue ) , max = new( float.MinValue , float.MinValue );
        for ( int i = 0; i < 8; i++ ) {
            Vector3 local = b.center + Vector3.Scale( b.extents , new Vector3( ( i & 1 ) == 0 ? -1 : 1 , ( i & 2 ) == 0 ? -1 : 1 , ( i & 4 ) == 0 ? -1 : 1 ) );
            Vector2 g = ToGui( cam , trailerText.transform.TransformPoint( local ) );
            min = Vector2.Min( min , g );
            max = Vector2.Max( max , g );
        }
        return Rect.MinMaxRect( min.x , min.y , max.x , max.y );
    }

    int HitTrailerGizmo( Camera cam , Vector2 m )
    {
        Vector3 c = trailerRoot.transform.position;
        float   L = GizmoWorldLength( cam , c );
        Vector2 a = ToGui( cam , c );

        if ( Vector2.Distance( m , a ) < 12f ) return 6; // the white handle in the middle : drag it anywhere

        for ( int i = 0; i < 3; i++ ) {
            if ( DistToSegment( m , a , ToGui( cam , c + TrailerAxis( i ) * L ) ) < 8f ) return i;
        }

        for ( int i = 0; i < 3; i++ ) {
            Vector2 prev = ToGui( cam , RingPoint( c , i , L * .7f , 0 ) );
            for ( int k = 1; k <= 32; k++ ) {
                Vector2 next = ToGui( cam , RingPoint( c , i , L * .7f , k / 32f * Mathf.PI * 2f ) );
                if ( DistToSegment( m , prev , next ) < 6f ) return 3 + i;
                prev = next;
            }
        }
        return -1;
    }

    // where the mouse ray meets the plane through the text's middle , square to that axis
    bool OnRingPlane( Camera cam , Vector2 mGui , int axis , out Vector3 hit )
    {
        Ray ray = cam.ScreenPointToRay( new Vector3( mGui.x , Screen.height - mGui.y , 0 ) );
        var plane = new Plane( TrailerAxis( axis ) , trailerRoot.transform.position );
        hit = default;
        if ( !plane.Raycast( ray , out float t ) ) return false;
        hit = ray.GetPoint( t );
        return true;
    }

    // on screen : click it to pick it , drag it ( or its white handle ) anywhere
    void UpdateScreenTrailerGizmo( Mouse mouse )
    {
        if ( trailerGui == null || !trailerCanvas.gameObject.activeSelf ) { trailerDrag = -1; return; }

        Vector2 mp = mouse.position.ReadValue();
        Vector2 m  = new( mp.x , Screen.height - mp.y );

        if ( mouse.leftButton.wasPressedThisFrame && !menuScreenRect.Contains( m ) ) {
            Rect r = TrailerGuiRect();
            trailerSelected = r.Contains( m ) || ( trailerSelected && Vector2.Distance( m , r.center ) < 12f );
            trailerDrag = trailerSelected ? 6 : -1;
            trailerLastMouse = m;
        }

        if ( mouse.leftButton.isPressed && trailerDrag == 6 && m != trailerLastMouse ) {
            Vector2 d = m - trailerLastMouse;
            if ( ShiftHeld ) ShiftScaleTrailer( d );
            else settings.trailerScreenPos += new Vector2( d.x / Screen.width , -d.y / Screen.height );
            trailerLastMouse = m;
        }

        if ( !mouse.leftButton.isPressed ) trailerDrag = -1;
    }

    static bool ShiftHeld => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;

    // shift + drag the text / white handle : up bigger , down smaller , evenly ( the Size slider )
    void ShiftScaleTrailer( Vector2 d )
    {
        settings.trailerScale = Mathf.Clamp( settings.trailerScale * Mathf.Exp( -d.y * .01f ) , .005f , 10f );
    }

    void UpdateTrailerGizmo()
    {
        var mouse = Mouse.current;
        if ( mouse != null && settings.trailerText && TrailerOnScreen ) { UpdateScreenTrailerGizmo( mouse ); return; }
        Camera cam = CaptureRig.GameCamera();
        if ( mouse == null || cam == null || trailerRoot == null || !trailerRoot.activeInHierarchy ) { trailerDrag = -1; return; }

        Vector2 mp = mouse.position.ReadValue();
        Vector2 m  = new( mp.x , Screen.height - mp.y );

        if ( mouse.leftButton.wasPressedThisFrame && !menuScreenRect.Contains( m ) ) {
            trailerDrag = trailerSelected ? HitTrailerGizmo( cam , m ) : -1;
            if ( trailerDrag < 0 ) {
                trailerSelected = TrailerScreenRect( cam ).Contains( m );
                if ( trailerSelected ) trailerDrag = 6;
            }
            trailerLastMouse = m;
        }

        if ( mouse.leftButton.isPressed && trailerDrag >= 0 && m != trailerLastMouse ) {
            Transform t = trailerRoot.transform;
            Vector3   c = t.position;
            float     L = GizmoWorldLength( cam , c );

            if ( trailerDrag < 3 ) {
                // along the arrow , as far as the mouse went along it on screen
                Vector3 axis = TrailerAxis( trailerDrag );
                Vector2 sd = ToGui( cam , c + axis * L ) - ToGui( cam , c );
                float along = Vector2.Dot( m - trailerLastMouse , sd.normalized ) / Mathf.Max( sd.magnitude , 1f );
                t.position += axis * along * L;
            } else if ( trailerDrag < 6 ) {
                int axis = trailerDrag - 3;
                if ( OnRingPlane( cam , trailerLastMouse , axis , out Vector3 from ) && OnRingPlane( cam , m , axis , out Vector3 to ) ) {
                    Vector3 ax = TrailerAxis( axis );
                    float angle = Vector3.SignedAngle( from - c , to - c , ax );
                    t.rotation = Quaternion.AngleAxis( angle , ax ) * t.rotation;
                }
            } else if ( ShiftHeld ) {
                ShiftScaleTrailer( m - trailerLastMouse );
            } else {
                // across the screen , at its distance
                Vector2 d = ( m - trailerLastMouse ) * ( L / GizmoPx );
                t.position += cam.transform.right * d.x - cam.transform.up * d.y;
            }

            trailerPlaced = false; // ( it's where it's been dragged now , not Distance along the placing )
            trailerLastMouse = m;
        }

        if ( !mouse.leftButton.isPressed ) trailerDrag = -1;
    }

    static void GuiLine( Vector2 a , Vector2 b , Color color , float width )
    {
        Vector2 d = b - a;
        Matrix4x4 was = GUI.matrix;
        GUIUtility.RotateAroundPivot( Mathf.Atan2( d.y , d.x ) * Mathf.Rad2Deg , a );
        GUI.color = color;
        GUI.DrawTexture( new Rect( a.x , a.y - width * .5f , d.magnitude , width ) , Texture2D.whiteTexture );
        GUI.matrix = was;
        GUI.color = Color.white;
    }

    void DrawTrailerGizmo()
    {
        if ( Event.current.type != EventType.Repaint ) return;

        if ( settings.trailerText && TrailerOnScreen ) {
            if ( trailerGui == null || !trailerCanvas.gameObject.activeSelf ) return;
            Rect sr = TrailerGuiRect();
            Color sbox = trailerSelected ? new Color( 1f , .85f , .3f , .9f ) : new Color( 1f , 1f , 1f , .35f );
            GuiLine( new Vector2( sr.xMin , sr.yMin ) , new Vector2( sr.xMax , sr.yMin ) , sbox , 1.5f );
            GuiLine( new Vector2( sr.xMax , sr.yMin ) , new Vector2( sr.xMax , sr.yMax ) , sbox , 1.5f );
            GuiLine( new Vector2( sr.xMax , sr.yMax ) , new Vector2( sr.xMin , sr.yMax ) , sbox , 1.5f );
            GuiLine( new Vector2( sr.xMin , sr.yMax ) , new Vector2( sr.xMin , sr.yMin ) , sbox , 1.5f );
            if ( !trailerSelected ) return;
            GUI.color = Color.black;
            GUI.DrawTexture( new Rect( sr.center.x - 10 , sr.center.y - 10 , 20 , 20 ) , Texture2D.whiteTexture );
            GUI.color = trailerDrag == 6 ? Color.yellow : Color.white;
            GUI.DrawTexture( new Rect( sr.center.x - 8 , sr.center.y - 8 , 16 , 16 ) , Texture2D.whiteTexture );
            GUI.color = Color.white;
            return;
        }

        Camera cam = CaptureRig.GameCamera();
        if ( cam == null || trailerRoot == null || !trailerRoot.activeInHierarchy ) return;

        // a box round the text , so it's clear it can be clicked
        Rect r = TrailerScreenRect( cam );
        Color box = trailerSelected ? new Color( 1f , .85f , .3f , .9f ) : new Color( 1f , 1f , 1f , .35f );
        GuiLine( new Vector2( r.xMin , r.yMin ) , new Vector2( r.xMax , r.yMin ) , box , 1.5f );
        GuiLine( new Vector2( r.xMax , r.yMin ) , new Vector2( r.xMax , r.yMax ) , box , 1.5f );
        GuiLine( new Vector2( r.xMax , r.yMax ) , new Vector2( r.xMin , r.yMax ) , box , 1.5f );
        GuiLine( new Vector2( r.xMin , r.yMax ) , new Vector2( r.xMin , r.yMin ) , box , 1.5f );

        if ( !trailerSelected ) return;

        Vector3 c = trailerRoot.transform.position;
        float   L = GizmoWorldLength( cam , c );
        Vector2 a = ToGui( cam , c , out bool front );
        if ( !front ) return;

        for ( int i = 0; i < 3; i++ ) {
            Color col = trailerDrag == 3 + i ? Color.yellow : AxisColors[i] * new Color( 1 , 1 , 1 , .8f );
            Vector2 prev = ToGui( cam , RingPoint( c , i , L * .7f , 0 ) );
            for ( int k = 1; k <= 32; k++ ) {
                Vector2 next = ToGui( cam , RingPoint( c , i , L * .7f , k / 32f * Mathf.PI * 2f ) );
                GuiLine( prev , next , col , 2f );
                prev = next;
            }
        }

        for ( int i = 0; i < 3; i++ ) {
            Vector2 b = ToGui( cam , c + TrailerAxis( i ) * L );
            Color col = trailerDrag == i ? Color.yellow : AxisColors[i];
            GuiLine( a , b , col , 4f );
            GUI.color = col;
            GUI.DrawTexture( new Rect( b.x - 6 , b.y - 6 , 12 , 12 ) , Texture2D.whiteTexture );
            GUI.color = Color.white;
        }

        // the handle in the middle ( a dark edge so it shows on the snow )
        GUI.color = Color.black;
        GUI.DrawTexture( new Rect( a.x - 10 , a.y - 10 , 20 , 20 ) , Texture2D.whiteTexture );
        GUI.color = trailerDrag == 6 ? Color.yellow : Color.white;
        GUI.DrawTexture( new Rect( a.x - 8 , a.y - 8 , 16 , 16 ) , Texture2D.whiteTexture );
        GUI.color = Color.white;
    }


    static readonly Vector2Int[] WindowSizes = { new( 960 , 540 ) , new( 1280 , 720 ) , new( 1600 , 900 ) , new( 1920 , 1080 ) };

    // the buttons at the top of the menu ( and of the Bird Capture window , while playing )
    public void DrawControls()
    {
        GUILayout.BeginHorizontal();
        if ( GUILayout.Button( recording ? "■  Stop  ( F6 )" : "●  Record  ( F6 )" , GUILayout.Height( 32 ) ) ) Do( BirdCaptureSettings.Action.Record );
        if ( GUILayout.Button( "Screenshot  ( Enter )" , GUILayout.Height( 32 ) ) ) Do( BirdCaptureSettings.Action.Screenshot );
        if ( GUILayout.Button( freeCamOn ? "Free cam off  ( F5 )" : "Free cam  ( F5 )" , GUILayout.Height( 32 ) ) ) Do( BirdCaptureSettings.Action.FreeCam );
        if ( freeCamOn && GUILayout.Button( "Free cam off , bird here  ( shift F5 )" , GUILayout.Height( 32 ) ) ) SetFreeCam( false , true );
        GUILayout.EndHorizontal();

        if ( haveOldFreeCam ) {
            GUILayout.BeginHorizontal();
            if ( GUILayout.Button( "Old free cam spot" ) ) FreeCamToOld();
            if ( GUILayout.Button( "Bird to old free cam spot" ) ) BirdToOld();
            GUILayout.EndHorizontal();
        }

        if ( freeCamOn ) {
            GUILayout.BeginHorizontal();
            for ( int i = 0; i < 2; i++ ) {
                if ( GUILayout.Button( "Put " + SpotNames[i] + " here  ( " + ( i + 1 ) + " )" ) ) PlaceSpot( i );
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.BeginHorizontal();
        previewOn = GUILayout.Toggle( previewOn , " Preview" , GUILayout.Width( 90 ) );
        if ( GUILayout.Button( "Open Captures Folder" ) ) OpenFolder();
        if ( GUILayout.Button( "Reset Settings" ) ) { settings = new BirdCaptureSettings(); settings.Save(); }
        GUILayout.EndHorizontal();

        // the game's own window ( a build only , the editor's Game view sizes itself ) : smaller , so there's room beside it
        if ( !Application.isEditor ) {
            GUILayout.BeginHorizontal();
            GUILayout.Label( "Window " + Screen.width + "×" + Screen.height , GUILayout.Width( 130 ) );
            foreach ( var size in WindowSizes ) {
                if ( GUILayout.Button( size.x + "×" + size.y ) ) Screen.SetResolution( size.x , size.y , FullScreenMode.Windowed );
            }
            if ( GUILayout.Button( "Full" ) ) {
                var native = Screen.currentResolution;
                Screen.SetResolution( native.width , native.height , FullScreenMode.FullScreenWindow );
            }
            GUILayout.EndHorizontal();
        }

        DrawTrailerText();

        LoadSpots();
        string placed = "";
        for ( int i = 0; i < 2; i++ ) placed += SpotNames[i] + ( spots.spots[i].set ? " placed   " : " not placed   " );
        GUILayout.Label( placed );
    }


    void DrawMenu()
    {
        // the same size on a 4K screen as on a 1080p one
        float scale = Mathf.Max( 1f , Screen.height / 1080f );
        GUI.matrix = Matrix4x4.Scale( new Vector3( scale , scale , 1f ) );

        float sw = Screen.width / scale , sh = Screen.height / scale;
        float w  = 640f , h = Mathf.Min( 980f , sh - 80f );

        menuScreenRect = new Rect( ( sw - w - 20f ) * scale , 60f * scale , w * scale , h * scale ); // ( clicks there are the menu's , not the gizmo's )
        GUILayout.BeginArea( new Rect( sw - w - 20f , 60f , w , h ) , "Bird Capture  ( F12 closes )" , GUI.skin.window );
        DrawControls();
        menuScroll = GUILayout.BeginScrollView( menuScroll );
        settings.Draw( recording );
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // the preview , left of the menu
        RenderTexture shown = recording ? video.output : previewOn ? preview.output : null;

        if ( shown != null ) {
            float ph = Mathf.Min( sh - 120f , 700f );
            float pw = ph * shown.width / shown.height;
            if ( pw > sw - w - 60f ) { pw = sw - w - 60f; ph = pw * shown.height / shown.width; }

            GUI.DrawTexture( new Rect( sw - w - 40f - pw , 60f , pw , ph ) , shown , ScaleMode.ScaleToFit , false );
        }

        GUI.matrix = Matrix4x4.identity;
    }


    // on screen only , never in a capture ( the angles render through their own lenses , and the screen
    // copy is taken before OnGUI draws )
    void OnGUI()
    {
        // override the screen : the capture over the whole of it , black round the edges
        if ( settings.overrideScreen && video.output != null && Event.current.type == EventType.Repaint ) {
            GUI.color = Color.black;
            GUI.DrawTexture( new Rect( 0 , 0 , Screen.width , Screen.height ) , Texture2D.whiteTexture );
            GUI.color = Color.white;
            GUI.DrawTexture( new Rect( 0 , 0 , Screen.width , Screen.height ) , video.output , ScaleMode.ScaleToFit , false );
        }

        if ( menuOpen ) DrawTrailerGizmo();
        if ( menuOpen ) DrawMenu();

        if ( statusUntil == float.MaxValue && !recording && status != null && !status.StartsWith( "REC" ) ) {
            statusUntil = Time.unscaledTime + 4f; // a message from another thread , give it 4 seconds
        }

        string text = recording
                ? "● REC  " + ( Time.unscaledTime - startTime ).ToString( "0.0" ) + "s" + ( dropped > 0 ? "  " + dropped + " dropped" : "" )
                : Time.unscaledTime < statusUntil ? status : null;

        if ( freeCamOn ) text = "FREE CAM" + ( frozen ? " ( frozen )" : "" ) + ( string.IsNullOrEmpty( text ) ? "" : "   " + text );

        if ( string.IsNullOrEmpty( text ) ) return;

        var style = new GUIStyle( GUI.skin.label ) { fontSize = 18 , fontStyle = FontStyle.Bold };
        style.normal.textColor = recording ? new Color( 1f , .25f , .2f ) : Color.white;

        GUI.color = new Color( 0f , 0f , 0f , .5f );
        GUI.DrawTexture( new Rect( 8 , 8 , style.CalcSize( new GUIContent( text ) ).x + 16 , 32 ) , Texture2D.whiteTexture );
        GUI.color = Color.white;
        GUI.Label( new Rect( 16 , 12 , 1600 , 30 ) , text , style );
    }
}
#endif
