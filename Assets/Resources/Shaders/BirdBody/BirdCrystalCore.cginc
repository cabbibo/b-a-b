#ifndef BIRD_CRYSTAL_CORE
#define BIRD_CRYSTAL_CORE

// The light inside a crystal: FantasyCrystals/SimpleTriNoiseVolumetric line for line. The one change: with no copy of
// the screen to look through , it sees the sky and the ground's colour behind it. That is what lets a flock go out in one draw.

float4 _Gem[7];         // the big crystal's own material , packed by BirdCrystals.cs
float4 _Quill[7];       // whose glitter the feathers have
static float4 CM[7];

float  CTri( float x ) { return abs( frac( x ) - .5 ); }
float3 CTri3( float3 p ) { return float3( CTri( p.y + CTri( p.z ) ) , CTri( p.z + CTri( p.x ) ) , CTri( p.y + CTri( p.x ) ) ); }
float  CTriAdd( float3 p ) { return CTri( p.x + CTri( p.y + CTri( p.z ) ) ); }

float CNoise( float3 pos )
{
    float3 p = pos * .05;
    float f = 0. , s = CM[5].y * _Time.x;
    p *= CM[5].x * 2.;
    p += CTri3( p * .3 + s * .1 ) * 1.6;      f += CTriAdd( p.yxz * .3 ) * .35;
    p += CTri3( p * .4 + 121. + s * .2 );     f += CTriAdd( p.yxz ) * .25;
    p += CTri3( p * .8 + 31. + s * .3 );      f += CTriAdd( p.yxz * 1.3 ) * .15;
    return f;
}
float3 CSlope( float3 q )
{
    const float2 e = float2( .0001 , 0. );
    return CNoise( q ) * normalize( float3( CNoise( q + e.xyy ) - CNoise( q - e.xyy ) , CNoise( q + e.yxy ) - CNoise( q - e.yxy ) , CNoise( q + e.yyx ) - CNoise( q - e.yyx ) ) + 1e-9 );
}

float3 Crystal( float3 ro , float3 rd , float3 eye , float3 nor , float3 behind , int most )
{
    float3 col = 0. , p;
    float  t = 0. , c = 0. , smoke = 0.;
    int n = min( (int)( CM[0].w + .5 ) , most );
    [loop] for ( int i = 0; i < n; i++ ) {
        t += CM[1].w * exp( -2. * c );
        p = ro - rd * t * 2.;
        float3 s = CSlope( p * CM[5].x ) , no = normalize( s + 1e-9 );
        float  nd = clamp( length( s ) - CM[6].w , 0. , 1. );
        nd = pow( max( nd , 1e-5 ) , CM[5].w ) * CM[5].z;
        float  orb = CM[4].x / ( pow( length( p ) , CM[4].z ) * CM[4].y );
        c = clamp( orb + nd , 0. , 1. ); orb -= nd; smoke += c;
        rd  = normalize( rd * ( 1. - c * CM[2].w ) + no * c * CM[2].w );
        col = .99 * col + lerp( lerp( CM[0].rgb , CM[1].rgb , clamp( orb , 0. , 1. ) ) , CM[2].rgb , clamp( nd , 0. , 1. ) );
    }
    col = col / max( 1 , n ) * CM[3].w;
    col = lerp( col * behind , col , clamp( smoke * CM[6].z , 0. , 1. ) );
    float m = clamp( dot( normalize( eye ) , normalize( nor ) ) , 0. , 1. );
    return col + pow( max( 1. - m , 1e-5 ) , CM[6].x ) * CM[6].y * CM[3].rgb;
}

float3 CrystalSky( float3 d ) { return max( 0. , ShadeSH9( float4( normalize( d ) , 1 ) ) ); }

