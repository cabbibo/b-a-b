using System;
using UnityEngine;

/*
 * The second half of CaptureRig's frame. It has to run after EVERYTHING else in LateUpdate:
 * after the bird's body has been posed (Wren.LateUpdate) and the feathers have been
 * simulated, so that what gets written down or rendered is the finished frame.
 * CaptureRig adds this itself, there is no need to put it on anything.
 */
[DefaultExecutionOrder( 32000 )]
[AddComponentMenu( "" )]
public class CaptureRigLate : MonoBehaviour
{
    [NonSerialized] public CaptureRig rig;

    void LateUpdate()
    {
        if ( rig != null ) {
            rig.LateTick();
        }
    }
}
