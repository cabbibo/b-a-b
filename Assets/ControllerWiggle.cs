using UnityEngine;
using WrenUtils;

/*

    Wiggles this object with the controller : springs on rotation, position and scale, so it
    leans, bounces and puffs up, overshoots and wobbles back.

        left stick  -> pitch (y) and roll (x), and shifts it a little that way
        right stick -> yaw (x)
        flicking a stick -> knocks it the way you flicked
        L2 / R2     -> roll left / right, and puffs it up (pull fast for a pop)
        face buttons -> a hop and a random spin

    Everything is on top of the local position / rotation / scale it starts with.

*/
public class ControllerWiggle : MonoBehaviour
{
    [Header( "Idle spin (degrees / second around x, y, z)" )]
    public Vector3 spin = new Vector3( 0 , 20 , 0 );

    [Header( "Rotation (degrees)" )]
    public float pitch       = 25;
    public float roll        = 25;
    public float yaw         = 20;
    public float triggerRoll = 15;

    [Tooltip( "Spin kick on face buttons (degrees / second)" )]
    public float spinKick = 400;

    public Spring rotationSpring = new Spring { stiffness = 180 , damping = 8 };

    [Header( "Bounce (local units)" )]
    [Tooltip( "How far the left stick shifts it" )]
    public float shift = .1f;

    [Tooltip( "How hard stick flicks knock it around" )]
    public float flick = .02f;

    [Tooltip( "Upward speed on face buttons" )]
    public float hop = 2;

    public Spring positionSpring = new Spring { stiffness = 120 , damping = 6 };

    [Header( "Size" )]
    [Tooltip( "How much bigger with both triggers all the way in (.5 = 50% bigger)" )]
    public float triggerGrow = .4f;

    [Tooltip( "How hard a fast trigger pull pops it" )]
    public float triggerPop = .05f;

    [Tooltip( "Stretches tall when moving up/down fast, squashes wide when landing" )]
    public float squash = .08f;

    public Spring scaleSpring = new Spring { stiffness = 250 , damping = 7 };


    [System.Serializable]
    public class Spring
    {
        [Tooltip( "Higher = snappier" )]
        public float stiffness;

        [Tooltip( "Lower = wobblier" )]
        public float damping;

        [HideInInspector] public Vector3 value;
        [HideInInspector] public Vector3 velocity;

        // a few small steps so it stays steady at low frame rates
        public void Step( Vector3 target , float deltaTime )
        {
            float dt = Mathf.Min( deltaTime , .05f ) / 4;

            for ( int i = 0; i < 4; i++ ) {
                velocity += ( ( target - value ) * stiffness - velocity * damping ) * dt;
                value += velocity * dt;
            }
        }
    }


    Quaternion baseRotation;
    Vector3    basePosition;
    Vector3    baseScale;
    Quaternion spinRotation = Quaternion.identity;


    void Start()
    {
        baseRotation = transform.localRotation;
        basePosition = transform.localPosition;
        baseScale = transform.localScale;
        scaleSpring.value = Vector3.one;
    }


    void Update()
    {
        var input = God.input;

        if ( input == null || Time.deltaTime <= 0 ) {
            return;
        }

        // the controller's velocities are per frame, make them per second
        Vector2 leftSpeed = input.leftVel / Time.deltaTime;
        Vector2 rightSpeed = input.rightVel / Time.deltaTime;
        float triggerSpeed = ( input.l2Vel + input.r2Vel ) / Time.deltaTime;
        float triggers = ( input.l2 + input.r2 ) * .5f;

        bool button = input.xPressed || input.circlePressed || input.squarePressed || input.trianglePressed;


        // ---- rotation
        var targetAngle = new Vector3( input.left.y * pitch ,
                                       input.right.x * yaw ,
                                       -input.left.x * roll + ( input.l2 - input.r2 ) * triggerRoll );

        if ( button ) {
            rotationSpring.velocity += Random.onUnitSphere * spinKick;
        }

        rotationSpring.Step( targetAngle , Time.deltaTime );


        // ---- bounce
        var targetPosition = new Vector3( input.left.x , 0 , input.left.y ) * shift;

        positionSpring.velocity += new Vector3( leftSpeed.x + rightSpeed.x , 0 , leftSpeed.y + rightSpeed.y ) * flick;

        if ( button ) {
            positionSpring.velocity += Vector3.up * hop;
        }

        positionSpring.Step( targetPosition , Time.deltaTime );


        // ---- size : puff up with the triggers, pop on fast pulls
        scaleSpring.velocity += Vector3.one * ( Mathf.Max( triggerSpeed , 0 ) * triggerPop );
        scaleSpring.Step( Vector3.one * ( 1 + triggers * triggerGrow ) , Time.deltaTime );

        // squash & stretch from how fast it's bouncing up / down
        float stretch = 1 + Mathf.Clamp( Mathf.Abs( positionSpring.velocity.y ) * squash , 0 , .5f );
        var squashed = new Vector3( 1 / Mathf.Sqrt( stretch ) , stretch , 1 / Mathf.Sqrt( stretch ) );


        // spin inside the wiggle, so the sticks always tilt it the same way however it's turned
        spinRotation *= Quaternion.Euler( spin * Time.deltaTime );

        transform.localRotation = baseRotation * Quaternion.Euler( rotationSpring.value ) * spinRotation;
        transform.localPosition = basePosition + positionSpring.value;
        transform.localScale = Vector3.Scale( baseScale , Vector3.Scale( scaleSpring.value , squashed ) );
    }
}
