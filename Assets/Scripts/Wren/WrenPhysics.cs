using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Normal.Realtime;
using UnityEngine.UI;
using WrenUtils;
using UnityEngine.Rendering;
using Crest;
using System.Runtime.Remoting.Messaging;
using UnityEngine.InputSystem.Utilities;


public class WrenPhysics : MonoBehaviour
{
    /*

        References

    */


    public WrenInput     input;
    public Wren          wren;
    public PhysicsParams currentParams;


    public Transform leftWing;
    public Transform rightWing;

    public Transform leftWingPivot;
    public Transform rightWingPivot;


    [HideInInspector]
    public Rigidbody rb;

    [HideInInspector]
    public Collider terrainCollider;

    [HideInInspector]
    public Terrain terrain;


    public bool   showDebugForces;
    public new string name;

    [Space( 10 )]
    [Header( "Parameters" )]
    [Space( 10 )]
    [Header( "Toggles" )]
    public bool swapLR;

    public bool invert; // TODO
    public bool lockX;
    public bool lockY;


    [Header( "Input Changers" )]
    public float reduceFlapOnStaminaStart; // when do we start reducing the flap

    public float reduceFlapOnStaminaMax; // what is the max reduction ( 1 = 100% )

    public float maxAngleForY; // start
    public float maxAngleForYMax; // end
    public float maxAngleForYMaxReduction; // reduction amount


    [Header( "GRAVITY" )]
    public float gravityForce;


    [Header( "Angle Info" )]
    public float slowestTwistAngle;

    public float fastestTwistAngle;
    public float slowestBendAngle;
    public float fastestBendAngle;

    public float twistLerpSpeed;
    public float bendLerpSpeed;

    public float slowestAmountToSide;
    public float fastestAmountToSide;

    public float twistForceVal;


    [Header( "Speed & Dampening" )]
    public float allFeathersMaxSpeed;

    public float noFeathersMaxSpeed;
    public float maxSpeed;

    public float maxSpeedDamper;

    public float baseSpeed;
    public float baseSpeedDamper;


    [Space( 10 )]
    [Header( "Default Forces" )]
    public float closeForwardBoostVal;

    public float thrustForceMultiplier;

    public float strafeVal;
    public float straightLiftForce;

    public float velMatchMultiplier; // turns towards velocity


    [Header( "Tuck Info" )]
    public float tuckAddToGravityVal;

    public float tuckReduceLiftVal;

    public float tuckedAngularDrag;
    public float untuckedAngularDrag;


    public float tuckedDrag;
    public float untuckedDrag;

    public float tuckLerpSpeed;

    public float forwardExtraBoostOnTuck;
    public float tuckDampeningReduction;

    public float tuckReduceUpdraftVal;


    /*
        Righting
    */
    [Header( "Righting / Limitation Forces" )]
    public float horizonRightingForceVal;

    public float rightingForce;
    public float rightingDependentOnNotTouchingVal;


    public float maxUpAngle                        = .8f;
    public float maxUpAngleForceRightingMultiplier = 10;


    public float
        pushingBackThrustForceCorrector = 10; // makes it so if we are pully back all the way we are ruining the speed


    /*

    How Wind is defined and closness to
    surface matters
    */
    [Header( "Ground Interaction Forces" )]
    public float closestHeight;

    public float furthestHeight;
    public float closestForce;
    public float furthestForce;
    public float groundForceTweenVal;
    public float windAmountToTheSide; // pushes away from ground


    /*
    Ground stuff

    */

    [Header( "Ground Forces" )]
    public float groundPower = 1;

    public float groundOut       = 4;
    public float groundDampening = .95f;

    public float rotateTowardsTargetOnGround = 1;


    public float groundUpForce = 40;
    public float groundUpVal   = 10;


    [Space( 10 )]
    [Header( "Event Forces" )]
    [Space( 10 )]
    [Header( "Flap Info" )]
    public float flapToSide;

    public float flapPowerUp;
    public float flapPowerForward;


    [Header( "Bumper Forces" )]
    public float bumperForce;

    public float bumperTorqueForce;


    [Header( "Take Off" )]
    public float takeOffForwardForce = 10;

    public float takeOffUpForce = 10;


    /*


        Carrying Stuff

    */
    [Header( "Carrying Forces" )]
    public float carryingForceMultiplier;

    public float carryingDragMultiplier;


    /*

    Painted Wind Force

    */
    [Header( "Painted Wind Forces" )]
    public float paintedWindForceMultiplier = 10;


    /*
    SKIM
    */
    [Header( "Skim Forces" )]
    public float skimForceUp = 50;

    public float skimForceForward      = 50;
    public float skimImpulseMulitplier = 1;


    /*Boost*/
    [Header( "Boost Forces" )]
    public float boostMultiplier = 100;


    [Space( 10 )]
    /*

    Ocean stuff

    */
    [Header( "Ocean Forces" )]

    // 10 meters under will feel 10 force up;
    public float oceanForceMultiplier = 10; // add above water force too

    public float oceanVelocityForceMaxHeight; // max height, multiplication at 0 when wren at max height
    public float oceanVelocityForceMultiplier; // overall multiplier

    public float oceanMomentumForceMaxHeight; // max height, multiplication at 0 when wren at max height
    public float oceanMomentumForceMultiplier; // overall multiplier


    public float oceanNormalForceMaxHeight; // max height, multiplication at 0 when wren at max height
    public float oceanNormalForceMultiplier; // overall multiplier

    public float oceanNormalFlattener; // flattens normalForce so we move along the surface more

    public float oceanBoyancyForceMaxHeight; // max height, multiplication at full when wren at max height ( negative )
    public float oceanBoyancyForceMultiplier; // overall multiplier

    public float waveLiftForceMaxHeight  = 10;
    public float waveLiftForceMultiplier = 10;


    public float oceanToFlatOnExit = .3f;

    public float velocityReductionOnEnterWater = .3f;


    // DATA
    [Space( 30 )]
    [Header( "DATA" )]
    public bool onGround;

    public string     closestTag;
    public GameObject closestObject;


    /*

        Force Debug and references for other scripts!

    */


    //public string[] paramFiles;
    //public int paramID;
    //public int oParamID;

    public bool reset; //TODO : is this used anywhere?


    [Header( "Data" )]
    public float distToGround;

    public float   rawDistToGround;
    public Vector3 rawGroundPoint;
    public Vector3 groundPoint;
    public Vector3 groundNormal;
    public Vector3 groundDirection;
    public Vector3 vel;
    public Vector3 oVel;
    public Vector3 inertiaTensor;

    public Vector3 leftWingLiftForce;
    public Vector3 leftWingLiftForcePosition;
    public Vector3 rightWingLiftForce;
    public Vector3 rightWingLiftForcePosition;


    public Vector3 leftWingGravityForce;
    public Vector3 leftWingGravityForcePosition;
    public Vector3 rightWingGravityForce;
    public Vector3 rightWingGravityForcePosition;

    public Vector3 leftWingUpdraftForce;
    public Vector3 leftWingUpdraftForcePosition;
    public Vector3 rightWingUpdraftForce;
    public Vector3 rightWingUpdraftForcePosition;


    public Vector3 forwardForce;
    public Vector3 forwardForcePosition;

    public Vector3 groundBoostForce;
    public Vector3 groundBoostForcePosition;

    public Vector3 thrustForce;
    public Vector3 thrustForcePosition;

    public Vector3 upwardsRightingForce;
    public Vector3 upwardsRightingForcePosition;

    public Vector3 leftFlapForce;
    public Vector3 leftFlapForcePosition;

    public Vector3 rightFlapForce;
    public Vector3 rightFlapForcePosition;


    public Vector3 paintedWindForce;
    public Vector3 paintedWindForcePosition;

    public Vector3 oceanForce;
    public Vector3 oceanForcePosition;


    public Vector3 waveLiftForceL;
    public Vector3 waveLiftForcePositionL;

    public Vector3 waveLiftForceR;
    public Vector3 waveLiftForcePositionR;


    public Vector3 oceanVelocityForce; // Force that moves with velocity of ocean
    public Vector3 oceanMomentumForce; // Force that adds to wrenVelocity ( so we can move with waves better? )
    public Vector3 oceanNormalForce; // Force that gives us lift from the ocean
    public Vector3 oceanBoyancyForce; // Force that pushes us up from underwater

