// Taking off ( _Locked 1 ) : the feathers sucked back onto the bird ( WingShader + BodyShader2 ).
//
// Worked out exactly over the frame : a critically damped spring that stiffens the longer it's been since take off
// ( the suck ), so it lands the same at 15 fps as at 144 ( the old way pulled once a frame : slow frames overshot
// and never settled ). Matches the old pull at 60 fps , each feather its own speed like before.
//
// In the world , not riding along with the bird : measured from where its spot really was last frame ( feather.ogUp ,
// kept every frame ) and how far the spot really moved since , with the feather's own momentum , so it falls behind
// a fast bird and gets dragged after it.
//
// Needs _Time , _DT , _LockStartTime , _ReturnToLockForce , _ReturnToLockTimeMultiplier , hash()

#ifndef FEATHER_TAKE_OFF
#define FEATHER_TAKE_OFF

float _ExactTakeOff; // 1 = this , 0 = the old once-a-frame pull ( FullBird's Exact Take Off )

// forcePos + vel ( vel's in tenths : forcePos += vel * dt * .1 ) moved on over this frame.
// lastLockPos : where its spot was last frame. swirl : the curl noise
void FeatherTakeOff( uint pID , float3 lockPos , float3 lastLockPos , inout float3 forcePos , inout float3 vel , float3 swirl )
{
    float dt = max( _DT , 0 );
    float t  = max( _Time - _LockStartTime , 0 );

    // how far the spot really moved this frame ( a huge jump's a teleport / the first frame : not a speed )
    float3 spotVel = dt > 0 ? ( lockPos - lastLockPos ) / dt : 0;
    if ( length( spotVel ) > 500 ) { spotVel = 0; lastLockPos = lockPos; }

    // how hard it's pulled ( per second ) : grows with the time since take off , each feather its own rate
    float w = sqrt( max( _ReturnToLockForce , 0 ) * 6 ) * _ReturnToLockTimeMultiplier * t * ( hash( float( pID ) ) * .6 + .4 );
    w = max( w , .001 );

    // from where its spot was , moving the way it is compared to the spot
    float3 rel  = forcePos - lastLockPos;
    float3 relV = vel * .1 - spotVel;

    relV -= swirl * 1.8 * dt; // the swirl ( the old vel -= c * .3 a frame , at 60 fps )

    // critically damped spring , exactly : x = ( x0 + ( v0 + w x0 ) t ) e^-wt
    float  e = exp( -w * dt );
    float3 a = relV + w * rel;

    float3 newRel  = ( rel + a * dt ) * e;
    float3 newRelV = ( relV - w * a * dt ) * e;

    forcePos = lockPos + newRel;
    vel      = ( newRelV + spotVel ) * 10;
}

#endif
