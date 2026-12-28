/*
 * The big part of the weather . WeatherManager.cs does these :
 *
 *   pass 0 : the clouds , and their shadow on the land . After the sky's drawn , before anything see through
 *   pass 1 : the air ( haze , curtains of rain , walls of sand , fog ) , traced at half size
 *   pass 2 : that over the scene , the edges of whatever's in front of it kept sharp
 */
Shader "Hidden/WeatherAir"
{
    CGINCLUDE
    #define WEATHER_AA( x ) max( fwidth( x ) , .02 )
    #include "Assets/Resources/Shaders/Weather/WeatherScreen.cginc"

    sampler2D _WeatherAirTex;
    float4    _WeatherAirSize; // 1 / w , 1 / h , w , h

    float4 FragClouds( WeatherScreen v ) : SV_Target
    {
        float3 ray = WeatherRay( v.uv );
        float  len = length( ray );
        float  eye = WeatherEye( v.uv );

        if ( eye > 1e8 ) {
            float4 c = WeatherClouds( _WeatherCam , ray / len );
            return float4( c.rgb * c.a , 1 - c.a );
        }
        return float4( 0 , 0 , 0 , WeatherShade( _WeatherCam + ray * eye ) );
    }

    float4 FragAir( WeatherScreen v ) : SV_Target
    {
        float3 ray    = WeatherRay( v.uv );
        float  len    = length( ray );
        float  dist   = min( WeatherEyeSea( v.uv , ray ) * len , 1e5 );
        float  jitter = frac( 52.9829189 * frac( dot( v.vertex.xy , float2( .06711056 , .00583715 ) ) ) );
        return WeatherAir( _WeatherCam , ray / len , dist , .25 + .5 * jitter , 16 );
    }

    // the 4 smaller pixels round this one , the ones on something else ( the bird's edge ) left out
    float4 FragOver( WeatherScreen v ) : SV_Target
    {
        float  eye = WeatherEyeSea( v.uv , WeatherRay( v.uv ) );
        float2 px  = v.uv * _WeatherAirSize.zw - .5;
        float2 f   = frac( px );
        px = floor( px ) + .5;

        float4 sum  = 0;
        float  wsum = 0;
        for ( int y = 0; y < 2; y++ )
        for ( int x = 0; x < 2; x++ ) {
            float2 uv = ( px + float2( x , y ) ) * _WeatherAirSize.xy;
            float  d  = WeatherEyeSea( uv , WeatherRay( uv ) );
            float  w  = ( x ? f.x : 1 - f.x ) * ( y ? f.y : 1 - f.y ) + 1e-3;
            w *= 1 / ( 1e-3 + abs( d - eye ) / min( d , eye ) );
            sum  += tex2Dlod( _WeatherAirTex , float4( uv , 0 , 0 ) ) * w;
            wsum += w;
        }
        return sum / wsum;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0 : clouds , and their shadow
        {
            Blend One SrcAlpha , Zero One

            CGPROGRAM
            #pragma vertex WeatherScreenVert
            #pragma fragment FragClouds
            #pragma target 4.5
            ENDCG
        }

        Pass // 1 : the air
        {
            CGPROGRAM
            #pragma vertex WeatherScreenVert
            #pragma fragment FragAir
            #pragma target 4.5
            ENDCG
        }

        Pass // 2 : over the scene
        {
            Blend One SrcAlpha , Zero One

            CGPROGRAM
            #pragma vertex WeatherScreenVert
            #pragma fragment FragOver
            #pragma target 4.5
            ENDCG
        }
    }
}
