// How it looks under water ( ours , not Crest's ) .
//
// UnderwaterEffect.hlsl calls this instead of Crest's own fog when UnderwaterLook.cs is running . Every
// number in here comes from that component , except the colour of the water , which is still the ocean
// material's : each island keeps its own .
//
//	- the water takes the red out first , then the green , the deeper you go and the further you look
//	- haze that's brighter looking up than looking down , because the light only comes from up there
//	- beams : the same light that makes the lines on the floor , seen from the side
//	- lines of light on the floor and on everything under water ( made in underwaterLook.shader , by
//	  actually bending light through a patch of waves and seeing where it lands )
//	- the surface from below : a window you can see out of , right above you , and a mirror past it

#ifndef UNDERWATER_LOOK_INCLUDED
#define UNDERWATER_LOOK_INCLUDED

float     _UnderwaterLook;        // 1 = on . Nothing sets it = 0 = Crest's own
sampler2D _UnderwaterCaustics;    // how much light lands here ( 1 = average ) . It tiles
sampler2D _UnderwaterRipples;     // the slope of the little waves that made it
float3    _UnderwaterSunWater;    // towards the sun , after the water's bent it
float3    _UnderwaterSunAir;      // towards the sun , up in the air
float3    _UnderwaterSunColor;
float3    _UnderwaterAbsorb;      // how much of each colour goes , a metre
float4    _UnderwaterHaze;        // x how thick , y how bright , z how much of the light comes from the sun's side
float4    _UnderwaterColor;       // instead of the island's own water colour , this much ( a )
float4    _UnderwaterBeams;       // x how bright , y how wide ( metres a tile ) , z how far , w how sharp
float3    _UnderwaterBeamColor;
float4    _UnderwaterLines;       // x how bright , y metres a tile , z sharpest at this depth , w gone by this depth
float4    _UnderwaterSurface;     // x sky brightness , y glitter , z ripple strength , w ripple metres a tile
float     _CullMode;              // the ocean material's : 2 = nothing drew the surface from below , so the picture has the sky in it

#define UNDERWATER_BEAM_STEPS 12


// The finest patch of Crest's waves that has this spot in it
int UnderwaterSlice( float2 xz , int from )
{
	int last = (int)_SliceCount - 2;
	for ( int i = clamp( from , 0 , last ); i < last; i++ )
	{
		float2 uv = abs( WorldToUV( xz , _CrestCascadeData[i] ) - .5 );
		if ( max( uv.x , uv.y ) < .47 ) return i;
	}
	return last;
}

float3 UnderwaterWave( float2 xz , int slice )
{
	float3 uv   = WorldToUV( xz , _CrestCascadeData[slice] , slice );
	float3 wave = _LD_TexArray_AnimatedWaves.SampleLevel( LODData_linear_clamp_sampler , uv , 0 ).xyz;
	wave.y     += _LD_TexArray_SeaFloorDepth.SampleLevel( LODData_linear_clamp_sampler , uv , 0 ).y;
	return wave;
}

float2 UnderwaterWaveSlope( float2 xz , int slice )
{
	CascadeParams c = _CrestCascadeData[slice];
	float  e = c._texelWidth;
	float  h = UnderwaterWave( xz , slice ).y;
	float2 s = float2( UnderwaterWave( xz + float2( e , 0 ) , slice ).y , UnderwaterWave( xz + float2( 0 , e ) , slice ).y );
	return ( s - h ) / e;
}

// ( 1 - e^-ax ) / a , which is just x when a is nothing
float3 UnderwaterUpTo( float3 a , float x )
{
	float3 ax = a * x;
	return abs( ax ) < .001 ? x : ( 1 - exp( -ax ) ) / ( abs( a ) < 1e-6 ? 1e-6 : a );
}


struct UnderwaterRay
{
	float3 dir;       // away from the camera
	float2 dirOverX;  // how dir.xz / dir.y changes to the next pixel , so the textures blur right far away
	float2 dirOverY;
};

