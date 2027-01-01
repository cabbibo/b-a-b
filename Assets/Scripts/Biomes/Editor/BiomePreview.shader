// The biome creator's picture , with the same "before" as BiomeBefore.shader puts over the game
Shader "Hidden/BiomePreview"
{
    Properties { _MainTex( "" , 2D ) = "white" {} }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float     _Grey , _Frozen;

            float4 frag( v2f_img i ) : SV_Target
            {
                float3 c      = tex2D( _MainTex , i.uv ).rgb;
                float  lum    = dot( c , float3( .3 , .55 , .15 ) );
                float3 frozen = lerp( lum , sqrt( saturate( lum ) ) , .35 ) * float3( .74 , .92 , 1.12 ) + float3( .01 , .03 , .06 );
                c = lerp( c , lum * float3( 1 , .98 , .95 ) * .92 , _Grey );
                return float4( lerp( c , frozen , _Frozen ) , 1 );
            }
            ENDCG
        }
    }
}
