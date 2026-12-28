using System.Collections.Generic;
using UnityEngine;

// What can go wrong on the way in.
public enum BirdTrouble
{
    Whatever ,      // now and then one of the others
    None ,
    Side ,          // comes in from the side too wide , and has to throw itself over at the last moment
    Miss ,          // a little short: the feet scrape at the wood , it falls back , beats hard and gets it the second time
    Round ,         // doesn't like it , pulls out and comes round again
}

// Flies one bird from wherever it is onto a perch or a patch of ground, the way its species does it
// ( BirdSpeciesSO.landing ): swooping up from below , sinking from above , hovering down , running it off.
// Everything follows from how far is left to go and how fast the bird is moving, so it holds from any
// height, distance or speed, and the perch may move ( a branch in the wind ).
//
//   landing.Begin( species , position , velocity , perch );             a point
//   landing.Begin( species , position , velocity , branch , spot );     a BirdPerch: it sees the branch , the wind and who is there
//   each frame: body.SetPose( landing.Step( Time.deltaTime ) );
//
// No two come out the same. It turns to land across the branch , so coming from the side it arrives still swinging
// round; it aims a little wrong and puts it right late; the wind pushes it about and it leans against that; and if
// somebody is in the way it picks another place , before or halfway. If there is no room it says GaveUp: fly on.
//
// On open ground pass ground = true: it won't dip under the surface , and birds that run or hop off their
// speed touch down short of the spot and end up on it.
// Once landing.Touched is true it keeps handing back a standing pose on the perch.
public class BirdLanding
{
    public bool  Touched  { get; private set; }
    public bool  GaveUp   { get; private set; }       // no room: it stops steering for the perch and the brain should take over
    public float TimeLeft { get; private set; }       // seconds until the feet touch
    public Vector3 Position { get { return _at; } }

    // ── what the body reads ──
    public BirdPerch  On;                   // what it lands on
    public BirdHabits Habits;
    public Vector3    Spot;                 // where on it , at rest
    public Vector3    Faces;                // the way it will stand once it has shuffled round
    public BirdLandingShape Shape;
    public float[]    Beats , Sizes;        // this landing's own count of braking beats
    public float      Pace = 1;             // how much faster than the table it goes
    public readonly float[] Gain = new float[8] , Shift = new float[8];       // every part a little bigger or smaller , sooner or later
    public float      Push;                 // -1 to 1: rolling itself left or right , harder than it already leans
    public float      Gust;                 // -1 to 1: a wing being lifted by the wind , right or left
    public float      Beside;               // -1 to 1: somebody close by on the left or right
    public float      Late;                 // seconds the second foot comes after the first
    public float      First = 1;            // which foot: 1 right , -1 left
    public BirdLandingKind Kind;            // how this one comes down: the species' own , or Ski on water

    // ── what goes wrong ──
    public BirdTrouble Trouble { get; private set; }
    public float  Fixing;                   // -1 to 1: throwing itself left or right at the last moment
    public bool   Missed { get; private set; }      // it has just grabbed at the branch and not got it
    public bool   Rounding { get; private set; }    // changed its mind: on its way round for another go
    public float  RoundSide;                // which side it goes round: 1 right , -1 left , 0 = the open end of the branch
    private BirdTrouble _wants = BirdTrouble.Whatever; private BirdLandingKind _as; private bool _told;
    // Before Begin: this one goes like this. For showing , or for a brain that knows better
    public void Make( BirdTrouble trouble ) { _wants = trouble; }
    public void Use( BirdLandingKind kind ) { _as = kind; _told = true; }

    // ── what happened , for showing or testing ──
    public float CameFrom , SideSpeed , Correction;      // degrees off the way it ends up facing , half wingspans a second , how far it missed
    public int   Dodged;

    private BirdSpeciesSO _s;
    private Vector3 _a , _b , _c , _ta , _tb0 , _tb1 , _tc;       // start , turning point , touch , and the direction at each
    private Vector3 _at , _flat , _side , _slide , _velocity , _base;
    private float _length , _left , _speed , _cruise , _touch , _brake , _brakeLength , _bank , _half , _whole , _run , _ran , _noise;
    private float _miss , _missUp , _putRight , _notice , _dodge , _hop;       // aims wrong , until when; sees who is there , from when; and where it goes instead
    private Vector2 _off , _offVel;                                            // off the path: along the branch , up
    private bool  _seen;
    private float _lastStep;
    private readonly float[] _table = new float[2 * N + 1];

    private const int N = 24;

    // Still on its way , and somebody is stepping it.
    public bool Coming { get { return !Touched && !GaveUp && !Rounding && Time.time - _lastStep < .3f; } }
    public BirdSpeciesSO Species { get { return _s; } }
    public float Half { get { return _half; } }

