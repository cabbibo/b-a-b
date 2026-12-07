#ifndef NEW_TRUTH_GLOW
#define NEW_TRUTH_GLOW

/*
    The new truth adder's glow : things near it get brighter and more chromatic. All globals ( set by
    NewTruthAdderGlobals ), so strength 0 ( unset ) = no change at all. Needs hsv.cginc before it
*/

float3 _NewTruthAdderPos;
float  _NewTruthGlowRadius;
float  _NewTruthGlowStrength;
float  _NewTruthGlowBrightness;
float  _NewTruthGlowChroma;

float NewTruthGlowAmount( float3 worldPos )
{
    if ( _NewTruthGlowStrength <= 0 || _NewTruthGlowRadius <= 0 ) return 0;

    float g = 1 - smoothstep( 0 , _NewTruthGlowRadius , length( worldPos - _NewTruthAdderPos ) );
    return g * g * _NewTruthGlowStrength;
}

float3 ApplyNewTruthGlow( float3 col , float3 worldPos )
{
    float g = NewTruthGlowAmount( worldPos );
    if ( g <= 0 ) return col;

    float d = length( worldPos - _NewTruthAdderPos );

    // more chromatic : rainbow bands rolling out from it, and its own colour pushed away from grey
    float3 rainbow = hsv( d * .04 - _Time.y * .25 + worldPos.y * .01 , 1 , 1 );
    float  bright  = max( length( col ) , .3 );
    col = lerp( col , rainbow * bright , saturate( g * _NewTruthGlowChroma * .6 ) );

    float grey = dot( col , float3( .299 , .587 , .114 ) );
    col = max( 0 , grey + ( col - grey ) * ( 1 + g * _NewTruthGlowChroma ) );

    // brighter
    col *= 1 + g * _NewTruthGlowBrightness;

    return col;
}

#endif
