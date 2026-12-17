/*

    BirdCapture's video frames , turned into what the encoder eats ( NV12 : YUV 4:2:0 , BT.709 , TV range )
    on the GPU , so only 1.5 bytes a pixel come back off the card instead of 4 , and ffmpeg has nothing
    to convert.

    Drawn into an R8 texture as wide as the frame and 1.5 times as tall , laid out the way the bytes come
    back ( the first row read back is the bottom of the texture ) :

        rows 0 .. H-1          Y , one byte a pixel , the top of the picture first
        rows H .. H + H/2 - 1  U V U V ... , one pair for each 2 x 2 block of pixels

*/
Shader "Hidden/BirdCaptureYuv"
{
    Properties
    {
        _MainTex ( "Frame" , 2D ) = "white" {}
    }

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
            float4    _MainTex_TexelSize; // 1 / w , 1 / h , w , h

            // the encoder wants gamma ( sRGB ) values , the frame reads back linear in a linear project
            float3 Encoded( float2 uv )
            {
                float3 c = saturate( tex2D( _MainTex , uv ).rgb );
                #ifndef UNITY_COLORSPACE_GAMMA
                c = float3( LinearToGammaSpaceExact( c.r ) , LinearToGammaSpaceExact( c.g ) , LinearToGammaSpaceExact( c.b ) );
                #endif
                return c;
            }

            float4 frag( v2f_img i ) : SV_Target
            {
                float w = _MainTex_TexelSize.z , h = _MainTex_TexelSize.w;
                float x = floor( i.uv.x * w );
                float r = floor( i.uv.y * h * 1.5 );

                if ( r < h ) {
                    float3 c = Encoded( float2( ( x + .5 ) / w , 1 - ( r + .5 ) / h ) );
                    return ( 16 + 219 * dot( c , float3( .2126 , .7152 , .0722 ) ) ) / 255;
                }

                // the middle of the 2 x 2 block : the bilinear sample is the four averaged
                float  k = r - h;
                float  b = floor( x / 2 );
                float3 c = Encoded( float2( ( 2 * b + 1 ) / w , 1 - ( 2 * k + 1 ) / h ) );

                float u = 128 + 224 * dot( c , float3( -.1146 , -.3854 , .5 ) );
                float v = 128 + 224 * dot( c , float3( .5 , -.4542 , -.0458 ) );
                return ( fmod( x , 2 ) < .5 ? u : v ) / 255;
            }
            ENDCG
        }
    }
}
