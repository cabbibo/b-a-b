/*
 * The clouds' shadow , for any shader : CloudSun( world position ) is 0 in a cloud's shadow and 1 out of it , with a hard edge .
 * CloudShadows.cs makes the map ( and puts it in the sun's shadows , so anything that receives those has it already )
 */
#ifndef CLOUD_SHADOW_INCLUDED
#define CLOUD_SHADOW_INCLUDED

#ifndef CLOUDS_COMMON_INCLUDED
float3 _CloudSunDir;
float  _CloudBottom;
float  _CloudTop;
#endif

sampler2D _CloudShadowMap;
float     _CloudShadowSize; // its pixels across
float4    _CloudShadowArea; // middle x , z , metres across , how low the sun can go before it's held

float CloudSun( float3 p , float amount )
{
    if ( amount <= 0 ) return 1;

    // along the sun to where the map is ( the layer's bottom ) , from under it or from inside it
    float2 xz = p.xz + _CloudSunDir.xz / max( _CloudSunDir.y , _CloudShadowArea.w ) * ( _CloudBottom - p.y );
    float2 uv = ( xz - _CloudShadowArea.xy ) / _CloudShadowArea.z + .5;

    // the map's a depth map from the sun : how high the first cloud it hits is . Under that's in its shadow .
    // ( the 4 pixels around , each compared and then blended , so the edge is hard but not made of squares )
    float2 at = uv * _CloudShadowSize - .5;
    float2 i  = floor( at );
    float2 f  = at - i;
    float4 lit;
    for ( int n = 0; n < 4; n++ ) {
        float2 corner = float2( n & 1 , n >> 1 );
        lit[n] = p.y >= tex2Dlod( _CloudShadowMap , float4( ( i + corner + .5 ) / _CloudShadowSize , 0 , 0 ) ).r;
    }
    float sun = lerp( lerp( lit.x , lit.y , f.x ) , lerp( lit.z , lit.w , f.x ) , f.y );

    float2 off = abs( uv - .5 );
    return lerp( 1 , sun , amount * saturate( ( .5 - max( off.x , off.y ) ) * 10 ) ); // fades out at the map's edge
}

#endif