// Has to be called outside of any if , it looks at the pixels next door
UnderwaterRay MakeUnderwaterRay( float3 dir )
{
	UnderwaterRay ray;
	ray.dir      = dir;
	float2 over  = dir.xz / ( abs( dir.y ) < .02 ? ( dir.y < 0 ? -.02 : .02 ) : dir.y );
	ray.dirOverX = ddx( over );
	ray.dirOverY = ddy( over );
	return ray;
}


// The light in the water , going from the camera along dir for this far . The deeper it is the less there is
float3 UnderwaterGlow( float3 water , float3 thick , float3 dir , float cameraDepth , float dist )
{
	// ( not all the way as fast as the sun goes : some of it comes in from the sides )
	float3 fade = _UnderwaterAbsorb * .8 + .03;
	return water * thick * exp( -fade * cameraDepth ) * UnderwaterUpTo( thick - fade * dir.y , dist );
}


// The beams : light that lands in one spot came down one line , so walking along the view and looking up which
// bit of surface each step's light came through draws them . The texture blurs along each step by itself , so
// it only needs a few .
float3 UnderwaterBeams( float3 dir , float3 thick , float3 tint , float seaY , float dist , int2 pixel )
{
	float3 sun   = _UnderwaterSunWater;
	float  reach = min( dist , _UnderwaterBeams.z );
	float2 lean  = sun.xz / sun.y;
	float2 along = ( dir.xz - lean * dir.y ) / _UnderwaterBeams.y; // how far across the surface a metre of view goes
	float2 start = ( _WorldSpaceCameraPos.xz + lean * ( seaY - _WorldSpaceCameraPos.y ) ) / _UnderwaterBeams.y;

	float3 total = 0;
	float  nudge = frac( 52.9829189 * frac( dot( (float2)pixel , float2( .06711056 , .00583715 ) ) ) ) - .5;
	float  before = 0;
	for ( int i = 1; i <= UNDERWATER_BEAM_STEPS; i++ )
	{
		float  f     = i / (float)UNDERWATER_BEAM_STEPS;
		float  t     = reach * f * sqrt( f );
		float  step  = t - before;
		float  m     = before + step * ( .5 + nudge * .7 );
		before       = t;

		float  depth = seaY - ( _WorldSpaceCameraPos.y + dir.y * m );
		float2 uv    = start + along * m;
		float2 blur  = along * step;
		float2 least = float2( .012 + m * .0006 , 0 );

		float beam = tex2Dgrad( _UnderwaterCaustics , uv , blur , least ).r;
		float big  = tex2Dlod( _UnderwaterCaustics , float4( uv.yx * .23 + .37 , 0 , 3.5 + log2( 1 + length( blur ) * 14 ) ) ).r;
		beam       = pow( max( beam * .6 + big * .4 , 0 ) , _UnderwaterBeams.w ) * smoothstep( .35 , 1.5 , big );

		total += beam * step * exp( -thick * m - _UnderwaterAbsorb * max( depth , 0 ) ) * saturate( depth * .5 );
	}

	// brightest looking into the sun
	float toSun = saturate( dot( dir , sun ) );
	float phase = .13 + .45 * toSun * toSun + 1.1 * pow( toSun , 12 );
	return total * dot( thick , .3333 ) * lerp( tint , 1 , .25 ) * phase * _UnderwaterBeams.x * _UnderwaterBeamColor * _UnderwaterSunColor;
}


