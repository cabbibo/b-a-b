/*
 * The clouds themselves : their settings , their density and their light . Shared , so the post effect
 * ( Clouds.shader ) and the sky ( Islands/Mountain/Skybox ) are the same clouds . The settings are globals,
 * CloudsEffect sets them
 */
#ifndef CLOUDS_COMMON_INCLUDED
#define CLOUDS_COMMON_INCLUDED

#include "UnityCG.cginc"
#include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

sampler3D _CloudShapeTex;
sampler3D _CloudDetailTex;

float  _CloudBottom;
float  _CloudTop;
float  _CloudCoverage;
float  _CloudCoverageVariation;
float  _CloudCoverageScale;
float  _CloudType;
float  _CloudDensity;
float  _CloudShapeScale;
float  _CloudDetailScale;
float  _CloudDetailStrength;
float3 _CloudWindOffset;
float  _CloudSolidity;
float  _CloudClearAir;
float  _CloudTiers;
float  _CloudFill;

float  _CloudFogLayer;
float  _CloudFogBottom;
float  _CloudFogTop;
float  _CloudFogCoverage;
float  _CloudFogDensity;

float3 _CloudSunDir;
float3 _CloudSunColor;
float3 _CloudAmbientBottom;
float3 _CloudAmbientTop;
float  _CloudPhaseForward;
float  _CloudPhaseBack;
float  _CloudPhaseBlend;
float  _CloudPowder;

float  _CloudSteps;
float  _CloudStepSize;
float  _CloudLightSteps;
float  _CloudLightStepSize;
float  _CloudMaxDistance;
float  _CloudNearFade;
float  _CloudNearDetail;
float  _CloudNearDetailDistance;
float  _CloudJitter;

float  _CloudDistant;
float  _CloudDistantDistance;
float  _CloudDistantSteps;

float  _CloudSnowLighting;
float3 _CloudShadeLow;
float3 _CloudShadeHigh;
float3 _CloudRimColor;
float  _CloudRimStrength;
float  _CloudZucconi;
float  _CloudZucconiScale;
float  _CloudShadeSteps;
float  _CloudShadeStepsDistance;
float  _CloudTexture;
float  _CloudTextureSize;
float  _CloudSunIntensityScale;


// how blurred to read the shape at : 0 for the post's clouds , the sky raises it with distance so far ones don't sparkle
static float CloudLod = 0;

float Remap( float v , float lo , float hi , float newLo , float newHi )
{
    return newLo + ( v - lo ) / ( hi - lo ) * ( newHi - newLo );
}

// density over the layer's height , 0 = stratus ( low and flat ) , .5 = stratocumulus , 1 = cumulus ( tall , round topped )
float HeightGradient( float h , float type )
{
    float stratus  = saturate( Remap( h , 0 , .1 , 0 , 1 ) ) * saturate( Remap( h , .2 , .3 , 1 , 0 ) );
    float stratocu = saturate( Remap( h , 0 , .15 , 0 , 1 ) ) * saturate( Remap( h , .3 , .65 , 1 , 0 ) );
    float cumulus  = saturate( Remap( h , 0 , .2 , 0 , 1 ) ) * saturate( Remap( h , .6 , 1 , 1 , 0 ) );
    return type < .5 ? lerp( stratus , stratocu , type * 2 ) : lerp( stratocu , cumulus , type * 2 - 1 );
}

float LayerDensity( float3 p , float bottom , float top , float coverage , float type , bool detail )
{
    float h = ( p.y - bottom ) / ( top - bottom );
    if ( h <= 0 || h >= 1 ) return 0;

    float3 wp = p + _CloudWindOffset;

    // the weather : coverage drifts over the map
    float weather = tex3Dlod( _CloudShapeTex , float4( wp.x * _CloudCoverageScale , .37 , wp.z * _CloudCoverageScale , 0 ) ).r;
    float cov     = saturate( coverage + ( weather - .5 ) * 2 * _CloudCoverageVariation );

    float4 s    = tex3Dlod( _CloudShapeTex , float4( wp / _CloudShapeScale , CloudLod ) );
    float  fbm  = s.g * .625 + s.b * .25 + s.a * .125;
    float  base = Remap( s.r , -( 1 - fbm ) , 1 , 0 , 1 );

    // tiers : the layer holds that many rows of clouds stacked up , so there's cloud above and below you .
    // each place lifts its rows a bit differently , so they don't line up flat
    float tiers = max( 1 , _CloudTiers );
    float th    = tiers > 1 ? frac( h * tiers + ( weather - .5 ) * .6 ) : h;
    // fill : let the shape alone decide , at every height ( only the layer's very top and bottom fade ) ,
    // so it's clouds all around you , not rows you're between
    float edges = saturate( h * 20 ) * saturate( ( 1 - h ) * 20 );
    base *= lerp( HeightGradient( th , type ) , edges , saturate( _CloudFill ) );
    base = Remap( base , 1 - cov , 1 , 0 , 1 ) * cov; // ( the bottoms go first )
    if ( base <= 0 ) return 0;

    if ( detail ) {
        float3 d    = tex3Dlod( _CloudDetailTex , float4( ( p + _CloudWindOffset * 1.5 ) / _CloudDetailScale , 0 ) ).rgb;
        float  dfbm = d.r * .625 + d.g * .25 + d.b * .125;
        float  dmod = lerp( dfbm , 1 - dfbm , saturate( h * 10 ) ); // wispy bottoms , billowy tops
        base = Remap( base , dmod * _CloudDetailStrength , 1 , 0 , 1 );
    }

    // clear air : the faint haze between clouds goes , so there's space between them to fly through .
    // solidity : past their edge they go thick fast , so they're things to fly around , not a mist
    base = saturate( ( base - _CloudClearAir ) / ( 1 - _CloudClearAir ) );
    return saturate( base * ( _CloudSolidity > 0 ? _CloudSolidity : 1 ) ); // ( unset = 1 )
}

