/*
 * Rain , snow and sand . FallingWeather.cs draws them , with no mesh : two triangles for each number , and the number
 * works out where it is ( WeatherCore.cginc )
 *
 *   pass 0 : the strokes
 *   pass 1 : where rain lands , with no sea here
 *   pass 2 : and with one ( riding Crest's waves )
 */
Shader "Hidden/WeatherFalling"
{
    CGINCLUDE
    #include "Assets/Resources/Shaders/Chunks/ColorMap.cginc"
    #define WEATHER_AA( x ) max( fwidth( x ) , .02 )
    #define WEATHER_PAINT_TINT SampleColorMap( .35 )
    #include "Assets/Resources/Shaders/Weather/WeatherScreen.cginc"

    // the highest thing over each spot ( WeatherRoof.cs )
    Texture2D<float> _WeatherRoof;
    float4           _WeatherRoofAt; // the camera's spot , how big one is , how many

    float WeatherRoofOver( float2 p )
    {
        int2 c = (int2)floor( p / _WeatherRoofAt.z );
        int  n = (int)_WeatherRoofAt.w;
        int2 d = c - (int2)_WeatherRoofAt.xy;
        if ( max( abs( d.x + .5 ) , abs( d.y + .5 ) ) > n * .5 - 1 ) return -100000;
        return _WeatherRoof.Load( int3( ( ( c % n ) + n ) % n , 0 ) );
    }

    static const float4 Nowhere = float4( 2 , 2 , 2 , 1 );


    struct Stroke
    {
        float4 vertex : SV_POSITION;
        float2 uv     : TEXCOORD0;
        float3 world  : TEXCOORD1;
        nointerpolation float3 seed : TEXCOORD2;
        nointerpolation float2 more : TEXCOORD3; // alpha , how much of a dab
        float4 screen : TEXCOORD4;
    };

    Stroke StrokeVert( uint id : SV_VertexID )
    {
        uint   c = id % 6;
        float2 k = float2( c == 1 || c == 2 || c == 4 ? 1 : -1 , c == 2 || c == 4 || c == 5 ? 1 : 0 );

        Stroke o = (Stroke)0;
        o.vertex = Nowhere;

        WeatherStroke s = WeatherFalling( id / 6 );
        if ( s.alpha > .004 ) {
            // not under anything
            float roof = WeatherRoofOver( s.head.xz );
            s.alpha *= smoothstep( roof - .2 , roof + .3 , s.head.y );
        }
        if ( s.alpha <= .004 ) return o;

        o.world  = WeatherStrokeCorner( s , k );
        o.vertex = mul( _WeatherVP , float4( o.world , 1 ) );
        o.screen = WeatherOnScreen( o.vertex );
        o.uv     = k;
        o.seed   = s.seed;
        o.more   = float2( s.alpha , s.slow );
        return o;
    }

    float4 StrokeFrag( Stroke v ) : SV_Target
    {
        float4 c = WeatherPaint( v.uv , v.seed , v.more.y , normalize( v.world - _WeatherCam ) );
        c.a *= v.more.x * WeatherInFront( v.screen , 0 );
        clip( c.a - .01 );
        return float4( c.rgb * c.a , c.a );
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha , Zero One

        Pass // 0 : strokes
        {
            CGPROGRAM
            #pragma vertex StrokeVert
            #pragma fragment StrokeFrag
            #pragma target 4.5
            ENDCG
        }

        Pass // 1 : landing
        {
            CGPROGRAM
            #include "Assets/Resources/Shaders/Weather/WeatherLanding.cginc"
            #pragma vertex SplashVert
            #pragma fragment SplashFrag
            #pragma target 4.5
            ENDCG
        }

        Pass // 2 : landing , with waves
        {
            CGPROGRAM
            #define WEATHER_WAVES
            #include "Assets/Resources/Shaders/Weather/WeatherLanding.cginc"
            #pragma vertex SplashVert
            #pragma fragment SplashFrag
            #pragma target 4.5
            ENDCG
        }
    }
}