    public Vector3 maxUpRightingForce;
    public Vector3 maxUpRightingForcePosition;


    public Vector3 carryingForceL;
    public Vector3 carryingForcePositionL;


    public Vector3 carryingForceR;
    public Vector3 carryingForcePositionR;


    public float speed;


    public float tuckAmountL;
    public float tuckAmountR;

    public float bendValL;
    public float bendValR;

    public float twistValL;
    public float twistValR;

    public float angleToUp;

    // temp vectors for maths
    public Vector3 v1         = new();
    public Vector3 v2         = new();
    public Vector3 lookTarget = new();
    public float   oTwistR;
    public float   oTwistL;
    public float   oBendL;
    public float   oBendR;

    public bool oDLeft;
    public bool oDRight;
    public bool oDUp;

    public bool oTriangle;
    public bool oSquare;
    public bool oX;
    public bool oCircle;


    public Vector3 upP;
    public Vector3 upS;
    public Vector3 d;
    public float   flapVelL;
    public float   flapVelR;

    public float distToGroundVal;

    public int raycastDirections = 5;

    public float maxAngle;
    public float minAngle;


    /*

        TODO

    private float left3;
    private float right3;
    private float triangle;
    private float square;
    private float x;
    private float circle;
    */


    private void OnEnable()
    {


        v1 = new Vector3();
        v2 = new Vector3();


    }


    public void Reset()
    {


        velocityLimiter = maxSpeed * 10;

        // a reset ends any hover, so we aren't left frozen in place
        if ( hovering ) {
            ToggleHoverState();
        }

        rb.velocity = Vector3.zero;
        /* if (wren.beacon)
         {
             print("has beacon");
             rb.position = wren.beacon.nest.transform.position;
             transform.position = wren.beacon.nest.transform.position;//new Vector3( 0 ,2000, 0 );
         }
         else
         {*/

        //print("physics reset");
        //print(wren.startingPosition.position);
        rb.position = wren.startingPosition.position;
        transform.position = wren.startingPosition.position;
        //}
    }

    public void LocalReset()
    {

        Debug.LogWarning( "LOCAL RESET wont work in ether?" );
        rb.velocity = Vector3.zero;
        transform.position = new Vector3( transform.position.x , terrain.SampleHeight( transform.position ) + 100 ,
            transform.position.z ); // wren.beacon.position;//new Vector3( 0 ,2000, 0 );

        rb.position = transform.position;
    }


    public void ResetToOther( GameObject other )
    {
        var otherRb = other.GetComponent<Rigidbody>();

        if ( otherRb ) {
            rb.velocity = otherRb.velocity;
        } else {
            rb.velocity = Vector3.zero;
        }

        transform.position = other.transform.position;
        transform.rotation = other.transform.rotation;
    }


    public struct Force
    {
        public Vector3 force;
        public Vector3 position;

        public Force( Vector3 f , Vector3 p )
        {
            force = f;
            position = p;
        }
    }

    public List<Force>   allForces  = new();
    public List<Vector3> allTorques = new();

    // all of allForces added up , as of the last physics step ( slow time needs to know what's about to be added )
    [System.NonSerialized] public Vector3 forceThisStep;


    public void HitGround()
    {

        //rb.position = rb.position + Vector3.up * 10;
        onGround = true;
        //rb.angularVelocity *= .5f; //Vector3.zero;
        //rb.velocity *= .5f;//Vector3.zero;//0;
        // rb.velocity = -c.relativeVelocity;
    }


    public void HitGround( Collision c )
    {

        //        print("Hit");

        //rb.position = rb.position + Vector3.up * 10;
        onGround = true;
        //rb.angularVelocity *= .5f; //Vector3.zero;
        //rb.velocity = -c.relativeVelocity;// .5f;//Vector3.zero;//0;

    }

    public void TakeOff()
    {

        rb.isKinematic = false;
        onGround = false;
        AddForce( -groundDirection * takeOffUpForce );

        //Vector3.Cross( Vector3.Cross( -groundNormal , transform.forward ).normalized , -groundNormal ).normalized;
        AddForce( Vector3.Cross( Vector3.Cross( -groundNormal , transform.forward ).normalized , -groundNormal )
            .normalized * takeOffForwardForce );
    }

    public void TransportToPosition( Vector3 pos , Vector3 vel )
    {
        rb.velocity = vel;
        rb.position = pos;

        // need to set the transform position too so it updates automatically
        // instead of next rigidbody frame
        transform.position = pos;

    }

    public void TransportToTransform( Transform t , Vector3 vel )
    {
        rb.velocity = t.forward * vel.magnitude;
        rb.position = t.position;
        rb.rotation = t.rotation;

        // need to set the transform position too so it updates automatically
        // instead of next rigidbody frame
        transform.position = t.position;
        transform.rotation = t.rotation;

    }

    public void UpdatePhysics()
    {


        SetUp();


        if ( !onGround ) {


            // hovering : held in place (position frozen), but with hoverKeepsRotating the usual
            // flight forces still run against the air speed you had, so you can turn around
            if ( !hovering || hoverKeepsRotating ) {

                if ( hovering ) {
                    vel = transform.forward * hoverAirSpeed;
                    HoverTurn();
                } else {
                    UpdateVelocity();
                }

                BendAndTwist();
                Flap();
                RotationValues();

                GravityForces();

                LiftForces();

                GetGroundDistanceInfo();
                GroundUpdraft();

                GroundBoost();
                RightingForces();
                PaintedWindForce();
                HorizonRightingForces();
                BumperForces();
                OceanForces();

                LimitUpForces();

                CarryingForces();
                ApplyForces();
            } else {
                Hovering();
            }

        } else {

            GetGroundDistanceInfo();
            RotationValues();
            WhileOnGround();

        }


        ResolveForces();


    }


    public void SetUp()
    {

        oVel = vel;
        vel = rb.velocity;

        maxSpeed = Mathf.Lerp( noFeathersMaxSpeed , allFeathersMaxSpeed , wren.shards.bodyPercentage );

        // Keep the hard velocity ceiling in sync with the live maxSpeed.
        // It used to be set only in Reset() ( spawn / scene load ), so it froze
        // at whatever maxSpeed was at that instant: boosting or tuck-diving hit a
        // stale wall, and top speed varied depending on your feather count when
        // you arrived at a place. Recompute it every frame so the ceiling tracks.
        velocityLimiter = maxSpeed * 10;


        oTriangle = input.triangle > .5;
        oSquare = input.square > .5;
        oCircle = input.circle > .5;
        oX = input.ex > .5;


        v1 = new Vector3();
        v2 = new Vector3();

        // Grabs our Rigidbody
        if ( rb == null ) {
            rb = GetComponent<Rigidbody>();
        }


    }

    public void UpdateVelocity()
    {
        // Set our Rotation
        /*

            THIS IS THE LINE THAT SEEMS TO BE PREVENTING YAW,
            but comment it out and u will see the dangers

            if you crank up the twist force 2 you can start to see it working but it feels whack
            and not physically right to me...


        */


        var velT = vel;
        vel += transform.right * input.leftX * .001f * strafeVal * velT.magnitude;
        vel += transform.right * input.rightX * .001f * strafeVal * velT.magnitude;

        vel = vel.normalized * velT.magnitude;


        if ( vel.magnitude > maxSpeed ) {


            float tuckVal = input.left2 + input.right2;
            tuckVal /= 2;


            vel -= vel.normalized * (vel.magnitude - maxSpeed) * maxSpeedDamper *
                   (1 - tuckVal * tuckDampeningReduction);

        }

        // Only rights if we are NOT touching stuff
        float maxVal = Mathf.Max( new float[]
        {
            Mathf.Abs( input.leftY ) ,
            Mathf.Abs( input.leftX ) ,
            Mathf.Abs( input.rightY ) ,
            Mathf.Abs( input.rightX ) ,
            Mathf.Abs( input.left2 ) ,
            Mathf.Abs( input.right2 )
        } );


        if ( vel.magnitude > baseSpeed ) {
            vel -= vel.normalized * (vel.magnitude - baseSpeed) * baseSpeedDamper * Mathf.Pow( 1 - maxVal , 2 );
        }

        speed = vel.magnitude;

        if ( rb.isKinematic == false ) {
            rb.velocity = vel;
        }

        if ( vel.magnitude == 0 ) {
            vel = Vector3.forward * .00001f;
        }

        // transform.rotation =  Quaternion.LookRotation(vel, transform.up);//transform.up);//,.1f);

    }

