// QuillGPURenderer's fade : how solidly each stroke segment's LOD draws , written every frame by QuillGPUCull.compute :
//   0 - 1    fading in from the cull size ( 0 = about to be culled , 1 = solid )
//   2 - 3    a LOD cross fading out ( 2 + how much of it stays )
//   -2 - -3  the next coarser LOD cross fading in : the pixels the other leaves
// The renderer sets _QuillFade + _QuillFadeOn on its draw ,
// so the same material on an ordinary mesh stays solid.
//
//   inputData : float4 texcoord2 : TEXCOORD2;   ( segment * lods + lod , QuillGPURenderer puts it there )
//   varyings  : float quillFade : TEXCOORDn;
//   vert      : o.quillFade = QuillFade( vert.texcoord2.x );
//   frag      : QuillFadeDither( v.quillFade , v.pos.xy );

#ifndef QUILL_GPU_FADE
#define QUILL_GPU_FADE

#if SHADER_TARGET >= 45
StructuredBuffer<float> _QuillFade;
#endif
float _QuillFadeOn;
float _QuillFadeDebug; // global ( Quill window's "Show fade band" ) : fading strokes tint magenta

float QuillFade( float segment )
{
#if SHADER_TARGET >= 45
    if ( _QuillFadeOn > 0 ) return _QuillFade[ (uint)segment ];
#endif
    return 1;
}

// 4x4 ordered dither : this pixel goes if it's past how solid the stroke is ( a LOD cross fade : the two LODs take
// opposite pixels , so between them every pixel draws once )
void QuillFadeDither( float fade , float2 pixel )
{
    if ( fade >= .999 && fade <= 1.001 ) return;
    const float bayer[16] = { 0 , 8 , 2 , 10 , 12 , 4 , 14 , 6 , 3 , 11 , 1 , 9 , 15 , 7 , 13 , 5 };
    uint2 p = uint2( pixel ) % 4;
    float limit = ( bayer[ p.y * 4 + p.x ] + .5 ) / 16;
    if ( fade > 1.5 ) clip( ( fade - 2 ) - limit );       // LOD fading out
    else if ( fade < -1 ) clip( limit - ( -fade - 2 ) );  // next LOD fading in
    else clip( fade - limit );                            // culling
}

// frag , on the final colour ( only with the Quill window's Show fade band on ) : culling fades magenta the more faded
// it is , LOD cross fades cyan ( the LOD fading out ) + yellow ( the one fading in )
float3 QuillFadeTint( float3 col , float fade )
{
    if ( _QuillFadeDebug <= 0 ) return col;
    if ( fade > 1.5 ) return lerp( col , float3( 0 , 1 , 1 ) , .6 );
    if ( fade < -1 ) return lerp( col , float3( 1 , 1 , 0 ) , .6 );
    return fade < .999 ? lerp( col , float3( 1 , 0 , 1 ) , .15 + .85 * ( 1 - fade ) ) : col; // ( a touch of it for any fade at all )
}

#endif
