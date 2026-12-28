#ifndef BIRD_CROWD_MATH
#define BIRD_CROWD_MATH

// Where a bird in a far flock is , from the time alone. This is CrowdMath.cs again: change one , change the other.
// The comments are over there.

struct CrowdFrame
{
    float3 tail;   float seed;
    float3 tailGo; float len;
    float3 head;   float shape;
    float3 headGo; float time;
    float3 rest;   float restRadius;
    float  down , downGo , gap , speed;
    float  size , flaps , glide , clear;
    float  reach , cycle , turn , show;
};

struct CrowdBird
{
    float3 pos;    float size;
    float3 facing; float phase;
    float  amp , sit , bank , seed;
};

StructuredBuffer<float> _CrowdLand;     // world heights , sea included
float4 _CrowdLandAt;                    // origin x , origin z , cell x , cell z
int    _CrowdLandN;

float CrowdHeight( float2 p )
{
    float2 u = clamp( ( p - _CrowdLandAt.xy ) / _CrowdLandAt.zw , 0. , _CrowdLandN - 1.001 );
    int2   i = (int2)u;
    float2 a = u - i;
    int    k = i.y * _CrowdLandN + i.x;
    return ( _CrowdLand[k] * ( 1. - a.x ) + _CrowdLand[k + 1] * a.x ) * ( 1. - a.y ) + ( _CrowdLand[k + _CrowdLandN] * ( 1. - a.x ) + _CrowdLand[k + _CrowdLandN + 1] * a.x ) * a.y;
}

float CrowdLuck( uint n )
{
    uint s = n * 747796405u + 2891336453u;
    s = ( ( s >> ( ( s >> 28 ) + 4u ) ) ^ s ) * 277803737u;
    s = ( s >> 22 ) ^ s;
    return ( s >> 8 ) / 16777216.;
}

float CrowdSmooth( float x ) { x = saturate( x ); return x * x * ( 3. - 2. * x ); }

float CrowdAbove( float a , float b , float soft )
{
    float d = a - b;
    if ( d >= soft )  return a;
    if ( d <= -soft ) return b;
    return b + ( d + soft ) * ( d + soft ) / ( 4. * soft );
}

float3 CrowdBend( CrowdFrame f , float u )
{
    float u2 = u * u , u3 = u2 * u;
    return f.tail * ( 2. * u3 - 3. * u2 + 1. ) + f.tailGo * ( u3 - 2. * u2 + u ) + f.head * ( 3. * u2 - 2. * u3 ) + f.headGo * ( u3 - u2 );
}

float3 CrowdBendGo( CrowdFrame f , float u )
{
    float u2 = u * u;
    return f.tail * ( 6. * u2 - 6. * u ) + f.tailGo * ( 3. * u2 - 4. * u + 1. ) + f.head * ( 6. * u - 6. * u2 ) + f.headGo * ( 3. * u2 - 2. * u );
}

float3 CrowdSlot( CrowdFrame f , int i , float a , float b , float c , float t )
{
    if ( f.shape < .5 ) {
        float z = c * 2. - 1.;
        float r = sqrt( max( 0. , 1. - z * z ) ) * pow( a , .4 );
        float w = f.gap * ( .62 + .38 * sin( t * .61 + z * 2.6 + f.seed * 40. ) );
        float q = b * 6.2831853 + t * ( .16 + .22 * a ) + z * 1.7 * sin( t * .23 + f.seed * 9. );
        float x = cos( q ) * r * w;
        float y = sin( q ) * r * w * .55 + sin( t * .47 + z * 2.1 ) * f.gap * .28;
        return float3( x , y , ( 1. - c ) * f.len );
    }
    float row  = floor( ( i + 1. ) * .5 );
    float lr   = ( i & 1 ) == 0 ? 1. : -1.;
    float sway = sin( t * ( .5 + .3 * a ) + b * 6.28 );
    if ( f.shape < 1.5 )
        return float3( lr * row * f.gap + ( sway * .16 + ( a - .5 ) * .22 ) * f.gap , ( sin( t * .7 + b * 9. ) * .12 + row * .03 ) * f.gap ,
                       row * f.gap * .78 + ( c - .5 ) * .3 * f.gap );
    return float3( ( sway * .3 + sin( t * .4 - i * .35 ) * .5 ) * f.gap , sin( t * .6 - i * .3 ) * .25 * f.gap , i * f.gap );
}