    // How the braking is shared out over the time left ( 1 = brakes on , 0 = feet touch ): with the downstrokes ,
    // the last one hardest. Birds that hang in the air at the end have it done by then.
    private const int K = 64;
    private readonly float[] _fast = new float[K + 1] , _far = new float[K + 1];          // share of the speed still there , and its sum
    private void Braking()
    {
        BirdLandingShape s = Shape;
        for ( int i = 1; i <= K; i++ ) {
            float u = ( i - .5f ) / K , a = .55f * Mathf.SmoothStep( 0 , 1 , ( 1 - u ) * 5 );
            if ( s.brakesEarly ) a = Bump( u , .22f , 1.04f );
            else if ( Beats.Length < 2 ) a += 1.5f * Bump( u , .08f , .7f );
            else for ( int j = 0; j < Beats.Length - 1; j++ ) {
                float top = Beats[j] / .95f , next = Beats[j + 1] / .95f;
                if ( top < 1 ) a += 2.2f * Mathf.Lerp( 1 , .35f , top ) * Bump( u , Mathf.Lerp( next , top , .35f ) , top + .02f );
            }
            _fast[i] = _fast[i - 1] + a / K;
        }
        for ( int i = 1; i <= K; i++ ) _far[i] = _far[i - 1] + ( _fast[i] + _fast[i - 1] ) * .5f / K / _fast[K];
        float all = _fast[K];
        for ( int i = 1; i <= K; i++ ) _fast[i] /= all;
    }
    private static float Bump( float x , float a , float b ) { if ( x <= a || x >= b ) return 0; float s = Mathf.Sin( Mathf.PI * ( x - a ) / ( b - a ) ); return s * s; }
    private static float Any( float a , float b ) { return Mathf.Lerp( a , b , Random.value ); }

    // How far over on its back a whiffling goose is , 0 to 1. Only with height and time to spare.
    private bool _whiffles;
    private float Over( float left )
    {
        if ( !_whiffles ) return 0;
        float x = left - _brake * 1.08f;
        return Mathf.SmoothStep( 0 , 1 , x / .42f ) * Mathf.SmoothStep( 0 , 1 , ( 1.25f - x ) / .5f );
    }

    // turn a flat direction by so many degrees , to the right
    private static Vector3 Turn( Vector3 d , float deg ) { float a = deg * Mathf.Deg2Rad , c = Mathf.Cos( a ) , s = Mathf.Sin( a ); return new Vector3( d.x * c + d.z * s , 0 , d.z * c - d.x * s ); }
    private static float Between( Vector3 a , Vector3 b ) { return Mathf.Atan2( a.z * b.x - a.x * b.z , a.x * b.x + a.z * b.z ) * Mathf.Rad2Deg; }

    // A point in space , knowing nothing about it: taken for a bit of branch , a little uneven.
    public void Begin( BirdSpeciesSO species , Vector3 position , Vector3 velocity , Vector3 perch , float scale = 1 , bool ground = false )
    {
        BirdPerch p = new BirdPerch( perch );
        if ( !ground ) p.up = new Vector3( Any( -.22f , .22f ) , 1 , Any( -.22f , .22f ) ).normalized;
        Begin( species , position , velocity , p , perch , scale , ground );
    }

