using UnityEngine;

// The body's half of a full landing ( BirdLanding flies the path ), and of leaving again. One motion, laid
// out against the time left until the feet touch, then carried on by the weight of the bird on its legs.
// What each part does when comes from the kind of landing ( BirdLandingKind.cs ); how much , from the species.
public partial class BirdBody
{
    // The push of the feet on the perch: 0 in the air, 1 standing still, 2 to 4 as it lands. Lets a branch dip.
    public float PerchLoad { get; private set; }
    public bool  Settling  { get { return _since >= 0; } }

    private float _since = -1;                      // seconds since the feet touched. -1 = not settling
    private float _ahead , _tail , _stretch , _foot , _lift , _gaze , _raise , _neck , _roll , _split , _step;
    private Vector2 _hip , _hipVel;                 // where the hips are from the feet: forward , up. half wingspans
    private float _tipAngle , _tipVel , _reachLeg , _gait , _landBank;
    private bool  _wasLanding;
    private Vector3 _touchVel;
    private float _balance , _touchGaze , _fixed , _opened = 1;

    // true = this frame has been taken care of
    private bool StepLanding( float dt )
    {
        BirdSpeciesSO.Landing l = species.landing;
        bool coming = l.full && _pose.motion == BirdMotion.Landing && _pose.landIn > 0;
        if ( _pose.motion == BirdMotion.Perched && _wasLanding ) { _wasLanding = false; Touch(); }
        if ( coming ) { if ( !_wasLanding ) { _fixed = 0; _landBank = _bank; } _wasLanding = true; _since = -1; _leaving = -1; Approach( dt ); return true; }
        _wasLanding = false;
        if ( _since >= 0 && _pose.motion == BirdMotion.Perched ) {
            Settle( dt );
            if ( _since > l.settleSeconds * 1.36f && _pose.velocity.sqrMagnitude < 1e-4f && _split == 0 ) _since = -1;
            return true;
        }
        _since = -1;
        PerchLoad = _pose.motion == BirdMotion.Perched ? 1 : 0;
        _opened = Mathf.MoveTowards( _opened , 1 , dt * .4f );
        if ( _ahead == 0 && _tail == 0 && _stretch == 0 && _foot == 0 && _lift == 0 && _gaze == 0 && _reachLeg == 0 && _raise == 0 && _neck == 0 && _roll == 0 && _split == 0 && _step == 0 ) return false;
        // called off half way: let go of all of it
        _ahead = Mathf.MoveTowards( _ahead , 0 , dt * 2 ); _tail = Mathf.MoveTowards( _tail , 0 , dt * 2 ); _lift = Mathf.MoveTowards( _lift , 0 , dt * 4 );
        _stretch = Mathf.MoveTowards( _stretch , 0 , dt * .6f ); _foot = Mathf.MoveTowards( _foot , 0 , dt * 5 ); _gaze = Mathf.MoveTowards( _gaze , 0 , dt * 150 );
        _reachLeg = Mathf.MoveTowards( _reachLeg , 0 , dt * 260 ); _raise = Mathf.MoveTowards( _raise , 0 , dt * 3 );
        _neck = Mathf.MoveTowards( _neck , 0 , dt * 2.5f ); _roll = Mathf.MoveTowards( _roll , 0 , dt * 420 );
        _split = Mathf.MoveTowards( _split , 0 , dt * 5 ); _step = Mathf.MoveTowards( _step , 0 , dt * .8f );
        return false;
    }

    private static float Read( float[] y , float t ) { return y == null ? 0 : BirdLandingShape.Read( y , t ); }

