using UnityEngine;
using MagicCurve;

/*
    Cut scene helper : animate one value ( progress, 0 -> 1 ) on a Timeline instead of keying the camera and the new
    truth by hand. The truth rides the path, the camera sits a way back along the same path looking at it : held at
    the start until the truth's that far ahead, then following. Noise on both.

    Everything's worked out from progress alone ( noise too ), so scrubbing the Timeline always gives the same shot.
    Take the truth's / camera's own position + rotation keys out of the timeline's clip, or they fight this.
*/
[ExecuteAlways]
public class CutScenePathFollow : MonoBehaviour
{
    [Tooltip( "Animate this ( 0 = start of the path, 1 = end )" )]
    [Range( 0 , 1 )] public float progress;

    [Header( "Path" )]
    public Curve path;

    [Tooltip( "Ride the path from its end to its start" )]
    public bool reverse;

    [Header( "Truth" )]
    [Tooltip( "What rides the path ( NewTruth/NewTruthAdder )" )]
    public Transform truth;

    [Tooltip( "Optional : where the truth starts ( the portal ). It moves out from here along this's forward, then " +
              "over the first Leave Portal of the way hands over to the path" )]
    public Transform portalStart;

    [Tooltip( "How far out of the portal it moves ( along Portal Start's forward : negative for the other way )" )]
    public float portalAwayDistance = 10;

    [Tooltip( "How far out it is when the path starts taking over ( 0 = straight away, Portal Away Distance = only once " +
              "it's all the way out ). From here to all the way out it's blended from the line out to the path" )]
    public float handoffStartDistance = 5;

    [Tooltip( "How much of the progress the leaving takes ( out, and handed over to the path )" )]
    [Range( 0 , 1 )] public float leavePortal = .15f;

    [Tooltip( "Optional : where the truth should end up. Over the last End Blend of the way it's eased onto this" )]
    public Transform truthEnd;

    [Tooltip( "The last bit of the way : the truth eases onto Truth End, and the camera catches up to the end of the path " +
              "( looking from there at the truth )" )]
    [Range( 0 , 1 )] public float endBlend = .15f;

    public float truthNoise = 1.5f;

    [Header( "Joining The Truth" )]
    [Tooltip( "Optional : the new truth. Between Join Start and Join End ( in progress ) the crystals riding the path " +
              "leave it one by one and become part of the truth" )]
    public BindNewTruthData newTruth;

    [Range( 0 , 1 )] public float joinStart = .85f;
    [Range( 0 , 1 )] public float joinEnd   = 1f;

    [Header( "Camera" )]
    [Tooltip( "What the camera follows ( the cut scene's camera target, e.g. CameraAnimator )" )]
    public Transform cameraTarget;

    [Tooltip( "How far back along the path the camera is ( world units ). It waits at the start until the truth's this far along" )]
    public float cameraLag = 25;

    [Tooltip( "Averages the path over this distance round the camera's spot, so it doesn't swing through every bend" )]
    public float cameraSmoothing = 15;

    public float cameraHeight = 6;

    [Tooltip( "Sideways off the path ( its right )" )]
    public float cameraSide = 0;

    [Tooltip( "Added to the truth's position for where the camera looks" )]
    public Vector3 lookOffset = Vector3.zero;

    public float cameraNoise = 1;

    [Header( "Noise" )]
    [Tooltip( "How many wobbles over the whole path" )]
    public float noiseCycles = 6;

    public int seed = 0;

    void OnEnable() => Apply();
    void LateUpdate() => Apply();
    void OnValidate() => Apply();

    // the Timeline / Animator just wrote progress ( edit mode preview too )
    void OnDidApplyAnimationProperties() => Apply();

    float Length => path != null ? Mathf.Max( .001f , path.totalCurveLength ) : 1;

    Vector3 At( float distance )
    {
        float v = Mathf.Clamp01( distance / Length );
        return path.GetPositionFromValueAlongCurve( reverse ? 1 - v : v );
    }

    Vector3 RightAt( float distance )
    {
        float v = Mathf.Clamp01( distance / Length );
        Vector3 r = path.GetRightFromValueAlongCurve( reverse ? 1 - v : v );
        return reverse ? -r : r;
    }

    Vector3 Noise( float t , float offset )
    {
        float x = t * noiseCycles;
        float s = seed * 13.37f + offset;
        return new Vector3(
            Mathf.PerlinNoise( x , s ) - .5f ,
            Mathf.PerlinNoise( x + 31.7f , s + 5.1f ) - .5f ,
            Mathf.PerlinNoise( x + 77.3f , s + 9.4f ) - .5f ) * 2;
    }

