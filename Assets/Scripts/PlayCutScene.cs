using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using WrenUtils;

[ExecuteAlways]
public class PlayCutScene : MonoBehaviour
{
    public float      speedMultiplier = 1;
    public UnityEvent CutSceneFinished;
    public UnityEvent CutSceneStarted;

    public Camera main;

    public Transform cameraTarget;
    public Transform wrenTarget;
    public float     lerpSpeed  = 1;
    public float     slerpSpeed = 1;


    public TimelineAsset timeline;
    public bool          playOnce;
    public float         transitionInSpeed;
    public float         transitionOutSpeed;
    [Tooltip( "After the transition out : how fast the camera locks back onto the bird ( a blend per step , 1 = straight away , " +
              ".01 = the game's default , slow )" )]
    [Range( .01f , 1 )] public float relockSpeed = .1f;

    private LerpTo           lerpTo;
    private GlitchHit        glitch;
    public  PlayableDirector director;

    private float     tmpLerpSpeed;
    private float     tmpSlerpSpeed;
    private Transform tmpLerpTarget;


    /*
        0= crashed
        1= slowFlight
        2= normalFlight
    */
    public int birdType;


    public float FOV = 60;

    public Transform wrenCrashPosition;

    [Tooltip( "The bird's held right where it is ( in the air too ) through the cut scene , then let go from there with the " +
              "speed it had . Instead of crashing it to the ground ( Wren Crash Position / Wren Target aren't used )" )]
    public bool pauseBirdInPlace = false;

    // held in place like PauseAndLookAt : not kinematic ( that loses it from triggers ) , frozen , given its speed back after
    bool                 birdHeld;
    RigidbodyConstraints constraintsWas;
    Vector3              velocityWas , angularVelocityWas;

    void HoldBird()
    {
        var rb = God.wren.physics != null ? God.wren.physics.rb : null;
        if ( rb == null ) return;

        birdHeld = true;
        constraintsWas = rb.constraints;
        velocityWas = rb.velocity;
        angularVelocityWas = rb.angularVelocity;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.constraints = RigidbodyConstraints.FreezeAll;
    }

    void ReleaseBird()
    {
        if ( !birdHeld ) return;
        birdHeld = false;

        var rb = God.wren != null && God.wren.physics != null ? God.wren.physics.rb : null;
        if ( rb == null ) return;

        rb.constraints = constraintsWas;
        rb.velocity = velocityWas;
        rb.angularVelocity = angularVelocityWas;
    }


    private bool played;


    // Start is called before the first frame update
    private void OnEnable()
    {

        playing = false;

        if ( director == null ) {
            // if( Camera.main == null ){ Camera.main = Camera.Camera.main; }
            director = GetComponent<PlayableDirector>();

        }

        director.played += Director_Played;
        director.stopped += Director_Stopped;

        if ( timeline != null ) {
            director.playableAsset = timeline;
        }

#if UNITY_EDITOR
        if ( Application.isPlaying == false ) {
            UnityEditor.EditorApplication.update -= EditModeSteal;
            UnityEditor.EditorApplication.update += EditModeSteal;
        }
#endif

    }

    private void OnDisable()
    {
        director.played -= Director_Played;
        director.stopped -= Director_Stopped;

        ReleaseBird(); // ( turned off mid cut scene : don't leave it frozen )

        // turned off ( unloaded , a portal ) before it finished : not in it any more ( else In Cut Scene stays on for good :
        // activity areas never count the bird , the island audio thinks it's a cut scene )
        if ( startedCutScene && Application.isPlaying && God.instance != null ) God.instance.inCutScene = false;
        startedCutScene = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditModeSteal;
        ReleaseStolenCamera();
#endif
    }

    private bool transitioning;
    public  bool playing = false;
    bool startedCutScene; // ( this one turned In Cut Scene on , and hasn't finished )


#if UNITY_EDITOR
    /*
     * The cut scene being edited : the last one you pressed Edit In Timeline on ( till Stop Editing, or play ). Only it
     * steals the game camera, and only its CutScenePathFollow moves things, so several cut scenes don't fight.
     * Editing bumps each time Edit In Timeline's pressed ( so anything that worked out what it animates looks again )
     */
    public static PlayCutScene Editing { get; private set; }
    public static int          EditingVersion { get; private set; }

