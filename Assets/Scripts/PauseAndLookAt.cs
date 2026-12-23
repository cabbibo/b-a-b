using UnityEngine;
using UnityEngine.Events;
using WrenUtils;

/*

    Pause And Look At : the bird freezes, and the camera looks at something for a bit

        started by flying into this's trigger collider ( startOnEnter ) , or by an event ( Begin )
        ends after its time , pressing X ( hold ) , or an event ( End ) . Time 0 = only those last two

    The bird keeps its speed : held still while it looks , let go with the same speed it had

    Where the camera sits : at View From if there is one , else wherever the camera was when it started ( pulled in /
    out to Distance , or Distance in front of the target with From Front ) , then moving round the target :

        Orbit            : round and round it ( Amount = degrees a second )
        Seesaw           : swinging side to side round it ( Amount = degrees each way , Speed = swings a second )
        Gentle Oscillate : drifting a little about where it sits ( Amount = how far , Speed = how fast )

*/
public class PauseAndLookAt : MonoBehaviour
{
    public enum Motion
    {
        Orbit ,
        Seesaw ,
        GentleOscillate
    }

    [Header( "Look At" )]
    public Transform target;
    public Vector3   lookOffset;
    public Motion    motion = Motion.Seesaw;

    [Tooltip( "Where the camera sits ( optional ) : else where it was when it started" )]
    public Transform viewFrom;

    [Tooltip( "How far from the target ( when there's no View From )" )]
    public float distance = 20;

    [Tooltip( "Sits Distance in front of the target ( its -forward , where a text reads from ) , not where the camera was" )]
    public bool fromFront = false;

    [Tooltip( "Seesaw : swings a second . Gentle Oscillate : how fast it drifts . ( not Orbit )" )]
    public float speed  = .1f;

    [Tooltip( "Orbit : degrees a second . Seesaw : degrees each way . Gentle Oscillate : how far it drifts" )]
    public float amount = 20;
    public float FOV    = 60;

    [Tooltip( "The camera cuts straight there , and straight back ( else it blends , Blend Speed )" )]
    public bool jumpCut = true;

    [Tooltip( "How fast the camera blends in and out ( 0 - 1 a frame ) , when it's not a Jump Cut" )]
    public float blendSpeed = .03f;

    float CameraSpeed => jumpCut ? 1 : blendSpeed;

    [Header( "Starting" )]
    [Tooltip( "Flying into this's trigger collider starts it" )]
    public bool startOnEnter = true;

    public bool onlyOnce = true;

    [Header( "Ending" )]
    [Tooltip( "Seconds , 0 = till End's called . Not used with Hold ( that waits for X )" )]
    public float time = 6;

    [Tooltip( "Goes on till X is pressed ( Time's not used )" )]
    public bool  hold = false;
    public float minTimeBeforeContinue = 1;

    [Tooltip( "X ends it early ( after Min Time Before Continue ) even when it ends by itself : speed through" )]
    public bool xSkips = true;

    [Tooltip( "Circle ends it too ( Circled says it was Circle , Pressed says X , neither = its time ran out )" )]
    public bool circleEnds = false;
    public bool circled { get; private set; }
    public bool pressed { get; private set; }

    [Tooltip( "Shown once X can end it ( bottom right )" )]
    public string continueText = "X : Continue";
    [Tooltip( "With Circle Ends : shown next to it" )]
    public string circleText = "O : Cancel";
    bool prompting;

    [Header( "Controller" )]
    [Tooltip( "How far the sticks nudge the camera while it's looking ( 0 = not at all )" )]
    public float controllerWiggle = 2;

    [Tooltip( "How quickly the nudge follows the sticks ( 0 - 1 a frame )" )]
    public float wiggleFollow = .05f;

    /*
        Text : Text Display ( put where you want it ) fades in while it's looking , and out at the end . Text , if
        there is any , goes in it first ( else it shows what it already says )
    */
    [Header( "Text" )]
    [Tooltip( "Shows Text Display while it's looking ( off = no text )" )]
    public bool showText = false;

    [Tooltip( "The text to fade in and out ( placed yourself ) . Empty = no text" )]
    public TMPro.TMP_Text textDisplay;

    [Tooltip( "Put in Text Display ( empty = keep what it says )" )]
    [TextArea( 2 , 6 )] public string text;

    [Tooltip( "Seconds to fade in / out ( like AnimatedTextHelper's )" )]
    public float textFadeTime = .5f;

