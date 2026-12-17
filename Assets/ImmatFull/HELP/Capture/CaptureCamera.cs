using System;
using UnityEngine;

/*
 *
 * ONE ANGLE. Drop as many of these in the scene as you like ; each shot in the CaptureRig
 * points at one (or three, for a triptych). This object does not render anything itself,
 * it only works out where a lens should be. The rig owns the real cameras.
 *
 * GAME CAMERA  the camera you were actually playing through, from the recording.
 *
 * TRIPOD       never moves off the spot you put it on, only turns, and it turns the way a
 *              person turns a camera : it falls behind, catches up, goes a little past
 *              and comes back. That overswing is the whole reason it is not a LookAt. A
 *              LookAt is welded on and reads as a machine. A swing that overshoots reads
 *              as someone holding it. (Ported from Snow Angel's TrackingCamera.)
 *
 * DRONE        the same swing with the body following too, sat at an offset either in
 *              world axes or off the way the bird is heading. Negative Z is a chase cam,
 *              positive Z is out in front looking back at the face.
 *
 * ORBIT        circles the bird while it flies.
 *
 * FLYBY        a tripod that moves itself. It looks ahead along where the bird is going
 *              (in a replay it knows exactly, from the take), plants itself beside that
 *              point, swings as the bird goes past, and once the bird is well gone it
 *              cuts to the next spot ahead. Endless "camera on the hill as it whooshes
 *              by" shots without placing anything by hand.
 *
 */
public class CaptureCamera : MonoBehaviour
{
    public enum Mode
    {
        GameCamera,
        Tripod,
        Drone,
        Orbit,
        Flyby
    }

    public enum OffsetSpace
    {
        World,      // the offset is north/up/east, so the shot holds its compass
        BirdHeading // the offset turns with where the bird is going (yaw only)
    }

    [Header("What It Does")]
    public Mode mode = Mode.Tripod;

    [Tooltip("Added to the bird's position to get the point the lens aims at.")]
    public Vector3 targetOffset = Vector3.zero;

    [Tooltip("Tripod only. Off = it looks the way this object faces and never turns, a locked off shot of a place.")]
    public bool trackBird = true;

    [Tooltip("Aim the springs ahead of a moving bird by as much as they would fall behind it, so a fast bird stays where you framed it ( the swing still overshoots when it turns ). Off = the springs trail behind , further the faster it flies.")]
    public bool leadTheBird = false;

    [Header("Lens")]
    [Range( 2f , 120f )] public float fieldOfView = 40f;

    [Tooltip("Zoom so the bird stays roughly the same size in frame however far away it is. Lovely on tripods and flybys.")]
    public bool autoZoom = false;

    [Tooltip("How big the bird is, in metres, for auto zoom.")]
    public float subjectSize = 2f;

    [Tooltip("How much of the frame height the bird should fill with auto zoom.")]
    [Range( .05f , 1f )] public float frameFill = .25f;

    [Range( 2f , 120f )] public float minFieldOfView = 6f;
    [Range( 2f , 120f )] public float maxFieldOfView = 70f;

    [Range( -45f , 45f )] public float roll = 0f;

    [Header("The Swing")]
    [Tooltip("Roughly how many times a second the lens wants to be on the bird. Low is lazy, high is snappy.")]
    public float lookSpeed = 4f;

    [Tooltip("How far past it goes before it comes back. 0 is a clean arrival, 1 wobbles for a while.")]
    [Range( 0f , 1f )] public float overswing = .35f;

    [Header("Drone")]
    public Vector3     droneOffset = new Vector3( 0f , 1.5f , -7f );
    public OffsetSpace offsetSpace = OffsetSpace.BirdHeading;
    public float       droneSpeed  = 3f;
    [Range( 0f , 1f )] public float droneOverswing = .3f;

    [Header("Orbit")]
    public float orbitRadius           = 8f;
    public float orbitHeight           = 1.5f;
    public float orbitDegreesPerSecond = 25f;
    public float orbitStartAngle       = 0f;

    [Header("Flyby")]
    [Tooltip("How many seconds ahead along the path it sets up.")]
    public float flybyLead = 2.5f;

