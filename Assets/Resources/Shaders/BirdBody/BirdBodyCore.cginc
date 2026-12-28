#ifndef BIRD_BODY_CORE
#define BIRD_BODY_CORE

// How every flock bird bends. There are no bones: each corner of the mesh knows what it is
// ( a feather, a piece of wing , a piece of body , a tail feather , a leg ) and where it belongs,
// and this file works out where that is for one moment of one bird's wingbeat.
//
// Lengths are in half wingspans, so every bird is about 1 wide on each side whatever its real size.
// A wing is a flat drawing ( x = out along the span , y = back along the chord ) that gets bent.
// This file uses nothing from Unity, so it can be read and tested on its own.

// ─── one species ( set on the material by BirdSpeciesSO.Apply ) ───
float4 _WingL;      // upper arm , forearm , hand , how far the shoulder sits from the spine
float4 _WingOpen;   // angles of those three when spread , shoulder height
float4 _WingShut;   // ... when folded , shoulder forward
float4 _Beat0;      // top angle , bottom angle , share of the beat spent going down , tip lag
float4 _Beat1;      // chord lag , hand droop on the way up , tip flex on the way down , tuck on the way up
float4 _Beat2;      // twist down , twist up , sweep , resting twist
float4 _Beat3;      // glide angle , glide tip angle , stroke plane tilt , flutter
float4 _TailA;      // z , y , pitch , spread
float4 _SitWing;    // angle at the shoulder , how much further it wraps by the tip , how the tips close , camber
float4 _Neck;       // height , where the neck starts , where the head starts , how high the neck lifts when standing
float4 _Leg;        // where the leg comes out of the feathers: x , y , z. How it is carried in flight: 0 = back under the tail , 1 = trailing out behind , 2 = folded up against the belly
float4 _Leg2;       // from there to the ground when it stands , the upper bone , the lower bone. Bones never get longer or shorter: a leg gets longer by unfolding
float4 _Flying;     // how far the neck is drawn in while flying ( herons ) , unused
float4 _Flow;       // on for shapes whose wings and tail follow ( BirdFlow.cs ) , length of the tail
float4 _MatA[8];    // shimmer , shimmer hue , gloss , light through
float4 _MatB[8];    // how lit , underside tint , rim , glow
float4 _Under;      // underside colour , amount

struct BirdCorner
{
    float4 a;       // kind , side , v ( along ) , u ( across )
    float4 b;       // depends on kind
    float4 c;       // depends on kind
    float4 d;       // uv , material , random
    float4 tint;
};

struct BirdMoment
{
    float phase , amp , fold , turn;        // wingbeat , how hard , wings shut , turning
    float spread , seed , sit , heave;      // tail , random , perched , the body's rise on the stroke
    float look , pitch;
    float open , level , time;              // butterflies opening their wings while perched , head held level
    float ahead , tail;                     // landing: wings reaching forward , tail swung down
    float raise;                            // the whole stroke turned towards the head , so a reared-up bird can hold its wings high
    float reach , upright;                  // neck stretched out ( 1 ) and raised ( 2 ) , head turned back upright while the body rolls over
    float4 odd;                             // right wing against left ( + = right , - = left ): drawn in , beating harder , held higher
    float4 legR , legL;                     // each leg: which way the foot is from the hip ( 0 = straight down , + = behind ) , how far the ankle is bent ( 0 = straight ) , how the foot is turned , out to the side
    float2 toes;                            // toes closed like an umbrella: right , left. 0 = flat and open
    float3 lag;                             // the wings behind the body: roll , yaw , up and down. only when _Flow is on , as is the trail
    float2 trail[6];                        // the tail from root to end: which way each piece points , sideways and up
    float lift;                             // small feathers on top of the wing lifting , and the thumb with them
};

static const float BIRD_PI = 3.14159265;

// The wingbeat. x: where the shoulder is, 1 at the top and -1 at the bottom.
// y: how hard the downstroke is pushing. z: how far into the upstroke's tuck.
// Down and up take different times and have different shapes. That is most of what makes it a bird.
float3 BirdStroke( float ph )
{
    ph = frac( ph );
    float df = _Beat0.z;
    if ( ph < df ) {
        float k = ph / df;
        float l = sin( BIRD_PI * pow( k , .85 ) );
        return float3( cos( BIRD_PI * k ) , l * l , 0 );
    }
    float k2 = ( ph - df ) / ( 1 - df );
    float w  = sin( BIRD_PI * pow( k2 , .72 ) );
    return float3( -cos( BIRD_PI * k2 ) , 0 , w * w );
}

