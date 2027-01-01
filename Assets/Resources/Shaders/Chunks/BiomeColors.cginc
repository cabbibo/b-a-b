// The ground in the colors of the biome that's painted there ( PaintedBiomes.Ground.cs makes the pictures ).

#ifndef BIOME_COLORS
#define BIOME_COLORS

UNITY_DECLARE_TEX2DARRAY( _BiomeColors );    // ground , steep , shade , lines. rgb times how much , a : how much
float4 _BiomeColorsAt;                       // xy : corner , zw : 1 / size. 0 : no biomes here

// col : what it is without a biome. light : 0 in the shade to 1 , line : 1 on the lines
float3 BiomeColors( float3 col , float3 world , float3 nor , float light , float3 painterly , float isLine )
{
    [branch]
    if ( _BiomeColorsAt.z <= 0 ) return col;

    float2 uv = ( world.xz - _BiomeColorsAt.xy ) * _BiomeColorsAt.zw;
    if ( any( uv != saturate( uv ) ) ) return col;

    float4 ground = UNITY_SAMPLE_TEX2DARRAY_LOD( _BiomeColors , float3( uv , 0 ) , 0 );
    float3 steep  = UNITY_SAMPLE_TEX2DARRAY_LOD( _BiomeColors , float3( uv , 1 ) , 0 ).rgb;
    float3 shade  = UNITY_SAMPLE_TEX2DARRAY_LOD( _BiomeColors , float3( uv , 2 ) , 0 ).rgb;
    float3 lines  = UNITY_SAMPLE_TEX2DARRAY_LOD( _BiomeColors , float3( uv , 3 ) , 0 ).rgb;

    float3 face = lerp( steep , ground.rgb , smoothstep( .55 , .85 , nor.y ) ) * painterly;
    face = lerp( shade , face , light );
    // the colors are times how much already
    return col * ( 1 - ground.a ) + lerp( face , lines * ( .35 + .65 * light ) , isLine );
}

#endif
