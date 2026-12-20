// Flame lights, the cave way : every torch is in _FlameLightBuffer, and a grid over the area
// holds the 16 closest to each cell, so a pixel only looks at those 16 ( any number of torches ).
// Plus the bird as one moving light. All set as globals by FlameDarkness ( Assets/Scripts/FlameDarkness.cs ).
//
// Same layout as the cave's ShardLightData, so the cave's BuildShardGrid.compute bakes the grid.

#ifndef FLAME_LIGHT_GRID
#define FLAME_LIGHT_GRID

struct FlameLight
{
    float3 position;
    float  amount;   // 1 = full light
    float3 up;
    float  radius;
    float3 forward;
    float  extra;
};

struct FlameGridCell
{
    uint id[ 16 ];
};

StructuredBuffer<FlameLight>    _FlameLightBuffer;
StructuredBuffer<FlameGridCell> _FlameGridBuffer;

int    _FlameLightCount;
float3 _FlameGridMin;
float3 _FlameGridCellSize;
float4 _FlameGridResolution; // xyz used as ints

float4 _FlameBirdLight;       // xyz = bird, w = radius
float4 _FlameLightColor;
float  _FlameAmbient;
float  _FlameDarknessStrength; // temple darkness : 0 = flames don't matter, 1 = only the flames light things
float  _FlameTerrainDarkness;  // the same for the terrain
float  _FlameMaterialBirdScale; // the bird's light is this much bigger on materials ( temple / terrain )
float  _FlameBirdBrightness;    // the bird's light this much brighter ( on fire )
float  _FlameFalloffPow;        // ( 1 - distance * mult / radius ) ^ pow : higher pow = drops off quicker
float  _FlameFalloffMult;       // higher = reaches less far ( 1 = the radius )
float  _FlameGlow;              // cleared : how much brighter the flames make things ( on top , no darkness )
float  _FlameGlowHue;           // cleared : how much each torch's light goes its own zucconi hue ( 0 = the light color )
float  _FlameGlowHueSpeed;      // how fast the hues drift round

#include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

// torch id's light color : the light color , or its own drifting zucconi hue ( as bright )
float3 FlameLightTint( uint id )
{
    float3 c = _FlameLightColor.rgb;
    if ( _FlameGlowHue <= 0 ) return c;

    float3 hue = zucconi( frac( id * .618034 + _Time.y * _FlameGlowHueSpeed ) ) * max( c.r , max( c.g , c.b ) );
    return lerp( c , hue , _FlameGlowHue );
}


// torch shadows ( FlameTorchShadows ) : each torch's cube of how far it sees ( 1 / distance ), one per light id.
// Only where FLAME_SHADOWS is defined before the include ( the post step ), the materials don't pay for it
#ifdef FLAME_SHADOWS
TextureCubeArray<float> _FlameShadowCubes;
SamplerState            sampler_FlameShadowCubes;
float                   _FlameShadowStrength;
float4                  _FlameShadowParams; // x = bias , y = bias per meter , z = softness ( meters )

// 1 = the torch sees this point, 0 = it's behind something
float FlameShadow( float3 wp , float3 pos , uint id )
{
    float3 toPoint = wp - pos;
    float  d       = length( toPoint );
    float  seen    = 1 / max( _FlameShadowCubes.SampleLevel( sampler_FlameShadowCubes , float4( toPoint , id ) , 0 ) , 1e-5 );

    float behind = d - _FlameShadowParams.x - d * _FlameShadowParams.y - seen;
    return lerp( 1 , saturate( 1 - behind / _FlameShadowParams.z ) , _FlameShadowStrength );
}
#endif

// 0 - 1 along the radius, shaped by the falloff pow / mult
float FlameAtten( float d , float radius , float powOffset )
{
    float a = saturate( 1 - d * _FlameFalloffMult / max( radius , .001 ) );
    return pow( a , _FlameFalloffPow + powOffset );
}

// falls off to nothing at the radius, wrapped a little so the far side isn't black right next to it
float FlameFalloff( float3 wp , float3 n , float3 pos , float radius )
{
    float3 toFlame = pos - wp;
    float  d       = length( toFlame );

    float atten = FlameAtten( d , radius , 0 );

    float facing = saturate( dot( n , toFlame / max( d , .001 ) ) * .75 + .25 );
    return atten * facing;
}

