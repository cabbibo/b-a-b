using UnityEngine;

// How a bird is holding itself right now , with nothing in it about what it is drawn with. Everything the flying ,
// the landing and the balancing decide comes out here , so a flat painted bird can be moved by the same landing as
// a full body:
//
//   BirdPosture p = body.Posture;
//   transform.SetPositionAndRotation( p.position , p.rotation );            // +Z = beak , +X = right wing
//   rightWing.localRotation = Quaternion.Euler( 0 , p.right.back , p.right.shoulder );
//   leftWing.localRotation  = Quaternion.Euler( 0 , -p.left.back , -p.left.shoulder );
//
// Angles are in degrees , lengths in half wingspans unless it says world.
public struct BirdPosture
{
    public Vector3    position;             // world. the middle of the body
    public Quaternion rotation;
    public float      half;                 // half the wingspan , world units

    public BirdWingPose right , left;

    public float tailSpread , tailAngle;    // 0 shut .. 1 open wide ( more as it brakes ); + = swung back and up
    public float sit;                       // 0 flying .. 1 standing with the wings put away against the body
    public float headTurn , headLevel;      // turned to the right; tipped down against the body to stay level
    public float neck;                      // 1 stretched out , 2 and raised
    public float legs;                      // 0 tucked away .. 1 out

    public Vector3 footRight , footLeft;    // world. where each foot is
    public Vector3 ankleRight , ankleLeft;  // the joint half way , that bends backwards
    public Vector3 kneeRight , kneeLeft;    // where the leg comes out of the feathers. knee to ankle and ankle to foot are always as long
    public bool    holdsRight , holdsLeft;  // it has hold of something
}

public struct BirdWingPose
{
    public float shoulder;                  // how high the wing points at the shoulder: + up , - down
    public float tip;                       // the same out at the hand. Later than the shoulder , that is what makes it bend
    public float back;                      // swept back as it folds: 0 = spread , 90 = along the body
    public float forward;                   // reaching forward against the air
    public float fold;                      // 0 = spread .. 1 = shut
    public float push;                      // how hard it is pushing down just now , 0 to 1
}

public partial class BirdBody
{
    public BirdPosture Posture
    {
        get {
            BirdPosture p = new BirdPosture();
            p.position = DrawnPosition; p.rotation = DrawnRotation; p.half = Half;
            p.right = Wing( 1 ); p.left = Wing( -1 );
            p.tailSpread = body.x; p.tailAngle = species.tail.pitch + land.y * Mathf.Rad2Deg;
            p.sit = body.z; p.headTurn = stand.x * Mathf.Rad2Deg; p.headLevel = stand.y * Mathf.Rad2Deg;
            p.neck = step.z; p.legs = stand.w;
            p.footRight = FootAt( 0 ); p.footLeft = FootAt( 1 ); p.ankleRight = AnkleAt( 0 ); p.ankleLeft = AnkleAt( 1 ); p.kneeRight = KneeAt( 0 ); p.kneeLeft = KneeAt( 1 );
            p.holdsRight = _feet[0].holds; p.holdsLeft = _feet[1].holds;
            return p;
        }
    }

    // the same wingbeat as BirdStroke() and BirdBend() in the shader
    private BirdWingPose Wing( float side )
    {
        BirdWingPose w = new BirdWingPose();
        float amp = beat.y * ( 1 + odd.y * side ) , tuck = Tuck( beat.x );
        w.fold     = Mathf.Clamp01( beat.z + odd.x * side + species.flap.tuck * amp * tuck );
        w.shoulder = Bend( .15f , amp , side ); w.tip = Bend( .8f , amp , side );
        w.back     = w.fold * 80;
        w.forward  = Mathf.Atan( land.x ) * Mathf.Rad2Deg + Mathf.Max( 0 , -more.x ) * Mathf.Rad2Deg * .5f;
        w.push     = Push( beat.x , species.flap.downShare ) * Mathf.Clamp01( amp );
        return w;
    }
    private float Tuck( float ph )
    {
        float d = species.flap.downShare; ph -= Mathf.Floor( ph );
        if ( ph < d ) return 0;
        float s = Mathf.Sin( Mathf.PI * Mathf.Pow( ( ph - d ) / ( 1 - d ) , .72f ) ); return s * s;
    }
    private float Bend( float q , float amp , float side )
    {
        BirdSpeciesSO.Flap f = species.flap;
        float ph = beat.x - f.tipLag * q; ph -= Mathf.Floor( ph );
        float d = f.downShare , at = ph < d ? Mathf.Cos( Mathf.PI * ph / d ) : -Mathf.Cos( Mathf.PI * ( ph - d ) / ( 1 - d ) );
        float glide = species.wing.glide.x + species.wing.glide.y * q * q;
        float fly = Mathf.Lerp( glide , Mathf.Lerp( f.bottom , f.top , .5f + .5f * at ) , amp )
                  + amp * ( f.flex * Push( ph , d ) * q * q - f.droop * Tuck( ph ) * Mathf.SmoothStep( 0 , 1 , ( q - .25f ) / .75f ) )
                  + odd.z * side * Mathf.Rad2Deg;
        float sit = -( species.standing.wingAngle + species.standing.wingWrap * Mathf.SmoothStep( 0 , 1 , ( q + .02f ) / .26f ) );
        return Mathf.Lerp( fly , Mathf.Lerp( sit , glide , Mathf.Max( 0 , more.x ) ) , body.z );
    }
}