    public virtual void BendAndTwist()
    {
        /*


     ______     _______    _          ______           __         _________             _________   _______   _________
    (  ___ \   (  ____ \  ( (    /|  (  __  \         /__\        \__   __/  |\     /|  \__   __/  (  ____ \  \__   __/
    | (   ) )  | (    \/  |  \  ( |  | (  \  )       ( \/ )          ) (     | )   ( |     ) (     | (    \/     ) (
    | (__/ /   | (__      |   \ | |  | |   ) |        \  /           | |     | | _ | |     | |     | (_____      | |
    |  __ (    |  __)     | (\ \) |  | |   | |        /  \/\         | |     | |( )| |     | |     (_____  )     | |
    | (  \ \   | (        | | \   |  | |   ) |       / /\  /         | |     | || || |     | |           ) |     | |
    | )___) )  | (____/\  | )  \  |  | (__/  )      (  \/  \         | |     | () () |  ___) (___  /\____) |     | |
    |/ \___/   (_______/  |/    )_)  (______/        \___/\/         )_(     (_______)  \_______/  \_______)     )_(




    */


        // inversion val;
        float inVal = invert ? -1 : 1;

        // Tilts our wings based on how much we pull back


        float big = input.left3; // ? 1 : 0;

        float fAngle = Mathf.Lerp( slowestTwistAngle , fastestTwistAngle , normalizedSpeed );

        float lr = input.leftY;

        if ( swapLR ) {
            lr = input.rightY;
        }

        float twistAngle = Mathf.Lerp( lr * fAngle * inVal , -90 , big );
        twistAngle = Mathf.Lerp( oTwistL , twistAngle , twistLerpSpeed );
        oTwistL = twistAngle;

        float bendAngle = Mathf.Lerp( slowestBendAngle , fastestBendAngle , normalizedSpeed );
        bendAngle = -input.leftX * bendAngle;
        bendAngle = Mathf.Lerp( oBendL , bendAngle , bendLerpSpeed );
        oBendL = bendAngle;

        twistValL = twistAngle;
        bendValL = bendAngle;

        leftWingPivot.localRotation = Quaternion.AngleAxis( twistAngle , Vector3.right ) *
                                      Quaternion.AngleAxis( bendAngle , Vector3.forward );


        lr = input.rightY;

        if ( swapLR ) {
            lr = input.leftY;
        }

        big = input.right3; // ? 1 : 0;
        twistAngle = Mathf.Lerp( lr * fAngle * inVal , -90 , big );
        twistAngle = Mathf.Lerp( oTwistR , twistAngle , twistLerpSpeed );
        oTwistR = twistAngle;


        bendAngle = Mathf.Lerp( slowestBendAngle , fastestBendAngle , normalizedSpeed );
        bendAngle = -input.rightX * bendAngle;
        bendAngle = Mathf.Lerp( oBendR , bendAngle , bendLerpSpeed );
        oBendR = bendAngle;


        twistValR = twistAngle;
        bendValR = bendAngle;

        rightWingPivot.localRotation = Quaternion.AngleAxis( twistAngle , Vector3.right ) *
                                       Quaternion.AngleAxis( bendAngle , Vector3.forward );


    }

    public virtual void Flap()
    {


        /*
         _______    _          _______    _______
        (  ____ \  ( \        (  ___  )  (  ____ )
        | (    \/  | (        | (   ) |  | (    )|
        | (__      | |        | (___) |  | (____)|
        |  __)     | |        |  ___  |  |  _____)
        | (        | |        | (   ) |  | (
        | )        | (____/\  | )   ( |  | )
        |/         (_______/  |/     \|  |/

        */
        flapVelL = tuckAmountL - input.left2;
        tuckAmountL = Mathf.Lerp( tuckAmountL , input.left2 , tuckLerpSpeed );
        leftFlapForce = Mathf.Clamp( -flapVelL , 0 , 1 ) *
                        (leftWing.up * flapPowerUp + leftWing.forward * flapPowerForward);
        leftFlapForcePosition = Vector3.Lerp( transform.position , leftWing.position , flapToSide );

        flapVelR = tuckAmountR - input.right2;
        tuckAmountR = Mathf.Lerp( tuckAmountR , input.right2 , tuckLerpSpeed );

        rightFlapForce = Mathf.Clamp( -flapVelR , 0 , 1 ) *
                         (rightWing.up * flapPowerUp + rightWing.forward * flapPowerForward);
        rightFlapForcePosition = Vector3.Lerp( transform.position , rightWing.position , flapToSide );


        // "Tucks" in our wings
        leftWingPivot.localScale = new Vector3( 3 - tuckAmountL * 2.8f , .2f , 1 );
        rightWingPivot.localScale = new Vector3( 3 - tuckAmountR * 2.8f , .2f , 1 );


    }

    public virtual void RotationValues()
    {

        /*

            First Rotation using tuck test
        */
        var t1 = new Vector3( .41f , .41f , .167f );
        var t2 = new Vector3( 10 , 10 , .1f );
        float totalTuckVal = (tuckAmountL + tuckAmountR) / 2;
        inertiaTensor = t1; //Vector3.Lerp( t1.normalized , t2.normalized, totalTuckVal);
        rb.inertiaTensor = inertiaTensor;

        rb.angularDrag = Mathf.Lerp( untuckedAngularDrag , tuckedAngularDrag , totalTuckVal );
        rb.drag = Mathf.Lerp( untuckedDrag , tuckedDrag , totalTuckVal );

    }

    public virtual void GravityForces()
    {

        /*

         _______    _______    _______              _________  _________
        (  ____ \  (  ____ )  (  ___  )  |\     /|  \__   __/  \__   __/  |\     /|
        | (    \/  | (    )|  | (   ) |  | )   ( |     ) (        ) (     ( \   / )
        | |        | (____)|  | (___) |  | |   | |     | |        | |      \ (_) /
        | | ____   |     __)  |  ___  |  ( (   ) )     | |        | |       \   /
        | | \_  )  | (\ (     | (   ) |   \ \_/ /      | |        | |        ) (
        | (___) |  | ) \ \__  | )   ( |    \   /    ___) (___     | |        | |
        (_______)  |/   \__/  |/     \|     \_/     \_______/     )_(        \_/


            Each wing has a down on it, ( the more tucked it is )
            the more force downwards there is...

        */
        float gForce;

        gForce = -(gravityForce * (1 - tuckAddToGravityVal + tuckAmountL * tuckAddToGravityVal));

        leftWingGravityForce = gForce * Vector3.up;
        leftWingGravityForcePosition = leftWing.position;

        gForce = -(gravityForce * (1 - tuckAddToGravityVal + tuckAmountR * tuckAddToGravityVal));
        rightWingGravityForce = gForce * Vector3.up;
        rightWingGravityForcePosition = rightWing.position;


    }


