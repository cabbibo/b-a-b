/*
 * The trace through one authored cloud ( AuthoredCloud.cs ) , and its light .
 *
 * The heaven clouds ( Clouds.shader ) work out their density and their shade from scratch at every step of every ray :
 * the shape noise , the coverage , 7 more looks toward the sun , 4 more for the normal . An authored cloud does all that
 * once per voxel in AuthoredCloud.compute , so here a step only reads what's already there :
 *
 *   _ACDensityTex : how much cloud ( signed , 0 is its edge ) , pushed by the bird
 *   _ACLightTex   : rgb the way out ( the normal ) , a how much cloud is between here and the sun
 *
 * and only the fine detail is eaten out per pixel ( the voxels are too big for it ) .
 * The light is the heaven clouds' ( SnowCloudLight in CloudsCommon.cginc ) with those read instead of worked out
 *
 * All of it in the cloud's own space : metres , but moved and turned with its transform
 */
#ifndef AUTHORED_CLOUD_COMMON_INCLUDED
#define AUTHORED_CLOUD_COMMON_INCLUDED

#include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

sampler3D _ACDensityTex;
sampler3D _ACLightTex;
sampler3D _ACDetailTex;   // the heaven clouds' own detail noise

float3 _ACMin;            // the box the voxels fill
float3 _ACSize;
float  _ACVoxel;          // metres across one

float  _ACDensity;
float  _ACSolidity;
float  _ACClearAir;
float  _ACDetailSize;
float  _ACDetailStrength;
float3 _ACDetailOffset;   // ( it drifts )
float  _ACNearFade;

float  _ACSteps;
float  _ACStepSize;

float3 _ACSunDir;
float  _ACSunIntensity;
float3 _ACShadeLow;
float3 _ACShadeHigh;
float3 _ACRimColor;
float  _ACRimStrength;
float  _ACZucconi;
float  _ACZucconiScale;
float  _ACShadeSteps;
float  _ACShadeStepsDistance;
float  _ACCreases;


// the cloud at p before the detail , > 0 is inside
float ACBase( float3 p )
{
    return tex3Dlod( _ACDensityTex , float4( ( p - _ACMin ) / _ACSize , 0 ) ).r;
}

// the same finish as LayerDensity's : the detail eats the edges , clear air , solidity
// ( crease : how deep in the detail this is , for the light )
float ACDensity( float3 p , out float crease )
{
    crease = 0;
    float base = ACBase( p );
    if ( base <= 0 ) return 0;

    float3 d    = tex3Dlod( _ACDetailTex , float4( ( p + _ACDetailOffset ) / _ACDetailSize , 0 ) ).rgb;
    float  dmod = ( 1 - ( d.r * .625 + d.g * .25 + d.b * .125 ) ) * _ACDetailStrength;
    crease = dmod;
    base = ( base - dmod ) / ( 1 - dmod );

    base = saturate( ( base - _ACClearAir ) / ( 1 - _ACClearAir ) );
    return saturate( base * _ACSolidity );
}

float ACQuantize( float v , float steps )
{
    return steps > 0 ? floor( v * steps ) / steps : v;
}

// SnowCloudLight , the normal and the shade read from the voxels
float3 ACLight( float3 p , float3 rd , float dens , float crease , float t )
{
    float4 l   = tex3Dlod( _ACLightTex , float4( ( p - _ACMin ) / _ACSize , 0 ) );
    float  od  = l.a;
    float3 nor = dot( l.rgb , l.rgb ) > 1e-8 ? normalize( l.rgb ) : float3( 0 , 1 , 0 );

    float dif     = clamp( dot( nor , _ACSunDir ) , -1 , 1 );
    float rim     = saturate( dot( nor , -rd ) );
    float reflDot = saturate( dot( reflect( rd , nor ) , _ACSunDir ) );

    float bands = 1;
    if ( _ACShadeStepsDistance > 0 ) bands = 1 - saturate( ( t - _ACShadeStepsDistance ) / _ACShadeStepsDistance );

    dif     = lerp( dif , ACQuantize( dif , _ACShadeSteps ) , bands );
    rim     = lerp( rim , ACQuantize( rim , _ACShadeSteps * 5 ) , bands );
    reflDot = lerp( reflDot , ACQuantize( reflDot , _ACShadeSteps ) , bands );

    // ( the voxels are too big for the detail to have its own normal , so its creases go to the shade side instead )
    float  lit = saturate( ( dif * .5 + .5 ) * exp( -od * .3 ) * ( 1 - saturate( crease * _ACCreases ) ) );
    float3 col = lerp( _ACShadeLow , _ACShadeHigh , lit );

    float rimV = pow( 1 - rim , 10 );
    col += rimV * _ACRimColor * _ACRimStrength * lerp( 1 , zucconi( rimV ) * .5 + .5 , _ACZucconi );
    col += pow( reflDot , 4 ) * _ACRimColor * _ACRimStrength * .5;

    float thin = exp( -od ) * ( 1 - saturate( dens * 4 ) );
    col += zucconi( frac( od * _ACZucconiScale + dif * .25 ) ) * thin * _ACZucconi;

    return col * _ACSunIntensity;
}