// Legs for birds nobody is posing one by one: carried away in flight , standing with the feet flat. nose: how far the body is tipped up
void BirdLegsAtRest( inout BirdMoment m , float sit , float nose )
{
    float A = _Leg2.y , B = _Leg2.z;
    float4 fly = _Leg.w > 1.5 ? float4( -.2 , 2.85 , -1.6 , 0 ) : _Leg.w > .5 ? float4( 1.33 , .12 , 1.33 , 0 ) : float4( 1.48 , .45 , 1.4 , 0 );
    float4 on  = float4( nose , acos( clamp( ( _Leg2.x * _Leg2.x - A * A - B * B ) / ( 2 * A * B ) , -1. , 1. ) ) , nose , 0 );
    m.legR = m.legL = lerp( fly , on , sit );
    m.toes = float2( 1.35 , 1.35 ) * ( 1 - sit );
}

// How much of the lag has got to q: none at the shoulder , most at the tip. And where a wing starts to be a wing and not the back.
float BirdLate( float q ) { q = max( q , 0. ); return q * q * ( 1.5 - .5 * min( q , 1. ) ); }
float BirdRoot( float q ) { return smoothstep( -.12 , .05 , q ); }

// how far above flat the wing points at q, 0 at the shoulder and 1 at the tip
float BirdBend( float q , float lag , float side , BirdMoment m )
{
    float3 s    = BirdStroke( m.phase - _Beat0.w * max( q , 0 ) - lag );
    float glide = _Beat3.x + _Beat3.y * q * abs( q );
    float beat  = lerp( _Beat0.y , _Beat0.x , .5 + .5 * s.x );
    float fly   = lerp( glide , beat , m.amp )
                + m.amp * ( _Beat1.z * s.y * q * q - _Beat1.y * s.z * smoothstep( .25 , 1. , q ) )
                + m.odd.z * side;
    float sit   = -( _SitWing.x + _SitWing.y * smoothstep( -.02 , .24 , q ) );
    sit         = lerp( sit , glide , m.open );
    if ( _Flow.x > 0 ) fly += ( m.lag.x * side + m.lag.z ) * BirdLate( q );
    float b = lerp( fly , sit , m.sit );
    return _Flow.x > 0 ? b * BirdRoot( q ) : b;
}

// both wings alike
float BirdBend( float q , float lag , BirdMoment m ) { return BirdBend( q , lag , 0. , m ); }

float2 BirdTurn2( float2 p , float a ) { float c = cos( a ) , s = sin( a ); return float2( p.x * c - p.y * s , p.x * s + p.y * c ); }
float3 BirdRotX( float3 p , float a )  { p.yz = BirdTurn2( p.yz , a ); return p; }

void BirdWing( float2 ab , float h , BirdMoment m , float side , out float3 P , out float3 N , out float3 T , out float3 C )
{
    float  lag = _Beat1.x * ab.y , q = ab.x;
    float3 s   = BirdStroke( m.phase - _Beat0.w * max( q , 0 ) - lag );
    ab.y += _Beat2.z * s.x * max( q , 0 ) * m.amp;
    bool  flow = _Flow.x > 0;
    float root = flow ? BirdRoot( q ) : 1.;
    if ( flow ) ab.y += m.lag.y * side * BirdLate( q ) * ( 1 - m.sit );

    float2 p = 0;
    float dq = ab.x / 5.;
    for ( int i = 0; i < 5; i++ ) {
        float an = BirdBend( ( i + .5 ) * dq , lag , side , m );
        p += dq * float2( cos( an ) , sin( an ) );
    }
    float an = BirdBend( q , lag , side , m );
    T = float3( cos( an ) , sin( an ) , 0 );
    float3 up = float3( -sin( an ) , cos( an ) , 0 );

    float tq = clamp( q , 0. , 1.3 );
    float tw = ( _Beat2.w + m.amp * ( -_Beat2.x * s.y + _Beat2.y * s.z ) * ( .25 + .75 * tq ) - m.turn * side * .22 * tq ) * ( 1 - m.sit ) * root;
    // folded wings follow the body as it narrows, and the tips meet over the rump
    float shut = m.sit * ( 1 - m.open ) * saturate( m.fold ) * root;
    float3 back = normalize( float3( -.20 * shut , 0 , -1 ) - T * _SitWing.z * shut );
    C = back * cos( tw ) - up * sin( tw );
    N = up * cos( tw ) + back * sin( tw );

    h -= _SitWing.w * ab.y * ab.y * ( 1 - m.sit );
    N  = normalize( N + C * 2. * _SitWing.w * ab.y * ( 1 - m.sit ) );
    P  = float3( p , 0 ) + C * ab.y + N * h;

    float tilt = ( _Beat3.z + m.raise ) * ( 1 - m.sit );
    P = BirdRotX( P , tilt ); N = BirdRotX( N , tilt ); T = BirdRotX( T , tilt ); C = BirdRotX( C , tilt );
    P += float3( _WingL.w * ( 1 - .45 * shut ) , _WingOpen.w + .02 * shut , _WingShut.w );
    // feathers that reach the spine lie along it instead of crossing over , left just above right
    if ( P.x < .012 && !flow ) P = lerp( P , float3( .012 + ( P.x - .012 ) * .10 , P.y + .004 * side , P.z ) , shut );
}