    public virtual void LiftForces()
    {
        /*


         _       _________ _______ _________             _______  _______  _______  _______  _______  _______
        ( \      \__   __/(  ____ \\__   __/            (  ____ \(  ___  )(  ____ )(  ____ \(  ____ \(  ____ \
        | (         ) (   | (    \/   ) (               | (    \/| (   ) || (    )|| (    \/| (    \/| (    \/
        | |         | |   | (__       | |               | (__    | |   | || (____)|| |      | (__    | (_____
        | |         | |   |  __)      | |               |  __)   | |   | ||     __)| |      |  __)   (_____  )
        | |         | |   | (         | |               | (      | |   | || (\ (   | |      | (            ) |
        | (____/\___) (___| )         | |               | )      | (___) || ) \ \__| (____/\| (____/\/\____) |
        (_______/\_______/|/          )_(               |/       (_______)|/   \__/(_______/(_______/\_______)




            each wing gets the dot product with itself and velocity,
            and adds a force in its up direction that is scaled by that
            matching value as well as the velocity.

            The 'location' that this force is added is scaled out
            from the center to the left wing position
            ( amount to the side bigger means that the force is closer to center
            which means more 'pitching' but less 'rolling' )

            ^
            | ^
            \ | ^
              \ |
                \


        */

        float match;
        float fToTheSide = Mathf.Lerp( slowestAmountToSide , fastestAmountToSide , normalizedSpeed );

        v1 = leftWing.up;
        match = -Vector3.Dot( leftWing.up , vel.normalized );
        v2 = Vector3.Lerp( transform.position , leftWing.position , fToTheSide );
        leftWingLiftForce = match * v1 * twistForceVal * vel.magnitude * (1 - tuckAmountL * tuckReduceLiftVal);
        leftWingLiftForcePosition = v2;


        v1 = rightWing.up;
        match = -Vector3.Dot( rightWing.up , vel.normalized );
        v2 = Vector3.Lerp( transform.position , rightWing.position , fToTheSide );
        rightWingLiftForce = match * v1 * twistForceVal * vel.magnitude * (1 - tuckAmountR * tuckReduceLiftVal);
        rightWingLiftForcePosition = v2;


        // Push our object forward constantly
        // this is the 'thrust' and in general should feel
        // like pretty much nothing to me 
        // ( though maybe it wou make it more interesting )

        // add corrector for when you are pulling back, to make it so that you dont get 'stuck' just trying to fly up
        // float extraCorrector = 1 + Mathf.Clamp01(-input.leftY) * pushingBackThrustForceCorrector + Mathf.Clamp01(-input.rightY) * pushingBackThrustForceCorrector;
        float extraCorrector = 1 + Mathf.Clamp01( -input.leftY ) * pushingBackThrustForceCorrector +
                               Mathf.Clamp01( -input.rightY ) * pushingBackThrustForceCorrector;

        thrustForce = transform.forward * thrustForceMultiplier *
                      (1 + input.right2 * forwardExtraBoostOnTuck + input.left2 * forwardExtraBoostOnTuck) *
                      extraCorrector;


        thrustForcePosition = transform.position;


        // This is where the 'yaw' should go
        // but as you can see it pretty much does nothing
        //AddForce( transform.right * controller.leftX * twistForce2 , transform.position + transform.forward );
        //AddForce( transform.right * controller.rightX * twistForce2 , transform.position + transform.forward );


        // dont add if going straight up
        // dont add if not twisting 


        var wingDif = rightWing.position - leftWing.position;
        var wingDifUp = Vector3.Cross( wingDif , transform.forward );

        float wingDifMatch = Mathf.Pow( Mathf.Abs( Vector3.Dot( Vector3.up , wingDif.normalized ) ) , 2 );
        float forwardMatch = 1 - Mathf.Abs( Vector3.Dot( Vector3.up , transform.forward ) );

        forwardMatch = 1;

        var fForce = -wingDifUp.normalized * straightLiftForce * wingDifMatch * forwardMatch;

        // dont take up into account
        fForce = Vector3.Scale( fForce , Vector3.forward + Vector3.right );

        AddForce( fForce );
    }


    public Vector3 straightDownIntersectionPosition;
    public Vector3 straightDownIntersectionNormal;
    public float   straightDownDistance;


    public virtual void GetGroundDistanceInfo()
    {
        /*

     _______    _______    _______               _          ______           ______    _________   _______   _________   _______    _          _______    _______
    (  ____ \  (  ____ )  (  ___  )  |\     /|  ( (    /|  (  __  \         (  __  \   \__   __/  (  ____ \  \__   __/  (  ___  )  ( (    /|  (  ____ \  (  ____ \
    | (    \/  | (    )|  | (   ) |  | )   ( |  |  \  ( |  | (  \  )        | (  \  )     ) (     | (    \/     ) (     | (   ) |  |  \  ( |  | (    \/  | (    \/
    | |        | (____)|  | |   | |  | |   | |  |   \ | |  | |   ) |        | |   ) |     | |     | (_____      | |     | (___) |  |   \ | |  | |        | (__
    | | ____   |     __)  | |   | |  | |   | |  | (\ \) |  | |   | |        | |   | |     | |     (_____  )     | |     |  ___  |  | (\ \) |  | |        |  __)
    | | \_  )  | (\ (     | |   | |  | |   | |  | | \   |  | |   ) |        | |   ) |     | |           ) |     | |     | (   ) |  | | \   |  | |        | (
    | (___) |  | ) \ \__  | (___) |  | (___) |  | )  \  |  | (__/  )        | (__/  )  ___) (___  /\____) |     | |     | )   ( |  | )  \  |  | (____/\  | (____/\
    (_______)  |/   \__/  (_______)  (_______)  |/    )_)  (______/         (______/   \_______/  \_______)     )_(     |/     \|  |/    )_)  (_______/  (_______/

    */


        float tmpDist;
        Vector3 tmpDir;
        Vector3 tmpNorm;
        Vector3 tmpPos;
        string tmpTag;
        GameObject tmpGO;

        // Vector3 closestDirection;

        tmpNorm = Vector3.up;
        tmpDir = -Vector3.up;
        tmpPos = Vector3.one * -1000;
        tmpTag = "Untagged";
        tmpGO = gameObject;


        RaycastHit hit;

        tmpDist = 1000000;

        if ( Physics.Raycast( transform.position , -Vector3.up , out hit ) ) {
            tmpDist = hit.distance;
            tmpNorm = hit.normal;
            tmpDir = -Vector3.up;
        }

        straightDownDistance = tmpDist;
        straightDownIntersectionNormal = tmpNorm;
        straightDownIntersectionPosition = transform.position + tmpDir * tmpDist;

        bool hitVal = false;
        var ray = new Ray();


        for ( int i = 0; i < raycastDirections; i++ ) {
            for ( int j = 0; j < raycastDirections; j++ ) {

                float a1 = (float)i / raycastDirections;
                float a2 = (float)j / raycastDirections;

                a2 *= Mathf.PI * 2;
                a1 *= Mathf.PI * 2;


                var dir = SphericalToCartesian( a1 , a2 ).normalized;


                //    if( i == 5  && j == 5){ print( dir );}

                ray.origin = transform.position;
                ray.direction = dir;

                //terrainCollider.Raycast....
                if ( Physics.Raycast( ray , out hit , 500 ) ) {

                    //debugger.SetLine( i + 2 + j * 10 , transform.position , transform.position + dir * hit.distance );

                    hitVal = true;

                    if ( hit.distance < tmpDist ) {
                        tmpDist = hit.distance;
                        tmpNorm = hit.normal;
                        tmpDir = dir;
                        tmpPos = hit.point;
                        tmpTag = hit.transform.tag;
                        tmpGO = hit.transform.gameObject;
                    }


                } else {
                    //debugger.SetLine( i + 2 + j * 10 , transform.position , transform.position  );
                }

            }
        }


        // if we haven't hit anything assign defaults

        if ( !hitVal ) {
            tmpDist = 3000;
            tmpNorm = Vector3.up;
            tmpDir = -Vector3.up;
            tmpPos = Vector3.one * -1000;
            tmpTag = "Untagged";
            tmpGO = gameObject;
        }


        rawDistToGround = tmpDist;
        rawGroundPoint = tmpPos;


        closestTag = tmpTag;
        closestObject = tmpGO;


        // we smooth our values to make the transition between areas less jarring
        distToGround = Mathf.Lerp( distToGround , tmpDist , groundForceTweenVal );
        groundNormal = Vector3.Lerp( groundNormal , tmpNorm , groundForceTweenVal );
        groundDirection = Vector3.Lerp( groundDirection , tmpDir , groundForceTweenVal );
        groundPoint = Vector3.Lerp( groundPoint , tmpPos , groundForceTweenVal );


        // Originally was making it so that you can be
        // further away from cliff sides before you hit the updraft
        // but it felt a bit too bananas
        float fFurthestHeight = furthestHeight * 10 * (1.1f - Vector3.Dot( Vector3.up , groundNormal ));

        fFurthestHeight = furthestHeight;

        // This is getting our smooth step from the closest and furthest heights
        distToGroundVal = (distToGround - closestHeight) / (fFurthestHeight - closestHeight);
        distToGroundVal = Mathf.Clamp( distToGroundVal , 0 , 1 );
        distToGroundVal = distToGroundVal * distToGroundVal * (3 - 2 * distToGroundVal);
        distToGroundVal = (furthestForce + closestForce - furthestForce) * (1 - distToGroundVal);

        // Making it so that there is more upwards force the more vertical
        // the slope you are next to is
        distToGroundVal *= (3 - 2 * Vector3.Dot( Vector3.up , groundNormal )) / 3;


    }

