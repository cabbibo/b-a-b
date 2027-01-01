using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Normal.Realtime;
using UnityEngine.UI;
using WrenUtils;


public class WrenCameraWork : MonoBehaviour
{
    public Wren wren;


    public Transform camTarget;

    public Transform wrenHead;

    public Transform objectTargeted;
    public Vector3   objectTargetedPosition;

    // set by targeting ( WrenTargetingSystem ) while it holds the camera , below 0 = the usual
    [System.NonSerialized] public float targetingLooseness = -1; // 0 snaps onto it , 1 drifts round to it
    [System.NonSerialized] public float targetingDistance  = -1; // times the usual distance behind the bird
    [System.NonSerialized] public float targetingSwing     = -1; // never swings round faster than this ( degrees a second )

    Vector3 swingWay;
    bool    swinging;

    // Always look : the view stays on it as you go past , so it comes round at a speed you can follow instead of whipping
    // ( right beside something , the way to it turns hundreds of degrees a second ). Off : exactly where it was
    Vector3 Swing( Vector3 to )
    {
        if ( targetingSwing <= 0 ) {
            swinging = false;
            return to;
        }

        if ( !swinging ) {
            swinging = true;
            swingWay = camTarget.forward;
        }

        // ( on top of it there's no way to look , so keep the one you had )
        if ( to.magnitude > .5f ) {
            swingWay = Vector3.RotateTowards( swingWay , to.normalized , targetingSwing * Mathf.Deg2Rad * Time.deltaTime , 0 );
        }

        return swingWay * Mathf.Max( 1 , to.magnitude );
    }

    void LookAlong( Vector3 upVal )
    {
        if ( !swinging ) {
            camTarget.LookAt( fLookTarget , upVal );
            return;
        }

        // straight up and down there's no up to go by , and the view would spin on the spot. So carry the one we had through
        // there , and come back to the real one after
        float   steep = Mathf.Abs( Vector3.Dot( swingWay , upVal ) );
        float   rate = 12 * ( 1 - Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( .85f , .98f , steep ) ) );
        Vector3 up = Vector3.ProjectOnPlane( camTarget.up , swingWay ).normalized;
        Vector3 level = Vector3.ProjectOnPlane( upVal , swingWay ).normalized;

        if ( up == Vector3.zero ) up = level;
        if ( level != Vector3.zero ) up = Vector3.Slerp( up , level , 1 - Mathf.Exp( -rate * Time.deltaTime ) );

