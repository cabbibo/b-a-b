#if BUILD_CAPTURE || UNITY_EDITOR
using System;
using UnityEngine;

/*
 *
 * EVERYTHING THE F12 MENU CHANGES ( see BirdCapture ) . One object , saved as JSON in PlayerPrefs , so
 * the menu in the game and the Bird Capture window in edit mode change the same numbers.
 *
 * Draw() is the settings half of both menus : plain GUILayout , so it works in OnGUI and in an
 * EditorWindow alike.
 *
 */
[Serializable]
public class BirdCaptureSettings
{
    const string PrefKey = "BirdCapture.Settings";

    // ------------------------------------------------------------ what's in the frame

    public enum Layout { Single , Stacked , SideBySide }

    // the angles a panel can show ( BirdCapture makes one CaptureCamera for each , in this order )
    public static readonly string[] AngleNames = {
        "Game" , "Tripod A" , "Tripod B" , "Top Down" , "Side" , "Loose Follow" , "Flyby ( auto )"
    };

    public Layout layout       = Layout.Single;
    public int    singleAspect = 0;                     // CaptureShot.Aspect , not Custom
    public int[]  panels       = { 0 , 3 , 4 };          // an angle for each panel ( Single uses the first )
    public int    gap          = 0;
    public bool   overrideScreen = false;               // the screen shows what's being captured

    // ------------------------------------------------------------ video

    public int   videoSide    = 1080; // short side of the whole frame
    public int   frameRate    = 60;
    public int   codec        = 0;    // CodecNames
    public int   quality      = 16;   // -cq / -crf : lower is better and bigger
    public bool  encodeAfter  = false; // lossless while flying , compressed with the encoder / quality above once it stops
    public bool  lockedTiming = false;
    public bool  audio        = true;
    public int   superSample  = 1;
    public int   msaa         = 4;
    public int   gameSource   = 0;    // 0 render it again ( any size ) , 1 take the screen ( cheapest )
    public bool  flipScreen   = false;

    // ------------------------------------------------------------ trailer text ( BirdCapture.UpdateTrailerText )

    public bool   trailerText     = false; // shown at all
    public string trailerMessage  = "";    // empty = whatever it says in the scene
    public float  trailerScale    = 1f;    // times its size in the scene
    public float  trailerDistance = 10f;   // metres in front of where it was placed
    public float  trailerLightness = 1f;   // the opal's body tint , 1 white , 0 black ( Bird Opal text )
    public float  trailerColorMultiplier = 1f; // the whole text's colour , times this ( Bird Opal text )
    public int    trailerMode     = 0;     // 0 in the world , 1 on screen ( over everything , after the post )
    public Vector2 trailerScreenPos = new Vector2( .5f , .5f ); // on screen : where its middle is , 0 - 1

    // ------------------------------------------------------------ screenshots and stills

    public int   shotSide        = 2160; // short side of the whole frame
    public int   shotSuperSample = 2;
    public bool  shotJpg         = false;

    public int   stillsMode  = 0;     // 0 off , 1 while recording , 2 always
    public float stillsEvery = 1f;
    public int   stillsWidth = 1920;
    public bool  stillsJpg   = true;

    // ------------------------------------------------------------ the PS button

    public enum Action { Nothing , Screenshot , Record , FreeCam }

    public Action psTap    = Action.Screenshot;
    public Action psHold   = Action.Record;
    public Action psDouble = Action.FreeCam;

    // ------------------------------------------------------------ free cam

    public bool  freezeWithFreeCam = true;
    public float moveSpeed         = 12f;
    public float fastMultiplier    = 4f;
    public float moveSmoothing     = 3f;   // how quickly it gets up to speed and stops : low = floaty
    public float lookSpeed         = 110f; // degrees a second at full stick
    public float mouseSensitivity  = .12f;
    public float lookSmoothing     = 8f;
    public bool  gentleMove        = false; // stopped , it sways round where it is , looking at the focus point
    public float gentleAmount      = .3f;   // metres
    public float gentleSpeed       = .08f;  // loops a second
    public float focusDistance     = 5f;    // metres ahead , what it keeps looking at

