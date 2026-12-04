// MakeMeshOutOfCrystals debug : a flat, camera facing quad per crystal, straight from the simulation's
// transforms ( DrawProcedural, count * 6 verts ), colored by the mesh. If these show up on the mesh,
// generating + the compute are right and only the crystal mesh drawing is left to look at.
Shader "Custom/CrystalDebugQuads"
{
    Properties
    {
        _QuadScale ("Quad Scale ( times the crystal's size )", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct CrystalHome
            {
                float3 pos;
                float  scale;
                float4 rot;
                float4 color;
                float3 normal;
                float  meshType;
                float  zStretch;
                float3 extra;
            };

            StructuredBuffer<float4x4>    _Transforms;
            StructuredBuffer<CrystalHome> _Homes;
            float                         _QuadScale;

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 color : TEXCOORD0;
                float2 uv    : TEXCOORD1;
            };

            v2f vert( uint id : SV_VertexID )
            {
                uint i      = id / 6;
                uint corner = id % 6;

                float4x4 m = _Transforms[ i ];
                float3   p = float3( m._m03 , m._m13 , m._m23 );
                float    s = length( float3( m._m00 , m._m10 , m._m20 ) ) * _QuadScale;

                float2 k = float2( -1 , -1 );
                if ( corner == 1 ) k = float2(  1 , -1 );
                if ( corner == 2 ) k = float2(  1 ,  1 );
                if ( corner == 3 ) k = float2( -1 , -1 );
                if ( corner == 4 ) k = float2(  1 ,  1 );
                if ( corner == 5 ) k = float2( -1 ,  1 );

                float3 wp = p + ( UNITY_MATRIX_V[ 0 ].xyz * k.x + UNITY_MATRIX_V[ 1 ].xyz * k.y ) * s * .5;

                v2f o;
                o.pos   = UnityWorldToClipPos( wp );
                o.color = _Homes[ i ].color;
                o.uv    = k * .5 + .5;
                return o;
            }

            float4 frag( v2f v ) : SV_Target
            {
                // a dark rim so each one reads as its own square
                float edge = min( min( v.uv.x , 1 - v.uv.x ) , min( v.uv.y , 1 - v.uv.y ) );
                return float4( v.color.rgb * ( edge < .08 ? .3 : 1 ) , 1 );
            }
            ENDCG
        }
    }
}
