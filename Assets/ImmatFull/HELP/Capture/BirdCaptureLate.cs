#if BUILD_CAPTURE || UNITY_EDITOR
using System;
using UnityEngine;

// BirdCapture's late half : after everyone's Update ( holds time frozen ) and after everyone's
// LateUpdate ( the bird and feathers are posed , so it moves the cameras and renders ). Like CaptureRigLate.
[DefaultExecutionOrder( 32001 )]
public class BirdCaptureLate : MonoBehaviour
{
    [NonSerialized] public BirdCapture capture;

    void Update()
    {
        if ( capture != null ) capture.HoldFreeze();
    }

    void LateUpdate()
    {
        if ( capture != null ) capture.LateTick();
    }
}
#endif
