// The crystal person's look ( Islands/Canyon/Temple Crystal human ) for the bird in the Canyon : feathers , shard trail , bones.
// Steps in through the surface adding up glowing veins of triplanar noise coloured from _ColorMap , plus a rim.
// In each piece's own space ( localPos already scaled into the pattern + its own offset ) so the pattern rides along with it,
// not the world's ( it'd swim as the bird flies ).
// _ColorMapOffset slides along the colour map ( zucconi : - = yellower , + = redder )

#ifndef CANYON_CRYSTAL
#define CANYON_CRYSTAL

#include "Assets/Resources/Shaders/Chunks/noise.cginc"
#include "Assets/Resources/Shaders/Chunks/snoise3D.cginc"
#include "Assets/Resources/Shaders/Chunks/triNoise3D.cginc"
#include "Assets/Resources/Shaders/Chunks/triplanar.cginc"

sampler2D _ColorMap;
float     _ColorMapOffset;

// each piece its own spot in the pattern
float3 CanyonCrystalOffset( float id )
{
    return frac( sin( id * float3( 12.9898 , 78.233 , 37.719 ) ) * 43758.5453 ) * 100;
}

// localRd : the view ray in the piece's space ( needn't be normalized ). The rim's in the world ( it's about where you look from )
float3 CanyonCrystal( float3 localPos , float3 localRd , float3 localNor , float3 worldNor , float3 worldRd )
{
    localRd  = normalize( localRd );
    localNor = normalize( localNor );

    float4 traceCol = 0;
    for ( int i = 0; i < 10; i++ )
    {
        float3 wPos = localPos + localRd * float( i ) * 1;

        float p = triNoise3D( wPos * .04 , 1 , _Time.y );

        float4 triplanarTex = triplanarSample( wPos * ( .03 + p * .00001 ) , localNor );

        traceCol += tex2D( _ColorMap , ( p + float( i ) / 10 ) * .1 + .7 + _ColorMapOffset ) * triplanarTex.r * saturate( ( ( sin( p * 20 ) - .8 ) * 1 ) ) * 4;
    }

    float3 col = traceCol.xyz * 10;

    float m = saturate( 1 + dot( normalize( worldNor ) , worldRd ) );
    col += ( pow( m , 1 ) - .5 ) * tex2D( _ColorMap , float2( m * .1 + .7 + _ColorMapOffset , 0 ) ).xyz;

    return col;
}

#endif
