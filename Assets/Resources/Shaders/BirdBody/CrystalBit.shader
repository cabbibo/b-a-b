// One loose crystal , many times: the long tails of the crystal birds , coloured the way the wren's own shards are.
Shader "Birds/CrystalBit"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            UNITY_INSTANCING_BUFFER_START( Bits )
                UNITY_DEFINE_INSTANCED_PROP( float4 , _BitColour )
            UNITY_INSTANCING_BUFFER_END( Bits )

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float3 c : TEXCOORD1; UNITY_SHADOW_COORDS( 2 ) UNITY_FOG_COORDS( 3 ) };

            v2f vert( appdata v )
            {
                UNITY_SETUP_INSTANCE_ID( v );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                o.wpos = mul( unity_ObjectToWorld , v.vertex ).xyz;
                o.pos  = UnityWorldToClipPos( o.wpos );
                o.c    = UNITY_ACCESS_INSTANCED_PROP( Bits , _BitColour ).rgb;
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION( atten , i , i.wpos );
                float3 V = normalize( _WorldSpaceCameraPos - i.wpos ) , n = normalize( cross( ddx( i.wpos ) , ddy( i.wpos ) ) + 1e-12 );
                if ( dot( n , V ) < 0 ) n = -n;
                float3 L = normalize( _WorldSpaceLightPos0.xyz + 1e-6 ) , sun = _LightColor0.rgb * atten , sky = max( 0 , ShadeSH9( float4( n , 1 ) ) );
                float  v = .5 + .5 * sin( dot( floor( i.wpos * 3 ) , float3( 3.1 , 5.7 , 4.3 ) ) + _Time.y * 2 );          // some sparkle more than others
                float3 c = i.c * pow( 1 - max( dot( n , V ) , 0 ) , 4 ) * .5 * ( v + 3 )
                         + i.c * saturate( dot( n , L ) + 1 ) * ( v * .4 + .6 ) * ( sun * .7 + sky * .5 )
                         + pow( max( dot( reflect( -L , n ) , V ) , 0 ) , 60 ) * 2 * ( v + .5 ) * sun;
                UNITY_APPLY_FOG( i.fogCoord , c );
                return float4( c , 1 );
            }
            ENDCG
        }
    }
}