    private void Approach( float dt )
    {
        BirdSpeciesSO s = species; BirdSpeciesSO.Landing l = s.landing; BirdLandingShape a = l.Shape;
        float left = Mathf.Max( 0 , _pose.landIn - _sinceSet ) , pace = .95f / Mathf.Max( .2f , l.brakeSeconds ) , t = left * pace;
        float freq = s.flapsPerSecond;

        // ── the beat ──
        // each beat has a moment to be back at the top: the start of the glide , then one before each braking stroke , then the touch
        int n = a.beats.Length , i = 0;                                     // i = the next of those moments
        while ( i < n - 1 && t <= a.beats[i] ) i++;
        bool free = i == 0 , gliding = a.glides && i == 1;                  // free = still beating as it likes
        float k = _phase - Mathf.Floor( _phase ) , go = 1 - k , time = Mathf.Max( .001f , ( t - a.beats[i] ) / pace ) , rate;
        float usual = freq * ( n == 1 ? Mathf.Lerp( 1 , a.pace , Mathf.SmoothStep( 0 , 1 , ( 1.3f - t ) / .6f ) ) : 1 );
        if ( gliding && _amp > .5f && k > .1f && k < .9f && go / time > freq * .5f ) gliding = false;
        if ( gliding ) {
            rate = 0;                                                       // held , at the top or bowed down
            float at = Mathf.Floor( _phase - a.glideAt + .5f ) + a.glideAt;
            float back = Mathf.SmoothStep( 0 , 1 , 1 - time / ( .5f / freq ) );      // and up again in time for the first stroke
            _phase = Ease( _phase , a.glideAt == 0 ? at : at + back * ( 1 - a.glideAt ) , 12 , dt );
        }
        else if ( free ) {                                                  // however many ordinary beats fit
            float want = usual * time;
            while ( go + .5f < want ) go += 1;
            rate = n > 1 && go < .2f && time > .3f ? 0 : Mathf.Min( go / time , Mathf.Max( usual , freq ) * 1.6f );
        }
        else {
            if ( go < .15f && time > .12f ) go += 1;
            rate = Mathf.Min( go / time , Mathf.Max( freq * 2.6f , 1.2f / time ) );
        }
        _phase += rate * dt;
        float amp = free ? n == 1 ? Mathf.Lerp( .95f , a.sizes[0] * l.brakeBeat , Mathf.SmoothStep( 0 , 1 , ( 1 - t ) / .6f ) ) : .95f
                  : gliding && time > .16f / pace ? a.glideSize : a.sizes[Mathf.Min( gliding ? 1 : i - 1 , a.sizes.Length - 1 )] * l.brakeBeat;
        _amp  = Ease( _amp , amp , amp == 0 ? 6 : 9 , dt );
        _fold = Ease( _fold , a.tuck != null ? Read( a.tuck , t ) * ( gliding ? 1 : .6f ) : gliding && time > .22f ? .10f : 0 , 8 , dt );

        // ── the body ──
        float quick = Mathf.Lerp( 5 , 24 , _fixed );         // starting close by it is thrown into the middle of all this: get there , don't snap
        Vector3 v = _pose.velocity;
        float climb  = Mathf.Atan2( v.y , Mathf.Max( .2f , new Vector2( v.x , v.z ).magnitude ) ) * Mathf.Rad2Deg;
        float follow = Mathf.SmoothStep( 0 , 1 , ( t - .3f ) / .6f );
        float whiffle = Mathf.Clamp01( _pose.over );
        _pitch   = Ease( _pitch   , Read( a.rear , t ) * l.rear + Mathf.Clamp( climb , -50 , 50 ) * .8f * follow * ( 1 - whiffle ) , quick , dt );
        _spread  = Ease( _spread  , Read( a.fan , t ) * l.tailFan , 14 , dt );
        _tail    = Ease( _tail    , Read( a.tail , t ) * l.tailBack * Mathf.Deg2Rad , 18 , dt );
        _ahead   = Ease( _ahead   , Read( a.wings , t ) * Mathf.Tan( l.wingsForward * Mathf.Deg2Rad ) , 18 , dt );
        _lift    = Ease( _lift    , Read( a.lift , t ) , 18 , dt );
        _raise   = Ease( _raise   , Read( a.raise , t ) * l.wingsRaised * Mathf.Deg2Rad , 22 , dt );
        _neck    = Ease( _neck    , Read( a.neck , t ) , 16 , dt );
        float reach = Read( a.legs , t ) , legs = a.down != null ? Read( a.down , t ) : reach * 1.6f;
        _legs     = Mathf.MoveTowards( _legs , Mathf.Clamp01( legs ) , dt * 6 );
        _reachLeg = Ease( _reachLeg , reach * l.legReach , quick * 2.5f , dt );
        float bend = s.standing.legsInFlight >= 1 ? .30f * Mathf.Sin( Mathf.PI * _legs ) : 0;      // long legs bend as they swing through
        _stretch  = Ease( _stretch , ( Mathf.Clamp01( ( reach - .15f ) * 1.6f ) * l.legStretch - bend ) * s.standing.legLength , 40 , dt );
        // toes up and open until the last moment , then flat on the perch
        _foot    = Mathf.Lerp( -12 * _legs , _reachLeg , Mathf.SmoothStep( 0 , 1 , 1 - t / .07f ) ) * Mathf.Deg2Rad;
        _sit     = 0;
        _split = Ease( _split , 0 , 10 , dt ); _step = Ease( _step , 0 , 10 , dt );

        // ── leaning , and rolling right over ──
        float lean = 1 - Mathf.Exp( -dt / Mathf.Max( .03f , s.heaviness * .6f ) );
        float side = _seed < .5f ? -1 : 1;
        _landBank = Mathf.Lerp( _landBank , _pose.bank * ( 1 - whiffle ) , lean );
        _roll = Ease( _roll , side * 158 * whiffle , 22 , dt );
        _bank = _landBank + _roll;
        _turn = Mathf.Lerp( _turn , Mathf.Clamp( _pose.bank * Mathf.Deg2Rad * 1.1f , -1 , 1 ) * ( 1 - whiffle ) , lean );

        // the stroke still lifts it , less and less so the feet arrive where they should
        float w = 2 * Mathf.PI * Mathf.Max( .3f , freq ) , g = s.flap.lift * w * w * .5f , beating = Mathf.Clamp01( rate / freq );
        int steps = Mathf.Clamp( Mathf.CeilToInt( w * dt / .3f ) , 3 , 12 ); float h = Mathf.Min( dt , .1f ) / steps;
        for ( int j = 0; j < steps; j++ ) {
            float p = Push( _phase , s.flap.downShare ) / ( .5f * s.flap.downShare );
            _heaveVel += ( g * _amp * beating * ( p - 1 ) - _heaveVel * w * .28f - _heave * w * w * .07f ) * h;
            _heave    += _heaveVel * h;
        }
        float ride = _heave * Mathf.SmoothStep( 0 , 1 , t / .9f );
        PerchLoad  = 0;

        float size = s.wingspan * .5f * scale;
        Face( _pose.facing , dt , 10 );
        // eyes on the perch the whole way in
        Vector3 eyes = DrawnPosition + DrawnRotation * new Vector3( 0 , .03f , s.standing.neck.y ) * size + Vector3.up * .1f * size , to = _pose.perch - eyes;
        float down = Mathf.Atan2( -to.y , Mathf.Max( .12f * size , new Vector2( to.x , to.z ).magnitude ) ) * Mathf.Rad2Deg;
        _gaze  = Ease( _gaze , Mathf.Clamp( down , -14 , a.gazeDown ) , 14 , dt );
        _fixed = Mathf.MoveTowards( _fixed , 1 , dt * 2.5f );
        _slip *= Mathf.Exp( -dt * 9 );
        _touchVel = _pose.velocity / size;
        Place( _pose.position + _pose.velocity * Mathf.Min( _sinceSet , .1f ) + _slip , ride , 0 );
        _wasPerched = false;
        _look = Ease( _look , 0 , 8 , dt ); _lookTo = 0;
        _opened = 0;
    }

