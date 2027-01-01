using System.Collections;
using System.Collections.Generic;
using UnityEngine;



[ExecuteAlways]
public class AllPoser : MonoBehaviour
{

    public Wren wren;

    public Pose output;
    public bool setFromController;
    public bool setFromWren;
    public bool overrideInput;

    public ControllerTest controller;

    public float lerpSpeed;



    [Range(0, 1)] public float leftWingTuck;
    [Range(0, 1)] public float leftWingTurnLeft;
    [Range(0, 1)] public float leftWingTurnRight;
    [Range(0, 1)] public float leftWingTwistUp;
    [Range(0, 1)] public float leftWingTwistDown;
    [Range(0, 1)] public float leftWingStop;

    [Range(0, 1)] public float leftFootOut;

    [Range(0, 1)] public float rightWingTuck;
    [Range(0, 1)] public float rightWingTurnLeft;
    [Range(0, 1)] public float rightWingTurnRight;
    [Range(0, 1)] public float rightWingTwistUp;
    [Range(0, 1)] public float rightWingTwistDown;
    [Range(0, 1)] public float rightWingStop;


    [Range(0, 1)] public float rightFootOut;



    public Pose p_Base;


    public Pose p_leftWingTuck;
    public Pose p_leftWingTurnLeft;
    public Pose p_leftWingTurnRight;
    public Pose p_leftWingTwistUp;
    public Pose p_leftWingTwistDown;
    public Pose p_leftWingStop;
    public Pose p_leftFootOut;

    public Pose p_rightWingTuck;
    public Pose p_rightWingTurnLeft;
    public Pose p_rightWingTurnRight;
    public Pose p_rightWingTwistUp;
    public Pose p_rightWingTwistDown;
    public Pose p_rightWingStop;
    public Pose p_rightFootOut;

    private Vector3 wingRot1_L;
    private Vector3 wingRot2_L;
    private Vector3 wingRot3_L;
    private Vector3 wingRot4_L;

    private Vector3 legRot1_L;
    private Vector3 legRot2_L;
    private Vector3 legRot3_L;

    private Vector3 wingRot1_R;
    private Vector3 wingRot2_R;
    private Vector3 wingRot3_R;
    private Vector3 wingRot4_R;


    private Vector3 legRot1_R;
    private Vector3 legRot2_R;
    private Vector3 legRot3_R;


    private Vector3 tailRot;
    private Vector3 hipRot;
    private Vector3 spineRot;
    private Vector3 shoulderRot;
    private Vector3 neckRot;
    private Vector3 headRot;

    private Vector3 tailRot1;
    private Vector3 tailRot2;
    private Vector3 tailRot3;



    private Vector3 wingRot1_L_vel;
    private Vector3 wingRot2_L_vel;
    private Vector3 wingRot3_L_vel;
    private Vector3 wingRot4_L_vel;


    private Vector3 legRot1_L_vel;
    private Vector3 legRot2_L_vel;
    private Vector3 legRot3_L_vel;


    private Vector3 wingRot1_R_vel;
    private Vector3 wingRot2_R_vel;
    private Vector3 wingRot3_R_vel;
    private Vector3 wingRot4_R_vel;


    private Vector3 legRot1_R_vel;
    private Vector3 legRot2_R_vel;
    private Vector3 legRot3_R_vel;


    private Vector3 tailRot_vel;
    private Vector3 hipRot_vel;
    private Vector3 spineRot_vel;
    private Vector3 shoulderRot_vel;
    private Vector3 neckRot_vel;
    private Vector3 headRot_vel;

    private Vector3 tailRot1_vel;
    private Vector3 tailRot2_vel;
    private Vector3 tailRot3_vel;


    private Vector3 wingRot1_L_target;
    private Vector3 wingRot2_L_target;
    private Vector3 wingRot3_L_target;
    private Vector3 wingRot4_L_target;

    private Vector3 legRot1_L_target;
    private Vector3 legRot2_L_target;
    private Vector3 legRot3_L_target;
    private Vector3 wingRot1_R_target;
    private Vector3 wingRot2_R_target;
    private Vector3 wingRot3_R_target;
    private Vector3 wingRot4_R_target;