    public virtual void GroundUpdraft()
    {

        /*
            For each wing:

            See if the up force would cause lift or not
            ( when our wings are tucked will be none )

            lying about the direction, calling it up instead of in wing normal

            ^|
           ^!|
          ^!!|
         ^!!!|
        ^!!!!|

        */

        // Making ti so that it pushes away from whatever direciton the ground is in

        leftWingUpdraftForce = -groundDirection * Mathf.Abs( Vector3.Dot( leftWing.up , Vector3.up ) ) *
                               distToGroundVal * (1 - tuckAmountL * tuckReduceUpdraftVal);
        leftWingUpdraftForcePosition = Vector3.Lerp( transform.position , leftWing.position , windAmountToTheSide );

        rightWingUpdraftForce = -groundDirection * Mathf.Abs( Vector3.Dot( rightWing.up , Vector3.up ) ) *
                                distToGroundVal * (1 - tuckAmountR * tuckReduceUpdraftVal);
        rightWingUpdraftForcePosition = Vector3.Lerp( transform.position , rightWing.position , windAmountToTheSide );
    }

    public virtual void GroundBoost()
    {
        /*

        closer ground faster forwards force
        (its a lie)

        ->
        -->
        ----->
        --------->
        ___________________

    */

        // Forward push as well!
        // if you are close enough to the surface!
        groundBoostForce = transform.forward * distToGroundVal * .01f * closeForwardBoostVal;
        groundBoostForcePosition = transform.position;
        AddForce( groundBoostForce , groundBoostForcePosition );

    }


    // Do we make it so that it dies the further away we are?
    public virtual void PaintedWindForce()
    {


        paintedWindForce = Vector3.zero;

        if ( God.islandData != null ) {

            // the ground's pushes as hard as Painted Wind Force Multiplier , the layers in the air as hard as their own Push
            var wind = God.islandData.GetWindPower( transform.position , out float fromGround );
            float push = God.islandData.windLayers != null ? God.islandData.windLayers.push : paintedWindForceMultiplier;
            paintedWindForce = wind * Mathf.Lerp( push , paintedWindForceMultiplier , fromGround );
            paintedWindForcePosition = transform.position;

        }


    }

    public virtual void RightingForces()
    {
        /*


         _______   _________   _______              _________  _________   _          _______          _______    _______    _______    _______    _______    _______
        (  ____ )  \__   __/  (  ____ \  |\     /|  \__   __/  \__   __/  ( (    /|  (  ____ \        (  ____ \  (  ___  )  (  ____ )  (  ____ \  (  ____ \  (  ____ \
        | (    )|     ) (     | (    \/  | )   ( |     ) (        ) (     |  \  ( |  | (    \/        | (    \/  | (   ) |  | (    )|  | (    \/  | (    \/  | (    \/
        | (____)|     | |     | |        | (___) |     | |        | |     |   \ | |  | |              | (__      | |   | |  | (____)|  | |        | (__      | (_____
        |     __)     | |     | | ____   |  ___  |     | |        | |     | (\ \) |  | | ____         |  __)     | |   | |  |     __)  | |        |  __)     (_____  )
        | (\ (        | |     | | \_  )  | (   ) |     | |        | |     | | \   |  | | \_  )        | (        | |   | |  | (\ (     | |        | (              ) |
        | ) \ \__  ___) (___  | (___) |  | )   ( |     | |     ___) (___  | )  \  |  | (___) |        | )        | (___) |  | ) \ \__  | (____/\  | (____/\  /\____) |
        |/   \__/  \_______/  (_______)  |/     \|     )_(     \_______/  |/    )_)  (_______)        |/         (_______)  |/   \__/  (_______/  (_______/  \_______)



        -->|<--
           |
           |



        */

        // Righting Force by
        // pushing towrds the desired normal!
        upP = transform.up;


        // Desired up value
        upS = Vector3.Cross( Vector3.Cross( vel.normalized , Vector3.up ).normalized , vel.normalized );
        d = upP - upS;


        // Only rights if we are NOT touching stuff
        float maxVal = Mathf.Max( new float[]
        {
            //Mathf.Abs(controller.leftY) , 
            //Mathf.Abs(controller.leftX) , 
            //Mathf.Abs(controller.rightY) , 
            //Mathf.Abs(controller.rightX) , 
            Mathf.Abs( input.left2 ) ,
            Mathf.Abs( input.right2 )
        } );


        float forceFactor = Mathf.Pow( 1 - Mathf.Pow( Vector3.Dot( vel.normalized , Vector3.up ) , 2 ) , 2 );

        //print( forceFactor );


        upwardsRightingForce = forceFactor * d * rightingForce * (1 - maxVal * rightingDependentOnNotTouchingVal);

        /*
        float multi = 0;
        if( Mathf.Abs(angleToUp) > rightingForceAngleApplication ){
            multi = Mathf.Abs(angleToUp)-rightingForceAngleApplication;
            multi /= 90;
        }

        // upwardsRightingForce = -transform.right*multi * .1f * angleToUp * rightingForce;// * (1-maxVal*rightingDependentOnNotTouchingVal);
        */
        upwardsRightingForcePosition = transform.position + transform.up;


    }


    public Vector3 horizonRightingForce;
    public Vector3 horizonRightingForcePosition;

    public virtual void HorizonRightingForces()
    {


        // Only rights if we are NOT touching stuff
        float maxVal = Mathf.Max( new float[]
        {
            Mathf.Abs( input.leftY ) ,
            Mathf.Abs( input.leftX ) ,
            Mathf.Abs( input.rightY ) ,
            Mathf.Abs( input.rightX ) ,
            Mathf.Abs( input.left2 ) ,
            Mathf.Abs( input.right2 )
        } );


        float forceFactor = Mathf.Pow( 1 - Mathf.Pow( Vector3.Dot( vel.normalized , Vector3.forward ) , 2 ) , 2 );

        //print( forceFactor );


        horizonRightingForce = Vector3.up * -vel.normalized.y * horizonRightingForceVal *
                               (1 - maxVal * rightingDependentOnNotTouchingVal);
        horizonRightingForcePosition = transform.position + transform.forward;

    }


    public Vector3 bumperApplicationForceL;
    public Vector3 bumperApplicationForceR;


    public Vector3 bumperApplicationPositionL;
    public Vector3 bumperApplicationPositionR;


    public float oLeft1;
    public float oRight1;


    /*

    Foot out forces;


    */


    public virtual void BumperForces()
    {


        float velLeft1 = input.left1 - oLeft1;
        float velRight1 = input.right1 - oRight1;

        velLeft1 = Mathf.Clamp( velLeft1 , 0 , 1 );
        velRight1 = Mathf.Clamp( velRight1 , 0 , 1 );


        // bumperApplicationForceL = transform.right * velLeft1 * bumperForce * -1;
        // bumperApplicationForceR = transform.right * velRight1 * bumperForce * 1;

        // bumperApplicationForceL = Vector3.Scale(bumperApplicationForceL, Vector3.right + Vector3.forward);
        //bumperApplicationForceR = Vector3.Scale(bumperApplicationForceR, Vector3.right + Vector3.forward);


        // rb.AddTorque(transform.forward * velLeft1 * bumperTorqueForce * -1);
        //rb.AddTorque(transform.forward * velRight1 * bumperTorqueForce * 1);


        /*bumperApplicationForceL = -vel * bumperForce * input.left1;
        bumperApplicationForceR = -vel * bumperForce * input.right1;

        bumperApplicationPositionL = transform.position - Vector3.right * 2 - Vector3.up;
        bumperApplicationPositionR = transform.position + Vector3.right * 2 - Vector3.up;
*/

        bumperApplicationForceL =
            (-transform.right * vel.magnitude * .02f - Vector3.up * .2f) * bumperForce * input.left1;
        bumperApplicationForceR =
            (transform.right * vel.magnitude * .02f - Vector3.up * .2f) * bumperForce * input.right1;

        bumperApplicationForceL += velLeft1 * bumperTorqueForce * transform.up;
        bumperApplicationForceR += velRight1 * bumperTorqueForce * transform.up;

        bumperApplicationPositionL = transform.position + transform.forward * 2 - transform.right * 1.5f;
        bumperApplicationPositionR = transform.position + transform.forward * 2 + transform.right * 1.5f;


        // bumperApplicationForceL = Vector3.zero;
        // bumperApplicationForceR = Vector3.zero;

        //bumperApplicationPositionL = Vector3.zero;
        //bumperApplicationPositionR = Vector3.zero;


        //bumperApplicationForceL = Vector3.Scale(bumperApplicationForceL, Vector3.up);
        //bumperApplicationForceR = Vector3.Scale(bumperApplicationForceR, Vector3.up);

        oLeft1 = input.left1;
        oRight1 = input.right1;


    }


