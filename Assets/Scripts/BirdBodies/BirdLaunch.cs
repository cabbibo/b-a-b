using UnityEngine;

// The other half of BirdLanding: a bird that was sitting gets away. For anything that has no brain of its own to
// fly it ( BirdLandingPreview , the phone page ). The crouch and the jump are the body's own business ( BirdBodyLanding.cs ).
//
//   launch.Begin( species , position , direction , .7f , wind );
//   each frame: body.SetPose( launch.Step( Time.deltaTime ) );
public class BirdLaunch
{
    public Vector3 Position { get; private set; }
    public Vector3 Velocity { get; private set; }
    public float   Seconds  { get; private set; }

    private Vector3 _way , _aim , _wind;
    private float   _most , _half , _effort , _climb , _bank , _seed;

    // hurry: 0 = in its own time , 1 = frightened off
    public void Begin( BirdSpeciesSO species , Vector3 position , Vector3 facing , Vector3 way , float hurry , Vector3 wind , float scale = 1 )
    {
        Position = position; Seconds = 0; Velocity = Vector3.zero;
        way.y = 0; _aim = way.normalized; facing.y = 0;
        // it goes off the way it was facing as much as the way it wants to , and comes round
        _way = ( facing.normalized * .55f + _aim ).normalized;
        if ( _way.sqrMagnitude < .1f ) _way = _aim;
        _wind = wind; _half = species.wingspan * .5f * scale; _effort = Mathf.Lerp( .72f , 1 , hurry ); _bank = 0;
        _most = species.cruiseSpeed * Mathf.Lerp( .8f , 1.15f , hurry ) * Random.Range( .9f , 1.1f );
        _climb = Random.Range( .05f , .34f ) + .12f * hurry;
        _seed = Random.value * 20;
    }

    public BirdBodyPose Step( float dt )
    {
        Seconds += dt;
        float turn = Mathf.Atan2( _way.z * _aim.x - _way.x * _aim.z , _way.x * _aim.x + _way.z * _aim.z );
        float speed = _most * ( 1 - Mathf.Exp( -Seconds * 1.35f ) ) , now = Mathf.Clamp( turn * 2.2f , -1.5f , 1.5f );
        float c = Mathf.Cos( now * dt ) , s = Mathf.Sin( now * dt );
        _way = new Vector3( _way.x * c + _way.z * s , 0 , _way.z * c - _way.x * s ).normalized;
        float up = _climb * Mathf.SmoothStep( 0 , 1 , Seconds / .5f ) * ( 1 + .3f * Mathf.Sin( Seconds * 1.9f + _seed ) );
        Velocity = _way * speed + Vector3.up * ( up * speed + .35f * _half * Mathf.Exp( -Seconds * 3 ) );
        Position += Velocity * dt;
        _bank = Mathf.Lerp( _bank , Mathf.Clamp( Mathf.Atan2( speed * now , 9.8f ) * Mathf.Rad2Deg * 1.3f , -45 , 45 ) , 1 - Mathf.Exp( -dt * 5 ) );
        return new BirdBodyPose { position = Position , velocity = Velocity , facing = Velocity.magnitude > .2f ? Velocity : _way , effort = _effort , motion = BirdMotion.Flapping , bank = _bank };
    }
}
