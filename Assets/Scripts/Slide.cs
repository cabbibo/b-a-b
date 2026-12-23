using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;
using UnityEngine.Events;

using UnityEngine.Playables;
using UnityEngine.Timeline;


// Has some text!
public class Slide : MonoBehaviour
{


    public string text;

    public string tmpText;

    public Transform lookTarget;
    [Tooltip( "The text sits here in the scene ( its scale , how big ) instead of riding on the camera . Selected , the slide shows " +
              "handles for it in the Scene view ( Put Text In Scene makes one )" )]
    public Transform textTarget;


    [Tooltip( "Camera circles orbitTarget, keeping the distance + height it has from it where the slide is placed" )]
    public bool orbit;
    [Tooltip( "What we orbit around ( empty = lookTarget )" )]
    public Transform orbitTarget;
    [Tooltip( "Degrees per second, negative goes the other way" )]
    public float orbitSpeed = 10;

    [Tooltip( "How far the sticks nudge the camera while it's up ( meters , 0 = not at all ) : like Pause And Look At" )]
    public float controllerWiggle = 2;
    [Tooltip( "How quickly the nudge follows the sticks ( 0 - 1 a frame )" )]
    public float wiggleFollow = .05f;
    [Tooltip( "Gentle Oscillate : meters the camera drifts about where it sits ( 0 = still )" )]
    public float oscillateAmount = .3f;
    [Tooltip( "Gentle Oscillate : how fast it drifts ( swings a second )" )]
    public float oscillateSpeed = .1f;
    [Tooltip( "While it wiggles / drifts , the camera keeps looking at the spot this far straight out from where it's placed " +
              "( meters , 0 = it just moves , not turning )" )]
    public float wiggleLookDistance = 20;
    [Tooltip( "Depth of field : how much the focus drifts in and out ( .1 = 10% nearer / further , 0 = still ). It focuses on " +
              "the Look Target , or with none the spot Wiggle Look Distance out" )]
    public float focusOscillate = .1f;
    [Tooltip( "Depth of field : how fast the focus drifts ( swings a second )" )]
    public float focusOscillateSpeed = .07f;

    public bool canCancel;
    public bool canReset;

    public bool setWrenPosition;
    public Transform wrenPosition;

    public UnityEvent onSet;
    public UnityEvent onRelease;

    public string continueText = "X : Continue";
    public string cancelText = "O : Cancel";

    public string resetText = "Triangle : Reset";

    public float FOV = 80;

    //0 = instant
    //1 = lerp
    //2 = animated
    //3 = locked
    public enum TransitionType { instant, lerp, animated, locked };

    public TransitionType transitionType;





    public float waitTime = 0;

    //public bool lerp;
    public float lerpSpeed = 3;

    //  public bool animated;
    public TimelineAsset timeline;

    public GameObject cameraTarget;

    // what an animated slide's camera follows : cameraTarget, or if that's empty the scene's CameraAnimator
    // ( what the slide timelines animate ), or the slide itself. Warns once when it has to guess
    Transform fallbackCameraTarget;

    public Transform CameraTarget
    {
        get
        {
            if ( cameraTarget != null ) {
                return cameraTarget.transform;
            }

            if ( fallbackCameraTarget == null ) {
                foreach (var root in gameObject.scene.GetRootGameObjects()) {
                    foreach (var t in root.GetComponentsInChildren<Transform>( true )) {
                        if ( t.name == "CameraAnimator" ) {
                            fallbackCameraTarget = t;
                            break;
                        }
                    }

                    if ( fallbackCameraTarget != null ) break;
                }

                if ( fallbackCameraTarget == null ) {
                    fallbackCameraTarget = transform;
                }

                Debug.LogWarning( "[Slide] " + name + " is animated but has no Camera Target, using " + fallbackCameraTarget.name +
                                  ". Set its Camera Target ( the scene's CameraAnimator ).", this );
            }

            return fallbackCameraTarget;
        }
    }
    public GameObject wrenTarget;


    // constantly sets our position to the position of the transform we are locked to
    // with the offset and rotation! 
    //( maybe alwasy jsut look at if needed?)

    // public bool lockedToPosition;
    public Transform transformToLockTo;
    public Transform localTransformOffset;


    public PlayableDirector playableDirector;

    [Tooltip( "Name of the island's IslandAudio section to play while this slide is up ( empty = leave the music as it is )" )]
    [IslandAudioSection( "Default ( leave the music as it is )" )]
    public string audioSection;


    // can we auto our playable Director here? 



    // its own text's only on while it's up
    void Awake()
    {
        if (Application.isPlaying) HideOwnText();
    }