// where the ray goes in and out of the box ( out < in : it misses )
float2 ACBox( float3 ro , float3 rd )
{
    float3 inv = 1 / ( rd + ( abs( rd ) < 1e-6 ) * 1e-6 );
    float3 a   = ( _ACMin - ro ) * inv;
    float3 b   = ( _ACMin + _ACSize - ro ) * inv;
    float3 lo  = min( a , b );
    float3 hi  = max( a , b );
    return float2( max( 0 , max( lo.x , max( lo.y , lo.z ) ) ) , min( hi.x , min( hi.y , hi.z ) ) );
}

/*
 * rgb = light scattered toward the camera , a = what's left of what's behind it ( the same as the heaven clouds' )
 * dist = how far off it is , 1e9 if there's none on this ray
 */
float4 ACTrace( float3 ro , float3 rd , float sceneDist , float jitter , out float dist )
{
    dist = 1e9;

    float2 box  = ACBox( ro , rd );
    float  tMax = min( box.y , sceneDist );
    if ( tMax <= box.x ) return float4( 0 , 0 , 0 , 1 );

    float  T         = 1;
    float3 scattered = 0;
    float2 sum       = 0; // distance * how much of it you see there , and how much

    // steps grow with distance , but always enough of them to get out the far side
    int   steps    = (int)_ACSteps;
    float baseStep = max( _ACStepSize * ( 1 + box.x * .002 ) , ( tMax - box.x ) / steps );
    float t        = box.x + baseStep * jitter;

    bool  inside    = false;
    float lastEmpty = box.x;

    for ( int i = 0; i < steps * 3; i++ ) {
        if ( t >= tMax ) break;

        float3 p = ro + rd * t;

        if ( !inside ) {
            // just the voxels until it hits something
            if ( ACBase( p ) <= 0 ) {
                lastEmpty = t;
                t += baseStep;
                continue;
            }

            // find the edge exactly , so it doesn't land on whichever step hit it ( bands , and shaking )
            float a = lastEmpty , b = t;
            for ( int r = 0; r < 5; r++ ) {
                float m = ( a + b ) * .5;
                if ( ACBase( ro + rd * m ) > 0 ) b = m; else a = m;
            }
            inside = true;
            t      = b;
            p      = ro + rd * t;
        }

        float dt   = baseStep * lerp( .25 , .5 , saturate( t / 60 ) ); // finer right by you
        float seg  = min( i == 0 ? dt * max( jitter , .05 ) : dt , tMax - t );
        float crease;
        float dens = ACDensity( p + rd * seg * jitter , crease );

        if ( dens > 0 ) {
            if ( _ACNearFade > 0 ) dens *= saturate( t / _ACNearFade ); // you can see while you're in it

            float  trans = exp( -dens * _ACDensity * seg );
            float3 light = ACLight( p , rd , dens , crease , t );

            scattered += T * light * ( 1 - trans );
            sum       += float2( t , 1 ) * T * ( 1 - trans );
            T *= trans;

            if ( T < .01 ) {
                T = 0;
                break;
            }
        } else if ( ACBase( p ) <= 0 ) {
            inside    = false;
            lastEmpty = t;
        }

        t += seg;
    }

    if ( sum.y > .002 ) dist = sum.x / sum.y;
    return float4( scattered , T );
}

#endif
