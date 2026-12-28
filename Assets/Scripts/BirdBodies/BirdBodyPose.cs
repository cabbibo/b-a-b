using UnityEngine;

// What a bird's brain tells its body, and nothing more. The body ( BirdBody ) works out the wingbeat,
// the lift , the lean , the folded wings and the legs from this by itself.
public enum BirdMotion
{
    Flapping,
    Gliding,
    Hovering,
    Landing,    // flaring in with the feet out
    Perched,    // standing, wings shut. pose.position is then the point the FEET are on
}

public struct BirdBodyPose
{
    public Vector3    position;     // world. the middle of the body, except when Perched ( the feet )
    public Vector3    velocity;     // world units per second
    public Vector3    facing;       // world direction the bird points. any length
    public float      effort;       // 0 to 1. .5 = an ordinary cruising beat , 1 = climbing or fleeing hard
    public BirdMotion motion;
    public float      bank;         // degrees. positive = right wing down
    public float      landIn;       // Landing only: seconds until the feet touch. BirdLanding fills this in; 0 = not known
    public Vector3    perch;        // Landing only: where the feet are going. It keeps its eyes on this
    public float      over;         // Landing only: 0 to 1 , how far it has rolled onto its back to lose height. BirdLanding fills this in
}

// For brains that only know "flying": breaks steady flight into a few flaps and a glide, the way this
// species does it ( BirdSpeciesSO.flapsInARow and glideSeconds ).
[System.Serializable]
public struct BirdRhythm
{
    private float _left;
    private bool  _gliding;

    public BirdMotion Next( BirdSpeciesSO species , float effort , float dt )
    {
        if ( species.glideSeconds.y <= 0f ) return BirdMotion.Flapping;
        _left -= dt;
        if ( _gliding && effort > .7f ) { _gliding = false; _left = 0f; }       // no resting on a climb
        if ( _left <= 0f ) {
            _gliding = !_gliding && effort <= .7f;
            _left = _gliding ? Random.Range( species.glideSeconds.x , species.glideSeconds.y )
                             : Random.Range( species.flapsInARow.x , species.flapsInARow.y ) / Mathf.Max( .1f , species.flapsPerSecond );
        }
        return _gliding ? BirdMotion.Gliding : BirdMotion.Flapping;
    }
}
