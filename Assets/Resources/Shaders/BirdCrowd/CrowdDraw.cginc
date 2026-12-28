#ifndef BIRD_CROWD_DRAW
#define BIRD_CROWD_DRAW

// One placed bird , on its way to the screen.
struct CrowdBird
{
    float3 pos;    float size;
    float3 facing; float phase;
    float  amp , sit , bank , seed;
};

StructuredBuffer<CrowdBird> _Placed;
int _First;

// The bird's own axes in the world. nose: how far it's tipped up , radians.
float3x3 CrowdTurn( CrowdBird b , float nose )
{
    float3 z = b.facing;
    float2 flat = length( z.xz ) > .001 ? z.xz : float2( 0 , 1 );
    // standing birds are held level , their pitch is their own
    z = normalize( lerp( z , float3( normalize( flat ).x , 0 , normalize( flat ).y ) , b.sit ) );
    float3 x = normalize( cross( float3( 0 , 1 , 0 ) , z ) );
    float3 y = cross( z , x );
    float  c = cos( nose ) , s = sin( nose );
    float3 z2 = z * c + y * s , y2 = y * c - z * s;
    float  r = -b.bank * 1.05;
    c = cos( r ); s = sin( r );
    float3 x3 = x * c + y2 * s , y3 = y2 * c - x * s;
    return transpose( float3x3( x3 , y3 , z2 ) );
}

#endif