    [Tooltip("How far to the side of the path it stands.")]
    public float flybySide = 8f;

    public float flybyHeight = 1.5f;

    [Tooltip("Once the bird has gone past and is this far away, cut to the next spot.")]
    public float flybyLeaveDistance = 35f;

    [Tooltip("Left side, then right side, then left...")]
    public bool alternateSides = true;

    [Header("Ground")]
    public bool  keepAboveGround      = true;
    public float minHeightAboveGround = 1.5f;

    [Header("Handheld")]
    [Tooltip("A little bit of hand wobble. 0 is a locked off tripod.")]
    [Range( 0f , 1f )] public float shake      = 0f;
    public float                    shakeSpeed = .5f;

    // ------------------------------------------------------------ where the lens ended up

    [NonSerialized] public Vector3    lensPosition;
    [NonSerialized] public Quaternion lensRotation = Quaternion.identity;
    [NonSerialized] public float      lensFov      = 40f;

    // spring state
    [NonSerialized] bool    started;
    [NonSerialized] Vector3 lookPoint;
    [NonSerialized] Vector3 lookVelocity;
    [NonSerialized] Vector3 bodyPoint;
    [NonSerialized] Vector3 bodyVelocity;
    [NonSerialized] float   zoomFov;
    [NonSerialized] Vector3 lookUp;

    // flyby state
    [NonSerialized] bool    flybyPlaced;
    [NonSerialized] Vector3 flybySpot;
    [NonSerialized] float   flybySideSign = 1f;


    // what an angle gets told each frame
    public struct Context
    {
        public Vector3    birdPosition;
        public Quaternion birdRotation;
        public Vector3    birdVelocity;

        public Vector3    gameCamPosition;
        public Quaternion gameCamRotation;
        public float      gameCamFov;

        public float time; // take time in a replay, game time live

        public CaptureTake future; // null live, the take in a replay
    }


    // next frame starts on the shot instead of swinging in from wherever it was left
    public void Snap()
    {
        started     = false;
        flybyPlaced = false;
    }


    public void Evaluate( Context c , float dt )
    {
        Vector3 aim = c.birdPosition + targetOffset;

        if ( started == false ) {
            started      = true;
            lookPoint    = aim;
            lookVelocity = Vector3.zero;
            bodyPoint    = BodyWanted( c , aim );
            bodyVelocity = Vector3.zero;
            zoomFov      = fieldOfView;
            lookUp       = Vector3.zero;
        }

        Vector3 position;

        switch ( mode ) {

            case Mode.GameCamera:
                lensPosition = c.gameCamPosition;
                lensRotation = c.gameCamRotation * Shake( c.time );
                lensFov      = c.gameCamFov;
                return;

            case Mode.Tripod:
                if ( trackBird == false ) {
                    lensPosition = transform.position;
                    lensRotation = transform.rotation * Shake( c.time );
                    lensFov      = fieldOfView;
                    return;
                }

                position = transform.position;
                break;

            case Mode.Drone:
            case Mode.Orbit:
                Swing( ref bodyPoint , ref bodyVelocity , BodyWanted( c , aim ) + Lead( c , droneSpeed , droneOverswing ) , droneSpeed , droneOverswing , dt );
                StayAboveGround( ref bodyPoint , ref bodyVelocity );
                position = bodyPoint;
                break;

            case Mode.Flyby:
                position = Flyby( c , aim );
                break;

            default:
                position = transform.position;
                break;
        }

        Swing( ref lookPoint , ref lookVelocity , aim + Lead( c , lookSpeed , overswing ) , lookSpeed , overswing , dt );

        Vector3    down = lookPoint - position;

        // looking straight down ( a top down drone ) world up is no use , so the top of the frame
        // is the way the bird is heading. Blended in as it tilts over ( a hard switch snapped the
        // whole picture round ) and eased , so a twitchy heading doesn't shake it
        float      steep  = Mathf.InverseLerp( .8f , .97f , Mathf.Abs( Vector3.Dot( down.normalized , Vector3.up ) ) );
        Vector3    wantUp = Vector3.Slerp( Vector3.up , Heading( c ) * Vector3.forward , steep );
        lookUp = lookUp == Vector3.zero ? wantUp : Vector3.Slerp( lookUp , wantUp , 1f - Mathf.Exp( -dt * 4f ) );
        Quaternion look = down.sqrMagnitude > .0001f ? Quaternion.LookRotation( down , lookUp ) : lensRotation;

        lensPosition = position;
        lensRotation = look * Quaternion.Euler( 0f , 0f , roll ) * Shake( c.time );
        lensFov      = Zoom( Vector3.Distance( position , aim ) , dt );
    }


