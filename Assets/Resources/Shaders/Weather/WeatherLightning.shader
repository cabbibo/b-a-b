/*
 * A bolt of lightning . LightningManager.cs draws it , with no mesh : each piece of it works out where it is from its number
 * ( WeatherBoltPiece in WeatherCore.cginc )
 */
Shader "Hidden/WeatherLightning"
{
    CGINCLUDE
    #define WEATHER_AA( x ) fwidth( x )
    #include "Assets/Resources/Shaders/Weather/WeatherScreen.cginc"

    struct Piece
    {
        float4 vertex : SV_POSITION;
        float2 uv     : TEXCOORD0;
        float4 screen : TEXCOORD1;
        nointerpolation float4 how  : TEXCOORD2;
        nointerpolation float4 seed : TEXCOORD3; // , half its length in widths
        nointerpolation float  through : TEXCOORD4;
    };

    Piece vert( uint id : SV_VertexID )
    {
        uint   c = id % 6;
        float2 k = float2( c == 1 || c == 2 || c == 4 ? 1 : -1 , c == 2 || c == 4 || c == 5 ? 1 : 0 );

        Piece o = (Piece)0;
        o.vertex = float4( 2 , 2 , 2 , 1 );

        WeatherBolt p = WeatherBoltPiece( id / 6 );
        float4 how;
        float3 world = WeatherBoltCorner( p , k , how );
        if ( how.y <= .003 ) return o;

        float3 mid  = ( p.a + p.b ) * .5;
        float  dist = distance( mid , _WeatherCam );
        o.vertex  = mul( _WeatherVP , float4( world , 1 ) );
        o.screen  = WeatherOnScreen( o.vertex );
        o.uv      = k;
        o.how     = how;
        o.seed    = float4( p.seed , distance( p.a , p.b ) * .5 * lerp( 1.06 , .42 + .3 * p.seed.y , how.z ) / max( p.wide , _WeatherPixel * dist * 1.1 ) );
        o.through = WeatherBoltThrough( dist );
        return o;
    }

    float4 frag( Piece v ) : SV_Target
    {
        float4 c = WeatherBoltPaint( v.uv , v.seed.w , v.seed.xyz , v.how );
        return c * v.through * WeatherInFront( v.screen , 0 );
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha , Zero One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            ENDCG
        }
    }
}
