/*
 * What the weather's shaders need from Unity : the noise , the depth , and which way each pixel looks
 * ( the maths is in WeatherCore.cginc )
 */
#ifndef WEATHER_SCREEN_INCLUDED
#define WEATHER_SCREEN_INCLUDED

#include "UnityCG.cginc"
#include "Assets/Resources/Shaders/Chunks/MainTask.cginc"

sampler3D _WeatherNoise;
#define WEATHER_NOISE( p ) tex3Dlod( _WeatherNoise , float4( p , 0 ) )

#include "Assets/Resources/Shaders/Weather/WeatherCore.cginc"

UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );

float4x4 _WeatherCamToWorld;
float4   _WeatherFrustum;     // projection m00 , m11 , m02 , m12
float4x4 _WeatherVP;

struct WeatherScreen
{
    float4 vertex : SV_POSITION;
    float2 uv     : TEXCOORD0;
};

// one triangle over the whole screen
WeatherScreen WeatherScreenVert( uint id : SV_VertexID )
{
    WeatherScreen o;
    float2 uv = float2( ( id << 1 ) & 2 , id & 2 );
    o.vertex  = float4( uv * 2 - 1 , 0 , 1 );
    o.uv      = uv;

    #if UNITY_UV_STARTS_AT_TOP
    o.uv.y = 1 - o.uv.y;
    #endif

    return o;
}

// not normalized : 1 long straight ahead , so times the eye depth is where it is
float3 WeatherRay( float2 uv )
{
    float2 ndc  = uv * 2 - 1;
    float3 view = float3( ( ndc.x + _WeatherFrustum.z ) / _WeatherFrustum.x , ( ndc.y + _WeatherFrustum.w ) / _WeatherFrustum.y , -1 );
    return mul( (float3x3)_WeatherCamToWorld , view );
}

// 1e9 is sky
float WeatherEye( float2 uv )
{
    float raw = SAMPLE_DEPTH_TEXTURE_LOD( _CameraDepthTexture , float4( uv , 0 , 0 ) );
    return Linear01Depth( raw ) > .999 ? 1e9 : LinearEyeDepth( raw );
}

// and the sea , which isn't in the depth texture : as if it was calm
float WeatherEyeSea( float2 uv , float3 ray )
{
    float eye = WeatherEye( uv );
    float up  = _WeatherCam.y - _WeatherSea;
    if ( ray.y < -1e-5 && up > 0 ) eye = min( eye , up / -ray.y );
    return eye;
}

// there's no depth buffer by now , only the texture : 0 behind what's drawn there , soft just in front of it
float WeatherInFront( float4 screen , float extra )
{
    float2 uv  = screen.xy / screen.w * .5 + .5;
    float  eye = WeatherEye( uv );
    return saturate( ( eye - screen.w + extra ) * 2 );
}

// where it is on the screen , the way up the depth texture is
float4 WeatherOnScreen( float4 clip )
{
    #if UNITY_UV_STARTS_AT_TOP
    clip.y = -clip.y;
    #endif
    return clip;
}

#endif
