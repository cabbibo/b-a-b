// What both of the waterfall's mist shaders share : where each puff comes from , its own random numbers , and how hard it goes
#ifndef WATERFALL_MIST_INCLUDED
#define WATERFALL_MIST_INCLUDED

StructuredBuffer<float3> _Across; // side to side of the strand there
StructuredBuffer<float4> _Splash; // xyz : the way it's thrown ( meters a second ) , w : how much of it , 0 - 1 ( -1 : not known , from before there was any of this )
float _SplashAmount;              // 0 : none of the physics , every point the same and as big as it says
float _ThrowAmount;

// 3 random numbers , nothing to do with the ones for the puff or the point next to it
float3 MistRandom( uint puff , uint time , uint which )
{
    uint3 v = uint3( puff , time , which ) * 1664525u + 1013904223u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    v ^= v >> 16u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    return float3( v >> 8u ) / 16777216.0;
}

struct MistPuff
{
    float  t;      // 0 - 1 through its life
    float3 from;   // offset from its point
    float3 aside;  // a random direction , -1 to 1
    float3 random; // 0 - 1 , different every time around
    float  much;   // how much mist its point makes right now
    float  force;  // how hard this one goes
    float3 thrown;
};

// _Size , but never wider than the water it comes off of , so a thin strand only makes tiny ones
float MistSize( float size , uint at )
{
    float thin = _Splash[at].w < 0 ? size : min( size , max( length( _Across[at] ) * .6 , .15 ) );
    return lerp( size , thin , _SplashAmount );
}

MistPuff GetMistPuff( uint puff , uint at , float shortest , float longer )
{
    MistPuff m;

    float3 always = MistRandom( puff , 0 , 7 );
    float  lives  = _Time.y / max( shortest + always.x * longer , .1 ) + always.y;
    uint   around = ( uint )floor( lives );
    m.t = frac( lives );

    m.random = MistRandom( puff , around , 1 );
    m.aside  = MistRandom( puff , around , 2 ) * 2 - 1;
    float3 more = MistRandom( puff , around , 3 );

    m.from = _Across[at] * ( more.x - .5 );

    // it comes in surges , every point at its own pace
    float3 pace  = MistRandom( at , 0 , 9 );
    float  surge = .75 + .25 * sin( _Time.y * ( .5 + pace.x ) + pace.y * 6.28 ) * sin( _Time.y * ( .2 + pace.z * .4 ) + pace.x * 6.28 );

    m.much   = _Splash[at].w < 0 ? 1 : lerp( 1 , _Splash[at].w * surge , _SplashAmount );
    // most go about as hard as the water landed , a few a lot further
    m.force  = lerp( .35 , 1 , m.much ) * lerp( 1 , lerp( .6 , 1.5 , more.y * more.y ) , _SplashAmount );
    m.thrown = _Splash[at].xyz * _ThrowAmount * lerp( .4 , 1.5 , more.z );
    return m;
}

#endif
