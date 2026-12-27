using UnityEngine;

// The body's half of a full landing ( BirdLanding flies the path ). One motion, laid out against the time
// left until the feet touch, then carried on by the weight of the bird on its legs.
//
// Taken from photographs of a barn owl landing and from studies of eagles , hawks , pigeons and finches:
//   glide up at the perch · rear up while the wings beat twice, level, against the air ·
//   legs swing out with the last downstroke · touch with the wings high ·
//   tip forward over bent legs, wings still open for balance · fold slowly, tail last
public partial class BirdBody
{
    // The push of the feet on the perch: 0 in the air, 1 standing still, 2 to 4 as it lands. Lets a branch dip.
    public float PerchLoad { get; private set; }
    public bool  Settling  { get { return _since >= 0; } }

    private float _since = -1;                      // seconds since the feet touched. -1 = not settling
    private float _ahead , _tail , _stretch , _foot , _lift , _gaze;
    private Vector2 _hip , _hipVel;                 // where the hips are from the feet: forward , up. half wingspans
    private float _tipAngle , _tipVel , _reachLeg;

    // ── seconds left , at an ordinary pace ──                     touch                                                        cruise
    private static readonly float[] T     = {                        0 ,  .08f ,  .16f ,  .25f ,  .36f ,  .48f ,  .64f ,  .84f , 1.05f , 1.4f };
    private static readonly float[] REAR  = { BirdSpeciesSO.TOUCH_REAR ,  .96f ,   1f  ,  .95f ,  .80f ,  .64f ,  .47f ,  .26f ,  .08f ,   0  };
    private static readonly float[] FAN   = {                     1.5f , 1.6f  , 1.65f , 1.6f  , 1.4f  , 1.1f  ,  .8f  ,  .55f ,  .4f  , .35f };
    private static readonly float[] TAIL  = {                      .75f ,  .9f ,   1f  ,   1f  ,  .8f  ,  .5f  ,  .15f , -.22f , -.2f  ,   0  };
    private static readonly float[] WINGS = {                      .55f ,  .7f ,  .95f ,   1f  ,  .85f ,  .65f ,  .5f  ,  .2f  ,   0   ,   0  };
    private static readonly float[] LEGS  = { BirdSpeciesSO.TOUCH_LEG / 76f , .97f , 1f , .72f ,  .28f ,  .04f ,   0   ,   0   ,   0   ,   0  };
    private static readonly float[] LIFT  = {                      .55f ,  .8f ,   1f  ,  .8f  ,  .45f ,  .25f ,  .1f  ,   0   ,   0   ,   0  };
    private const float GLIDE = 1.5f , BEAT1 = .88f , BEAT2 = .44f;       // where the glide , the first braking beat and the last one start

    // a smooth line through the numbers above
    private static float Read( float[] y , float t )
    {
        int n = T.Length - 1;
        if ( t <= T[0] ) return y[0];
        if ( t >= T[n] ) return y[n];
        int i = 0; while ( t > T[i + 1] ) i++;
        float h = T[i + 1] - T[i] , u = ( t - T[i] ) / h , u2 = u * u , u3 = u2 * u;
        float a = i == 0     ? ( y[1] - y[0] ) / h     : ( y[i + 1] - y[i - 1] ) / ( T[i + 1] - T[i - 1] );
        float b = i == n - 1 ? 0                       : ( y[i + 2] - y[i] )     / ( T[i + 2] - T[i] );
        return y[i] * ( 2 * u3 - 3 * u2 + 1 ) + h * a * ( u3 - 2 * u2 + u ) + y[i + 1] * ( 3 * u2 - 2 * u3 ) + h * b * ( u3 - u2 );
    }