    // ------------------------------------------------------------ the angles

    public float birdSize = 2f; // metres , for "how much of the frame the bird fills"

    public bool  tripodTrack = true;

    public float topDistance = 4f; // metres above the bird
    public float topFov  = 40f;

    public float sideDistance = 3f;
    public float sideForward  = 0f;
    public float sideHeight   = .5f;
    public float sideFov      = 40f;

    public float looseAngle     = 160f; // round the bird , 0 = in front , 180 = behind
    public float looseElevation = 15f;
    public float looseDistance  = 4f;
    public float looseLooseness = .6f;
    public float looseFov       = 45f;

    public float flybyFill   = .3f;
    public float flybyMaxFov = 60f;
    public float flybySide   = 4f;

    // where the tripods and the flyby aim , off the bird ( metres , along its heading ) : 0 , 0 = right in the middle
    public float lookAhead = 0f;
    public float lookSide  = 0f;

    // ------------------------------------------------------------ gamepad overlay

    public bool  overlay        = false;
    public int   overlayStyle   = 0;    // 0 PS4 , 1 Bird Face
    public bool  overlayButtons = true;
    public bool  overlayPost    = false;
    public int   overlayCorner  = 2;
    public int   overlayPanel   = 0;
    public float overlaySize    = .25f; // of the panel's width
    public float overlayOpacity = 1f;


    public static readonly string[] CodecNames = {
        "HEVC  NVIDIA" , "H.264  NVIDIA" , "HEVC lossless  NVIDIA ( huge )" , "H.264  CPU ( any card )"
    };

    public static readonly string[] AspectNames  = { "16:9" , "9:16" , "1:1" , "4:5" , "2.39:1" };
    public static readonly string[] LayoutNames  = { "Single" , "Vertical triptych ( stacked )" , "Horizontal triptych ( side by side )" };
    public static readonly string[] ActionNames  = { "Nothing" , "Screenshot" , "Record start / stop" , "Free cam on / off" };
    public static readonly string[] CornerNames  = { "Bottom Left" , "Bottom" , "Bottom Right" , "Top Left" , "Top Right" };
    public static readonly string[] StyleNames   = { "PS4" , "Bird Face" };
    public static readonly string[] SourceNames  = { "Render it again" , "Take the screen ( cheapest )" };

    static readonly int[] VideoSides   = { 720 , 1080 , 1440 , 2160 };
    static readonly int[] ShotSides    = { 1080 , 1440 , 2160 , 4320 };
    static readonly int[] StillWidths  = { 720 , 1080 , 1920 , 2560 , 3840 };
    static readonly int[] FrameRates   = { 24 , 30 , 60 };
    static readonly int[] SuperSamples = { 1 , 2 };
    static readonly int[] Msaas        = { 1 , 2 , 4 , 8 };


    public int PanelCount => layout == Layout.Single ? 1 : 3;


    // ================================================================== saving

    public static BirdCaptureSettings Load()
    {
        var s = new BirdCaptureSettings();

        if ( PlayerPrefs.HasKey( PrefKey ) ) {
            try { JsonUtility.FromJsonOverwrite( PlayerPrefs.GetString( PrefKey ) , s ); }
            catch { }
        }

        if ( s.panels == null || s.panels.Length != 3 ) s.panels = new[] { 0 , 3 , 4 };
        for ( int i = 0; i < 3; i++ ) s.panels[i] = Mathf.Clamp( s.panels[i] , 0 , AngleNames.Length - 1 ); // ( the angle list got shorter )
        return s;
    }


    public void Save()
    {
        PlayerPrefs.SetString( PrefKey , JsonUtility.ToJson( this ) );
        PlayerPrefs.Save();
    }


    // ================================================================== the menu

    static bool showVideo = true , showStills , showPs , showFreeCam , showAngles , showOverlay;