    public void Begin( BirdSpeciesSO species , Vector3 position , Vector3 velocity , BirdPerch on , Vector3 spot , float scale = 1 , bool ground = false )
    {
        _s = species;
        BirdSpeciesSO.Landing l = species.landing;
        Kind = _told ? _as : l.kind;
        if ( on.water && ( Kind == BirdLandingKind.RunOut || Kind == BirdLandingKind.Whiffle ) ) Kind = BirdLandingKind.Ski;
        Shape = BirdLandingShape.Of( Kind );
        Missed = Rounding = false; Fixing = 0; _retry = -1;
        if ( Habits == null ) Habits = BirdHabits.Of( Random.value * 100 );
        On = on; on.coming.Remove( this ); on.coming.Add( this ); _grounded = ground;
        float half = _half = species.wingspan * .5f * scale;
        Touched = false; GaveUp = false; _at = _base = position; _velocity = velocity; _bank = 0; _ran = 0; Dodged = 0; _lastStep = Time.time;
        _noise = Random.value * 40;
        float loose = 1 - Habits.neat;

        // ── where: some look the branch over first , some only notice who is there when they are nearly on top of them ──
        _seen   = Random.value < .35f + .5f * Habits.neat;
        _notice = Any( .55f , 1.15f );
        Spot = on.Hold( _seen ? on.Room( spot , half , null ) : spot );

        // ── which way: across the branch , rather into the wind , but it can only come round so far on the way in ──
        Vector3 to = Spot - position; to.y = 0;
        Vector3 come = to.magnitude > half * .5f ? to.normalized : new Vector3( velocity.x , 0 , velocity.z ).normalized;
        if ( come.sqrMagnitude < .5f ) come = Vector3.forward;
        Vector3 along = on.Along( Spot ) , wind = on.wind; wind.y = 0;
        float easy = Mathf.Max( 2.5f , species.cruiseSpeed );
        if ( on.narrow && along.sqrMagnitude > .5f ) {
            Faces = new Vector3( along.z , 0 , -along.x );
            if ( Vector3.Dot( Faces , come ) - Vector3.Dot( Faces , wind ) / easy * 1.2f < 0 ) Faces = -Faces;
            CameFrom = Between( Faces , come );
            _flat = Turn( Faces , Mathf.Clamp( CameFrom * Any( .22f , .5f ) , CameFrom - 75 , CameFrom + 75 ) );
            Faces = Turn( Faces , Any( -1 , 1 ) * ( 8 + 16 * loose ) );
            _slide = along;
        } else {
            CameFrom = wind.sqrMagnitude > .01f ? Mathf.Clamp( Between( come , -wind ) , -80 , 80 ) * Mathf.Clamp01( wind.magnitude / easy * 1.6f ) : 0;
            _flat = Turn( come , CameFrom + Any( -14 , 14 ) );
            CameFrom = Between( _flat , come );
            Faces = Turn( _flat , Any( -25 , 25 ) );
            _slide = new Vector3( _flat.z , 0 , -_flat.x );
        }
        _side = new Vector3( _flat.z , 0 , -_flat.x );
        Vector3 mean = ( come + _flat ).normalized;

        // ── how fast: with the wind behind it it arrives quicker , against it it nearly stands still in the air ──
        _speed  = velocity.magnitude;
        float behind = Vector3.Dot( wind , _flat ) / easy;
        _touch  = Mathf.Max( .05f , ( Shape.skis ? species.cruiseSpeed * .56f : l.touchSpeed ) * Mathf.Sqrt( scale ) * Any( .78f , 1.2f ) * Mathf.Lerp( .9f , 1.12f , Habits.bold ) * Mathf.Clamp( 1 + 1.1f * behind , .45f , 1.7f ) );
        _cruise = Mathf.Max( _speed , Mathf.Max( _touch * 1.6f , species.cruiseSpeed * .6f ) );
        float energy = _cruise / Mathf.Max( .5f , species.cruiseSpeed ) * Any( .88f , 1.12f ) + .3f * behind;
        _brake  = l.brakeSeconds * Mathf.Clamp( .5f + .5f * energy , .78f , 1.35f ) * Mathf.Lerp( 1.07f , .93f , Habits.bold );
        Pace    = .95f / Mathf.Max( .2f , _brake );
        Count( energy );
        Braking();
        for ( int i = 0; i < Gain.Length; i++ ) { Gain[i] = Habits.grand * Any( .86f , 1.14f ); Shift[i] = Any( -.045f , .045f ); }
        Gain[0] = Mathf.Lerp( 1 , Gain[0] , .6f );

        // ── aim: not quite right , and put right late. More so the faster and the less careful ──
        float reach = half * ( .25f + .75f * loose ) * Mathf.Clamp( energy , .7f , 1.3f );
        bool still = l.hang > 0 && l.hangSeconds > .3f && Shape.brakesEarly;
        _miss     = Any( -1 , 1 ) * reach * ( still ? .35f : 1 );
        _missUp   = Any( -.22f , .22f ) * reach;
        _putRight = Any( .28f , .58f ) * Mathf.Clamp( l.brakeSeconds , .6f , 1.4f );
        _off = _offVel = new Vector2(); _dodge = _hop = 0; Push = Gust = Beside = 0; SideSpeed = 0; Correction = Mathf.Abs( _miss ) / half;
        // ── and sometimes it goes really wrong ──
        Trouble = _wants; _wants = BirdTrouble.Whatever;
        if ( Trouble == BirdTrouble.Whatever ) {
            float q = Random.value; bool flits = l.hang > 0;
            Trouble = flits ? BirdTrouble.None : on.narrow && q < .03f + .06f * loose ? BirdTrouble.Miss : q < .07f + .10f * loose ? BirdTrouble.Round : Mathf.Abs( CameFrom ) > 35 && q < .65f ? BirdTrouble.Side : BirdTrouble.None;
        }
        if ( Trouble == BirdTrouble.Miss && !on.narrow ) Trouble = BirdTrouble.None;
        if ( Trouble == BirdTrouble.Side ) {
            // carried on too far the way it was going
            float s = Vector3.Dot( _slide , come ); if ( Mathf.Abs( s ) < .15f ) s = Random.value < .5f ? -1 : 1;
            _miss = Mathf.Sign( s ) * half * Any( .95f , 1.5f ); _putRight = Any( .40f , .52f ) * Mathf.Clamp( Mathf.Sqrt( half / .5f ) , .7f , 1.35f ); Correction = Mathf.Abs( _miss ) / half;
        }
        _roundAt = Trouble == BirdTrouble.Round ? Any( .26f , .46f ) * Mathf.Clamp( Mathf.Sqrt( half / .5f ) , .7f , 1.5f ) : -1;
        // it doesn't start off by that much: it drifts there
        First = Random.value < .72f ? Habits.lead : -Habits.lead;
        Late  = Any( .02f , .11f ) * Mathf.Clamp( Mathf.Sqrt( half ) , .5f , 1.2f );

        _run = Shape.skis ? half * Any( 3.6f , 6.8f ) * Mathf.Clamp( energy , .7f , 1.3f ) : on.water ? 0 : ground ? l.steps * l.stride * half * Mathf.Clamp( .55f + .5f * energy , .6f , 1.5f ) : 0;

        // ── the path. The turning point: under the perch and a little before it , or above it for those that come
        // from above. Close by there is less room for it ──
        Vector3 off = species.TouchOffset( Shape ) * half;
        _a = position - Vector3.up * l.hang * half;                     // the hang is added on top , and let go at the end
        _c = Spot - _flat * _run + _flat * off.z + Vector3.up * off.y;
        if ( Trouble == BirdTrouble.Miss ) _c += Vector3.down * ( .20f * half ) - _flat * ( .26f * half );
        float across = Mathf.Max( Vector3.Dot( _c - _a , come ) , 0 ) , room = Mathf.Clamp01( across / ( l.dipAt * half * 1.7f ) );
        // coming round takes room , the more the faster it is
        float round  = Mathf.Abs( Between( come , _flat ) ) * Mathf.Deg2Rad * _cruise * _cruise / 26;
        float back   = Mathf.Min( Mathf.Max( l.dipAt * half * Any( .85f , 1.2f ) , round ) , across * .55f );
        _b = _c - mean * back;
        // from well above it need not go under so far
        float high = Mathf.Clamp01( ( _a.y - _c.y ) / Mathf.Max( .1f , across ) * 1.6f - .25f );
        float slope = .12f , dip = l.dip * half * room * Any( .75f , 1.2f );
        if ( dip > 0 ) dip *= Mathf.Lerp( 1 , .3f , high );
        if ( ground && dip > -.12f * half ) dip = -.12f * half;
        if ( dip > 0 ) _b.y = Mathf.Min( _c.y - dip , Mathf.Lerp( _a.y , _c.y , .5f ) );
        else {
            float above = Mathf.Max( ground ? .1f * half : -half , Mathf.Min( -dip , ( _a.y - _c.y ) * .7f ) );
            _b.y  = _c.y + above;
            slope = Mathf.Clamp( above / Mathf.Max( .01f , back ) , -.1f , .6f ) * ( l.hang > 0 ? .25f : .8f );
        }

        float d1 = Vector3.Distance( _a , _b ) , d2 = Vector3.Distance( _b , _c );
        Vector3 go = velocity.sqrMagnitude > .01f ? velocity.normalized : come;
        Vector3 mid = dip > 0 ? mean : ( mean - Vector3.up * Mathf.Clamp( ( _a.y - _c.y ) / Mathf.Max( .1f , across ) , 0 , .6f ) ).normalized;
        _ta  = go * d1;
        _tb0 = mid * d1; _tb1 = mid * d2;
        // still swinging round a little as it arrives
        _tc  = ( Vector3.Slerp( _flat , mean , .45f ) - Vector3.up * slope ).normalized * d2 * .8f;

        _length = 0; _table[0] = 0;
        Vector3 last = _a;
        for ( int i = 1; i <= 2 * N; i++ ) { Vector3 p = Curve( (float)i / N ); _length += Vector3.Distance( last , p ); _table[i] = _length; last = p; }

        _brakeLength = Brake( 1 );
        if ( _brakeLength > _length ) { _brake *= _length / _brakeLength; _brakeLength = _length; }      // short of room: brake harder
        _left = _length;
        _whole = TimeLeft = Time_( _left );
        _whiffles = Kind == BirdLandingKind.Whiffle && _whole > _brake * 1.08f + 1.35f && _a.y - _c.y > 2.5f * half;
    }