    // true = this frame has been taken care of
    private bool StepLanding( float dt )
    {
        BirdSpeciesSO.Landing l = species.landing;
        bool coming = l.full && _pose.motion == BirdMotion.Landing && _pose.landIn > 0;
        if ( _pose.motion == BirdMotion.Perched && _wasLanding ) { _wasLanding = false; Touch(); }
        if ( coming ) { _wasLanding = true; _since = -1; Approach( dt ); return true; }
        _wasLanding = false;
        if ( _since >= 0 && _pose.motion == BirdMotion.Perched ) {
            Settle( dt );
            if ( _since > l.settleSeconds + .5f ) _since = -1;
            return true;
        }
        _since = -1;
        PerchLoad = _pose.motion == BirdMotion.Perched ? 1 : 0;
        if ( _ahead == 0 && _tail == 0 && _stretch == 0 && _foot == 0 && _lift == 0 && _gaze == 0 && _reachLeg == 0 ) return false;
        // called off half way: let go of all of it
        _ahead = Mathf.MoveTowards( _ahead , 0 , dt * 2 ); _tail = Mathf.MoveTowards( _tail , 0 , dt * 2 ); _lift = Mathf.MoveTowards( _lift , 0 , dt * 4 );
        _stretch = Mathf.MoveTowards( _stretch , 0 , dt * .6f ); _foot = Mathf.MoveTowards( _foot , 0 , dt * 5 ); _gaze = Mathf.MoveTowards( _gaze , 0 , dt * 150 );
        _reachLeg = Mathf.MoveTowards( _reachLeg , 0 , dt * 260 );
        return false;
    }
    private bool _wasLanding;

    private void Approach( float dt )
    {
        BirdSpeciesSO s = species; BirdSpeciesSO.Landing l = s.landing;
        float left = Mathf.Max( 0 , _pose.landIn - _sinceSet ) , t = left * .95f / Mathf.Max( .2f , l.brakeSeconds );
        float freq = s.flapsPerSecond;

        // ── the beat ──
        // each beat has a moment to be back at the top: the start of the glide , then one before each braking stroke , then the touch
        float top = t > GLIDE ? GLIDE : t > BEAT1 ? BEAT1 : t > BEAT2 ? BEAT2 : 0;
        float k = _phase - Mathf.Floor( _phase ) , go = 1 - k , time = Mathf.Max( .001f , ( t - top ) * l.brakeSeconds / .95f ) , rate;
        bool  gliding = t <= GLIDE && t > BEAT1 && ( _amp < .5f || k < .1f || k > .9f || go / time < freq * .5f );
        if ( t > GLIDE ) {                                                  // however many ordinary beats fit
            float want = freq * time;
            while ( go + .5f < want ) go += 1;
            rate = go < .2f && time > .3f ? 0 : Mathf.Min( go / time , freq * 1.6f );
        }
        else if ( gliding ) { rate = 0; _phase = Ease( _phase , Mathf.Floor( _phase + .5f ) , 12 , dt ); }
        else {
            if ( go < .15f && time > .2f ) go += 1;
            rate = Mathf.Min( go / time , freq * 1.9f );
        }
        _phase += rate * dt;
        float amp = t > GLIDE ? .95f : t > 1.04f ? 0 : t > BEAT2 ? .9f : l.brakeBeat;
        _amp  = Ease( _amp , amp , amp == 0 ? 6 : 9 , dt );
        _fold = Ease( _fold , gliding && t > 1.1f ? .10f : 0 , 8 , dt );       // the wings draw in a little for the swoop

        // ── the body ──
        Vector3 v = _pose.velocity;
        float climb  = Mathf.Atan2( v.y , Mathf.Max( .2f , new Vector2( v.x , v.z ).magnitude ) ) * Mathf.Rad2Deg;
        float follow = Mathf.SmoothStep( 0 , 1 , ( t - .3f ) / .6f );
        float pitch  = Read( REAR , t ) * l.rear + climb * .8f * follow;
        _pitch   = Ease( _pitch , pitch , 24 , dt );
        _spread  = Ease( _spread  , Read( FAN , t ) , 14 , dt );
        _tail    = Ease( _tail    , Read( TAIL , t ) * l.tailDown * Mathf.Deg2Rad , 18 , dt );
        _ahead   = Ease( _ahead   , Read( WINGS , t ) * Mathf.Tan( l.wingsForward * Mathf.Deg2Rad ) , 18 , dt );
        _lift    = Ease( _lift    , Read( LIFT , t ) , 18 , dt );
        float legs = Mathf.Clamp01( Read( LEGS , t ) );
        _legs    = Mathf.Clamp01( legs * 1.6f );
        _reachLeg = legs * l.legReach;
        _stretch = Mathf.Clamp01( ( legs - .15f ) * 1.6f ) * l.legStretch * s.standing.legLength;
        // toes up and open until the last moment , then flat on the perch
        _foot    = Mathf.Lerp( -12 * _legs , _reachLeg , Mathf.SmoothStep( 0 , 1 , 1 - t / .07f ) ) * Mathf.Deg2Rad;
        _sit     = 0;

        float lean = 1 - Mathf.Exp( -dt / Mathf.Max( .03f , s.heaviness * .6f ) );
        _bank = Mathf.Lerp( _bank , _pose.bank , lean );
        _turn = Mathf.Lerp( _turn , Mathf.Clamp( _pose.bank * Mathf.Deg2Rad * 1.1f , -1 , 1 ) , lean );

        // the stroke still lifts it , less and less so the feet arrive where they should
        float w = 2 * Mathf.PI * Mathf.Max( .3f , freq ) , h = Mathf.Min( dt , .1f ) / 3 , g = s.flap.lift * w * w * .5f;
        float beating = Mathf.Clamp01( rate / freq );
        for ( int i = 0; i < 3; i++ ) {
            float p = Push( _phase , s.flap.downShare ) / ( .5f * s.flap.downShare );
            _heaveVel += ( g * _amp * beating * ( p - 1 ) - _heaveVel * w * .28f - _heave * w * w * .07f ) * h;
            _heave    += _heaveVel * h;
        }
        float ride = _heave * Mathf.SmoothStep( 0 , 1 , t / .9f );
        PerchLoad  = 0;

        float size = s.wingspan * .5f * scale;
        Face( _pose.facing , dt , 10 );
        // eyes on the perch the whole way in
        _gaze = Ease( _gaze , Mathf.Lerp( 0 , 34 , Mathf.SmoothStep( 0 , 1 , 1 - ( t - .1f ) / .9f ) ) , 8 , dt );
        _slip *= Mathf.Exp( -dt * 9 );
        _touchVel = _pose.velocity / size;
        Place( _pose.position + _pose.velocity * Mathf.Min( _sinceSet , .1f ) + _slip , ride , 0 );
        _wasPerched = false;
        _look = Ease( _look , 0 , 8 , dt ); _lookTo = 0;
    }
    private Vector3 _touchVel;

