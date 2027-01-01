using UnityEngine;
using WrenUtils;

/*

    FLIP ( experimental ) : whip round and keep your speed.

    Half a loop with a half roll on the end of it , so you come out the right way up. While it turns you over , your speed
    runs out along the line you were flying and back down it , like a swimmer at the wall. So you finish exactly where you
    started , going the other way just as fast , and straight back into a wake if you were drawing one.

*/
public class WrenFlip : MonoBehaviour
{
    public Wren wren;

    [Tooltip( "How long it takes ( seconds )" )]
    public float flipTime = .4f;

    [Tooltip( "How soon you can go again after one ( seconds )" )]
    public float rest = .3f;

    [Tooltip( "Your speed coming out of it , next to your speed going in" )]
    public float speedKept = 1;

    [Tooltip( "When the half roll starts , through the flip ( 0 = right away , 1 = never gets to it )" )]
    [Range( 0 , .9f )] public float rollFrom = .35f;

    [Tooltip( "Empty = the boost sound , pitched up" )]
    public AudioClip clip;

    [System.NonSerialized] public bool flipping;

    float      t;
    float      endedAt = -1000;
    float      speed;
    Vector3    direction;  // the way we were going
    Quaternion start;      // facing that way
    Quaternion offBy;      // how the bird was really turned , next to that


    public void Flip()
    {
        var rb = wren.physics.rb;

        if ( flipping || Time.time - endedAt < rest || wren.physics.onGround || wren.physics.hovering || rb.isKinematic ) {
            return;
        }

        Vector3 velocity = wren.FlightVelocity;
        speed = velocity.magnitude;
        direction = speed > 1 ? velocity / speed : wren.transform.forward;

        start = Quaternion.LookRotation( direction , wren.transform.up );
        offBy = Quaternion.Inverse( start ) * rb.rotation;

        t = 0;
        flipping = true;

        if ( clip != null ) God.audio.Play( clip );
        else God.audio.Play( God.sounds.boostClip , 1.5f , .5f );
    }


    // instead of the usual flight forces , one physics step at a time
    public void Step( float dt )
    {
        var rb = wren.physics.rb;

        if ( wren.physics.onGround || wren.physics.hovering || rb.isKinematic ) {
            Cancel();
            return;
        }

        // the speed for the middle of this step , so out and back add up to nothing
        float middle = Mathf.Clamp01( ( t + dt * .5f ) / flipTime );
        t += dt;
        float now = Mathf.Clamp01( t / flipTime );

        Vector3 velocity = direction * speed * Mathf.Cos( Mathf.PI * middle );

        if ( now >= 1 ) {
            velocity = -direction * speed * speedKept;
            flipping = false;
            endedAt = Time.time;
        }

        Quaternion rotation = Rotation( start , now , rollFrom ) * Quaternion.Slerp( offBy , Quaternion.identity , now );

        rb.velocity = velocity;
        rb.angularVelocity = Vector3.zero;
        rb.MoveRotation( rotation ); // ( smooth between steps , setting it outright isn't )
        wren.physics.vel = velocity;
        wren.physics.forceThisStep = Vector3.zero;

        // wind and the like kept adding pushes while we weren't using them , don't get them all at once
        wren.physics.allForces.Clear();
        wren.physics.allTorques.Clear();
    }


    public static Quaternion Rotation( Quaternion start , float t , float rollFrom )
    {
        float over = Mathf.SmoothStep( 0 , 1 , t ) * -180;
        float roll = Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( rollFrom , 1 , t ) ) * 180;
        return start * Quaternion.AngleAxis( over , Vector3.right ) * Quaternion.AngleAxis( roll , Vector3.forward );
    }


    public void Cancel()
    {
        if ( !flipping ) return;
        flipping = false;
        endedAt = Time.time;
    }

    void OnDisable()
    {
        Cancel();
    }
}
