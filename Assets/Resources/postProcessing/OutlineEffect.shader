Shader "PostProcessing/OutlineEffect"
{
    /*
     * Outline (OutlineEffect.cs). For each pixel, look at its 4 neighbours `thickness` pixels away :
     *
     *  - depth edge : the biggest depth jump to a neighbour, as a fraction of this pixel's
     *    distance (so far away things don't outline everything, close things aren't missed)
     *  - colour edge : the biggest brightness jump to a neighbour
     *
     * past their thresholds (soft over `softness`), faded in / out by distance, then mixed
     * toward the outline colour.
     */

    CGINCLUDE
    sampler2D _MainTex;
    sampler2D _CameraDepthTexture;

    float4 _OutlineColor;
    float  _Strength;
    float  _Thickness;
    float  _DepthThreshold;
    float  _ColorThreshold;
    float  _ColorImportance;
    float  _Softness;
    float  _StartDistance;
    float  _EndDistance;
    float  _DistanceFade;
    float  _OutlineSky;


    float LinearEyeDepth( float z )
    {
        return rcp( _ZBufferParams.z * z + _ZBufferParams.w );
    }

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


    float Depth( float2 uv ) { return LinearEyeDepth( tex2D( _CameraDepthTexture , uv ).r ); }

    float Brightness( float2 uv ) { return dot( tex2D( _MainTex , uv ).rgb , float3( .299 , .587 , .114 ) ); }

    // the sky is at the far plane
    float IsSky( float d ) { return d > _ProjectionParams.z * .99 ? 1 : 0; }


    float4 Frag( VaryingsDefault v ) : SV_Target
    {
        float2 uv    = v.texcoord;
        float4 color = tex2D( _MainTex , uv );

        // thickness in pixels at 1080p, so it looks the same at any resolution
        float2 px = _Thickness * ( _ScreenParams.y / 1080.0 ) / _ScreenParams.xy;

        float2 offsets[4] = { float2( px.x , 0 ) , float2( -px.x , 0 ) , float2( 0 , px.y ) , float2( 0 , -px.y ) };

        float d      = Depth( uv );
        float b      = Brightness( uv );
        float nearD  = d;
        float depthJ = 0;
        float colorJ = 0;
        float sky    = IsSky( d );

        for ( int i = 0; i < 4; i++ )
        {
            float nd = Depth( uv + offsets[i] );

            // against the sky : only counts if we want outlines on the sky
            float skyJump = abs( IsSky( nd ) - IsSky( d ) );

            if ( skyJump < .5 || _OutlineSky > .5 )
            {
                depthJ = max( depthJ , abs( nd - d ) / max( min( nd , d ) , .0001 ) );
                sky = min( sky , IsSky( nd ) );
            }

            nearD  = min( nearD , nd );
            colorJ = max( colorJ , abs( Brightness( uv + offsets[i] ) - b ) );
        }

        float soft      = max( _Softness , .0001 );
        float depthEdge = smoothstep( _DepthThreshold , _DepthThreshold + soft , depthJ );
        float colorEdge = smoothstep( _ColorThreshold , _ColorThreshold + soft , colorJ ) * _ColorImportance * ( 1 - sky );
        float edge      = saturate( max( depthEdge , colorEdge ) );

        // only between start and end distance, faded at both ends (by the nearest side of the edge)
        float fade = max( _DistanceFade , .0001 );
        edge *= saturate( ( nearD - _StartDistance ) / fade + 1 ) * saturate( ( _EndDistance - nearD ) / fade );

        color.rgb = lerp( color.rgb , _OutlineColor.rgb , edge * _Strength * _OutlineColor.a );
        return color;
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
