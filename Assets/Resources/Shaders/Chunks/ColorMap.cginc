// The game's colour maps : one row per scene in _GlobalColorMap ( Resources/ColorMaps/GlobalColorMap, set by God, and
// in edit mode by ColorMapTools ), _ColorMapRow says which scene we're in. So SampleColorMap( x ) is always the colours
// of wherever you are.
//
// x : 0 = the bright end ... 1 = the dark end ( its colours across from the bright end's ). The Ether's ( and the
// workspaces' ) are the whole spectrum instead, all bright. The Tutorial's is white to black.
//
//   #include "Assets/Resources/Shaders/Chunks/ColorMap.cginc"
//   float3 col = SampleColorMap( x );
//
// Rows are the scene order in God's SceneController ( TheEther 0, TutorialIsland 1, Mountain 2, Canyon 3, Desert 4,
// Tree 5, IslandIsland 6, Cave 7, Valley 8, Valhalla 9, wholeIsland 10, Activities 11, EmptyScene 12 ).

#ifndef WREN_COLOR_MAP
#define WREN_COLOR_MAP

#define COLOR_MAP_ROWS 16

sampler2D _GlobalColorMap;
float     _ColorMapRow;

// a scene's colours, whichever scene
float3 SampleColorMap( float x , float row )
{
    return tex2Dlod( _GlobalColorMap , float4( saturate( x ) , ( row + .5 ) / COLOR_MAP_ROWS , 0 , 0 ) ).rgb;
}

// a colour map of its own instead ( a renderer's, set on its property block : the CrystalDrop look's Color Map )
sampler2D _LocalColorMap;
float     _UseLocalColorMap;

// the colours of the scene we're in ( or its own, if it's been given one )
float3 SampleColorMap( float x )
{
    if ( _UseLocalColorMap > .5 ) return tex2Dlod( _LocalColorMap , float4( saturate( x ) , .5 , 0 , 0 ) ).rgb;
    return SampleColorMap( x , _ColorMapRow );
}


// the same, but x past either end bounces back along it ( 0 -> 1 -> 0 -> 1 ... ) instead of staying at the dark end :
// for hues driven by noise that runs past 1 ( the crystal shaders : like hsv going round, without landing on black )
float3 SampleColorMapLooped( float x )
{
    return SampleColorMap( 1 - abs( frac( x * .5 ) * 2 - 1 ) );
}


// The spectrum, wherever you are ( worked out here, not from the map ) : Alan Zucconi's spectral colours ( zucconi6 ),
// x 0 = violet ... 1 = red

float3 ZucconiBump( float3 x , float3 yOffset )
{
    float3 y = 1 - x * x;
    return saturate( y - yOffset );
}

// the true one ( dark at its very ends )
float3 SampleSpectrumRaw( float x )
{
    float w = ( 410 + saturate( x ) * 280 - 400 ) / 300; // ( 410 - 690 nm : the same stretch as the Ether's map )

    const float3 c1 = float3( 3.54585104 , 2.93225262 , 2.41593945 );
    const float3 x1 = float3( 0.69549072 , 0.49228336 , 0.27699880 );
    const float3 y1 = float3( 0.02312639 , 0.15225084 , 0.52607955 );
    const float3 c2 = float3( 3.90307140 , 3.21182957 , 3.96587128 );
    const float3 x2 = float3( 0.11748627 , 0.86755042 , 0.66077860 );
    const float3 y2 = float3( 0.84897130 , 0.88445281 , 0.73949448 );

    return saturate( ZucconiBump( c1 * ( w - x1 ) , y1 ) + ZucconiBump( c2 * ( w - x2 ) , y2 ) );
}

// the bright one, no blacks ( like the Ether's colour map )
float3 SampleSpectrum( float x )
{
    float3 c = SampleSpectrumRaw( x );
    float  v = max( c.r , max( c.g , c.b ) );
    return v < .85 ? c * ( .85 / max( v , 1e-4 ) ) : c;
}

#endif