    private void Touch()
    {
        _since = 0;
        _hip   = species.TouchLeg;
        float ahead = Mathf.Clamp( Vector3.Dot( _touchVel , new Vector3( _facing.x , 0 , _facing.z ).normalized ) , 0 , 5 );
        // the legs turn some of the forward speed into a push down on the perch
        _hipVel   = new Vector2( ahead * .85f , Mathf.Clamp( _touchVel.y , -3 , .5f ) - ahead * .45f );
        _tipAngle = _pitch - species.standing.upright;
        _tipVel   = -ahead * 205 * species.landing.tip;
        _lookTimer = species.landing.settleSeconds;
        _lookTo = 0;
    }

    private void Settle( float dt )
    {
        BirdSpeciesSO s = species; BirdSpeciesSO.Landing l = s.landing;
        if ( _since < 0 ) return;
        _since += dt;
        float t = _since , f = t * 1.5f / Mathf.Max( .3f , l.settleSeconds );

        // ── weight on the legs: they bend , the body swings over the feet , tips forward and comes back ──
        float stand = s.standing.legLength , load = 1;
        int n = Mathf.Clamp( Mathf.CeilToInt( dt / .004f ) , 1 , 24 ); float h = Mathf.Min( dt , .1f ) / n;
        for ( int i = 0; i < n; i++ ) {
            float ax = -118 * _hip.x - 12.5f * _hipVel.x , ay = -260 * ( _hip.y - stand ) - 21 * _hipVel.y;
            if ( _hip.y < stand * .5f ) ay += 2600 * ( stand * .5f - _hip.y );
            _hipVel += new Vector2( ax , ay ) * h; _hip += _hipVel * h;
            _tipVel += ( -46 * _tipAngle - 8.2f * _tipVel ) * h; _tipAngle += _tipVel * h;
            load = 1 + ay / 14f;
        }
        PerchLoad = Mathf.Clamp( load , 0 , 5 );
        _pitch = s.standing.upright + _tipAngle;

        // ── wings: stay up , one small beat for balance , then fold ──
        float beat = Mathf.Clamp01( ( f - .05f ) / .55f );
        _phase   = Mathf.Floor( _phase + .25f );
        _balance = .25f * Mathf.Sin( Mathf.PI * Mathf.SmoothStep( 0 , 1 , beat ) );        // half way down and up again
        _amp   = Mathf.Lerp( l.brakeBeat , .62f , Mathf.SmoothStep( 0 , 1 , f / .3f ) ) * ( 1 - Mathf.SmoothStep( 0 , 1 , ( f - .75f ) / .5f ) );
        _fold  = Mathf.Max( .38f * Mathf.SmoothStep( 0 , 1 , f / .16f ) , Mathf.SmoothStep( 0 , 1 , ( f - .42f ) / .66f ) );
        _sit   = Mathf.Clamp01( ( f - .74f ) / .8f );
        _ahead = Mathf.Tan( l.wingsForward * Mathf.Deg2Rad ) * .55f * ( 1 - Mathf.SmoothStep( 0 , 1 , f / .5f ) );
        _lift  = Mathf.Lerp( .55f , 1 , Mathf.SmoothStep( 0 , 1 , f / .08f ) ) * ( 1 - Mathf.SmoothStep( 0 , 1 , ( f - .16f ) / .4f ) );

        // ── the tail works as a counterweight and shuts last ──
        _spread = Mathf.Lerp( 1.5f , .05f , Mathf.SmoothStep( 0 , 1 , ( f - .35f ) / 1.15f ) );
        _tail   = l.tailDown * Mathf.Deg2Rad * ( .75f * ( 1 - Mathf.SmoothStep( 0 , 1 , f / .9f ) ) );

        _legs = 1; _bank = Ease( _bank , 0 , 8 , dt ); _turn = Ease( _turn , 0 , 8 , dt );
        _heave = _heaveVel = 0;
        _gaze = 34 * ( 1 - Mathf.SmoothStep( 0 , 1 , ( f - .35f ) / .6f ) );

        // the leg runs from the hip to the foot , wherever the hip is
        _reachLeg = Mathf.Atan2( -_hip.x , _hip.y ) * Mathf.Rad2Deg;
        _stretch  = _hip.magnitude - stand;
        _foot     = _reachLeg * Mathf.Deg2Rad;

        Face( _pose.facing , dt , 10 );
        float size = s.wingspan * .5f * scale;
        Vector3 hip = Quaternion.AngleAxis( -_pitch , Vector3.right ) * new Vector3( 0 , s.standing.hip.y , s.standing.hip.z );
        Quaternion level = Quaternion.LookRotation( new Vector3( _facing.x , 0 , _facing.z ) , Vector3.up );
        Vector3 at = _pose.position + level * ( new Vector3( 0 , _hip.y , _hip.x ) - hip ) * size;
        if ( !_wasPerched ) { _slip = Vector3.ClampMagnitude( DrawnPosition + _touchVel * size * dt - at , size * .5f ); _wasPerched = true; }
        _slip *= Mathf.Exp( -dt * 12 );
        Place( at + _slip , 0 , Smooth( _sit ) );
        Look( s , DrawnRotation , dt );
    }
    private float _balance;