// However the body tips , standing , landing or hovering , the head stays level and looks about ,
// so the neck bends in front of the shoulders.
void BirdNeck( inout float3 P , inout float3 N , BirdMoment m )
{
    float z0 = _Neck.y , z1 = _Neck.z;
    if ( P.z <= z0 || max( m.sit , m.level ) <= 0 ) return;
    float len = z1 - z0 , k = saturate( ( P.z - z0 ) / len );

    float  rise = max( m.sit , saturate( m.reach - 1 ) ) * _Neck.w;
    float2 c = float2( z0 , _Neck.x );
    float  a = 0 , yaw = 0;
    for ( int i = 0; i < 6; i++ ) {
        float x = k * ( i + .5 ) / 6.;
        a = -m.level * m.pitch * smoothstep( 0. , 1. , x ) + rise * smoothstep( 0. , .3 , x ) * ( 1 - smoothstep( .66 , 1. , x ) );
        c += k * len / 6. * float2( cos( a ) , sin( a ) );
    }
    a   = -m.level * m.pitch * smoothstep( 0. , 1. , k ) + rise * smoothstep( 0. , .3 , k ) * ( 1 - smoothstep( .66 , 1. , k ) );
    yaw = m.look * m.sit * smoothstep( .45 , 1. , k );

    float3 o = float3( P.x , P.y - _Neck.x , max( 0. , P.z - z1 ) );
    float roll = m.upright * smoothstep( 0. , .8 , k );
    o.xy = BirdTurn2( o.xy , roll ); N.xy = BirdTurn2( N.xy , roll );
    o.xz = BirdTurn2( o.xz , -yaw ); N.xz = BirdTurn2( N.xz , -yaw );
    o    = BirdRotX( o , -a );       N    = BirdRotX( N , -a );
    P    = o + float3( 0 , c.y , c.x );
}

float2 BirdTrailTurn( float u , BirdMoment m )
{
    float x = clamp( u * 6. - .5 , -.5 , 5. );      // each piece points its own way in its middle
    if ( x < 0 ) return m.trail[0] * ( x + .5 ) * 2.;
    int k = (int)min( floor( x ) , 4. );
    return lerp( m.trail[k] , m.trail[k + 1] , x - k );
}

