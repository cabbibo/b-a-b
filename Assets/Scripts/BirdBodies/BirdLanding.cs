using System.Collections.Generic;
using UnityEngine;

// Flies one bird from wherever it is onto a perch or a patch of ground, the way its species does it
// ( BirdSpeciesSO.landing ): swooping up from below , sinking from above , hovering down , running it off.
// Everything follows from how far is left to go and how fast the bird is moving, so it holds from any
// height, distance or speed, and the perch may move ( a branch in the wind ).
//
//   landing.Begin( species , position , velocity , perch );
//   each frame: body.SetPose( landing.Step( Time.deltaTime , perch ) );
//
// On open ground pass ground = true: it won't dip under the surface , and birds that run or hop off their
// speed touch down short of the spot and end up on it.
// Once landing.Touched is true it keeps handing back a standing pose on the perch.
public class BirdLanding
{
    public bool  Touched  { get; private set; }
    public float TimeLeft { get; private set; }       // seconds until the feet touch
    public Vector3 Position { get { return _at; } }

    private BirdSpeciesSO _s;
    private BirdLandingShape _shape;
    private Vector3 _a , _b , _c , _ta , _tb0 , _tb1 , _tc;       // start , turning point , touch , and the direction at each
    private Vector3 _perch0 , _at , _flat , _side , _velocity;
    private float _length , _left , _speed , _cruise , _touch , _brake , _brakeLength , _bank , _half , _whole , _run , _ran , _noise;
    private readonly float[] _table = new float[2 * N + 1];

    private const int N = 24;

    // How the braking is shared out over the time left ( 1 = brakes on , 0 = feet touch ): with the downstrokes ,
    // the last one hardest. Birds that hang in the air at the end have it done by then.
    private const int K = 64;
    private class Brakes { public float[] fast , far; }          // share of the speed still there , and its sum
    private static readonly Dictionary<BirdLandingShape,Brakes> _brakes = new Dictionary<BirdLandingShape,Brakes>();
    private float[] _fast , _far;
    private static Brakes Braking( BirdLandingShape s )
    {
        Brakes b;
        if ( _brakes.TryGetValue( s , out b ) ) return b;
        b = new Brakes { fast = new float[K + 1] , far = new float[K + 1] };
        for ( int i = 1; i <= K; i++ ) {
            float u = ( i - .5f ) / K , a = .55f * Mathf.SmoothStep( 0 , 1 , ( 1 - u ) * 5 );
            if ( s.brakesEarly ) a = Bump( u , .22f , 1.04f );
            else if ( s.beats.Length < 2 ) a += 1.5f * Bump( u , .08f , .7f );
            else for ( int j = 0; j < s.beats.Length - 1; j++ ) {
                float top = s.beats[j] / .95f , next = s.beats[j + 1] / .95f;
                if ( top < 1 ) a += 2.2f * Mathf.Lerp( 1 , .35f , top ) * Bump( u , Mathf.Lerp( next , top , .35f ) , top + .02f );
            }
            b.fast[i] = b.fast[i - 1] + a / K;
        }
        for ( int i = 1; i <= K; i++ ) b.far[i] = b.far[i - 1] + ( b.fast[i] + b.fast[i - 1] ) * .5f / K / b.fast[K];
        for ( int i = 1; i <= K; i++ ) b.fast[i] /= b.fast[K];
        return _brakes[s] = b;
    }
    private static float Bump( float x , float a , float b ) { if ( x <= a || x >= b ) return 0; float s = Mathf.Sin( Mathf.PI * ( x - a ) / ( b - a ) ); return s * s; }

    // How far over on its back a whiffling goose is , 0 to 1. Only with height and time to spare.
    private bool _whiffles;
    private float Over( float left )
    {
        if ( !_whiffles ) return 0;
        float x = left - _s.landing.brakeSeconds * 1.08f;
        return Mathf.SmoothStep( 0 , 1 , x / .42f ) * Mathf.SmoothStep( 0 , 1 , ( 1.25f - x ) / .5f );
    }