// The lines of light on whatever's there
float3 UnderwaterLines( float3 scene , float3 pos , float3 normal , float2 gradX , float2 gradY , float3 tint , float shadow )
{
	int    slice = UnderwaterSlice( pos.xz , 1 );
	float3 wave  = UnderwaterWave( pos.xz , slice );
	float  depth = _OceanCenterPosWorld.y + wave.y - pos.y;
	if ( depth <= 0 ) return scene;

	float3 sun = _UnderwaterSunWater;
	float2 at  = pos.xz + sun.xz / sun.y * depth;
	at        += wave.xz * 1.5; // the big waves push it around

	float2 uv   = at / _UnderwaterLines.y;
	float  soft = exp2( abs( depth - _UnderwaterLines.z ) / _UnderwaterLines.z * .8 );
	gradX       = gradX / _UnderwaterLines.y * soft;
	gradY       = gradY / _UnderwaterLines.y * soft;
	float  l    = soft * .004;
	gradX      += float2( l , 0 );
	gradY      += float2( 0 , l );

	float one  = tex2Dgrad( _UnderwaterCaustics , uv , gradX , gradY ).r;
	float two  = tex2Dgrad( _UnderwaterCaustics , float2( uv.y , -uv.x ) * .53 + .21 , gradX.yx * .53 , gradY.yx * .53 ).r;
	float line_ = one * ( .45 + .55 * two );

	float there = saturate( dot( normal , sun ) * 1.4 + .1 ) * saturate( depth * .7 ) * shadow;
	there      *= saturate( 1 - depth / _UnderwaterLines.w );
	float lit   = ( line_ - 1 ) * _UnderwaterLines.x * there;

	// brighter by a lot , darker by a little , and a bit of the light shows even on something black
	scene *= 1 + ( lit > 0 ? lit : lit * .45 );
	return scene + max( lit - .4 , 0 ) * .035 * lerp( tint , 1 , .4 ) * _UnderwaterSunColor;
}


// Looking up at the surface from below
float3 UnderwaterSurface( UnderwaterRay ray , float3 pos , float3 water , float3 thick , float3 tint , int2 pixel , float surfaceZ )
{
	int    slice = UnderwaterSlice( pos.xz , 0 );
	float2 slope = UnderwaterWaveSlope( pos.xz , slice );

	float  height = max( pos.y - _WorldSpaceCameraPos.y , .3 );
	float2 gx     = ray.dirOverX * height / _UnderwaterSurface.w;
	float2 gy     = ray.dirOverY * height / _UnderwaterSurface.w;
	float2 uv     = pos.xz / _UnderwaterSurface.w;
	float2 small  = tex2Dgrad( _UnderwaterRipples , uv , gx , gy ).rg;
	small        += tex2Dgrad( _UnderwaterRipples , float2( uv.y , -uv.x ) * .37 + .3 , gx.yx * .37 , gy.yx * .37 ).gr * float2( -1 , 1 );
	small        += tex2Dgrad( _UnderwaterRipples , uv.yx * 2.3 + .6 , gx.yx * 2.3 , gy.yx * 2.3 ).gr * .5;
	slope        += small * _UnderwaterSurface.z;

	float3 dir = ray.dir;
	float3 up  = normalize( float3( -slope.x , 1 , -slope.y ) );
	float  c   = dot( dir , up );
	if ( c < .02 ) { up = normalize( up + dir * ( .02 - c ) ); c = .02; }

	// out through the window
	const float eta = 1.333;
	float  k      = 1 - eta * eta * ( 1 - c * c );
	float  cosOut = sqrt( max( k , 0 ) );
	float3 outDir = normalize( eta * dir + ( cosOut - eta * c ) * up );
	float  mirror = k <= 0 ? 1 : .02 + .98 * pow( 1 - cosOut , 5 );

	float3 day  = _CrestAmbientLighting + _UnderwaterSunColor * .25;
	float3 sky  = day * lerp( tint , 1 , .55 ) * lerp( .3 , 1.2 , saturate( outDir.y ) );

	// what's really out there , where the picture has it
	int2   there = pixel + clamp( up.xz * 160 , -90 , 90 );
	there        = clamp( there , 0 , (int2)_ScreenParams.xy - 1 );
	float  solid = LOAD_TEXTURE2D_X( _CameraDepthTexture , there ).r;
	float  solidZ = CrestLinearEyeDepth( solid );
	if ( _CullMode > 1.5 )
	{
		if ( solidZ > surfaceZ * .9 ) sky = lerp( sky , LOAD_TEXTURE2D_X( _CrestCameraColorTexture , there ).rgb , .6 );
	}
	else if ( solid > 0 && solidZ > surfaceZ * 1.3 + 1 ) sky *= .35;
	sky *= _UnderwaterSurface.x;

	float toSun = saturate( dot( outDir , _UnderwaterSunAir ) );
	sky += _UnderwaterSunColor * _UnderwaterSurface.y * lerp( tint , 1 , .5 ) * ( .25 * pow( toSun , 5 ) + 1.2 * pow( toSun , 50 ) ) + _UnderwaterSunColor * _UnderwaterSurface.y * 12 * pow( toSun , 600 );

	// the mirror : the dark water below , looking down from up there
	float3 down = reflect( dir , -up );
	float3 fade = _UnderwaterAbsorb * .8 + .03;
	float3 deep = water * thick / ( thick + fade * max( -down.y , 0 ) );
	deep       *= .8;

	return lerp( sky , deep , mirror );
}