    private void Touch()
    {
        BirdSpeciesSO.Landing l = species.landing;
        _since = 0; _gait = 0;
        _hip   = species.TouchLeg;
        Vector3 rel = _touchVel - _pose.velocity / ( species.wingspan * .5f * scale );      // against the feet , which may still be running
        float ahead = Mathf.Clamp( Vector3.Dot( rel , new Vector3( _facing.x , 0 , _facing.z ).normalized ) , 0 , 5 );
        // the legs turn some of the forward speed into a push down on the perch
        _hipVel   = new Vector2( ahead * .85f , Mathf.Clamp( _touchVel.y , -3 , .5f ) - ahead * .45f );
        _tipAngle = _pitch - species.standing.upright;
        _tipVel   = -ahead * 205 * l.tip;
        _touchGaze = l.Shape.gazeDown > 20 ? Mathf.Max( _gaze , 25 ) : _gaze;
        _lookTimer = l.settleSeconds * .62f;
        _lookTo = 0;
        _touchAmp = _amp; _touchFold = _fold;
    }
    private float _touchAmp , _touchFold;

    private void Settle( float dt )
    {
        BirdSpeciesSO s = species; BirdSpeciesSO.Landing l = s.landing; BirdLandingShape a = l.Shape;
        _since += dt;
        float t = _since , f = t * 1.5f / Mathf.Max( .2f , l.settleSeconds );
        float size = s.wingspan * .5f * scale , stand = s.standing.legLength , load = 1;

        // ── weight on the legs: they bend , the body swings over the feet , tips forward and comes back ──
        // short legs are quicker about it
        float stiff = Mathf.Clamp( .15f / Mathf.Max( .03f , stand ) , .5f , 1.6f ) , soft = Mathf.Sqrt( stiff );
        int n = Mathf.Clamp( Mathf.CeilToInt( dt / .004f ) , 1 , 24 ); float h = Mathf.Min( dt , .1f ) / n;
        for ( int i = 0; i < n; i++ ) {
            float ax = -118 * stiff * _hip.x - 12.5f * soft * _hipVel.x , ay = -260 * stiff * ( _hip.y - stand ) - 21 * soft * _hipVel.y;
            if ( _hip.y < stand * .5f ) ay += 2600 * ( stand * .5f - _hip.y );
            _hipVel += new Vector2( ax , ay ) * h; _hip += _hipVel * h;
            _tipVel += ( -46 * _tipAngle - 8.2f * _tipVel ) * h; _tipAngle += _tipVel * h;
            load = 1 + ay / 14f;
        }
        PerchLoad = Mathf.Clamp( load , 0 , 5 );
        _pitch = s.standing.upright + _tipAngle;

        // ── running it off: one foot after the other , as long as there is ground going by ──
        float run = new Vector2( _pose.velocity.x , _pose.velocity.z ).magnitude / size;
        if ( a.hops ) { _split = Mathf.MoveTowards( _split , 0 , dt * 3 ); _step = 0; }
        else {
            float stride = Mathf.Max( .05f , l.stride ) , fade = Mathf.Clamp01( run / ( stride * 2.2f ) );
            _gait += run * dt / ( 2 * stride );
            float swing = Mathf.Asin( Mathf.Min( .75f , stride * .5f / stand ) ) , c = 2 * Mathf.PI * _gait;
            _split = Mathf.MoveTowards( _split , fade * swing * Mathf.Sin( c ) , dt * 14 );
            _step  = Mathf.MoveTowards( _step  , -fade * .34f * stand * Mathf.Cos( c ) , dt * 5 );
            if ( fade == 0 && Mathf.Abs( _split ) < .002f && Mathf.Abs( _step ) < .001f ) _split = _step = 0;
            _pitch += fade * 5;
        }

        // ── wings: still high as it touches , finish that beat small , once more for balance , then fold ──
        _phase   = Mathf.Floor( _phase + .25f );
        _balance = a.dips * ( .38f * Hump( f , .04f , .34f ) + .27f * Hump( f , .30f , .56f ) );
        if ( a.flaps > 0 ) _balance += a.flaps * Mathf.SmoothStep( 0 , 1 , ( f - a.flapFrom ) / ( a.flapTo - a.flapFrom ) );
        float folding = Mathf.SmoothStep( 0 , 1 , ( f - a.foldFrom ) / ( a.foldTo - a.foldFrom ) );
        _amp   = Mathf.Lerp( _touchAmp , a.sizeAfter , Mathf.SmoothStep( 0 , 1 , f / .30f ) ) * ( 1 - Mathf.SmoothStep( 0 , 1 , ( f - a.foldFrom - .2f * ( a.foldTo - a.foldFrom ) ) / ( ( a.foldTo - a.foldFrom ) * .75f ) ) );
        // they never quite hold still: the wing tips keep feeling for the air until it stands
        float feel = ( .035f * Mathf.Sin( t * 17 + _seed * 9 ) + .03f * Mathf.Sin( t * 11.3f + 2 ) ) * Hump( f , .08f , a.foldTo ) * a.sways;
        float half = Mathf.Lerp( _touchFold , a.half , Mathf.SmoothStep( 0 , 1 , f / Mathf.Max( .1f , Mathf.Min( .3f , a.foldFrom ) ) ) );
        _fold  = s.standing.foldWings ? Mathf.Max( half + feel , folding ) : 0;
        _sit   = Mathf.Clamp01( ( f - a.sitFrom ) / ( a.sitTo - a.sitFrom ) );
        // wings only go down against the body once they are nearly shut , or they would sweep through the branch
        if ( s.standing.foldWings ) _sit = Mathf.Min( _sit , Mathf.Clamp01( ( _fold - .62f ) / .34f ) );
        _ahead = Mathf.Tan( l.wingsForward * Mathf.Deg2Rad ) * a.wings[0] * ( 1 - Mathf.SmoothStep( 0 , 1 , f / Mathf.Min( .5f , a.foldTo ) ) );
        _raise = l.wingsRaised * Mathf.Deg2Rad * a.raise[0] * ( 1 - Mathf.SmoothStep( 0 , 1 , f / a.raiseEnd ) );
        _lift  = Mathf.Lerp( a.lift[0] , a.lift[2] , Mathf.SmoothStep( 0 , 1 , f / .08f ) ) * ( 1 - Mathf.SmoothStep( 0 , 1 , ( f - .10f ) / .35f ) );
        _neck  = a.neck == null ? 0 : Mathf.Lerp( a.neck[0] , 2 , Mathf.SmoothStep( 0 , 1 , f / 1.1f ) );

        // ── it sways to keep its balance; the last thing it does is shuffle the wings into place ──
        float side   = _seed < .5f ? -1 : 1 , sway = a.sways * side * 7 * Mathf.Sin( f * 9.5f ) * Mathf.Exp( -f * 2.6f );
        float from   = Mathf.Max( a.sitTo + .15f , 1.0f ) , shake = a.shuffles * Hump( f , from , from + .5f ) , shiver = shake * Mathf.Sin( ( f - from ) * 42 );
        if ( s.standing.foldWings ) { _sit -= .10f * shake + .035f * shiver; _fold -= .10f * shake + .04f * shiver; }
        _pitch += -5 * a.shuffles * Hump( f , from - .06f , from + .48f );
        _roll  = Ease( _roll , 0 , 14 , dt );
        _landBank = Mathf.Lerp( _landBank , sway + side * 3.2f * shiver , 1 - Mathf.Exp( -dt * 25 ) );
        _bank  = _landBank + _roll;
        _turn  = Mathf.Lerp( _turn , -sway / 28 , 1 - Mathf.Exp( -dt * 18 ) );

        // ── the tail works as a counterweight: held back , or thrown up as the weight comes on , shut last ──
        const float D = Mathf.Deg2Rad;
        float shut = Mathf.Max( .5f , a.foldTo );
        _spread = Mathf.Lerp( a.fan[0] * l.tailFan , .05f , Mathf.SmoothStep( 0 , 1 , ( f - .3f * shut ) / shut ) ) + .45f * shake;
        float bob = f - a.sitTo;
        _tail   = l.tailBack * D * ( a.tail[0] * ( 1 - Mathf.SmoothStep( 0 , 1 , f / .9f ) ) + ( l.tailUp > 0 ? 0 : .35f ) * Hump( f , .10f , .55f ) )
                + l.tailUp * D * Hump( f , -.04f , 1.15f ) * Mathf.SmoothStep( 0 , 1 , f / .12f )
                - l.tailBob * D * ( bob > 0 ? Mathf.Sin( bob * 15 ) * Mathf.Exp( -bob * 1.6f ) : 0 ) * ( 1 - Mathf.SmoothStep( 0 , 1 , ( t / l.settleSeconds - 1.1f ) / .24f ) )
                - .3f * l.tailBack * D * a.shuffles * Hump( f , from + .03f , from + .43f );

        _legs = 1;
        _heave = _heaveVel = 0;
        // eyes stay on its feet until it has its balance , then the head comes up and it looks about
        _gaze  = Mathf.Lerp( _touchGaze , -6 * Hump( f , .55f , 1.5f ) , Mathf.SmoothStep( 0 , 1 , ( f - Mathf.Min( .30f , a.foldTo * .5f ) ) / .42f ) );
        _fixed = 1;

        // the leg runs from the hip to the foot , wherever the hip is. Striding out they need a little more length
        _reachLeg = Mathf.Atan2( -_hip.x , _hip.y ) * Mathf.Rad2Deg;
        _stretch  = _hip.magnitude - stand + stand * ( 1 / Mathf.Cos( _split ) - 1 );
        _foot     = _reachLeg * D;

        Face( _pose.facing , dt , 10 );
        Vector3 hip = Quaternion.AngleAxis( -_pitch , Vector3.right ) * new Vector3( 0 , s.standing.hip.y , s.standing.hip.z );
        Quaternion level = Quaternion.LookRotation( new Vector3( _facing.x , 0 , _facing.z ) , Vector3.up );
        Vector3 at = _pose.position + level * ( new Vector3( 0 , _hip.y , _hip.x ) - hip ) * size;
        if ( !_wasPerched ) { _slip = Vector3.ClampMagnitude( DrawnPosition + _touchVel * size * dt - at , size * .5f ); _wasPerched = true; }
        _slip *= Mathf.Exp( -dt * 12 );
        Place( at + _slip , 0 , Smooth( Mathf.Clamp01( _sit ) ) );
        Look( s , DrawnRotation , dt );
        _opened = 0;
    }
    private static float Hump( float x , float a , float b ) { return x <= a || x >= b ? 0 : .5f - .5f * Mathf.Cos( 2 * Mathf.PI * ( x - a ) / ( b - a ) ); }

