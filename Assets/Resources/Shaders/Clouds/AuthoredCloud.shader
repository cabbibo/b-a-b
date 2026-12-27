/*
 * Draws the authored clouds ( AuthoredCloud.cs ) . AuthoredCloudRenderer.cs does these , after the transparent things :
 *
 *   pass 0 : one cloud , traced into a smaller buffer , laid over the ones behind it . Once per cloud , furthest first
 *   pass 1 : all of them over the scene , the edges of whatever's in front of them kept sharp
 */
Shader "Hidden/AuthoredCloud"
{
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Assets/Resources/Shaders/Clouds/AuthoredCloudCommon.cginc"

    UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );

    float4x4 _ACCamToCloud;   // ( rotation only , like the heaven clouds' rays )
    float4   _ACFrustum;      // projection m00 , m11 , m02 , m12
    float3   _ACCamPos;       // in the cloud's space

    sampler2D _ACBuffer;
    sampler2D _ACBufferDepth;
    float4    _ACBufferSize;  // 1 / w , 1 / h , w , h

    struct Varyings
    {
        float4 vertex : SV_POSITION;
        float2 uv     : TEXCOORD0;
    };

    // one triangle over the whole screen
    Varyings vert( uint id : SV_VertexID )
    {
        Varyings o;
        float2 uv = float2( ( id << 1 ) & 2 , id & 2 );
        o.vertex = float4( uv * 2 - 1 , 0 , 1 );
        o.uv     = uv;

        #if UNITY_UV_STARTS_AT_TOP
        o.uv.y = 1 - o.uv.y;
        #endif

        return o;
    }

    float SceneEye( float2 uv )
    {
        float raw = SAMPLE_DEPTH_TEXTURE_LOD( _CameraDepthTexture , float4( uv , 0 , 0 ) );
        return Linear01Depth( raw ) > .999 ? 1e9 : LinearEyeDepth( raw );
    }

    float IGN( float2 px )
    {
        return frac( 52.9829189 * frac( dot( px , float2( .06711056 , .00583715 ) ) ) );
    }

    struct TraceOut
    {
        float4 col  : SV_Target0;
        float  dist : SV_Target1;
    };

    TraceOut FragTrace( Varyings v )
    {
        float2 ndc  = v.uv * 2 - 1;
        float3 view = float3( ( ndc.x + _ACFrustum.z ) / _ACFrustum.x , ( ndc.y + _ACFrustum.w ) / _ACFrustum.y , -1 );
        float  len  = length( view );
        float3 rd   = normalize( mul( (float3x3)_ACCamToCloud , view ) );

        TraceOut o;
        o.col = ACTrace( _ACCamPos , rd , SceneEye( v.uv ) * len , IGN( v.vertex.xy ) , o.dist );
        return o;
    }

    float4 FragDepth( Varyings v ) : SV_Target
    {
        return SceneEye( v.uv );
    }

    // the smaller buffer's 4 pixels round this one , the ones on something else ( the bird's edge ) left out
    float4 FragComposite( Varyings v ) : SV_Target
    {
        float  eye = SceneEye( v.uv );
        float2 px  = v.uv * _ACBufferSize.zw - .5;
        float2 f   = frac( px );
        px = floor( px ) + .5;

        float4 sum  = 0;
        float  wsum = 0;
        for ( int y = 0; y < 2; y++ )
        for ( int x = 0; x < 2; x++ ) {
            float4 uv = float4( ( px + float2( x , y ) ) * _ACBufferSize.xy , 0 , 0 );
            float  d  = tex2Dlod( _ACBufferDepth , uv ).r;
            float  w  = ( x ? f.x : 1 - f.x ) * ( y ? f.y : 1 - f.y ) + 1e-3;
            w *= 1 / ( 1e-3 + abs( d - eye ) / min( d , eye ) );
            sum  += tex2Dlod( _ACBuffer , uv ) * w;
            wsum += w;
        }

        return sum / wsum;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0 : one cloud
        {
            Blend 0 One SrcAlpha , Zero SrcAlpha
            Blend 1 One One
            BlendOp 1 Min

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragTrace
            #pragma target 5.0
            ENDCG
        }

        Pass // 1 : over the scene
        {
            Blend One SrcAlpha , Zero One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragComposite
            #pragma target 5.0
            ENDCG
        }

        Pass // 2 : the scene's depth , at the smaller buffer's size
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragDepth
            #pragma target 5.0
            ENDCG
        }
    }
}