float3 ApplyUnderwaterLook
(
	const int2 pixel ,
	float3 scene ,
	UnderwaterRay ray ,
	float3 pos ,
	float3 normal ,
	float2 gradX ,
	float2 gradY ,
	float dist ,
	bool isSurface ,
	bool isSomething ,
	float surfaceZ ,
	float3 water
)
{
	float3 dir   = ray.dir;
	float3 cam   = _WorldSpaceCameraPos;
	float3 thick = _DepthFogDensity.xyz * _UnderwaterHaze.x;

	// the island's own colour , and some of its shine all around instead of only towards the sun
#if _SUBSURFACESCATTERING_ON
	float3 day = _CrestAmbientLighting * .6 + _UnderwaterSunColor * .4;
	water      = lerp( water , _UnderwaterColor.rgb * dot( water , .8 ) , _UnderwaterColor.a );
	water     += lerp( _SubSurfaceColour.rgb , _UnderwaterColor.rgb , _UnderwaterColor.a ) * day * _UnderwaterHaze.y * ( .5 + .5 * _UnderwaterHaze.z * pow( saturate( dot( dir , _UnderwaterSunWater ) * .5 + .5 ) , 3 ) );
#endif

	float3 tint = water / max( max( water.r , water.g ) , max( water.b , 1e-4 ) );

	float seaY  = _OceanCenterPosWorld.y + UnderwaterWave( cam.xz , UnderwaterSlice( cam.xz , _CrestDataSliceOffset ) ).y;
	float depth = max( seaY - cam.y , 0 );

	// Crest doesn't draw the surface where its fog would've hidden it . Ours is clearer , so put it back
	if ( !isSurface && dir.y > .001 && dist * dir.y > depth + 12 )
	{
		dist      = ( depth + .01 ) / dir.y;
		pos       = cam + dir * dist;
		isSurface = true;
		surfaceZ  = dist;
	}

	if ( isSurface )
	{
		scene = UnderwaterSurface( ray , pos , water , thick , tint , pixel , surfaceZ );
	}
	else if ( isSomething )
	{
		float shadow = 1;
#if _SHADOWS_ON
		shadow = LOAD_TEXTURE2D_X( _CrestScreenSpaceShadowTexture , min( pixel , (int2)_CrestScreenSpaceShadowTexture_TexelSize.zw - 1 ) ).r;
#endif
		scene  = UnderwaterLines( scene , pos , normal , gradX , gradY , tint , shadow );
		scene *= exp( -_UnderwaterAbsorb * max( seaY - pos.y , 0 ) );
	}

	scene *= exp( -thick * dist );
	scene += UnderwaterGlow( water , thick , dir , depth , dist );
	if ( _UnderwaterBeams.x > 0 ) scene += UnderwaterBeams( dir , thick , tint , seaY , dist , pixel );
	return scene;
}

#endif // UNDERWATER_LOOK_INCLUDED