    [EasyButtons.Button( "Stop Editing" )]
    public void StopEditing()
    {
        if ( Editing == this ) Editing = null;
        EditingVersion++;
        StopAnimationWindowPreview();
    }

    /*
        The Timeline window ( open , even as a hidden tab ) previews whatever director's selected : its preview remembers
        everything it animates as it was , and puts it all back when it stops ( selecting anything else ) . So it's
        stopped first ( putting things back now ) , and what's set after stays . Timeline's own way to do it
        ( BindingUtility : TimelineWindow.instance.state.previewMode = false ) is internal , so reflection ; else the
        window's cleared
    */
    static void StopTimelinePreview()
    {
        const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                                                   System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        try {
            var windowType = typeof( UnityEditor.Timeline.TimelineEditor ).Assembly.GetType( "UnityEditor.Timeline.TimelineWindow" );
            var window = windowType?.GetProperty( "instance" , any )?.GetValue( null );
            var state = window?.GetType().GetProperty( "state" , any )?.GetValue( window );
            var preview = state?.GetType().GetProperty( "previewMode" , any );

            if ( preview != null ) {
                if ( (bool)preview.GetValue( state ) ) Debug.Log( "[PlayCutScene] Timeline preview was on : turned it off" );
                preview.SetValue( state , false );
                return;
            }

            if ( window == null ) return; // ( no Timeline window : no preview )
        } catch (System.Exception e) {
            Debug.LogWarning( "[PlayCutScene] Couldn't stop the Timeline preview the usual way : " + e.Message );
        }

        foreach (var w in Resources.FindObjectsOfTypeAll<UnityEditor.Timeline.TimelineEditorWindow>()) w.ClearTimeline();
    }

    // Edit In Timeline opens the clip in the Animation window : left open it follows the selection, previewing
    // whatever clip the selected thing's Animator has ( over everything under it ) till its preview's turned off
    static void StopAnimationWindowPreview()
    {
        foreach (var w in Resources.FindObjectsOfTypeAll<UnityEditor.AnimationWindow>()) {
            if ( w.previewing ) w.previewing = false;
        }
    }

    /*
     * Runs every editor tick (not just on repaint), so the game view follows cameraTarget
     * while you scrub or preview the Timeline. Only steals while this is the cut scene being
     * edited, and the camera is put back afterwards so the scene is not saved with it parked
     * on a cut scene.
     */
    private Camera     stolenCamera;
    private Vector3    stolenFromPosition;
    private Quaternion stolenFromRotation;
    private float      stolenFromFOV;

