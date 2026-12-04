using System.Linq;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;

/*

    Slide inspector : the usual fields, plus Edit Timeline when the slide has one.

    Edit Timeline puts the slide's timeline on the scene's top level PlayableDirector ( the
    WrenUtils.Scene's playableDirector : the one that plays it in game, God.playableDirector ),
    and opens the Timeline window on it, locked, so the tracks can be bound to things in the
    scene ( the bindings live on that director ) and you can click around without losing it.

*/
[CustomEditor( typeof( Slide ) )]
[CanEditMultipleObjects]
public class SlideEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var slide = (Slide)target;

        if ( slide.timeline == null || targets.Length > 1 ) {
            return;
        }

        EditorGUILayout.Space();

        var director = SceneDirector( slide );

        if ( director == null ) {
            EditorGUILayout.HelpBox( "No PlayableDirector on this scene's top level Scene object to edit the timeline with " +
                                     "( set the Scene's Playable Director ). Prefabs need to be in a scene for this.", MessageType.Info );
            return;
        }

        bool showing = director.playableAsset == slide.timeline;

        EditorGUILayout.LabelField( "Timeline director" , director.name + ( showing ? "  ( showing this slide )" : "" ) );

        StealCamera = EditorGUILayout.Toggle( new GUIContent( "Steal Camera While Editing" ,
            "While the Timeline window is on this slide's timeline, the game camera looks through the slide " +
            "( its camera target, with the slide's FOV ) like it will in game. Put back after." ) , StealCamera );

        if ( GUILayout.Button( "Edit Timeline" , GUILayout.Height( 26 ) ) ) {
            EditTimeline( slide , director );
        }
    }


    /*
        Steal camera : the edit mode version of PlayCutScene's "steal camera in edit mode", for a slide.
        Every editor tick ( so scrubbing the Timeline moves it ), while the Timeline window is on the
        slide's timeline : the game camera at the slide's camera pose, with the slide's FOV.
    */

    const string StealKey = "BeABird.SlideEditor.StealCamera";

    static bool StealCamera
    {
        get => EditorPrefs.GetBool( StealKey , true );
        set => EditorPrefs.SetBool( StealKey , value );
    }

    static Slide            stealSlide;
    static PlayableDirector stealDirector;
    static Camera           stolenCamera;
    static Vector3          stolenFromPosition;
    static Quaternion       stolenFromRotation;
    static float            stolenFromFOV;

    static void StartStealing( Slide slide , PlayableDirector director )
    {
        stealSlide = slide;
        stealDirector = director;

        EditorApplication.update -= StealTick;
        EditorApplication.update += StealTick;
    }

    static void StealTick()
    {
        bool stillEditing = !Application.isPlaying && StealCamera && stealSlide != null && stealDirector != null &&
                            stealDirector.playableAsset == stealSlide.timeline &&
                            TimelineEditor.inspectedDirector == stealDirector;

        if ( !stillEditing ) {
            ReleaseCamera();

            // only stop listening once the slide's timeline is really done with ( not just the toggle off )
            if ( Application.isPlaying || stealSlide == null || stealDirector == null || stealDirector.playableAsset != stealSlide.timeline ) {
                EditorApplication.update -= StealTick;
                stealSlide = null;
                stealDirector = null;
            }

            return;
        }

        var cam = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();

        if ( cam == null ) {
            return;
        }

        if ( stolenCamera != cam ) {
            ReleaseCamera();
            stolenCamera = cam;
            stolenFromPosition = cam.transform.position;
            stolenFromRotation = cam.transform.rotation;
            stolenFromFOV = cam.fieldOfView;
        }

        // where the slide puts the camera : its camera target ( the CameraAnimator the timeline moves ),
        // or the scene's CameraAnimator if it hasn't got one, at the slide's FOV
        Transform pose = CameraPose( stealSlide , stealDirector );

        if ( cam.transform.position != pose.position || cam.transform.rotation != pose.rotation || cam.fieldOfView != stealSlide.FOV ) {
            cam.transform.SetPositionAndRotation( pose.position , pose.rotation );
            cam.fieldOfView = stealSlide.FOV;
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }

    static Transform CameraPose( Slide slide , PlayableDirector director )
    {
        // the same one the game follows ( cameraTarget, else the scene's CameraAnimator )
        return slide.CameraTarget;
    }

    static void ReleaseCamera()
    {
        if ( stolenCamera == null ) {
            return;
        }

        stolenCamera.transform.SetPositionAndRotation( stolenFromPosition , stolenFromRotation );
        stolenCamera.fieldOfView = stolenFromFOV;
        stolenCamera = null;
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }


    // the director the game plays this slide's timeline on : the scene's WrenUtils.Scene.playableDirector,
    // else a PlayableDirector on one of the scene's top level objects
    static PlayableDirector SceneDirector( Slide slide )
    {
        var scene = slide.gameObject.scene;

        if ( !scene.IsValid() || !scene.isLoaded ) {
            return null;
        }

        var roots = scene.GetRootGameObjects();

        foreach (var root in roots) {
            var s = root.GetComponent<WrenUtils.Scene>();

            if ( s != null && s.playableDirector != null ) {
                return s.playableDirector;
            }
        }

        return roots.Select( r => r.GetComponent<PlayableDirector>() ).FirstOrDefault( d => d != null );
    }

    static void EditTimeline( Slide slide , PlayableDirector director )
    {
        if ( director.playableAsset != slide.timeline ) {
            Undo.RecordObject( director , "Edit Slide Timeline" );
            director.playableAsset = slide.timeline;
            EditorUtility.SetDirty( director );
        }

        // the scene's convention : animation tracks are bound to the Animator on the director's own object
        // ( the scene root ), which animates the CameraAnimator under it. A timeline new to this director
        // has no bindings yet, so its tracks would drive nothing
        var animator = director.GetComponent<Animator>();

        if ( animator != null ) {
            foreach (var track in slide.timeline.GetOutputTracks()) {
                if ( track is UnityEngine.Timeline.AnimationTrack && director.GetGenericBinding( track ) == null ) {
                    Undo.RecordObject( director , "Bind Slide Timeline" );
                    director.SetGenericBinding( track , animator );
                    EditorUtility.SetDirty( director );
                    Debug.Log( $"[Slide] Bound '{track.name}' to {animator.name}'s Animator" , director );
                }
            }
        }

        // show its first frame
        director.time = 0;
        director.Evaluate();

        // the Timeline window, on this director, locked so selecting things to bind doesn't switch it
        var window = TimelineEditor.GetOrCreateWindow();
        window.SetTimeline( director );
        window.locked = true;
        window.Show();
        window.Focus();

        EditorGUIUtility.PingObject( director.gameObject );

        StartStealing( slide , director );
    }
}
