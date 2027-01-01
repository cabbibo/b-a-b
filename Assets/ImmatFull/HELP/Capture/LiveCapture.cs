#if BUILD_CAPTURE || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

/*
 *
 * LIVE CAPTURE. The capture build's video recorder ( Bird Island > Build > Capture Build + Run ).
 *
 * F1 - F10 each record a different shot, straight to an MP4 while you fly. Press the key
 * once to start and again to stop. Pressing a different F key stops this one and starts that one.
 *
 *     F1  Game Camera            16:9, exactly what you see
 *     F2  Game Camera Vertical   9:16, for phones
 *     F3  Chase                  drone behind the bird
 *     F4  Face                   drone in front, looking back at the bird
 *     F5  Orbit                  circles the bird
 *     F6  Flyby                  plants itself ahead and lets the bird whoosh past
 *     F7  Tripod                 dropped ahead of the bird when you press the key
 *     F8  Wide Cinema            2.39:1, far back and to the side
 *     F9  Triptych               9:16, chase / face / orbit stacked
 *     F10 Top Down               high above, holding its compass
 *
 *     F11 Screenshot             the game camera as a 4K PNG, rendered at 8K and shrunk
 *                                ( or click a PS4 / PS5 controller's touchpad )
 *
 *     F12 Settings               frame rate , quality , each shot's size / shape / lens , and a
 *                                button to open the Captures folder. Kept between runs ( PlayerPrefs )
 *
 * The angles are CaptureCameras and the frames come from CaptureRig.RenderShot ( so the same
 * lenses and post processing as the Capture window ), from the CaptureRig in BaseScene.
 * Frames come back off the GPU without waiting ( AsyncGPUReadback ) and get piped to ffmpeg
 * on another thread. ffmpeg.exe sits next to the game ( the capture build copies it there ),
 * or anywhere on PATH. Videos land in Captures/ next to the game.
 *
 * It is live, so the video runs at real speed : if the game drops under frameRate a frame is
 * repeated, so it stutters rather than speeding up. No sound.
 *
 * Only exists in the capture build ( BUILD_CAPTURE ), or in the editor with
 * Bird Island > Capture > Live Capture In Play Mode ticked.
 *
 */
[DefaultExecutionOrder( 32001 )] // after CaptureRigLate, so the bird and feathers are posed
public class LiveCapture : MonoBehaviour
{
    public const string EditorPrefKey = "BeABird.LiveCaptureInEditor";

    public int frameRate = 60;

    [Tooltip("Live, so cheaper than the Capture window's defaults. Put back on the CaptureRig when recording stops.")]
    [Range( 1 , 2 )] public int superSample = 1;
    [Range( 1 , 8 )] public int msaa        = 4;

    [Header("F11 Screenshot")]
    [Tooltip("The short side in pixels. 2160 = 4K.")]
    public int screenshotShortSide = 2160;

    [Tooltip("2 renders at twice the size and shrinks it, for the smoothest edges and feathers.")]
    [Range( 1 , 2 )] public int screenshotSuperSample = 2;

    [Header("Video Quality")]
    [Tooltip("ffmpeg's quality number ( -cq on NVIDIA , -crf otherwise ) : lower is better and bigger. 18 looks lossless.")]
    [Range( 0 , 40 )] public int videoQuality = 18;

    // more than this many frames waiting for ffmpeg and new ones get dropped
    const int MaxQueued = 16;

    static readonly KeyCode[] Keys = {
        KeyCode.F1 , KeyCode.F2 , KeyCode.F3 , KeyCode.F4 , KeyCode.F5 ,
        KeyCode.F6 , KeyCode.F7 , KeyCode.F8 , KeyCode.F9 , KeyCode.F10
    };

    CaptureShot[]  shots;
    CaptureCamera  tripod;

    CaptureShot    still;
    CaptureCamera  gameAngle;
    bool           stillRequested , stillPending;

    int   recording = -1;
    float startTime;
    int   framesQueued;
    int   dropped;
    int   savedSuperSample , savedMsaa;

    Process                                  ffmpeg;
    Thread                                   writer;
    BlockingCollection<(byte[] buf , int n)> queue;
    ConcurrentBag<byte[]>                    pool;
    string                                   outPath;

