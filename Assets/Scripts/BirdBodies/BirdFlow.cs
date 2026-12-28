using UnityEngine;

// What a bird's wings and tail do after its body has turned. The body leads , the wings keep going the way
// they went and catch up , tips last , a little past and back. A long tail follows like a ribbon: each point
// goes where the one before it was , slower in the air , hanging down when the bird sits.
//
// Only for species with a length under Follow. Everything here is about how it's drawn: DrawnPosition ,
// DrawnRotation and the feet stay exactly where BirdBody put them.
public partial class BirdBody
{
    private const int LINKS = 6;

    private class Following
    {
        public bool       on;
        public Quaternion q;                                    // the body , softened
        public Vector3    spin , at , vel , lag , lagVel;       // lag: roll , yaw , up and down , in radians
        public float      clock;
        public readonly Vector3[] node = new Vector3[LINKS + 1] , nodeVel = new Vector3[LINKS + 1];
    }

    private Following _follow;

    // what the renderer reads: lag , then a turn sideways and up for each link
    internal Vector4 lag , trailA , trailB , trailC;
    internal int  drawnAt = -9;
    internal bool Follows { get { return _follow != null; } }

    // After Step , before it's drawn. fresh: it wasn't drawn last frame , so there's nothing to follow on from.
    internal void Follow( float dt , bool fresh )
    {
        BirdSpeciesSO.Follow set = species.follow;
        if ( set == null || set.tailLength <= 0 ) { _follow = null; return; }
        if ( _follow == null ) _follow = new Following { clock = _seed * 9 };
        Following w = _follow;

        float half = species.wingspan * .5f * scale;
        if ( half <= 0 || dt <= 0 ) return;
        dt = Mathf.Min( dt , .05f );
        Vector3    to    = matrix.GetColumn( 3 );
        Quaternion q     = Quaternion.LookRotation( matrix.GetColumn( 2 ) , matrix.GetColumn( 1 ) );
        float      still = Mathf.Clamp01( body.z ) , feet = Mathf.Max( still , Mathf.Clamp01( stand.w ) );

        if ( fresh || !w.on || ( to - w.at ).sqrMagnitude > Mathf.Pow( half * 6 + dt * 60 , 2 ) ) {
            w.on = true; w.q = q; w.at = to; w.spin = w.vel = w.lag = w.lagVel = Vector3.zero;
            Vector3 b = to + q * new Vector3( 0 , species.tail.root.x , species.tail.root.y ) * half , back = q * Vector3.back * ( set.tailLength * half / LINKS );
            for ( int i = 0; i <= LINKS; i++ ) { w.node[i] = b + back * i; w.nodeVel[i] = Vector3.zero; }
        }

        w.clock += dt;
        int   steps = Mathf.CeilToInt( dt / .0125f );
        float h = dt / steps , root = Mathf.Sqrt( Mathf.Max( .05f , half ) ) , big = Mathf.Max( .1f , half );
        float quick = Mathf.Min( 26 , 11 / Mathf.Pow( big , .3f ) ) * ( 1 + 2.2f * feet );
        float most  = Mathf.Min( 9 , 3.6f / Mathf.Pow( big , .35f ) ) * ( 1 + 3 * feet );
        Vector3 from = w.at , tail = new Vector3( 0 , species.tail.root.x , species.tail.root.y );
        for ( int i = 1; i <= steps; i++ ) {
            Quaternion was = w.q;
            Vector3 at = Vector3.Lerp( from , to , (float)i / steps );
            Turn( w , q , quick , most , h );
            Wings( w , was , at , set.give , root , h );
            Trail( w , at , tail , half , root , still , set , h );
        }
        w.at = to;

        // with its feet out it has to be exactly where the landing put it
        Quaternion drawn = Quaternion.Slerp( w.q , q , feet );
        matrix = Matrix4x4.TRS( to , drawn , Vector3.one * half );
        lag    = w.lag * ( 1 - still );
        Quaternion inv = Quaternion.Inverse( drawn );
        float last = 0;
        for ( int i = 0; i < LINKS; i++ ) {
            Vector3 d = inv * ( w.node[i + 1] - w.node[i] );
            float flat = Mathf.Sqrt( d.x * d.x + d.z * d.z ) , a = flat < 1e-6f ? last : Mathf.Atan2( d.x , -d.z );
            a += Mathf.Round( ( last - a ) / ( 2 * Mathf.PI ) ) * 2 * Mathf.PI;     // never the long way round
            last = a;
            float up = Mathf.Atan2( d.y , flat );
            if      ( i < 2 ) { trailA[i * 2] = a;         trailA[i * 2 + 1] = up; }
            else if ( i < 4 ) { trailB[( i - 2 ) * 2] = a; trailB[( i - 2 ) * 2 + 1] = up; }
            else              { trailC[( i - 4 ) * 2] = a; trailC[( i - 4 ) * 2 + 1] = up; }
        }
    }

