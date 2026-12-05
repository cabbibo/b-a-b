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
    public Transform textTarget;


    [Tooltip( "Camera circles orbitTarget, keeping the distance + height it has from it where the slide is placed" )]
    public bool orbit;
    [Tooltip( "What we orbit around ( empty = lookTarget )" )]
    public Transform orbitTarget;
    [Tooltip( "Degrees per second, negative goes the other way" )]
    public float orbitSpeed = 10;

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



    // Start is called before the first frame update
    void Start()
    {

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

        God.cameraManager.slideManager.SetSlide(this);

        // animated, text after : nothing shown till the animation's done ( and the camera's settled )
        if (showTextAfterAnimation && transitionType == TransitionType.animated && timeline != null)
        {
            God.text.SetInfoText("");
            God.text.SetLargeText("");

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

    void ShowText()
    {
        God.text.SetInfoText(tmpText, transform);

        if (canCancel)
        {
            if (canReset)
            {

                God.text.SetLargeText(continueText + " || " + cancelText + " || " + resetText, transform);
            }
            else
            {
                God.text.SetLargeText(continueText + " || " + cancelText, transform);
            }
        }
        else
        {

            if (canReset)
            {
                God.text.SetLargeText(continueText + " || " + resetText, transform);
            }
            else
            {
                God.text.SetLargeText(continueText, transform);
            }
        }

        // text on the camera so it stays legible ( orbiting etc )
        God.text.StickToCamera(true);
    }

    public void Release()
    {
        if (textAfterAnimation != null)
        {
            StopCoroutine(textAfterAnimation);
            textAfterAnimation = null;
        }

        God.cameraManager.slideManager.ReleaseSlide();
        God.text.StickToCamera(false);
        God.text.SetInfoText("");
        God.text.SetLargeText("");
        onRelease.Invoke();

        God.wren.state.canTakeOff = true;
        God.wren.physics.rb.isKinematic = false;

    }






}