    // Coming in hard it takes one more braking beat , slowly one less , and never quite in time.
    private void Count( float energy )
    {
        float[] b = Shape.beats , z = Shape.sizes;
        int n = b.Length , add = 0;
        if ( Shape.glides && n >= 4 ) {
            if ( energy > 1.12f ) add = 1;
            else if ( energy < .84f ) add = -1;
        }
        Beats = new float[n + add]; Sizes = new float[Mathf.Max( z.Length , Shape.glides ? n + add - 1 : 1 )];
        float gap = n >= 3 ? b[1] - b[2] : 0;
        for ( int i = 0; i < Beats.Length; i++ ) {
            int from = add > 0 ? Mathf.Max( 0 , i - 1 ) : add < 0 && i > 0 ? i + 1 : i;
            Beats[i] = b[from] + ( add > 0 && i <= 1 ? gap * ( i == 0 ? .7f : 1 ) : 0 );
            if ( i > 0 && i < Beats.Length - 1 ) Beats[i] += Any( -.16f , .16f ) * gap;
        }
        for ( int i = 0; i < Sizes.Length; i++ ) {
            int from = Mathf.Clamp( add > 0 ? ( i <= 1 ? i : i - 1 ) : add < 0 && i > 0 ? i + 1 : i , 0 , z.Length - 1 );
            Sizes[i] = z[from] * ( z[from] > 0 ? Any( .85f , 1.15f ) * Habits.grand : 1 );
        }
    }

    // Leave it: the brain has something better to do.
    public void Cancel() { if ( On != null ) On.coming.Remove( this ); GaveUp = !Touched; }

    private float Brake( float u ) { return _brake * ( _touch * u + ( _cruise - _touch ) * Read( _far , u ) ); }
    private static float Read( float[] t , float u ) { u = Mathf.Clamp01( u ) * K; int i = Mathf.Min( (int)u , K - 1 ); return Mathf.Lerp( t[i] , t[i + 1] , u - i ); }

