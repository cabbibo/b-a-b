#ifndef SAND_SHADING_INCLUDED
#define SAND_SHADING_INCLUDED

/*
 * the snow rendering from AnalogSnowboarding ( SnowShading.cginc + GLINT.cginc ), made into sand.
 *
 * the shading is the same three pieces the snow is : a banded diffuse ramp from a shadow colour
 * to a lit colour, a zucconi rim off grazing angles, and a quantized sun reflection. the snow
 * got its ramp colours from the daytime tints, this project has no such thing, so here they are
 * material properties instead.
 *
 * the sparkle is the same procedural glint, but with smaller, denser flakes than the snow, which
 * is most of what makes it read as sand rather than snow
 */

// sand flakes. these have to be set before GLINT.cginc is included, the dictionary is built around them
#define ALPHA_X 0.4
#define ALPHA_Y 0.4
#define MICROFACETRELATIVEAREA .05
#define LOGMICROFACETDENSITY 8

#include "Assets/Resources/Shaders/Chunks/GLINT.cginc"
#include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

float4 _SandLowColor;
float4 _SandHighColor;
float4 _SandRimColor;
float  _SandGlintScale;
float  _SandGlintStrength;


float3 SandShading( float3 lightDir , float3 camDir , float3 nor , float shadow )
{
    float  dif     = clamp( dot( nor , lightDir ) , -1.0 , 1.0 );
    float  rim     = saturate( dot( nor , camDir ) );
    float3 refl    = normalize( reflect( -camDir , nor ) );
    float  reflDot = saturate( dot( refl , lightDir ) );

    dif     = floor( dif * 6 ) / 6;
    rim     = floor( rim * 30 ) / 30;
    reflDot = floor( reflDot * 6 ) / 6;

    // the whole -1 to 1 range is the ramp, so the lit colour is actually reachable
    float3 col = lerp( _SandLowColor.xyz , _SandHighColor.xyz , dif * .5 + .5 );

    // the sun arriving off a grazing angle
    col += pow( 1 - rim , 10 ) * _SandRimColor.xyz * ( zucconi( pow( 1 - rim , 10 ) ) * .5 + .5 );
    col += pow( reflDot , 4 ) * _SandRimColor.xyz * .5;

    col -= ( 1 - shadow ) * .2;

    return max( col , 0 );
}


// dst0 / dst1 are the uv footprint, ddx( uv * .8 ) / ddy( uv * .8 ) of the UNSCALED uv. pass them in
// when this is called inside a branch, where ddx cannot be taken
float SandGlint( float3 lightDir , float3 camDir , float3 nor , float2 uv , float2 dst0 , float2 dst1 )
{
    float3 tangent = cross( nor , float3( 0 , 1 , 0 ) );
    if ( length( tangent ) < 0.00001 )
        tangent = float3( 1 , 0 , 0 );
    tangent = normalize( cross( nor , normalize( tangent ) ) );

    uv *= _SandGlintScale;

    // wrapped so the cell ids keep their precision far from the origin. the footprint comes
    // from the unwrapped uv, so the seam does not change the lod
    return GLINT_GRAD( lightDir , camDir , nor , tangent , frac( uv / 64 ) * 64 , dst0 * _SandGlintScale , dst1 * _SandGlintScale ) * _SandGlintStrength;
}

float SandGlint( float3 lightDir , float3 camDir , float3 nor , float2 uv )
{
    return SandGlint( lightDir , camDir , nor , uv , ddx( uv * .8 ) , ddy( uv * .8 ) );
}


// for meshes with no useful uv : world position projected down the normal's strongest axis
float2 SandGlintWorldUV( float3 pos , float3 nor )
{
    float3 a = abs( nor );
    if ( a.x > a.y && a.x > a.z ) return pos.zy;
    if ( a.y > a.z ) return pos.xz;
    return pos.xy;
}

#endif
