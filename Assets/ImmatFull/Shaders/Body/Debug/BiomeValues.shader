// The Terrain Painter's "Show Values" for biomes: a spike for one thing in a biome , as high as there is of it. All the things of a
// biome take turns , one spike each , so they stand next to each other and are still wide enough to see from far away.
Shader "Debug/BiomeValues" {
  SubShader{
    Cull Off
    Pass{
      CGPROGRAM
      #pragma target 4.5
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"

      StructuredBuffer<float4> _Whole;     // the biome's paint
      StructuredBuffer<float4> _Own;       // and how much more or less there is of this one thing
      int _WholeChannel , _OwnChannel;     // own: -1 = just as the biome
      int _Width , _Step , _Nth , _Many;
      float4 _Color;
      float _High;
      sampler2D _HeightMap;
      float3 _MapSize , _MapOffset;

      struct varyings { float4 pos : SV_POSITION; float up : TEXCOORD0; };

      varyings vert( uint id : SV_VertexID ){
        int cell = id / 3 , corner = id % 3 , side = _Width / _Step;
        int x = ( cell % side ) * _Step + _Step / 2 , z = ( cell / side ) * _Step + _Step / 2 , at = z * _Width + x;

        float v = _Whole[at][_WholeChannel];
        if( _OwnChannel >= 0 ) v += _Own[at][_OwnChannel];

        varyings o; o.up = corner == 2; o.pos = float4( 0 , 0 , 0 , 1 );
        if( v < .01 ) return o;
        if( ( cell % side + cell / side * ( _Many / 2 + 1 ) ) % _Many != _Nth ) return o;     // somebody else's turn

        float2 uv = ( float2( x , z ) + .5 ) / _Width;
        float  wide = _MapSize.x / side;
        float3 p = float3( uv.x * _MapSize.x , 0 , uv.y * _MapSize.z ) + _MapOffset;
        p.y += tex2Dlod( _HeightMap , float4( uv , 0 , 0 ) ).x * _MapSize.y * 2 + .3;

        // facing you , whichever way you look
        float3 right = normalize( float3( UNITY_MATRIX_V[0].x , 0 , UNITY_MATRIX_V[0].z ) + float3( 1e-5 , 0 , 0 ) );
        if( corner == 0 ) p -= right * wide * .55;
        if( corner == 1 ) p += right * wide * .55;
        if( corner == 2 ) p.y += _High * v;
        o.pos = mul( UNITY_MATRIX_VP , float4( p , 1 ) );
        return o;
      }

      float4 frag( varyings v ) : SV_Target { return float4( _Color.rgb * lerp( .55 , 1.1 , v.up ) , 1 ); }
      ENDCG
    }
  }
}