    private void Face( Vector3 to , float dt , float rate )
    {
        to.y = 0;
        if ( to.sqrMagnitude < 1e-6f ) return;
        Vector3 f = _facing; f.y *= Mathf.Exp( -dt * 6 );
        _facing = Vector3.Slerp( f , to.normalized , 1 - Mathf.Exp( -dt * rate ) ).normalized;
    }

    // a hummingbird beats almost level , so its wings have to turn back up as they shut or they hang straight down
    private float Raised { get { return Mathf.Max( _raise , -species.flap.tilt * Mathf.Deg2Rad * Mathf.Clamp01( _fold * 1.6f ) ); } }

    private void Place( Vector3 at , float heave , float sit )
    {
        float size = species.wingspan * .5f * scale;
        DrawnRotation = Quaternion.LookRotation( _facing , Vector3.up ) * Quaternion.AngleAxis( -_bank , Vector3.forward ) * Quaternion.AngleAxis( -_pitch , Vector3.right );
        DrawnPosition = at + Vector3.up * ( heave * size );
        const float D = Mathf.Deg2Rad;
        matrix = Matrix4x4.TRS( DrawnPosition , DrawnRotation , Vector3.one * size );
        beat   = new Vector4( _phase + _balance , _amp , _fold , _turn );
        body   = new Vector4( _spread , _seed , sit , Mathf.Clamp( heave * .3f , -.06f , .06f ) );
        stand  = new Vector4( _look * D , ( _pitch * Mathf.Cos( _roll * D ) + _gaze ) * _fixed * D , Mathf.Lerp( 80 , _pitch - _reachLeg , Smooth( _legs ) ) * D , Smooth( _legs ) );
        more   = new Vector4( -Raised , 1 , 1 , _lift );
        land   = new Vector4( _ahead , _tail , _stretch , _foot );
        step   = new Vector4( _split , _step , _neck , _roll * .9f * D );
    }

