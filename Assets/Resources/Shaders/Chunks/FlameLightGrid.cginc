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
    float total = 0;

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
                total += FlameFalloff( wp , n , l.position , l.radius ) * l.amount;
            }
        }
    }

    total += FlameFalloff( wp , n , _FlameBirdLight.xyz , _FlameBirdLight.w * birdScale ) * _FlameBirdBrightness;

    return _FlameAmbient + _FlameLightColor.rgb * total;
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
float FlameVolumeFalloff( float3 p , float3 pos , float radius )
{
    float d = length( pos - p );

    if ( _FlameFogFalloffDistance > 0 )
    {
        return pow( saturate( 1 - d / _FlameFogFalloffDistance ) , max( _FlameFogFalloffPow , .01 ) );
    }

    return FlameAtten( d , radius , 1 );
}

// how much flame glow there is at this point in the air ( the 16 closest torches + the bird )
float FlameVolumeAt( float3 p )
{
    float total = 0;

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
                total += FlameVolumeFalloff( p , l.position , l.radius ) * l.amount;
            }
        }
    }

    // the bird only if asked ( it's right by the camera, so its fog fills the screen )
    return total + FlameVolumeFalloff( p , _FlameBirdLight.xyz , _FlameBirdLight.w ) * _FlameBirdBrightness * _FlameFogBird;
}

#endif