// Everything behind the root of the tail follows one line , so nothing in it can part.
// close: how far this corner turns in when the tail is shut.
void BirdTrail( inout float3 P , inout float3 N , inout float3 T , float close , float3 st , BirdMoment m )
{
    if ( P.z >= _TailA.x ) return;
    float  r = close * ( 1 - m.spread * _TailA.w );
    float3 o = float3( P.x , P.y - _TailA.y , P.z - _TailA.x );
    o.xz = BirdTurn2( o.xz , r );
    float  len = _Flow.y , s = max( 0. , -o.z ) , u = s / len , base = min( len , .5 );
    float  up  = _TailA.z + m.amp * ( st.z - st.y ) * .10 - m.heave * .3 + m.tail;
    float3 at = 0 , d = float3( 0 , 0 , -1 );
    float2 a = 0;
    for ( int i = 0; i < 9; i++ ) {
        float w = i < 8 ? ( i + .5 ) / 8. : 1.;
        a = BirdTrailTurn( u * w , m );
        float ds = s * w;
        a.y += up * smoothstep( 0. , base * .35 , ds ) * ( 1 - .75 * smoothstep( base , base * 3. , ds ) );
        float c = cos( a.y );
        d = float3( sin( a.x ) * c , sin( a.y ) , -cos( a.x ) * c );
        if ( i < 8 ) at += d * s / 8.;
    }
    float3 right = float3( cos( a.x ) , 0 , sin( a.x ) ) , top = float3( -sin( a.x ) * sin( a.y ) , cos( a.y ) , cos( a.x ) * sin( a.y ) );
    P = float3( 0 , _TailA.y , _TailA.x + max( 0. , o.z ) ) + at + right * o.x + top * o.y;
    N = right * N.x + top * N.y - d * N.z;
    T = d;
}

