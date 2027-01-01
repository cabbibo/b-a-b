using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;


// Gets positions that are static based on 'Slides'
public class SlideCameraManager : BaseCameraManager
{






    public bool lerp;
    public float lerpSpeed;
    public float slideStartTime;

    public Vector3 slideStartPosition;
    public Quaternion slideStartRotation;

    public Slide currentSlide;


    public float currentLerpVal;

    // Update is called once per frame
    public override void WhileInUse()
    {
        if (inSlide && currentSlide != null)
        {
            // where the slide wants the camera this frame ( moves if the slide orbits )
            SlidePose(out Vector3 slidePos, out Quaternion slideRot);
            Jiggle(ref slidePos, ref slideRot);

            // depth of field on what it's looking at ( PostParameters ) , drifting a little
            PostParameters.focusDistanceOverride = currentSlide.FocusDistance(God.camera.transform.position, Time.time - slideStartTime);

            if (currentSlide.transitionType == Slide.TransitionType.instant)
            {

                transform.position = slidePos;
                transform.rotation = slideRot;
                transitioning = false;
                weight = 10;

            }
            else if (currentSlide.transitionType == Slide.TransitionType.lerp)
            {

                float t = (Time.time - slideStartTime) / lerpSpeed;


                if (Time.time - slideStartTime > lerpSpeed)
                {
                    transitioning = false;
                    transform.position = slidePos;
                    transform.rotation = slideRot;
                    currentLerpVal = 1;
                    weight = 1000;
                }
                else
                {
                    t = Mathf.Clamp01(t);
                    weight = Mathf.Lerp(0, 10, t);

                    currentLerpVal = t;

                    transform.position = Vector3.Lerp(slideStartPosition, slidePos, t);
                    transform.rotation = Quaternion.Slerp(slideStartRotation, slideRot, t);

                    weight = Mathf.Lerp(weight, 10, .1f); // weight hits faster because we are lerping
                }

            }
            else if (currentSlide.transitionType == Slide.TransitionType.animated)
            {

                // evaluate the animation in here!

                float t = Time.time - slideStartTime;
                float timelineTime = t - lerpSpeed;

                God.playableDirector.playableAsset = currentSlide.timeline;

                if (transitioning)
                {

                    if (timelineTime < 0)
                    {
                        God.playableDirector.time = 0;
                        God.playableDirector.Evaluate();

                        float lerpVal = Mathf.Clamp01(t / lerpSpeed);
                        currentLerpVal = lerpVal;


                        //        print("Evaluating");  
                        transform.position = Vector3.Lerp(slideStartPosition, currentSlide.CameraTarget.position, lerpVal);
                        transform.rotation = Quaternion.Slerp(slideStartRotation, currentSlide.CameraTarget.rotation, lerpVal);

                        weight = lerpVal * 10;

                    }
                    else if (timelineTime < slideAnimationLength) // we are animating lock it in
                    {
                        God.playableDirector.time = timelineTime;
                        God.playableDirector.Evaluate();

                        transform.position = currentSlide.CameraTarget.position;
                        transform.rotation = currentSlide.CameraTarget.rotation;

                        weight = 100;

                    }
                    else
                    {
                        God.playableDirector.time = slideAnimationLength;
                        God.playableDirector.Evaluate();

                        float lerpVal = ((timelineTime - slideAnimationLength) / lerpSpeed);
                        currentLerpVal = lerpVal;

                        if (lerpVal > 1)
                        {
                            transitioning = false;
                            transform.position = slidePos;
                            transform.rotation = slideRot;
                            lerpVal = 1;
                            currentLerpVal = 1;

                        }
                        else
                        {

                            transform.position = Vector3.Lerp(currentSlide.CameraTarget.position, slidePos, lerpVal);
                            transform.rotation = Quaternion.Slerp(currentSlide.CameraTarget.rotation, slideRot, lerpVal);

                        }

                        weight = 100;

                    }
                }
                else
                {
                    // done animating, keep following the slide ( so orbiting carries on )
                    transform.position = slidePos;
                    transform.rotation = slideRot;
                }

            }
            else if (currentSlide.transitionType == Slide.TransitionType.locked)
            {
                transform.position = slidePos;
                transform.rotation = slideRot;
                transitioning = false;
                weight = 10;

            }
            else
            {
                print("Invalid Transition Type");
            }


            //  weight = Mathf.Lerp(weight, 0, .01f);

        }
        else
        {
            weight = Mathf.Lerp(weight, 0, OverallCameraManager.PerStep(.01f));
        }

        // OverallCameraManager.REqustpriotut(this);
    }


