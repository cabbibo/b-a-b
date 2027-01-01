// How far this spot still is from being alive ( PaintedBiomes.Life.cs makes the picture ).
// x : no colors , y : frozen , z : bare. All 0 : as it always is

#ifndef BIOME_LIFE
#define BIOME_LIFE

sampler2D _BiomeLife;
float4    _BiomeLifeAt;     // xy : corner , zw : 1 / size. 0 : there's no such thing here

float4 BiomeLife( float3 world )
{
    [branch]
    if ( _BiomeLifeAt.z <= 0 ) return 0;
    return tex2Dlod( _BiomeLife , float4( ( world.xz - _BiomeLifeAt.xy ) * _BiomeLifeAt.zw , 0 , 0 ) );
}

#endif