    string status;
    float  statusUntil;


    // replaced by BirdCapture ( F12 ) , which owns the F keys and the controller now. Kept for FindFfmpeg
    // and in case it's wanted back : put the attribute back on Create
    static void Create()
    {
#if !BUILD_CAPTURE
        if ( !UnityEditor.EditorPrefs.GetBool( EditorPrefKey , false ) ) return;
#endif
        var go = new GameObject( "Live Capture" );
        DontDestroyOnLoad( go );
        go.AddComponent<LiveCapture>();
    }


    public static string Folder => Path.GetFullPath( Path.Combine( Application.dataPath , ".." , "Captures" ) );


    // next to the game first ( the capture build puts it there ) , then PATH
    public static string FindFfmpeg()
    {
        string local = Path.GetFullPath( Path.Combine( Application.dataPath , ".." , "ffmpeg.exe" ) );
        if ( File.Exists( local ) ) return local;

        foreach ( string dir in ( Environment.GetEnvironmentVariable( "PATH" ) ?? "" ).Split( ';' ) ) {
            try {
                string p = Path.Combine( dir.Trim() , "ffmpeg.exe" );
                if ( File.Exists( p ) ) return p;
            }
            catch { }
        }

        return null;
    }


    // ================================================================== the 10 shots

    void Awake()
    {
        var game  = Angle( "Game" , CaptureCamera.Mode.GameCamera , null );
        var chase = Angle( "Chase" , CaptureCamera.Mode.Drone , c => c.droneOffset = new Vector3( 0f , 1.5f , -7f ) );
        var face  = Angle( "Face" , CaptureCamera.Mode.Drone , c => c.droneOffset = new Vector3( 0f , .5f , 5f ) );
        var orbit = Angle( "Orbit" , CaptureCamera.Mode.Orbit , null );
        var flyby = Angle( "Flyby" , CaptureCamera.Mode.Flyby , null );
        tripod    = Angle( "Tripod" , CaptureCamera.Mode.Tripod , c => c.fieldOfView = 30f );
        var wide  = Angle( "Wide" , CaptureCamera.Mode.Drone , c => { c.droneOffset = new Vector3( 10f , 6f , -20f ); c.fieldOfView = 50f; } );
        var top   = Angle( "Top Down" , CaptureCamera.Mode.Drone , c => {
            c.droneOffset = new Vector3( 0f , 30f , -4f );
            c.offsetSpace = CaptureCamera.OffsetSpace.World;
            c.fieldOfView = 50f;
        } );

        shots = new[] {
            Shot( "Game Camera" ,          CaptureShot.Aspect.Landscape_16x9 , game ),
            Shot( "Game Camera Vertical" , CaptureShot.Aspect.Portrait_9x16 ,  game ),
            Shot( "Chase" ,                CaptureShot.Aspect.Landscape_16x9 , chase ),
            Shot( "Face" ,                 CaptureShot.Aspect.Landscape_16x9 , face ),
            Shot( "Orbit" ,                CaptureShot.Aspect.Landscape_16x9 , orbit ),
            Shot( "Flyby" ,                CaptureShot.Aspect.Landscape_16x9 , flyby ),
            Shot( "Tripod" ,               CaptureShot.Aspect.Landscape_16x9 , tripod ),
            Shot( "Wide Cinema" ,          CaptureShot.Aspect.Cinema_239x1 ,   wide ),
            Shot( "Triptych" ,             CaptureShot.Aspect.Portrait_9x16 ,  chase , face , orbit ),
            Shot( "Top Down" ,             CaptureShot.Aspect.Landscape_16x9 , top ),
        };

        gameAngle = game;
        still     = Shot( "Screenshot" , CaptureShot.Aspect.Landscape_16x9 , game );

        defaults = Settings();
        LoadSettings();

        Say( "Capture build : F1 - F10 record a shot , same key again to stop , F11 screenshot , F12 settings" , 8f );
    }


    CaptureCamera Angle( string label , CaptureCamera.Mode mode , Action<CaptureCamera> setup )
    {
        var go = new GameObject( "Angle " + label );
        go.transform.SetParent( transform , false );

        var cc = go.AddComponent<CaptureCamera>();
        cc.mode = mode;
        setup?.Invoke( cc );
        return cc;
    }


