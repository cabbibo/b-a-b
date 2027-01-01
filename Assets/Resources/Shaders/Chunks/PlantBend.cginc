// Plants lean away from a bird that flies by. The springs are worked out in plantPush.compute , PlantPush.cs runs it.
//
//   worldPos += PlantBend( worldPos , foot );       in the vertex shader , in every pass that draws the plant
//
// Nothing happens ( and nothing is read ) until PlantPush is there , or when _FieldBend is 0.

#ifndef PLANT_BEND
#define PLANT_BEND

sampler2D _PlantPush;       // xy : how far the spring here leans
sampler2D _PlantPushHigh;   // how high over the ground the bird was
float4    _PlantPushAt;     // xy : corner , z : 1 / size , w : is there one at all
float     _FieldBend;       // how easily this plant bends , 0 : not

float3 PlantBend( float3 world , float3 foot )
{
    [branch]
    if ( _PlantPushAt.w * _FieldBend <= 0 ) return 0;

    float2 uv   = ( foot.xz - _PlantPushAt.xy ) * _PlantPushAt.z;
    float2 edge = saturate( ( .5 - abs( uv - .5 ) ) * 10 );
    float2 lean = tex2Dlod( _PlantPush , float4( uv , 0 , 0 ) ).xy * edge.x * edge.y;
    float  l    = length( lean );
    float  h    = world.y - foot.y;
    if ( l < 1e-3 || h <= 0 ) return 0;

    // only what's about as high as the bird was : a pass through the crown leaves the trunk alone
    float  away = ( tex2Dlod( _PlantPushHigh , float4( uv , 0 , 0 ) ).x - h ) / 5;
    // the foot stays where it is , the tip goes furthest , and it goes round , so nothing gets longer
    float  turn = min( l * exp( -away * away ) * _FieldBend , 1.3 ) * h / ( h + .6 );
    float  arm  = h * 6 / ( 6 + h );        // tall things are stiffer
    float2 side = lean / l * sin( turn ) * arm;
    return float3( side.x , ( cos( turn ) - 1 ) * arm , side.y );
}

#endif