    private float Share( float left )
    {
        float a = 0 , b = 1;
        for ( int i = 0; i < 14; i++ ) { float m = ( a + b ) * .5f; if ( Brake( m ) < left ) a = m; else b = m; }
        return ( a + b ) * .5f;
    }
    private float Time_( float left ) { return left >= _brakeLength ? _brake + ( left - _brakeLength ) / _cruise : Share( left ) * _brake; }

    private Vector3 Curve( float u )
    {
        bool first = u < 1; float t = first ? u : Mathf.Min( u - 1 , 1 ) , t2 = t * t , t3 = t2 * t;
        Vector3 p = first ? _a : _b , q = first ? _b : _c , m = first ? _ta : _tb1 , n = first ? _tb0 : _tc;
        return p * ( 2 * t3 - 3 * t2 + 1 ) + m * ( t3 - 2 * t2 + t ) + q * ( 3 * t2 - 2 * t3 ) + n * ( t3 - t2 );
    }
    private Vector3 Along( float s )
    {
        int i = 0; while ( i < 2 * N - 1 && _table[i + 1] < s ) i++;
        return Curve( ( i + Mathf.InverseLerp( _table[i] , _table[i + 1] , s ) ) / N );
    }

    // what is laid over the path: the last stretch straight down , wandering , and the height lost upside down
    private Vector3 Extra( float left )
    {
        BirdSpeciesSO.Landing l = _s.landing;
        Vector3 e = Vector3.zero;
        float gone = Mathf.Max( 0 , _whole - left );
        if ( l.hang > 0 ) {
            float all = Mathf.Min( l.hangSeconds , _whole ) , u = Mathf.Clamp01( left / Mathf.Max( .01f , all ) );
            float eased = u * u * ( 3 - 2 * u ) * .75f + ( 1 - ( 1 - u ) * ( 1 - u ) ) * .25f , fall = 1 - ( 1 - u ) * ( 1 - u );
            e.y += l.hang * _half * Mathf.Lerp( eased , fall , Shape.drops );
        }
        if ( l.wander > 0 ) {
            float w = l.wander * _half * Mathf.SmoothStep( 0 , 1 , gone / .7f ) * Mathf.SmoothStep( 0 , 1 , left / 1.1f ) , t = left + _noise;
            e += _side * w * ( Mathf.Sin( t * 4.1f ) + .5f * Mathf.Sin( t * 7.3f + 1 ) );
            e.y += w * .6f * ( Mathf.Sin( t * 5.3f + 2 ) + .5f * Mathf.Sin( t * 9.1f ) );
        }
        if ( _whiffles ) {
            // it is held up a little until it rolls , falls through it , and slides off to one side and back
            float x = left - _brake * 1.08f;
            e.y += .8f * _half * Mathf.SmoothStep( 0 , 1 , gone / 1.2f ) * Mathf.SmoothStep( 0 , 1 , x / 1.0f );
            e   += _side * .55f * _half * Bump( x , -.5f , 1.5f ) * Mathf.SmoothStep( 0 , 1 , gone / .6f );
        }
        return e;
    }

    // Somebody in the way? Further along , the other side of them , or not at all.
    private void Avoid()
    {
        Beside = 0;
        float near = 9;
        for ( int i = 0; i < On.sitting.Count; i++ ) {
            Vector3 d = On.sitting[i].Stance - ( Spot + _slide * _dodge ); d.y = 0;
            float x = Vector3.Dot( d , _side ) , far = d.magnitude / ( ( _half + On.sitting[i].Half ) * .9f );
            if ( far < near ) { near = far; Beside = ( x < 0 ? -1 : 1 ) * Mathf.Clamp01( 1.35f - far ); }
            // over their heads , not through them
            d = On.sitting[i].Stance - _at; float up = d.y; d.y = 0;
            far = d.magnitude / ( ( _half + On.sitting[i].Half ) * .8f );
            if ( far < 1 && up > -1.6f * On.sitting[i].Half && TimeLeft > .3f ) _hop = Mathf.Max( _hop , ( 1 - far ) * .7f * _half );
        }
        if ( TimeLeft > _notice || ( _seen && TimeLeft < .3f ) || TimeLeft < .16f ) return;
        Vector3 now = On.Next( Spot , _slide , _dodge );
        float space = On.Space( now , _half , null );
        if ( space >= .68f ) return;
        // as far as it can still get there in the time
        Vector3 other = On.Room( now , _half , null );
        float room = On.Space( other , _half , null ) , move = Vector3.Distance( other , now ) * ( Vector3.Dot( other - now , _slide ) < 0 ? -1 : 1 );
        if ( room < .5f && space < .5f && TimeLeft > .3f ) { GaveUp = true; On.coming.Remove( this ); return; }
        if ( room <= space + .05f ) return;
        _dodge += move; Dodged++;
        _notice = TimeLeft - .22f;                      // and look again in a moment
    }

    // The wind , here , now. Around zero , about one at most.
    private float Blow( float t ) { return .6f * Mathf.Sin( t * 2.3f ) + .5f * Mathf.Sin( t * 5.1f + 1.3f ) + .3f * Mathf.Sin( t * 9.7f + 4 ); }