    static CaptureShot Shot( string label , CaptureShot.Aspect aspect , CaptureCamera a , CaptureCamera b = null , CaptureCamera c = null )
    {
        return new CaptureShot {
            name        = label,
            aspect      = aspect,
            camera      = a,
            cameraB     = b,
            cameraC     = c,
            layout      = b != null ? CaptureShot.Layout.TriptychAngles : CaptureShot.Layout.Single,
            arrangement = CaptureShot.Arrangement.Stacked,
        };
    }


    // ================================================================== frame

    void Update()
    {
        for ( int i = 0; i < Keys.Length; i++ ) {
            if ( !Input.GetKeyDown( Keys[i] ) ) continue;

            bool same = recording == i;

            if ( recording >= 0 ) Stop();
            if ( !same ) Begin( i );
        }

        if ( ( Input.GetKeyDown( KeyCode.F11 ) || TouchpadPressed() ) && !stillPending ) {
            if ( CaptureRig.instance == null ) Say( "No CaptureRig in the scene , can't take a screenshot" );
            else stillRequested = true;
        }

        if ( Input.GetKeyDown( KeyCode.F12 ) ) {
            ShowMenu( !menuOpen );
        }
    }


    void LateUpdate()
    {
        CaptureRig rig = CaptureRig.instance;

        if ( rig == null || !Context( out var c ) ) return;

        if ( stillRequested ) {
            stillRequested = false;
            Screenshot( rig , c );
        }

        if ( recording < 0 ) return;

        CaptureShot s = shots[recording];

        for ( int i = 0; i < s.PanelCount; i++ ) {
            s.PanelCamera( i ).Evaluate( c , Time.deltaTime );
        }

        // video frames due by now : 0 when the game runs faster than the video , more than 1 when slower
        int due = Mathf.FloorToInt( ( Time.unscaledTime - startTime ) * frameRate ) + 1 - framesQueued;
        if ( due <= 0 ) return;

        rig.RenderShot( s , 1f , -1 );
        framesQueued += due;

        var q = queue;
        AsyncGPUReadback.Request( s.output , 0 , TextureFormat.RGBA32 , r => OnFrame( r , due , q ) );
    }


    void OnFrame( AsyncGPUReadbackRequest r , int copies , BlockingCollection<(byte[] , int)> q )
    {
        if ( r.hasError || q.IsAddingCompleted ) return;

        if ( q.Count >= MaxQueued ) {
            dropped += copies;
            return;
        }

        var data = r.GetData<byte>();
        byte[] buf = pool.TryTake( out var b ) && b.Length == data.Length ? b : new byte[data.Length];
        data.CopyTo( buf );
        q.Add( ( buf , copies ) );
    }


    // ================================================================== F11 screenshot

    /*
     * The game camera at 4K , rendered at 8K and shrunk ( no MSAA : the supersampling already
     * smooths the edges , and MSAA on an 8K HDR target costs gigabytes ). Comes back off the GPU
     * without waiting and gets encoded on another thread , so the game doesn't hitch. The big
     * render targets are thrown away straight after.
     */
    void Screenshot( CaptureRig rig , CaptureCamera.Context c )
    {
        gameAngle.Evaluate( c , 0f );

        int ss = rig.superSample , ms = rig.msaa;
        rig.superSample  = screenshotSuperSample;
        rig.msaa         = 1;
        still.shortSide  = screenshotShortSide;
        rig.RenderShot( still , 1f , -1 );
        rig.superSample  = ss;
        rig.msaa         = ms;

        Directory.CreateDirectory( Folder );
        string path = Path.Combine( Folder , DateTime.Now.ToString( "yyyyMMdd_HHmmss_fff" ) + "_Screenshot.png" );
        int    w    = still.output.width , h = still.output.height;

        stillPending = true;
        Say( "Screenshot " + w + "x" + h + " ..." );

        AsyncGPUReadback.Request( still.output , 0 , TextureFormat.RGBA32 , r => {
            byte[] px = r.hasError ? null : r.GetData<byte>().ToArray();
            FreeStill();
            stillPending = false;

            if ( px == null ) { Say( "Screenshot failed" ); return; }

            new Thread( () => {
                for ( int i = 3; i < px.Length; i += 4 ) px[i] = 255; // opaque , like the rig's stills
                File.WriteAllBytes( path , ImageConversion.EncodeArrayToPNG( px , UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB , (uint)w , (uint)h ) );
                Debug.Log( "[LiveCapture] Saved " + path );
                status      = "Saved " + Path.GetFileName( path ) + "  ( Captures folder next to the game )";
                statusUntil = float.MaxValue;
            } ) { IsBackground = true , Name = "LiveCapture screenshot" }.Start();
        } );
    }