    [Tooltip( "Seconds after it starts looking before the text fades in" )]
    public float textDelay = .5f;

    [Header( "Editor" )]
    [Tooltip( "While it's selected ( not playing ) the game camera does what it would in game ( the text looping " +
              "over Time if it ends by itself ) . Put back when it's deselected" )]
    public bool previewWhenSelected = true;

    public UnityEvent onBegin;
    public UnityEvent onEnd;

    public bool looking { get; private set; }

    // how many are looking now ( things that shouldn't carry on while we're paused , the carried flame burning down )
    public static int lookingCount { get; private set; }
    public static bool anyLooking => lookingCount > 0;

    bool      done;
    float     startTime;
    Vector3   fromOffset; // where the camera sits , from the target
    Transform cameraSpot;
    bool      couldMove;

    RigidbodyConstraints constraintsWas;
    Vector3              velocityWas , angularVelocityWas; // ( given back at the end : it carries on as it was )
    Activity             pausedActivity; // ( its timer stopped while we look )

    readonly CinematicCameraManager.CinematicCameraDescriptor descriptor = new() {
        cameraType = CinematicCameraManager.CinematicCameraDescriptor.CameraType.Location
    };

    public void OnTriggerEnter( Collider other )
    {
        if ( startOnEnter && God.IsOurWren( other ) ) Begin();
    }

    public void Begin()
    {
        if ( looking || ( onlyOnce && done ) || target == null || God.wren == null ) return;

        looking = true;
        lookingCount++;
        done = true;
        circled = false;
        pressed = false;
        startTime = Time.time;

        fromOffset = FromOffset( God.camera.transform.position );
        wiggle = Vector2.zero;

        if ( cameraSpot == null ) {
            cameraSpot = new GameObject( name + " ( camera spot )" ).transform;
            cameraSpot.parent = transform;
        }

        Move();

        // the bird stops where it is : held in place , not made kinematic ( that loses it from triggers , the
        // activity area thinks we left )
        couldMove = God.wren.canMove;
        God.wren.canMove = false;

        var rb = God.wren.physics != null ? God.wren.physics.rb : null;
        if ( rb != null ) {
            constraintsWas = rb.constraints;
            velocityWas = rb.velocity;
            angularVelocityWas = rb.angularVelocity;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.constraints = RigidbodyConstraints.FreezeAll;
        }

        // the activity we're doing doesn't count the time we're looking
        pausedActivity = God.state != null ? God.state.currentlyActiveActivity : null;
        if ( pausedActivity != null && pausedActivity.doingActivity ) pausedActivity.PauseTimer();
        else pausedActivity = null;

        descriptor.locationTarget = cameraSpot;
        descriptor.lookAtTarget = target;
        descriptor.lookOffset = lookOffset;
        descriptor.FOV = FOV;
        God.cameraManager.cinematicManager.SetCamera( descriptor , CameraSpeed );

        onBegin.Invoke();
    }

    public void End()
    {
        if ( !looking ) return;
        looking = false;
        lookingCount--;

        if ( prompting ) {
            prompting = false;
            if ( God.text != null ) God.text.HidePrompt();
        }

        if ( God.wren != null ) {
            var rb = God.wren.physics != null ? God.wren.physics.rb : null;
            if ( rb != null ) {
                rb.constraints = constraintsWas;
                rb.velocity = velocityWas;
                rb.angularVelocity = angularVelocityWas;
            }
            God.wren.canMove = couldMove;
        }

        if ( pausedActivity != null ) {
            if ( pausedActivity.doingActivity ) pausedActivity.UnpauseTimer();
            pausedActivity = null;
        }

        // ( only if it's still ours : it keeps looking while it blends back out )
        var cinematic = God.cameraManager != null ? God.cameraManager.cinematicManager : null;
        if ( cinematic != null && cinematic.currentDescriptor == descriptor ) {
            cinematic.ReleasePriority( CameraSpeed );
        }

        onEnd.Invoke();
    }

    // can go again ( onlyOnce )
    public void ResetDone() => done = false;

    float textFade;
    bool  textOurs; // ( it's been faded by this : left out when done )

