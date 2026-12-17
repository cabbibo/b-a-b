// The cave crystals' look ( Islands/Cave/CrystalCollected and CrystalUncollected ) for the bird in the Cave : feathers , shard trail , bones.
// Steps in through the surface adding up veins of triplanar noise coloured from _ColorMap.
//   lit   ( collected )   : the colour map's colours
//   unlit ( uncollected ) : the same , red channel only ( grey )
// In each piece's own space ( localPos already scaled into the pattern + its own offset ) so the pattern rides along with it,
// not the world's ( it'd swim as the bird flies ).

#ifndef CAVE_CRYSTAL
#define CAVE_CRYSTAL

#include "Assets/Resources/Shaders/Chunks/noise.cginc"
#include "Assets/Resources/Shaders/Chunks/snoise3D.cginc"
#include "Assets/Resources/Shaders/Chunks/triNoise3D.cginc"
#include "Assets/Resources/Shaders/Chunks/triplanar.cginc"

sampler2D _ColorMap;

// each piece its own spot in the pattern
float3 CaveCrystalOffset( float id )
{
    return frac( sin( id * float3( 12.9898 , 78.233 , 37.719 ) ) * 43758.5453 ) * 100;
}

// the crystals' loop , as is. localRd : the view ray in the piece's space ( needn't be normalized )
float4 CaveCrystalTrace( float3 localPos , float3 localRd , float3 localNor )
{
    localRd  = normalize( localRd );
    localNor = normalize( localNor );

    float4 traceCol = 0;
    for ( int i = 0; i < 10; i++ )
    {
        float3 wPos = localPos + localRd * float( i ) * 1;

        float p = triNoise3D( wPos * .04 , 1 , _Time.y );

        float4 triplanarTex = triplanarSample( wPos * ( .03 + p * .00001 ) , localNor );

        traceCol += tex2D( _ColorMap , p + float( i ) / 10 ) * triplanarTex.r * saturate( ( ( sin( p * 11 ) - .8 ) * 1 ) ) * 4;
    }
    return traceCol;
}

float3 CaveCrystalLit( float3 localPos , float3 localRd , float3 localNor )
{
    return CaveCrystalTrace( localPos , localRd , localNor ).xyz * 10;
}

float3 CaveCrystalUnlit( float3 localPos , float3 localRd , float3 localNor )
{
    return CaveCrystalTrace( localPos , localRd , localNor ).r * 10;
}

#endif
