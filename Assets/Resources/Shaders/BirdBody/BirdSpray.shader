// Drops and foam thrown up by birds on the water. Soft round dots , nothing else ( BirdSpray.cs )
Shader "Birds/BirdSpray"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; UNITY_FOG_COORDS( 1 ) };
            v2f vert( appdata v )
            {
                v2f o;
                o.pos = UnityObjectToClipPos( v.vertex ); o.uv = v.uv * 2 - 1; o.color = v.color;
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }
            fixed4 frag( v2f i ) : SV_Target
            {
                float r = dot( i.uv , i.uv );
                clip( 1 - r );
                float3 light = max( ShadeSH9( float4( 0 , 1 , 0 , 1 ) ) , 0 ) + unity_AmbientSky.rgb * .3 + .35;
                fixed4 c = fixed4( i.color.rgb * saturate( light ) , 1 );
                UNITY_APPLY_FOG( i.fogCoord , c );
                return c * ( i.color.a * ( 1 - r * r ) );
            }
            ENDCG
        }
    }
}
