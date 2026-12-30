Shader "Hidden/CloudShadow"
{
    /*
     * CloudShadows.cs draws these
     *  pass 0 : a depth map of the clouds from the sun : how high the first one it hits is
     *  pass 1 : the map multiplied into the sun's screen space shadow mask
     */
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        struct Varyings
        {
            float4 vertex : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        // one triangle over the whole screen
        Varyings Vert( uint id : SV_VertexID )
        {
            Varyings o;
            o.uv     = float2( ( id << 1 ) & 2 , id & 2 );
            o.vertex = float4( o.uv * 2 - 1 , 0 , 1 );
            #if UNITY_UV_STARTS_AT_TOP
            o.uv.y = 1 - o.uv.y;
            #endif
            return o;
        }
        ENDCG

        Pass // 0
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMap
            #pragma target 4.5
            #include "Assets/Resources/postProcessing/CloudsCommon.cginc"

            float4 _CloudShadowArea;

            // is there cloud here , enough to see
            bool Hit( float2 xz , float3 dir , float up )
            {
                const float enough = .08;
                float3 p = float3( xz.x + dir.x * up , _CloudBottom + up , xz.y + dir.z * up );

                // ( the detail only ever takes away , so no need to look at it where there's none anyway )
                return LayerDensity( p , _CloudBottom , _CloudTop , _CloudCoverage , _CloudType , false ) > enough
                    && LayerDensity( p , _CloudBottom , _CloudTop , _CloudCoverage , _CloudType , true ) > enough;
            }

            float4 FragMap( Varyings v ) : SV_Target
            {
                const int n = 40;

                // from the layer's top down to its bottom , away from the sun
                float3 dir = _CloudSunDir / max( _CloudSunDir.y , _CloudShadowArea.w );
                float2 xz  = _CloudShadowArea.xy + ( v.uv - .5 ) * _CloudShadowArea.z;
                float  dy  = ( _CloudTop - _CloudBottom ) / n;

                for ( int i = 0; i < n; i++ ) {
                    float up = dy * ( n - i - .5 );
                    if ( !Hit( xz , dir , up ) ) continue;

                    // the first one : find its edge between here and the last step , and that's all there is to know
                    float above = up + dy;
                    for ( int k = 0; k < 4; k++ ) {
                        float m = ( up + above ) * .5;
                        if ( Hit( xz , dir , m ) ) up = m; else above = m;
                    }
                    return _CloudBottom + up;
                }

                return -1e6; // nothing
            }
            ENDCG
        }

        Pass // 1
        {
            Blend DstColor Zero , Zero One

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMask
            #pragma target 4.5
            #include "UnityCG.cginc"
            #include "Assets/Resources/postProcessing/CloudShadow.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );
            float _CloudGroundShadow;

            float4 FragMask( Varyings v ) : SV_Target
            {
                float depth = SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture , v.uv );
                #if defined( UNITY_REVERSED_Z )
                depth = 1 - depth;
                #endif

                // where it is in the world , the way Unity's own screen space shadows find it
                float4 view = mul( unity_CameraInvProjection , float4( float3( v.uv , depth ) * 2 - 1 , 1 ) );
                view.xyz /= view.w;
                view.z *= -1;

                return CloudSun( mul( unity_CameraToWorld , float4( view.xyz , 1 ) ).xyz , _CloudGroundShadow );
            }
            ENDCG
        }
    }
}