    Vector3 BodyWanted( Context c , Vector3 aim )
    {
        if ( mode == Mode.Orbit ) {
            float a = ( orbitStartAngle + c.time * orbitDegreesPerSecond ) * Mathf.Deg2Rad;
            return aim + new Vector3( Mathf.Cos( a ) , 0f , Mathf.Sin( a ) ) * orbitRadius + Vector3.up * orbitHeight;
        }

        if ( mode == Mode.Drone ) {
            if ( offsetSpace == OffsetSpace.World ) {
                return aim + droneOffset;
            }

            return aim + Heading( c ) * droneOffset;
        }

        return transform.position;
    }


    /*
     * Yaw only, off the velocity when it is moving and off the body when it is not. A bird
     * banks hard and rolls right over, and an offset taken off all three axes would have
     * the drone doing barrel rolls with it.
     */
    public static Quaternion Heading( Context c ) // also used by BirdCapture
    {
        Vector3 facing = Vector3.ProjectOnPlane( c.birdVelocity , Vector3.up );

        if ( facing.sqrMagnitude < 1f ) {
            facing = Vector3.ProjectOnPlane( c.birdRotation * Vector3.forward , Vector3.up );
        }

        if ( facing.sqrMagnitude < .0001f ) {
            return Quaternion.identity;
        }

        return Quaternion.LookRotation( facing.normalized , Vector3.up );
    }


    Vector3 Flyby( Context c , Vector3 aim )
    {
        bool needsSpot = flybyPlaced == false;

        if ( flybyPlaced ) {
            Vector3 toSpot   = flybySpot - c.birdPosition;
            bool    isPast   = Vector3.Dot( c.birdVelocity , toSpot ) < 0f;
            float   distance = toSpot.magnitude;

            if ( ( isPast && distance > flybyLeaveDistance ) || distance > flybyLeaveDistance * 4f ) {
                needsSpot = true;
            }
        }

        if ( needsSpot ) {
            Vector3 ahead = c.future != null
                    ? c.future.PositionAt( c.time + flybyLead )
                    : c.birdPosition + c.birdVelocity * flybyLead;

            Vector3 heading = Heading( c ) * Vector3.forward;
            Vector3 side    = Vector3.Cross( Vector3.up , heading ).normalized;

            flybySpot = ahead + side * flybySide * flybySideSign + Vector3.up * flybyHeight;

            Vector3 none = Vector3.zero;
            StayAboveGround( ref flybySpot , ref none );

            if ( alternateSides ) {
                flybySideSign = -flybySideSign;
            }

            flybyPlaced = true;

            // a cut, so the lens starts on the bird rather than whipping across
            lookPoint    = aim;
            lookVelocity = Vector3.zero;
            zoomFov      = AutoZoomFov( Vector3.Distance( flybySpot , aim ) );
        }

        return flybySpot;
    }


    float Zoom( float distance , float dt )
    {
        if ( autoZoom == false ) {
            return fieldOfView;
        }

        float wanted = AutoZoomFov( distance );
        zoomFov = Mathf.Lerp( zoomFov , wanted , 1f - Mathf.Exp( -dt * 4f ) );
        return zoomFov;
    }


    float AutoZoomFov( float distance )
    {
        if ( autoZoom == false ) {
            return fieldOfView;
        }

        float frameHeight = subjectSize / Mathf.Max( .01f , frameFill );
        float fov         = 2f * Mathf.Atan( frameHeight * .5f / Mathf.Max( .01f , distance ) ) * Mathf.Rad2Deg;
        return Mathf.Clamp( fov , minFieldOfView , maxFieldOfView );
    }