        camTarget.rotation = Quaternion.LookRotation( swingWay , up );
    }

    // The smoothing in here was tuned as "this much each frame" , at about 80 frames a second. The same over however long
    // this frame was , so the view feels the same at any frame rate
    static float Smooth( float amount )
    {
        if ( !FrameRate.After ) return amount;
        return 1 - Mathf.Pow( 1 - Mathf.Clamp01( amount ) , Time.deltaTime * FrameRate.TunedAt );
    }

    // how far toward what we're looking at , this frame
    float LookAtTargetLerp( float usual )
    {
        if ( targetingLooseness < 0 ) return Smooth( usual );
        // seconds-ish to get most of the way there : 0 = at once , 1 = about a second and a half
        float rate = Mathf.Lerp( 60 , 1.5f , Mathf.Sqrt( Mathf.Clamp01( targetingLooseness ) ) );
        return 1 - Mathf.Exp( -rate * Time.deltaTime );
    }

    float TargetingDistance => targetingDistance < 0 ? 1 : targetingDistance;


    public float slowFOV;
    public float fastFOV;
    public float groundFOV;
    public float headLookForwardAmount;
    public float headLookLerpSpeed;

    public Vector3 lookTarget;


    public float backAmount;
    public float upAmount;

    public float backAmountShardMultiplier = .01f;

    public float leftAmount;

    public float groundUpAmount;
    public float groundBackAmount;

    public float oMatchWithVert;
    public float matchWithVert;


    public float lerpTowardHeadLook;

    public float forwardLookVal;

    public float deadZoneCutoff = .8f;

    public float lookAtTargetLookSpeedAir    = 1;
    public float lookAtTargetLookSpeedGround = 1;


    public float lookUpAmount;

    private Vector3 fLookTarget = new();

    public void Reset()
    {
        fLookTarget = transform.position;
        Camera.main.transform.position = transform.position - transform.forward * 10;
        Camera.main.transform.LookAt( transform.position ); //SetLookRotation(transform.forward);
    }


    // Jumping the camera to a different position
    public void Offset( Vector3 v )
    {


        //    print("camera offset");

        //fLookTarget = transform.position;
        lookTarget += v;
        fLookTarget += v;

        SnapLookTarget();

        //transform.position += v;
        camTarget.position += v;
        Camera.main.transform.position += v;

        CameraWork();


    }

    public void Offset( Transform startingTransform , Transform endingTransform )
    {


        // print("camera offset 2");
        var localPos = startingTransform.InverseTransformPoint( camTarget.position );
        var localForward = startingTransform.InverseTransformDirection( camTarget.forward );
        var localUp = startingTransform.InverseTransformDirection( camTarget.up );
        var localRight = startingTransform.InverseTransformDirection( camTarget.right );

        var endPos = endingTransform.TransformPoint( localPos );
        var endForward = endingTransform.TransformDirection( localForward );
        var endUp = endingTransform.TransformDirection( localUp );
        var endRight = endingTransform.TransformDirection( localRight );


        var delta = endingTransform.position - startingTransform.position;


        camTarget.position = endPos;
        Camera.main.transform.position = endPos;

        transform.forward = endForward;
        transform.up = endUp;
        transform.right = endRight;


        transform.position = endingTransform.position;

        tmpUp = transform.up;
        tmpRight = transform.right;
        tmpForward = transform.forward;
        wrenTmpUp = wren.transform.up;


        lookTarget = endingTransform.position;
        SnapLookTarget();


        CameraWork();
        //SnapLookTarget();
        //CameraWork();

    }


    public void RotateOffset( Quaternion q )
    {
        var delta = q * Quaternion.Inverse( transform.rotation );
        // Vector3


        transform.rotation = q;
        CameraWork();
    }


    public void Offset( Transform t )
    {

    }


    public Vector3 tmpUp;
    public Vector3 tmpForward;
    public Vector3 tmpRight;
    public Vector3 wrenTmpUp;


    private float oLook;

    public float FOV;


    public void CameraWork()
    {


        float tmpFOV;
        Vector3 lookTarget;

        /*

        Here we are trying to create a dead zone
        so there isn't gimbal lock when we look down
        I don't get it exactly cuz Dan wrote it :p

      */
        oMatchWithVert = matchWithVert;
        matchWithVert = Mathf.Abs( Vector3.Dot( transform.forward , Vector3.up ) );

        if ( matchWithVert > deadZoneCutoff && oMatchWithVert <= deadZoneCutoff ) {
            EnterDeadZone();
        }


        if ( matchWithVert <= deadZoneCutoff && oMatchWithVert > deadZoneCutoff ) {
            ExitDeadZone();
        }

        matchWithVert = Mathf.Abs( Vector3.Dot( transform.forward , Vector3.up ) );

        var upVal = Vector3.up;

        if ( inDeadZone ) {
            upVal = deadZoneUp;
        }

        tmpUp = Vector3.Lerp( tmpUp , transform.up , Smooth( .1f ) );
        tmpRight = Vector3.Lerp( tmpRight , transform.right , Smooth( .1f ) );
        tmpForward = Vector3.Lerp( tmpForward , transform.forward , Smooth( .1f ) );
        wrenTmpUp = Vector3.Lerp( wrenTmpUp , wren.transform.up , Smooth( .1f ) );

        if ( objectTargeted == null ) {
            swinging = false;
        }

        if ( wren.physics.onGround ) {

            tmpFOV = groundFOV;

            if ( objectTargeted == null ) {

                camTarget.position = transform.position + transform.up * groundUpAmount * wren._ScaleMultiplier -
                                     transform.forward * groundBackAmount * wren._ScaleMultiplier;

                lookTarget = transform.position;
                // Check to make sure we aren't in the terrain


                // try and look ahead

                // lookTarget += wren.physics.vel * forwardLookVal * wren._ScaleMultiplier;


                fLookTarget = Vector3.Lerp( fLookTarget , lookTarget , Smooth( .1f ) );
                // puts our final look target in front of wren based on head transform 
                camTarget.LookAt( lookTarget , upVal );


            } else {


                lookTarget = objectTargeted.TransformPoint( objectTargetedPosition );
                fLookTarget = Vector3.Lerp( fLookTarget , lookTarget , LookAtTargetLerp( lookAtTargetLookSpeedGround ) );
                var p = transform.position;
                var dir = Swing( fLookTarget - p );


                float fBackAmount = backAmount + backAmountShardMultiplier * wren.shards.numExtraShards;
                camTarget.transform.position = p - ( dir.normalized * wren._ScaleMultiplier * fBackAmount +
                                               dir.normalized * wren.physics.vel.magnitude * forwardLookVal *
                                               wren._ScaleMultiplier ) * TargetingDistance; // +  upVal * upAmount;
                LookAlong( upVal );

            }


        } else {


            /*
            Tweens out FOV
            if we are going fast enough
            */
            tmpFOV = Mathf.Clamp( wren.physics.vel.magnitude * .7f , slowFOV , fastFOV );

            if ( objectTargeted == null ) {


                float lookEulers = wrenHead.localRotation.eulerAngles.y;

                if ( lookEulers > 180 ) {
                    lookEulers = lookEulers - 360;
                }


                oLook = Mathf.Lerp( oLook , lookEulers , Smooth( .04f ) );
                //        print(oLook);

                float fBackAmount = backAmount + backAmountShardMultiplier * wren.shards.numExtraShards;
                camTarget.position = transform.position + tmpUp * upAmount;
                camTarget.position += -tmpForward * wren._ScaleMultiplier * fBackAmount;
                camTarget.position += -tmpRight * lookEulers * leftAmount * wren._ScaleMultiplier;
                //lookTarget =  camTarget.position + Vector3.Lerp( camTarget.forward, wrenHead.forward.normalized , lerpTowardHeadLook );


                var lookForwardDirection = Vector3.Lerp( camTarget.forward , wrenHead.forward.normalized , lerpTowardHeadLook );
                lookTarget = transform
                    .position; //+  Vector3.Lerp( camTarget.forward, wrenHead.forward.normalized , lerpTowardHeadLook ) * headLookForwardAmount;
                // Check to make sure we aren't in the terrain


                lookTarget += lookForwardDirection * forwardLookVal * wren._ScaleMultiplier;


                // try and look ahead

                lookTarget += wrenTmpUp * lookUpAmount;


                fLookTarget = Vector3.Lerp( fLookTarget , lookTarget , Smooth( .1f ) );
                // puts our final look target in front of wren based on head transform 
                camTarget.LookAt( lookTarget , upVal );


            } else {

                lookTarget = objectTargeted.TransformPoint( objectTargetedPosition );
                fLookTarget = Vector3.Lerp( fLookTarget , lookTarget , LookAtTargetLerp( lookAtTargetLookSpeedAir ) );
                var p = transform.position;
                var dir = Swing( fLookTarget - p );
                float fBackAmount = backAmount + backAmountShardMultiplier * wren.shards.numExtraShards;
                camTarget.transform.position = p - ( dir.normalized * wren._ScaleMultiplier * fBackAmount +
                                               dir.normalized * wren.physics.vel.magnitude * forwardLookVal *
                                               wren._ScaleMultiplier ) * TargetingDistance; // +  upVal * upAmount;
                LookAlong( upVal );

            }


        }


        // Makes any change of FOV faster
        FOV = Mathf.Lerp( FOV , tmpFOV , Smooth( .1f ) );


    }

    public Vector3 deadZoneUp;
    public bool    inDeadZone;

    private void EnterDeadZone()
    {

        inDeadZone = true;
        deadZoneUp = camTarget.transform.up;

    }

    private void ExitDeadZone()
    {
        inDeadZone = false;
    }


    public void SnapLookTarget()
    {
        fLookTarget = lookTarget;
    }
}