    private void Face( Vector3 to , float dt , float rate )
    {
        to.y = 0;
        if ( to.sqrMagnitude < 1e-6f ) return;
        Vector3 f = _facing; f.y *= Mathf.Exp( -dt * 6 );
        _facing = Vector3.Slerp( f , to.normalized , 1 - Mathf.Exp( -dt * rate ) ).normalized;
    }

    private void Place( Vector3 at , float heave , float sit )
    {
        float size = species.wingspan * .5f * scale;
        DrawnRotation = Quaternion.LookRotation( _facing , Vector3.up ) * Quaternion.AngleAxis( -_bank , Vector3.forward ) * Quaternion.AngleAxis( -_pitch , Vector3.right );
        DrawnPosition = at + Vector3.up * ( heave * size );
        const float D = Mathf.Deg2Rad;
        matrix = Matrix4x4.TRS( DrawnPosition , DrawnRotation , Vector3.one * size );
        beat   = new Vector4( _phase + _balance , _amp , _fold , _turn );
        body   = new Vector4( _spread , _seed , sit , Mathf.Clamp( heave * .3f , -.06f , .06f ) );
        stand  = new Vector4( _look * D , ( _pitch + _gaze ) * D , Mathf.Lerp( 80 , _pitch - _reachLeg , Smooth( _legs ) ) * D , Smooth( _legs ) );
        more   = new Vector4( 0 , 1 , Smooth( Mathf.Clamp01( _pitch / 32f ) ) , _lift );
        land   = new Vector4( _ahead , _tail , _stretch , _foot );
    }
}