    // For a perch that is only a point the caller moves about.
    public BirdBodyPose Step( float dt , Vector3 perch ) { On.at = perch; return Step( dt ); }

    public BirdBodyPose Step( float dt )
    {
        BirdBodyPose pose = new BirdBodyPose { facing = _flat , effort = .6f , motion = BirdMotion.Landing , flight = this };
        _lastStep = Time.time;
        if ( Rounding ) { GoRound( dt , ref pose ); if ( Rounding ) return pose; }
        if ( _retry >= 0 && !Touched ) { Again( dt , ref pose ); return pose; }
        if ( !Touched && dt > 0 ) {
            float want = _left >= _brakeLength ? _cruise : Mathf.Lerp( _touch , _cruise , Read( _fast , Share( _left ) ) );
            _speed = _speed < want ? Mathf.MoveTowards( _speed , want , 5 * dt ) : want;
            _speed = Mathf.Max( _speed , _touch * .6f );
            _left -= _speed * dt;
            if ( _left <= 0 ) { _left = 0; if ( Trouble == BirdTrouble.Miss ) { Scrape(); Again( dt , ref pose ); return pose; } Touched = true; }
            float gone = 1 - _left / Mathf.Max( .001f , _length );
            Vector3 was = _at;
            TimeLeft  = Time_( _left ) * Mathf.Clamp( want / _speed , 1 , 2 );
            float left = TimeLeft , clock = _whole - left + _noise;

            // ── off the path and back: the wrong aim , somebody in the way , the wind. It steers against all of it ,
            // harder as it gets near , but no harder than a bird can ──
            if ( !GaveUp ) Avoid();
            if ( left < _roundAt && _left > 0 ) { PullOut(); GoRound( dt , ref pose ); return pose; }
            float light = Mathf.Clamp( Mathf.Sqrt( .6f / Mathf.Max( .05f , _half ) ) , .6f , 1.7f );
            float blow  = On.gusts * ( .6f + .28f * On.wind.magnitude ) * light;
            Gust = Mathf.Clamp( Blow( clock ) * blow * .55f , -1 , 1 );
            float body = Mathf.Clamp( _half , .18f , 1.1f );
            float hard = Mathf.Lerp( 4.5f , 12 , Mathf.SmoothStep( 0 , 1 , 1 - ( left - .08f ) / .8f ) ) , most = ( Trouble == BirdTrouble.Side ? 44 : 26 ) * body;
            Vector2 aim = new Vector2( ( left > _putRight ? _miss * Mathf.SmoothStep( 0 , 1 , ( _whole - left ) / .5f ) : 0 ) + _dodge , ( left > _putRight * .8f ? _missUp : 0 ) + _hop );
            _hop = Mathf.MoveTowards( _hop , 0 , dt * _half * 2 );
            int n = Mathf.Clamp( Mathf.CeilToInt( dt / .006f ) , 1 , 16 ); float h = dt / n , push = 0;
            for ( int i = 0; i < n; i++ ) {
                push = Mathf.Clamp( ( aim.x - _off.x ) * hard * hard - _offVel.x * hard * 1.35f , -most , most );
                float lift = Mathf.Clamp( ( aim.y - _off.y ) * hard * hard - _offVel.y * hard * 1.7f , -most , most );
                _offVel.x += ( push + Blow( clock ) * blow * 5 * body ) * h;
                _offVel.y += ( lift + Blow( clock * 1.3f + 7 ) * blow * 3 * body ) * h;
                _off.x += _offVel.x * h; _off.y += _offVel.y * h;
            }
            Fixing = Mathf.Lerp( Fixing , Trouble == BirdTrouble.Side && left < _putRight ? Mathf.Clamp( push / most * 1.3f , -1 , 1 ) * Mathf.Sign( Vector3.Dot( _slide , _side ) ) : 0 , 1 - Mathf.Exp( -dt * 18 ) );

            // the foot takes the branch where it finds it , so a miss along it stays a miss
            Vector3 there = Spot + _slide * _off.x , hold = On.Next( Spot , _slide , _off.x );
            Vector3 path = Along( _length - _left ) + Extra( Time_( _left ) );
            _at = path + _slide * _off.x + Vector3.up * ( _off.y * Mathf.SmoothStep( 0 , 1 , left / .3f ) )
                + ( hold - there ) * ( gone * gone );
            // the branch moves , the wave goes by: what counts is where it will touch
            _at += On.Moved( On.water ? _at : hold ) * ( gone * gone );
            Vector3 v = ( _at - was ) / dt , way = ( path - _base ) / dt;
            _base = path;

            // ── lean into whatever is turning it , and for a moment push harder than it leans ──
            Vector3 pull = ( v - _velocity ) / dt; _velocity = v;
            Vector3 now = new Vector3( way.x , 0 , way.z ) + _slide * _offVel.x * .4f;
            bool goes = now.magnitude > .2f * _cruise && left > .22f;
            if ( goes ) pose.facing = Vector3.Slerp( _flat , now.normalized , Mathf.SmoothStep( 0 , 1 , ( left - .2f ) / .5f ) );
            Vector3 right = new Vector3( pose.facing.z , 0 , -pose.facing.x ).normalized;
            float bank = _whole - left < dt * 2.5f ? 0 : Mathf.Clamp( Mathf.Atan2( Vector3.Dot( pull , right ) , 9.8f * Mathf.Clamp( body * 1.4f , .6f , 1.1f ) ) * Mathf.Rad2Deg , Trouble == BirdTrouble.Side ? -66 : -48 , Trouble == BirdTrouble.Side ? 66 : 48 );
            bank *= Mathf.Lerp( .55f , 1 , Mathf.Clamp01( left * 2 ) );
            float lag = 1 - Mathf.Exp( -9 * dt );
            Push  = Mathf.Lerp( Push , Mathf.Clamp( ( bank - _bank ) / 26 , -1 , 1 ) , 1 - Mathf.Exp( -30 * dt ) );
            _bank = Mathf.Lerp( _bank , bank , lag );
            SideSpeed = Vector3.Dot( _velocity , right ) / _half;

            if ( Touched ) {
                Spot = hold; On.coming.Remove( this );
                // whichever foot hangs lower gets there first
                if ( Mathf.Abs( _bank ) > 7 && _run <= 0 ) First = _bank > 0 ? 1 : -1;
                Late *= 1 + Mathf.Abs( _bank ) / 18;
            }
        }
        else if ( Touched ) _ran += dt;
        pose.velocity = _velocity; pose.bank = _bank; pose.perch = Spot + On.Moved( Spot ) + ( Touched ? Vector3.zero : _slide * _off.x );
        if ( !Touched ) { pose.position = _at; pose.landIn = Mathf.Max( .001f , TimeLeft ); pose.over = Over( TimeLeft ); return pose; }

        pose.motion = BirdMotion.Perched; pose.position = Spot + On.Moved( Spot ); TimeLeft = 0; pose.velocity = Vector3.zero;
        if ( _run > 0 ) {
            float all = RunSeconds;
            pose.position += RunOff( _ran , all );
            if ( On.water ) pose.position += On.Moved( pose.position ) - On.Moved( Spot );         // over the wave that is under it now
            if ( dt > 0 ) pose.velocity = ( RunOff( _ran + dt * .5f , all ) - RunOff( _ran - dt * .5f , all ) ) / dt;
        }
        return pose;
    }

