using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;


public class LerpTo : BaseCameraManager
{
    public Transform target;
    public float     lerpSpeed;
    public float     slerpSpeed;

    public float resetLerpSpeed;
    public float resetSlerpSpeed;

    public Transform lookTarget;

    public Transform resetTarget;

    public float wrenVelocityOffseter = .02f;

    // Start is called before the first frame update
    private void OnEnable()
    {
#if UNITY_EDITOR
        if ( !Application.isPlaying || UnityEditor.BuildPipeline.isBuildingPlayer ) {
            return;
        }
#endif
        lerpSpeed = resetLerpSpeed;
        slerpSpeed = resetSlerpSpeed;
        resetTarget = God.instance.transform;

        if ( God.wren != null ) {
            resetTarget = God.wren.cameraWork.camTarget;
        }

    }

    public void ResetTargets()
    {
        target = resetTarget;
        lerpSpeed = resetLerpSpeed;
        slerpSpeed = resetSlerpSpeed;

    }

    private void Update()
    {
        if ( God.wren != null ) {
            resetTarget = God.wren.cameraWork.camTarget;
        }
    }

    Transform chasing;
    Vector3   chasingWas;
    Vector3   leftAt;
    float     lastTime = -1;

    // Follows the target , lerpSpeed of the way each 50th of a second ( what it was tuned at ). The target flies on while a
    // frame goes by , so this is where a follow at that speed really ends up : just as far behind the bird at any frame rate
    void Follow()
    {
        Vector3 to   = target.position;
        Vector3 from = transform.position;
        Vector3 move = to - chasingWas;
        float   dt   = Time.deltaTime;

        // just started , or something's been put somewhere else : nothing to carry on from
        if ( chasing != target || from != leftAt || Time.time - lastTime > dt * 1.5f || move.magnitude > 5 + 500 * dt ) {
            move = Vector3.zero;
        }

        if ( lerpSpeed >= 1 ) {
            transform.position = to;
        } else if ( lerpSpeed > 0 ) {
            float rate = lerpSpeed * 50;
            float left = Mathf.Exp( -rate * dt );
            transform.position = to + ( from - ( to - move ) ) * left - move * ( 1 - left ) / ( rate * dt );
        }

        chasing = target;
        chasingWas = to;
        lastTime = Time.time;
    }

    public override void WhileInUse()
    {


        if ( God.wren != null ) {
            FOV = God.wren.cameraWork.FOV;
            resetTarget = God.wren.cameraWork.camTarget;
        } else {
            resetTarget = God.instance.transform;
            FOV = 60;
        }


        if ( wantsToRelease && Time.time - startLookTime > releaseTime ) {
            lookTarget = null;

        }

        if ( target != null ) {


            if ( FrameRate.After ) {
                Follow();
            } else {
                transform.position = Vector3.Lerp( transform.position , target.position , lerpSpeed );
            }

            // do camera offset


            if ( God.wren != null ) {
                var localVelocity = transform.InverseTransformDirection( God.wren.physics.vel );
                localVelocity = Vector3.Scale( localVelocity , new Vector3( 1 , 1 , 0 ) );
                localVelocity = transform.TransformDirection( localVelocity );


                transform.position += localVelocity * wrenVelocityOffseter * StepsWorth( lerpSpeed );
            }

            leftAt = transform.position;

            float turn = OverallCameraManager.PerStep( slerpSpeed );

            if ( lookTarget != null ) {

                transform.rotation = Quaternion.Slerp( transform.rotation ,
                    Quaternion.LookRotation( lookTarget.position - transform.position , Vector3.up ) , turn );
            } else {
                transform.rotation = Quaternion.Slerp( transform.rotation , target.rotation , turn );
            }
        } else {
            // gives us a target if we dont have one!
            /*if( God.wren != null ){
                target = God.wren.cameraWork.camTarget;
            }*/

        }
    }

    // Update is called once per frame
    /*void FixedUpdate()
    {




        if (God.wren != null)
        {
            FOV = God.wren.cameraWork.FOV;
            resetTarget = God.wren.cameraWork.camTarget;
        }
        else
        {
            resetTarget = God.instance.transform;
            FOV = 60;
        }



        if (wantsToRelease && Time.time - startLookTime > releaseTime)
        {
            lookTarget = null;

        }
        if (target != null)
        {
            transform.position = Vector3.Lerp(transform.position, target.position, lerpSpeed);

            if (lookTarget != null)
            {

                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookTarget.position - transform.position, Vector3.up), slerpSpeed);
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, target.rotation, slerpSpeed);
            }
        }
        else
        {
            // gives us a target if we dont have one!


        }
    }*/


    // something added each step while following at this speed : how many steps of it this frame's worth
    static float StepsWorth( float speed )
    {
        if ( !FrameRate.After ) return 1;
        speed = Mathf.Clamp01( speed );
        return speed < .001f ? Time.deltaTime * 50 : OverallCameraManager.PerStep( speed ) / speed;
    }

    public void OnDisable()
    {
        //        print("disabled");
    }

    public void SetLookTarget( Transform t )
    {
        print( "look target set" );
        lookTarget = t;
    }

    public void RemoveLookTarget()
    {
        lookTarget = null;
    }


    public float startLookTime;
    public bool  wantsToRelease;
    public float releaseTime;

    public void SetLookReleaseTime( float time )
    {

        wantsToRelease = true;
        startLookTime = Time.time;
        releaseTime = time;
    }
}