    public void HideOwnText()
    {
        var own = OwnText;
        if (own != null && own.gameObject.activeSelf) own.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void Set()
    {

        StartCoroutine(WaitToSet());




    }


    public IEnumerator WaitToSet()
    {

        yield return new WaitForSeconds(waitTime);
        ActuallySet();

    }


    public void ActuallySet()
    {

        if (setWrenPosition)
        {

            God.wren.Crash(wrenPosition.position);
            God.wren.physics.rb.isKinematic = true;
            God.wren.physics.rb.position = wrenPosition.position;
            God.wren.physics.rb.rotation = wrenPosition.rotation;
            God.wren.state.canTakeOff = false;

        }
        else
        {
            God.wren.physics.rb.isKinematic = true;
        }


        //        print(text);
        //        print(tmpText);

        if (tmpText == "" || tmpText == null)
        {
            tmpText = text;
        }


        tmpText = tmpText.Replace("\\n", "\n");
        //print("Setting slide");
        //print(text);
        //print(tmpText);

        // the one before ( going on to the next slide doesn't release it ) : its own text off
        var before = God.cameraManager.slideManager.currentSlide;
        if (before != null && before != this) before.HideOwnText();

        God.cameraManager.slideManager.SetSlide(this);

        // animated, text after : nothing shown till the animation's done ( and the camera's settled )
        if (showTextAfterAnimation && transitionType == TransitionType.animated && timeline != null)
        {
            God.text.SetInfoText("");
            God.text.SetLargeText("");
            God.text.HidePrompt();

            if (textAfterAnimation != null) StopCoroutine(textAfterAnimation);
            textAfterAnimation = StartCoroutine(ShowTextAfterAnimation());
        }
        else
        {
            ShowText();
        }

        onSet.Invoke();

    }

    [Tooltip("Animated slides : keep the text ( and button hints ) hidden until the timeline has played and the camera's settled")]
    public bool showTextAfterAnimation;

    Coroutine textAfterAnimation;

    IEnumerator ShowTextAfterAnimation()
    {
        var manager = God.cameraManager.slideManager;

        // a frame for the manager to start transitioning, then wait it out ( released early : never shows )
        yield return null;

        while (manager.currentSlide == this && manager.transitioning)
        {
            yield return null;
        }

        textAfterAnimation = null;

        if (manager.currentSlide == this)
        {
            ShowText();
        }
    }

    // its own text : a TextMeshPro as its Text Target ( Populate Slide Texts on the Activity , Add Slide Text on the slide ) .
    // Shown with its Text while the slide's up , off otherwise . None : the shared info text , like before
    public TMPro.TMP_Text OwnText => textTarget != null ? textTarget.GetComponent<TMPro.TMP_Text>() : null;

    // what it says , with its \n's as new lines
    public string DisplayText()
    {
        string t = string.IsNullOrEmpty(tmpText) ? text : tmpText;
        return (t ?? "").Replace("\\n", "\n");
    }

    void ShowText()
    {
        var own = OwnText;
        if (own != null)
        {
            God.text.SetInfoText("");
            own.text = tmpText;
            own.gameObject.SetActive(true);
            God.text.ShowPrompt(PromptText()); // ( bottom right , after the post )
            return;
        }

        God.text.SetInfoText(tmpText, transform);

        God.text.ShowPrompt(PromptText()); // ( bottom right , after the post )

        // in the scene where it's been put , else on the camera so it stays legible ( orbiting etc )
        if (textTarget != null) God.text.PlaceInfoText(textTarget);
        else God.text.StickToCamera(true);
    }

    // the gentle drift about where the camera sits , t seconds in ( like Pause And Look At's Gentle Oscillate ) , as
    // seen from rot ( the game and the edit mode preview )
    public Vector3 Oscillation(float t, Quaternion rot)
    {
        float w = t * oscillateSpeed * 2 * Mathf.PI;
        return rot * new Vector3(
            Mathf.Sin(w * 1.2f + 12.313f),
            Mathf.Sin(w * .9f + 312.32f),
            Mathf.Sin(w + .31f)) * oscillateAmount;
    }

    // moved from where it was placed ( basePos , baseRot ) to pos : still looking at the spot Wiggle Look Distance straight
    // out from where it was placed . 0 : the rotation it was placed with
    public Quaternion LookingAt(Vector3 basePos, Quaternion baseRot, Vector3 pos)
    {
        if (wiggleLookDistance <= 0) return baseRot;

        Vector3 forward = baseRot * Vector3.forward;
        Vector3 to = basePos + forward * wiggleLookDistance - pos;
        if (to.sqrMagnitude < 1e-6f) return baseRot;

        // ( turned only as far as it takes to look there : no roll )
        return Quaternion.FromToRotation(forward, to) * baseRot;
    }

    // depth of field : meters from the camera ( at camPos ) to focus at , t seconds in . On the look target , or with none the
    // spot it looks at ( Wiggle Look Distance out from where it's placed ) , drifting gently nearer and further
    public float FocusDistance(Vector3 camPos, float t)
    {
        Vector3 spot = lookTarget != null ? lookTarget.position : transform.position + transform.forward * Mathf.Max(wiggleLookDistance, 1);
        float drift = 1 + Mathf.Sin(t * focusOscillateSpeed * 2 * Mathf.PI + 1.7f) * focusOscillate;
        return Mathf.Max(.1f, Vector3.Distance(camPos, spot) * drift);
    }

    // the buttons it says it takes ( the edit mode preview , SlideEditor , shows it too )
    public string PromptText()
    {
        string p = continueText;
        if (canCancel) p += " || " + cancelText;
        if (canReset) p += " || " + resetText;
        return p;
    }

    public void Release()
    {
        if (textAfterAnimation != null)
        {
            StopCoroutine(textAfterAnimation);
            textAfterAnimation = null;
        }

        HideOwnText();

        God.cameraManager.slideManager.ReleaseSlide();
        God.text.StickToCamera(false);
        God.text.SetInfoText("");
        God.text.SetLargeText("");
        God.text.HidePrompt();
        onRelease.Invoke();

        God.wren.state.canTakeOff = true;
        God.wren.physics.rb.isKinematic = false;

    }






}