    /*

        Carrying Forces

    */

    public void CarryingForces()
    {

        var c = wren.carrying.CarriedItems;
        var f = wren.carrying.FeetCarriedItems;


        int totalCarriedLeft = 0;
        int totalCarriedRight = 0;

        for ( int i = 0; i < c.Count; i++ ) {

            if ( f[i] == 0 ) {
                totalCarriedLeft++;
            }

            if ( f[i] == 1 ) {
                totalCarriedRight++;
            }


        }

        if ( totalCarriedLeft > 0 ) {

            carryingForceL = Vector3.down * totalCarriedLeft * carryingForceMultiplier;
            carryingForcePositionL = transform.position - transform.right * 2;

        } else {
            carryingForceL = Vector3.zero;
        }


        if ( totalCarriedRight > 0 ) {

            carryingForceR = Vector3.down * totalCarriedRight * carryingForceMultiplier;
            carryingForcePositionR = transform.position + transform.right * 2;

        } else {
            carryingForceR = Vector3.zero;
        }


    }


    /*


    ____       ____    _____     ____        __      _      _________     ____     ______       ____    _____    _____
    / __ \     / ___)  / ___/    (    )      /  \    / )    (_   _____)   / __ \   (   __ \     / ___)  / ___/   / ____\
    / /  \ \   / /     ( (__      / /\ \     / /\ \  / /       ) (___     / /  \ \   ) (__) )   / /     ( (__    ( (___
    ( ()  () ) ( (       ) __)    ( (__) )    ) ) ) ) ) )      (   ___)   ( ()  () ) (    __/   ( (       ) __)    \___ \
    ( ()  () ) ( (      ( (        )    (    ( ( ( ( ( (        ) (       ( ()  () )  ) \ \  _  ( (      ( (           ) )
    \ \__/ /   \ \___   \ \___   /  /\  \   / /  \ \/ /       (   )       \ \__/ /  ( ( \ \_))  \ \___   \ \___   ___/ /
    \____/     \____)   \____\ /__(  )__\ (_/    \__/         \_/         \____/    )_) \__/    \____)   \____\ /____/

    */


    public void OceanForces()
    {

        oceanForce = Vector3.zero;

        var o = God.oceanInfo;

        // surfing , and popping out of the water faster ( untick On there to get the old forces below )
        if ( o.surf != null && o.surf.on ) {
            oceanForce = o.surf.Forces( this , o );
            oceanForcePosition = rb.worldCenterOfMass;
            waveLiftForceL = waveLiftForceR = Vector3.zero;
            return;
        }


        if ( o.distanceToSurface < oceanVelocityForceMaxHeight && o.distanceToSurface > 0 ) {
            float n = o.distanceToSurface / oceanVelocityForceMaxHeight;
            n = 1 - n;

            n *= n;

            oceanVelocityForce = o.waterSurfaceVel * oceanVelocityForceMultiplier * n;
            oceanVelocityForce.y = 0;

            oceanForce += oceanVelocityForce;
        }


        if ( o.distanceToSurface < oceanMomentumForceMaxHeight && o.distanceToSurface > 0 ) {
            float n = o.distanceToSurface / oceanMomentumForceMaxHeight;
            n = 1 - n;

            n *= n;

            oceanMomentumForce = vel * oceanMomentumForceMultiplier * n;

            oceanForce += oceanMomentumForce;
        }


        if ( o.distanceToSurface < oceanNormalForceMaxHeight && o.distanceToSurface > 0 ) {
            float n = o.distanceToSurface / oceanNormalForceMaxHeight;
            n = 1 - n;

            n *= n;

            oceanNormalForce = o.normal * oceanNormalForceMultiplier * n;

            oceanNormalForce = Vector3.Scale( oceanNormalForce , Vector3.right + Vector3.forward );

            oceanForce += oceanNormalForce;
        }

        if ( o.distanceToSurface < 0 ) {
            float n = -o.distanceToSurface / oceanBoyancyForceMaxHeight;

            oceanBoyancyForce = Vector3.up * oceanBoyancyForceMultiplier * n;
            oceanForce += oceanBoyancyForce;


            // dampen it too?
            oceanForce += vel * -.5f;


        }


        if ( o.waterJustHit == true ) {
            //print("WATER HIT");
            oceanForce = -vel * velocityReductionOnEnterWater * 1;
            // vel = Vector3.zero;
            //print("waterhit");

        }

        if ( o.waterJustLeft == true ) {
            //print("WATER LEFT");

            vel.y *= oceanToFlatOnExit;
            oceanForce = Vector3.Scale( vel , new Vector3( 1 , oceanToFlatOnExit , 1 ) );
            //            print("waterLeft");

        }


        //        print(oceanForce);
        oceanForcePosition = transform.position;


        waveLiftForceL = Vector3.zero;
        waveLiftForceR = Vector3.zero;
        waveLiftForcePositionL = leftWing.position;
        waveLiftForcePositionR = rightWing.position;


        if ( o.leftWingDistanceToSurface < waveLiftForceMaxHeight ) {

            float n = o.leftWingDistanceToSurface / waveLiftForceMaxHeight;
            n = 1 - n;
            n *= n;

            float match = Vector3.Dot( o.leftWingNormal , leftWing.up );
            float match2 = Vector3.Dot( o.leftWingNormal , Vector3.up );

            match2 = Mathf.Clamp( match2 , 0 , 1 );
            match2 = 1 - match2;
            waveLiftForceL = o.leftWingNormal * waveLiftForceMultiplier * n * match * match2;

        }


        if ( o.rightWingDistanceToSurface < waveLiftForceMaxHeight ) {

            float n = o.rightWingDistanceToSurface / waveLiftForceMaxHeight;
            n = 1 - n;
            n *= n;

            float match = Vector3.Dot( o.rightWingNormal , rightWing.up );

            float match2 = Vector3.Dot( o.rightWingNormal , Vector3.up );

            match2 = Mathf.Clamp( match2 , 0 , 1 );
            match2 = 1 - match2;
            waveLiftForceR = o.rightWingNormal * waveLiftForceMultiplier * n * match * match2;

        }

        //  oceanForce = Vector3.zero;
        // oceanForcePosition = transform.position;


        /*
                        SampleHeightHelper sampleHeightHelper = new SampleHeightHelper();

                        float distanceToSurface;
                        float height;
                        Vector3 normal;
                        Vector3 displacement;
                        Vector3 waterSurfaceVel;

                        sampleHeightHelper.Init(transform.position, 1);
                        sampleHeightHelper.Sample(out displacement, out normal, out waterSurfaceVel);
                        height = OceanRenderer.Instance.SeaLevel + displacement.y;
                        distanceToSurface = God.wren.transform.position.y - height;

                        print(displacement.y);
                        transform.position = new Vector3(transform.position.x, height, transform.position.z);

        */

        /*
                // Assume a primitive like a sphere or box.
                var r = transform.lossyScale.magnitude;
                _sampleHeightHelper.Init(transform.position, 2f * r, true);

                // _sampleHeightHelper.Init(transform.position, _boatWidth, true);
                var height = OceanRenderer.Instance.SeaLevel;

                // print(height);

                //   _sampleHeightHelper.Sample(out Vector3 disp, out var normal, out var waterSurfaceVel);

                if (_sampleHeightHelper.Sample(out Vector3 disp, out var normal, out var waterSurfaceVel))
                {
                    height += disp.y;

                    oceanForcePosition = transform.position;
                    oceanForce = Vector3.Scale(normal * oceanForceMultiplier, new Vector3(1, 0, 1));

                    // closer to the

                    print("normal: " + normal);
                    print("displacement :" + disp);
                    print("waterSurfaceVel: " + waterSurfaceVel);

                }
        */

        //  oceanForce = Vector3.zero;

    }