    private void EditModeSteal()
    {
        if ( this == null || Application.isPlaying ) {
            UnityEditor.EditorApplication.update -= EditModeSteal;
            return;
        }

        if ( Editing != this || cameraTarget == null ) {
            ReleaseStolenCamera();
            return;
        }

        Camera cam = main != null ? main : Camera.main;

        if ( cam == null ) {
            return;
        }

        if ( stolenCamera != cam ) {
            ReleaseStolenCamera();
            stolenCamera       = cam;
            stolenFromPosition = cam.transform.position;
            stolenFromRotation = cam.transform.rotation;
            stolenFromFOV      = cam.fieldOfView;
        }

        if ( cam.transform.position != cameraTarget.position || cam.transform.rotation != cameraTarget.rotation ||
             cam.fieldOfView != FOV ) {
            cam.transform.SetPositionAndRotation( cameraTarget.position , cameraTarget.rotation );
            cam.fieldOfView = FOV;
            UnityEditor.SceneView.RepaintAll();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }

    private void ReleaseStolenCamera()
    {
        if ( stolenCamera == null ) {
            return;
        }

        stolenCamera.transform.SetPositionAndRotation( stolenFromPosition , stolenFromRotation );
        stolenCamera.fieldOfView = stolenFromFOV;
        stolenCamera             = null;
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }
#endif

    // Update is called once per frame
    private void Update()
    {

        // ExecuteAlways : in edit mode there is no God, no wren and no input, only the
        // Timeline preview, which EditModeSteal handles
        if ( Application.isPlaying == false ) {
            return;
        }


        if ( playNextFrame ) {
            playNextFrame = false;
            God.cameraManager.cutSceneManager.SetCutScene( this );
        }

        if ( playing ) {

//            print( "playing cutscene" );
            float fSpeed = 1;

            // X fast forwards , O rewinds ( stepped back by hand : a timeline won't play backwards )
            bool rewind = God.input.circle && !God.input.x && director.time > 0;

            if ( God.input.x || rewind ) {
                GameAudio.SetListenerScale( rewind && reverseAudio ? rewindVolume : .1f );
                fSpeed *= 10;
            } else {
                GameAudio.SetListenerScale( 1 );
            }

            fSpeed *= speedMultiplier;

            if ( rewind ) {
                director.playableGraph.GetRootPlayable( 0 ).SetSpeed( 0 );
                director.time = System.Math.Max( 0 , director.time - Time.deltaTime * fSpeed );
                director.Evaluate();
            } else {
                director.playableGraph.GetRootPlayable( 0 ).SetSpeed( fSpeed );
            }
            RewindAudio( rewind , fSpeed );

            if ( God.wren != null && wrenTarget != null && !pauseBirdInPlace ) {
                God.wren.canMove = false;

                if ( wrenTarget != null ) {
                    God.wren.transform.position = wrenTarget.transform.position;
                    God.wren.transform.rotation = wrenTarget.transform.rotation;
                }
            }

        }


        // Move the wren to the correct position?
        if ( transitioning ) {

//            print( "transitioning" );

            if ( God.wren != null ) {
                God.wren.canMove = false;

                if ( wrenCrashPosition != null && !pauseBirdInPlace ) {
                    God.wren.transform.position = wrenCrashPosition.position;
                    God.wren.transform.rotation = wrenCrashPosition.rotation;
                }

            }

        }

    }


    // ---- rewinding plays the cut scene's audio backwards . A timeline won't : stepped back by hand its audio
    // tracks just scrub little bits forwards ( the broken sound ) . So while rewinding they're kept quiet on
    // seeking , and each audio clip under the playhead plays on its own AudioSource at negative pitch instead
    // ( from the same spot , backwards . Unity's lowest pitch is -3 , so it's slower than the 10x picture )
    [Tooltip( "Rewinding plays the cut scene's audio backwards ( off : the old scrubbing )" )]
    public bool reverseAudio = true;
    [Tooltip( "How loud everything is while rewinding ( fast forward stays at .1 )" )]
    [Range( 0 , 1 )] public float rewindVolume = .6f;

    readonly Dictionary<TimelineClip , AudioSource> reverseSources = new Dictionary<TimelineClip , AudioSource>();
    readonly List<AudioSource> spareReverseSources = new List<AudioSource>();
    bool wasRewinding;

    void RewindAudio( bool rewind , float speed )
    {
        if ( !reverseAudio ) return;

        if ( rewind != wasRewinding ) {
            wasRewinding = rewind;
            SetTimelineAudioOnSeek( !rewind );
            if ( !rewind ) director.Evaluate(); // ( the audio tracks back to where the playhead is now )
        }

        // the audio clips under the playhead now
        var under = new List<TimelineClip>();
        var timelineAsset = director.playableAsset as TimelineAsset;
        if ( rewind && timelineAsset != null ) {
            foreach ( var track in timelineAsset.GetOutputTracks() ) {
                if ( !( track is AudioTrack ) || track.muted ) continue;
                foreach ( var clip in track.GetClips() ) {
                    if ( director.time >= clip.start && director.time < clip.end && clip.asset is AudioPlayableAsset a && a.clip != null ) {
                        under.Add( clip );
                    }
                }
            }
        }

        // done with : stopped and kept for the next one
        var done = new List<TimelineClip>();
        foreach ( var kv in reverseSources ) if ( !under.Contains( kv.Key ) ) done.Add( kv.Key );
        foreach ( var clip in done ) {
            reverseSources[clip].Stop();
            spareReverseSources.Add( reverseSources[clip] );
            reverseSources.Remove( clip );
        }

        foreach ( var clip in under ) {
            var audio = ( (AudioPlayableAsset)clip.asset ).clip;
            if ( !reverseSources.TryGetValue( clip , out var source ) ) {
                source = ReverseSource();
                reverseSources[clip] = source;
                source.clip = audio;
                // ( a looping clip : where in the loop the playhead is )
                double local = clip.ToLocalTime( director.time ) % audio.length;
                source.time = Mathf.Clamp( (float)local , 0 , audio.length - .01f );
                source.Play();
            }
            source.pitch = -Mathf.Min( speed , 3 );
        }
    }

    AudioSource ReverseSource()
    {
        if ( spareReverseSources.Count > 0 ) {
            var spare = spareReverseSources[spareReverseSources.Count - 1];
            spareReverseSources.RemoveAt( spareReverseSources.Count - 1 );
            return spare;
        }
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = GameAudio.Gain( GameAudio.Channel.Effects );
        return source;
    }

    // the timeline's audio tracks playing a bit each time it's stepped ( seeked ) by hand , or not
    void SetTimelineAudioOnSeek( bool on )
    {
        if ( !director.playableGraph.IsValid() ) return;
        var graph = director.playableGraph;
        int count = graph.GetOutputCountByType<UnityEngine.Audio.AudioPlayableOutput>();
        for ( int i = 0; i < count; i++ ) {
            var output = (UnityEngine.Audio.AudioPlayableOutput)graph.GetOutputByType<UnityEngine.Audio.AudioPlayableOutput>( i );
            output.SetEvaluateOnSeek( on );
        }
    }

    void StopRewindAudio()
    {
        foreach ( var kv in reverseSources ) {
            kv.Value.Stop();
            spareReverseSources.Add( kv.Value );
        }
        reverseSources.Clear();
        if ( wasRewinding ) SetTimelineAudioOnSeek( true );
        wasRewinding = false;
    }


    public void OnTransitionInComplete()
    {
        // Lets go we made it in!
        StartPlay();

    }

    public void OnTransitionOutComplete()
    {
        OnFinish();
    }

    private void Director_Stopped( PlayableDirector d )
    {
//        print( "stopped" );
        playing = false;

        // previewing in the Timeline window fires this too, and there is no game to hand back to
        if ( Application.isPlaying == false ) {
            return;
        }

        GameAudio.SetListenerScale( 1 );
        StopRewindAudio();
        if ( God.text != null ) God.text.HidePrompt();
        Stop();
    }


    private void Director_Played( PlayableDirector d )
    {
//        print( "played" );
        if ( Application.isPlaying == false ) {
            return;
        }

        GameAudio.SetListenerScale( 1 );
        playing = true;
        if ( God.text != null ) God.text.ShowPrompt( "X : Fast Forward || O : Rewind" );

    }

    private void StartPlay()
    {

//        print( "start play cut scene" );
        transitioning = false;
        director.Play();
        director.playableGraph.GetRootPlayable( 0 ).SetSpeed( 1 );
        playing = true;

        God.wren.canMove = false;
        GameAudio.SetListenerScale( 1 );

    }

    public void Stop()
    {
//        print( "Cut scene stopped pplaying" );
        GameAudio.SetListenerScale( 1 );
        God.cameraManager.cutSceneManager.OnCutSceneFinishedPlaying();


    }


    public void OnFinish()
    {

        print( "finished " );
        StopRewindAudio();
        God.instance.inCutScene = false;
        startedCutScene = false;

        CutSceneFinished.Invoke();

        ReleaseBird();

        if ( God.wren != null ) {
            God.wren.canMove = true;
        }

        GameAudio.SetListenerScale( 1 );

    }


    public void Play()
    {

//        print( "playing cutscene" );
        GameAudio.SetListenerScale( 1 );

        if ( played && playOnce ) {
            print( "already played" );
        } else {

            lerpTo = God.cameraManager.lerpManager;

            God.instance.inCutScene = true;
            startedCutScene = true;
            CutSceneStarted.Invoke();

            CutScenePathFollow.ClearCurrent();

            //evaluate to get original position
            director.time = 0;
            director.Evaluate();

            transitioning = true;

            // Our bird shouldn't be flying during 
            // cut scenes!
            if ( God.wren && pauseBirdInPlace ) {
                HoldBird();
            } else if ( God.wren ) {
                if ( wrenCrashPosition != null ) {
                    God.wren.Crash( wrenCrashPosition.position );
                } else {
                    God.wren.Crash( God.wren.transform.position );
                }
            }

            DoPlayNextFrame();


        }
    }

    // This is to make sure we have a frame to catch up between cut scenes
    public bool playNextFrame = false;

    public void DoPlayNextFrame()
    {
        playNextFrame = true;

    }


    // Evalutates the animator at the end of the animation
    // to set all the proper values!
    public void SetEndValues()
    {

//        print( "setting end values" );
        director.time = director.playableAsset.duration;
        director.Evaluate();


    }

    public void SetStartValues()
    {

//        print( "setting start values" );
        director.time = 0;
        director.Evaluate();

    }

    // Inspector buttons : everything the timeline animates set to how it is at its start / end ( edit mode too : kept,
    // undoable, and the scene's marked changed so it saves )
    [EasyButtons.Button( "Set To Start State" )]
    public void SetToStartState() => SetToState( false );

    [EasyButtons.Button( "Set To End State" )]
    public void SetToEndState() => SetToState( true );

    void SetToState( bool end )
    {
        if ( director == null ) director = GetComponent<PlayableDirector>();
        if ( director == null ) {
            Debug.LogWarning( "[PlayCutScene] No PlayableDirector" , this );
            return;
        }

        if ( timeline != null ) director.playableAsset = timeline;
        if ( director.playableAsset == null ) {
            Debug.LogWarning( "[PlayCutScene] No timeline" , this );
            return;
        }

#if UNITY_EDITOR
        // what it animates ( its tracks' bindings, and everything under them ) : undoable, and saved
        var bound = new List<UnityEngine.Object>();
        foreach (var output in director.playableAsset.outputs) {
            var b = output.sourceObject != null ? director.GetGenericBinding( output.sourceObject ) : null;
            var go = b is GameObject g ? g : b is Component c ? c.gameObject : null;
            if ( go != null ) bound.Add( go );
        }

        foreach (var o in bound) UnityEditor.Undo.RegisterFullObjectHierarchyUndo( o , end ? "Set To End State" : "Set To Start State" );

        // the Timeline window's preview : anything set while it's on gets put back when it stops ( clicking off the
        // timeline ) , so off first
        if ( !Application.isPlaying ) {
            StopTimelinePreview();
            StopAnimationWindowPreview();
            if ( UnityEditor.AnimationMode.InAnimationMode() ) UnityEditor.AnimationMode.StopAnimationMode();
        }
#endif

        if ( end ) SetEndValues();
        else SetStartValues();

#if UNITY_EDITOR
        if ( !Application.isPlaying ) {
            // the director's graph puts the old values back when it goes ( its Animators remember them , activation
            // tracks too ) , which deselecting this does : so it goes now , then the values written onto the objects
            // themselves , with nothing left to undo them
            director.Stop();
            WriteAnimatedValues( end ? director.playableAsset.duration : 0 );

            foreach (var o in bound) {
                foreach (var comp in ( (GameObject)o ).GetComponentsInChildren<Component>( true )) {
                    if ( comp != null ) UnityEditor.EditorUtility.SetDirty( comp );
                }
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty( gameObject.scene );
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
#endif
    }

#if UNITY_EDITOR
    // every animation track's curves at this time , put on what they animate ( serialized : undoable , saved ) .
    // Like Tools / Timeline / Bake Values At Playhead , but the curves are left alone
    void WriteAnimatedValues( double time )
    {
        var asset = director.playableAsset as TimelineAsset;
        if ( asset == null ) return;

        var eulers = new Dictionary<Transform, Vector3>();

        foreach (var track in asset.GetOutputTracks()) {
            if ( track.muted ) continue;

            // on while a clip's over the time
            if ( track is ActivationTrack ) {
                var go = director.GetGenericBinding( track ) as GameObject;
                if ( go == null ) continue;

                bool on = false;
                foreach (var tc in track.GetClips()) on |= tc.start <= time && time <= tc.end;

                var so = new UnityEditor.SerializedObject( go );
                so.FindProperty( "m_IsActive" ).boolValue = on;
                so.ApplyModifiedProperties();
                continue;
            }

            if ( !( track is AnimationTrack anim ) ) continue;

            var b = director.GetGenericBinding( track );
            var root = b is Component c ? c.gameObject : b as GameObject;
            if ( root == null ) continue;

            var sources = new List<(AnimationClip clip , float t)>();
            if ( anim.infiniteClip != null ) sources.Add( (anim.infiniteClip , (float)time) );

            // the clip under the time , else the last one before it ( else the first )
            TimelineClip at = null;
            foreach (var tc in anim.GetClips()) {
                if ( tc.animationClip == null ) continue;
                if ( tc.start <= time || at == null ) at = tc;
            }

            if ( at != null ) {
                double local = System.Math.Min( System.Math.Max( time , at.start ) , at.end );
                sources.Add( (at.animationClip , (float)( ( local - at.start ) * at.timeScale + at.clipIn )) );
            }

            foreach (var (clip , t) in sources) {
                foreach (var binding in UnityEditor.AnimationUtility.GetCurveBindings( clip )) {
                    var target = UnityEditor.AnimationUtility.GetAnimatedObject( root , binding );
                    var curve = UnityEditor.AnimationUtility.GetEditorCurve( clip , binding );
                    if ( target == null || curve == null || curve.length == 0 ) continue;

                    float v = curve.Evaluate( t );

                    // recorded rotations ( localEulerAnglesRaw.x ... ) go on together at the end
                    if ( target is Transform tr && binding.propertyName.StartsWith( "localEulerAngles" ) ) {
                        if ( !eulers.TryGetValue( tr , out var e ) ) e = tr.localEulerAngles;
                        char axis = binding.propertyName[binding.propertyName.Length - 1];
                        if ( axis == 'x' ) e.x = v; else if ( axis == 'y' ) e.y = v; else e.z = v;
                        eulers[tr] = e;
                        continue;
                    }

                    var so = new UnityEditor.SerializedObject( target );
                    var p = so.FindProperty( binding.propertyName );
                    if ( p == null ) continue;

                    switch (p.propertyType) {
                        case UnityEditor.SerializedPropertyType.Boolean: p.boolValue = v > .5f; break;
                        case UnityEditor.SerializedPropertyType.Integer:
                        case UnityEditor.SerializedPropertyType.Enum:    p.intValue = Mathf.RoundToInt( v ); break;
                        case UnityEditor.SerializedPropertyType.Float:   p.floatValue = v; break;
                        default:                                          continue;
                    }

                    so.ApplyModifiedProperties();
                }
            }
        }

        foreach (var e in eulers) {
            UnityEditor.Undo.RecordObject( e.Key , "Set Cut Scene State" );
            e.Key.localEulerAngles = e.Value;
        }
    }

    // Inspector button : makes this the cut scene being edited ( its camera, its path follower ), the Timeline window on
    // it ( locked, so clicking around doesn't lose it ),
    // and its main animation ( the longest clip on an animation track, else a recorded track ) in the
    // Animation window, linked to the timeline like the Timeline's own "Edit in Animation Window"
    [EasyButtons.Button( "Edit In Timeline" )]
    public void EditInTimeline()
    {
        if ( director == null ) director = GetComponent<PlayableDirector>();
        if ( director == null ) {
            Debug.LogWarning( "[PlayCutScene] No PlayableDirector" , this );
            return;
        }

        if ( timeline != null ) director.playableAsset = timeline;
        var asset = director.playableAsset as TimelineAsset;
        if ( asset == null ) {
            Debug.LogWarning( "[PlayCutScene] No timeline" , this );
            return;
        }

        // this is the cut scene being edited now ( its camera, its path follower )
        Editing = this;
        EditingVersion++;

        var window = UnityEditor.Timeline.TimelineEditor.GetOrCreateWindow();
        window.SetTimeline( director );
        window.locked = true;
        window.Show();
        window.Focus();

        // the main animation
        TimelineClip mainClip  = null;
        TrackAsset   mainTrack = null;
        foreach (var track in asset.GetOutputTracks()) {
            if ( !( track is AnimationTrack anim ) ) continue;
            foreach (var c in anim.GetClips()) {
                if ( c.animationClip != null && ( mainClip == null || c.duration > mainClip.duration ) ) mainClip = c;
            }
            if ( mainTrack == null && anim.infiniteClip != null ) mainTrack = anim;
        }

        if ( mainClip == null && mainTrack == null ) return;

        // a frame later, once the Timeline window is on our director ( the animation window follows its time )
        UnityEditor.EditorApplication.delayCall += () => {
            var timelineEditor = typeof( UnityEditor.Timeline.TimelineEditor ).Assembly;
            if ( mainClip != null ) {
                var action = Activator.CreateInstance( timelineEditor.GetType( "UnityEditor.Timeline.EditClipInAnimationWindow" ) , true );
                action.GetType().GetMethod( "Execute" ).Invoke( action , new object[] { new[] { mainClip } } );
            } else {
                timelineEditor.GetType( "UnityEditor.Timeline.EditTrackInAnimationWindow" )
                              .GetMethod( "Do" ).Invoke( null , new object[] { mainTrack } );
            }
        };
    }
#endif

    public void OnEnd()
    {

        print( "end called" );

    }
}