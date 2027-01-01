using UnityEngine;

/*

    Helps you get to what you've targeted : bends the way you're going toward it , and when you're close brings your speed
    toward its speed too , so you come up beside it instead of shooting past.

    It fades with distance. Further away than `from` it does nothing at all , and it gives up once the thing's behind you , so
    it never drags you back round.

    Just the sums , no scene , so it can be tested on its own ( WrenTargetingSystem.Help uses it , in the physics step ).

*/
[System.Serializable]
public class TargetingHelp
{
    [Tooltip( "How much it helps. 0 = not at all , 1 = it just about flies you there" )]
    [Range( 0 , 1 )] public float helpAim = .5f;

    [Header( "How it falls off" )]
    [Tooltip( "Further away than this it doesn't help at all ( meters )" )]
    public float from = 70;

    [Tooltip( "All of it from this close ( meters )" )]
    public float fullWithin = 12;

    [Tooltip( "1 = evenly in between , more = most of it only once you're close" )]
    [Range( 1 , 4 )] public float fallOff = 2;

    [Header( "Turning toward it" )]
    [Tooltip( "How quickly it brings you round , at full help" )]
    public float pull = 6;

    [Tooltip( "Never turns you faster than this , at full help ( degrees a second )" )]
    public float fastestTurn = 150;

    [Tooltip( "Stops helping once it's this far off where you're going ( degrees ) , fading out on the way there" )]
    [Range( 30 , 180 )] public float givesUpAt = 100;

    [Header( "Going as fast as it" )]
    [Tooltip( "How much it also brings your speed toward the target's. 0 = only steers" )]
    [Range( 0 , 1 )] public float matchSpeed = .5f;

    [Tooltip( "Only from this close ( meters )" )]
    public float matchWithin = 25;

    [Tooltip( "It aims for this much faster than the target , so you still get there ( meters a second )" )]
    public float catchUp = 8;

    [Tooltip( "Never slows you down below this , or you'd drop out of the sky ( meters a second )" )]
    public float slowest = 14;

    [Tooltip( "Never speeds you up past this ( meters a second )" )]
    public float fastest = 40;


    // 1 up close , 0 from `from` on
    public float ByDistance( float distance )
    {
        if ( distance >= from ) return 0;
        return Mathf.Pow( Mathf.Clamp01( ( from - distance ) / Mathf.Max( .01f , from - fullWithin ) ) , fallOff );
    }


    // your velocity a step later
    public Vector3 Steer( Vector3 position , Vector3 velocity , Vector3 target , Vector3 targetVelocity , float dt )
    {
        Vector3 to = target - position;
        float   distance = to.magnitude;
        float   speed = velocity.magnitude;
        float   help = helpAim * ByDistance( distance );

        if ( help <= 0 || speed < .5f || distance < .1f ) return velocity;

        // where it'll be by the time you're there
        Vector3 meet = to + targetVelocity * TimeToMeet( to , targetVelocity , speed );
        if ( meet.sqrMagnitude < .01f ) meet = to;

        float off = Vector3.Angle( velocity , meet );
        help *= 1 - Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( givesUpAt * .6f , givesUpAt , off ) );
        if ( help <= 0 ) return velocity;

        // ( 1 - e^-x , so it's the same at any step length )
        float turn = Mathf.Min( off * ( 1 - Mathf.Exp( -pull * help * dt ) ) , fastestTurn * help * dt );
        Vector3 way = Vector3.RotateTowards( velocity / speed , meet.normalized , turn * Mathf.Deg2Rad , 0 );

        float near = Mathf.Clamp01( 1 - distance / Mathf.Max( .01f , matchWithin ) );
        float want = Mathf.Clamp( targetVelocity.magnitude + catchUp , slowest , fastest );
        speed = Mathf.Lerp( speed , want , 1 - Mathf.Exp( -pull * matchSpeed * help * near * dt ) );

        return way * speed;
    }


    // seconds till something flying straight at `speed` meets it. If it's getting away from you , 1.5 seconds ahead will do
    public static float TimeToMeet( Vector3 to , Vector3 targetVelocity , float speed )
    {
        const float Most = 1.5f;

        // | to + v t | = speed t
        float a = targetVelocity.sqrMagnitude - speed * speed;
        float b = 2 * Vector3.Dot( to , targetVelocity );
        float c = to.sqrMagnitude;
        float t;

        if ( Mathf.Abs( a ) < .01f ) {
            t = b < -.01f ? -c / b : Most;
        } else {
            float inside = b * b - 4 * a * c;
            if ( inside < 0 ) return Most;

            float root = Mathf.Sqrt( inside );
            float one = ( -b - root ) / ( 2 * a );
            float two = ( -b + root ) / ( 2 * a );
            t = one > 0 && two > 0 ? Mathf.Min( one , two ) : Mathf.Max( one , two );
        }

        return t > 0 ? Mathf.Min( t , Most ) : Most;
    }
}