// Heaven's fog before its main task ( WeatherManager sets these , all 0 everywhere else and once it's gone ) .
// It's the same stuff as the clouds , so finishing the task splits it open and they're what's left
float4 _HeavenFog;     // how thick , per meter . is it splitting , how far it's open ( meters each way )
float4 _HeavenFogFrom; // xz where it splits from , and which way it opens

float HeavenFog( float3 p )
{
    if ( _HeavenFog.x <= 0 ) return 0;

    // thick puffs with thinner air between , so there's something to fly past
    float4 a    = tex3Dlod( _CloudShapeTex , float4( ( p + _CloudWindOffset ) / float3( 1100 , 700 , 1100 ) , CloudLod ) );
    float  fog  = _HeavenFog.x * ( .3 + 1.2 * a.r ) / max( _CloudDensity , .001 );

    if ( _HeavenFog.y > .5 ) {
        // the same split as WeatherCore.cginc's : one long rift that opens toward the sun , what it pushed aside piled up along it
        float open = _HeavenFog.z;
        float wob  = ( tex3Dlod( _CloudShapeTex , float4( p / 5200 , 0 ) ).r - .5 ) * 900 + ( a.g - .5 ) * 260;
        float e    = abs( dot( p.xz - _HeavenFogFrom.xy , _HeavenFogFrom.zw ) + wob * saturate( open / 260 ) ) - open;
        float bank = exp( -max( e , 0 ) / 110 ) * saturate( open / 60 );
        fog *= smoothstep( -30 - open * .12 , 40 , e ) * ( 1 + 1.1 * bank );
    }

    return saturate( fog );
}

float Density( float3 p , bool detail )
{
    float d = LayerDensity( p , _CloudBottom , _CloudTop , _CloudCoverage , _CloudType , detail );
    if ( _CloudFogLayer > .5 ) d += LayerDensity( p , _CloudFogBottom , _CloudFogTop , _CloudFogCoverage , 0 , detail ) * _CloudFogDensity;
    return max( d , HeavenFog( p ) );
}


static const float3 ConeKernel[ 6 ] = {
    float3( .38 , -.6 , .7 ) , float3( -.5 , .3 , -.81 ) , float3( .83 , .44 , -.33 ) ,
    float3( -.21 , -.92 , .33 ) , float3( -.73 , .6 , .32 ) , float3( .1 , .18 , -.98 )
};

// optical depth toward the sun
float LightMarch( float3 p , bool cheap )
{
    float od   = 0;
    float step = _CloudLightStepSize;
    int   n    = (int)_CloudLightSteps;

    for ( int i = 0; i < 6; i++ ) {
        if ( i >= n ) break;
        float3 q = p + ( _CloudSunDir + ConeKernel[ i ] * .3 * ( i + 1 ) / 6 ) * step * ( i + .5 );
        od += Density( q , !cheap ) * step;
    }

    // one far away : the shadows of clouds further off
    od += Density( p + _CloudSunDir * step * 18 , false ) * step * 3;

    return od * _CloudDensity;
}

float HG( float cosTheta , float g )
{
    float g2 = g * g;
    return ( 1 - g2 ) / ( 4 * UNITY_PI * pow( max( 1 + g2 - 2 * g * cosTheta , 1e-4 ) , 1.5 ) );
}

float Phase( float cosTheta , float scale )
{
    return lerp( HG( cosTheta , _CloudPhaseForward * scale ) , HG( cosTheta , _CloudPhaseBack * scale ) , _CloudPhaseBlend );
}

// beer's law , with 3 octaves of multiple scattering ( each further , dimmer and less forward than the last )
float LightEnergy( float od , float cosTheta )
{
    float e = 0 , a = 1 , b = 1 , c = 1;
    for ( int o = 0; o < 3; o++ ) {
        e += b * exp( -od * a ) * Phase( cosTheta , c );
        a *= .5;
        b *= .5;
        c *= .5;
    }
    return e * 4 * UNITY_PI; // ( phase 1 when it's even all round )
}