    public void LimitUpForces()
    {

        if ( Vector3.Dot( vel.normalized , Vector3.up ) > maxUpAngle ) {
            // will this cause a bug if we are flipped over flying up?
            maxUpRightingForce = -transform.up * maxUpAngleForceRightingMultiplier;
            maxUpRightingForcePosition = transform.position + transform.forward;

        } else if ( Vector3.Dot( vel.normalized , Vector3.up ) < -maxUpAngle ) {
            maxUpRightingForce = transform.up * maxUpAngleForceRightingMultiplier;
            maxUpRightingForcePosition = transform.position + transform.forward;
        } else {
            maxUpRightingForce = Vector3.zero;
        }

    }


    public void Skim( Collision c )
    {

        AddForce( c.impulse.normalized * c.impulse.magnitude * skimImpulseMulitplier );

        AddForce( rb.velocity.normalized * skimForceForward + c.contacts[0].normal * skimForceUp );

    }


    public void Boost()
    {
        AddForce( transform.forward * boostMultiplier );
    }


    public void OnEnterWater()
    {
        print( "ENTER WATER" );
    }

    public void OnExitWater()
    {
        print( "EXIT WATER" );
    }


    private void ApplyForces()
    {

        AddForce( leftFlapForce , leftFlapForcePosition );
        AddForce( rightFlapForce , rightFlapForcePosition );
        AddForce( leftWingGravityForce , leftWingGravityForcePosition );
        AddForce( rightWingGravityForce , rightWingGravityForcePosition );
        AddForce( leftWingLiftForce , leftWingLiftForcePosition );
        AddForce( rightWingLiftForce , rightWingLiftForcePosition );
        AddForce( thrustForce , thrustForcePosition );
        AddForce( leftWingUpdraftForce , leftWingUpdraftForcePosition );
        AddForce( rightWingUpdraftForce , rightWingUpdraftForcePosition );
        AddForce( groundBoostForce , groundBoostForcePosition );
        AddForce( upwardsRightingForce , upwardsRightingForcePosition );
        AddForce( horizonRightingForce , horizonRightingForcePosition );
        AddForce( paintedWindForce , paintedWindForcePosition );
        AddForce( bumperApplicationForceL , bumperApplicationPositionL );
        AddForce( bumperApplicationForceR , bumperApplicationPositionR );
        AddForce( carryingForceL , carryingForcePositionL );
        AddForce( carryingForceR , carryingForcePositionR );

        AddForce( oceanForce , oceanForcePosition );

        AddForce( waveLiftForceL , waveLiftForcePositionL );
        AddForce( waveLiftForceR , waveLiftForcePositionR );

        AddForce( maxUpRightingForce , maxUpRightingForcePosition );


        // add a force here that has to do with the direction of the light


        // Straightens out!
        v1 = Vector3.Cross( rb.velocity , transform.forward );
        AddTorque( v1 * velMatchMultiplier );


        float pitch = Mathf.Clamp( transform.localEulerAngles.x , -90 , 90 );
        float yaw = transform.localEulerAngles.y;
        float roll = transform.localEulerAngles.z;

        //        print(pitch + " " + yaw + " " + roll);


        // transform.localRotation = Quaternion.Euler(pitch, yaw, roll);

        // transform.rotation =  Quaternion.LookRotation(vel, transform.up);//transform.up);//,.1f);
    }


    /*


       _____   _____     ____    _    _   _   _   _____
      / ____| |  __ \   / __ \  | |  | | | \ | | |  __ \
     | |  __  | |__) | | |  | | | |  | | |  \| | | |  | |
     | | |_ | |  _  /  | |  | | | |  | | | . ` | | |  | |
     | |__| | | | \ \  | |__| | | |__| | | |\  | | |__| |
      \_____| |_|  \_\  \____/   \____/  |_| \_| |_____/




    */

    public bool doBasicGroundControls;

    public void WhileOnGround()
    {


        if ( doBasicGroundControls ) {
            DoBasicGroundControlForces();

        } else {


            var forward = new Vector3( transform.forward.x , 0 , transform.forward.z ).normalized;

            if ( forward == Vector3.zero ) {
                forward = Vector3.ProjectOnPlane( -Mathf.Sign( transform.forward.y ) * transform.up , Vector3.up ).normalized; // nose straight down ( or up )
            }

            // ( MoveRotation : setting the transform itself would stop it being smooth between steps )
            rb.MoveRotation( Quaternion.LookRotation( forward , Vector3.up ) );

            var right = Vector3.Cross( Vector3.up , forward );

            if ( wren.state.inInterface == false ) {
                AddForce( forward * input.rightY * groundPower , transform.position + right * groundOut );
                AddForce( right * input.rightX * groundPower , transform.position + right * groundOut );
                AddForce( forward * input.leftY * groundPower , transform.position - right * groundOut );
                AddForce( right * input.leftX * groundPower , transform.position - right * groundOut );
            }


            var targetPos = wren.GroundIntersection( rb.position ) + Vector3.up * groundUpVal;

            // smoothly change value as close to target so doesn't bob as hard
            float val = (targetPos - rb.position).magnitude;
            val = Mathf.Clamp( val , 0 , 1 );

            AddForce( (targetPos - rb.position).normalized * val * groundUpForce );


            if ( wren.cameraWork.objectTargeted != null ) {
                v1 = Vector3.Cross( (transform.position - wren.cameraWork.objectTargeted.position).normalized ,
                    forward );
                rb.AddTorque( v1 * rotateTowardsTargetOnGround );
            }


            if ( rb.isKinematic == false ) {
                rb.velocity *= groundDampening;
            }

            //print( Vector3.Dot(groundDirection.normalized,Vector3.up));


            //print( distToGround );
            // print( groundDirection );


            /*
                    Vector3 targetPos = rb.position;
                if( wren.state.inInterface == false ){

                    targetPos += transform.forward * input.leftY * .3f;
                    targetPos += transform.right * input.leftX * .3f;
                }

                    rb.velocity *= .95f;

                    targetPos = wren.GroundIntersection(targetPos) + Vector3.up * 10;

                    AddForce( (targetPos-rb.position) * 100 );

                    AddForce(Vector3.up * -90);

                    if( wren.state.inInterface == false ){
                        transform.LookAt( transform.position + transform.forward + transform.right * input.rightX * .02f + transform.up * input.rightY * .02f - transform.up * .01f * Vector3.Dot( transform.forward , Vector3.up ) ,new Vector3(0,1,0));
                    }

                    */
            //}

        }


    }


    public float basicGroundLookControls_lookSpeed;
    public float basicGroundLookControls_moveSpeed;

    public void DoBasicGroundControlForces()
    {


        if ( wren.state.inInterface == false ) {
            var torque = new Vector3( 0 , input.rightX * basicGroundLookControls_lookSpeed , 0f );


            AddTorque( torque );
            // rb.AddTorque(transform.right * input.rightY * basicGroundLookControls_lookSpeed);
            //rb.AddTorque(transform.up * input.rightX * basicGroundLookControls_lookSpeed);
            // AddForce(transform.forward * input.rightY * groundPower, transform.position + transform.right * groundOut);
            //AddForce(transform.right * input.rightX * groundPower, transform.position + transform.right * groundOut);
            //AddForce(transform.forward * input.leftY * groundPower, transform.position - transform.right * groundOut);
            //AddForce(transform.right * input.leftX * groundPower, transform.position - transform.right * groundOut);
        }


    }

    public void Boost( float boostVal )
    {
        AddForce( rb.velocity * boostVal );
    }

    public bool hovering;

    [Tooltip( "Hover stops you in place, but your wings still turn you (off : frozen completely)" )]
    public bool hoverKeepsRotating = true;

    [Tooltip( "The wings act as if the air is still rushing past at least this fast while hovering" )]
    public float minHoverAirSpeed = 20;

    [Tooltip( "Leaving hover launches you the way you're facing, at the speed you came in" )]
    public bool hoverRelaunch = true;

    [Tooltip( "Hover : how fast the sticks (left / right) turn you around, degrees per second" )]
    public float hoverTurnSpeed = 90;