// The big one. at: the point on it , eye: the way to the camera , both in the crystal's own space
float3 CrystalGem( float3 at , float3 eye , float3 F , float3 V , float3 sun , float3 sunCol , float3 sheen , float glint )
{
    float3 n = normalize( cross( ddx( at ) , ddy( at ) ) ) , e = normalize( eye );
    if ( dot( n , e ) < 0. ) n = -n;
    [unroll] for ( int i = 0; i < 7; i++ ) CM[i] = _Gem[i];
    float3 rd = refract( e , -n , CM[4].w );
    if ( dot( rd , rd ) < .01 ) rd = e;
    CM[2].rgb += sheen * .6;
    float3 c = Crystal( at , rd , e , n , CrystalSky( refract( -V , F , .8 ) + 1e-4 ) , 10 );
    float3 H = normalize( sun + V );
    c += sunCol * pow( max( dot( F , H ) , 0. ) , 90. ) * 1.6 * glint;
    return c / ( 1. + .45 * max( 0. , max( c.r , max( c.g , c.b ) ) - .55 ) );
}

// A feather: the same crystal drawn out long and thin , in the bird's own colours
float3 CrystalFeather( float3 wpos , float3 at , float luck , float3 b , float glass , float3 F , float3 V , float3 sun , float3 sunCol , float3 sheen )
{
    float3 px = ddx( wpos ) , py = ddy( wpos ) , lx = ddx( at ) , ly = ddy( at );
    float3 n = normalize( cross( lx , ly ) + 1e-12 );
    float  xx = dot( px , px ) , yy = dot( py , py ) , xy = dot( px , py ) , D = max( xx * yy - xy * xy , 1e-14 );
    float2 q = float2( dot( V , px ) , dot( V , py ) ) , w = float2( q.x * yy - q.y * xy , q.y * xx - q.x * xy ) / D;
    float3 tl = lx * w.x + ly * w.y;
    float  nv = max( dot( V , F ) , .05 );
    if ( dot( n , at - float3( 0. , .3 , 0. ) ) < 0. ) n = -n;
    float3 e = normalize( tl * .35 + n * nv * .35 );
    [unroll] for ( int i = 0; i < 7; i++ ) CM[i] = _Quill[i];
    CM[0].rgb = b * .22; CM[1].rgb = b * b * 1.1 + b * .25; CM[2].rgb = lerp( b * 1.5 , 1. , .10 ) + sheen; CM[3].rgb = lerp( b * 1.6 , 1. , .30 ); CM[0].w = 3.;
    float3 rd = refract( e , -n , .8 );
    if ( dot( rd , rd ) < .01 ) rd = e;
    float3 behind = CrystalSky( refract( -V , F , .86 ) + 1e-4 ) , sky = CrystalSky( F );
    float3 c = min( Crystal( at + float3( luck , 0. , -luck ) * .02 , rd , e , n , behind , 3 ) , 1.9 );
    float  nl = dot( F , sun );
    c = c * .85 + b * .38 + sheen * .16;
    c *= sky * .62 + sunCol * ( max( nl * .7 + .3 , 0. ) * .62 + max( -nl , 0. ) * .38 );
    float3 H = normalize( sun + V );
    c += sunCol * pow( max( dot( F , H ) , 0. ) , 70. ) * ( 1.2 + sheen * 2. );
    c += ( b * .8 + sheen * .5 + .06 ) * pow( 1. - nv , 3. ) * sky * 1.3;
    return lerp( c , behind * lerp( 1. , b * 1.5 , .75 ) , .14 + .42 * glass );
}

// far away: one flat side of coloured glass
float3 CrystalFacet( float3 b , float3 F , float3 V , float3 sun , float3 sunCol )
{
    float nl = dot( F , sun ) , nv = max( dot( F , V ) , 0. );
    float3 sky = CrystalSky( F ) , H = normalize( sun + V );
    float3 c = b * ( sky * 1.05 + sunCol * ( max( nl * .8 + .2 , 0. ) + max( -nl , 0. ) * .3 ) );
    c += ( b * .8 + .12 ) * pow( 1. - nv , 3. ) * sky * 1.2;
    return c + sunCol * pow( max( dot( F , H ) , 0. ) , 60. ) * .8;
}

#endif