    /*
     * recording : sizes and video settings are fixed till it stops , so those are greyed out.
     * Returns true if anything changed.
     */
    public bool Draw( bool recording )
    {
        bool was = GUI.changed;
        GUI.changed = false;

        var head = new GUIStyle( GUI.skin.label ) { fontStyle = FontStyle.Bold };

        // ---- frame
        GUILayout.Label( "WHAT GETS CAPTURED" , head );
        GUI.enabled = !recording;
        layout = (Layout)Pick( "Layout" , (int)layout , LayoutNames.Length , i => LayoutNames[i] , true );

        if ( layout == Layout.Single ) {
            singleAspect = Pick( "Shape" , singleAspect , AspectNames.Length , i => AspectNames[i] );
        }
        GUI.enabled = true;

        for ( int p = 0; p < PanelCount; p++ ) {
            string label = layout == Layout.Single ? "Angle" : layout == Layout.Stacked ? new[] { "Top" , "Middle" , "Bottom" }[p] : new[] { "Left" , "Middle" , "Right" }[p];
            panels[p] = Pick( label , panels[p] , AngleNames.Length , i => AngleNames[i] , true );
        }

        if ( layout != Layout.Single ) {
            GUILayout.BeginHorizontal();
            GUILayout.Label( "Presets" , GUILayout.Width( 150 ) );
            if ( GUILayout.Button( "Game + Tripod A + Tripod B" ) ) panels = new[] { 0 , 1 , 2 };
            if ( GUILayout.Button( "Game + Top Down + Side" ) ) panels = new[] { 0 , 3 , 4 };
            GUILayout.EndHorizontal();

            GUI.enabled = !recording;
            gap = Slide( "Gap ( pixels , between and round the outside )" , gap , 0 , 80 );
            GUI.enabled = true;
        }

        // ---- the screen
        GUILayout.Space( 4 );
        overrideScreen = GUILayout.Toggle( overrideScreen , " Override the screen : show what's being captured instead of the game" );

        // ---- screenshots every so often ( out here , not in a fold , so it's easy to find )
        GUILayout.Space( 4 );
        bool every = GUILayout.Toggle( stillsMode != 0 , " Take screenshots every " + stillsEvery.ToString( "0.#" ) + " seconds" );
        stillsMode = !every ? 0 : stillsMode == 0 ? 2 : stillsMode;
        if ( stillsMode != 0 ) {
            stillsEvery = SlideF( "   Seconds between" , stillsEvery , .25f , 60f );
            stillsMode  = GUILayout.Toggle( stillsMode == 1 , "    Only while recording" ) ? 1 : 2;
            stillsWidth = Pick( "   Width" , stillsWidth , StillWidths , n => n + "px" );
            stillsJpg   = Pick( "   File" , stillsJpg ? 1 : 0 , 2 , i => i == 0 ? "PNG" : "JPG" ) == 1;
        }

        // ---- video
        if ( Fold( "VIDEO" , ref showVideo , head ) ) {
            GUI.enabled  = !recording;
            videoSide    = Pick( "Size ( short side )" , videoSide , VideoSides , n => n + "p" );
            frameRate    = Pick( "Frame Rate" , frameRate , FrameRates , n => n + " fps" );
            codec        = Pick( "Encoder" , codec , CodecNames.Length , i => CodecNames[i] , true );
            if ( codec != 2 ) quality = Slide( "Quality ( lower = better , bigger )" , quality , 0 , 35 );
            if ( codec < 2 ) encodeAfter = GUILayout.Toggle( encodeAfter , " Encode after ( lossless while flying , compressed at its best when you stop )" );
            superSample  = Pick( "Super Sample" , superSample , SuperSamples , n => n + "x" );
            msaa         = Pick( "MSAA" , msaa , Msaas , n => n + "x" );
            gameSource   = Pick( "Game angle" , gameSource , SourceNames.Length , i => SourceNames[i] );
            if ( gameSource == 1 ) {
                GUILayout.Label( "   the game itself , drawn at the video's size while recording ( no super sampling ) , costs nothing extra" );
                flipScreen = GUILayout.Toggle( flipScreen , " Flip it ( only if it still comes out upside down )" );
            }
            audio        = GUILayout.Toggle( audio , " Sound : the game's sound in the video ( not with locked timing )" );
            lockedTiming = GUILayout.Toggle( lockedTiming , " Locked timing : every frame steps the game exactly 1 / fps ( slows down if it has to , never speeds up )" );
            GUI.enabled  = true;
        }

        // ---- stills
        if ( Fold( "SCREENSHOTS" , ref showStills , head ) ) {
            shotSide        = Pick( "Screenshot size ( short side )" , shotSide , ShotSides , n => n + "p" );
            shotSuperSample = Pick( "Screenshot super sample" , shotSuperSample , SuperSamples , n => n + "x" );
            shotJpg         = Pick( "Screenshot file" , shotJpg ? 1 : 0 , 2 , i => i == 0 ? "PNG" : "JPG" ) == 1;
        }

        // ---- PS button
        if ( Fold( "PS BUTTON" , ref showPs , head ) ) {
            psTap    = (Action)Pick( "Tap" , (int)psTap , ActionNames.Length , i => ActionNames[i] );
            psHold   = (Action)Pick( "Hold" , (int)psHold , ActionNames.Length , i => ActionNames[i] );
            psDouble = (Action)Pick( "Double tap" , (int)psDouble , ActionNames.Length , i => ActionNames[i] );
            GUILayout.Label( "   ( with a double tap set , a single tap waits a moment to be sure )" );
        }

        // ---- free cam
        if ( Fold( "FREE CAM" , ref showFreeCam , head ) ) {
            freezeWithFreeCam = GUILayout.Toggle( freezeWithFreeCam , " Freeze the world while it's on" );
            moveSpeed         = SlideF( "Move speed" , moveSpeed , 1f , 80f );
            fastMultiplier    = SlideF( "Fast ( Shift / L3 ) times" , fastMultiplier , 1f , 10f );
            moveSmoothing     = SlideF( "Momentum ( low = floaty )" , moveSmoothing , .5f , 20f );
            lookSpeed         = SlideF( "Stick look speed" , lookSpeed , 20f , 300f );
            mouseSensitivity  = SlideF( "Mouse look speed" , mouseSensitivity , .02f , .5f );
            lookSmoothing     = SlideF( "Look smoothing ( low = smoother )" , lookSmoothing , 1f , 30f );
            gentleMove        = GUILayout.Toggle( gentleMove , " Gentle move : stopped , it sways round where it is , looking at the focus point" );
            GUI.enabled       = gentleMove;
            focusDistance     = SlideF( "Focus point distance ( m )" , focusDistance , .2f , 100f );
            gentleAmount      = SlideF( "Sway ( m )" , gentleAmount , .01f , 3f );
            gentleSpeed       = SlideF( "Sway speed" , gentleSpeed , .01f , .5f );
            GUI.enabled       = true;
        }

        // ---- angles
        if ( Fold( "ANGLES" , ref showAngles , head ) ) {
            birdSize = SlideF( "Bird size ( m , for the flyby zoom )" , birdSize , .1f , 6f );

            GUILayout.Label( "Tripod A / B   ( placed from the free cam : 1 / 2 , d-pad left / right )" );
            tripodTrack = GUILayout.Toggle( tripodTrack , " Turn to follow the bird ( like the flyby , below ) , else they look where you pointed them" );

            GUILayout.Label( "Top Down" );
            topDistance = SlideF( "   Distance to bird" , topDistance , .5f , 40f );
            topFov  = SlideF( "   Field of view" , topFov , 10f , 90f );

            GUILayout.Label( "Side   ( to the bird's right , looking at it )" );
            sideDistance = SlideF( "   Distance to bird" , sideDistance , .5f , 40f );
            sideForward  = SlideF( "   Forward ( - behind )" , sideForward , -20f , 20f );
            sideHeight   = SlideF( "   Height" , sideHeight , -10f , 10f );
            sideFov      = SlideF( "   Field of view" , sideFov , 10f , 90f );

            GUILayout.Label( "Loose Follow" );
            looseAngle     = SlideF( "   Round ( 0 front , 90 right , 180 behind )" , looseAngle , -180f , 180f );
            looseElevation = SlideF( "   Up / down" , looseElevation , -60f , 85f );
            looseDistance  = SlideF( "   Distance to bird" , looseDistance , .5f , 60f );
            looseLooseness = SlideF( "   Looseness" , looseLooseness , 0f , 1f );
            looseFov       = SlideF( "   Field of view" , looseFov , 10f , 90f );

            GUILayout.Label( "Following tripods + Flyby   ( the flyby picks its own spots ahead of the bird )" );
            flybyFill   = SlideF( "   Bird fills ( zooms to it )" , flybyFill , .05f , .8f );
            flybyMaxFov = SlideF( "   Widest field of view" , flybyMaxFov , 10f , 100f );
            lookAhead   = SlideF( "   Look offset ahead ( 0 = bird in the middle )" , lookAhead , -10f , 10f );
            lookSide    = SlideF( "   Look offset to the side ( 0 = bird in the middle )" , lookSide , -10f , 10f );
            flybySide   = SlideF( "   Flyby : distance to bird ( off to the side )" , flybySide , 0f , 40f );
        }

        // ---- overlay
        if ( Fold( "GAMEPAD OVERLAY" , ref showOverlay , head ) ) {
            overlay = GUILayout.Toggle( overlay , " Show the controller in the capture" );
            if ( overlay ) {
                overlayStyle   = Pick( "Style" , overlayStyle , StyleNames.Length , i => StyleNames[i] );
                overlayButtons = GUILayout.Toggle( overlayButtons , " Buttons and d-pad too ( else just sticks and triggers )" );
                overlayPost    = GUILayout.Toggle( overlayPost , " Under the post processing ( bloom , grading ... get it too )" );
                overlayCorner  = Pick( "Corner" , overlayCorner , CornerNames.Length , i => CornerNames[i] , true );
                if ( PanelCount > 1 ) overlayPanel = Pick( "On panel" , overlayPanel , 3 , i => ( i + 1 ).ToString() );
                overlaySize    = SlideF( "Size" , overlaySize , .1f , .6f );
                overlayOpacity = SlideF( "Opacity" , overlayOpacity , .1f , 1f );
            }
        }

        bool changed = GUI.changed;
        GUI.changed = was || changed;
        return changed;
    }