    void FreeStill()
    {
        void Free( RenderTexture rt ) { if ( rt != null ) { rt.Release(); Destroy( rt ); } }

        Free( still.output );
        if ( still.panelRender != null ) foreach ( var rt in still.panelRender ) Free( rt );
        if ( still.panelFinal != null ) foreach ( var rt in still.panelFinal ) Free( rt );

        still.output      = null;
        still.panelRender = null;
        still.panelFinal  = null;
    }


    // ================================================================== start / stop

    void Begin( int index )
    {
        CaptureRig rig = CaptureRig.instance;

        if ( rig == null ) { Say( "No CaptureRig in the scene , can't record" ); return; }
        if ( !Context( out var c ) ) { Say( "No bird to record yet" ); return; }

        string exe = FindFfmpeg();
        if ( exe == null ) { Say( "ffmpeg.exe not found next to the game or on PATH" ); return; }

        CaptureShot s    = shots[index];
        Vector2Int  size = s.Size();

        Directory.CreateDirectory( Folder );
        outPath = Path.Combine( Folder , DateTime.Now.ToString( "yyyyMMdd_HHmmss" ) + "_F" + ( index + 1 ) + "_" + s.name.Replace( ' ' , '_' ) + ".mp4" );

        // NVIDIA cards encode on the GPU , anything else on the CPU
        string codec = SystemInfo.graphicsDeviceVendor.ToUpper().Contains( "NVIDIA" )
                ? "-c:v h264_nvenc -preset p5 -rc vbr -cq " + videoQuality + " -b:v 0"
                : "-c:v libx264 -preset veryfast -crf " + videoQuality;

        string args = "-y -loglevel error -f rawvideo -pix_fmt rgba -s " + size.x + "x" + size.y + " -r " + frameRate +
                      " -i - -vf vflip " + codec + " -pix_fmt yuv420p \"" + outPath + "\"";

        var log = new StringBuilder();
        ffmpeg = new Process {
            StartInfo = new ProcessStartInfo( exe , args ) {
                UseShellExecute        = false,
                RedirectStandardInput  = true,
                RedirectStandardError  = true,
                CreateNoWindow         = true,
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

        // the tripod gets dropped ahead of the bird , off to the side
        if ( s.camera == tripod ) {
            Vector3 ahead = Vector3.ProjectOnPlane( c.birdVelocity.sqrMagnitude > 1f ? c.birdVelocity : c.birdRotation * Vector3.forward , Vector3.up ).normalized;
            Vector3 side  = Vector3.Cross( Vector3.up , ahead );
            tripod.transform.position = c.birdPosition + ahead * 25f + side * 8f + Vector3.down * 2f;
        }

        for ( int i = 0; i < s.PanelCount; i++ ) {
            s.PanelCamera( i ).Snap();
        }

        savedSuperSample = rig.superSample;
        savedMsaa        = rig.msaa;
        rig.superSample  = superSample;
        rig.msaa         = msaa;

        queue        = new BlockingCollection<(byte[] , int)>();
        pool         = new ConcurrentBag<byte[]>();
        recording    = index;
        startTime    = Time.unscaledTime;
        framesQueued = 0;
        dropped      = 0;

        Process p    = ffmpeg;
        var     q    = queue;
        var     bufs = pool;
        string  path = outPath;
        writer = new Thread( () => Write( p , q , bufs , path , log ) ) { IsBackground = true , Name = "LiveCapture ffmpeg" };
        writer.Start();

        Say( "REC  F" + ( index + 1 ) + " " + s.name + "  " + size.x + "x" + size.y , 0f );
    }


    void Stop()
    {
        CaptureRig rig = CaptureRig.instance;

        if ( rig != null ) {
            rig.superSample = savedSuperSample;
            rig.msaa        = savedMsaa;
        }

        AsyncGPUReadback.WaitAllRequests(); // the last few frames are still on their way back
        queue.CompleteAdding();             // the writer finishes the file on its own

        float seconds = Time.unscaledTime - startTime;
        Say( "Saving " + Path.GetFileName( outPath ) + "  " + seconds.ToString( "0.0" ) + "s" +
             ( dropped > 0 ? "  ( " + dropped + " frames dropped , the encoder couldn't keep up )" : "" ) );

        recording = -1;
    }


    // the writer thread : frames to ffmpeg , then close it so it finishes the mp4
    void Write( Process p , BlockingCollection<(byte[] buf , int n)> q , ConcurrentBag<byte[]> bufs , string path , StringBuilder log )
    {
        Stream stdin = p.StandardInput.BaseStream;

        try {
            foreach ( var frame in q.GetConsumingEnumerable() ) {
                for ( int i = 0; i < frame.n; i++ ) {
                    stdin.Write( frame.buf , 0 , frame.buf.Length );
                }
                bufs.Add( frame.buf );
            }
        }
        catch ( IOException ) { } // ffmpeg stopped early , its log says why
        finally {
            try { stdin.Close(); } catch { }
            p.WaitForExit();
        }

        if ( p.ExitCode == 0 ) {
            Debug.Log( "[LiveCapture] Saved " + path );
            status = "Saved " + Path.GetFileName( path ) + "  ( Captures folder next to the game )";
        } else {
            Debug.LogError( "[LiveCapture] ffmpeg failed on " + path + "\n" + log );
            status = "ffmpeg failed , see the log";
        }
        statusUntil = float.MaxValue; // set from this thread , OnGUI times it out
    }


    void OnApplicationQuit()
    {
        if ( menuOpen ) SaveSettings();

        if ( recording >= 0 ) {
            Stop();
            writer?.Join( 5000 );
        }
    }


    // a PS4 / PS5 controller's touchpad click = F11 , in the build ( in the editor the toolbar's
    // Screenshot button does it , ScreenshotToolbar )
    static bool TouchpadPressed()
    {
#if UNITY_EDITOR
        return false;
#else
        foreach ( var pad in UnityEngine.InputSystem.Gamepad.all ) {
            if ( pad is UnityEngine.InputSystem.DualShock.DualShockGamepad ds && ds.touchpadButton.wasPressedThisFrame ) return true;
        }

        return false;
#endif
    }


    // ================================================================== F12 settings

    /*
     * Everything the menu changes is one number under a name ( "FrameRate" , "Shot3.Size" ,
     * "Angle Chase.Fov" ... ), saved in PlayerPrefs as LiveCapture.<name> when the menu closes.
     * defaults is how it all started, for Reset.
     */
    const string PrefPrefix = "LiveCapture.";

    bool                      menuOpen;
    Vector2                   menuScroll;
    Dictionary<string , float> defaults;

    static readonly int[]    FrameRates   = { 24 , 30 , 60 };
    static readonly int[]    SuperSamples = { 1 , 2 };
    static readonly int[]    Msaas        = { 1 , 2 , 4 , 8 };
    static readonly int[]    ShotSides    = { 720 , 1080 , 1440 , 2160 };
    static readonly int[]    StillSides   = { 1080 , 1440 , 2160 , 4320 };
    static readonly int[]    Aspects      = { 0 , 1 , 2 , 3 , 4 }; // CaptureShot.Aspect , not Custom
    static readonly string[] AspectNames  = { "16:9" , "9:16" , "1:1" , "4:5" , "2.39:1" };


    void ShowMenu( bool open )
    {
        if ( open == menuOpen ) return;

        menuOpen = open;
        if ( !open ) SaveSettings();
    }


    // the lenses the shots use , once each ( not the game camera's , it's whatever the game has )
    List<CaptureCamera> Angles()
    {
        var list = new List<CaptureCamera>();

        foreach ( var s in shots ) {
            foreach ( var a in new[] { s.camera , s.cameraB , s.cameraC } ) {
                if ( a != null && a.mode != CaptureCamera.Mode.GameCamera && !list.Contains( a ) ) list.Add( a );
            }
        }

        return list;
    }


    Dictionary<string , float> Settings()
    {
        var s = new Dictionary<string , float> {
            ["FrameRate"]       = frameRate,
            ["SuperSample"]     = superSample,
            ["Msaa"]            = msaa,
            ["VideoQuality"]    = videoQuality,
            ["StillSize"]       = screenshotShortSide,
            ["StillSuperSample"] = screenshotSuperSample,
        };

        for ( int i = 0; i < shots.Length; i++ ) {
            s["Shot" + i + ".Size"]   = shots[i].shortSide;
            s["Shot" + i + ".Aspect"] = (int)shots[i].aspect;
        }

        foreach ( var a in Angles() ) s[a.name + ".Fov"] = a.fieldOfView;

        return s;
    }


    void Apply( Dictionary<string , float> s )
    {
        frameRate             = (int)s["FrameRate"];
        superSample           = (int)s["SuperSample"];
        msaa                  = (int)s["Msaa"];
        videoQuality          = (int)s["VideoQuality"];
        screenshotShortSide   = (int)s["StillSize"];
        screenshotSuperSample = (int)s["StillSuperSample"];

        for ( int i = 0; i < shots.Length; i++ ) {
            shots[i].shortSide = (int)s["Shot" + i + ".Size"];
            shots[i].aspect    = (CaptureShot.Aspect)(int)s["Shot" + i + ".Aspect"];
        }

        foreach ( var a in Angles() ) a.fieldOfView = s[a.name + ".Fov"];
    }


    void LoadSettings()
    {
        var s = new Dictionary<string , float>( defaults );

        foreach ( string k in defaults.Keys ) {
            if ( PlayerPrefs.HasKey( PrefPrefix + k ) ) s[k] = PlayerPrefs.GetFloat( PrefPrefix + k );
        }

        Apply( s );
    }


    void SaveSettings()
    {
        foreach ( var kv in Settings() ) PlayerPrefs.SetFloat( PrefPrefix + kv.Key , kv.Value );
        PlayerPrefs.Save();
    }


    void ResetSettings()
    {
        Apply( defaults );
        foreach ( string k in defaults.Keys ) PlayerPrefs.DeleteKey( PrefPrefix + k );
        PlayerPrefs.Save();
    }


    static void OpenFolder()
    {
        Directory.CreateDirectory( Folder );
        Process.Start( "explorer.exe" , "\"" + Folder + "\"" );
    }


    void DrawMenu()
    {
        // the same size on a 4K screen as on a 1080p one
        float scale = Mathf.Max( 1f , Screen.height / 1080f );
        GUI.matrix = Matrix4x4.Scale( new Vector3( scale , scale , 1f ) );

        float w = 620f , h = Mathf.Min( 900f , Screen.height / scale - 80f );
        GUILayout.BeginArea( new Rect( Screen.width / scale - w - 20f , 60f , w , h ) , "Capture Settings  ( F12 closes )" , GUI.skin.window );
        menuScroll = GUILayout.BeginScrollView( menuScroll );

        var head = new GUIStyle( GUI.skin.label ) { fontStyle = FontStyle.Bold };

        GUILayout.BeginHorizontal();
        if ( GUILayout.Button( "Open Captures Folder" , GUILayout.Height( 30 ) ) ) OpenFolder();
        if ( GUILayout.Button( "Reset To Defaults" , GUILayout.Height( 30 ) ) ) ResetSettings();
        if ( GUILayout.Button( "Close" , GUILayout.Height( 30 ) ) ) ShowMenu( false );
        GUILayout.EndHorizontal();
        GUILayout.Label( Folder );

        // ( a recording's size and settings are fixed till it stops )
        bool busy = recording >= 0;
        if ( busy ) GUILayout.Label( "Recording : stop it ( its F key ) to change sizes and video settings" );

        GUILayout.Space( 8 );
        GUILayout.Label( "VIDEO  F1 - F10" , head );
        GUI.enabled  = !busy;
        frameRate    = Pick( "Frame Rate" , frameRate , FrameRates , n => n + " fps" );
        superSample  = Pick( "Super Sample" , superSample , SuperSamples , n => n + "x" );
        msaa         = Pick( "MSAA" , msaa , Msaas , n => n + "x" );
        videoQuality = Slide( "Quality ( lower = better , bigger files )" , videoQuality , 0 , 40 );
        GUI.enabled  = true;

        GUILayout.Space( 8 );
        GUILayout.Label( "SCREENSHOT  F11" , head );
        screenshotShortSide   = Pick( "Size" , screenshotShortSide , StillSides , n => n + "p" );
        screenshotSuperSample = Pick( "Super Sample" , screenshotSuperSample , SuperSamples , n => n + "x" );

        GUILayout.Space( 8 );
        GUILayout.Label( "SHOTS" , head );
        for ( int i = 0; i < shots.Length; i++ ) {
            GUI.enabled = recording != i;
            GUILayout.Label( "F" + ( i + 1 ) + "  " + shots[i].name + "   " + shots[i].Size().x + "x" + shots[i].Size().y );
            shots[i].shortSide = Pick( "   Size" , shots[i].shortSide , ShotSides , n => n + "p" );
            shots[i].aspect    = (CaptureShot.Aspect)Pick( "   Shape" , (int)shots[i].aspect , Aspects , n => AspectNames[n] );
        }
        GUI.enabled = true;

        GUILayout.Space( 8 );
        GUILayout.Label( "LENSES  ( shared by every shot that uses them , change any time )" , head );
        foreach ( var a in Angles() ) {
            a.fieldOfView = Slide( a.name.Replace( "Angle " , "" ) + " Field Of View" , Mathf.RoundToInt( a.fieldOfView ) , 10 , 100 );
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
        GUI.matrix = Matrix4x4.identity;
    }


    // a row of buttons , the one that's on lit up
    static int Pick( string label , int value , int[] options , Func<int , string> name )
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label( label , GUILayout.Width( 170 ) );

        foreach ( int o in options ) {
            if ( GUILayout.Toggle( value == o , name( o ) , GUI.skin.button ) ) value = o;
        }

        GUILayout.EndHorizontal();
        return value;
    }


    static int Slide( string label , int value , int min , int max )
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label( label + "  " + value , GUILayout.Width( 330 ) );
        value = Mathf.RoundToInt( GUILayout.HorizontalSlider( value , min , max ) );
        GUILayout.EndHorizontal();
        return value;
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


    void Say( string message , float seconds = 4f )
    {
        status      = message;
        statusUntil = seconds > 0f ? Time.unscaledTime + seconds : float.MaxValue;
        Debug.Log( "[LiveCapture] " + message );
    }


    // on screen only , never in the video ( the shots render through their own lenses )
    void OnGUI()
    {
        if ( menuOpen ) DrawMenu();

        if ( statusUntil == float.MaxValue && recording < 0 && status != null && !status.StartsWith( "REC" ) ) {
            statusUntil = Time.unscaledTime + 4f; // a message from the writer thread , give it 4 seconds
        }

        string text = recording >= 0
                ? "● REC  F" + ( recording + 1 ) + " " + shots[recording].name + "  " + ( Time.unscaledTime - startTime ).ToString( "0.0" ) + "s"
                : Time.unscaledTime < statusUntil ? status : null;

        if ( string.IsNullOrEmpty( text ) ) return;

        var style = new GUIStyle( GUI.skin.label ) { fontSize = 18 , fontStyle = FontStyle.Bold };
        style.normal.textColor = recording >= 0 ? new Color( 1f , .25f , .2f ) : Color.white;

        GUI.color = new Color( 0f , 0f , 0f , .5f );
        GUI.DrawTexture( new Rect( 8 , 8 , style.CalcSize( new GUIContent( text ) ).x + 16 , 32 ) , Texture2D.whiteTexture );
        GUI.color = Color.white;
        GUI.Label( new Rect( 16 , 12 , 1200 , 30 ) , text , style );
    }
}
#endif
