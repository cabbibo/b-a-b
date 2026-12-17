/*
 * WORLD TINT
 *
 * two colours the world multiplies by, published once a frame by DaytimeHelper :
 *
 *   WORLD_SunTint   the key. whatever is facing the sun takes this colour
 *   WORLD_SkyTint   the fill. whatever is turned away from it takes this one
 *
 * both are RELATIVE to midday rather than absolute, which is the whole trick. at noon they
 * come out white and every shader reading them draws exactly what it drew before any of this
 * existed, so the colours already tuned by hand into the snow and the clouds stay tuned. away
 * from noon the tints carry the difference and only the difference : orange on the lit side at
 * dawn, blue in the shadows, and both of them down to the moon at night.
 *
 * the ALPHA is the strength, and nothing but DaytimeHelper ever sets it. so a scene without one
 * leaves the alpha at zero, lerp( 1 , tint , 0 ) hands back white, and that scene renders as it
 * always did. absence has to be neutral here, because these are globals and most of the scenes
 * in this project are about to start reading them without having asked to
 */
#ifndef WORLD_TINT_INCLUDED
#define WORLD_TINT_INCLUDED

float4 WORLD_SunTint;
float4 WORLD_SkyTint;


float3 SunTint()
{
    return lerp( 1.0 , WORLD_SunTint.rgb , WORLD_SunTint.a );
}


float3 SkyTint()
{
    return lerp( 1.0 , WORLD_SkyTint.rgb , WORLD_SkyTint.a );
}


/*
 * THE SHADING RAMP
 *
 * four stops the whole world shades against, published by the same DaytimeHelper and already
 * blended between its day set and its night set, so nothing down here knows there is a day and
 * a night at all - there are four colours and they are the four colours for right now.
 *
 * unlike the two tints above these are ABSOLUTE. they are not a multiplier on a colour picked
 * somewhere else, they ARE the colour, which is the point : the snow is very nearly unlit, so
 * what it looks like at midnight was never going to come out of a light with an intensity on
 * it. it comes out of somebody choosing four colours.
 *
 * the ALPHA carries the strength, same contract as the tints. a scene with no helper leaves it
 * at zero and every reader falls back to whatever it drew before, so absence stays neutral
 */
float4 WORLD_Highlight;
float4 WORLD_Midlight;
float4 WORLD_Lowlight;
float4 WORLD_Shadow;


// t is 0 at the darkest and 1 at the brightest. the stops sit at 0, 1/3, 2/3 and 1, and the
// three saturated lerps below are a piecewise walk along them rather than three blends stacked
// on each other - each one only opens once the one before it has finished
float3 ShadeRamp( float t )
{
    float s = saturate( t ) * 3.0;

    float3 c = lerp( WORLD_Shadow.rgb , WORLD_Lowlight.rgb  , saturate( s       ) );
    c        = lerp( c                , WORLD_Midlight.rgb  , saturate( s - 1.0 ) );
    c        = lerp( c                , WORLD_Highlight.rgb , saturate( s - 2.0 ) );

    return c;
}


// how much say the ramp gets. 0 when nobody is publishing one
float RampStrength()
{
    return WORLD_Highlight.a;
}


/*
 * THE SKY CUBE
 *
 * daytime shading read out of the sky itself rather than off a ramp. sampled along the surface
 * normal at a blurry mip, which is the cheap stand in for irradiance : a face pointing up gets
 * the sky above it, a face pointing north gets whatever is north, and the mountain is coloured
 * by the world it is standing in instead of by four numbers.
 *
 * it only replaces the DIFFUSE. the rim and the specular below it are the sun arriving at a
 * grazing angle, they are not ambient, and they carry on being the sun's colour.
 *
 * WORLD_SkyCubeParams : x mip, y weight. the weight is the day amount times the strength, and
 * DaytimeHelper holds it at zero when there is no cube assigned, so an unbound sampler is
 * never what ends up on screen
 */
/*
 * the cube is declared twice because this file is reached from both sides of the fence. the URP
 * shaders arrive with the SRP core library already included and get TEXTURECUBE ; the two plain
 * CGPROGRAM shaders ( GLINT2 , GLINT_RING ) arrive with nothing but UnityCG and have to use the
 * built in macros instead. SAMPLE_SKYCUBE hides which one we ended up with, and either spelling
 * binds to the same global name so DaytimeHelper does not care
 */
#ifdef TEXTURECUBE
    TEXTURECUBE( WORLD_SkyCube );
    SAMPLER( samplerWORLD_SkyCube );
    #define SAMPLE_SKYCUBE( n , mip ) SAMPLE_TEXTURECUBE_LOD( WORLD_SkyCube , samplerWORLD_SkyCube , n , mip )
#else
    UNITY_DECLARE_TEXCUBE( WORLD_SkyCube );
    #define SAMPLE_SKYCUBE( n , mip ) UNITY_SAMPLE_TEXCUBE_LOD( WORLD_SkyCube , n , mip )
#endif

float4 WORLD_SkyCubeParams;
float4 WORLD_SkyCubeTint;


float3 SkyCube( float3 n )
{
    return SAMPLE_SKYCUBE( n , WORLD_SkyCubeParams.x ).rgb * WORLD_SkyCubeTint.rgb;
}


float SkyCubeWeight()
{
    return WORLD_SkyCubeParams.y;
}

#endif