    // fading the text in while it's looking ( after its delay ) , out after
    void FadeText()
    {
        if ( textDisplay == null ) return;

        bool show = showText && looking && Time.time - startTime >= textDelay;
        if ( !show && !textOurs ) return; // ( never shown : leave it be )

        if ( show && !textOurs ) {
            textOurs = true;
            textFade = 0;
        }

        if ( show ) SetText();

        textFade = Mathf.MoveTowards( textFade , show ? 1 : 0 , textFadeTime > 0 ? Time.unscaledDeltaTime / textFadeTime : 1 );
        SetTextFade( textFade );

        if ( !show && textFade <= 0 ) textOurs = false; // faded out : done with it
    }

    // Text into Text Display , if there is any ( the game and the edit mode preview )
    public void SetText()
    {
        if ( !string.IsNullOrEmpty( text ) && textDisplay.text != text ) textDisplay.text = text;
    }

    public void SetTextFade( float fade )
    {
        bool on = fade > .001f; // fully out : not drawn at all

        textDisplay.gameObject.SetActive( true );
        textDisplay.alpha = fade;
        textDisplay.enabled = on;

        var r = textDisplay.GetComponent<Renderer>();
        if ( r != null ) r.enabled = on;
    }

    // ends by itself after Time ( not when it's waiting for X , or for End )
    public bool EndsByTime => time > 0 && !hold;

    void Update()
    {
        FadeText();

        if ( !looking ) return;

        float t = Time.time - startTime;

        bool timeUp = EndsByTime && t >= time;
        bool canPress = ( hold || xSkips ) && t >= minTimeBeforeContinue;
        pressed = canPress && God.wren.input.o_ex < .5f && God.wren.input.ex > .5f;
        circled = canPress && circleEnds &&
                  God.wren.input.o_circle < .5f && God.wren.input.circle > .5f;

        if ( timeUp || pressed || circled || target == null ) {
            End();
            return;
        }

        // X can end it now : say so
        if ( ( hold || xSkips ) && !prompting && God.text != null ) { // ( shown right away )
            prompting = true;
            God.text.ShowPrompt( circleEnds ? continueText + " || " + circleText : continueText );
        }

        Move();
    }

    // where it sits , from the target : View From , else where the camera is , at Distance
    public Vector3 FromOffset( Vector3 cameraPosition )
    {
        if ( viewFrom == null && fromFront ) return -target.forward * distance;

        Vector3 from = viewFrom != null ? viewFrom.position : cameraPosition;
        Vector3 offset = from - target.position;
        return viewFrom != null ? offset : offset.normalized * distance;
    }

    Vector2 wiggle; // the sticks , smoothed

    // the camera spot , round the target , nudged by the sticks ( side to side , up and down , as seen )
    void Move()
    {
        Vector3 pos = PositionAt( Time.time - startTime , fromOffset );

        if ( God.wren != null ) {
            var input = God.wren.input;
            var stick = new Vector2( input.leftX + input.rightX , input.leftY + input.rightY );
            wiggle = Vector2.Lerp( wiggle , Vector2.ClampMagnitude( stick , 1 ) , wiggleFollow );
        }

        Vector3 toTarget = target.position + lookOffset - pos;
        Vector3 right = Vector3.Cross( Vector3.up , toTarget ).normalized;
        Vector3 up = Vector3.Cross( toTarget , right ).normalized;

        cameraSpot.position = pos + ( right * wiggle.x + up * wiggle.y ) * controllerWiggle;
    }

    // where the camera is , t seconds in ( the game and the edit mode preview )
    public Vector3 PositionAt( float t , Vector3 fromOffset )
    {
        Vector3 offset = fromOffset;

        switch (motion) {
            case Motion.Orbit:
                offset = Quaternion.AngleAxis( t * amount , Vector3.up ) * offset;
                break;

            case Motion.Seesaw:
                offset = Quaternion.AngleAxis( Mathf.Sin( t * speed * 2 * Mathf.PI ) * amount , Vector3.up ) * offset;
                break;

            case Motion.GentleOscillate:
                float w = t * speed * 2 * Mathf.PI;
                offset += new Vector3(
                    Mathf.Sin( w * 1.2f + 12.313f ) ,
                    Mathf.Sin( w * .9f + 312.32f ) ,
                    Mathf.Sin( w + .31f ) ) * amount;
                break;
        }

        return target.position + offset;
    }

    void OnDisable() => End();

    // the text's hidden till it's looking
    void Start()
    {
        if ( textDisplay != null ) SetTextFade( 0 );
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if ( target == null ) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere( target.position + lookOffset , 1 );

        if ( viewFrom != null ) Gizmos.DrawLine( viewFrom.position , target.position + lookOffset );
    }
#endif
}

