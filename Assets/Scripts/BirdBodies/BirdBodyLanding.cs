using UnityEngine;

// The body's half of a full landing ( BirdLanding flies the path ) , of standing on whatever it came down on ,
// and of leaving again.
//
// Coming in it is one motion laid out against the time left until the feet touch: what each part does when comes
// from the kind of landing ( BirdLandingKind.cs ) , how much from the species , and this time's own differences
// from the BirdLanding. From the touch on nothing is laid out any more. Each foot holds its own spot on the perch ,
// the legs reach from wherever the hips are to there , and the weight swings about over them: forward , sideways ,
// with the branch. Whatever throws it off balance keeps the wings open and working until it has it back.
public partial class BirdBody
{
    // The push of the feet on the perch: 0 in the air, 1 standing still, 2 to 4 as it lands. Lets a branch dip.
    public float   PerchLoad { get; private set; }
    public Vector3 PerchPush { get; private set; }      // the same sideways
    public bool    Settling  { get { return _since >= 0; } }

    public float   Half    { get { return species.wingspan * .5f * scale; } }
    public float   Weight  { get { return Mathf.Pow( Half , 1.5f ); } }
    public Vector3 Stance  { get { return _on != null ? _stance + _on.Moved( _stance ) : _since >= 0 ? _stance : DrawnPosition; } }
    public float   Upset   { get { return _upset; } }   // 0 = standing easy , 1 = nearly off
    public int     Slips   { get; private set; }        // since it touched , for showing or testing
    public int     Steps   { get; private set; }
    public float   MostUpset { get; private set; }

    // This bird's own ways. Hand the same one to its BirdLanding.
    public BirdHabits Habits { get { if ( _habits == null ) _habits = BirdHabits.Of( Random.value * 100 ); return _habits; } set { _habits = value; } }
    private BirdHabits _habits;

    private float _since = -1;                      // seconds since the feet touched. -1 = not standing on anything
    private float _calm;                            // the same , but it waits while the bird is off balance
    private float _ahead , _tail , _lift , _gaze , _raise , _neck , _roll;
    private float _split , _step;                    // the simple walk: BirdBodyMood.cs
    private bool  _handed;
    private float _sink;                            // on the water: how far it has settled into it. 0 = up on its feet , 1 = floating
    private float _oddFold , _oddBeat , _oddRaise;  // right wing against left: drawn in , beating harder , held higher
    private Vector3 _hip , _hipVel;                 // where the hips are from the middle of the feet: right , up , forward. half wingspans
    private float _tipAngle , _tipVel , _rollAngle , _rollVel , _gait , _landBank;
    private bool  _wasLanding;
    private Vector3 _touchVel;
    private float _balance , _touchGaze , _fixed , _opened = 1;
    private float _upset , _flap , _flapSize , _flapRest;

    private BirdPerch _on;
    private Vector3 _stance , _stand , _faces , _mid , _midVel;       // where it stands , at rest; which way the feet are set; which way it wants to
    private bool    _hasMid;
    private float   _nextStep , _fidget , _threat , _duck , _watchFor;
    private Vector3 _watchAt;
    private BirdLanding _minded;

    private static Vector3 Right( Vector3 f ) { return new Vector3( f.z , 0 , -f.x ); }
    private static Vector3 Flat( Vector3 f ) { f.y = 0; return f.sqrMagnitude > 1e-8f ? f.normalized : Vector3.forward; }
    private static float   Angle( Vector3 a , Vector3 b ) { return Mathf.Atan2( a.z * b.x - a.x * b.z , a.x * b.x + a.z * b.z ) * Mathf.Rad2Deg; }
    private static Vector3 Turned( Vector3 d , float deg ) { float a = deg * Mathf.Deg2Rad , c = Mathf.Cos( a ) , s = Mathf.Sin( a ); return new Vector3( d.x * c + d.z * s , d.y , d.z * c - d.x * s ); }
    private static float   Any( float a , float b ) { return Mathf.Lerp( a , b , Random.value ); }
    private static float   Hump( float x , float a , float b ) { return x <= a || x >= b ? 0 : .5f - .5f * Mathf.Cos( 2 * Mathf.PI * ( x - a ) / ( b - a ) ); }
    private static float   Read( float[] y , float t ) { return y == null ? 0 : BirdLandingShape.Read( y , t ); }

    // Put it on a perch without having flown there.
    public void SitOn( BirdPerch on , Vector3 spot , Vector3 facing )
    {
        _pose = new BirdBodyPose { position = spot , facing = facing , motion = BirdMotion.Perched };
        _has = true; _seed = Random.value; _clock = Random.value * 50; _facing = Flat( facing );
        _wasPerched = true; _sit = _legs = 1; _amp = 0; _fold = species.standing.foldWings ? 1 : 0; _pitch = species.standing.upright; _fixed = 1;
        _on = on; if ( !on.sitting.Contains( this ) ) on.sitting.Add( this );
        _since = 99; _calm = 99; _pull = Vector3.zero; _sentTo = spot; _stance = on.Hold( spot ); _stand = _faces = _facing;
        _hip = new Vector3( 0 , species.standing.legLength , 0 ); _hipVel = Vector3.zero; _hasMid = false;
        _nextStep = Any( .5f , 3 ); _fidget = Any( 2 , 8 );
        for ( int i = 0; i < 2; i++ ) { Foot f = _feet[i]; Prefer( f , i ); f.rest = f.from = f.now = Wish( i ); f.t = 1; f.holds = true; }
        PerchLoad = 1;
    }

    // Tell it somebody will leave soon and which way , so it can look , lean and set its feet.
    public void GetReady( Vector3 way ) { _ready = Flat( way ); _readyFor = 0; _bobs = Habits.bold > .6f ? 0 : Random.Range( 0 , 3 ); }
    private Vector3 _ready; private float _readyFor = -1; private int _bobs;

    // true = this frame has been taken care of
    private bool StepLanding( float dt )
    {
        BirdSpeciesSO.Landing l = species.landing;
        bool coming = l.full && _pose.motion == BirdMotion.Landing && _pose.landIn > 0 && _pose.flight != null;
        if ( _pose.motion == BirdMotion.Perched && _wasLanding ) { _wasLanding = false; if ( _pose.flight != null ) Touch(); }
        if ( coming ) { if ( !_wasLanding ) { _fixed = 0; _landBank = _bank; } _wasLanding = true; Off(); _leaving = -1; Approach( dt ); return true; }
        _wasLanding = false;
        if ( _since >= 0 && _pose.motion == BirdMotion.Perched ) {
            // walking about on open ground is the brain's business: give the legs to the simple walk
            bool running = _pose.flight != null && _pose.flight.Running;
            if ( running || _since <= 0 ) _sentTo = _pose.position;
            Vector3 gone = _pose.position - _sentTo; if ( _on != null && _on.water ) gone.y = 0;       // that's only a wave
            if ( running || ( _on != null && _on.narrow ) || ( _pose.mood.walk <= 0 && gone.sqrMagnitude < Half * Half * .04f ) ) { Settle( dt ); return true; }
            _handed = true; _sit = 1; _fold = Mathf.Min( _fold , 1 );
        }
        if ( _since >= 0 && l.full && _leaving < 0 && _pose.motion != BirdMotion.Landing ) Leave();        // while it still knows what it is standing on
        Off();
        LieOn( null , 0 , dt );
        if ( _leaving < 0 ) { PerchLoad = _pose.motion == BirdMotion.Perched ? 1 : 0; PerchPush = Vector3.zero; }
        _opened = Mathf.MoveTowards( _opened , 1 , dt * .4f );
        // called off half way , or gone: let go of all of it
        _ahead = Mathf.MoveTowards( _ahead , 0 , dt * 2 ); _tail = Mathf.MoveTowards( _tail , 0 , dt * 2 ); _lift = Mathf.MoveTowards( _lift , 0 , dt * 4 );
        _gaze = Mathf.MoveTowards( _gaze , 0 , dt * 150 );
        _raise = Mathf.MoveTowards( _raise , 0 , dt * 3 );
        _neck = Mathf.MoveTowards( _neck , 0 , dt * 2.5f ); _roll = Mathf.MoveTowards( _roll , 0 , dt * 420 );
        if ( _leaving < 0 ) { _oddFold = Mathf.MoveTowards( _oddFold , 0 , dt * 1.5f ); _oddBeat = Mathf.MoveTowards( _oddBeat , 0 , dt * 1.5f ); }
        _oddRaise = Mathf.MoveTowards( _oddRaise , 0 , dt * 1.5f );
        _split = Mathf.MoveTowards( _split , 0 , dt * 5 ); _step = Mathf.MoveTowards( _step , 0 , dt * .8f );
        return false;
    }