    static bool Fold( string label , ref bool open , GUIStyle head )
    {
        GUILayout.Space( 8 );
        open = GUILayout.Toggle( open , ( open ? "▼ " : "► " ) + label , head );
        return open;
    }


    // a row of buttons , the one that's on lit up ( wrap : two to a row , for long names )
    static int Pick( string label , int value , int count , Func<int , string> name , bool wrap = false )
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label( label , GUILayout.Width( 150 ) );

        for ( int i = 0; i < count; i++ ) {
            if ( wrap && i > 0 && i % 2 == 0 ) {
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Space( 154 );
            }

            if ( GUILayout.Toggle( value == i , name( i ) , GUI.skin.button ) ) value = i;
        }

        GUILayout.EndHorizontal();
        return value;
    }


    static int Pick( string label , int value , int[] options , Func<int , string> name )
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label( label , GUILayout.Width( 150 ) );

        foreach ( int o in options ) {
            if ( GUILayout.Toggle( value == o , name( o ) , GUI.skin.button ) ) value = o;
        }

        GUILayout.EndHorizontal();
        return value;
    }


    static int Slide( string label , int value , int min , int max )
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label( label + "  " + value , GUILayout.Width( 300 ) );
        value = Mathf.RoundToInt( GUILayout.HorizontalSlider( value , min , max ) );
        GUILayout.EndHorizontal();
        return value;
    }


    static float SlideF( string label , float value , float min , float max )
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label( label + "  " + value.ToString( max <= 1f ? "0.00" : "0.0" ) , GUILayout.Width( 300 ) );
        value = GUILayout.HorizontalSlider( value , min , max );
        GUILayout.EndHorizontal();
        return value;
    }
}
#endif
