// The arrows you see in the Scene view while you're painting wind layers ( WindLayersWindow )
//   _Mode 0 : one layer's paint , an arrow for every point in it
//   _Mode 1 : the wind you'd really get , ground and layers mixed , on a box of points
Shader "Hidden/WindLayerArrows"
{
    SubShader
    {
        Tags { "Queue"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "Assets/Resources/Shaders/Chunks/WindLayers.cginc"

            sampler2D _HeightMap;
            sampler2D _WindMap;
            float3    _MapSize;
            float3    _MapOffset;

            int    _Mode;
            int    _Layer;
            float  _Fade;
            float3 _BoxCorner;
            float3 _BoxCells;
            float  _BoxSpacing;

            struct varyings
            {
                float4 pos : SV_POSITION;
                float4 col : TEXCOORD0;
            };

            float2 mapUV( float3 p ) { return ( p.xz - _MapOffset.xz ) / _MapSize.xz; }

            float groundHeight( float3 p )
            {
                return tex2Dlod( _HeightMap , float4( mapUV( p ) , 0 , 0 ) ).x * _MapSize.y * 2 + _MapOffset.y;
            }

            varyings vert( uint id : SV_VertexID )
            {
                int    cell   = int( id / 3 );
                int    corner = int( id % 3 );
                float3 pos;
                float3 wind;
                float  space;
                float  alpha = _Fade;

                if ( _Mode == 0 )
                {
                    WindLayerData l = _WindLayers[ _Layer ];
                    int2 c = int2( cell % l.width , cell / l.width );
                    pos    = float3( 0 , l.height , 0 );
                    pos.xz = _WindLayersMap.xy + ( float2( c ) + .5 ) / l.width * _WindLayersMap.zw;
                    wind   = _WindLayerCells[ l.start + cell ] * l.strength;
                    space  = _WindLayersMap.z / l.width;
                    if ( groundHeight( pos ) > pos.y ) { alpha *= .25; } // ( inside a mountain )
                }
                else
                {
                    int3 n = int3( _BoxCells );
                    int3 c = int3( cell % n.x , ( cell / n.x ) % n.y , cell / ( n.x * n.y ) );
                    pos    = _BoxCorner + float3( c ) * _BoxSpacing;
                    space  = _BoxSpacing;

                    float  g      = groundHeight( pos );
                    float2 uv     = mapUV( pos );
                    float3 ground = tex2Dlod( _WindMap , float4( uv , 0 , 0 ) ).xyz * windMapEdge( uv , _MapSize );
                    wind = mixWindLayers( pos , ground , g );
                    if ( g > pos.y || any( uv < 0 ) || any( uv > 1 ) ) { alpha = 0; }
                }

                // as long as the wind's strong , never so long they run into each other
                float  m     = length( wind );
                float3 dir   = m > .0001 ? wind / m : float3( 0 , 0 , 1 );
                float  len   = space * ( .06 + .84 * m / ( m + .8 ) );
                float3 view  = normalize( _WorldSpaceCameraPos - pos );
                float3 side  = normalize( cross( dir , view ) + float3( 0 , .0001 , 0 ) ) * max( len * .13 , space * .03 );

                float3 p = pos + ( corner == 0 ? -side : corner == 1 ? side : dir * len );

                varyings o;
                o.pos = mul( UNITY_MATRIX_VP , float4( p , 1 ) );

                // coloured by direction like the ground wind's , nearly nothing shows as a grey dot
                float3 col = dir * .5 + .5;
                o.col = float4( lerp( float3( .6 , .6 , .6 ) , col , saturate( m * 8 ) ) , alpha * lerp( .35 , 1 , saturate( m * 8 ) ) );
                if ( corner == 2 ) { o.col.rgb = lerp( o.col.rgb , 1 , .35 ); }
                if ( alpha <= 0 ) { o.pos = 0; }
                return o;
            }

            float4 frag( varyings v ) : SV_Target { return v.col; }
            ENDCG
        }
    }
}
