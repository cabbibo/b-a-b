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

#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditModeSteal;
        ReleaseStolenCamera();
#endif
    }

    private bool transitioning;
    public  bool playing = false;


    [Tooltip("In edit mode, the game camera looks through cameraTarget while this cut scene is selected or open in the Timeline window. The camera goes back where it was when you click away.")]
    public bool stealCameraInEditMode;

#if UNITY_EDITOR
    /*
     * Runs every editor tick (not just on repaint), so the game view follows cameraTarget
     * while you scrub or preview the Timeline. Only steals while this cut scene is the one
     * you are looking at, so several cut scenes with the box ticked do not fight, and the
     * camera is put back afterwards so the scene is not saved with it parked on a cut scene.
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

        bool lookingAtUs = UnityEditor.Selection.activeGameObject == gameObject
                           || ( director != null && UnityEditor.Timeline.TimelineEditor.inspectedDirector == director );

        if ( stealCameraInEditMode == false || cameraTarget == null || lookingAtUs == false ) {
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

            if ( God.input.x ) {
                AudioListener.volume = .1f;
                fSpeed *= 10;
            } else {
                AudioListener.volume = 1;
            }

            fSpeed *= speedMultiplier;

            director.playableGraph.GetRootPlayable( 0 ).SetSpeed( fSpeed );

            if ( God.wren != null && wrenTarget != null ) {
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

                if ( wrenCrashPosition != null ) {
                    God.wren.transform.position = wrenCrashPosition.position;
                    God.wren.transform.rotation = wrenCrashPosition.rotation;
                }

            }

        }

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

        AudioListener.volume = 1;
        Stop();
    }


    private void Director_Played( PlayableDirector d )
    {
//        print( "played" );
        if ( Application.isPlaying == false ) {
            return;
        }

        AudioListener.volume = 1;
        playing = true;

    }

    private void StartPlay()
    {

//        print( "start play cut scene" );
        transitioning = false;
        director.Play();
        director.playableGraph.GetRootPlayable( 0 ).SetSpeed( 1 );
        playing = true;

        God.wren.canMove = false;
        AudioListener.volume = 1;

    }

    public void Stop()
    {
//        print( "Cut scene stopped pplaying" );
        AudioListener.volume = 1;
        God.cameraManager.cutSceneManager.OnCutSceneFinishedPlaying();


    }


    public void OnFinish()
    {

        print( "finished " );
        God.instance.inCutScene = false;

        CutSceneFinished.Invoke();

        if ( God.wren != null ) {
            God.wren.canMove = true;
        }

        AudioListener.volume = 1;

    }


    public void Play()
    {

//        print( "playing cutscene" );
        AudioListener.volume = 1;

        if ( played && playOnce ) {
            print( "already played" );
        } else {

            lerpTo = God.cameraManager.lerpManager;

            God.instance.inCutScene = true;
            CutSceneStarted.Invoke();


            //evaluate to get original position
            director.time = 0;
            director.Evaluate();

            transitioning = true;

            // Our bird shouldn't be flying during 
            // cut scenes!
            if ( God.wren ) {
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
#endif

        if ( end ) SetEndValues();
        else SetStartValues();

#if UNITY_EDITOR
        if ( !Application.isPlaying ) {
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

    public void OnEnd()
    {

        print( "end called" );

    }
}