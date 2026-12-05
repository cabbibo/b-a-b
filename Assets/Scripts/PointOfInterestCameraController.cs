using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class PointOfInterestCameraController : BaseCameraManager
{
    public Transform pointOfInterest;
    public Transform cameraController;

    public float distanceFromBird = 10;
    public float requestSpeed;
    public bool  lockToBird;

    // Update is called once per frame
    private void Update()
    {

        if ( pointOfInterest != null ) {
            if ( overallManager.currentPriority != this ) {
                print( "REQUESTTTING" );
                overallManager.RequestPriority( this , requestSpeed );
            }
        } else {
            if ( overallManager.currentPriority == this ) {

                print( "RELEASIGNs" );
                overallManager.ReleasePriority( this , requestSpeed );
            }
        }


    }


    public override void WhileInUse()
    {


        if ( pointOfInterest != null ) {

            //            print("Point of Interest: " + pointOfInterest.name);

            var targetPos = pointOfInterest.position;
            var birdPos = God.wren.transform.position;

            var direction = targetPos - birdPos;
            float distance = direction.magnitude;

            if ( lockToBird ) {

                transform.position = birdPos - direction.normalized * distanceFromBird;
                transform.LookAt( birdPos );
            } else {

                if ( cameraController == null ) {
                    transform.position = targetPos - direction.normalized * distanceFromBird;
                    transform.LookAt( targetPos );
                } else {
                    transform.position = cameraController.position;
                    transform.LookAt( targetPos );
                }

            }


        }
    }

    public void SetPointOfInterest( Transform newPointOfInterest , float rs = .1f , bool ltb = true , float timeScale = 1f )
    {
        pointOfInterest = newPointOfInterest;
        requestSpeed = rs;
        lockToBird = ltb;
    }

    public void SetPointOfInterest( Transform newPointOfInterest , Transform cam , float rs = .1f , float timeScale = 1f )
    {
        lockToBird = false;
        pointOfInterest = newPointOfInterest;
        requestSpeed = rs;
        cameraController = cam;
    }

    public void ClearPointOfInterest()
    {
        print( "clearing point of interest" );
        pointOfInterest = null;
        cameraController = null;

        God.wren.physics.velocityLimiter = God.wren.physics.maxSpeed * 10;

        UnfreezeBird();
    }


    /*
        Freeze bird : held completely still for the shot, and given back exactly how it was going
        ( speed, direction ) when the shot ends
    */

    bool    birdFrozen;
    bool    frozenWasKinematic;
    bool    frozenCouldMove;
    Vector3 frozenRbVelocity;
    Vector3 frozenRbAngularVelocity;
    Vector3 frozenFlightVelocity;

    public void FreezeBird()
    {
        var wren = God.wren;

        if ( birdFrozen || wren == null || wren.physics == null || wren.physics.rb == null ) {
            return;
        }

        var rb = wren.physics.rb;

        frozenWasKinematic = rb.isKinematic;
        frozenCouldMove = wren.canMove;
        frozenRbVelocity = rb.velocity;
        frozenRbAngularVelocity = rb.angularVelocity;
        frozenFlightVelocity = wren.physics.vel;

        if ( !rb.isKinematic ) {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.isKinematic = true;
        wren.canMove = false;
        birdFrozen = true;
    }

    public void UnfreezeBird()
    {
        var wren = God.wren;

        if ( !birdFrozen || wren == null || wren.physics == null || wren.physics.rb == null ) {
            birdFrozen = false;
            return;
        }

        var rb = wren.physics.rb;

        rb.isKinematic = frozenWasKinematic;

        if ( !rb.isKinematic ) {
            rb.velocity = frozenRbVelocity;
            rb.angularVelocity = frozenRbAngularVelocity;
        }

        wren.physics.vel = frozenFlightVelocity;
        // something let it move while it was frozen ( arriving on an island finishes ) : keep that
        wren.canMove = frozenCouldMove || wren.canMove;
        birdFrozen = false;
    }

    public void SetPointOfInterestForTime( Transform newPointOfInterest , float time , float dfb , float fov , float rs ,
        bool ltb = true , float timeScale = 1f )
    {

        print( "SETTTING it all!" );
        print( newPointOfInterest );
        pointOfInterest = newPointOfInterest;
        FOV = fov;
        distanceFromBird = dfb;
        requestSpeed = rs;

        lockToBird = ltb;


        StartCoroutine( SetForTimePeriodCoroutine( time ) );
    }

    public void SetPointOfInterestForTime( Transform newPointOfInterest , Transform cam , float time , float dfb , float fov , float rs ,
        bool ltb = true , float timeScale = 1f , bool freezeBird = false )
    {

        print( "SETTTING it all!" );
        print( newPointOfInterest );
        pointOfInterest = newPointOfInterest;
        FOV = fov;
        distanceFromBird = dfb;
        requestSpeed = rs;
        cameraController = cam;

        lockToBird = ltb;

        // God.timeScaler.SetTargetTimeScale( timeScale );
        God.wren.physics.velocityLimiter = timeScale;

        if ( freezeBird ) {
            FreezeBird();
        }

        // a new shot takes over : the last one's timer shouldn't end this one early
        StopAllCoroutines();
        StartCoroutine( SetForTimePeriodCoroutine( time ) );
    }


    private IEnumerator SetForTimePeriodCoroutine( float time )
    {

        yield return new WaitForSecondsRealtime( time );
        ClearPointOfInterest();
    }
}