    // ── the branch wasn't where the feet were ──
    private float _retry = -1 , _retryAll , _roundAt = -1;
    private Vector3 _ra , _rv , _rc;
    private int _turnAt; private readonly Vector3[] _turns = new Vector3[4];
    private void Scrape()
    {
        Missed = true; Trouble = BirdTrouble.None; _retry = 0;
        _retryAll = Any( .56f , .72f ) * Mathf.Clamp( Mathf.Sqrt( _half / .5f ) , .6f , 1.6f );
        _ra = _at; _rv = _velocity * .55f + Vector3.down * ( .9f * _half );
        // from here it is right on top of it
        Vector3 off = _s.TouchOffset( Shape ) * _half;
        _rc = On.Next( Spot , _slide , _off.x ) + _flat * off.z + Vector3.up * off.y;
        if ( Beats.Length > 1 ) { Beats = new float[] { 1.2f , .9f , .37f , .185f , 0 }; Sizes = new float[] { 1 , 1.3f * Habits.grand , 1.3f , 1.1f }; }
        Pace = .55f / _retryAll; Late *= .6f;
    }
    private void Again( float dt , ref BirdBodyPose pose )
    {
        _retry += dt; float u = Mathf.Clamp01( _retry / _retryAll ) , u2 = u * u , u3 = u2 * u; Vector3 was = _at , hold = On.Next( Spot , _slide , _off.x );
        Vector3 m0 = _rv * _retryAll , m1 = ( _flat * .5f - Vector3.up * .55f ) * _half;
        _at = _ra * ( 2 * u3 - 3 * u2 + 1 ) + m0 * ( u3 - 2 * u2 + u ) + _rc * ( 3 * u2 - 2 * u3 ) + m1 * ( u3 - u2 );
        // falls back off it first
        _at += ( _flat * -.34f - Vector3.up * .20f ) * ( _half * Bump( u , -.02f , .75f ) ) + On.Moved( hold ) * u2;
        if ( dt > 0 ) _velocity = ( _at - was ) / dt;
        TimeLeft = _retryAll - _retry; _bank = Mathf.Lerp( _bank , 16 * Mathf.Sin( _retry * 13 ) * ( 1 - u ) , 1 - Mathf.Exp( -dt * 10 ) );
        Push = Mathf.Sin( _retry * 17 ) * .8f * ( 1 - u ); Gust = 0;
        pose.velocity = _velocity; pose.bank = _bank; pose.facing = _flat; pose.effort = 1; pose.perch = hold + On.Moved( hold ); pose.position = _at; pose.landIn = Mathf.Max( .001f , TimeLeft );
        if ( u >= 1 ) { Touched = true; Spot = hold; _run = 0; On.coming.Remove( this ); TimeLeft = 0; }
    }