void BirdVertex( BirdCorner i , BirdMoment m , out float3 P , out float3 N , out float3 T )
{
    int    kind = (int)( i.a.x + .5 );
    float  side = i.a.y , v = i.a.z , u = i.a.w;
    float3 st   = BirdStroke( m.phase );
    float3 C;
    P = 0; N = float3( 0 , 1 , 0 ); T = float3( 0 , 0 , -1 );

    if ( kind <= 1 || kind == 5 ) {
        // the two wings need not do the same
        m.fold = saturate( m.fold + m.odd.x * side );
        m.amp *= 1 + m.odd.y * side;
        // the upstroke tucks the wing in, and the inside wing tucks a little in a turn
        float  fold = saturate( m.fold + _Beat1.w * m.amp * st.z + max( 0. , m.turn * side ) * .16 );
        float  push = lerp( 1. , .35 + 1.1 * st.y - .7 * st.z , m.amp );
        float2 ab;
        float  h;
        BirdMoment w = m;

        if ( kind == 1 ) {                  // a drawing on the wing: out , back , height , which pair of wings
            ab = i.b.xy; h = i.b.z; w.phase -= i.b.w;
            float f = fold * _WingShut.x , c = cos( f ) , s = sin( f );
            ab  = float2( ab.x * c - ab.y * s * .35 , ab.y * lerp( 1. , .7 , fold ) + ab.x * s );
            h  += i.c.z * push + i.c.w * sin( m.time * 2.3 + i.d.w * 40. + m.seed * 9. ) * ( .6 + .8 * m.amp );
            ab += i.c.w * .5 * float2( sin( m.time * 1.7 + i.d.w * 77. ) , cos( m.time * 1.3 + i.d.w * 51. ) );
        } else {
            float3 th = lerp( _WingOpen.xyz , _WingShut.xyz , fold );
            float  s  = i.b.x;
            float2 r  = _WingL.x * float2( cos( th.x ) , sin( th.x ) ) * clamp( s , -1. , 1. )
                      + _WingL.y * float2( cos( th.y ) , sin( th.y ) ) * clamp( s - 1. , 0. , 1. )
                      + _WingL.z * float2( cos( th.z ) , sin( th.z ) ) * clamp( s - 2. , 0. , 1.2 );
            if ( kind == 5 ) {              // the arm itself
                float thick = 1 + 2.6 * m.ahead * ( 1 - smoothstep( -.1 , 1. , s ) );       // the shoulder bunches up as the wing reaches forward
                ab = r + float2( 0 , i.b.z * thick * cos( i.b.y ) );
                h  = i.b.w * thick * sin( i.b.y );
            } else {                        // a feather: where it is rooted , angle open , angle shut , length
                float  an = lerp( i.b.y , i.b.z , fold ) , si = i.c.y , a2 = an + si * v;
                float2 c  = r + i.b.w * ( v * float2( cos( an ) , sin( an ) ) + .5 * si * v * v * float2( -sin( an ) , cos( an ) ) );
                ab = c + u * i.c.x * float2( -sin( a2 ) , cos( a2 ) );
                h  = i.c.w - u * i.c.x * .10 + i.c.z * v * v * i.b.w * push * ( 1 - m.sit );
                // in a stall the small feathers layered on top of the wing lift , and the thumb stands up
                h += m.lift * v * v * i.b.w * ( .45 * step( .016 , i.c.w ) + .35 * step( .043 , i.c.w ) );
                h += _Beat3.w * sin( m.time * 9. + i.d.w * 50. + v * 5. ) * v * v * i.b.w * ( 1 - m.sit );
            }
        }
        ab.y -= m.ahead * max( 0. , ab.x );
        BirdWing( ab , h , w , side , P , N , T , C );
        if ( kind == 5 ) N = normalize( N * sin( i.b.y ) + C * cos( i.b.y ) * 1.2 );
        if ( kind == 0 ) {
            float  an = lerp( i.b.y , i.b.z , fold ) + i.c.y * v;
            float3 al = T * cos( an ) + C * sin( an ) , ac = -T * sin( an ) + C * cos( an );
            N = normalize( N + ac * u * .38 - al * 2. * i.c.z * v * push * ( 1 - m.sit ) );
            T = al;
        }
        P.x *= side; N.x *= side; T.x *= side;
    }
    else if ( kind == 4 ) {                 // tail feather: angle , angle shut , length , sideways root
        float  sp = m.spread * _TailA.w , an = lerp( i.b.y , i.b.x , sp ) , si = i.c.y , a2 = an + si * v;
        float2 q  = float2( i.b.w , 0 ) + i.b.z * ( v * float2( sin( an ) , cos( an ) ) + .5 * si * v * v * float2( cos( an ) , -sin( an ) ) );
        q += u * i.c.x * float2( cos( a2 ) , -sin( a2 ) );
        float h  = i.c.w - u * i.c.x * .08 + i.c.z * v * v * i.b.z;
        float pt = _TailA.z + m.amp * ( st.z - st.y ) * .12 * v - m.heave * .3 + m.tail;
        P = BirdRotX( float3( q.x , h - q.x * q.x * .25 / max( i.b.z , .1 ) , -q.y ) , pt );
        N = BirdRotX( normalize( float3( q.x * .8 + u * .35 * cos( a2 ) , 1 , 0 ) ) , pt );
        T = BirdRotX( float3( sin( a2 ) , 0 , -cos( a2 ) ) , pt );
        float r = -m.turn * .45;            // the tail leans into the turn
        P.xy = BirdTurn2( P.xy , -r ); N.xy = BirdTurn2( N.xy , -r );
        P.x += m.turn * P.z * P.z * .10;
        P   += float3( 0 , _TailA.y , _TailA.x );
    }
    else if ( kind == 7 ) {                 // a leg, drawn standing: down and back to the ankle , down and forward to the foot
        float4 g = side > 0 ? m.legR : m.legL;
        float close = side > 0 ? m.toes.x : m.toes.y;
        float L = _Leg2.x , drawn = L * .53852 , lean = .38051;                                 // how long each half is in the drawing , and how far it leans
        float up = atan2( _Leg2.z * sin( g.y ) , _Leg2.y + _Leg2.z * cos( g.y ) ) , low = up - g.y;
        float3 p = i.b.xyz , n = i.c.xyz;
        // the upper bone turns about the hip , the lower about the ankle. The drawing is fitted to the bones once and for all
        float3 a = BirdRotX( p , -lean ) , b = BirdRotX( p + float3( 0 , .5 , .2 ) * L , lean );
        a.y *= _Leg2.y / drawn; b.y *= _Leg2.z / drawn;
        a = BirdRotX( a , up ); b = BirdRotX( b , low ) + BirdRotX( float3( 0 , -_Leg2.y , 0 ) , up );
        float w = smoothstep( .44 , .56 , -p.y / L );
        float3 q = lerp( a , b , w ) , nq = lerp( BirdRotX( n , up - lean ) , BirdRotX( n , low + lean ) , w );
        q.xy = BirdTurn2( q.xy , g.w ); nq.xy = BirdTurn2( nq.xy , g.w );
        q = BirdRotX( q , g.x ); nq = BirdRotX( nq , g.x );
        // the foot: flat on whatever it stands on , or hanging with the toes shut
        float3 end = float3( 0 , -length( float2( _Leg2.y + _Leg2.z * cos( g.y ) , _Leg2.z * sin( g.y ) ) ) , 0 );
        end.xy = BirdTurn2( end.xy , g.w ); end = BirdRotX( end , g.x );
        float3 t = p + float3( 0 , L , 0 );
        float r = length( t.xz ) , cl = cos( close ) , sl = sin( close );
        t = float3( t.x * cl , t.y * cl - r * sl , t.z * cl );
        float foot = smoothstep( .84 , .94 , -p.y / L );
        P = lerp( q , end + BirdRotX( t , g.z ) , foot ) + float3( _Leg.x * side , _Leg.y , _Leg.z );
        N = lerp( nq , BirdRotX( n , g.z ) , foot );
    }
    else {                                  // body
        P = i.b.xyz; N = i.c.xyz;
        float w = i.b.w * ( 1 - m.sit );
        P.y -= m.heave * w * .75;           // the head stays put while the body rides the stroke
        P.xy = BirdTurn2( P.xy , m.turn * .35 * w ); N.xy = BirdTurn2( N.xy , m.turn * .35 * w );
        P.x += m.turn * w * w * .10 * P.z;
        float bk = max( 0. , -P.z );
        if ( _Flow.x <= 0 ) { P.y += m.amp * ( st.y - st.z ) * .03 * bk; P.x += m.turn * bk * bk * .12; }
        // a heron flies with its neck pulled back between its shoulders
        float draw = _Flying.x * ( 1 - m.sit ) * ( 1 - saturate( m.reach ) ) , nl = max( .001 , _Neck.z - _Neck.y ) , nk = saturate( ( P.z - _Neck.y ) / nl );
        P.y += draw * nl * ( .10 * sin( nk * BIRD_PI ) - .16 * sin( nk * BIRD_PI * 2 ) ) + ( P.y - _Neck.x ) * draw * .9 * sin( nk * BIRD_PI );
        BirdNeck( P , N , m );
        if ( draw > 0 ) P.z -= draw * nl * smoothstep( 0. , 1. , nk ) * .62;
        if ( _Flow.x > 0 ) BirdTrail( P , N , T , i.c.w , st , m );
    }
}

