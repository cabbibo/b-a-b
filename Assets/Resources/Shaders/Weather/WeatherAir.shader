/*
 * The big part of the weather . WeatherManager.cs does these :
 *
 *   pass 0 : the air ( haze , curtains of rain , walls of sand , fog ) , traced at half size
 *   pass 1 : the clouds and their shadow on the land , and the air in front of them , over the picture
 *   pass 2 : lightning on the land and the sea , before those
 */
Shader "Hidden/WeatherAir"
{
    CGINCLUDE
    #define WEATHER_AA( x ) max( fwidth( x ) , .02 )
    #include "Assets/Resources/Shaders/Weather/WeatherScreen.cginc"

    sampler2D _WeatherAirTex;
    float4    _WeatherAirSize; // 1 / w , 1 / h , w , h

    // times what's there , and added to it
    float4 FragFlash( WeatherScreen v ) : SV_Target
    {
        float3 ray = WeatherRay( v.uv );
        float  eye = WeatherEyeSea( v.uv , ray );
        if ( eye > 1e8 ) return float4( WeatherFlashColor() * .25 , 0 );

        float3 p = _WeatherCam + ray * eye;
        float3 n = cross( ddy( p ) , ddx( p ) );
        n = dot( n , n ) > 0 ? normalize( n ) : float3( 0 , 1 , 0 );
        if ( dot( n , ray ) > 0 ) n = -n;
        return float4( WeatherFlashOn( p , n ) , 0 );
    }

    // yours , if there are any ( AuthoredCloudRenderer ) : the ceiling goes behind them
    float     _AuthoredCloudsOn;
    sampler2D _AuthoredCloudTex;

    float4 FragAir( WeatherScreen v ) : SV_Target
    {
        float3 ray    = WeatherRay( v.uv );
        float  len    = length( ray );
        float  dist   = min( WeatherEyeSea( v.uv , ray ) * len , 1e5 );
        float  jitter = frac( 52.9829189 * frac( dot( v.vertex.xy , float2( .06711056 , .00583715 ) ) ) );
        return WeatherAir( _WeatherCam , ray / len , dist , .25 + .5 * jitter , 16 );
    }

    // rgb what to add , a how much of the picture's left
    float4 FragOver( WeatherScreen v ) : SV_Target
    {
        float3 ray  = WeatherRay( v.uv );
        float  len  = length( ray );
        float  eye  = WeatherEyeSea( v.uv , ray );
        float4 back = float4( 0 , 0 , 0 , 1 );

        if ( eye > 1e8 ) {
            float4 c = WeatherClouds( _WeatherCam , ray / len );
            if ( _AuthoredCloudsOn > .5 ) c.a *= tex2Dlod( _AuthoredCloudTex , float4( v.uv , 0 , 0 ) ).a;
            back = float4( c.rgb * c.a , 1 - c.a );
        } else {
            back.a = WeatherShade( _WeatherCam + ray * eye );
        }

        // the air's 4 smaller pixels round this one , the ones on something else ( the bird's edge ) left out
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
        float4 air = sum / wsum;
        return float4( back.rgb * air.a + air.rgb , back.a * air.a );
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0 : the air
        {
            CGPROGRAM
            #pragma vertex WeatherScreenVert
            #pragma fragment FragAir
            #pragma target 4.5
            ENDCG
        }

        Pass // 1 : over the picture
        {
            Blend One SrcAlpha , Zero One

            CGPROGRAM
            #pragma vertex WeatherScreenVert
            #pragma fragment FragOver
            #pragma target 4.5
            ENDCG
        }

        Pass // 2 : lightning on everything
        {
            Blend DstColor One , Zero One

            CGPROGRAM
            #pragma vertex WeatherScreenVert
            #pragma fragment FragFlash
            #pragma target 4.5
            ENDCG
        }
    }
}