    // for whoever keeps it off the ground while it goes round
    public void Raise( float y , float dt ) { if ( _at.y < y ) _at.y += Mathf.Min( ( y - _at.y ) * ( 1 - Mathf.Exp( -dt * 8 ) ) , 4 * _half * dt ); }

    // ── no. Round again ──
    private void PullOut()
    {
        Rounding = true; Trouble = BirdTrouble.None; On.coming.Remove( this ); Push = Gust = Beside = 0; _turnAt = 0;
        float side = RoundSide , v = _s.cruiseSpeed * .85f , r = Mathf.Max( 4.5f * _half , v * v / 10.5f ) , over = _at.y > Spot.y - .1f * _half || !On.narrow ? 1.3f : -1.1f;
        if ( side == 0 ) side = On.narrow ? ( On.Left( Spot , _side ) > On.Left( Spot , -_side ) ? 1 : -1 ) : Random.value < .5f ? 1 : -1;
        Vector3 s = _side * side;
        _turns[0] = Spot + _flat * ( 2.2f * _half ) + s * ( 1.7f * _half ) + Vector3.up * ( over * _half );
        _turns[1] = Spot + _flat * ( r * .9f ) + s * ( r * .95f ) + Vector3.up * ( 1.4f * _half );
        _turns[2] = Spot + s * ( r * 1.9f ) + Vector3.up * ( 1.8f * _half );
        _turns[3] = Spot - _flat * Mathf.Max( r * 1.2f , 8 * _half ) + s * ( r * 1.2f ) + Vector3.up * ( 1.5f * _half );
    }
    private void GoRound( float dt , ref BirdBodyPose pose )
    {
        Vector3 to = _turns[_turnAt] - _at; float far = to.magnitude;
        if ( far < 1.6f * _half || ( _turnAt < 3 && Vector3.Dot( to , _turns[_turnAt + 1] - _turns[_turnAt] ) < 0 && far < 4 * _half ) ) {
            _turnAt++;
            if ( _turnAt > 3 ) { _wants = BirdTrouble.None; Begin( _s , _at , _velocity , On , Spot , _half / ( _s.wingspan * .5f ) , _grounded ); return; }
            to = _turns[_turnAt] - _at;
        }
        // as fast as it can come round , no faster
        float v = _velocity.magnitude; Vector3 go = v > .01f ? _velocity / v : _flat , want = to.normalized;
        float most = Mathf.Max( 14 , v * 1.2f ) / Mathf.Max( 1.5f , v ) * dt , off = Mathf.Acos( Mathf.Clamp( Vector3.Dot( go , want ) , -1 , 1 ) );
        Vector3 dir = off > 1e-4f ? Vector3.Slerp( go , want , Mathf.Min( 1 , most / off ) ) : want;
        float turning = dt > 0 ? Mathf.Clamp( Mathf.Atan2( go.z * dir.x - go.x * dir.z , go.x * dir.x + go.z * dir.z ) / dt , -4 , 4 ) : 0;
        v = Mathf.MoveTowards( v , _s.cruiseSpeed * .85f , dt * _s.cruiseSpeed * 1.1f );
        _velocity = dir * v; _at += _velocity * dt;
        _bank = Mathf.Lerp( _bank , Mathf.Clamp( Mathf.Atan2( v * turning , 9.8f ) * Mathf.Rad2Deg , -58 , 58 ) , 1 - Mathf.Exp( -dt * 7 ) );
        TimeLeft = 9;
        pose.motion = BirdMotion.Flapping; pose.flight = null; pose.position = _at; pose.velocity = _velocity; pose.facing = _velocity; pose.bank = _bank; pose.effort = _turnAt < 2 ? 1 : .55f;
    }
    private bool _grounded;

    // Where the feet are aiming , at rest: the middle between them.
    public Vector3 Aim { get { return Touched ? Spot : On.Next( Spot , _slide , _off.x ) - ( _run > 0 ? _flat * _run : Vector3.zero ); } }
    public Vector3 Flat { get { return _flat; } }
    public bool    Running { get { return Touched && _run > 0 && _ran < RunSeconds; } }

    // Seconds it keeps going on the ground after touching.
    public float RunSeconds { get { return _run <= 0 ? 0 : Shape.hops ? _s.landing.steps * .62f * Mathf.Sqrt( _half ) : 2 * _run / Mathf.Max( .3f , _touch ); } }

    private Vector3 RunOff( float t , float all )
    {
        float u = Mathf.Clamp01( t / all );
        if ( !Shape.hops ) return -_flat * _run * ( 1 - u ) * ( 1 - u );
        // hops: stand a moment , jump , each one shorter
        int n = _s.landing.steps , i = Mathf.Min( (int)( u * n ) , n - 1 );
        float k = Mathf.Clamp01( ( u * n - i - .42f ) / .58f ) , sum = 0 , done = 0;
        for ( int j = 0; j < n; j++ ) { float w = 1f / ( 1 + .6f * j ); sum += w; if ( j < i ) done += w; else if ( j == i ) done += w * k; }
        return -_flat * _run * ( 1 - done / sum ) + Vector3.up * ( .16f * _half / ( 1 + .6f * i ) * 4 * k * ( 1 - k ) );
    }
}