#if UNITY_EDITOR
/*
    It ( or anything under it ) selected in edit mode : the game camera plays it ( like PlayCutScene's Edit In
    Timeline ) , put back after
*/
[UnityEditor.InitializeOnLoad]
public static class PauseAndLookAtPreview
{
    static PauseAndLookAt previewing;
    static Camera         cam;
    static Vector3        camPosition;
    static Quaternion     camRotation;
    static float          camFOV;
    static Vector3        fromOffset;
    static double         startTime;

    static PauseAndLookAtPreview()
    {
        UnityEditor.EditorApplication.update += Preview;

        // ( put back before anything's saved changed : scripts reloading , play starting )
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += PutCameraBack;
        UnityEditor.EditorApplication.playModeStateChanged += s => {
            if ( s == UnityEditor.PlayModeStateChange.ExitingEditMode ) PutCameraBack();
        };
    }

    // the one selected , or that what's selected is under
    static PauseAndLookAt Selected()
    {
        var t = UnityEditor.Selection.activeTransform;
        return t != null ? t.GetComponentInParent<PauseAndLookAt>( true ) : null;
    }

    static void Preview()
    {
        var look = Application.isPlaying ? null : Selected();

        if ( look != previewing ) PutCameraBack(); // ( another one : start again )

        if ( look == null || !look.previewWhenSelected || look.target == null ) {
            PutCameraBack();
            return;
        }

        previewing = look;

        if ( cam == null ) {
            cam = Camera.main;
            if ( cam == null ) return;

            camPosition = cam.transform.position;
            camRotation = cam.transform.rotation;
            camFOV = cam.fieldOfView;
            fromOffset = look.FromOffset( camPosition ); // ( from where the camera was , as in game )
            startTime = UnityEditor.EditorApplication.timeSinceStartup;
        }

        // the camera keeps going ( no jumping back ) . The text loops if it ends by time , else stays in
        float t = (float)( UnityEditor.EditorApplication.timeSinceStartup - startTime );

        // ( View From moved : follow it )
        if ( look.viewFrom != null ) fromOffset = look.FromOffset( camPosition );

        cam.transform.position = look.PositionAt( t , fromOffset );
        cam.transform.LookAt( look.target.position + look.lookOffset , Vector3.up );
        cam.fieldOfView = look.FOV;

        if ( look.EndsByTime ) PreviewText( look , t % look.time , look.time );
        else PreviewText( look , t , float.MaxValue );

        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    // the text too : in after its delay , out at the end of the loop . How it was is put back after ( not saved changed )
    static TMPro.TMP_Text text;
    static string         textWas;
    static float          alphaWas;
    static bool           enabledWas , activeWas , rendererWas;

    static void PreviewText( PauseAndLookAt look , float t , float loop )
    {
        var display = look.showText ? look.textDisplay : null;
        if ( display != text ) PutTextBack();
        if ( display == null ) return;

        if ( text == null ) {
            text = look.textDisplay;
            textWas = text.text;
            alphaWas = text.alpha;
            enabledWas = text.enabled;
            activeWas = text.gameObject.activeSelf;
            var r = text.GetComponent<Renderer>();
            rendererWas = r == null || r.enabled;
        }

        if ( string.IsNullOrEmpty( look.text ) ) text.text = textWas; // ( Text emptied : back to what it said )
        look.SetText();

        float fadeTime = Mathf.Max( look.textFadeTime , .0001f );
        float fade = Mathf.Min( Mathf.Clamp01( ( t - look.textDelay ) / fadeTime ) , Mathf.Clamp01( ( loop - t ) / fadeTime ) );
        look.SetTextFade( fade );
    }

    static void PutTextBack()
    {
        if ( text != null ) {
            text.text = textWas;
            text.alpha = alphaWas;
            text.enabled = enabledWas;
            var r = text.GetComponent<Renderer>();
            if ( r != null ) r.enabled = rendererWas;
            text.gameObject.SetActive( activeWas );
        }

        text = null;
    }

    static void PutCameraBack()
    {
        previewing = null;
        PutTextBack();

        if ( cam == null ) return;

        cam.transform.SetPositionAndRotation( camPosition , camRotation );
        cam.fieldOfView = camFOV;
        cam = null;

        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }
}
#endif