    public void Begin( BirdSpeciesSO species , Vector3 position , Vector3 velocity , Vector3 perch , float scale = 1 , bool ground = false )
    {
        _s = species;
        BirdSpeciesSO.Landing l = species.landing;
        _shape = l.Shape;
        Brakes brakes = Braking( _shape ); _fast = brakes.fast; _far = brakes.far;
        float half = _half = species.wingspan * .5f * scale;
        Touched = false; _at = position; _velocity = velocity; _perch0 = perch; _bank = 0; _ran = 0;
        _noise = Random.value * 40;
        _run = ground ? l.steps * l.stride * half : 0;

        // it faces the way it is going when it gets there
        Vector3 to = perch - position; to.y = 0;
        _flat = to.magnitude > half * .5f ? to.normalized : new Vector3( velocity.x , 0 , velocity.z ).normalized;
        if ( _flat.sqrMagnitude < .5f ) _flat = Vector3.forward;
        _side = new Vector3( _flat.z , 0 , -_flat.x );
        Vector3 off = species.TouchOffset() * half;
        _a = position - Vector3.up * l.hang * half;                     // the hang is added on top , and let go at the end
        _c = perch - _flat * _run + _flat * off.z + Vector3.up * off.y;

        // the turning point: under the perch and a little before it , or above it for those that come from above.
        // Close by there is less room for it
        float across = Mathf.Max( Vector3.Dot( _c - _a , _flat ) , 0 ) , room = Mathf.Clamp01( across / ( l.dipAt * half * 1.7f ) );
        float back   = Mathf.Min( l.dipAt * half , across * .52f );
        _b = _c - _flat * back;
        float slope = .12f , dip = l.dip * half * room;
        if ( ground && dip > -.12f * half ) dip = -.12f * half;
        if ( dip > 0 ) _b.y = Mathf.Min( _c.y - dip , Mathf.Lerp( _a.y , _c.y , .5f ) );
        else {
            float above = Mathf.Max( ground ? .1f * half : -half , Mathf.Min( -dip , ( _a.y - _c.y ) * .7f ) );
            _b.y  = _c.y + above;
            slope = Mathf.Clamp( above / Mathf.Max( .01f , back ) , -.1f , .6f ) * ( l.hang > 0 ? .25f : .8f );
        }

        float d1 = Vector3.Distance( _a , _b ) , d2 = Vector3.Distance( _b , _c );
        Vector3 go = velocity.sqrMagnitude > .01f ? velocity.normalized : _flat;
        Vector3 mid = dip > 0 ? _flat : ( _flat - Vector3.up * Mathf.Clamp( ( _a.y - _c.y ) / Mathf.Max( .1f , across ) , 0 , .6f ) ).normalized;
        _ta  = go * d1;
        _tb0 = mid * d1; _tb1 = mid * d2;
        _tc  = ( _flat - Vector3.up * slope ).normalized * d2 * .8f;

        _length = 0; _table[0] = 0;
        Vector3 last = _a;
        for ( int i = 1; i <= 2 * N; i++ ) { Vector3 p = Curve( (float)i / N ); _length += Vector3.Distance( last , p ); _table[i] = _length; last = p; }

        _speed  = velocity.magnitude;
        _touch  = Mathf.Max( .05f , l.touchSpeed * Mathf.Sqrt( scale ) );
        _cruise = Mathf.Max( _speed , Mathf.Max( _touch * 1.6f , species.cruiseSpeed * .6f ) );
        _brake  = l.brakeSeconds;
        _brakeLength = Brake( 1 );
        if ( _brakeLength > _length ) { _brake *= _length / _brakeLength; _brakeLength = _length; }      // short of room: brake harder
        _left = _length;
        _whole = TimeLeft = Time_( _left );
        _whiffles = l.kind == BirdLandingKind.Whiffle && _whole > l.brakeSeconds * 1.08f + 1.35f && _a.y - _c.y > 2.5f * half;
    }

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
            e.y += l.hang * _half * Mathf.Lerp( eased , fall , _shape.drops );
        }
        if ( l.wander > 0 ) {
            float w = l.wander * _half * Mathf.SmoothStep( 0 , 1 , gone / .7f ) * Mathf.SmoothStep( 0 , 1 , left / 1.1f ) , t = left + _noise;
            e += _side * w * ( Mathf.Sin( t * 4.1f ) + .5f * Mathf.Sin( t * 7.3f + 1 ) );
            e.y += w * .6f * ( Mathf.Sin( t * 5.3f + 2 ) + .5f * Mathf.Sin( t * 9.1f ) );
        }
        if ( _whiffles ) {
            // it is held up a little until it rolls , falls through it , and slides off to one side and back
            float x = left - l.brakeSeconds * 1.08f;
            e.y += .8f * _half * Mathf.SmoothStep( 0 , 1 , gone / 1.2f ) * Mathf.SmoothStep( 0 , 1 , x / 1.0f );
            e   += _side * .55f * _half * Bump( x , -.5f , 1.5f ) * Mathf.SmoothStep( 0 , 1 , gone / .6f );
        }
        return e;
    }

    public BirdBodyPose Step( float dt , Vector3 perch )
    {
        var pose = new BirdBodyPose { facing = _flat , effort = .6f , motion = BirdMotion.Landing };
        if ( !Touched && dt > 0 ) {
            float want = _left >= _brakeLength ? _cruise : Mathf.Lerp( _touch , _cruise , Read( _fast , Share( _left ) ) );
            _speed = _speed < want ? Mathf.MoveTowards( _speed , want , 5 * dt ) : want;
            _speed = Mathf.Max( _speed , _touch * .6f );
            _left -= _speed * dt;
            if ( _left <= 0 ) { _left = 0; Touched = true; }
            float gone = 1 - _left / Mathf.Max( .001f , _length );
            Vector3 was = _at , turned = new Vector3( _velocity.x , 0 , _velocity.z );
            TimeLeft  = Time_( _left ) * Mathf.Clamp( want / _speed , 1 , 2 );
            _at       = Along( _length - _left ) + Extra( Time_( _left ) ) + ( perch - _perch0 ) * ( gone * gone );      // the perch may have swayed
            _velocity = ( _at - was ) / dt;

            // lean into the turn that lines it up
            Vector3 now = new Vector3( _velocity.x , 0 , _velocity.z );
            float yaw = Mathf.Atan2( Vector3.Dot( Vector3.Cross( turned , now ) , Vector3.up ) , Vector3.Dot( turned , now ) ) / dt;
            float bank = Mathf.Clamp( Mathf.Atan2( _speed * yaw , 9.8f ) * Mathf.Rad2Deg , -40 , 40 ) * Mathf.Clamp01( TimeLeft * 2 - .6f );
            _bank = Mathf.Lerp( _bank , bank , 1 - Mathf.Exp( -8 * dt ) );
            if ( now.magnitude > .25f * _cruise && TimeLeft > .3f ) pose.facing = now;
        }
        else if ( Touched ) _ran += dt;
        pose.velocity = _velocity; pose.bank = _bank; pose.perch = perch;
        if ( !Touched ) { pose.position = _at; pose.landIn = Mathf.Max( .001f , TimeLeft ); pose.over = Over( TimeLeft ); return pose; }

        pose.motion = BirdMotion.Perched; pose.position = perch; TimeLeft = 0; pose.velocity = Vector3.zero;
        if ( _run > 0 ) {
            float all = RunSeconds;
            pose.position = perch + RunOff( _ran , all );
            if ( dt > 0 ) pose.velocity = ( RunOff( _ran + dt * .5f , all ) - RunOff( _ran - dt * .5f , all ) ) / dt;
        }
        return pose;
    }

    // Seconds it keeps going on the ground after touching.
    public float RunSeconds { get { return _run <= 0 ? 0 : _shape.hops ? _s.landing.steps * .62f * Mathf.Sqrt( _half ) : 2 * _run / Mathf.Max( .3f , _touch ); } }

    private Vector3 RunOff( float t , float all )
    {
        float u = Mathf.Clamp01( t / all );
        if ( !_shape.hops ) return -_flat * _run * ( 1 - u ) * ( 1 - u );
        // hops: stand a moment , jump , each one shorter
        int n = _s.landing.steps , i = Mathf.Min( (int)( u * n ) , n - 1 );
        float k = Mathf.Clamp01( ( u * n - i - .42f ) / .58f ) , sum = 0 , done = 0;
        for ( int j = 0; j < n; j++ ) { float w = 1f / ( 1 + .6f * j ); sum += w; if ( j < i ) done += w; else if ( j == i ) done += w * k; }
        return -_flat * _run * ( 1 - done / sum ) + Vector3.up * ( .16f * _half / ( 1 + .6f * i ) * 4 * k * ( 1 - k ) );
    }
}