    private Vector3 legRot1_R_target;
    private Vector3 legRot2_R_target;
    private Vector3 legRot3_R_target;


    private Vector3 tailRot_target;
    private Vector3 hipRot_target;
    private Vector3 spineRot_target;
    private Vector3 shoulderRot_target;
    private Vector3 neckRot_target;
    private Vector3 headRot_target;

    private Vector3 tailRot1_target;
    private Vector3 tailRot2_target;
    private Vector3 tailRot3_target;


    public float towardsTargetForce;
    public float dampening;


    // Start is called before the first frame update
    void OnEnable()
    {

        if (controller == null)
        {
            controller = GameObject.Find("Rewired Input Manager").GetComponent<ControllerTest>();
        }
    }

    // Tuned at one step a frame , at about 80 frames a second. So do that many a second , whatever the frame rate : a step can be
    // part of one ( over 80 ) , and a long frame is a few of them
    void Update()
    {
        if ( !Application.isPlaying || !FrameRate.After )
        {
            Step( 1 );
            return;
        }

        float steps = Time.deltaTime * FrameRate.TunedAt;
        if ( steps <= 0 ) return;

        int times = Mathf.Clamp( Mathf.CeilToInt( steps - .01f ) , 1 , 8 );
        for ( int i = 0; i < times; i++ ) Step( steps / times );
    }

    float stepping = 1;
    float fromOff , fromVel , velFromOff , velFromVel; // what part of a step does ( PartOfAStep )

    // A whole step is : vel += ( target - at ) * force , at += vel , vel *= dampening. Written as a matrix on how far off it is and
    // its vel , part of a step is that matrix to the power of the part , so two halves are exactly one whole
    void PartOfAStep( float part )
    {
        float k = towardsTargetForce;
        float d = Mathf.Max( dampening , 1e-6f );
        float r = Mathf.Sqrt( d );
        float c = Mathf.Max( ( 1 - k + d ) / ( 2 * r ) , -.999f );
        float a , b;

        if ( c < .9999f ) { // swings
            float angle = Mathf.Acos( c );
            a = Mathf.Cos( part * angle );
            b = Mathf.Sin( part * angle ) / Mathf.Sin( angle );
        } else if ( c > 1.0001f ) { // settles straight there
            float grow = Mathf.Log( c + Mathf.Sqrt( c * c - 1 ) );
            a = ( Mathf.Exp( part * grow ) + Mathf.Exp( -part * grow ) ) / 2;
            b = ( Mathf.Exp( part * grow ) - Mathf.Exp( -part * grow ) ) / ( Mathf.Exp( grow ) - Mathf.Exp( -grow ) );
        } else {
            a = 1;
            b = part;
        }

        float size = Mathf.Pow( r , part );
        fromOff    = size * ( a + b * ( ( 1 - k ) / r - c ) );
        fromVel    = size * b / r;
        velFromOff = size * b * ( -d * k ) / r;
        velFromVel = size * ( a + b * ( d / r - c ) );
    }

    void Spring( ref Vector3 at , ref Vector3 vel , Vector3 target )
    {
        if ( stepping == 1 )
        {
            vel += ( target - at ) * towardsTargetForce;
            at += vel;
            vel *= dampening;
            return;
        }

        Vector3 off = at - target;
        at  = target + off * fromOff + vel * fromVel;
        vel = off * velFromOff + vel * velFromVel;
    }

