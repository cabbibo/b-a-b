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
float4 _WindLayersGround; // x : how high the ground wind goes , y : how far over the highest layer , z : the sea

static const float windLayersMelt    = 25;
static const float windLayersMapEdge = 60;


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

float3 mixWindLayers( float3 pos , float3 groundWind , float groundHeight )
{
    if ( _WindLayerCount <= 0 ) { return groundWind; }

    groundHeight = max( groundHeight , _WindLayersGround.z );

    float2 uv = ( pos.xz - _WindLayersMap.xy ) / _WindLayersMap.zw;
    float  up = max( pos.y - groundHeight , 0 );
    float  y  = groundHeight + up;

    float3 wind    = 0;
    float  all_    = 0; // how much of each layer there'd be
    float  some    = 0; // and how much there is , without the ones inside the ground
    float  closest = 0; // 0 on the ground , 1 at the next layer up
    float  top     = 0;

    for ( int i = 0; i < _WindLayerCount; i++ )
    {
        WindLayerData l = _WindLayers[ i ];

        float inAir = windEase( ( l.height - groundHeight ) / windLayersMelt );
        float over  = y - l.height;
        float next  = over > 0 ? l.up : l.down;
        float w     = next > 0 ? 1 - windEase( abs( over ) / next ) : 1;

        all_ += w;
        top   = l.height;

        if ( inAir > 0 )
        {
            closest = max( closest , inAir * saturate( up / ( l.height - groundHeight ) ) );
            w      *= inAir;
            some   += w;
            if ( w > 0 ) { wind += sampleWindLayer( l , uv ) * w * l.strength; }
        }
    }

    float ground = 1 - windEase( max( closest , up / max( _WindLayersGround.x , .001 ) ) );

    if ( some > 0 )
    {
        wind *= windEase( 4 * some / all_ ) / some;
        wind *= 1 - windEase( ( y - top ) / max( _WindLayersGround.y , .001 ) );
        wind *= ( 1 - ground ) * windMapEdge( uv , _WindLayersMap.zzw );
    }

    return groundWind * ground + wind;
}