    public void Apply()
    {
        if ( path == null ) return;

        float length = Length;
        float t = Mathf.Clamp01( progress );

        // leaving the portal : out from it ( quick, slowing ), and once it's Handoff Start Distance out, blended over to
        // the path by the time it's all the way out. The path gets under way as the hand over starts, so there's no
        // stop where they meet
        bool fromPortal = portalStart != null && leavePortal > 0;
        float leave = fromPortal ? Mathf.Clamp01( Mathf.InverseLerp( 0 , leavePortal , t ) ) : 1;
        float outEase = 1 - ( 1 - leave ) * ( 1 - leave );

        float away = Mathf.Abs( portalAwayDistance );
        float handoffFrac = away > 0 ? Mathf.Clamp01( Mathf.Abs( handoffStartDistance ) / away ) : 0;
        float handoff = fromPortal ? Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( handoffFrac , 1 , outEase ) ) : 1;
        if ( fromPortal && handoffFrac >= 1 ) handoff = leave >= 1 ? 1 : 0;

        float handoffStartLeave = 1 - Mathf.Sqrt( 1 - handoffFrac ); // ( when it's that far out : outEase's inverse )
        float alongPath = fromPortal ? Mathf.InverseLerp( leavePortal * handoffStartLeave , 1 , t ) : t;
        float s = alongPath * length;

        // the end : the truth onto its spot, the camera up to the end of the path
        float endB = endBlend > 0 ? Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( 1 - endBlend , 1 , t ) ) : ( t >= 1 ? 1 : 0 );

        // the truth : on the path, wobbling, out of the portal at the start, onto its end spot at the last
        Vector3 truthPos = At( s );

        if ( fromPortal ) {
            Vector3 outPos = portalStart.position + portalStart.forward * portalAwayDistance * outEase;
            truthPos = Vector3.Lerp( outPos , truthPos , handoff );
        }

        truthPos += Noise( t , 0 ) * truthNoise;

        if ( truthEnd != null ) truthPos = Vector3.Lerp( truthPos , truthEnd.position , endB );

        if ( truth != null ) {
            truth.position = truthPos;
            if ( truth.TryGetComponent( out NewTruthAdderGlobals glow ) ) glow.Push(); // ( the glow follows straight away while scrubbing )
        }

        // peeling off into the truth
        if ( newTruth != null ) {
            newTruth.addBlend = joinEnd > joinStart
                ? Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( joinStart , joinEnd , t ) )
                : ( t >= joinStart ? 1 : 0 );
        }

        // the camera : back along the path ( held at the start till the truth's far enough on ), smoothed, up and
        // to the side, looking at the truth
        if ( cameraTarget != null ) {
            // the lag closes over the end, so it finishes at the end of the path
            float c = Mathf.Max( 0 , s - cameraLag * ( 1 - endB ) );
            float smoothing = cameraSmoothing * ( 1 - endB );

            const int samples = 8;
            Vector3 camPos = Vector3.zero;
            Vector3 right = Vector3.zero;
            for ( int i = 0; i < samples; i++ ) {
                float d = c + ( (float)i / ( samples - 1 ) - .5f ) * smoothing;
                d = Mathf.Clamp( d , 0 , length );
                camPos += At( d );
                right += RightAt( d );
            }

            camPos /= samples;
            right = right.sqrMagnitude > 0 ? right.normalized : Vector3.right;

            camPos += Vector3.up * cameraHeight + right * cameraSide + Noise( t , 100 ) * cameraNoise;

            Vector3 look = truthPos + lookOffset - camPos;
            cameraTarget.position = camPos;
            if ( look.sqrMagnitude > .0001f ) cameraTarget.rotation = Quaternion.LookRotation( look , Vector3.up );
        }
    }

    void OnDrawGizmosSelected()
    {
        if ( path == null ) return;

        if ( truth != null ) {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere( truth.position , 1 );
        }

        if ( cameraTarget != null ) {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere( cameraTarget.position , 1 );
        }

        if ( portalStart != null ) {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine( portalStart.position , portalStart.position + portalStart.forward * portalAwayDistance );

            // where the path starts taking over
            float sign = portalAwayDistance < 0 ? -1 : 1;
            float h = Mathf.Min( Mathf.Abs( handoffStartDistance ) , Mathf.Abs( portalAwayDistance ) ) * sign;
            Gizmos.DrawWireSphere( portalStart.position + portalStart.forward * h , .75f );
        }
    }
}
