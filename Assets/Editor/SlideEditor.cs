using System.Linq;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;

/*

    Slide inspector : the usual fields, plus Edit Timeline when the slide has one.

    Preview In Game View : while one slide's selected ( or its Text Target , to move the text round ) ( edit mode ), the Game view shows it like it will be in game :
    the camera where it ends up, at its FOV, its text and button prompt on screen. Animated : Preview Time scrubs its
    timeline ( the camera on its camera target ), the end is where it settles. Everything put back when it's not selected
    ( and while the scene saves )

    Edit Timeline puts the slide's timeline on the scene's top level PlayableDirector ( the
    WrenUtils.Scene's playableDirector : the one that plays it in game, God.playableDirector ),
    and opens the Timeline window on it, locked, so the tracks can be bound to things in the
    scene ( the bindings live on that director ) and you can click around without losing it.

*/
[CustomEditor( typeof( Slide ) )]
[CanEditMultipleObjects]
[InitializeOnLoad]
public class SlideEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var slide = (Slide)target;

        EditorGUILayout.Space();

        if ( targets.Length == 1 && ( slide.OwnText == null || SlideTexts.Made( slide ) ) &&
             GUILayout.Button( new GUIContent( slide.OwnText == null ? "Add Slide Text" : "Remake Slide Text" ,
                 "Its own text ( Prefabs/Slide Text ) as its Text Target . Again : made again the current way" ) ) ) {
            SlideTexts.Add( slide );
        }

        if ( targets.Length == 1 ) {
            Preview = EditorGUILayout.Toggle( new GUIContent( "Preview In Game View" ,
                "While it's selected, the Game view shows the slide like it will be : the camera where it ends up, its FOV, " +
                "its text and prompt. Put back when it's not selected" ) , Preview );

            var previewDir = slide.timeline != null ? SceneDirector( slide ) : null;
            if ( Preview && slide.transitionType == Slide.TransitionType.animated && slide.timeline != null && previewDir != null ) {
                float duration = (float)slide.timeline.duration;
                float t = EditorGUILayout.Slider( new GUIContent( "Preview Time" ,
                    "Where in its timeline to show it ( the camera on its camera target ). All the way right : the end, where it settles" ) ,
                    Mathf.Min( previewTime , duration ) , 0 , duration );
                previewTime = t >= duration ? float.MaxValue : t;
            }
        }

        if ( targets.Length == 1 ) TextInSceneGUI( slide );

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
        Preview : the slide shown in the Game view while it's selected
    */

    const string PreviewKey = "BeABird.SlideEditor.Preview";

    static bool Preview
    {
        get => EditorPrefs.GetBool( PreviewKey , true );
        set => EditorPrefs.SetBool( PreviewKey , value );
    }

    static Slide            previewSlide;
    static float            previewTime = float.MaxValue; // ( the end )
    static double           previewStartTime;             // ( orbiting from here )
    static Camera           previewCamera;
    static Vector3          previewFromPosition;
    static Quaternion       previewFromRotation;
    static float            previewFromFOV;
    static TextManager      previewText;
    static Vector3          textFromPosition , textFromScale;
    static Quaternion       textFromRotation;
    static string           textFrom;
    static PlayableDirector previewDirector;
    static PlayableAsset    directorFromAsset;
    static double           directorFromTime;

    // which slide's shown goes by what's selected ( not the inspector : that only lets go when it next draws )
    static SlideEditor()
    {
        Selection.selectionChanged += SelectionChanged;
        AssemblyReloadEvents.beforeAssemblyReload += EndPreview; // ( put back before the scripts reload )
        EditorApplication.delayCall += SelectionChanged;         // ( and taken again after )
    }

    // the slide to show for this : a slide itself , or a slide's Text Target ( still shown , to move the text with )
    static Slide SlideFor( GameObject go )
    {
        if ( go == null ) return null;

        var slide = go.GetComponent<Slide>();
        if ( slide != null ) return slide;

        foreach (var s in Object.FindObjectsOfType<Slide>( true )) {
            if ( s.textTarget == go.transform ) return s;
        }

        return null;
    }

    static void SelectionChanged()
    {
        if ( Application.isPlaying ) return;

        var slide = Selection.gameObjects.Length == 1 ? SlideFor( Selection.activeGameObject ) : null;
        if ( slide == previewSlide ) return;

        EndPreview();
        previewSlide = slide;
        HideOtherOwnTexts();
        previewTime = float.MaxValue;
        previewStartTime = EditorApplication.timeSinceStartup;

        EditorApplication.update -= PreviewTick;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= PutBackForSave;

        if ( slide != null ) {
            EditorApplication.update += PreviewTick;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += PutBackForSave;
        }
    }

    // ( put back for the save, taken again next tick )
    static void PutBackForSave( UnityEngine.SceneManagement.Scene scene , string path )
    {
        EndPreview();
        HideOtherOwnTexts();
    }

    static void PreviewTick()
    {
        // ( the Timeline window stealing the camera for this slide wins )
        if ( Application.isPlaying || !Preview || previewSlide == null || stolenCamera != null ) {
            EndPreview();
            return;
        }

        var slide = previewSlide;
        var cam = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
        if ( cam == null ) return;

        if ( previewCamera != cam ) {
            PutBackCamera();
            previewCamera = cam;
            previewFromPosition = cam.transform.position;
            previewFromRotation = cam.transform.rotation;
            previewFromFOV = cam.fieldOfView;
        }

        // where it puts the camera : the slide itself ( where it settles ), or animated, its camera target part way through
        Transform pose = slide.transform;
        bool animating = false;

        var director = slide.transitionType == Slide.TransitionType.animated && slide.timeline != null ? SceneDirector( slide ) : null;
        if ( director != null ) {
            if ( previewDirector != director ) {
                PutBackDirector();
                previewDirector = director;
                directorFromAsset = director.playableAsset;
                directorFromTime = director.time;
            }

            double duration = slide.timeline.duration;
            double time = System.Math.Min( previewTime , duration );

            if ( director.playableAsset != slide.timeline || director.time != time ) {
                director.playableAsset = slide.timeline;
                director.time = time;
                director.Evaluate();
            }

            animating = time < duration;
            if ( animating ) pose = slide.CameraTarget;
        } else {
            PutBackDirector();
        }

        Vector3    pos = pose.position;
        Quaternion rot = pose.rotation;

        // orbiting ( once it's settled ) : swung round its orbit target like SlideCameraManager.SlidePose , over editor time
        Transform orbitAround = slide.orbitTarget != null ? slide.orbitTarget : slide.lookTarget;
        if ( !animating && slide.orbit && orbitAround != null ) {
            var spin = Quaternion.AngleAxis( slide.orbitSpeed * (float)( EditorApplication.timeSinceStartup - previewStartTime ) , Vector3.up );
            pos = orbitAround.position + spin * ( pos - orbitAround.position );
            rot = spin * rot;
        }

        // the gentle drift ( the sticks' nudge is only in game )
        if ( !animating ) {
            Vector3 basePos = pos;
            pos += slide.Oscillation( (float)( EditorApplication.timeSinceStartup - previewStartTime ) , rot );
            rot = slide.LookingAt( basePos , rot , pos ); // ( still looking Wiggle Look Distance out )
        }

        bool changed = false;

        if ( cam.transform.position != pos || cam.transform.rotation != rot || cam.fieldOfView != slide.FOV ) {
            cam.transform.SetPositionAndRotation( pos , rot );
            cam.fieldOfView = slide.FOV;
            changed = true;
        }

        // the text : on the camera like in game ( StickToCamera ), and the prompt. Not yet, if it waits for the animation
        if ( previewText == null ) {
            previewText = Object.FindObjectOfType<TextManager>();
            if ( previewText == null || previewText.textInfo == null ) return;

            var t = previewText.textInfo.transform;
            textFromPosition = t.position;
            textFromRotation = t.rotation;
            textFromScale = t.localScale;
            textFrom = previewText.textInfo.text;
        }

        bool showText = !( animating && slide.showTextAfterAnimation );
        string text = showText ? slide.DisplayText() : "";

        // its own text : that on ( kept saying its Text ) , the shared one empty
        var own = slide.OwnText;
        if ( own != previewOwnText ) {
            PutBackOwnText();
            previewOwnText = own;
        }

        if ( own != null ) {
            string says = slide.DisplayText();
            if ( own.text != says ) {
                own.text = says;
                EditorUtility.SetDirty( own );
            }

            if ( own.gameObject.activeSelf != showText ) {
                own.gameObject.SetActive( showText );
                changed = true;
            }

            text = "";
        }

        var info = previewText.textInfo;
        Vector3 textPos = cam.transform.position + cam.transform.forward * 1.5f;
        Quaternion textRot = cam.transform.rotation;
        Vector3 textScale = textFromScale * previewText.slideTextScale;

        // put in the scene : there ( like PlaceInfoText )
        if ( slide.textTarget != null && own == null ) {
            textPos = slide.textTarget.position;
            textRot = slide.textTarget.rotation;
            textScale = textFromScale * slide.textTarget.lossyScale.x;
        }

        if ( info.text != text || info.transform.position != textPos || info.transform.rotation != textRot || info.transform.localScale != textScale ) {
            info.transform.SetPositionAndRotation( textPos , textRot );
            info.transform.localScale = textScale;
            info.text = text;
            changed = true;
        }

        if ( showText ) previewText.ShowPrompt( slide.PromptText() );
        else previewText.HidePrompt();

        if ( changed ) UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    static void EndPreview()
    {
        bool any = previewCamera != null || previewText != null || previewDirector != null || previewOwnText != null;

        PutBackCamera();
        PutBackDirector();
        PutBackOwnText();

        if ( previewText != null ) {
            var t = previewText.textInfo.transform;
            t.SetPositionAndRotation( textFromPosition , textFromRotation );
            t.localScale = textFromScale;
            previewText.textInfo.text = textFrom;
            previewText.HidePrompt();
            previewText = null;
        }

        if ( any ) UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    static TMPro.TMP_Text previewOwnText;

    // ( always off when it's not being shown )
    static void PutBackOwnText()
    {
        if ( previewOwnText != null && previewOwnText.gameObject.activeSelf ) {
            previewOwnText.gameObject.SetActive( false );
        }

        previewOwnText = null;
    }

    // every slide's own text off but the one being shown ( any left on : turned on by hand , saved on before )
    static void HideOtherOwnTexts()
    {
        foreach (var s in Object.FindObjectsOfType<Slide>( true )) {
            if ( s != previewSlide ) s.HideOwnText();
        }
    }

    static void PutBackCamera()
    {
        if ( previewCamera == null ) return;

        previewCamera.transform.SetPositionAndRotation( previewFromPosition , previewFromRotation );
        previewCamera.fieldOfView = previewFromFOV;
        previewCamera = null;
    }

    static void PutBackDirector()
    {
        if ( previewDirector == null ) return;

        previewDirector.playableAsset = directorFromAsset;
        previewDirector.time = directorFromTime;
        if ( directorFromAsset != null ) previewDirector.Evaluate();
        previewDirector = null;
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


    /*
        Text in the scene : the slide's text at its Text Target instead of on the camera . Put Text In Scene makes one
        ( a child , where the text shows now : in front of where the slide looks from , as big on screen ) . While the
        slide's selected its handles are in the Scene view : move / rotate / scale with the usual tools ( W E R )
    */
    const float TextDistance = 30; // ( how far in front it starts : the camera's 1.5 , pushed out , made as big )

    static void TextInSceneGUI( Slide slide )
    {
        EditorGUILayout.Space();

        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( slide.textTarget == null ) {
                if ( GUILayout.Button( new GUIContent( "Put Text In Scene" , "The text out in the scene in front of the slide ( as big on screen as now ) , " +
                                                       "to move / rotate / scale with handles while the slide's selected" ) ) ) {
                    var spot = new GameObject( "Slide Text" ).transform;
                    Undo.RegisterCreatedObjectUndo( spot.gameObject , "Put Text In Scene" );
                    Undo.SetTransformParent( spot , slide.transform , "Put Text In Scene" );

                    var tm = Object.FindObjectOfType<TextManager>();
                    float size = TextDistance / 1.5f * ( tm != null ? tm.slideTextScale : 1 );

                    spot.SetPositionAndRotation( slide.transform.position + slide.transform.forward * TextDistance , slide.transform.rotation );
                    spot.localScale = Vector3.one * size / Mathf.Max( slide.transform.lossyScale.x , .0001f );

                    Undo.RecordObject( slide , "Put Text In Scene" );
                    slide.textTarget = spot;
                    EditorUtility.SetDirty( slide );
                }
            } else {
                if ( GUILayout.Button( "Select Text Spot" ) ) Selection.activeTransform = slide.textTarget;

                if ( GUILayout.Button( new GUIContent( "Back On Camera" , "The text rides on the camera again ( the spot's deleted )" ) ) ) {
                    var spot = slide.textTarget;
                    Undo.RecordObject( slide , "Text Back On Camera" );
                    slide.textTarget = null;
                    if ( spot.IsChildOf( slide.transform ) && spot.childCount == 0 ) Undo.DestroyObjectImmediate( spot.gameObject );
                }
            }
        }
    }

    void OnSceneGUI()
    {
        var slide = (Slide)target;
        var t = slide.textTarget;
        if ( t == null ) return;

        Vector3 p = t.position;
        Quaternion r = t.rotation;
        float s = t.localScale.x;

        Handles.color = Color.yellow;
        Handles.Label( p , "  slide text" );

        EditorGUI.BeginChangeCheck();
        switch ( Tools.current ) {
            case Tool.Rotate:
                r = Handles.RotationHandle( r , p );
                break;
            case Tool.Scale:
                s = Handles.ScaleSlider( s , p , t.up , r , HandleUtility.GetHandleSize( p ) * 1.2f , 0 );
                break;
            default:
                p = Handles.PositionHandle( p , Tools.pivotRotation == PivotRotation.Local ? r : Quaternion.identity );
                break;
        }

        if ( EditorGUI.EndChangeCheck() ) {
            Undo.RecordObject( t , "Move Slide Text" );
            t.SetPositionAndRotation( p , r );
            t.localScale = Vector3.one * Mathf.Max( s , .0001f );
        }
    }
}
