// FlowerField : for thousands of the same little plant ( FlowerField.cs draws them ).
//
// Thin things disappear with distance. So with distance each one GROWS , and to pay for it fewer are DRAWN :
//   size = ( distance / start ) ^ power , drawn = 1 / size ^ 2 , so the ground stays about as covered as it was.
// Nothing pops. The ones that go shrink into the ground as you leave , and come back up as you come closer.
//
// Close ones are the mesh , far ones the imposter ( _IMPOSTER ) , swapped with a dither over a few metres.
// Far imposters also use a lower cutoff , which keeps the stem in one piece.
// All of it runs per plant from its own distance , so there are no rings or chunks to see.

#ifndef FLOWER_FIELD
#define FLOWER_FIELD

float4 _FieldGrow;    // x : where it starts growing , y : power ( 0 never , 1 keeps its size on screen ) , z : biggest , w : thin out by size ^ this ( 2 )
float4 _FieldSwitch;  // x : mesh -> imposter distance , y : over how many metres , z : cutoff far away , w : where the field ends
float4 _FieldFrom;    // x : where a middle mesh takes over from the near one , y : over how many metres. 0 : it isn't one
float3 _FieldEye;     // the camera that culled it ( so shadows + reflections agree )

// rank : 0 to 1 , random per plant. The low ones stay the longest. FlowerField.cs sorts by it , and only sends the ones that can show
// returns its size , fade.x : 0 mesh 1 imposter , fade.y : cutoff
float FieldSize( float3 pivot , float rank , float cutoff , out float2 fade )
{
    float d     = distance( pivot , _FieldEye );
    float size  = clamp( pow( max( d / _FieldGrow.x , 1 ) , _FieldGrow.y ) , 1 , _FieldGrow.z );
    float keep  = pow( size , -_FieldGrow.w );
    size       *= smoothstep( 0 , 1 , ( keep * 1.3 - rank ) / ( keep * .3 ) );       // going : the last bit before it's dropped
    size       *= saturate( ( _FieldSwitch.w - d ) / ( _FieldSwitch.w * .1 ) );      // the end of the field

    fade.x = saturate( ( d - _FieldSwitch.x ) / _FieldSwitch.y + .5 );
    fade.y = lerp( cutoff , _FieldSwitch.z , saturate( d / ( _FieldSwitch.x + _FieldSwitch.y ) - 1 ) );   // ( starts after the swap , so the swap doesn't change its outline )

    #ifdef _IMPOSTER
        return fade.x <= 0 ? 0 : size;
    #else
        // a middle mesh coming in : -1 not yet , 0 all of it
        if ( _FieldFrom.x > 0 && fade.x <= 0 ) fade.x = saturate( ( d - _FieldFrom.x ) / _FieldFrom.y + .5 ) - 1;
        return fade.x >= 1 || fade.x <= -1 ? 0 : size;
    #endif
}

// every pixel is one or the other , never both or neither
void FieldDither( float2 pixel , float fade )
{
    static const float b[16] = { 0 , 8 , 2 , 10 , 12 , 4 , 14 , 6 , 3 , 11 , 1 , 9 , 15 , 7 , 13 , 5 };
    uint2 p = uint2( pixel ) & 3;
    float t = ( b[ p.y * 4 + p.x ] + .5 ) / 16;
    #ifdef _IMPOSTER
        clip( fade - t );
    #else
        clip( fade < 0 ? fade + 1 - t : t - fade - 1e-4 );     // ( less than 0 : exactly the pixels the near mesh has let go )
    #endif
}

#endif