    // ── leaving ──
    // It crouches , throws its wings up and jumps; the first beats are the deepest it makes. The brain just starts
    // flying: the body holds on to the perch for a moment and then catches up.
    private float _leaving = -1;
    private Vector3 _leftFrom;
    private const float BEATS = 2.6f;

    private float Crouch { get { return Mathf.Clamp( .05f + .16f * species.heaviness , .07f , .2f ); } }

    private void Leave() { _leaving = 0; _leftFrom = DrawnPosition; _phase = Mathf.Floor( _phase ) + .92f; }

    // how far along: 0 = crouching , 1 = flying. Says where to draw it and how to hold the parts
    private void Leaving( float dt , ref Vector3 at , ref float rate , float freq )
    {
        float c = Crouch , size = species.wingspan * .5f * scale , leg = species.standing.legLength;
        _leaving += dt;
        float u = _leaving / c , jump = Mathf.SmoothStep( 0 , 1 , ( u - .8f ) / 2.2f );
        Vector3 held = _leftFrom - Vector3.up * ( leg * .42f * size * Hump( u , 0 , 1.7f ) );
        at = Vector3.Lerp( held , at , jump );
        // wings go up during the crouch , and come down hard with the jump
        rate = u < 1 ? .08f / c : freq * 1.35f;
        PerchLoad = u < 1.3f ? 1 + 2.2f * Hump( u , .5f , 1.3f ) : 0;
        if ( _leaving > c + BEATS / Mathf.Max( .5f , freq * 1.35f ) ) _leaving = -1;
    }
}
