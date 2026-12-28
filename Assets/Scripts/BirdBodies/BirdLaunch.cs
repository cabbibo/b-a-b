using UnityEngine;

// The ways a bird can get into the air. BirdSpeciesSO.takeOff says which is whose.
public enum BirdTakeOffKind
{
    Leap,       // down , then forward and up off both legs , trailing them behind ( herons , owls , crows )
    Spring,     // straight up off the legs , several deep beats almost on its tail , then over and away ( songbirds , ducks )
    Drop,       // lets go , falls with the wings half shut , opens them and swings up out of it ( swallows , falcons )
    Run,        // runs for it , over ground or over the water , two steps to every beat , until the wings carry it ( geese , condors , albatrosses )
    Lift,       // the wings are going before the feet let go , and it rises off the spot ( hummingbirds , butterflies )
}

// The other half of BirdLanding: a bird that was sitting gets away. It flies the path; how the bird holds itself
// on the way is the body's own business ( BirdBodyLeaving.cs ).
//
//   launch.Begin( body , direction , .3f );                      the kind of the species
//   launch.Begin( body , direction , .3f , BirdTakeOffKind.Run );
//   each frame: body.SetPose( launch.Step( Time.deltaTime ) );
//
// Once launch.Away is true a brain can take over from launch.Position and launch.Velocity.
public class BirdLaunch
{
    public Vector3 Position { get; private set; }
    public Vector3 Velocity { get; private set; }
    public float   Seconds  { get; private set; }       // since it made up its mind

    // ── what the body reads ──
    public BirdTakeOffKind Kind;
    public BirdPerch On;
    public float Crouch;            // seconds of getting ready
    public float Off;               // when the feet come off
    public float Strength = 1;      // how much it puts into it
    public float Gait;              // running: how many double steps so far. One wingbeat each
    public float Hurry;
    public Vector3 Way  { get { return _way; } }
    public float Ready  { get { return Mathf.Clamp01( Seconds / Mathf.Max( .001f , Crouch ) ); } }                     // 0 to 1 while it gets down
    public float Thrust { get { return Mathf.Clamp01( ( Seconds - Crouch ) / Mathf.Max( .001f , Off - Crouch ) ); } }     // 0 to 1 while the legs push , or run
    public float Air    { get { return Seconds - Off; } }                                                               // seconds since the feet came off
    public bool  Falling { get { return Kind == BirdTakeOffKind.Drop && Air >= 0 && Air < _fall; } }
    public float FallLeft { get { return _fall - Air; } }
    public float RunSpeed { get { return _run; } }          // world units per second , over the ground
    public float Stride   { get { return _stride; } }       // of one step , world units
    public bool  Away   { get { return Air > ( Kind == BirdTakeOffKind.Drop ? _fall + .75f : Kind == BirdTakeOffKind.Run ? 1.1f : 1.0f ); } }

    private Vector3 _way , _aim , _start , _low , _push;
    private float   _most , _half , _climb , _bank , _seed , _dist , _jump , _angle , _fall , _run , _runTop , _stride , _rate , _high , _floor , _speed , _gone;
    private BirdSpeciesSO _s;
    private bool _rides;
    private Vector3 Ride( Vector3 at ) { return _rides ? at + On.Moved( at ) : at; }

    private static float Any( float a , float b ) { return Random.Range( a , b ); }

