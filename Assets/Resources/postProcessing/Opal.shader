Shader "PostProcessing/Opal"
{
    /*
     * OpalEffect.cs.
     *
     *  pass 0 : the surface . The depth ( as distance , metres ) blurred over a spiral of taps , wider where the
     *           picture's brighter ( Blur By Brightness ) . The sky is a shell at Sky Distance
     *  pass 1 : the opal . The surface's point is where the stone starts , its slope ( from the blurred
     *           neighbours ) is the stone's normal : OpalSurface ( Opal.cginc , like the bird / text ) refracts
     *           the view in and traces Steps down into it . Shaded by the picture's brightness , tinted by its colour
     */

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4    _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );
    sampler2D _OpalSurfaceTex;
    float4    _OpalSurfaceTex_TexelSize;

    float4   _OpalFrustum;
    float4x4 _OpalCamToWorld;
    float    _Amount;
    float    _DepthBlur;
    float    _BlurByBrightness;
    float    _SkyDistance;
    float    _SkyFade;
    float    _StepNoise;
    float4   _OpalColor;
    float    _PictureRefract;
    float    _Dispersion;
    float    _ShowThrough;
    float    _GrowWithDistance;
    float    _FollowLight;
    float    _KeepColor;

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

    // the view ray ( camera space , z -1 ) through uv
    float3 ViewRay( float2 uv )
    {
        return float3( ( uv * 2 - 1 ) * _OpalFrustum.xy , -1 );
    }

    // how far along the view ray ( in eye depth : times ViewRay ) , the sky out at its shell
    float EyeDepth( float2 uv )
    {
        float raw = SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture , uv );
        if ( Linear01Depth( raw ) > .999 ) return _SkyDistance;
        return min( LinearEyeDepth( raw ) , _SkyDistance );
    }

    float3 WorldAt( float2 uv , float eye )
    {
        return mul( _OpalCamToWorld , float4( ViewRay( uv ) * eye , 1 ) ).xyz;
    }

    float Luma( float3 c )
    {
        return dot( c , float3( .299 , .587 , .114 ) );
    }


    // pass 0 : the blurred surface
    float FragSurface( VaryingsDefault i ) : SV_Target
    {
        float2 uv  = i.texcoord;
        float  lum = saturate( Luma( tex2D( _MainTex , uv ).rgb ) );
        float  radius = _DepthBlur * lerp( 1 , lum , _BlurByBrightness );
        float2 scale = float2( _MainTex_TexelSize.w / _MainTex_TexelSize.z , 1 ) * radius; // ( screen heights )

        float sum = EyeDepth( uv );
        float weight = 1;
        [unroll] for ( int k = 1; k <= 12; k++ ) {
            float  a = k * 2.39996;            // golden angle
            float  r = sqrt( k / 12.0 );
            float2 o = float2( cos( a ) , sin( a ) ) * r * scale;
            float  w = 1 - r * .5;
            sum += EyeDepth( uv + o ) * w;
            weight += w;
        }
        return sum / weight;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragSurface
            #pragma target 3.0
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragOpal
            #pragma target 3.5
            #pragma multi_compile_local _OPAL_FIRE _OPAL_CRYSTAL _OPAL_BLACK

            #include "Assets/Resources/Shaders/Chunks/Opal.cginc"

            float4 FragOpal( VaryingsDefault i ) : SV_Target
            {
                float2 uv  = i.texcoord;
                float4 orig = tex2D( _MainTex , uv );

                // the surface here and its slope ( a couple of its texels either way )
                float2 t = _OpalSurfaceTex_TexelSize.xy * 2;
                float  eye = tex2D( _OpalSurfaceTex , uv ).r;
                float3 p  = WorldAt( uv , eye );
                float3 px = WorldAt( uv + float2( t.x , 0 ) , tex2D( _OpalSurfaceTex , uv + float2( t.x , 0 ) ).r );
                float3 py = WorldAt( uv + float2( 0 , t.y ) , tex2D( _OpalSurfaceTex , uv + float2( 0 , t.y ) ).r );
                float3 nor = cross( py - p , px - p );
                float3 toCam = _WorldSpaceCameraPos - p;
                nor = dot( nor , nor ) > 1e-12 ? normalize( nor ) : normalize( toCam );
                if ( dot( nor , toCam ) < 0 ) nor = -nor;

                // the picture seen through the stone : bent by its slope ( the normal across the screen ) , red bent
                // less and blue more ( dispersion : rainbow edges ) . Everything below uses this bent picture
                float2 bend = -float2( dot( nor , _OpalCamToWorld._m00_m10_m20 ) , dot( nor , _OpalCamToWorld._m01_m11_m21 ) )
                            * _PictureRefract * float2( _MainTex_TexelSize.w / _MainTex_TexelSize.z , 1 ); // ( screen heights )
                float4 src = orig;
                src.r = tex2D( _MainTex , uv + bend * ( 1 - _Dispersion ) ).r;
                src.g = tex2D( _MainTex , uv + bend ).g;
                src.b = tex2D( _MainTex , uv + bend * ( 1 + _Dispersion ) ).b;

                // where the trace starts : the surface , patches growing with distance ( around the camera )
                float dist = length( toCam );
                float3 start = _WorldSpaceCameraPos - toCam / ( 1 + dist * _GrowWithDistance );

                // where along each step it samples : the middle , or noise per pixel ( smooths the steps' bands , but with
                // only a few steps the noise's own pattern shows )
                float noise = frac( 52.9829189 * frac( dot( i.vertex.xy , float2( .06711056 , .00583715 ) ) ) );
                float jitter = lerp( .5 , noise , _StepNoise );
                float3 opal = OpalSurface( p , nor , start , jitter );

                opal *= _OpalColor.rgb;

                // the picture's light and colour
                float lum = Luma( src.rgb );
                opal *= lerp( 1 , lum * 2 , _FollowLight );
                opal *= lerp( 1 , src.rgb / max( lum , .05 ) , _KeepColor );

                // the sky : the opal fades to black ( soft , the surface is blurred into it )
                float sky = smoothstep( _SkyDistance * .8 , _SkyDistance * .999 , eye );
                opal *= 1 - sky * _SkyFade;

                // the opal instead of the crystal , or glowing on top of it ( show through )
                float3 col = lerp( lerp( src.rgb , opal , _Amount ) , src.rgb + opal * _Amount , _ShowThrough );
                return float4( col , orig.a );
            }
            ENDCG
        }
    }
}
