// Where rain lands : rings on the sea , flicks off everything else . Part of WeatherFalling.shader , in here so one of its passes
// can have Crest's waves ( WEATHER_WAVES ) and the other not need them
#ifndef WEATHER_LANDING_INCLUDED
#define WEATHER_LANDING_INCLUDED

struct Splash
{
    float4 vertex : SV_POSITION;
    float2 uv     : TEXCOORD0;
    nointerpolation float4 what : TEXCOORD1; // how old , its number , on the sea , alpha
    float4 screen : TEXCOORD2;
};

// Crest's waves , the way BirdCrowdSea.compute reads them
#if defined( WEATHER_WAVES )
struct CascadeParams
{
    float2 _posSnapped;
    float  _scale , _textureRes , _oneOverTextureRes , _texelWidth , _weight , _maxWavelength;
};
StructuredBuffer<CascadeParams> _CrestCascadeData;
Texture2DArray<float4> _LD_TexArray_AnimatedWaves;
SamplerState LODData_linear_clamp_sampler;
float4 _WeatherSeaMiddle; // the middle of Crest's sea , w how many slices

float3 WaveSlice( float2 p , uint s )
{
    CascadeParams c = _CrestCascadeData[ s ];
    float2 uv = ( p - c._posSnapped ) / ( c._texelWidth * c._textureRes ) + .5;
    return _LD_TexArray_AnimatedWaves.SampleLevel( LODData_linear_clamp_sampler , float3( uv , s ) , 0 ).xyz * c._weight;
}

float3 Waves( float2 p )
{
    float2 off = abs( p - _WeatherSeaMiddle.xz );
    float  s   = clamp( log2( max( max( off.x , off.y ) / _CrestCascadeData[ 0 ]._scale , 1. ) ) , 0. , max( 0. , _WeatherSeaMiddle.w - 2. ) );
    uint   a   = (uint)s;
    return lerp( WaveSlice( p , a ) , WaveSlice( p , a + 1u ) , saturate( ( s - a - .15 ) / .7 ) );
}
#endif

Splash SplashVert( uint id : SV_VertexID )
{
    uint   c = id % 6;
    float2 k = float2( c == 1 || c == 2 || c == 4 ? 1 : -1 , c == 2 || c == 4 || c == 5 ? 1 : -1 );

    Splash o = (Splash)0;
    o.vertex = Nowhere;

    float4 l    = WeatherLanding( id / 6 , 70 );
    float3 p    = float3( _WeatherCam.x + l.x , 0 , _WeatherCam.z + l.z );
    if ( WeatherFallAt( float3( p.x , _WeatherCam.y , p.z ) ).x < l.w ) return o;

    float  land = WeatherRoofOver( p.xz );
    float  sea  = _WeatherSea;
    float3 n    = float3( 0 , 1 , 0 );

    #if defined( WEATHER_WAVES )
    // the bit of water that's here now started off somewhere else , so the ring goes along with it
    float3 w = Waves( p.xz );
    float3 e = Waves( p.xz + float2( .8 , 0 ) );
    float3 f = Waves( p.xz + float2( 0 , .8 ) );
    if ( land < sea + w.y ) {
        p.xz += w.xz;
        n = normalize( cross( float3( 0 , 0 , .8 ) + f - w , float3( .8 , 0 , 0 ) + e - w ) );
    }
    sea += w.y;
    #endif

    float on = step( land , sea );
    p.y = max( land , sea ) + .05;
    float d = distance( p , _WeatherCam );
    if ( p.y < -9000 || d > 38 ) return o;

    float size = ( on > .5 ? .42 : .34 ) * ( .6 + l.w * .8 ) * ( 1 + d * .02 );
    if ( on > .5 ) {
        float3 x = normalize( cross( n , float3( 0 , 0 , 1 ) ) );
        p += ( x * k.x + cross( x , n ) * k.y ) * size;
    } else {
        float3 right = normalize( cross( float3( 0 , 1 , 0 ) , p - _WeatherCam + float3( .001 , 0 , 0 ) ) );
        p += right * k.x * size + float3( 0 , ( k.y * .5 + .5 ) * size * 1.6 , 0 );
    }

    o.vertex = mul( _WeatherVP , float4( p , 1 ) );
    o.screen = WeatherOnScreen( o.vertex );
    o.uv     = k;
    o.what   = float4( l.y , l.w , on , smoothstep( 38. , 20. , d ) );
    return o;
}

float4 SplashFrag( Splash v ) : SV_Target
{
    float4 c = WeatherSplashPaint( v.uv , v.what.x , v.what.y , v.what.z );
    // ( a bit in front , or it'd be in the land it's on )
    c.a *= v.what.w * WeatherInFront( v.screen , .6 );
    clip( c.a - .01 );
    return float4( c.rgb * c.a , c.a );
}

#endif