    public void Begin( BirdBody body , Vector3 way , float hurry ) { Begin( body , way , hurry , body.species.takeOff.kind ); }
    public void Begin( BirdBody body , Vector3 way , float hurry , BirdTakeOffKind kind )
    {
        _s = body.species; BirdSpeciesSO.TakeOff t = _s.takeOff;
        On = body.On; _half = body.Half; Hurry = hurry; Seconds = 0; Gait = 0; Velocity = Vector3.zero; _bank = 0; _seed = Random.value * 20; _gone = 0; _speed = 0; _run = 0;
        bool narrow = On != null && On.narrow , water = On != null && On.water;
        if ( kind == BirdTakeOffKind.Drop && !narrow ) kind = BirdTakeOffKind.Leap;
        if ( kind == BirdTakeOffKind.Run  &&  narrow ) kind = _s.heaviness > .3f ? BirdTakeOffKind.Drop : BirdTakeOffKind.Leap;
        Kind = kind;

        way.y = 0; _aim = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        Vector3 face = body.DrawnRotation * Vector3.forward; face.y = 0; face = face.sqrMagnitude > 1e-6f ? face.normalized : _aim;
        // it goes off the way it was facing as much as the way it wants to , and comes round
        _way = ( face * .55f + _aim ).normalized;
        if ( _way.sqrMagnitude < .1f ) _way = _aim;

        Strength = Any( .85f , 1.18f ) * Mathf.Lerp( .95f , 1.12f , hurry );
        float root = Mathf.Sqrt( Mathf.Max( .01f , _half / Mathf.Max( .01f , _s.wingspan * .5f ) ) );
        _most   = _s.cruiseSpeed * Mathf.Lerp( .8f , 1.12f , hurry ) * Any( .92f , 1.08f );
        _climb  = Any( 8 , 17 ) + 6 * hurry;
        Crouch  = t.crouchSeconds * root * Mathf.Lerp( Any( 1.0f , 1.45f ) , Any( .6f , .8f ) , hurry );
        _start  = Position = body.DrawnPosition;
        _rides  = water; if ( _rides ) _start -= On.Moved( _start );             // on the sea all of this happens on top of the wave that is there

        float stand = _s.standing.legLength * _half , reach = _s.LegReach * _half;
        _angle = ( t.angle + Any( -7 , 7 ) ) * Mathf.Deg2Rad;
        _jump  = Mathf.Max( .1f , t.jump * root * Strength );
        _fall  = 0; _floor = water ? On.Hold( body.Stance ).y : body.Stance.y;
        // right down over its feet , the weight going out over the way it is off to
        float deep = stand * Mathf.Clamp( .44f * Strength , .3f , .55f );
        if ( kind == BirdTakeOffKind.Lift ) { deep = stand * .1f; _jump = .35f * _half; _angle = 80 * Mathf.Deg2Rad; }
        if ( kind == BirdTakeOffKind.Drop ) { deep = stand * .30f; _angle = Any( -4 , 16 ) * Mathf.Deg2Rad; _fall = Any( .34f , .52f ) * Mathf.Sqrt( Mathf.Clamp( _half , .15f , 1.2f ) / .5f ); }
        _low = _start - Vector3.up * deep + _way * ( kind == BirdTakeOffKind.Drop ? stand * .9f : stand * .30f * Mathf.Cos( _angle ) );

        if ( kind == BirdTakeOffKind.Run ) {
            // two steps to every beat; it ends up nearly as fast as it flies
            _rate   = Mathf.Max( 1.9f , _s.flapsPerSecond * 1.3f ) * Any( .93f , 1.07f );
            int n   = Mathf.Max( 3 , Mathf.RoundToInt( t.steps * Any( .85f , 1.3f ) * Mathf.Lerp( 1.1f , .85f , hurry ) ) );
            float T = n / ( 2 * _rate );
            _runTop = _s.cruiseSpeed * Any( .58f , .68f );
            Off     = Crouch + T;
            _high   = water ? reach * .86f : stand * .98f;              // how far over the ground the hips go
            _low    = _start - Vector3.up * ( water ? 0 : stand * .22f ) + _way * stand * .3f;
            _stride = _runTop / ( 2 * _rate );
            _angle  = 7 * Mathf.Deg2Rad; _climb = Any( 6 , 10 );
        } else {
            _dist = Mathf.Max( .3f * stand , reach * .97f - ( stand - deep ) );                 // until the legs are straight
            _push = _way * Mathf.Cos( _angle ) + Vector3.up * Mathf.Sin( _angle );
            Off   = Crouch + 2.4f * _dist / _jump;                                               // the push grows until just before the end
        }
    }

    // From a place in the air , for a bird that is flying already or that has no body to ask.
    public void Begin( BirdSpeciesSO species , Vector3 position , Vector3 velocity , Vector3 way , float hurry , float scale = 1 )
    {
        _s = species; On = null; _rides = false; _half = species.wingspan * .5f * scale; Hurry = hurry; Kind = BirdTakeOffKind.Leap; Strength = 1; _seed = Random.value * 20; _bank = 0; Gait = 0; _gone = 0; _run = 0;
        way.y = 0; _aim = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        _speed = velocity.magnitude; Vector3 f = velocity; f.y = 0; _way = f.sqrMagnitude > 1e-6f ? f.normalized : _aim;
        _angle = _speed > .1f ? Mathf.Asin( Mathf.Clamp( velocity.y / _speed , -1 , 1 ) ) : 0; _most = species.cruiseSpeed * Mathf.Lerp( .8f , 1.12f , hurry ); _climb = Any( 10 , 18 );
        Position = position; Velocity = velocity; Crouch = 0; Off = -9; Seconds = 0; _jump = _speed; _fall = 0;
    }