    void Step( float steps )
    {
        stepping = steps;
        if ( steps != 1 ) PartOfAStep( steps );

        float follow = steps == 1 ? lerpSpeed : 1 - Mathf.Pow( 1 - Mathf.Clamp01( lerpSpeed ) , steps );



        if (!overrideInput)
        {
            if (setFromController)
            {
                leftWingTuck = Mathf.Lerp(leftWingTuck, controller.l2, follow);
                leftWingTurnLeft = Mathf.Lerp(leftWingTurnLeft, Mathf.Clamp(-controller.left.x, 0, 1), follow);
                leftWingTurnRight = Mathf.Lerp(leftWingTurnRight, Mathf.Clamp(controller.left.x, 0, 1), follow);
                leftWingTwistUp = Mathf.Lerp(leftWingTwistUp, Mathf.Clamp(-controller.left.y, 0, 1), follow);
                leftWingTwistDown = Mathf.Lerp(leftWingTwistDown, Mathf.Clamp(controller.left.y, 0, 1), follow);
                rightWingTuck = Mathf.Lerp(rightWingTuck, controller.r2, follow);
                rightWingTurnLeft = Mathf.Lerp(rightWingTurnLeft, Mathf.Clamp(-controller.right.x, 0, 1), follow);
                rightWingTurnRight = Mathf.Lerp(rightWingTurnRight, Mathf.Clamp(controller.right.x, 0, 1), follow);
                rightWingTwistUp = Mathf.Lerp(rightWingTwistUp, Mathf.Clamp(-controller.right.y, 0, 1), follow);
                rightWingTwistDown = Mathf.Lerp(rightWingTwistDown, Mathf.Clamp(controller.right.y, 0, 1), follow);
                rightWingStop = Mathf.Lerp(rightWingStop, Mathf.Clamp(controller.r3 ? 1 : 0, 0, 1), follow);
                leftWingStop = Mathf.Lerp(leftWingStop, Mathf.Clamp(controller.l3 ? 1 : 0, 0, 1), follow);

                leftFootOut = Mathf.Lerp(leftFootOut, controller.l1, follow);
                rightFootOut = Mathf.Lerp(rightFootOut, controller.r1, follow);


            }


            if (setFromWren)
            {
                leftWingTuck = Mathf.Lerp(leftWingTuck, wren.input.left2, follow);
                leftWingTurnLeft = Mathf.Lerp(leftWingTurnLeft, Mathf.Clamp(-wren.input.leftX, 0, 1), follow);
                leftWingTurnRight = Mathf.Lerp(leftWingTurnRight, Mathf.Clamp(wren.input.leftX, 0, 1), follow);
                leftWingTwistUp = Mathf.Lerp(leftWingTwistUp, Mathf.Clamp(-wren.input.leftY, 0, 1), follow);
                leftWingTwistDown = Mathf.Lerp(leftWingTwistDown, Mathf.Clamp(wren.input.leftY, 0, 1), follow);
                rightWingTuck = Mathf.Lerp(rightWingTuck, wren.input.right2, follow);
                rightWingTurnLeft = Mathf.Lerp(rightWingTurnLeft, Mathf.Clamp(-wren.input.rightX, 0, 1), follow);
                rightWingTurnRight = Mathf.Lerp(rightWingTurnRight, Mathf.Clamp(wren.input.rightX, 0, 1), follow);
                rightWingTwistUp = Mathf.Lerp(rightWingTwistUp, Mathf.Clamp(-wren.input.rightY, 0, 1), follow);
                rightWingTwistDown = Mathf.Lerp(rightWingTwistDown, Mathf.Clamp(wren.input.rightY, 0, 1), follow);
                rightWingStop = Mathf.Lerp(rightWingStop, Mathf.Clamp(wren.input.right3, 0, 1), follow);
                leftWingStop = Mathf.Lerp(leftWingStop, Mathf.Clamp(wren.input.left3, 0, 1), follow);


                leftFootOut = Mathf.Lerp(leftFootOut, wren.input.left1, follow);
                rightFootOut = Mathf.Lerp(rightFootOut, wren.input.right1, follow);

            }
        }



        wingRot1_L_target = p_Base.wingRot1_L;
        wingRot2_L_target = p_Base.wingRot2_L;
        wingRot3_L_target = p_Base.wingRot3_L;
        wingRot4_L_target = p_Base.wingRot4_L;

        wingRot1_R_target = p_Base.wingRot1_R;
        wingRot2_R_target = p_Base.wingRot2_R;
        wingRot3_R_target = p_Base.wingRot3_R;
        wingRot4_R_target = p_Base.wingRot4_R;

        legRot1_L_target = p_Base.legRot1_L;
        legRot2_L_target = p_Base.legRot2_L;
        legRot3_L_target = p_Base.legRot3_L;

        legRot1_R_target = p_Base.legRot1_R;
        legRot2_R_target = p_Base.legRot2_R;
        legRot3_R_target = p_Base.legRot3_R;


        tailRot_target = p_Base.tailRot;
        hipRot_target = p_Base.hipRot;
        spineRot_target = p_Base.spineRot;
        shoulderRot_target = p_Base.shoulderRot;
        neckRot_target = p_Base.neckRot;
        headRot_target = p_Base.headRot;

        tailRot1_target = p_Base.tailRot1;
        tailRot2_target = p_Base.tailRot2;
        tailRot3_target = p_Base.tailRot3;



        wingRot1_L = Vector3.zero;
        wingRot2_L = Vector3.zero;
        wingRot3_L = Vector3.zero;
        wingRot4_L = Vector3.zero;

        legRot1_L = Vector3.zero;
        legRot2_L = Vector3.zero;
        legRot3_L = Vector3.zero;

        wingRot1_R = Vector3.zero;
        wingRot2_R = Vector3.zero;
        wingRot3_R = Vector3.zero;
        wingRot4_R = Vector3.zero;

        legRot1_R = Vector3.zero;
        legRot2_R = Vector3.zero;
        legRot3_R = Vector3.zero;

        tailRot = Vector3.zero;
        hipRot = Vector3.zero;
        spineRot = Vector3.zero;
        shoulderRot = Vector3.zero;
        neckRot = Vector3.zero;
        headRot = Vector3.zero;
        tailRot1 = Vector3.zero;
        tailRot2 = Vector3.zero;
        tailRot3 = Vector3.zero;

        AddPose(leftWingTuck, p_leftWingTuck);
        AddPose(leftWingTurnLeft, p_leftWingTurnLeft);
        AddPose(leftWingTurnRight, p_leftWingTurnRight);
        AddPose(leftWingTwistUp, p_leftWingTwistUp);
        AddPose(leftWingTwistDown, p_leftWingTwistDown);
        AddPose(leftWingStop, p_leftWingStop);
        AddPose(leftFootOut, p_leftFootOut);

        AddPose(rightWingTuck, p_rightWingTuck);
        AddPose(rightWingTurnLeft, p_rightWingTurnLeft);
        AddPose(rightWingTurnRight, p_rightWingTurnRight);
        AddPose(rightWingTwistUp, p_rightWingTwistUp);
        AddPose(rightWingTwistDown, p_rightWingTwistDown);
        AddPose(rightFootOut, p_rightFootOut);


        AddPose(rightWingStop, p_rightWingStop);


        /*
        wingRot1_L /= 10;
        wingRot2_L /= 10;
        wingRot3_L /= 10;
        wingRot4_L /= 10;
        wingRot1_R /= 10;
        wingRot2_R /= 10;
        wingRot3_R /= 10;
        wingRot4_R /= 10;
        tailRot /= 10;
        hipRot /= 10;
        spineRot /= 10;
        shoulderRot /= 10;
        neckRot /= 10;
        headRot /= 10;
        tailRot1 /= 10;
        tailRot2 /= 10;
        tailRot3 /= 10;
        */

        wingRot1_L_target += wingRot1_L;
        wingRot2_L_target += wingRot2_L;
        wingRot3_L_target += wingRot3_L;
        wingRot4_L_target += wingRot4_L;

        legRot1_L_target += legRot1_L;
        legRot2_L_target += legRot2_L;
        legRot3_L_target += legRot3_L;

        wingRot1_R_target += wingRot1_R;
        wingRot2_R_target += wingRot2_R;
        wingRot3_R_target += wingRot3_R;
        wingRot4_R_target += wingRot4_R;

        legRot1_R_target += legRot1_R;
        legRot2_R_target += legRot2_R;
        legRot3_R_target += legRot3_R;

        tailRot_target += tailRot;
        hipRot_target += hipRot;
        spineRot_target += spineRot;
        shoulderRot_target += shoulderRot;
        neckRot_target += neckRot;
        headRot_target += headRot;
        tailRot1_target += tailRot1;
        tailRot2_target += tailRot2;
        tailRot3_target += tailRot3;


        Spring( ref output.wingRot1_L , ref wingRot1_L_vel , wingRot1_L_target );
        Spring( ref output.wingRot2_L , ref wingRot2_L_vel , wingRot2_L_target );
        Spring( ref output.wingRot3_L , ref wingRot3_L_vel , wingRot3_L_target );
        Spring( ref output.wingRot4_L , ref wingRot4_L_vel , wingRot4_L_target );
        Spring( ref output.wingRot1_R , ref wingRot1_R_vel , wingRot1_R_target );
        Spring( ref output.wingRot2_R , ref wingRot2_R_vel , wingRot2_R_target );
        Spring( ref output.wingRot3_R , ref wingRot3_R_vel , wingRot3_R_target );
        Spring( ref output.wingRot4_R , ref wingRot4_R_vel , wingRot4_R_target );
        Spring( ref output.tailRot , ref tailRot_vel , tailRot_target );
        Spring( ref output.hipRot , ref hipRot_vel , hipRot_target );
        Spring( ref output.spineRot , ref spineRot_vel , spineRot_target );
        Spring( ref output.shoulderRot , ref shoulderRot_vel , shoulderRot_target );
        Spring( ref output.neckRot , ref neckRot_vel , neckRot_target );
        Spring( ref output.headRot , ref headRot_vel , headRot_target );
        Spring( ref output.tailRot1 , ref tailRot1_vel , tailRot1_target );
        Spring( ref output.tailRot2 , ref tailRot2_vel , tailRot2_target );
        Spring( ref output.tailRot3 , ref tailRot3_vel , tailRot3_target );
        Spring( ref output.legRot1_L , ref legRot1_L_vel , legRot1_L_target );
        Spring( ref output.legRot2_L , ref legRot2_L_vel , legRot2_L_target );
        Spring( ref output.legRot3_L , ref legRot3_L_vel , legRot3_L_target );
        Spring( ref output.legRot1_R , ref legRot1_R_vel , legRot1_R_target );
        Spring( ref output.legRot2_R , ref legRot2_R_vel , legRot2_R_target );
        Spring( ref output.legRot3_R , ref legRot3_R_vel , legRot3_R_target );






    }


