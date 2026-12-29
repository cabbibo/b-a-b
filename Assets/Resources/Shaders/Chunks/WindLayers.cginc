/*

    Wind up in the air , mixed with the ground wind. WindLayers.cs says how , and does the same on the CPU :
    change one , change the other

        float3 ground = ( the ground wind there ) * windMapEdge( uv , _MapSize );
        float3 wind   = mixWindLayers( pos , ground , how high the ground is there );

    Bind it with WindLayers.Bind

*/

struct WindLayerData
{
    float  height;
    float  strength;
    float  up;    // how far til the next one up , 0 : it's the highest
    float  down;  // and down , 0 : it's the lowest
    int    start; // where its arrows are in _WindLayerCells
    int    width;
    float2 nothing;
};

StructuredBuffer<WindLayerData> _WindLayers;
StructuredBuffer<float3>        _WindLayerCells;

int    _WindLayerCount;
float4 _WindLayersMap;    // xy : the island's corner , zw : its size
float4 _WindLayersGround; // x : how high the ground wind goes , y : how far over the highest layer , z : the sea , w : 1 lerps instead of slerping

static const float windLayersMelt    = 60;
static const float windLayersMapEdge = 60;
static const float windLayersTiny    = .00001;
static const float windLayersSwapFrom = 2.0071286; // 115 degrees
static const float windLayersSwapTo   = 2.8797933; // 165


float windEase( float t )
{
    t = saturate( t );
    return t * t * ( 3 - 2 * t );
}

// 1 on the island , down to 0 at the edge of its map
float windMapEdge( float2 uv , float3 mapSize )
{
    return windEase( min( uv.x , 1 - uv.x ) * mapSize.x / windLayersMapEdge ) * windEase( min( uv.y , 1 - uv.y ) * mapSize.z / windLayersMapEdge );
}

float3 windLayerCell( WindLayerData l , int x , int z )
{
    return _WindLayerCells[ l.start + clamp( z , 0 , l.width - 1 ) * l.width + clamp( x , 0 , l.width - 1 ) ];
}

float3 sampleWindLayer( WindLayerData l , float2 uv )
{
    float2 p = clamp( uv * l.width - .5 , 0 , l.width - 1 );
    int2   c = int2( p );
    float2 f = p - float2( c );

    float3 a = lerp( windLayerCell( l , c.x , c.y ) , windLayerCell( l , c.x + 1 , c.y ) , f.x );
    float3 b = lerp( windLayerCell( l , c.x , c.y + 1 ) , windLayerCell( l , c.x + 1 , c.y + 1 ) , f.x );
    return lerp( a , b , f.y );
}

// WindLayers.Between : slerps from one wind to the other , so it keeps its strength
float3 windBetween( float3 a , float3 b , float t )
{
    if ( t <= 0 ) { return a; }
    if ( t >= 1 ) { return b; }

    float3 wind = a + ( b - a ) * t;
    if ( _WindLayersGround.w > .5 ) { return wind; }

    float la = sqrt( a.x * a.x + a.z * a.z );
    float lb = sqrt( b.x * b.x + b.z * b.z );
    float l  = la + ( lb - la ) * t;

    if ( la > windLayersTiny && lb > windLayersTiny )
    {
        float turn  = atan2( a.x * b.z - a.z * b.x , a.x * b.x + a.z * b.z );
        float part  = t * lb / l;
        float long_ = windEase( ( -turn - windLayersSwapFrom ) / ( windLayersSwapTo - windLayersSwapFrom ) );

        float c = lerp( cos( turn * part ) , cos( ( turn + 6.2831853 ) * part ) , long_ );
        float s = lerp( sin( turn * part ) , sin( ( turn + 6.2831853 ) * part ) , long_ );

        wind.x = ( a.x * c - a.z * s ) / la * l;
        wind.z = ( a.x * s + a.z * c ) / la * l;
    }

    float strong = lerp( length( a ) , length( b ) , t );
    return wind * min( strong / max( length( wind ) , windLayersTiny ) , 1.5 );
}

float3 mixWindLayers( float3 pos , float3 groundWind , float groundHeight )
{
    if ( _WindLayerCount <= 0 ) { return groundWind; }

    groundHeight = max( groundHeight , _WindLayersGround.z );

    float2 uv = ( pos.xz - _WindLayersMap.xy ) / _WindLayersMap.zw;
    float  up = max( pos.y - groundHeight , 0 );
    float  y  = groundHeight + up;

    float3 wind    = 0;
    float  total   = 0;
    float  closest = 0; // 0 on the ground , 1 at the next layer up
    float  top     = 0;

    for ( int i = 0; i < _WindLayerCount; i++ )
    {
        WindLayerData l = _WindLayers[ i ];

        float over = y - l.height;
        float next = over > 0 ? l.up : l.down;
        float w    = next > 0 ? 1 - windEase( abs( over ) / next ) : 1;

        float off = l.height - groundHeight;
        if ( off > 0 ) { closest = max( closest , windEase( off / windLayersMelt ) * saturate( up / off ) ); }

        top = l.height;

        if ( w > 0 )
        {
            total += w;
            wind   = windBetween( wind , sampleWindLayer( l , uv ) * l.strength , w / total );
        }
    }

    float ground = 1 - windEase( max( closest , up / max( _WindLayersGround.x , .001 ) ) );

    wind *= ( 1 - windEase( ( y - top ) / max( _WindLayersGround.y , .001 ) ) ) * windMapEdge( uv , _WindLayersMap.zzw );
    return windBetween( groundWind , wind , 1 - ground );
}
