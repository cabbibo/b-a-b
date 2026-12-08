#ifndef NEW_TRUTH_GLOW
#define NEW_TRUTH_GLOW

/*
    The new truth adder's glow : things near it get brighter and more chromatic, and pushed out from it ( more the
    nearer they are ). All globals ( set by NewTruthAdderGlobals ), so strength 0 ( unset ) = no change at all
*/

#include "zucconi.cginc"

float3 _NewTruthAdderPos;
float  _NewTruthGlowRadius;
float  _NewTruthGlowStrength;
float  _NewTruthGlowBrightness;
float  _NewTruthGlowChroma;
float  _NewTruthGlowPush;

float NewTruthGlowAmount( float3 worldPos )
{
    if ( _NewTruthGlowStrength <= 0 || _NewTruthGlowRadius <= 0 ) return 0;

    float g = 1 - smoothstep( 0 , _NewTruthGlowRadius , length( worldPos - _NewTruthAdderPos ) );
    return g * g * _NewTruthGlowStrength;
}

// in the vertex shader, on the world position : out from the new truth adder, most right by it, none at the radius
float3 ApplyNewTruthPush( float3 worldPos )
{
    float g = NewTruthGlowAmount( worldPos );
    if ( g <= 0 || _NewTruthGlowPush == 0 ) return worldPos;

    float3 away = worldPos - _NewTruthAdderPos;
    float  d    = length( away );
    if ( d < .0001 ) return worldPos;

    return worldPos + away / d * g * _NewTruthGlowPush;
}

float3 ApplyNewTruthGlow( float3 col , float3 worldPos )
{
    float g = NewTruthGlowAmount( worldPos );
    if ( g <= 0 ) return col;

    float d = length( worldPos - _NewTruthAdderPos );

    // more chromatic : rainbow bands rolling out from it, and its own colour pushed away from grey
    float3 rainbow = zucconi( frac( d * .04 - _Time.y * .25 + worldPos.y * .01 ) );
    float  bright  = max( length( col ) , .3 );
    col = lerp( col , rainbow * bright , saturate( g * _NewTruthGlowChroma * .6 ) );

    float grey = dot( col , float3( .299 , .587 , .114 ) );
    col = max( 0 , grey + ( col - grey ) * ( 1 + g * _NewTruthGlowChroma ) );

    // brighter
    col *= 1 + g * _NewTruthGlowBrightness;

    return col;
}

#endif