float Quantize( float v , float steps )
{
    return steps > 0 ? floor( v * steps ) / steps : v;
}

/*
 * the mountain snow's lighting ( SnowShading.cginc's getShading ) on a cloud : a lit side and a shade side ramp ,
 * a rim and the sun's reflection , banded the same way. The "surface" is which way the density falls off ( its
 * gradient , from the base shape ) . The ramp's colours are yours ( pink / purple ) , the shade side also darkens
 * with how much cloud is between here and the sun , and zucconi rainbows the rim and the thin edges
 */
float3 SnowCloudLight( float3 p , float3 rd , float dens , float od , float eps )
{
    // with texture on , the surface is the detailed one , not just the base shape
    bool   det = _CloudTexture > 0;
    float3 e   = float3( eps , 0 , 0 );
    float  d0  = Density( p , det );
    float3 nor = -float3( Density( p + e.xyy , det ) - d0 , Density( p + e.yxy , det ) - d0 , Density( p + e.yyx , det ) - d0 );
    nor = length( nor ) > 1e-5 ? normalize( nor ) : float3( 0 , 1 , 0 );

    // texture : a fine bump pressed into the surface from the detail noise , the way the snow has its normal map
    if ( det ) {
        float3 q  = ( p + _CloudWindOffset * 1.5 ) / max( _CloudTextureSize , 1 );
        float  te = .03;
        float3 w  = float3( .625 , .25 , .125 );
        float  t0 = dot( tex3Dlod( _CloudDetailTex , float4( q , 0 ) ).rgb , w );
        float3 g  = float3( dot( tex3Dlod( _CloudDetailTex , float4( q + float3( te , 0 , 0 ) , 0 ) ).rgb , w ) - t0 ,
                            dot( tex3Dlod( _CloudDetailTex , float4( q + float3( 0 , te , 0 ) , 0 ) ).rgb , w ) - t0 ,
                            dot( tex3Dlod( _CloudDetailTex , float4( q + float3( 0 , 0 , te ) , 0 ) ).rgb , w ) - t0 ) / te;
        nor = normalize( nor - g * _CloudTexture * .15 );
    }

    float3 camDir = -rd;
    float  dif     = clamp( dot( nor , _CloudSunDir ) , -1 , 1 );
    float  rim     = saturate( dot( nor , camDir ) );
    float  reflDot = saturate( dot( reflect( -camDir , nor ) , _CloudSunDir ) );

    // the bands , up close only : far off the clouds go to smooth haze , lit mostly by its height , and banding
    // that gives flat stripes along the horizon . So they ease out past the shade steps distance ( 0 = never )
    float steps = 1;
    if ( _CloudShadeStepsDistance > 0 ) steps = 1 - saturate( ( length( p - _WorldSpaceCameraPos ) - _CloudShadeStepsDistance ) / _CloudShadeStepsDistance );

    dif     = lerp( dif , Quantize( dif , _CloudShadeSteps ) , steps );
    rim     = lerp( rim , Quantize( rim , _CloudShadeSteps * 5 ) , steps );
    reflDot = lerp( reflDot , Quantize( reflDot , _CloudShadeSteps ) , steps );

    float  lit = saturate( ( dif * .5 + .5 ) * exp( -od * .3 ) );
    float3 col = lerp( _CloudShadeLow , _CloudShadeHigh , lit );

    float rimV = pow( 1 - rim , 10 );
    col += rimV * _CloudRimColor * _CloudRimStrength * lerp( 1 , zucconi( rimV ) * .5 + .5 , _CloudZucconi );
    col += pow( reflDot , 4 ) * _CloudRimColor * _CloudRimStrength * .5;

    // the thin edges ( little cloud toward the sun , little here ) go rainbow
    float thin = exp( -od ) * ( 1 - saturate( dens * 4 ) );
    col += zucconi( frac( od * _CloudZucconiScale + dif * .25 ) ) * thin * _CloudZucconi;

    return col * _CloudSunIntensityScale;
}

float3 CloudLight( float3 p , float3 rd , float dens , float od , float cosTheta , float eps )
{
    float powder = 1 - exp( -dens * 8 );
    powder = lerp( 1 , powder , _CloudPowder * saturate( .5 - .5 * cosTheta ) * 2 );

    float  h        = saturate( ( p.y - _CloudBottom ) / ( _CloudTop - _CloudBottom ) );
    float3 ambient  = lerp( _CloudAmbientBottom , _CloudAmbientTop , h );
    float3 physical = _CloudSunColor * LightEnergy( od , cosTheta ) * powder + ambient;

    if ( _CloudSnowLighting <= 0 ) return physical;
    return lerp( physical , SnowCloudLight( p , rd , dens , od , eps ) , _CloudSnowLighting );
}

#endif