    Quaternion Shake( float t )
    {
        if ( shake <= 0f ) {
            return Quaternion.identity;
        }

        float s = t * shakeSpeed;
        float x = ( Mathf.PerlinNoise( s , 11.3f ) - .5f ) * 2f;
        float y = ( Mathf.PerlinNoise( 47.1f , s ) - .5f ) * 2f;
        float z = ( Mathf.PerlinNoise( s * .7f , 93.7f ) - .5f ) * 2f;

        return Quaternion.Euler( x * shake * 2.5f , y * shake * 2.5f , z * shake * 1.2f );
    }


    /*
     * A spring, not a lerp. A lerp cannot overshoot : it only ever eats a fraction of what
     * is left, so it slows as it arrives and stops dead on the target. A spring carries
     * speed, so it arrives with something left over and goes past.
     *
     * speed is roughly how many times a second it wants to be there. overswing takes damping
     * away. Substepped because a spring integrated in one big step at a low frame rate does
     * not overshoot, it explodes.
     */
    /*
     * A spring chasing something moving at a steady speed settles that speed times damping / stiffness
     * behind it ( see Swing ) : at flying speed , metres. Aiming that far ahead cancels it.
     */
    Vector3 Lead( Context c , float speed , float overswing )
    {
        if ( leadTheBird == false || speed <= 0f ) {
            return Vector3.zero;
        }

        return c.birdVelocity * ( 2f * ( 1f - Mathf.Clamp01( overswing ) * .9f ) / speed );
    }


    public static void Swing( ref Vector3 value , ref Vector3 velocity , Vector3 wanted , float speed , float overswing , float dt )
    {
        if ( speed <= 0f ) {
            value    = wanted;
            velocity = Vector3.zero;
            return;
        }

        if ( dt <= 0f ) {
            return;
        }

        float stiffness = speed * speed;
        float damping   = 2f * speed * ( 1f - Mathf.Clamp01( overswing ) * .9f );

        int   steps = Mathf.Clamp( Mathf.CeilToInt( dt * speed * 4f ) , 1 , 8 );
        float step  = dt / steps;

        for ( int i = 0; i < steps; i++ ) {
            velocity += ( ( wanted - value ) * stiffness - velocity * damping ) * step;
            value    += velocity * step;
        }
    }


    /*
     * Applied after the swing, so it is a floor the lens cannot pass rather than a
     * suggestion it can overshoot through. The downward speed is killed too, or it builds
     * up against a floor it can never reach and fires the lens at the ground when the
     * hill drops away.
     */
    void StayAboveGround( ref Vector3 point , ref Vector3 velocity )
    {
        if ( keepAboveGround == false ) {
            return;
        }

        // layer 10 is the bird, same mask Wren.GroundIntersection uses
        int mask = ~( 1 << 10 );

        RaycastHit hit;

        if ( Physics.Raycast( point + Vector3.up * 500f , Vector3.down , out hit , 1000f , mask , QueryTriggerInteraction.Ignore ) ) {
            float floor = hit.point.y + minHeightAboveGround;

            if ( point.y < floor ) {
                point.y = floor;

                if ( velocity.y < 0f ) {
                    velocity.y = 0f;
                }
            }
        }
    }


    void OnDrawGizmos()
    {
        Gizmos.color = ModeColor();

        if ( mode == Mode.Tripod ) {
            Gizmos.DrawWireSphere( transform.position , .5f );
            Gizmos.DrawLine( transform.position , transform.position + transform.forward * 2f );
        }

        if ( Application.isPlaying && started && mode != Mode.GameCamera ) {
            Gizmos.DrawWireSphere( lensPosition , .35f );
            Gizmos.DrawLine( lensPosition , lensPosition + lensRotation * Vector3.forward * 3f );
        }
    }


    Color ModeColor()
    {
        switch ( mode ) {
            case Mode.Tripod: return new Color( 1f , .8f , .2f );
            case Mode.Drone:  return new Color( .3f , .8f , 1f );
            case Mode.Orbit:  return new Color( .7f , .4f , 1f );
            case Mode.Flyby:  return new Color( .4f , 1f , .5f );
            default:          return Color.white;
        }
    }
}