float3 CrowdFlying( CrowdFrame f , int i , float a , float b , float c , float t )
{
    float3 s = CrowdSlot( f , i , a , b , c , t );
    float  u = 1. - s.z / max( .01 , f.len );
    float3 p = CrowdBend( f , u ) , g = CrowdBendGo( f , u );
    float  m = sqrt( g.x * g.x + g.z * g.z ) + 1e-5;
    p.x += g.z / m * s.x;
    p.z -= g.x / m * s.x;
    p.y  = CrowdAbove( p.y + s.y , CrowdHeight( p.xz ) + f.clear , f.clear );
    return p;
}

float3 CrowdRoaming( CrowdFrame f , float a , float b , float c , float3 spot , float t , out float down )
{
    float k = t / f.cycle + a * 7.;
    k -= floor( k );
    float on = f.down;
    float ease = min( .12 , 6. / f.cycle );
    down = on <= 0. ? 0. : CrowdSmooth( k / ease ) * ( 1. - CrowdSmooth( ( k - on ) / ease ) );
    if ( on >= 1. ) down = 1.;
    float w = f.speed / max( .5 , f.reach ) * ( .55 + .3 * b ) , q = c * 6.2831853;
    float r = f.reach * ( 1. - down );
    float3 p = spot;
    p.x += r * ( .62 * sin( w * t + q ) + .38 * sin( w * 1.73 * t + q * 2.3 ) );
    p.z += r * ( .62 * cos( w * .91 * t + q * 1.4 ) + .38 * sin( w * 1.57 * t + q * 3.1 ) );
    float up = f.clear * ( .5 + b + .35 * sin( w * 1.3 * t + q * 1.9 ) );
    p.y = CrowdHeight( p.xz ) + up * ( 1. - down );
    return p;
}

CrowdBird CrowdMember( CrowdFrame f , int i )
{
    uint  h = (uint)( f.seed * 16777216. ) * 7919u + (uint)i * 4u;
    float a = CrowdLuck( h ) , b = CrowdLuck( h + 1u ) , c = CrowdLuck( h + 2u ) , d = CrowdLuck( h + 3u );

    float  q = d * 6.2831853 , r = sqrt( b ) * f.restRadius;
    float3 spot = float3( f.rest.x + sin( q ) * r , 0 , f.rest.z + cos( q ) * r );
    spot.y = CrowdHeight( spot.xz );

    CrowdBird o;
    float3 pos , vel;
    float  down;
    const float D = .08;
    if ( f.shape > 2.5 ) {
        float  was;
        float3 old = CrowdRoaming( f , a , b , c , spot , f.time - D , was );
        pos = CrowdRoaming( f , a , b , c , spot , f.time , down );
        vel = ( pos - old ) / D;
    } else {
        float3 old = CrowdFlying( f , i , a , b , c , f.time - D );
        pos = CrowdFlying( f , i , a , b , c , f.time );
        float  u  = 1. - CrowdSlot( f , i , a , b , c , f.time ).z / max( .01 , f.len );
        float3 go = CrowdBendGo( f , u );
        vel = go * ( f.speed / max( .01 , length( go ) ) ) + ( pos - old ) / D;
        float x = f.down * 1.6 - .6 * a;
        down = CrowdSmooth( x );
        float go01 = x > 0. && x < 1. ? 6. * x * ( 1. - x ) * 1.6 * f.downGo : 0.;
        vel = vel * ( 1. - down ) + ( spot - pos ) * go01;
        pos = pos + ( spot - pos ) * down;
        pos.y = max( pos.y , CrowdHeight( pos.xz ) );
    }

    float  v = length( vel );
    float  fq = ( d + c ) * 6.2831853;
    float3 stand = float3( sin( fq ) , 0 , cos( fq ) );
    float  still = CrowdSmooth( ( down - .9 ) * 10. );
    o.facing = v > .01 ? vel / max( v , .0001 ) * ( 1. - still ) + stand * still : stand;
    float fm = length( o.facing );
    o.facing = fm > .01 ? o.facing / max( fm , .0001 ) : stand;

    o.pos  = pos;
    o.size = f.size * ( .92 + .16 * c ) * f.show;
    o.sit  = still;
    float beat = f.flaps * ( .9 + .2 * b );
    o.phase = f.time * beat + a;
    o.phase -= floor( o.phase );
    float gl = f.time * ( .16 + .08 * c ) + d;
    gl -= floor( gl );
    float gliding = f.glide <= 0. ? 0. : CrowdSmooth( ( gl - ( 1. - f.glide ) ) * 12. ) * ( 1. - CrowdSmooth( ( gl - .96 ) * 25. ) );
    o.amp  = ( 1. - gliding ) * ( 1. - still );
    o.bank = clamp( f.turn + ( f.shape < .5 ? sin( f.time * .9 + c * 3. ) * .35 : 0. ) , -1. , 1. ) * ( 1. - down );
    o.seed = a;
    return o;
}

#endif