    // The slide's camera pose. With orbit on, the slide's position + rotation get swung around
    // the orbit target ( lookTarget if none ) over time : same distance and height, same framing.
    void SlidePose(out Vector3 pos, out Quaternion rot)
    {
        pos = currentSlide.transform.position;
        rot = currentSlide.transform.rotation;

        Transform target = currentSlide.orbitTarget != null ? currentSlide.orbitTarget : currentSlide.lookTarget;

        if (!currentSlide.orbit || target == null)
        {
            return;
        }

        var spin = Quaternion.AngleAxis(currentSlide.orbitSpeed * (Time.time - slideStartTime), Vector3.up);

        pos = target.position + spin * (pos - target.position);
        rot = spin * rot;
    }

    Vector2 wiggle; // the sticks , smoothed

    // on top : drifting gently about , and nudged by the sticks ( side to side , up and down , as seen )
    void Jiggle(ref Vector3 pos, ref Quaternion rot)
    {
        Vector3 basePos = pos;

        if (God.wren != null)
        {
            var input = God.wren.input;
            var stick = new Vector2(input.leftX + input.rightX, input.leftY + input.rightY);
            wiggle = Vector2.Lerp(wiggle, Vector2.ClampMagnitude(stick, 1), OverallCameraManager.PerStep(currentSlide.wiggleFollow));
        }

        pos += rot * new Vector3(wiggle.x, wiggle.y, 0) * currentSlide.controllerWiggle;
        pos += currentSlide.Oscillation(Time.time - slideStartTime, rot);

        // still looking at the spot it was looking at ( Wiggle Look Distance out )
        rot = currentSlide.LookingAt(basePos, rot, pos);
    }


    public bool inSlide = false;

    public float slideAnimationLength;
    public bool transitioning = false;



    // Sets the Slide!
    public void SetSlide(Slide slide)
    {

        inSlide = true;
        FOV = slide.FOV;

        transitioning = true;

        lerpSpeed = slide.lerpSpeed;
        slideStartTime = Time.time;
        currentSlide = slide;
        wiggle = Vector2.zero;
        // Time.timeScale = TIMESCALE_LOW;

        slideStartPosition = God.camera.transform.position;
        slideStartRotation = God.camera.transform.rotation;


        if (currentSlide.transitionType == Slide.TransitionType.instant)
        {

            transform.position = slide.transform.position;
            transform.rotation = slide.transform.rotation;

        }
        else if (currentSlide.transitionType == Slide.TransitionType.lerp)
        {
            // do nothing
        }
        else if (currentSlide.transitionType == Slide.TransitionType.animated)
        {

            // get the total length of the animation

            slideAnimationLength = (float)slide.timeline.duration;
            God.playableDirector.playableAsset = slide.timeline;
            God.playableDirector.time = 0;
            God.playableDirector.Evaluate();


        }
        else if (currentSlide.transitionType == Slide.TransitionType.locked)
        {
            // tween to locked position
            transform.position = slide.transform.position;
            transform.rotation = slide.transform.rotation;

        }
        else
        {
            print("Invalid Transition Type");
        }

        RequestPriority();


    }

    public void ReleaseSlide()
    {

        inSlide = false;
        currentSlide = null;
        PostParameters.focusDistanceOverride = 0; // ( back to the bird )
        weight = 0;
        ReleasePriority();

        // overallManager.releasePriority

    }

}