    void AddPose(float strength, Pose pose)
    {

        wingRot1_L += strength * (pose.wingRot1_L - p_Base.wingRot1_L);
        wingRot2_L += strength * (pose.wingRot2_L - p_Base.wingRot2_L);
        wingRot3_L += strength * (pose.wingRot3_L - p_Base.wingRot3_L);
        wingRot4_L += strength * (pose.wingRot4_L - p_Base.wingRot4_L);

        wingRot1_R += strength * (pose.wingRot1_R - p_Base.wingRot1_R);
        wingRot2_R += strength * (pose.wingRot2_R - p_Base.wingRot2_R);
        wingRot3_R += strength * (pose.wingRot3_R - p_Base.wingRot3_R);
        wingRot4_R += strength * (pose.wingRot4_R - p_Base.wingRot4_R);

        legRot1_L += strength * (pose.legRot1_L - p_Base.legRot1_L);
        legRot2_L += strength * (pose.legRot2_L - p_Base.legRot2_L);
        legRot3_L += strength * (pose.legRot3_L - p_Base.legRot3_L);

        legRot1_R += strength * (pose.legRot1_R - p_Base.legRot1_R);
        legRot2_R += strength * (pose.legRot2_R - p_Base.legRot2_R);
        legRot3_R += strength * (pose.legRot3_R - p_Base.legRot3_R);


        tailRot += strength * (pose.tailRot - p_Base.tailRot);
        hipRot += strength * (pose.hipRot - p_Base.hipRot);
        spineRot += strength * (pose.spineRot - p_Base.spineRot);
        shoulderRot += strength * (pose.shoulderRot - p_Base.shoulderRot);
        neckRot += strength * (pose.neckRot - p_Base.neckRot);
        headRot += strength * (pose.headRot - p_Base.headRot);

        tailRot1 += strength * (pose.tailRot1 - p_Base.tailRot1);
        tailRot2 += strength * (pose.tailRot2 - p_Base.tailRot2);
        tailRot3 += strength * (pose.tailRot3 - p_Base.tailRot3);


    }


    public ComputeBuffer _TransformBuffer;

    //
    public int totalBones = 16;

    public void Debug()
    {

        if (_TransformBuffer == null)
        {
            _TransformBuffer = new ComputeBuffer(1, 12 * 4);
        }


    }



}