    [Tooltip( "Hover : how quickly the turn speeds up / settles (higher = snappier)" )]
    public float hoverTurnResponse = 6;

    // the wing forces tip and roll you, but barely yaw : so while hovering, the sticks' left / right
    // also spin you around the world up axis (a torque toward a target turn speed, still physics)
    void HoverTurn()
    {
        float turn = Mathf.Clamp( input.leftX + input.rightX , -1 , 1 );
        float targetYaw = turn * hoverTurnSpeed * Mathf.Deg2Rad;
        float currentYaw = Vector3.Dot( rb.angularVelocity , Vector3.up );

        rb.AddTorque( Vector3.up * (targetYaw - currentYaw) * hoverTurnResponse , ForceMode.Acceleration );
    }

    // the speed we came into the hover at : the wings feel this much air while we turn
    public float hoverAirSpeed;

    public void ToggleHoverState()
    {
        hovering = !hovering;

        if ( hovering ) {
            hoverAirSpeed = Mathf.Max( rb.velocity.magnitude , minHoverAirSpeed );
            rb.velocity = Vector3.zero;
            rb.constraints |= RigidbodyConstraints.FreezePosition;
        } else {
            rb.constraints &= ~RigidbodyConstraints.FreezePosition;

            if ( hoverRelaunch ) {
                rb.velocity = transform.forward * hoverAirSpeed;
            }
        }
    }

    public void Hovering()
    {
        vel = Vector3.zero;
        rb.velocity = Vector3.zero;
    }


    /*


                _______    _          _______    _______    _______    _______
    |\     /|  (  ____ \  ( \        (  ____ )  (  ____ \  (  ____ )  (  ____ \
    | )   ( |  | (    \/  | (        | (    )|  | (    \/  | (    )|  | (    \/
    | (___) |  | (__      | |        | (____)|  | (__      | (____)|  | (_____
    |  ___  |  |  __)     | |        |  _____)  |  __)     |     __)  (_____  )
    | (   ) |  | (        | |        | (        | (        | (\ (           ) |
    | )   ( |  | (____/\  | (____/\  | )        | (____/\  | ) \ \__  /\____) |
    |/     \|  (_______/  (_______/  |/         (_______/  |/   \__/  \_______)



    */
    public Vector3 PolarToCartesian( float x , float y )
    {

        //an origin vector, representing lat,lon of 0,0. 

        var origin = Vector3.forward; //(0,0,1);
        //build a quaternion using euler angles for lat,lon
        var rotation = Quaternion.Euler( x , y , 0 );
        //transform our reference vector by the rotation. Easy-peasy!
        var point = rotation * origin;

        return point;
    }

    public float SignedAngleBetween( Vector3 a , Vector3 b , Vector3 n )
    {
        // angle in [0,180]
        float angle = Vector3.Angle( a , b );
        float sign = Mathf.Sign( Vector3.Dot( n , Vector3.Cross( a , b ) ) );

        // angle in [-179,180]
        float signed_angle = angle * sign;

        // angle in [0,360] (not used but included here for completeness)
        //float angle360 =  (signed_angle + 180) % 360;

        return signed_angle;
    }

    public Vector3 SphericalToCartesian( float polar , float elevation )
    {
        float a = 1 * Mathf.Cos( elevation );


        float x = a * Mathf.Cos( polar );
        float y = 1 * Mathf.Sin( elevation );
        float z = a * Mathf.Sin( polar );

        return new Vector3( x , y , z );
    }

    public float normalizedSpeed => Mathf.Clamp( vel.magnitude / maxSpeed , 0 , 1 );


    public void AddForce( Vector3 force , Vector3 position )
    {
        // between steps the bird's drawn a little behind where the physics has it ( interpolated ). Pushes from an Update go by the
        // drawn one , so move them onto the real one , or they'd twist the bird. ( in a physics step they're the same )
        allForces.Add( new Force( force , position + ( rb.position - rb.transform.position ) ) );
        // rb.AddForceAtPosition(force, position);
    }

    public void AddTorque( Vector3 torque )
    {
        allTorques.Add( torque );
        //rb.AddTorque(torque);
    }

    public void AddForce( Vector3 force )
    {

        allForces.Add( new Force( force , rb.position ) );
        //  rb.AddForce(force);

    }


    public int totalForcesApplied;

    public ComputeBuffer forceBuffer;
    public float[]       forceBufferArray;
    public int           maxForces;

    public  Material              forceDebugMaterial;
    private MaterialPropertyBlock mpb;


    public float   velocityLimiter = 1;
    public Vector3 tmpVel;
    public Vector3 tmpRot;

    public void ResolveForces()
    {


        totalForcesApplied = allForces.Count;

        forceThisStep = Vector3.zero;
        for ( int i = 0; i < allForces.Count; i++ ) {
            forceThisStep += allForces[i].force;
        }


        if ( allForces.Count == 0 ) {
            return;
        }


        if ( showDebugForces ) {


            if ( forceBuffer == null ) {
                forceBuffer = new ComputeBuffer( maxForces , 6 * sizeof(float) );
                forceBufferArray = new float[maxForces * 6];
            }

            for ( int i = 0; i < allForces.Count; i++ ) {

                if ( i >= maxForces ) {
                    break;
                }

                forceBufferArray[i * 6 + 0] = allForces[i].force.x;
                forceBufferArray[i * 6 + 1] = allForces[i].force.y;
                forceBufferArray[i * 6 + 2] = allForces[i].force.z;
                forceBufferArray[i * 6 + 3] = allForces[i].position.x;
                forceBufferArray[i * 6 + 4] = allForces[i].position.y;
                forceBufferArray[i * 6 + 5] = allForces[i].position.z;

            }

            forceBuffer.SetData( forceBufferArray );


        }


        for ( int i = 0; i < allForces.Count; i++ ) {

            Debug.DrawLine( allForces[i].position , allForces[i].position + allForces[i].force * .04f , Color.red , 1 );
            rb.AddForceAtPosition( allForces[i].force , allForces[i].position );
        }

        allForces.Clear();

        for ( int i = 0; i < allTorques.Count; i++ ) {
            rb.AddTorque( allTorques[i] );
        }

        allTorques.Clear();

        if ( lockX ) {
            var vel = rb.velocity;
            // get local velocity
            var localVel = transform.InverseTransformDirection( vel );
            localVel.x = 0;
            //rb.velocity = transform.TransformDirection(localVel);


            rb.velocity = new Vector3( 0 , rb.velocity.y , rb.velocity.z );
            var angVel = rb.angularVelocity;
            // get local velocity
            var localAngVel = transform.InverseTransformDirection( angVel );
            localAngVel.y = 0;
            localAngVel.z = 0;
            // rb.angularVelocity = transform.TransformDirection(localAngVel);
            rb.angularVelocity = new Vector3( rb.angularVelocity.x , 0 , 0 );


        }

        if ( lockY ) {
            var vel = rb.velocity;
            // get local velocity
            var localVel = transform.InverseTransformDirection( vel );
            localVel.y = 0;
            rb.velocity = transform.TransformDirection( localVel );

            var angVel = rb.angularVelocity;
            // get local velocity
            var localAngVel = transform.InverseTransformDirection( angVel );
            localAngVel.x = 0;
            localAngVel.z = 0;
            rb.angularVelocity = transform.TransformDirection( localAngVel );

        }


        rb.velocity = Vector3.ClampMagnitude( rb.velocity , velocityLimiter );
        rb.angularVelocity = Vector3.ClampMagnitude( rb.angularVelocity , velocityLimiter );

//        print( "test" );
    }


    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "WrenPhysics.Update" , "Wren" );
    public void Update()
    {
        using var _perf = s_perfUpdate.Auto();

        if ( forceBuffer != null && showDebugForces ) {
            if ( mpb == null ) {
                mpb = new MaterialPropertyBlock();
            }

            mpb.SetBuffer( "_ForceBuffer" , forceBuffer );
            mpb.SetInt( "_Count" , maxForces );

            Graphics.DrawProcedural( forceDebugMaterial , new Bounds( transform.position , Vector3.one * 50000 ) ,
                MeshTopology.Triangles , maxForces * 3 * 2 , 1 , null , mpb , ShadowCastingMode.Off , true ,
                LayerMask.NameToLayer( "Debug" ) );


        }
    }
}