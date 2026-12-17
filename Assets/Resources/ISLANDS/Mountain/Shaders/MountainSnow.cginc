#ifndef MOUNTAIN_SNOW_INCLUDED
#define MOUNTAIN_SNOW_INCLUDED
// the mountain terrain's snow look ( getShading's pink ramp , the sparkle glint , the zucconi rim ) for the bird ,
// its bones and its trail , so they're made of the same snow as the mountain. ( Mountain_Terrain_Shader's frag , without the carve )

#include "UnityCG.cginc"
#include "Assets/Resources/Shaders/Chunks/zucconi.cginc"
#include "Assets/Resources/Shaders/Chunks/SnowShading.cginc"
#include "Assets/Resources/Shaders/Chunks/GLINT.cginc"

float  _GlintStrength;
float  _GlintSize;
float  _RimStrength;
float  _RimPower;
float4 _RimColor;
float  _RimZucconi;
float  _RimSunSide;

// glintPos : metres , in the thing's own space ( so the sparkles stay on it as it flies , not swim over it )
float3 MountainSnow( float3 worldPos , float3 nor , float3 glintPos , float shadow )
{
    float3 lightDir = normalize( _WorldSpaceLightPos0.xyz );
    float3 camDir   = normalize( _WorldSpaceCameraPos - worldPos );

    nor = normalize( nor );
    if ( dot( nor , camDir ) < 0 ) nor = -nor; // two sided ( feathers , shards )

    float3 tangent = cross( nor , float3( 0 , 1 , 0 ) );
    if ( length( tangent ) < 0.00001 ) tangent = float3( 1 , 0 , 0 );
    tangent = normalize( cross( nor , normalize( tangent ) ) );

    // the light plane , as the terrain does it
    float3 pt  = normalize( cross( float3( 1 , 0 , 0 ) , -lightDir ) );
    float3 pb  = normalize( cross( -lightDir , pt ) );
    float2 uv  = .5 * float2( dot( glintPos , pt ) , dot( glintPos , pb ) ) / max( _GlintSize , .0001 );
    float glint = GLINT( lightDir , camDir , nor , tangent , uv );

    float3 col = getShading( lightDir , camDir , nor , tangent );
    col -= ( 1 - shadow ) * .2;
    col += glint * _GlintStrength;

    float rim     = pow( 1 - saturate( dot( nor , camDir ) ) , max( _RimPower , .01 ) );
    float sunSide = lerp( 1 , saturate( dot( nor , lightDir ) * .5 + .5 ) , _RimSunSide );
    col += _RimColor.rgb * lerp( 1 , zucconi( rim ) , _RimZucconi ) * rim * sunSide * _RimStrength;

    return col;
}

// somewhere of its own in the sparkles , for each feather / bone / shard
float3 MountainSnowOffset( float id )
{
    return frac( sin( id * float3( 12.9898 , 78.233 , 45.164 ) ) * 43758.5453 ) * 100;
}

#endif