    public BirdBodyPose Step( float dt )
    {
        Seconds += dt;
        Vector3 was = Position;
        BirdBodyPose p = new BirdBodyPose { effort = Mathf.Lerp( .75f , 1 , Hurry ) , motion = BirdMotion.Flapping , launch = Off < 0 || Away ? null : this };
        if ( Seconds < Crouch ) {
            float r = Ready;
            // it gets down in the first two thirds , and hangs there a moment
            Position = Ride( Vector3.Lerp( _start , _low , Mathf.SmoothStep( 0 , 1 , r * 1.4f ) ) );
            Velocity = dt > 0 ? ( Position - was ) / dt : Vector3.zero;
        }
        else if ( Seconds < Off ) {
            float u = Thrust;
            if ( Kind == BirdTakeOffKind.Run ) {
                _run = _runTop * ( 1 - Mathf.Pow( 1 - u , 1.7f ) );
                Gait += _rate * Mathf.Lerp( .72f , 1.06f , u ) * dt;
                _gone += _run * dt;
                float hop = Mathf.Abs( Mathf.Sin( 2 * Mathf.PI * Gait ) ) , up = Mathf.SmoothStep( 0 , 1 , u * 3.2f );
                float stands = _low.y - _floor , runs = _high + BodyOverHip();
                Vector3 at = _low + _way * _gone;
                if ( On != null ) _floor = Mathf.Lerp( _floor , On.Hold( at ).y , 1 - Mathf.Exp( -dt * 14 ) );        // the ground goes up and down
                at.y = _floor + Mathf.Lerp( stands , runs , up ) + _high * ( .07f * hop * up + .30f * u * u * u );
                Position = at; if ( On != null ) Position += On.Moved( at );
                Velocity = _way * _run + Vector3.up * ( dt > 0 ? Mathf.Clamp( ( Position.y - was.y ) / dt , -2 , 2 ) : 0 );
                _speed = _run; _jump = _run;
            } else {
                Position = Ride( _low + _push * ( _dist * Mathf.Pow( u , 2.4f ) ) );
                Velocity = _push * ( _jump * Mathf.Pow( u , 1.4f ) );
                _speed = _jump;
            }
        }
        else Fly( dt );
        p.position = Position; p.velocity = Velocity; p.bank = _bank;
        p.facing = Velocity.magnitude > .4f && Seconds >= Off ? Velocity : _way;
        return p;
    }
    private float BodyOverHip() { Vector3 h = Quaternion.AngleAxis( -8 , Vector3.right ) * new Vector3( 0 , _s.standing.hip.y , _s.standing.hip.z ); return -h.y * _half; }

    // In the air: a speed and an angle , both on their way to where it wants them.
    private void Fly( float dt )
    {
        float air = Mathf.Max( 0 , Off < 0 ? Seconds + 1 : Air );
        float turn = Mathf.Atan2( _way.z * _aim.x - _way.x * _aim.z , _way.x * _aim.x + _way.z * _aim.z );
        float now = Mathf.Clamp( turn * 2.2f , -1.5f , 1.5f ) * Mathf.SmoothStep( 0 , 1 , air / .4f );
        float c = Mathf.Cos( now * dt ) , s = Mathf.Sin( now * dt );
        _way = new Vector3( _way.x * c + _way.z * s , 0 , _way.z * c - _way.x * s ).normalized;
        const float D = Mathf.Deg2Rad;
        float want = ( _climb + 3 * Mathf.Sin( Seconds * 1.9f + _seed ) ) * D;

        if ( Falling ) {
            // let go: hardly any lift , mostly down
            Vector3 v = Velocity; v += ( Vector3.down * 9.0f + _way * 3.2f ) * dt; Velocity = v;
            _speed = v.magnitude; _angle = Mathf.Asin( Mathf.Clamp( v.y / Mathf.Max( .01f , _speed ) , -1 , 1 ) );
        }
        else if ( Kind == BirdTakeOffKind.Drop && _angle < want - .02f && Air < _fall + 1.2f ) {
            // wings open: it swings up out of the fall and keeps its speed
            _angle = Mathf.MoveTowards( _angle , want , dt * 1.9f * 9.8f / Mathf.Max( 1.2f , _speed ) * Mathf.SmoothStep( 0 , 1 , ( Air - _fall ) / .12f + .15f ) );
            _speed = Mathf.MoveTowards( _speed , _most * .75f , dt * 3 );
        }
        else {
            float over = Kind == BirdTakeOffKind.Spring ? 1.0f : Kind == BirdTakeOffKind.Lift ? 1.3f : .65f;
            _angle = Mathf.Lerp( _angle , want , 1 - Mathf.Exp( -dt * Mathf.SmoothStep( 0 , 1 , air / over ) * 5 ) );
            // most of the push goes into going up first
            float gain = Kind == BirdTakeOffKind.Lift ? .9f : Mathf.Lerp( .55f , 1.15f , Mathf.SmoothStep( 0 , 1 , air / over ) );
            _speed = Mathf.Lerp( _speed , _most , 1 - Mathf.Exp( -dt * gain ) );
        }
        if ( !Falling ) Velocity = _way * ( _speed * Mathf.Cos( _angle ) ) + Vector3.up * ( _speed * Mathf.Sin( _angle ) );
        Position += Velocity * dt;
        _bank = Mathf.Lerp( _bank , Mathf.Clamp( Mathf.Atan2( _speed * now , 9.8f ) * Mathf.Rad2Deg * 1.3f , -45 , 45 ) , 1 - Mathf.Exp( -dt * 5 ) );
    }

    // for whoever keeps it off the ground
    public void Raise( float y , float dt ) { if ( Position.y < y ) Position += Vector3.up * Mathf.Min( ( y - Position.y ) * ( 1 - Mathf.Exp( -dt * 9 ) ) , 5 * _half * dt ); }
}
