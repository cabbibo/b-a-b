// The drawing for targeting. p is always in screen heights , y up. Everything returns a premultiplied colour.
// Same family as the ability logos and ping's diamonds : leaves and diamonds , cut out hard , no glow.

#define TAU 6.28318531

// signed distance : under 0 is inside ------------------------------------------------

float sdDiamond( float2 p , float2 size )
{
    p = abs( p );
    return ( p.x / size.x + p.y / size.y - 1. ) * size.x * size.y / length( size );
}

// pointed at both ends , root at the origin , growing up y
float sdLeaf( float2 p , float l , float w )
{
    p.x = abs( p.x );
    p.y -= l * .5;
    // two circles overlapping
    float h = l * .5;
    float r = ( h * h + w * w ) / ( 2. * w );
    float d = r - w;
    float2 q = float2( p.x , abs( p.y ) );
    float2 tip = float2( 0. , h );
    return ( q.y * d > ( q.x + d ) * h ) ? length( q - tip ) : length( q + float2( d , 0. ) ) - r;
}

float sdStroke( float2 p , float2 a , float2 b , float ra , float rb )
{
    float2 d = b - a;
    float  h = saturate( dot( p - a , d ) / max( dot( d , d ) , .000001 ) );
    return length( p - a - d * h ) - lerp( ra , rb , h );
}

float2 turn( float2 p , float a )
{
    float s = sin( a );
    float c = cos( a );
    return float2( p.x * c - p.y * s , p.x * s + p.y * c );
}

// a flat cut out , with a thin dark rim so it reads on snow and bright sky too
float4 cutout( float d , float3 color , float alpha , float px )
{
    float inside = saturate( .5 - d / px );
    float rim    = saturate( 1. - max( d , 0. ) / .0045 );
    rim = rim * rim * .5 * ( 1. - inside );
    return float4( color * inside , inside + rim ) * alpha;
}

float4 over( float4 top , float4 under )
{
    return top + under * ( 1. - top.a );
}

float overshoot( float t )
{
    float u = saturate( t ) - 1.;
    return 1. + 2.7 * u * u * u + 1.7 * u * u;
}


// the circle , only what's in it can be picked : a ring of little leaves lying along it. They swell where the pointer leans ---

float4 aimCircle( float2 p , float2 pointer , float open , float radius , float clock , float px )
{
    float R = radius * overshoot( open );
    float n = floor( radius * 187. + .5 );                              // the same gap however big it is

    float2 q  = turn( p , -( 1. - open ) * 1.2 );
    float  a  = atan2( q.y , q.x );
    float  id = floor( a / TAU * n + .5 );
    float  at = id * TAU / n;

    float push = length( pointer );
    float2 to  = push > .0001 ? turn( pointer / push , -( 1. - open ) * 1.2 ) : float2( 1. , 0. );

    // how near this leaf is to where the pointer's heading
    float near = saturate( ( dot( float2( cos( at ) , sin( at ) ) , to ) - .72 ) / .28 );
    float lean = saturate( push / radius );

    float2 l = turn( q , -at ) - float2( R , 0. );                      // x out , y round
    float  len = .021 * ( 1. + .35 * near * lean );
    float  d = sdLeaf( float2( l.x , l.y + len * .5 ) , len , .0032 + .0022 * near * lean );

    return cutout( d , float3( 1. , 1. , 1. ) , saturate( open * 1.4 ) , px );
}


// from the middle out to the pointer , and the pointer : three leaves round a hole. When something's picked they close on
// it and take its colour. picked : xy where it is , w how much -----------------------------------------------------------

