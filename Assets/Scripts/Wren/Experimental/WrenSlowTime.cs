using UnityEngine;
using WrenUtils;

/*

    SLOW TIME ( experimental , a first go ) : only YOUR bird slows down. The world's clock never changes , so friends stay in
    sync and just see you drifting.

    The bird goes on flying at its real speed as far as the flight forces know , it just covers less ground. So your wings
    turn you as quickly as ever over a fraction of the distance , and you can line up anything.

    Each physics step : GiveBackSpeed ( the real speed ) > the usual flight forces > TakeSpeed ( slowed for the move ).

*/
public class WrenSlowTime : MonoBehaviour
{
    public Wren wren;

    [Tooltip( "How fast you go while it's on , next to your real speed" )]
    [Range( .05f , 1f )] public float slowTo = .25f;

    [Tooltip( "How long it takes to slow down and to come back ( seconds )" )]
    public float ease = .2f;

    [Tooltip( "Stops by itself after this long ( seconds )" )]
    public float lasts = 3;

    [Tooltip( "How long till you've got all of it back ( seconds )" )]
    public float refillTime = 4;

    [Header( "Borrowed time ( pay it back )" )]
    [Tooltip( "After , you go faster than normal for as long as you were slow" )]
    public bool payItBack = false;
    public float fastTo = 1.5f;

    // targeting's bullet time comes through here too , with its own amount ( WrenTargetingSystem ). 1 = not aiming.
    // It doesn't use any of yours up , and it works with slow time itself switched off
    [System.NonSerialized] public float aimingTo = 1;
    [System.NonSerialized] public float aimingEaseIn = .25f;
    [System.NonSerialized] public float aimingEaseOut = .35f;

    [System.NonSerialized] public bool  on;
    [System.NonSerialized] public float scale = 1; // what your speed's being multiplied by right now
    [System.NonSerialized] public float left  = 1; // how much of it you've got left , 0 to 1

    // the speed the bird would be going , only while scale isn't 1
    public bool    Slowed => tracking;
    public Vector3 RealVelocity => real;

    bool    tracking;
    Vector3 real;
    Vector3 expected; // what we left the rigidbody to end the step at , so anything else that pushed it shows up
    float   owed;
    float   goingTo = 1;
    float   distance = 1;
    bool    fromAiming; // the last thing that slowed us was aiming


    public void Toggle()
    {
        if ( on ) {
            on = false;
        } else if ( left > .1f && !wren.physics.hovering && !wren.physics.rb.isKinematic ) {
            on = true;
            owed = 0;
            God.audio.Play( God.sounds.hoverClip , .7f , .5f );
        }
    }


    // before the flight forces : they work with the real speed
    public void GiveBackSpeed()
    {
        if ( !tracking ) return;

        var rb = wren.physics.rb;

        if ( wren.physics.onGround || wren.physics.hovering || rb.isKinematic ) {
            StopNow();
            return;
        }

        // something else moved the bird meanwhile : a small push goes on top , a big change means it was set on purpose
        Vector3 pushed = rb.velocity - expected;
        real = pushed.magnitude > 15 ? rb.velocity : real + pushed;

        rb.velocity = real;
    }


    // after them : slow the move they're about to make
    public void TakeSpeed( float dt )
    {
        var rb = wren.physics.rb;

        UpdateScale( dt );

        if ( rb.isKinematic || wren.physics.onGround || wren.physics.hovering ) return;

        if ( !on && aimingTo >= 1 && Mathf.Abs( scale - 1 ) < .001f ) {
            tracking = false; // ( the rigidbody has its real speed right now )
            return;
        }

        Vector3 before = rb.velocity;
        Vector3 push = wren.physics.forceThisStep * dt / rb.mass; // what the step's about to add

        real = Next( before , push , scale );
        expected = real * scale;
        rb.velocity = expected - push;
        tracking = true;
    }


    // turning happens at full rate. Speeding up and slowing down happens at the slowed rate , or a dive in slow time would
    // hand you a whole dive's speed over a quarter of the drop. ( a boost is a big push all at once , you get all of that )
    public static Vector3 Next( Vector3 velocity , Vector3 push , float scale )
    {
        if ( push.magnitude > 5 || velocity.sqrMagnitude < .01f || scale > 1 ) return velocity + push;

        Vector3 along = Vector3.Project( push , velocity );
        return velocity + ( push - along ) + along * scale;
    }


    void UpdateScale( float dt )
    {
        if ( on ) {
            left -= dt / Mathf.Max( .01f , lasts );
            owed += dt;
            if ( left <= 0 ) {
                left = 0;
                on = false;
            }
        } else {
            left = Mathf.Min( 1 , left + dt / Mathf.Max( .01f , refillTime ) );
            owed = Mathf.Max( 0 , owed - dt );
        }

        float want = on ? slowTo : payItBack && owed > 0 ? fastTo : 1;
        float over = ease;

        if ( aimingTo < want ) {
            want = aimingTo;
            over = aimingEaseIn;
            fromAiming = true;
        } else if ( on ) {
            fromAiming = false;
        } else if ( fromAiming ) {
            over = aimingEaseOut;
        }

        // `over` is how long the whole change takes , however big it is
        if ( want != goingTo ) {
            goingTo = want;
            distance = Mathf.Abs( want - scale );
        }

        scale = Mathf.MoveTowards( scale , want , distance * dt / Mathf.Max( .01f , over ) );
    }


    // real speed back this instant
    public void StopNow()
    {
        if ( tracking && !wren.physics.rb.isKinematic && !wren.physics.onGround && !wren.physics.hovering ) {
            wren.physics.rb.velocity = real;
        }

        on = false;
        tracking = false;
        scale = goingTo = 1;
        owed = 0;
    }

    void OnDisable()
    {
        if ( tracking ) StopNow();
    }
}