// ─── colour ───

float3 BirdFilm( float x ) { return .5 + .5 * cos( 6.28318 * ( x + float3( 0. , .33 , .67 ) ) ); }

// paint: the feather colour, linear. sunCol already has shadow in it. sky: light from all round.
float3 BirdShade( float3 paint , float3 N , float3 T , float3 V , float v , int mat , float3 sunDir , float3 sunCol , float3 sky , out float3 shine )
{
    float4 a = _MatA[mat] , b = _MatB[mat];
    bool back = dot( N , V ) < 0;
    if ( back ) N = -N;
    float lm = dot( paint , float3( .3 , .6 , .1 ) );
    if ( back ) paint = lerp( paint , _Under.rgb * ( _Under.a > .95 ? 1. : .35 + 1.3 * sqrt( lm ) ) , _Under.a * b.y );

    float nl = dot( N , sunDir ) , nv = max( dot( N , V ) , 0. );
    float wrap = max( 0. , ( nl + .35 ) / 1.35 );
    float3 lit = paint * ( sky + sunCol * wrap );
    // sun coming through the feathers from behind
    float thru = pow( max( dot( -V , sunDir ) , 0. ) , 3. ) * .9 + max( -nl , 0. ) * .75;
    lit += a.w * thru * paint * ( paint * .9 + float3( .80 , .62 , .46 ) ) * 1.5 * sunCol;

    float3 H = normalize( sunDir + V );
    float nh = max( dot( N , H ) , 0. );
    shine = 0;
    if ( a.x > 0 ) {                        // starling and hummingbird colour: the hue slides with the angle
        float th = length( cross( normalize( T ) , H ) ) , lobe = .30 * nv + .95 * pow( nh , 5. ) + .35 * pow( th , 14. );
        float3 fc = BirdFilm( a.y - ( 1. - nv ) * .28 - v * .04 );
        shine += fc * fc * a.x * lobe * ( .015 + lm * 1.7 ) * ( .25 + .75 * sunCol );
    }
    shine += a.z * ( pow( nh , 46. ) * .9 + pow( nh , 8. ) * .10 ) * lerp( 1. , paint * 3. , .25 ) * sunCol;
    lit   += b.z * pow( 1. - nv , 3. ) * sky * .5;
    return lerp( paint , lit , b.x ) + paint * b.w;
}

#endif
