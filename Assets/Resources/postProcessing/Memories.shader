Shader "PostProcessing/Memories"
{
    /*
     * AnalogSnowboarding's Post/Memories ( a URP fullscreen pass ) for the post stack. The screen's edges are
     * looked at through a normal mapped glass : each channel refracts by a different amount , so the rim splits
     * into colour and gets a zucconi rainbow where it moves. The middle of the screen is left alone.
     */

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

    sampler2D _MainTex;
    float4    _MainTex_TexelSize;
    sampler2D _NormalMap;
    float     _MemoriesRayLength;
    float     _MemoriesBlend;
    float     _MemoriesEdgeWidth;    // 10 : how far in from the edge it reaches ( bigger = thinner )
    float     _MemoriesEdgeHardness; // 1
    float     _MemoriesEdgePower;    // 10
    float3    _MemoriesIOR;          // .9 , .6 , .3 : each channel's refraction ( further apart = more split )
    float     _MemoriesRainbow;      // 7 : the rainbow where it moves
    float     _MemoriesRainbowBase;  // .2 : how much of that's white rather than rainbow
    float     _MemoriesNormalTiling; // 1

    struct AttributesDefault
    {
        float3 vertex : POSITION;
    };

    struct VaryingsDefault
    {
        float4 vertex : SV_POSITION;
        float2 texcoord : TEXCOORD0;
    };

    VaryingsDefault VertDefault( AttributesDefault v )
    {
        VaryingsDefault o;
        o.vertex   = float4( v.vertex.xy , 0.0 , 1.0 );
        o.texcoord = ( v.vertex.xy + 1.0 ) * 0.5;

        #if UNITY_UV_STARTS_AT_TOP
        o.texcoord = o.texcoord * float2( 1.0 , -1.0 ) + float2( 0.0 , 1.0 );
        #endif

        return o;
    }

    float3 sampleRefractedPos( float3 ro , float3 rd , float3 nor , float ior , float rayDist )
    {
        rd = refract( rd , nor , ior );
        ro += rd * rayDist;
        return tex2D( _MainTex , ro.xy ).xyz;
    }

    float4 Frag( VaryingsDefault v ) : SV_Target
    {
        float ratio = _MainTex_TexelSize.x / _MainTex_TexelSize.y;

        float3 col   = tex2D( _MainTex , v.texcoord ).xyz;
        float3 ogCol = col;

        float edgeHardness = _MemoriesEdgeHardness;
        float getEdgeFade = saturate( ( .5 - abs( v.texcoord.x - .5 ) ) * edgeHardness );
        getEdgeFade *= saturate( ( .5 - abs( v.texcoord.y - .5 ) ) * edgeHardness * ratio );
        getEdgeFade = pow( saturate( 1 - _MemoriesEdgeWidth * getEdgeFade ) , _MemoriesEdgePower );

        float3 ray    = normalize( float3( v.texcoord , 1 ) );
        float3 origin = float3( v.texcoord , 1 );

        float3 nor = UnpackNormal( tex2D( _NormalMap , v.texcoord * float2( 1 , ratio ) * _MemoriesNormalTiling ) );

        float rayLength = _MemoriesRayLength;

        col.x = sampleRefractedPos( origin , ray , nor , _MemoriesIOR.x , rayLength * getEdgeFade ).x;
        col.y = sampleRefractedPos( origin , ray , nor , _MemoriesIOR.y , rayLength * getEdgeFade ).y;
        col.z = sampleRefractedPos( origin , ray , nor , _MemoriesIOR.z , rayLength * getEdgeFade ).z;

        float delta = length( col - ogCol );

        col += ( zucconi( getEdgeFade ) * ( 1 - _MemoriesRainbowBase ) + _MemoriesRainbowBase ) * delta * _MemoriesRainbow;

        return float4( lerp( ogCol , col , _MemoriesBlend ) , 1 );
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            ENDCG
        }
    }
}
