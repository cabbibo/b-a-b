using UnityEngine;

// Flies one bird from wherever it is down onto a perch, the way real birds do it: sink below the perch,
// swoop up at it so the climb eats the speed, brake hard, and arrive slow and reared up with the feet out.
// Everything follows from how far is left to go and how fast the bird is moving, so it holds from any
// height, distance or speed, and the perch may move ( a branch in the wind ).
//
//   landing.Begin( species , position , velocity , perch );
//   each frame: body.SetPose( landing.Step( Time.deltaTime , perch ) );
//
// Once landing.Touched is true it keeps handing back a standing pose on the perch.
public class BirdLanding
{
    public bool  Touched  { get; private set; }
    public float TimeLeft { get; private set; }       // seconds until the feet touch
    public Vector3 Position { get { return _at; } }

    private BirdSpeciesSO _s;
    private Vector3 _a , _b , _c , _ta , _tb0 , _tb1 , _tc;       // start , lowest point , perch , and the direction at each
    private Vector3 _perch0 , _at , _flat , _velocity;
    private float _length , _left , _speed , _cruise , _touch , _brake , _brakeLength , _bank;
    private readonly float[] _table = new float[2 * N + 1];

    private const int N = 24;

    // How the braking is shared out over the time left ( 1 = brakes on , 0 = feet touch ).
    // Two big downstrokes do most of it, the last one hardest.
    private const int K = 64;
    private static float[] _fast , _far;            // share of the speed still there , and its sum
    private static void Braking()
    {
        if ( _fast != null ) return;
        var f = new float[K + 1]; var d = new float[K + 1];
        for ( int i = 1; i <= K; i++ ) {
            float u = ( i - .5f ) / K;
            float a = .55f * Mathf.SmoothStep( 0 , 1 , ( 1 - u ) * 5 ) + .9f * Bump( u , .64f , .92f ) + 2.3f * Bump( u , .16f , .48f );
            f[i] = f[i - 1] + a / K;
        }
        for ( int i = 1; i <= K; i++ ) d[i] = d[i - 1] + ( f[i] + f[i - 1] ) * .5f / K / f[K];
        for ( int i = 1; i <= K; i++ ) f[i] /= f[K];
        _far = d; _fast = f;
    }
    private static float Bump( float x , float a , float b ) { if ( x <= a || x >= b ) return 0; float s = Mathf.Sin( Mathf.PI * ( x - a ) / ( b - a ) ); return s * s; }

    public void Begin( BirdSpeciesSO species , Vector3 position , Vector3 velocity , Vector3 perch , float scale = 1 )
    {
        Braking();
        _s = species;
        BirdSpeciesSO.Landing l = species.landing;
        float half = species.wingspan * .5f * scale;
        Touched = false; _at = position; _velocity = velocity; _perch0 = perch; _bank = 0;

        // it faces the way it is going when it gets there
        Vector3 to = perch - position; to.y = 0;
        _flat = to.magnitude > half * .5f ? to.normalized : new Vector3( velocity.x , 0 , velocity.z ).normalized;
        if ( _flat.sqrMagnitude < .5f ) _flat = Vector3.forward;
        Vector3 off = species.TouchOffset() * half;
        _a = position;
        _c = perch + _flat * off.z + Vector3.up * off.y;

        // the lowest point: under the perch and a little before it. Close by there is less room for the swoop
        float across = Mathf.Max( Vector3.Dot( _c - _a , _flat ) , 0 ) , room = Mathf.Clamp01( across / ( l.dipAt * half * 1.7f ) );
        float back   = Mathf.Min( l.dipAt * half , across * .52f );
        _b   = _c - _flat * back;
        _b.y = Mathf.Min( _c.y - l.dip * half * room , Mathf.Lerp( _a.y , _c.y , .5f ) );

        float d1 = Vector3.Distance( _a , _b ) , d2 = Vector3.Distance( _b , _c );
        Vector3 go = velocity.sqrMagnitude > .01f ? velocity.normalized : _flat;
        _ta  = go * d1;
        _tb0 = _flat * d1; _tb1 = _flat * d2;
        _tc  = ( _flat - Vector3.up * .12f ).normalized * d2 * .8f;       // over the top of the climb , just starting to drop on

        _length = 0; _table[0] = 0;
        Vector3 last = _a;
        for ( int i = 1; i <= 2 * N; i++ ) { Vector3 p = Curve( (float)i / N ); _length += Vector3.Distance( last , p ); _table[i] = _length; last = p; }

        _speed  = velocity.magnitude;
        _touch  = Mathf.Max( .1f , l.touchSpeed * Mathf.Sqrt( scale ) );
        _cruise = Mathf.Max( _speed , Mathf.Max( _touch * 1.6f , species.cruiseSpeed * .6f ) );
        _brake  = l.brakeSeconds;
        _brakeLength = Brake( 1 );
        if ( _brakeLength > _length ) { _brake *= _length / _brakeLength; _brakeLength = _length; }      // short of room: brake harder
        _left = _length;
        TimeLeft = Time_( _left );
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
            _at       = Along( _length - _left ) + ( perch - _perch0 ) * ( gone * gone );      // the perch may have swayed
            _velocity = ( _at - was ) / dt;
            TimeLeft  = Time_( _left ) * Mathf.Clamp( want / _speed , 1 , 2 );

            // lean into the turn that lines it up
            Vector3 now = new Vector3( _velocity.x , 0 , _velocity.z );
            float yaw = Mathf.Atan2( Vector3.Dot( Vector3.Cross( turned , now ) , Vector3.up ) , Vector3.Dot( turned , now ) ) / dt;
            float bank = Mathf.Clamp( Mathf.Atan2( _speed * yaw , 9.8f ) * Mathf.Rad2Deg , -40 , 40 ) * Mathf.Clamp01( TimeLeft * 2 - .6f );
            _bank = Mathf.Lerp( _bank , bank , 1 - Mathf.Exp( -8 * dt ) );
            if ( now.sqrMagnitude > .01f && TimeLeft > .3f ) pose.facing = now;
        }
        pose.velocity = _velocity; pose.bank = _bank; pose.perch = perch;
        if ( Touched ) { pose.motion = BirdMotion.Perched; pose.position = perch; TimeLeft = 0; }
        else           { pose.position = _at; pose.landIn = Mathf.Max( .001f , TimeLeft ); }
        return pose;
    }
}