float4 aimPointer( float2 p , float2 pointer , float4 picked , float3 color , float open , float clock , float px )
{
    float  k    = picked.w;
    float3 tint = lerp( float3( 1. , 1. , 1. ) , color , k );
    float  push = length( pointer );
    float4 c    = float4( 0. , 0. , 0. , 0. );

    // the line : hair thin where it starts
    float hole = .026;
    float2 dir = push > .0001 ? pointer / push : float2( 0. , 1. );
    if ( push > hole ) {
        float d = sdStroke( p , dir * .012 , pointer - dir * hole , .0008 , .0026 );
        c = cutout( d , tint , open , px );
    }

    // a dotted thread on to the thing you'd get
    float2 to = picked.xy - pointer;
    float  far = length( to );
    if ( k > .01 && far > .06 ) {
        float2 td = to / far;
        float  s  = dot( p - pointer , td );
        float  o  = dot( p - pointer , float2( -td.y , td.x ) );
        float  cell = .016;
        float  m = s - clock * .05;
        float  f = ( m / cell - floor( m / cell ) - .5 ) * cell;
        float  d = length( float2( f , o ) ) - .0021 * k;
        if ( s > hole + .006 && s < ( far - .035 ) * k ) c = over( c , cutout( d , tint , open * k , px ) );
    }

    // the pointer
    float2 q = turn( p - pointer , clock * .7 + k * 1.5 );
    float  a = atan2( q.y , q.x );
    float  id = floor( a / TAU * 3. + .5 );
    q = turn( q , -id * TAU / 3. );
    float r = lerp( .019 , .0145 , k );
    float bend = q.x - r + q.y * q.y * 14.;                              // curl it round the hole
    float d = sdLeaf( float2( bend , q.y + .0135 ) , .027 , .0036 + .001 * k );
    c = over( cutout( d , tint , open , px ) , c );

    return c;
}


// something you could target : ping's diamond , hollow. Hold the pointer on it and it fills up from the bottom while four
// leaves come in. Full they shut round it and it jumps a size : let go now. fill : 0 to 1 filling , on to 2 as it's yours ---

float4 aimMark( float2 p , float3 color , float grown , float fill , float clock , float px )
{
    float held = saturate( fill );
    float mine = saturate( fill - 1. );
    float s = overshoot( grown ) * ( 1. + .2 * held + .3 * overshoot( mine ) * mine );
    if ( s < .02 ) return float4( 0. , 0. , 0. , 0. );

    float2 size = float2( .0135 , .0205 ) * s;
    float  d = sdDiamond( p , size );
    float  hollow = max( d , -( d + .0042 ) );
    float  level = p.y - lerp( -size.y , size.y , held );                // under this it's full
    float  shape = min( hollow , max( d , level ) );
    float4 c = cutout( lerp( shape , d , step( .999 , held ) ) , color , grown , px );

    if ( held > .01 ) {
        float2 q = abs( p );
        q = turn( q , -TAU / 8. );                                       // x straight out along the diagonal
        float out2 = lerp( lerp( .05 , .034 , held ) , .027 , mine );
        float e = sdLeaf( float2( q.y , q.x - out2 ) , .017 , .0022 + .0014 * mine );
        c = over( c , cutout( e , color , saturate( held * 4. ) * lerp( .75 , 1. , mine ) * grown , px ) );
    }

    return c;
}


// the one you've got : its diamond , with four leaves that come in from wide and then breathe. Off screen it's a dart on the
// edge pointing at it -------------------------------------------------------------------------------------------------------

float4 aimLock( float2 p , float2 at , float3 color , float offScreen , float age , float clock , float px )
{
    if ( offScreen > .5 ) {
        float2 dir = normalize( at + float2( 0. , .00001 ) );
        float2 q = float2( dot( p , float2( dir.y , -dir.x ) ) , dot( p , dir ) );
        q.y += .004 * sin( clock * 4. );
        float d = max( sdLeaf( q + float2( 0. , .022 ) , .044 , .013 ) , -sdLeaf( q + float2( 0. , .03 ) , .03 , .011 ) );
        return cutout( d , color , 1. , px );
    }

    float in2 = overshoot( age / .28 );
    float4 c = cutout( sdDiamond( p , float2( .006 , .009 ) ) , color , 1. , px );

    float2 q = turn( p , clock * .35 + ( 1. - in2 ) * 1.6 );
    float  a = atan2( q.y , q.x );
    float  id = floor( a / TAU * 4. + .5 );
    q = turn( q , -id * TAU / 4. );
    float r = lerp( .12 , .034 , in2 ) + .002 * sin( clock * 2.4 );
    float bend = q.x - r + q.y * q.y * 9.;
    float d = sdLeaf( float2( bend , q.y + .017 ) , .034 , .0042 );
    return over( c , cutout( d , color , saturate( age / .1 ) , px ) );
}