// how much flame light reaches this point ( ambient included ). birdScale : how big the bird's light is
float3 FlameLightAt( float3 wp , float3 n , float birdScale )
{
    float3 total = 0;

    if ( _FlameLightCount > 0 )
    {
        int3 res  = int3( _FlameGridResolution.xyz );
        int3 cell = clamp( (int3)floor( ( wp - _FlameGridMin ) / _FlameGridCellSize ) , int3( 0 , 0 , 0 ) , res - 1 );

        FlameGridCell c = _FlameGridBuffer[ cell.x + res.x * ( cell.y + res.y * cell.z ) ];

        [unroll]
        for ( int k = 0; k < 16; k++ )
        {
            uint id = c.id[ k ];

            if ( id < (uint)_FlameLightCount )
            {
                FlameLight l = _FlameLightBuffer[ id ];
                float lit = FlameFalloff( wp , n , l.position , l.radius ) * l.amount;

                #ifdef FLAME_SHADOWS
                if ( _FlameShadowStrength > 0 && lit > 0 ) lit *= FlameShadow( wp , l.position , id );
                #endif

                total += lit * FlameLightTint( id );
            }
        }
    }

    total += FlameFalloff( wp , n , _FlameBirdLight.xyz , _FlameBirdLight.w * birdScale ) * _FlameBirdBrightness * _FlameLightColor.rgb;

    return _FlameAmbient + total;
}

// the post effect
float3 FlameLightAt( float3 wp , float3 n )
{
    return FlameLightAt( wp , n , 1 );
}

// materials ( temple, terrain ) : the bird's light bigger by _FlameMaterialBirdScale
float3 FlameMaterialLightAt( float3 wp , float3 n )
{
    return FlameLightAt( wp , n , _FlameMaterialBirdScale );
}


float _FlameFogFalloffDistance; // the traced fog's own falloff : gone at this many meters from any light ( 0 = use the lights' radius )
float _FlameFogFalloffPow;
float _FlameFogBird; // 1 = the bird's light makes fog too, 0 = torches only

// a point in the air has no facing, for the traced glow. Its own straight falloff by distance ( same for
// every light, whatever its radius ), or with no distance set, the lights' radius like surfaces ( one more pow )
float _FlameFogDistanceMult; // the fog reaches this much further from every light ( just the fog )

float FlameVolumeFalloff( float3 p , float3 pos , float radius )
{
    float d = length( pos - p ) / max( _FlameFogDistanceMult , .01 );

    // the override : one distance + pow for every light
    if ( _FlameFogFalloffDistance > 0 )
    {
        return pow( saturate( 1 - d / _FlameFogFalloffDistance ) , max( _FlameFogFalloffPow , .01 ) );
    }

    // the fog radius ( lit / unlit fog falloff ) times the extension , the same pow / mult as the surfaces
    return FlameAtten( d , radius , 0 );
}

// how much flame glow there is at this point in the air ( the 16 closest torches + the bird ).
// open = what it'd be with no shadows ( the fog uses the two to find where it swaps between lit and shadowed )
float FlameVolumeAt( float3 p , out float open )
{
    float total = 0;
    open = 0;

    if ( _FlameLightCount > 0 )
    {
        int3 res  = int3( _FlameGridResolution.xyz );
        int3 cell = clamp( (int3)floor( ( p - _FlameGridMin ) / _FlameGridCellSize ) , int3( 0 , 0 , 0 ) , res - 1 );

        FlameGridCell c = _FlameGridBuffer[ cell.x + res.x * ( cell.y + res.y * cell.z ) ];

        [unroll]
        for ( int k = 0; k < 16; k++ )
        {
            uint id = c.id[ k ];

            if ( id < (uint)_FlameLightCount )
            {
                FlameLight l = _FlameLightBuffer[ id ];
                // extra = its fog radius , forward.x = how much fog ( unlit ones barely any , flickering on its own )
                float glow = FlameVolumeFalloff( p , l.position , l.extra > 0 ? l.extra : l.radius ) * l.forward.x;
                open += glow;

                // behind a column from this torch : no glow ( shafts of light between them )
                #ifdef FLAME_SHADOWS
                if ( _FlameShadowStrength > 0 && glow > 0 ) glow *= FlameShadow( p , l.position , id );
                #endif

                total += glow;
            }
        }
    }

    // the bird only if asked ( it's right by the camera, so its fog fills the screen )
    float bird = FlameVolumeFalloff( p , _FlameBirdLight.xyz , _FlameBirdLight.w ) * _FlameBirdBrightness * _FlameFogBird;
    open += bird;
    return total + bird;
}

float FlameVolumeAt( float3 p )
{
    float open;
    return FlameVolumeAt( p , open );
}

#endif