    // the body turns no faster than a bird can , and stops softly
    private static void Turn( Following w , Quaternion to , float quick , float most , float h )
    {
        Quaternion e = to * Quaternion.Inverse( w.q );
        if ( e.w < 0 ) e = new Quaternion( -e.x , -e.y , -e.z , -e.w );
        Vector3 axis = new Vector3( e.x , e.y , e.z );
        float s = axis.magnitude;
        axis = s > 1e-7f ? axis * ( 2 * Mathf.Atan2( s , e.w ) / s ) : Vector3.zero;
        w.spin = Vector3.ClampMagnitude( ( w.spin + axis * ( quick * quick * h ) ) / ( 1 + 2 * .86f * quick * h ) , most );
        Vector3 d = w.spin * ( h * .5f );
        w.q = Quaternion.Normalize( new Quaternion( d.x , d.y , d.z , 1 ) * w.q );
    }

    // the tips keep going the way they went , catch up , go a little past and settle
    private static void Wings( Following w , Quaternion was , Vector3 at , float give , float root , float h )
    {
        Vector3 up = w.q * Vector3.up , right = w.q * Vector3.right;
        float roll = Vector3.Dot( right - was * Vector3.right , up ) / h;
        float yaw  = Vector3.Dot( w.q * Vector3.forward - was * Vector3.forward , right ) / h;
        // ( at the first small step of a frame w.at is still where the last frame ended )
        Vector3 vel = Vector3.Lerp( w.vel , ( at - w.at ) / h , 1 - Mathf.Exp( -h * 9 ) );
        float lift = Vector3.Dot( vel - w.vel , up ) / h;
        w.vel = vel; w.at = at;

        float k = Mathf.Min( 34 , 13 / root );
        for ( int j = 0; j < 3; j++ ) {
            float rate = j == 2 ? 0 : Mathf.Clamp( j == 0 ? roll : yaw , -11 , 11 ) * give;
            float push = j == 2 ? -Mathf.Clamp( lift , -40 , 40 ) * .10f * give / Mathf.Max( .3f , root ) : 0;
            float v = w.lagVel[j] + ( -w.lag[j] * k * k + push * k ) * h;
            v  = rate + ( v - rate ) * Mathf.Exp( -k * .62f * h );
            v -= v * k * .12f * h;
            float x = w.lag[j] + ( v - rate ) * h , far = j == 2 ? .35f : .62f;
            if ( Mathf.Abs( x ) > far ) { x = Mathf.Sign( x ) * far; v = rate; }
            w.lag[j] = x; w.lagVel[j] = v;
        }
    }

    // each point of the tail goes where the one before it was
    private static void Trail( Following w , Vector3 at , Vector3 tail , float half , float root , float still , BirdSpeciesSO.Follow set , float h )
    {
        Vector3 up = w.q * Vector3.up , right = w.q * Vector3.right , par = w.q * Vector3.back;
        float speed = w.vel.magnitude , link = set.tailLength * half / LINKS , loose = Mathf.Clamp01( set.loose );
        float keep = Mathf.Exp( -h * ( 5 + 3 * speed / Mathf.Max( .2f , half * 8 ) ) ) , ease = 1 - Mathf.Exp( -h * ( 1 - loose ) * 55 );
        float fall = ( .35f + 3.15f * still ) * loose , bend = .03f + loose * loose * .73f;
        w.node[0] = at + w.q * tail * half;
        for ( int i = 1; i <= LINKS; i++ ) {
            Vector3 old = w.node[i] , x = old + w.nodeVel[i] * ( h * keep );
            float   f = (float)i / LINKS;
            x.y -= fall * h * Mathf.Min( 1 , .4f + half ) * ( f * .6f + .4f );
            // air that has been stirred: a slow wave going down it while it moves
            float wave = loose * Mathf.Min( 1 , speed / 3 ) * half * .10f * Mathf.Cos( w.clock * ( 3.2f + 1.4f / root ) - i * 1.15f ) * h * ( 1.5f + i * .6f );
            x += right * wave + up * ( wave * .6f * Mathf.Sin( w.clock * .7f + i ) );

            Vector3 d = ( x - w.node[i - 1] ).normalized;
            d = Vector3.LerpUnclamped( d , par , ease * ( 1 - .55f * ( i - 1f ) / LINKS ) ).normalized;
            float c = Vector3.Dot( d , par ) , lim = bend * ( i == 1 ? .7f : 1 );
            if ( c < Mathf.Cos( lim ) ) {
                Vector3 side = d - par * c;
                side = side.sqrMagnitude < 1e-10f ? up : side.normalized;
                d = par * Mathf.Cos( lim ) + side * Mathf.Sin( lim );
            }
            x = w.node[i - 1] + d * link;
            w.nodeVel[i] = Vector3.ClampMagnitude( ( x - old ) / h , 30 ) * keep;
            w.node[i] = x;
            par = d;
        }
    }
}
