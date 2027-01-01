/*
 * What isn't alive yet : without its colors , or frozen ( BiomeBeforeEffect , Chunks/BiomeLife.cginc )
 */
Shader "Hidden/Custom/BiomeBefore"
{
    HLSLINCLUDE

    #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"
    #include "Assets/Resources/Shaders/Chunks/BiomeLife.cginc"

    TEXTURE2D_SAMPLER2D( _MainTex , sampler_MainTex );
    TEXTURE2D_SAMPLER2D( _CameraDepthTexture , sampler_CameraDepthTexture );

    float4x4 _InverseProjection;
    float4x4 _CameraToWorld;
    float4   _BeforeBird; // where the bird is , how far around it keeps its colors

    float4 Frag( VaryingsDefault i ) : SV_Target
    {
        float4 src = SAMPLE_TEXTURE2D( _MainTex , sampler_MainTex , i.texcoord );
        float  raw = SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture , sampler_CameraDepthTexture , i.texcoordStereo );

        if ( Linear01Depth( raw ) > .999 ) return src;

        float4 far = mul( _InverseProjection , float4( i.texcoord * 2 - 1 , 1 , 1 ) );
        far.xyz /= far.w;
        float3 pos = mul( _CameraToWorld , float4( far.xyz * ( LinearEyeDepth( raw ) / -far.z ) , 1 ) ).xyz;

        float4 l    = BiomeLife( pos );
        float  keep = _BeforeBird.w > 0 ? exp( -pow( distance( pos , _BeforeBird.xyz ) / _BeforeBird.w , 2 ) ) : 0;
        float3 c    = max( src.rgb , 0 );
        float  lum  = dot( c , float3( .3 , .55 , .15 ) );

        // bare ground is a bit duller too
        float3 grey   = lum * float3( 1 , .98 , .95 ) * .92;
        float3 frozen = lerp( lum , sqrt( saturate( lum ) ) , .35 ) * float3( .74 , .92 , 1.12 ) + float3( .01 , .03 , .06 );
        float3 o      = lerp( c , grey , saturate( l.x + l.z * .5 ) );
        o             = lerp( o , frozen , l.y );

        return float4( lerp( o , src.rgb , keep ) , src.a );
    }

    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertDefault
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