    // Lined up with what it is on , or about to be: nose up the slope , wings level with it. much: 0 = not at all.
    private float _noseUp , _sideDown;           // degrees. The right side
    private void LieOn( BirdPerch on , float much , float dt )
    {
        float nose = 0 , side = 0 , rate = 14 / Mathf.Sqrt( Mathf.Clamp( Half , .2f , 2 ) );
        if ( on != null && much > 0 ) {
            Vector3 n = on.Lies( DrawnPosition , Half ) , f = Flat( _facing ); float up = Mathf.Max( .2f , n.y );
            nose = Mathf.Atan( -Vector3.Dot( n , f ) / up ) * Mathf.Rad2Deg * much; side = Mathf.Atan( Vector3.Dot( n , Right( f ) ) / up ) * Mathf.Rad2Deg * much;
        }
        _noseUp = Ease( _noseUp , nose , rate , dt ); _sideDown = Ease( _sideDown , side , rate , dt );
    }

    // no longer on it
    private void Off()
    {
        _since = -1; _hasMid = false; _upset = 0; _readyFor = -1;
        if ( _on != null && _leaving < 0 ) { _on.sitting.Remove( this ); _on = null; }
    }

    // ─────────────────────────────────────────── coming in ───────────────────────────────────────────

    private void Approach( float dt )
    {
        BirdSpeciesSO s = species; BirdSpeciesSO.Landing l = s.landing;
        BirdLanding F = _pose.flight; BirdLandingShape a = F.Shape;
        _habits = F.Habits; StepMood( false , dt );
        float left = Mathf.Max( 0 , _pose.landIn - _sinceSet ) , pace = F.Pace , t = left * pace;
        float freq = s.flapsPerSecond * Mathf.Lerp( .94f , 1.08f , Habits.bold );

        // by the time it touches it lies along the wave , or along the ground it is going to run on
        LieOn( F.On , F.On.narrow ? 0 : ( F.On.water ? 1 : F.RunSeconds > 0 ? .8f : 0 ) * Mathf.SmoothStep( 0 , 1 , 1 - ( left - .08f ) / .45f ) , dt );

        // ── the beat ──
        // each beat has a moment to be back at the top: the start of the glide , then one before each braking stroke , then the touch
        float[] beats = F.Beats , sizes = F.Sizes;
        int n = beats.Length , i = 0;                                       // i = the next of those moments
        while ( i < n - 1 && t <= beats[i] ) i++;
        bool free = i == 0 , gliding = a.glides && i == 1;                  // free = still beating as it likes
        float k = _phase - Mathf.Floor( _phase ) , go = 1 - k , time = Mathf.Max( .001f , ( t - beats[i] ) / pace ) , rate;
        float usual = freq * ( n == 1 ? Mathf.Lerp( 1 , a.pace * F.Gain[7] , Mathf.SmoothStep( 0 , 1 , ( 1.3f - t ) / .6f ) ) : 1 );
        if ( gliding && _amp > .5f && k > .1f && k < .9f && go / time > freq * .5f ) gliding = false;
        if ( gliding ) {
            rate = 0;                                                       // held , at the top or bowed down
            float at = Mathf.Floor( _phase - a.glideAt + .5f ) + a.glideAt;
            float back = a.skis ? 0 : Mathf.SmoothStep( 0 , 1 , 1 - time / ( .5f / freq ) );      // and up again in time for the first stroke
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
        float amp = free ? n == 1 ? Mathf.Lerp( .95f , sizes[0] * l.brakeBeat , Mathf.SmoothStep( 0 , 1 , ( 1 - t ) / .6f ) ) : .95f
                  : gliding && ( a.skis || time > .16f / pace ) ? a.glideSize : sizes[Mathf.Min( gliding ? 1 : i - 1 , sizes.Length - 1 )] * l.brakeBeat;
        _amp  = Ease( _amp , amp , amp == 0 ? 6 : 9 , dt );
        _fold = Ease( _fold , a.tuck != null ? Read( a.tuck , t ) * ( gliding ? 1 : .6f ) : gliding && time > .22f ? .10f : 0 , 8 , dt );

        // ── the body ──
        float quick = Mathf.Lerp( 5 , 24 , _fixed );         // starting close by it is thrown into the middle of all this: get there , don't snap
        Vector3 v = _pose.velocity;
        float climb  = Mathf.Atan2( v.y , Mathf.Max( .2f , new Vector2( v.x , v.z ).magnitude ) ) * Mathf.Rad2Deg;
        float follow = Mathf.SmoothStep( 0 , 1 , ( t - .3f ) / .6f );
        float whiffle = Mathf.Clamp01( _pose.over );
        _pitch   = Ease( _pitch   , Part( F , a.rear , 0 , t ) * l.rear + Mathf.Clamp( climb , -50 , 50 ) * .8f * follow * ( 1 - whiffle ) , quick , dt );
        _spread  = Ease( _spread  , Part( F , a.fan , 1 , t ) * l.tailFan , 14 , dt );
        _tail    = Ease( _tail    , Part( F , a.tail , 2 , t ) * l.tailBack * Mathf.Deg2Rad , 18 , dt );
        _ahead   = Ease( _ahead   , Part( F , a.wings , 3 , t ) * Mathf.Tan( l.wingsForward * Mathf.Deg2Rad ) , 18 , dt );
        _lift    = Ease( _lift    , Part( F , a.lift , 5 , t ) , 18 , dt );
        _raise   = Ease( _raise   , Part( F , a.raise , 6 , t ) * l.wingsRaised * Mathf.Deg2Rad , 22 , dt );
        _neck    = Ease( _neck    , Read( a.neck , t ) , 16 , dt );
        float reach = Part( F , a.legs , 4 , t ) , legs = a.down != null ? Read( a.down , t ) : reach * 1.6f;
        _legs     = Mathf.MoveTowards( _legs , Mathf.Clamp01( legs ) , dt * 6 );
        _sit     = 0;

        // ── leaning , and rolling right over. To roll it works one wing harder and draws the other in; a gust lifts one ──
        float lean = 1 - Mathf.Exp( -dt / Mathf.Max( .03f , s.heaviness * .35f ) );
        float side = _seed < .5f ? -1 : 1;
        _landBank = Mathf.Lerp( _landBank , _pose.bank * ( 1 - whiffle ) , lean );
        _roll = Ease( _roll , side * 158 * whiffle , 22 , dt );
        _bank = _landBank + _roll;
        _turn = Mathf.Lerp( _turn , Mathf.Clamp( _pose.bank * Mathf.Deg2Rad * 1.1f + F.Fixing * .7f , -1.4f , 1.4f ) * ( 1 - whiffle ) , lean );
        float push = Mathf.Clamp( F.Push + F.Fixing * .8f , -1.7f , 1.7f ) * ( 1 - whiffle ) , tight = F.Beside * Mathf.SmoothStep( 0 , 1 , ( 1.0f - left ) / .5f );
        _oddBeat  = Ease( _oddBeat  , -.55f * push , 16 , dt );
        _oddFold  = Ease( _oddFold  , .30f * push + .16f * F.Gust + .30f * tight , 14 , dt );
        _oddRaise = Ease( _oddRaise , -.16f * push - .14f * F.Gust + .22f * tight , 14 , dt );

        // the stroke still lifts it , less and less so the feet arrive where they should
        float w = 2 * Mathf.PI * Mathf.Max( .3f , freq ) , g = s.flap.lift * w * w * .5f , beating = Mathf.Clamp01( rate / freq );
        int steps = Mathf.Clamp( Mathf.CeilToInt( w * dt / .3f ) , 3 , 12 ); float h = Mathf.Min( dt , .1f ) / steps;
        for ( int j = 0; j < steps; j++ ) {
            float p = Push( _phase , s.flap.downShare ) / ( .5f * s.flap.downShare );
            _heaveVel += ( g * _amp * beating * ( p - 1 ) - _heaveVel * w * .28f - _heave * w * w * .07f ) * h;
            _heave    += _heaveVel * h;
        }
        float ride = _heave * Mathf.SmoothStep( 0 , 1 , t / .9f );
        PerchLoad  = 0; PerchPush = Vector3.zero;

        float size = Half;
        Face( _pose.facing , dt , 10 );
        // eyes on the perch the whole way in
        Vector3 eyes = DrawnPosition + DrawnRotation * new Vector3( 0 , .03f , s.standing.neck.y ) * size + Vector3.up * .1f * size , to = _pose.perch - eyes;
        float down = Mathf.Atan2( -to.y , Mathf.Max( .12f * size , new Vector2( to.x , to.z ).magnitude ) ) * Mathf.Rad2Deg;
        _gaze  = Ease( _gaze , Mathf.Clamp( down , -14 , a.gazeDown ) , 14 , dt );
        _fixed = Mathf.MoveTowards( _fixed , 1 , dt * 2.5f );
        _slip *= Mathf.Exp( -dt * 9 );
        _touchVel = _pose.velocity / size; _sink = 0; _runFast = 0; _pull = Vector3.zero;
        Place( _pose.position + _pose.velocity * Mathf.Min( _sinceSet , .1f ) + _slip , ride );

        // ── legs: each on its own time , and in the last moment each for its own piece of the perch ──
        if ( F != _minded ) {
            _minded = F;
            for ( int j = 0; j < 2; j++ ) { Foot f = _feet[j]; Prefer( f , j ); f.apart *= Any( .8f , 1.5f ); f.fore += Any( -.05f , .05f ); }
        }
        Vector3 face = _facing;
        for ( int j = 0; j < 2; j++ ) {
            Foot f = _feet[j]; float sd = j == 0 ? 1 : -1;
            float late = sd == F.First ? 0 : F.Late , tj = t + late * pace;
            float r = ( Part( F , a.legs , 4 , tj ) * l.legReach + sd * F.Shift[7] * 130 * _legs ) , out_ = Mathf.Clamp01( ( Read( a.legs , tj ) - .1f ) * 1.5f );
            // thrown to one side at the last moment , the legs swing out to the other
            float ang , bend , sole , shut , splay = ( sd * ( .06f + .16f * reach + F.Shift[6] * 1.2f ) - .45f * F.Fixing ) * _legs , e = quick * 2.5f;
            // hanging they are half bent , reaching they open out nearly straight , toes up and spread
            Hang( f , _legs , ( _pitch - r ) * Mathf.Deg2Rad , Reach * Mathf.Lerp( .74f , .97f , out_ ) , Mathf.SmoothStep( 0 , 1 , ( _legs - .45f ) / .5f ) , out ang , out bend , out sole , out shut );
            f.ang = Ease( f.ang , ang , e , dt ); f.bend = Ease( f.bend , bend , e , dt ); f.splay = Ease( f.splay , splay , 20 , dt );
            f.sole = Ease( f.sole , sole , e , dt ); f.shut = Ease( f.shut , shut , 24 , dt );
            f.holds = false;
            // what it is going for
            f.rest = Stand( F.On , F.Aim , face , f , sd , size );
            float near = Mathf.SmoothStep( 0 , 1 , 1 - ( left + late ) / .13f );
            if ( near > 0 && F.On != null ) {
                float ga , gs , gl; Leg( j , f.rest + F.On.Moved( f.rest ) , out ga , out gs , out gl );
                f.ang = Mathf.Lerp( f.ang , ga , near * .6f ); f.splay = Mathf.Lerp( f.splay , gs , near * .6f ); f.bend = Mathf.Lerp( f.bend , Bent( gl ) , near * .6f );
                f.sole = Mathf.Lerp( f.sole , _pitch * Mathf.Deg2Rad - .25f , near );
            }
        }
        Send( 0 );
        _wasPerched = false;
        _look = Ease( _look , 0 , 8 , dt ); _lookTo = 0;
        _opened = 0;
    }

    // one part of the pose , this time's version of it
    private static float Part( BirdLanding F , float[] y , int part , float t )
    {
        return BirdLandingShape.Read( y , t + F.Shift[part] * Mathf.Clamp01( t * 4 ) ) * F.Gain[part];
    }

    // ─────────────────────────────────────────── on it ───────────────────────────────────────────

    private void Touch()
    {
        BirdSpeciesSO.Landing l = species.landing;
        BirdLanding F = _pose.flight; float size = Half;
        _on = F.On; if ( !_on.sitting.Contains( this ) ) _on.sitting.Add( this );
        _since = _calm = 0; _gait = 0; Slips = Steps = 0; MostUpset = 0; _upset = .5f; _flap = 0; _flapRest = .12f; _threat = 0; _duck = 0;
        Vector3 face = Flat( _facing );
        _stance = F.Spot; _stand = face; _faces = F.Faces;
        _shape = F.Shape;

        // the middle of the feet is where the path ended; the hips are wherever the body is from there
        _hasMid = false;
        Vector3 rel3 = _touchVel - _pose.velocity / size;                   // against the feet , which may still be running
        float ahead = Mathf.Clamp( Vector3.Dot( rel3 , face ) , 0 , 5 ) , aside = Mathf.Clamp( Vector3.Dot( rel3 , Right( face ) ) , -3 , 3 );
        Vector3 hip = Quaternion.AngleAxis( -_pitch , Vector3.right ) * new Vector3( 0 , species.standing.hip.y , species.standing.hip.z );
        Vector3 gap = ( DrawnPosition - _pose.position ) / size;
        _hip = new Vector3( Vector3.Dot( gap , Right( face ) ) , gap.y , Vector3.Dot( gap , face ) ) + hip;
        _hip.x = Mathf.Clamp( _hip.x , -.35f , .35f ); _hip.y = Mathf.Clamp( _hip.y , .4f * species.standing.legLength , Reach ); _hip.z = Mathf.Clamp( _hip.z , -.8f , .3f );
        // the legs turn some of the forward speed into a push down on the perch
        _hipVel   = new Vector3( aside , Mathf.Clamp( _touchVel.y , -3 , .5f ) - ahead * .45f , ahead * .85f );
        _tipAngle = _pitch - species.standing.upright;
        _tipVel   = -ahead * 205 * l.tip * Any( .8f , 1.2f );
        // the feet stop , the rest goes on: it topples the way it was drifting
        _rollAngle = Mathf.Clamp( _landBank , -35 , 35 );
        _rollVel   = aside * 95;
        _touchGaze = F.Shape.gazeDown > 20 ? Mathf.Max( _gaze , 25 ) : _gaze;
        _lookTimer = l.settleSeconds * Any( .5f , .9f );
        _lookTo = 0;
        _touchAmp = _amp; _touchFold = _fold; _touchAhead = _ahead; _touchRaise = _raise; _touchLift = _lift; _touchSpread = _spread; _touchTail = _tail; _touchNeck = _neck;
        _nextStep = 0; _fidget = Any( 3 , 9 );

        // ── the feet. One is there; the other is still on its way , and now and then it misses ──
        float neat = Habits.neat , speed = Mathf.Clamp01( ahead / 2.5f + Mathf.Abs( aside ) / 1.5f );
        for ( int i = 0; i < 2; i++ ) {
            Foot f = _feet[i]; float sd = i == 0 ? 1 : -1; bool first = sd == F.First;
            f.from = FootAt( i ); f.now = f.from; f.lift = 0; f.holds = false;
            f.rest = Stand( _on , _stance , face , f , sd , size );
            _slid = 0; _hopUp = 0; _spray = .1f; _hop0 = Any( .9f , 1.7f );
            f.t = 0; f.all = first ? .02f : .02f + F.Late;
            float bad = F.Running ? 0 : ( _on.narrow ? .035f : .01f ) + .13f * ( 1 - neat ) * ( .4f + speed );
            f.slips = Random.value < bad;
            if ( !first && !f.slips && Random.value < bad * .8f ) { f.rest += Vector3.up * ( .10f * size ) + face * ( .14f * size ); f.all += .06f; f.slips = true; }
        }
    }
    private BirdLandingShape _shape;
    private float _touchAmp , _touchFold , _touchAhead , _touchRaise , _touchLift , _touchSpread , _touchTail , _touchNeck;

    // how far apart and how far ahead this foot likes to be. Never quite the same as the other
    private void Prefer( Foot f , int i )
    {
        f.apart = Mathf.Max( .03f , species.standing.hip.x ) * Any( 1.0f , 1.9f );
        f.fore  = Any( -.03f , .03f );
    }
    private Vector3 Wish( int i )
    {
        Foot f = _feet[i]; float sd = i == 0 ? 1 : -1;
        return Stand( _on , _stance , _stand , f , sd , Half );
    }
    private static Vector3 Stand( BirdPerch on , Vector3 middle , Vector3 face , Foot f , float sd , float size )
    {
        Vector3 way = Right( face ) * ( sd * f.apart * size ) + face * ( f.fore * size ); float far = way.magnitude;
        return far > 1e-6f ? on.Next( middle , way / far , far ) : on.Hold( middle );
    }

    private void Walk( float dt , float size , float run )
    {
        // ── running it off: one foot after the other , as long as there is ground going by ──
        Vector3 face = Flat( _facing );
        if ( _pose.flight != null && _pose.flight.Running && _shape.skis ) {
            // both feet out in front , webs up , sliding. It comes down hard enough to bounce once or twice
            float ski = Skiing( run ) , far = run * dt; _slid += far;
            for ( int i = 0; i < 2; i++ ) {
                Foot f = _feet[i]; float sd = i == 0 ? 1 : -1 , e = _since < .1f ? Mathf.SmoothStep( 0 , 1 , _since / .1f ) : 1 , lead = sd * _habits.lead * .05f;
                Vector3 p = _pose.position + Right( face ) * ( sd * f.apart * 1.25f * size ) + face * ( ( ( .74f + lead + .03f * Mathf.Sin( _clock * 31 + i * 2 ) ) * Reach * ski + f.fore ) * size );
                f.rest = _on.Hold( p ); p = f.rest + _on.Moved( f.rest ) + Vector3.up * ( _hopUp * size );
                f.now = Vector3.Lerp( f.from + ( _pose.position - _runFrom ) , p , e ); f.t = 1; f.holds = true;
            }
            _stance = _on.Hold( _pose.position );
            // skips: the first the longest
            float was = _hopUp; _hopUp = 0; float at = 0;
            for ( int k = 0; k < 3; k++ ) { float l = _hop0 * ( 1 - .27f * k ); _hopUp = Mathf.Max( _hopUp , .085f * ( 1 - .3f * k ) * Hump( _slid , at + l * .22f , at + l ) ); at += l; }
            if ( was > .004f && _hopUp <= .004f ) for ( int i = 0; i < 2; i++ ) Wet( _feet[i].now , face * run * size , 1.5f );
            if ( _hopUp <= .004f && ( _spray -= far ) < 0 ) { _spray = .16f; Wet( _feet[Random.value < .5f ? 0 : 1].now , face * run * size , .35f + .5f * ski ); }
            return;
        }
        if ( _pose.flight != null && _pose.flight.Running && !_shape.hops ) {
            float stride = Mathf.Max( .05f , species.landing.stride ) , fade = Mathf.Clamp01( run / ( stride * 2.2f ) );
            _gait += run * dt / ( 2 * stride );
            float c = 2 * Mathf.PI * _gait;
            for ( int i = 0; i < 2; i++ ) {
                Foot f = _feet[i]; float sd = i == 0 ? 1 : -1 , up = Mathf.Max( 0 , -Mathf.Cos( c ) * sd );
                Vector3 p = _pose.position + Right( face ) * ( sd * f.apart * size ) - face * ( sd * Mathf.Sin( c ) * stride * .5f * fade * size );
                Vector3 hold = _on.Hold( p );
                f.rest = hold; hold += Vector3.up * ( fade * up * .34f * species.standing.legLength * size );
                float e = _since < .12f ? Mathf.SmoothStep( 0 , 1 , _since / .12f ) : 1;
                f.now = Vector3.Lerp( f.from + ( _pose.position - _runFrom ) , hold , e ); f.t = 1; f.holds = up < .3f;
            }
            _stance = _on.Hold( _pose.position );
            return;
        }
        if ( _pose.flight != null && _pose.flight.Running ) {           // hopping: both together
            for ( int i = 0; i < 2; i++ ) {
                Foot f = _feet[i]; float sd = i == 0 ? 1 : -1;
                Vector3 p = _pose.position + Right( face ) * ( sd * f.apart * size ) + face * ( f.fore * size );
                float e = _since < .12f ? Mathf.SmoothStep( 0 , 1 , _since / .12f ) : 1;
                f.rest = _on.Hold( p ); f.now = Vector3.Lerp( f.from + ( _pose.position - _runFrom ) , p , e ); f.t = 1; f.holds = true;
            }
            _stance = _on.Hold( _pose.position );
            return;
        }

        bool down = true;
        for ( int i = 0; i < 2; i++ ) {
            Foot f = _feet[i]; float sd = i == 0 ? 1 : -1;
            if ( f.t < 1 ) {
                f.t = Mathf.Min( 1 , f.t + dt / f.all );
                float e = Mathf.SmoothStep( 0 , 1 , f.t );
                f.now = Vector3.Lerp( f.from , f.rest + _on.Moved( f.rest ) , e ) + Vector3.up * ( f.lift * size * 4 * f.t * ( 1 - f.t ) );
                f.holds = false;
                if ( f.t < 1 ) { down = false; continue; }
                f.now = f.rest + _on.Moved( f.rest ); f.holds = true;
                if ( f.slips ) {
                    // no grip: it goes on sliding , that side drops , and it has to try again
                    f.slips = false; f.holds = false; Slips++;
                    Vector3 along = _on.Along( f.rest ) , away = along * ( Vector3.Dot( along , Right( _stand ) ) * sd ) * Any( .3f , 1 ) + _stand * Any( .2f , 1 ) + Vector3.down * Any( .5f , 1.2f );
                    f.from = f.now; f.rest += away * ( .09f * size ); f.t = 0; f.all = Any( .07f , .12f ); f.lift = 0; f.lost = true;
                    _rollVel += sd * Any( 60 , 130 ); _tipVel += Any( -90 , 40 ); _hipVel.y -= .5f;
                    down = false;
                }
                else if ( f.lost ) { f.lost = false; Lift( i , Any( .10f , .15f ) , .07f ); down = false; }       // and there it is
            }
            else f.now = f.rest + _on.Moved( f.rest );
        }
        if ( !down ) return;

        // ── a step , whenever a foot is not where it should be. Shuffling round , along , or making room is all just this ──
        _nextStep -= dt;
        if ( _nextStep > 0 || _calm < .12f ) return;
        int which = -1; float worst = ( _calm > 3 ? .022f : .05f ) * size;
        for ( int i = 0; i < 2; i++ ) { float far = Vector3.Distance( Wish( i ) , _feet[i].rest ); if ( far > worst ) { worst = far; which = i; } }
        if ( which < 0 ) return;
        Lift( which , Any( .09f , .15f ) * Mathf.Clamp( Mathf.Sqrt( size ) , .6f , 1.3f ) , Mathf.Clamp( .05f + worst / size * .25f , .05f , .16f ) );
        _nextStep = Any( .02f , .16f ) * ( _upset > .4f ? .4f : 1 );
    }

    // how much it is still up on its feet: 1 = skimming , 0 = down on its breast
    private float Skiing( float run ) { _runFast = Mathf.Max( _runFast , run ); return Mathf.SmoothStep( 0 , 1 , ( run / Mathf.Max( .1f , _runFast ) - .26f ) / .28f ); }
    private float _runFast , _slid , _hopUp , _hop0 , _spray;

    // On the water it settles in until it floats; the feet hang under it and paddle a little.
    private float Deep { get { return species.StandOffset( species.standing.upright ).y - .06f; } }
    private void Float( float dt , float size , float ski , float run )
    {
        float was = _sink;
        _sink = Mathf.MoveTowards( _sink , 1 - ski , dt * ( ski > 0 ? 3 : 2.4f ) );
        Vector3 down = Vector3.down * ( _sink * Deep * size ) , face = Flat( _facing );
        for ( int i = 0; i < 2; i++ ) _feet[i].now += down + face * ( .05f * size * _sink * Mathf.Sin( _clock * 2.6f + i * Mathf.PI ) );
        // the breast goes in and pushes a wave
        if ( was < .35f && _sink >= .35f ) Wet( _pose.position + face * ( .18f * size ) , face * run * size , 2.6f );
        else if ( _sink > .35f && _sink < 1 && ( _spray -= run * dt ) < 0 ) { _spray = .22f; Wet( _pose.position + face * ( .15f * size ) , face * run * size , .8f ); }
    }

    private void Lift( int i , float all , float lift )
    {
        Foot f = _feet[i];
        f.from = f.now; f.t = 0; f.all = all / Habits.quick; f.lift = lift; f.holds = false; f.rest = Wish( i ); Steps++;
    }

    // Who else is here , and who is on the way.
    private void Mind( float dt , float size )
    {
        _duck = Mathf.MoveTowards( _duck , 0 , dt * 1.2f ); _threat = Mathf.MoveTowards( _threat , 0 , dt * .9f ); _watchFor -= dt;
        for ( int i = 0; i < _on.coming.Count; i++ ) {
            BirdLanding F = _on.coming[i];
            if ( !F.Coming || F.TimeLeft > 1.5f ) continue;
            Vector3 d = F.Aim - _stance; d.y = 0;
            float need = ( size + F.Half ) * .72f , far = d.magnitude;
            if ( far > need * 2.6f ) continue;
            _watchAt = F.Position; _watchFor = .5f;
            if ( F == _heard || F.TimeLeft > .35f + .7f * ( 1 - Habits.bold ) || far > need * 1.35f ) continue;
            _heard = F;
            _duck = Any( .4f , 1 ); _rollVel += Any( -40 , 40 );
            if ( Habits.bold > .68f ) { _threat = 1; continue; }          // stands its ground , wings half open
            Aside( far > .01f ? -d / far : Right( _stand ) , ( need * 1.15f - far ) * Any( .5f , 1 ) , size );
        }
        // and nobody stands closer than they have to
        _room -= dt;
        if ( _room > 0 || _calm < .5f ) return;
        _room = Any( .25f , .9f );
        for ( int i = 0; i < _on.sitting.Count; i++ ) {
            BirdBody b = _on.sitting[i];
            if ( b == this || b._since < .4f ) continue;
            Vector3 d = b._stance - _stance; d.y = 0;
            float far = d.magnitude , need = ( size + b.Half ) * .5f;
            if ( far < need ) Aside( far > .001f ? -d / far : Right( _stand ) , ( need - far ) * Any( .4f , .8f ) , size );
        }
    }
    private BirdLanding _heard; private float _room;

    private void Aside( Vector3 way , float far , float size )
    {
        if ( far <= 0 ) return;
        if ( _on.narrow ) { Vector3 along = _on.Along( _stance ); way = along * ( Vector3.Dot( along , way ) < 0 ? -1 : 1 ); }
        far = Mathf.Min( far , _on.Left( _stance , way ) - size * .1f );
        if ( far <= 0 ) return;
        Vector3 to = _on.Hold( _stance + way * Mathf.Min( far , size * .5f ) );
        if ( _on.Space( to , size , this ) < Mathf.Min( .5f , _on.Space( _stance , size , this ) ) ) return;
        _stance = to; _nextStep = Mathf.Min( _nextStep , Any( 0 , .1f ) );
    }

    private void Settle( float dt )
    {
        BirdSpeciesSO s = species; BirdSpeciesSO.Landing l = s.landing; BirdLandingShape a = _shape ?? l.Shape;
        _since += dt;
        StepMood( true , dt );
        // folding up waits while it is off balance
        float ski = a.skis && _pose.flight != null && _pose.flight.Running ? Skiing( new Vector2( _pose.velocity.x , _pose.velocity.z ).magnitude / Half ) : 0;
        _calm += dt * Mathf.Lerp( 1 , .10f , Mathf.Clamp01( ( _upset - .5f ) * 2 ) ) * Habits.quick * ( 1 - .96f * ski );
        float t = _since , f = _calm * 1.5f / Mathf.Max( .2f , l.settleSeconds );
        float size = Half , stand = s.standing.legLength , load = 1;
        bool running = _pose.flight != null && _pose.flight.Running;
        float run = new Vector2( _pose.velocity.x , _pose.velocity.z ).magnitude / size;
        if ( _since <= dt ) _runFrom = _pose.position;

        // ── where the feet are ──
        if ( _on == null ) { _on = new BirdPerch( _pose.position ); _stance = _pose.position; }
        if ( !running ) Mind( dt , size );
        LieOn( _on , _on.water ? 1 : running ? .8f : 0 , dt );
        Walk( dt , size , run );
        if ( _on.water ) Float( dt , size , ski , run );
        float wa = _feet[0].holds ? 1 : .25f , wb = _feet[1].holds ? 1 : .25f;
        Vector3 mid = running ? _pose.position + Vector3.up * ( ( _hopUp - _sink * Deep ) * size ) : ( _feet[0].now * wa + _feet[1].now * wb ) / ( wa + wb );
        if ( !running && _since < .25f ) mid = Vector3.Lerp( _pose.position , mid , Mathf.SmoothStep( 0 , 1 , _since / .25f ) );
        if ( !_hasMid ) { _mid = mid; _midVel = Vector3.zero; _hasMid = true; _swayed = _on.Moved( _stance ); }
        // stepping about moves it gently , the branch moves it at once
        Vector3 was = _mid; Vector3 sway = _on.Moved( _stance );
        if ( running ) { _mid = mid; _swayed = sway; }
        else { _mid += sway - _swayed; _swayed = sway; _mid = Vector3.Lerp( _mid , mid , 1 - Mathf.Exp( -dt * ( _since < .3f ? 30 : 11 ) ) ); }
        Vector3 face = Flat( _facing ) , right = Right( face );
        Vector3 moved = ( _mid - was ) / size;
        if ( running || dt <= 0 ) moved = Vector3.zero;
        Vector3 shift = new Vector3( Vector3.Dot( moved , right ) , moved.y , Vector3.Dot( moved , face ) );
        Vector3 footVel = dt > 0 ? shift / dt : Vector3.zero;
        _hip -= shift;                                      // the hips stay behind when the feet move

        // ── weight on the legs: they bend , the body swings over the feet , tips forward and comes back , and to the sides ──
        // short legs are quicker about it
        float stiff = Mathf.Clamp( .15f / Mathf.Max( .03f , stand ) , .5f , 1.6f ) , soft = Mathf.Sqrt( stiff );
        float ready = _readyFor >= 0 ? 1 : 0 , low = stand * ( 1 - .16f * _duck - .30f * ski - ready * .14f * Mathf.SmoothStep( 0 , 1 , _readyFor / .25f ) );
        if ( ready > 0 ) for ( int i = 0; i < _bobs; i++ ) low -= stand * .30f * Hump( _readyFor , .12f + .26f * i , .36f + .26f * i );
        float slopeRoll = Mathf.Clamp( Vector3.Dot( _feet[1].now - _feet[0].now , Vector3.up ) / Mathf.Max( .02f * size , Vector3.Distance( _feet[0].now , _feet[1].now ) ) , -.9f , .9f ) * 22;      // leans a little with the branch
        if ( running ) slopeRoll = 0;
        float airy = _on.gusts * ( .5f + .35f * _on.wind.magnitude ) , blow = airy * ( Mathf.Sin( _clock * 2.1f + _seed * 9 ) + .6f * Mathf.Sin( _clock * 4.7f + _seed * 30 ) );
        float missing = ( _feet[1].holds ? 0 : 1 ) - ( _feet[0].holds ? 0 : 1 );         // standing on one leg: + on the right
        int n = Mathf.Clamp( Mathf.CeilToInt( dt / .004f ) , 1 , 24 ); float h = Mathf.Min( dt , .1f ) / n;
        float loose = Mathf.Lerp( .74f , 1.1f , Habits.neat );
        for ( int i = 0; i < n; i++ ) {
            Vector3 rv = _hipVel - footVel;
            float ax = -96 * stiff * ( _hip.x - .02f * missing ) - 9.5f * soft * loose * rv.x;
            float az = -118 * stiff * _hip.z - 12.5f * soft * rv.z , ay = -260 * stiff * ( _hip.y - low ) - 21 * soft * rv.y;
            if ( _hip.y < stand * .5f ) ay += 2600 * ( stand * .5f - _hip.y );
            _hipVel += new Vector3( ax , ay , az ) * h; _hip += ( _hipVel ) * h;
            _tipVel  += ( -46 * _tipAngle - 8.2f * loose * _tipVel ) * h; _tipAngle += _tipVel * h;
            _rollVel += ( -58 * ( _rollAngle - slopeRoll * .5f ) - 7.0f * loose * _rollVel + 24 * blow + 26 * missing ) * h; _rollAngle += _rollVel * h;
            load = 1 + ay / 14f;
        }
        // the feet come along with the hips over what the branch did in this step
        _hip = new Vector3( Mathf.Clamp( _hip.x , -.5f , .5f ) , Mathf.Clamp( _hip.y , .4f * stand , Reach ) , Mathf.Clamp( _hip.z , -.9f , .6f ) );
        // a branch going away under it throws it forward and to its worse side
        _tipVel  -= Mathf.Clamp( footVel.y - _footVelWas.y , -2 , 2 ) * -26; _rollVel += Mathf.Clamp( footVel.y - _footVelWas.y , -2 , 2 ) * 20 * Habits.lead + Mathf.Clamp( footVel.x - _footVelWas.x , -2 , 2 ) * -30;
        _footVelWas = footVel;
        PerchLoad = Mathf.Clamp( load , 0 , 5 );
        PerchPush = right * Mathf.Clamp( _hip.x * 3 + _hipVel.x * .35f , -1.5f , 1.5f ) + face * Mathf.Clamp( _hipVel.z * .25f , -1 , 1 );
        _pitch = s.standing.upright + _tipAngle - 9 * _duck - 12 * _threat - 9 * ready * Mathf.SmoothStep( 0 , 1 , _readyFor / .3f );
        _nods  = Ease( _nods , Nod , _mood.peck > .02f ? 30 : 9 , dt ); _pitch += _nods;

        // ── how badly off balance ──
        float need = Mathf.Clamp( _rollAngle / 15 + _rollVel / 150 , -1.6f , 1.6f );         // + = going over to the right
        float worse = Mathf.Max( Mathf.Abs( _tipAngle ) / 30 + Mathf.Abs( _tipVel ) / 330 , Mathf.Abs( need ) * .8f ) + .22f * Mathf.Abs( missing );
        if ( _since < .1f ) worse = Mathf.Max( worse , .5f );
        _upset = Ease( _upset , worse , worse > _upset ? 24 : 5 , dt );
        MostUpset = Mathf.Max( MostUpset , _upset );
        float open_ = Mathf.Clamp01( ( _upset - .42f ) * 1.5f );

        _pitch += ski * ( 23 - s.standing.upright );
        if ( running && !a.skis ) _pitch += 5 * Mathf.Clamp01( run / Mathf.Max( .1f , l.stride * 2.2f ) );

        // ── wings: finish the beat they were in , beat again as often as it takes , then fold ──
        if ( a.skis && ( ski > 0 || _phase - Mathf.Floor( _phase ) > .05f ) ) {
            // bowed down and held , until it slows; then up over its back once
            if ( ski > .12f ) _phase = Ease( _phase , Mathf.Floor( _phase ) + a.glideAt + .02f * Mathf.Sin( _clock * 9 ) , 7 , dt );
            else { _phase = Mathf.MoveTowards( _phase , Mathf.Floor( _phase ) + 1 , dt * s.flapsPerSecond * .8f ); if ( _phase - Mathf.Floor( _phase ) > .97f ) _phase = Mathf.Ceil( _phase ); }
        }
        else _phase = Mathf.Floor( _phase + .25f );
        _balance = a.dips * ( .38f * Hump( f , .04f , .34f ) + .27f * Hump( f , .30f , .56f ) );
        if ( a.flaps > 0 ) _balance += a.flaps * Mathf.SmoothStep( 0 , 1 , ( f - a.flapFrom ) / ( a.flapTo - a.flapFrom ) );
        bool shutters = s.standing.foldWings;
        _flapRest -= dt;
        bool busy = a.flaps > 0 && f > a.flapFrom && f < a.flapTo;
        if ( _flap <= 0 && ski <= 0 && !busy && _flapRest <= 0 && _upset > .62f ) { _flap = .001f; _flapSize = Mathf.Clamp( .35f + .5f * _upset , .4f , 1.1f ) * Habits.grand; }
        if ( _flap > 0 ) {
            float beat_ = s.flapsPerSecond * Mathf.Lerp( 1.5f , 1.1f , Mathf.Clamp01( s.flapsPerSecond / 8 ) );
            _flap += dt * beat_;
            _hipVel.y += Mathf.Max( 0 , Mathf.Sin( _flap * 2 * Mathf.PI ) ) * 9 * _flapSize * dt;       // each one takes some weight off
            if ( _flap >= 1 ) { _flap = 0; _flapRest = Any( 0 , .18f ); }
        }
        float extra = _flap > 0 ? Mathf.SmoothStep( 0 , 1 , _flap ) : 0;
        float folding = Mathf.SmoothStep( 0 , 1 , ( f - a.foldFrom ) / ( a.foldTo - a.foldFrom ) );
        _amp   = Mathf.Lerp( _touchAmp , a.sizeAfter , Mathf.SmoothStep( 0 , 1 , f / .30f ) ) * ( 1 - Mathf.SmoothStep( 0 , 1 , ( f - a.foldFrom - .2f * ( a.foldTo - a.foldFrom ) ) / ( ( a.foldTo - a.foldFrom ) * .75f ) ) );
        if ( _flap > 0 ) { _flapAmp = Ease( _flapAmp , _flapSize , 22 , dt ); } else _flapAmp = Ease( _flapAmp , 0 , 9 , dt );
        _amp = Mathf.Max( _amp , _flapAmp );
        // they never quite hold still: the wing tips keep feeling for the air until it stands
        float feel = ( .035f * Mathf.Sin( t * 17 + _seed * 9 ) + .03f * Mathf.Sin( t * 11.3f + 2 ) ) * Hump( f , .08f , a.foldTo ) * a.sways;
        float half = Mathf.Lerp( _touchFold , a.half , Mathf.SmoothStep( 0 , 1 , f / Mathf.Max( .1f , Mathf.Min( .3f , a.foldFrom ) ) ) );
        float foldTo = shutters ? Mathf.Max( half + feel , folding ) : 0;
        // out again when it needs them , both , and further on the side it is falling to
        foldTo -= shutters ? ( .80f * open_ + .42f * _threat ) * folding + .25f * open_ * ( 1 - folding ) + Opened : 0;
        foldTo = Mathf.Max( foldTo , 0 );
        _fold = _since < .2f ? Mathf.Lerp( _fold , foldTo , 1 - Mathf.Exp( -dt * 40 ) ) : Mathf.MoveTowards( _fold , foldTo , dt * ( foldTo > _fold ? 5.5f : 9 ) );
        _sit   = Mathf.Clamp01( ( f - a.sitFrom ) / ( a.sitTo - a.sitFrom ) );
        // wings only go down against the body once they are nearly shut , or they would sweep through the branch
        if ( shutters ) _sit = Mathf.Min( _sit , Mathf.Clamp01( ( _fold - .62f ) / .34f ) );
        float air = shutters ? 1 - _sit : Mathf.Clamp01( 1 - f );
        _oddFold  = Ease( _oddFold  , Mathf.Clamp( -need * .30f , -.38f , .38f ) * air , 18 , dt );
        _oddBeat  = Ease( _oddBeat  , Mathf.Clamp( need * .5f , -.6f , .6f ) * air , 18 , dt );
        _oddRaise = Ease( _oddRaise , Mathf.Clamp( -need * .20f , -.28f , .28f ) * air , 18 , dt );
        _ahead = _touchAhead * ( 1 - Mathf.SmoothStep( 0 , 1 , f / Mathf.Min( .5f , a.foldTo ) ) );
        _raise = Mathf.Max( _touchRaise * ( 1 - Mathf.SmoothStep( 0 , 1 , f / a.raiseEnd ) ) , .30f * ( open_ + .6f * _threat ) * ( 1 - _sit ) * ( shutters ? 1 : 0 ) );
        _lift  = Mathf.Lerp( _touchLift , a.lift[2] , Mathf.SmoothStep( 0 , 1 , f / .08f ) ) * ( 1 - Mathf.SmoothStep( 0 , 1 , ( f - .10f ) / .35f ) );
        _neck  = a.neck == null ? .7f * _threat : Mathf.Lerp( _touchNeck , 2 , Mathf.SmoothStep( 0 , 1 , f / 1.1f ) );

        // ── the last thing it does is shuffle the wings into place , and again now and then ──
        _fidget -= dt;
        if ( _fidget <= 0 ) {
            _fidget = Any( 4 , 13 );
            if ( _calm > 2 && _upset < .3f ) { if ( Random.value < .5f ) _shook = 0; else { int i = Random.value < .5f ? 0 : 1; Prefer( _feet[i] , i ); _feet[i].fore = Any( -.06f , .06f ); } }
        }
        if ( _shook >= 0 ) { _shook += dt * 1.5f / Mathf.Max( .2f , l.settleSeconds ); if ( _shook > .6f ) _shook = -1; }
        float from   = Mathf.Max( a.sitTo + .15f , 1.0f ) , at_ = _shook >= 0 ? _shook : f - from;
        float shake  = a.shuffles * Hump( at_ , 0 , .5f ) , shiver = shake * Mathf.Sin( at_ * 42 );
        if ( shutters ) { _sit -= .10f * shake + .035f * shiver; }
        float folds = _fold - ( shutters ? .10f * shake + .04f * shiver : 0 );
        _pitch += -5 * a.shuffles * Hump( at_ , -.06f , .48f );
        _roll  = Ease( _roll , 0 , 14 , dt );
        _landBank = _rollAngle + a.shuffles * 3.2f * shiver + Waddle;
        _bank  = _landBank + _roll;
        _turn  = Ease( _turn , Mathf.Clamp( -need * .45f , -.6f , .6f ) * ( 1 - .6f * _sit ) + _mood.stretch * 1.1f * Mathf.Sign( _mood.preen ) , 14 , dt );

        // ── the tail works as a counterweight: held back , or thrown up as the weight comes on , shut last ──
        const float D = Mathf.Deg2Rad;
        float shut = Mathf.Max( .5f , a.foldTo );
        _spread = Mathf.Max( Mathf.Lerp( _touchSpread , .05f , Mathf.SmoothStep( 0 , 1 , ( f - .3f * shut ) / shut ) ) , ( .9f * open_ + .8f * _threat ) * l.tailFan ) + .45f * shake + TailOpen;
        float bob = f - a.sitTo;
        _tail   = _touchTail * ( 1 - Mathf.SmoothStep( 0 , 1 , f / .9f ) ) + l.tailBack * D * ( l.tailUp > 0 ? 0 : .35f ) * Hump( f , .10f , .55f )
                + l.tailUp * D * Hump( f , -.04f , 1.15f ) * Mathf.SmoothStep( 0 , 1 , f / .12f )
                - l.tailBob * D * ( bob > 0 ? Mathf.Sin( bob * 15 ) * Mathf.Exp( -bob * 1.6f ) : 0 )
                - Mathf.Clamp( _tipAngle , -30 , 30 ) * .5f * D * Mathf.SmoothStep( 0 , 1 , ( f - .4f ) / .3f )
                - .3f * l.tailBack * D * a.shuffles * Hump( at_ , .03f , .43f ) + TailUp;

        _legs = 1;
        _heave = _heaveVel = 0;
        // eyes stay on its feet until it has its balance , then the head comes up and it looks about
        _gaze  = Mathf.Lerp( _touchGaze , -6 * Hump( f , .55f , 1.5f ) , Mathf.SmoothStep( 0 , 1 , ( f - Mathf.Min( .30f , a.foldTo * .5f ) ) / .42f ) );
        _fixed = 1;

        // ── coming round to the way it wants to stand , a step at a time ──
        if ( _readyFor >= 0 ) {
            _readyFor += dt;
            float off = Angle( _faces , _ready );
            if ( Mathf.Abs( off ) > 55 ) _faces = Turned( _faces , Mathf.Clamp( off , -60 , 60 ) );
            _watchAt = DrawnPosition + _ready * 9; _watchFor = .2f;
        }
        if ( !running && _calm > .28f && _feet[0].t >= 1 && _feet[1].t >= 1 ) {
            float off = Angle( _stand , _faces );
            if ( Mathf.Abs( off ) > 7 ) _stand = Turned( _stand , Mathf.Clamp( off , -32 , 32 ) );
        }
        Face( _stand , dt , 5.5f );

        // ── the body , from the feet up ──
        Vector3 hip = Quaternion.AngleAxis( -_pitch , Vector3.right ) * new Vector3( 0 , s.standing.hip.y , s.standing.hip.z );
        Quaternion level = Quaternion.LookRotation( new Vector3( _facing.x , 0 , _facing.z ) , Vector3.up );
        Vector3 at = _mid + level * ( _hip - hip ) * size;
        if ( !_wasPerched ) { _slip = Vector3.ClampMagnitude( DrawnPosition + _touchVel * size * dt - at , size * .5f ); _wasPerched = true; }
        _slip *= Mathf.Exp( -dt * 12 );
        // at the end of its legs it stops
        _pull = Vector3.Lerp( _pull , WithinReach( at + _slip , Tilted() ) , 1 - Mathf.Exp( -dt * ( running ? 60 : 32 ) ) ); at += _pull;
        float keepFold = _fold; _fold = folds;
        Place( at + _slip , 0 );
        for ( int i = 0; i < 2; i++ ) Grip( i );
        _open = s.standing.openWings <= 0 ? 0 : _opened * s.standing.openWings * Smooth( .5f + .5f * Mathf.Sin( _clock * .9f + _seed * 20f ) );
        if ( shutters ) _open = Mathf.Min( 1 , _mood.stretch * .4f + _mood.dance * .78f );
        if ( !shutters && f > a.sitTo ) _opened = Mathf.MoveTowards( _opened , 1 , dt * .4f ); else _opened = 0;
        Send( Smooth( Mathf.Clamp01( _sit ) ) );
        _fold = keepFold;
        Look( s , DrawnRotation , dt );
        if ( _watchFor > 0 ) {
            Vector3 to = _watchAt - DrawnPosition;
            _lookTo = Mathf.Clamp( Angle( Flat( _facing ) , Flat( to ) ) , -s.standing.headTurn , s.standing.headTurn );
        }
    }
    private Vector3 _sentTo , _runFrom , _swayed , _footVelWas;
    private float _nods , _flapAmp , _shook = -1 , _open;

    // ─────────────────────────────────────────── drawing it ───────────────────────────────────────────

    private void Face( Vector3 to , float dt , float rate )
    {
        to.y = 0;
        if ( to.sqrMagnitude < 1e-6f ) return;
        Vector3 f = _facing; f.y *= Mathf.Exp( -dt * 6 );
        _facing = Vector3.Slerp( f , to.normalized , 1 - Mathf.Exp( -dt * rate ) ).normalized;
    }

    // a hummingbird beats almost level , so its wings have to turn back up as they shut or they hang straight down
    private float Raised { get { return Mathf.Max( _raise , -species.flap.tilt * Mathf.Deg2Rad * Mathf.Clamp01( _fold * 1.6f ) ); } }

    private void Place( Vector3 at , float heave )
    {
        float size = Half;
        DrawnRotation = Tilted();
        DrawnPosition = at + Vector3.up * ( heave * size );
        matrix = Matrix4x4.TRS( DrawnPosition , DrawnRotation , Vector3.one * size );
        _rode  = heave;
    }
    private float _rode;

    private void Send( float sit )
    {
        const float D = Mathf.Deg2Rad;
        beat   = new Vector4( _phase + _balance + ( _flap > 0 ? Mathf.SmoothStep( 0 , 1 , _flap ) : 0 ) , _amp , Mathf.Clamp( _fold , 0 , 1.05f ) , _turn );
        body   = new Vector4( _spread , _seed , sit , Mathf.Clamp( _rode * .3f , -.06f , .06f ) );
        stand  = new Vector4( _look * D , ( _pitch * Mathf.Cos( _roll * D ) + _gaze + HeadDown ) * _fixed * D , 0 , 0 );
        more   = new Vector4( _open > 0 ? _open : -Raised , 1 , 1 , _lift );
        land   = new Vector4( _ahead , _tail , 0 , 0 );
        step   = new Vector4( 0 , 0 , _neck , _roll * .9f * D );
        odd    = new Vector4( _oddFold * ( 1 - sit ) , _oddBeat , _oddRaise * ( 1 - sit ) , 0 );
        SendLegs(); _catch = 1;
    }

    // ─────────────────────────────────────────── leaving ───────────────────────────────────────────

    // It crouches , throws its wings up and jumps; the first beats are the deepest it makes. The brain just starts
    // flying: the body holds on to the perch for a moment and then catches up. How long , how deep and off which
    // foot depends on where it is going , how much of a hurry it is in , the wind , and who is next to it.
    private float _leaving = -1;
    private Vector3 _leftFrom , _goes;
    private float _slow = 1 , _deep = 1 , _drop , _off0 , _off1 , _about , _kick = 1 , _leanTo;
    private bool  _held;
    private const float BEATS = 2.6f;

    private float Crouch { get { return Mathf.Clamp( .05f + .16f * species.heaviness , .07f , .2f ) * _slow; } }
    public  float LeaveSeconds { get { return Crouch; } }           // from "go" to the feet coming off
    public  bool  Going        { get { return _leaving >= 0; } }
    public  float TurnsBy      { get { return _about; } }

    private void Leave()
    {
        _held = _since >= 0 && _on != null;
        float hurry = Mathf.Clamp01( _pose.effort * 2 - 1 );
        _goes = Flat( _pose.velocity.sqrMagnitude > .01f ? _pose.velocity : _pose.facing );
        _about = Angle( Flat( _facing ) , _goes );
        Vector3 wind = _on != null ? _on.wind : Vector3.zero;
        float against = -Vector3.Dot( wind , _goes ) / Mathf.Max( 2.5f , species.cruiseSpeed );
        _slow = Mathf.Lerp( Any( 1.0f , 1.9f ) , Any( .7f , 1 ) , hurry );
        _deep = Any( .75f , 1.35f ) * Mathf.Clamp( 1 - .8f * against , .45f , 1.4f ) * Habits.grand;       // into a good wind it only has to open its wings
        _kick = Any( .9f , 1.2f ) * Mathf.Lerp( .92f , 1.12f , hurry );
        bool falls = _held && _on.narrow && hurry < .7f && against < .25f && Random.value < .15f + .35f * Mathf.Clamp01( Half - .3f );
        _drop = falls ? Any( .35f , .8f ) : Random.value < .4f ? Any( 0 , .15f ) : 0;
        // it pushes off last with the outside foot
        float side = Mathf.Abs( _about ) > 12 ? Mathf.Sign( _about ) : Habits.lead , split = Any( .05f , .5f ) + Mathf.Clamp01( Mathf.Abs( _about ) / 90 ) * .3f;
        _off0 = 1 + ( side > 0 ? 0 : split ); _off1 = 1 + ( side > 0 ? split : 0 );
        _leanTo = Mathf.Clamp( _about / 60 , -1 , 1 );
        if ( _on != null ) for ( int i = 0; i < _on.sitting.Count; i++ ) {
            BirdBody b = _on.sitting[i]; if ( b == this ) continue;
            Vector3 d = b.Stance - Stance; d.y = 0;
            float near = 1 - d.magnitude / ( ( Half + b.Half ) * 1.1f );
            if ( near > 0 ) { _leanTo += ( Vector3.Dot( d , Right( Flat( _facing ) ) ) > 0 ? -.6f : .6f ) * near; b._duck = Mathf.Max( b._duck , near + .3f ); b._rollVel += Any( -50 , 50 ); b._watchAt = DrawnPosition; b._watchFor = .8f; }
        }
        _leaving = 0; _leftFrom = DrawnPosition; _phase = Mathf.Floor( _phase ) + .92f; _balance = 0; _flap = 0;
        _threat = 0; _along = Vector3.zero;
        if ( _on != null ) _leftMoved = _on.Moved( _stance );
        for ( int i = 0; i < 2; i++ ) if ( _held ) { _feet[i].rest = _feet[i].t >= 1 ? _feet[i].rest : _feet[i].now - _on.Moved( _feet[i].rest ); _feet[i].holds = true; }
        else _feet[i].holds = false;
    }
    private Vector3 _leftMoved , _along;

    // how far along: 0 = crouching , 1 = flying. Says where to draw it and how to hold the parts
    private void Leaving( float dt , ref Vector3 at , ref float rate , float freq )
    {
        float c = Crouch , size = Half , leg = species.standing.legLength;
        _leaving += dt;
        float u = _leaving / c , jump = Mathf.SmoothStep( 0 , 1 , ( u - .8f ) / ( 2.2f + 1.2f * Mathf.Min( 1 , _drop ) ) );
        // down over its feet , the weight going out over the way it is off to , and then up off them
        Vector3 held = _leftFrom - Vector3.up * ( leg * .46f * _deep * size * Hump( u , 0 , 1.7f ) )
                     + _goes * ( leg * .8f * size * Mathf.SmoothStep( 0 , 1 , ( u - .25f ) / 1.1f ) );
        if ( _on != null ) _along = _on.Moved( _stance ) - _leftMoved;
        held += _along;
        at = Vector3.Lerp( held , at , jump );
        // letting itself fall first
        at += Vector3.down * ( _drop * size * Hump( u , .9f , 3.4f + 1.2f * _drop ) );
        // wings go up during the crouch , and come down hard with the jump
        rate = u < 1 ? .08f / c : freq * 1.35f;
        PerchLoad = u < 1.3f ? 1 + 2.2f * _deep * Hump( u , .5f , 1.3f ) - .5f * _deep * Hump( u , 0 , .6f ) : 0;
        PerchPush = u < 1.3f ? _goes * ( -.8f * _deep * Hump( u , .5f , 1.3f ) ) : Vector3.zero;
        _oddBeat = Ease( _oddBeat , -.45f * _leanTo * Hump( u , .6f , 5 ) , 18 , dt );
        _oddFold = Ease( _oddFold , .25f * _leanTo * Hump( u , .4f , 5 ) , 18 , dt );
        if ( u > 1.35f + .5f && _on != null ) { _on.sitting.Remove( this ); _on = null; }
        if ( _leaving > Mathf.Max( c * 4.8f , c + BEATS / Mathf.Max( .5f , freq * 1.35f ) ) ) { _leaving = -1; if ( _on != null ) { _on.sitting.Remove( this ); _on = null; } _held = false; }
    }

    // The feet keep hold until they are pulled off , one and then the other , and trail before they are tucked away.
    private void LeavingLegs( float dt , float nose , float flare )
    {
        float u = _leaving >= 0 ? _leaving / Crouch : 9;
        for ( int i = 0; i < 2; i++ ) {
            Foot f = _feet[i]; float ang , splay , len , bend , sole , shut;
            if ( f.holds && ( _on == null || u > ( i == 0 ? _off0 : _off1 ) + .6f ) ) f.holds = false;
            if ( f.holds ) {
                f.now = f.rest + _on.Moved( f.rest );
                Leg( i , f.now , out ang , out splay , out len );
                if ( len > Reach * .985f ) f.holds = false;         // pushed off to the last bit
                else { f.ang = ang; f.splay = splay; f.bend = Bent( len ); f.shut = 0; f.sole = nose * Mathf.Deg2Rad + .9f * Mathf.SmoothStep( 0 , 1 , ( len / Reach - .7f ) / .3f ); continue; }
            }
            Hang( f , _legs , ( nose - flare ) * Mathf.Deg2Rad , Reach * .96f , 0 , out ang , out bend , out sole , out shut );
            f.ang = Ease( f.ang , ang , 9 , dt ); f.bend = Ease( f.bend , bend , 7 , dt ); f.sole = Ease( f.sole , sole , 12 , dt ); f.shut = Ease( f.shut , shut , 12 , dt ); f.splay = Ease( f.splay , 0 , 9 , dt );
        }
    }
}
