/*
 * The weather itself : how the air , the clouds and what's falling look and move .
 *
 * Nothing in here is simulated or stored . Every stroke of rain works out where it is from its number and the time ,
 * in a box that goes along with the camera and wraps round , so there's nothing to spawn , nothing to read back , and
 * it's already raining everywhere the moment you load .
 *
 * It's all in terms both the game and the phone page's language have ( the page runs this same file ) , so : write
 * numbers with their point ( 1.0 ) , and include MainTask.cginc and define WEATHER_NOISE( p ) before this
 *
 *     WEATHER_NOISE( p )  the little 32 x 32 x 32 noise ( WeatherManager makes it ) , repeats every 1
 *
 * A and B are before and after the level's main task . MainTaskAt( p ) says which it is , here
 */
#ifndef WEATHER_CORE_INCLUDED
#define WEATHER_CORE_INCLUDED

float3 _WeatherCam;        // where the camera is
float3 _WeatherCamVel;     // and how fast it's going ( only for how long the strokes smear )
float  _WeatherTime;

float4 _WeatherSkyA;       // x how much of the sky is cloud , y how much that shades the land , z how thick the air is ( per metre ) , w how lumpy
float4 _WeatherSkyB;
float4 _WeatherFallA;      // how much of each : rain , snow , sand , fog
float4 _WeatherFallB;
float3 _WeatherAirA;       // the air's colour
float3 _WeatherAirB;
float3 _WeatherCloudA;     // the clouds' ( the lit strokes , the dark ones are worked out from it )
float3 _WeatherCloudB;

float3 _WeatherWind;       // metres a second
float3 _WeatherAirMove;    // how far the air has blown , so changing the wind doesn't jump it
float3 _WeatherLean;       // how far rain goes sideways for every metre it falls ( xz )
float  _WeatherSea;        // height of the calm sea ( -10000 without one )
float  _WeatherGround;     // about how high the land is here
float  _WeatherCeiling;    // height of the clouds
float2 _WeatherMiddle;     // the middle of the island , xz
float3 _WeatherSun;        // toward the sun
float3 _WeatherSunColor;   // its colour , about 1 at midday
float3 _WeatherLight;      // how bright a white thing is here , now
float2 _WeatherSplitDir;   // which way the fog opens
float  _WeatherFogOpens;   // and how far , meters each way

float  _WeatherFlash;      // lightning : how bright it is right now
float3 _WeatherFlashAt;    // and where from


float3 WeatherHash3( float n )
{
    float3 p = frac( float3( n , n , n ) * float3( .1031 , .1030 , .0973 ) );
    p += dot( p , p.yzx + 33.33 );
    return frac( ( p.xxy + p.yzz ) * p.zyx );
}

float3 WeatherHash32( float2 q )
{
    float3 p = frac( float3( q.x , q.y , q.x ) * float3( .1031 , .1030 , .0973 ) );
    p += dot( p , p.yxz + 33.33 );
    return frac( ( p.xxy + p.yzz ) * p.zyx );
}

// the spectrum , 0 violet .. 1 red ( Alan Zucconi's , the same one ColorMap.cginc has )
float3 WeatherSpectrum( float x )
{
    float  w = ( 10.0 + saturate( x ) * 280.0 ) / 300.0;
    float3 a = float3( 3.54585104 , 2.93225262 , 2.41593945 ) * ( float3( w , w , w ) - float3( .69549072 , .49228336 , .27699880 ) );
    float3 b = float3( 3.90307140 , 3.21182957 , 3.96587128 ) * ( float3( w , w , w ) - float3( .11748627 , .86755042 , .66077860 ) );
    float3 one = float3( 1.0 , 1.0 , 1.0 );
    return saturate( saturate( one - a * a - float3( .02312639 , .15225084 , .52607955 ) ) + saturate( one - b * b - float3( .84897130 , .88445281 , .73949448 ) ) );
}


// what lightning's light is like : white with a little violet , going redder as it dies
float3 WeatherFlashColor()
{
    return lerp( float3( 1.0 , .42 , .8 ) , float3( .86 , .88 , 1.08 ) , saturate( _WeatherFlash * 2.5 ) ) * _WeatherFlash;
}

// on the land and the sea , from where it hit . nor : which way it faces
float3 WeatherFlashOn( float3 p , float3 nor )
{
    float3 to   = _WeatherFlashAt - p;
    float  d    = length( to );
    float  face = saturate( dot( nor , to / max( d , .001 ) ) * .65 + .35 );
    return WeatherFlashColor() * ( .14 + 2.6 * exp( -d / 750.0 ) ) * face;
}


/*
    What it's like here
*/

float4 WeatherSkyAt( float3 p )
{
    return lerp( _WeatherSkyA , _WeatherSkyB , MainTaskAt( p ) );
}

// the colors of before and after , as much of each as there is of it : clear air hasn't got a color to turn the storm into
float3 WeatherMixColor( float3 a , float3 b , float muchA , float muchB , float m )
{
    float x = muchA * ( 1.0 - m ) + .0000001;
    float y = muchB * m;
    return lerp( a , b , y / ( x + y ) );
}

// the rain goes before the clouds open , and the clouds come before the rain starts
float WeatherFallMix( float a , float b , float m )
{
    return a > b ? lerp( a , b , saturate( m * 1.9 ) ) : lerp( a , b , saturate( m * 1.9 - .9 ) );
}

float4 WeatherFallAt( float3 p )
{
    float m = MainTaskAt( p );
    return float4( WeatherFallMix( _WeatherFallA.x , _WeatherFallB.x , m ) ,
                   WeatherFallMix( _WeatherFallA.y , _WeatherFallB.y , m ) ,
                   WeatherFallMix( _WeatherFallA.z , _WeatherFallB.z , m ) ,
                   // the fog doesn't go as the change gets to it , it splits everywhere at once , and what's left thins out
                   lerp( _WeatherFallA.w , _WeatherFallB.w , smoothstep( .6 , 1.0 , _MainTaskDone ) ) );
}

// the fog coming apart : one long rift that opens toward the sun , with the cloud it pushed aside piled up along it .
// 1 where it hasn't got to , 0 in the open , more than 1 in the banks either side
float WeatherSplit( float3 p )
{
    if ( _MainTaskDone <= 0.0 ) return 1.0;
    float s    = dot( p.xz - _MainTaskWave.xz , _WeatherSplitDir );
    float wob  = ( WEATHER_NOISE( p / 1900.0 ).x - .5 ) * 620.0 + ( WEATHER_NOISE( p / 520.0 ).y - .5 ) * 170.0;
    float open = smoothstep( .03 , .85 , _MainTaskDone );
    open       = open * open * _WeatherFogOpens;
    float e    = abs( s + wob * saturate( open / 260.0 ) ) - open;
    float bank = exp( -max( e , 0.0 ) / 110.0 ) * saturate( open / 60.0 );
    return smoothstep( -30.0 - open * .12 , 40.0 , e ) * ( 1.0 + 1.1 * bank );
}


/*
    The clouds : a ceiling of brush strokes , each one flat colour with a torn edge . They aren't faded in , they're
    painted on one at a time ( and off again )
*/

// one layer of strokes . xy how much stroke is here and its tone , z how near its edge
float3 WeatherStrokeLayer( float2 q , float cover , float seed )
{
    float2 cell = floor( q );
    float3 best = float3( 0.0 , 0.0 , 0.0 );
    float  top  = -1.0;
    float  all_ = 0.0;
    for ( int j = -1; j <= 1; j++ ) {
        for ( int i = -1; i <= 1; i++ ) {
            float2 c = cell + float2( float( i ) , float( j ) );
            float3 h = WeatherHash32( c + seed );
            float2 d = q - c - .5 - ( h.xy - .5 ) * .8;
            // each lies a bit differently
            float  a = ( h.z - .5 ) * 1.1;
            d        = float2( d.x + d.y * a , d.y - d.x * a * .35 );
            float  r = length( d * float2( .86 , 1.25 ) );
            // whether this one's been painted yet : where the clouds are thick , and its turn
            float  thick = WEATHER_NOISE( float3( c.x * .037 , seed * .13 , c.y * .061 ) ).x * .62 + h.z * .38;
            float  on    = smoothstep( 0.0 , .07 , cover * 1.12 - thick * .92 - .03 );
            float  e     = ( .84 - r ) * on;
            all_ = max( all_ , e );
            float  order = frac( h.x * 7.13 + h.y * 3.7 );
            if ( e > 0.0 && order > top ) {
                top  = order;
                best = float3( 0.0 , frac( h.y * 5.31 + h.x ) , e );
            }
        }
    }
    // ( where they overlap there's no gap between them )
    best.x = saturate( all_ * 26.0 );
    return best;
}

// how much of what's far off shows through the air
float WeatherHeapsShow()
{
    return smoothstep( .03 , .3 , exp( -max( _WeatherSkyA.z * ( 1.0 - _MainTaskDone ) , _WeatherSkyB.z * _MainTaskDone ) * 5000.0 ) );
}

// Far off a ceiling is only seen edge on , and any stroke on it goes to a thin line . So out there they stand up instead : rows
// of heaped round ones with flat bottoms , on big rings round the island . Their bottoms are as high as the ceiling , so each
// ring further out sits lower and smaller , down to the horizon , and they stay put as you fly about

// a row of round lumps . x is there one here , y its tone , z how near its edge , w how near the edge of all of them
float4 WeatherHeapRow( float2 p , float around , float wide , float high , float cover , float ring , float seed , float2 sun )
{
    float  count = floor( around / wide );
    float  x     = p.x * count;
    float  cell  = floor( x );
    float  size  = around / count;
    float4 best  = float4( 0.0 , 0.0 , 0.0 , 0.0 );
    float  top   = -1.0;
    for ( int j = -1; j <= 1; j++ ) {
        float  c    = cell + float( j );
        float  id   = c - floor( ( c + .5 ) / count ) * count;
        float3 h    = WeatherHash32( float2( id * 1.31 + seed , seed * 7.7 ) );
        float3 g    = WeatherHash32( float2( id * 2.17 + seed + 40.0 , seed * 3.1 ) );
        // where they tower up , where there's only a low bank , and where there's a gap
        float  round_ = ( id + .5 ) / count * 6.2831853;
        float4 where_ = WEATHER_NOISE( float3( cos( round_ ) * .9 + ring * .21 , sin( round_ ) * .9 + ring * .13 , .4 ) );
        float  tall   = high * ( .25 + 2.3 * smoothstep( .42 , .85 , where_.z ) );
        float  much   = cover * lerp( smoothstep( .22 , .42 , where_.x ) , 1.0 , saturate( cover * 3.0 - 2.2 ) );
        float  size_ = size * ( .42 + .56 * h.y );
        float2 at   = float2( ( x - c - .5 - ( h.x - .5 ) * .6 ) * size , p.y - tall * ( .1 + 1.3 * h.z * h.z ) );
        float  on   = smoothstep( 0.0 , .1 , much * 1.15 - g.x * .95 - .03 );
        float  e    = on - length( at * float2( .84 , 1.12 ) ) / size_; // ( they swell up , and shrink away )
        best.w = max( best.w , e );
        if ( e > 0.0 && g.y > top ) {
            top  = g.y;
            best = float4( 1.0 , saturate( dot( at / size_ , sun ) * .55 + .48 + ( g.z - .5 ) * .2 ) , e , best.w );
        }
    }
    return best;
}

float4 WeatherHeaps( float3 ro , float3 rd , float ring , float seed )
{
    // the ring it's on , bigger if you've gone right out
    float2 o     = ro.xz - _WeatherMiddle;
    float  about = max( ring , length( o ) + ring * .4 );
    float2 d     = rd.xz / max( length( rd.xz ) , .0001 );
    float  b     = dot( o , d );
    float  reach = -b + sqrt( max( b * b - dot( o , o ) + about * about , 0.0 ) );
    float2 at    = o + d * reach;
    float  y     = ro.y + rd.y / max( length( rd.xz ) , .0001 ) * reach - _WeatherCeiling;
    if ( y < -260.0 || y > 4600.0 ) return float4( 0.0 , 0.0 , 0.0 , 0.0 );

    float3 p     = float3( at.x + _WeatherMiddle.x , _WeatherCeiling , at.y + _WeatherMiddle.y );
    float  m     = MainTaskAt( p );
    float  cover = lerp( _WeatherSkyA.x , _WeatherSkyB.x , m );
    if ( cover <= .002 ) return float4( 0.0 , 0.0 , 0.0 , 0.0 );
    float3 lit   = WeatherMixColor( _WeatherCloudA , _WeatherCloudB , _WeatherSkyA.x , _WeatherSkyB.x , m );

    float  around = 6.2831853 * about;
    float  turn   = atan2( at.y , at.x ) / 6.2831853 + .5;
    // torn by the brush , and slowly boiling ( whole times round , so there's no seam )
    float4 n = WEATHER_NOISE( float3( turn * floor( around / 2600.0 ) , y / 1900.0 , seed * .17 + _WeatherTime * .0015 ) );
    float4 t = WEATHER_NOISE( float3( turn * floor( around / 720.0 ) , y / 420.0 , seed * .29 ) );
    float2 q = float2( turn + ( ( n.x - .5 ) * 520.0 + ( t.x - .5 ) * 170.0 ) / around , y + ( n.y - .5 ) * 420.0 + ( t.y - .5 ) * 120.0 );

    float2 side = float2( -at.y , at.x ) / about;
    float2 sun  = normalize( float2( dot( _WeatherSun.xz , side ) , abs( _WeatherSun.y ) + .25 ) );

    float4 a = WeatherHeapRow( q , around , 2300.0 , 1000.0 , cover , seed , seed , sun );
    float4 b_ = WeatherHeapRow( q , around , 1250.0 , 620.0 , cover , seed , seed + 3.0 , sun );
    float4 c = WeatherHeapRow( q , around , 700.0 , 240.0 , cover , seed , seed + 6.0 , sun );
    float4 best = c.x > 0.0 ? c : b_.x > 0.0 ? b_ : a;
    best.w = max( max( a.w , b_.w ) , c.w );
    if ( best.x <= 0.0 ) return float4( 0.0 , 0.0 , 0.0 , 0.0 );

    // flat tones , darker down at the bottom , and a loose flat edge under it
    float  bottom = y + ( t.z - .5 ) * 130.0 + ( n.z - .5 ) * 90.0;
    float  tone   = best.y + ( t.w - .5 ) * .3 - .34 * ( 1.0 - smoothstep( 40.0 , 620.0 , bottom ) );
    tone = floor( saturate( tone ) * 5.0 + .35 ) / 5.0;
    float3 dark = lit * lit * float3( .5 , .54 , .72 );
    float3 col  = lerp( dark , lit * 1.22 + .04 , saturate( tone * 1.15 ) );
    float  mu   = saturate( dot( rd , _WeatherSun ) );
    col += _WeatherSunColor * lit * ( pow( mu , 6.0 ) * .3 + ( 1.0 - saturate( best.z * 7.0 ) ) * pow( mu , 3.0 ) * .5 ) * ( 1.0 - cover * .6 );
    if ( _WeatherFlash > .001 ) col += WeatherFlashColor() * lit * ( .16 + 2.4 * exp( -distance( p.xz , _WeatherFlashAt.xz ) / 3500.0 ) );
    // further off they go to the color of the light down there
    col = lerp( col , lit * .95 , 1.0 - exp( -reach / 42000.0 ) );

    float alpha = saturate( best.w * 40.0 * saturate( 9000.0 / reach + .3 ) ) * smoothstep( -70.0 , -20.0 , bottom );
    return float4( col , alpha );
}

// where this ray meets them ( curved , so they come down to the horizon and stop ) . x < 0 : it doesn't
float2 WeatherCeilingAt( float3 ro , float3 rd , out float away )
{
    float up = _WeatherCeiling - ro.y;
    float y  = up > 0.0 ? rd.y : -rd.y;
    away      = y > -.015 ? abs( up ) / ( max( y , 0.0 ) + .075 ) : -1.0;
    return ro.xz + rd.xz * away;
}

// rgb the colour , a how much of the sky it covers
float4 WeatherCeilingClouds( float3 ro , float3 rd )
{
    float  away;
    float2 at = WeatherCeilingAt( ro , rd , away );
    if ( away < 0.0 ) return float4( 0.0 , 0.0 , 0.0 , 0.0 );

    // when the change comes through it tears them , it isn't a straight edge
    float3 p     = float3( at.x , _WeatherCeiling , at.y );
    float4 tear  = WEATHER_NOISE( float3( at.x / 3100.0 , .15 , at.y / 3100.0 ) );
    float  m     = MainTaskAt( p + ( tear.xyz - .5 ) * float3( 3400.0 , 0.0 , 3400.0 ) );
    float  cover = lerp( _WeatherSkyA.x , _WeatherSkyB.x , m );
    if ( cover <= .002 ) return float4( 0.0 , 0.0 , 0.0 , 0.0 );
    float3 lit = WeatherMixColor( _WeatherCloudA , _WeatherCloudB , _WeatherSkyA.x , _WeatherSkyB.x , m );

    // along the wind and across it : the strokes are pulled out that way
    float2 q     = at + _WeatherAirMove.xz * .6;
    float2 along = normalize( _WeatherWind.xz + float2( .01 , 0.0 ) );
    q = float2( dot( q , along ) , dot( q , float2( -along.y , along.x ) ) );

    // low down , where it's edge on , the heaps have it ( unless it's too thick to see that far )
    float low = abs( rd.y ) + ( tear.x - .5 ) * .16 + ( tear.y - .5 ) * .1;
    cover *= lerp( 1.0 , smoothstep( .17 , .34 , low ) , WeatherHeapsShow() );
    if ( cover <= .002 ) return float4( 0.0 , 0.0 , 0.0 , 0.0 );

    // torn edges
    float4 n = WEATHER_NOISE( float3( q.x / 2300.0 , .3 , q.y / 900.0 ) );
    float4 t = WEATHER_NOISE( float3( q.x / 520.0 , .7 , q.y / 190.0 ) );
    float2 w = ( n.xy - .5 ) * 1.5 + ( t.xy - .5 ) * .46;

    float3 big   = WeatherStrokeLayer( q / float2( 1500.0 , 520.0 ) + w , cover , 3.0 );
    float3 small = WeatherStrokeLayer( q / float2( 620.0 , 190.0 ) + w * 1.7 , cover * .9 , 11.0 );

    float  tone  = lerp( big.y , small.y , small.x * .75 );
    float  a     = max( big.x , small.x );

    // five flat tones , darker underneath the thick of it , brighter toward the sun
    float  sun   = saturate( dot( rd , _WeatherSun ) );
    tone = floor( ( tone * .75 + n.z * .5 ) * 5.0 ) / 5.0;
    float3 dark  = lit * lit * float3( .42 , .47 , .62 );
    float3 col   = lerp( dark , lit , saturate( tone * 1.15 + .08 ) );
    col += _WeatherSunColor * lit * ( pow( sun , 6.0 ) * .35 + pow( sun , 60.0 ) * .5 ) * ( 1.0 - cover * .7 );
    // lightning , inside some of them
    if ( _WeatherFlash > .001 ) {
        float near_ = exp( -distance( at , _WeatherFlashAt.xz ) / 1100.0 );
        col += WeatherFlashColor() * lit * ( .16 + 3.4 * near_ ) * ( .25 + 1.1 * smoothstep( .35 , .7 , n.w * .6 + t.z * .4 ) );
    }
    // a bit of light through the thin torn edges
    float edge = ( 1.0 - saturate( big.z * 9.0 ) ) * big.x * ( 1.0 - small.x );
    col += lit * edge * .22;

    // the last of them go down into the haze
    a *= saturate( away * 3.0 / 400.0 ) * lerp( 1.0 , smoothstep( 9200.0 , 4200.0 , away ) , .85 );
    return float4( col * _WeatherLight , a );
}

// all of them , the furthest first
float4 WeatherClouds( float3 ro , float3 rd )
{
    float4 all_ = float4( 0.0 , 0.0 , 0.0 , 0.0 );
    float  show = WeatherHeapsShow();
    if ( show > .001 && rd.y < .6 && rd.y > -.3 ) {
        for ( int i = 0; i < 4; i++ ) {
            float  k = float( i );
            float4 h = WeatherHeaps( ro , rd , i == 0 ? 34000.0 : i == 1 ? 20000.0 : i == 2 ? 12000.0 : 7000.0 , 17.0 + k * 9.0 );
            h.a *= show;
            all_ = float4( lerp( all_.rgb * all_.a , h.rgb , h.a ) , 1.0 - ( 1.0 - all_.a ) * ( 1.0 - h.a ) );
            all_.rgb /= max( all_.a , .0001 );
        }
        all_.rgb *= _WeatherLight;
    }
    float4 c = WeatherCeilingClouds( ro , rd );
    float  a = 1.0 - ( 1.0 - all_.a ) * ( 1.0 - c.a );
    return float4( lerp( all_.rgb * all_.a , c.rgb , c.a ) / max( a , .0001 ) , a );
}

// how much the clouds shade this bit of land
float WeatherShade( float3 p )
{
    float4 sky = WeatherSkyAt( p );
    if ( sky.y <= 0.0 ) return 1.0;
    float  up = max( _WeatherCeiling - p.y , 0.0 ) / max( _WeatherSun.y , .25 );
    float2 q  = ( p + _WeatherSun * up ).xz + _WeatherAirMove.xz * .6;
    float  n  = WEATHER_NOISE( float3( q.x / 2300.0 , .3 , q.y / 1600.0 ) ).x * .7 + WEATHER_NOISE( float3( q.x / 700.0 , .6 , q.y / 500.0 ) ).y * .3;
    float  in_ = smoothstep( -.06 , .1 , sky.x * 1.12 - n * .92 - .03 );
    return 1.0 - sky.y * in_ * step( p.y , _WeatherCeiling );
}


/*
    The air : haze , curtains of rain , walls of sand , fog
*/

// how much there is in it here , per metre . light : how light or dark a lump this is
float WeatherAirDensity( float3 p , out float light )
{
    float4 sky  = WeatherSkyAt( p );
    float4 fall = WeatherFallAt( p );
    light = .5;
    float d = sky.z;
    if ( d <= 0.0 && fall.w <= 0.0 ) return 0.0;

    float3 q = p + _WeatherAirMove;

    if ( fall.z > .001 ) {
        // sand : big billows rolling along the ground , with streaks blown off them
        float4 a = WEATHER_NOISE( q / float3( 620.0 , 420.0 , 620.0 ) );
        float4 b = WEATHER_NOISE( q / float3( 170.0 , 110.0 , 170.0 ) + a.y * .35 );
        float  h = max( p.y - _WeatherGround , 0.0 );
        float  billow = a.x * .62 + b.x * .38;
        float  top    = 70.0 + 330.0 * a.x * a.x * 1.6;
        float  s = smoothstep( .34 , .66 , billow ) * 2.1 + .22;
        s *= lerp( 1.0 , .12 , smoothstep( top * .5 , top * 1.5 , h ) );
        d = lerp( d , d * s , fall.z );
        light = lerp( light , saturate( billow * 1.5 - .28 + h / 900.0 ) , fall.z );
    }

    if ( fall.x + fall.y > .001 ) {
        // curtains : they hang the way it's falling
        float  k = saturate( fall.x + fall.y * .7 );
        float2 r = q.xz + _WeatherLean.xz * p.y;
        float4 a = WEATHER_NOISE( float3( r.x / 900.0 , .5 , r.y / 900.0 ) );
        float4 b = WEATHER_NOISE( float3( r.x / 160.0 , p.y / 2600.0 , r.y / 160.0 ) );
        float  c = smoothstep( .38 , .72 , a.x * .65 + b.x * .35 );
        d *= lerp( 1.0 , .22 + 2.6 * c * c , k );
        light = lerp( light , .1 + .8 * c + ( b.y - .5 ) * .7 , k );
    }

    // it's thickest down where you are , so you can see up to the clouds
    d *= lerp( 1.0 , .1 + .9 * exp( -max( p.y - _WeatherCam.y , 0.0 ) / 130.0 ) , saturate( sky.x * 1.5 ) );

    // nothing above the clouds
    d *= 1.0 - smoothstep( _WeatherCeiling - 60.0 , _WeatherCeiling + 120.0 , p.y ) * saturate( sky.x * 3.0 );

    if ( fall.w > .001 ) {
        float4 a = WEATHER_NOISE( q / float3( 420.0 , 260.0 , 420.0 ) );
        float4 b = WEATHER_NOISE( q / float3( 120.0 , 90.0 , 120.0 ) + a.x * .3 );
        float  puff = a.x * .6 + b.x * .4;
        float  split = WeatherSplit( p );
        // thick puffs with thin air between , so there's something to fly past
        d = lerp( d , sky.z * ( .16 + 2.6 * smoothstep( .47 , .66 , puff ) ) * split , fall.w );
        // folds of it , each a flat tone
        float4 c = WEATHER_NOISE( ( q + _WeatherSun * 34.0 ) / float3( 420.0 , 260.0 , 420.0 ) );
        float fold = .5 + ( a.x - c.x ) * 4.2 + ( b.x - .5 ) * .5 + ( split - 1.0 ) * .3 + ( p.y - _WeatherCam.y ) / 500.0;
        fold  = floor( saturate( fold ) * 5.0 + b.y * .9 ) / 5.0;
        light = lerp( light , fold , fall.w );
    }

    return max( d , 0.0 );
}

// a rainbow is where it is because of the angle : 42 degrees round from straight away from the sun ( and a faint one
// the other way round at 51 ) . The halo round the sun in snow is at 22 . So these are , too
float3 WeatherBow( float3 rd )
{
    float  c = degrees( acos( clamp( -dot( rd , _WeatherSun ) , -1.0 , 1.0 ) ) );
    float  x = ( c - 40.2 ) / 2.6;
    float  y = ( 54.2 - c ) / 3.6;
    float3 bow = WeatherSpectrum( x ) * smoothstep( -.12 , .12 , x ) * smoothstep( 1.12 , .88 , x );
    bow += WeatherSpectrum( y ) * smoothstep( -.12 , .12 , y ) * smoothstep( 1.12 , .88 , y ) * .3;
    // and it's a little brighter inside it
    return bow + float3( .06 , .06 , .065 ) * smoothstep( 40.4 , 34.0 , c );
}

float3 WeatherHalo( float3 rd )
{
    float c = degrees( acos( clamp( dot( rd , _WeatherSun ) , -1.0 , 1.0 ) ) );
    float x = ( 24.6 - c ) / 3.0;
    return WeatherSpectrum( x ) * smoothstep( -.3 , .3 , x ) * smoothstep( 2.4 , .7 , x );
}

// how much sun gets to the camera's side of things
float WeatherSunHere()
{
    float s = 1.0 - saturate( WeatherSkyAt( _WeatherCam ).x * 1.03 );
    return s * sqrt( s + .0001 );
}

// lumps go from a deeper version of the colour to it . Fog's shadows go cool
float3 WeatherAirColor( float3 air , float light , float fog )
{
    float3 deep = lerp( air * air * .72 , air * float3( .5 , .46 , .74 ) , fog );
    return lerp( deep , air * lerp( 1.12 , 1.22 , fog ) , light );
}

// along a ray , as far as away , in so many steps . rgb light , a what's left of whatever's behind
float4 WeatherAir( float3 ro , float3 rd , float away , float jitter , int steps )
{
    float  T   = 1.0;
    float3 col = float3( 0.0 , 0.0 , 0.0 );
    float  end = min( away , 3200.0 );
    float  mu  = saturate( dot( rd , _WeatherSun ) );
    float  glow = pow( mu , 5.0 ) * .55 + pow( mu , 40.0 ) * .6;
    float  sun  = WeatherSunHere();
    float3 bow  = WeatherBow( rd ) * _WeatherSunColor;
    float3 halo = WeatherHalo( rd ) * _WeatherSunColor;
    float  t0   = 0.0;

    for ( int i = 0; i < steps; i++ ) {
        float  k  = ( float( i ) + 1.0 ) / float( steps );
        float  t1 = end * k * k;
        float  dt = t1 - t0;
        float3 p  = ro + rd * ( t0 + dt * jitter );
        t0 = t1;

        float light;
        float d = WeatherAirDensity( p , light );
        if ( d <= 0.0 ) continue;

        float  m    = MainTaskAt( p );
        float3 air  = WeatherMixColor( _WeatherAirA , _WeatherAirB , _WeatherSkyA.z , _WeatherSkyB.z , m );
        float4 fall = WeatherFallAt( p );
        float3 c = WeatherAirColor( air , light , fall.w ) * _WeatherLight;
        c += _WeatherSunColor * air * glow * ( .25 + .75 * sun ) * ( 1.0 - saturate( d * 60.0 ) );
        c += ( bow * fall.x * 1.15 + halo * fall.y * .35 ) * sun;

        if ( _WeatherFlash > .001 ) c += WeatherFlashColor() * air * ( .12 + 1.5 * exp( -distance( p , _WeatherFlashAt ) / 420.0 ) ) * ( .5 + light );

        float a = 1.0 - exp( -d * dt );
        col += c * a * T;
        T   *= 1.0 - a;
        if ( T < .01 ) break;
    }

    // what the steps don't reach . The change doesn't sweep over this , it fades : it's all so far off it'd go in a blink
    if ( away > end ) {
        float3 p    = ro + rd * end;
        float  k    = smoothstep( .45 , 1.0 , _MainTaskDone );
        float4 fall = float4( WeatherFallMix( _WeatherFallA.x , _WeatherFallB.x , k ) , 0.0 , 0.0 , lerp( _WeatherFallA.w , _WeatherFallB.w , k ) );
        float  thin = min( away - end , 5000.0 ) * exp( -max( p.y - _WeatherCam.y , 0.0 ) / 700.0 ) * lerp( 1.0 , WeatherSplit( p ) , saturate( fall.w * 2.0 ) );
        float  a    = lerp( 1.0 - exp( -_WeatherSkyA.z * thin ) , 1.0 - exp( -_WeatherSkyB.z * thin ) , k );
        float3 air  = WeatherMixColor( _WeatherAirA , _WeatherAirB , _WeatherSkyA.z , _WeatherSkyB.z , k );
        // ( the lumps , so it isn't one flat color )
        float  light = WEATHER_NOISE( ( p + _WeatherAirMove ) / float3( 5200.0 , 2400.0 , 5200.0 ) ).x;
        col += ( WeatherAirColor( air , light , fall.w ) * _WeatherLight + bow * fall.x * sun ) * a * T;
        T   *= 1.0 - a;
    }
    return float4( col , T );
}


/*
    What's falling : brush strokes . Three boxes of them round the camera , near , further and far
*/

float  _WeatherKind;       // which this is : 0 rain , 1 snow , 2 sand
float3 _WeatherFallVel;    // how it's going , metres a second
float4 _WeatherDrift[ 3 ]; // how far it's fallen , in boxes ( 0 .. 16 ) , for each
float4 _WeatherWrap[ 3 ];  // where the camera is , in boxes . w how big that box is
float  _WeatherSize;       // 1 = as they come
float  _WeatherSmear;      // seconds of movement in a stroke
float  _WeatherPrism;      // how much rainbow
float3 _WeatherPaintLight; // the pale strokes
float3 _WeatherPaintDark;  // the dark ones
float3 _WeatherPaintTint;  // and a few in the island's own colour
float  _WeatherPixel;      // how big a pixel is , one metre away
#ifndef WEATHER_PAINT_TINT
#define WEATHER_PAINT_TINT _WeatherPaintTint
#endif

struct WeatherStroke
{
    float3 head;   // where it is
    float3 tail;   // where it was
    float  width;  // half , metres
    float  alpha;
    float3 seed;
    float  slow;   // 1 a dab , 0 a streak
};

WeatherStroke WeatherFalling( float id )
{
    WeatherStroke s;
    float3 h = WeatherHash3( id + .5 );
    float3 r = WeatherHash3( id * 1.37 + 811.5 );

    // 7 in 20 near , 8 further , 5 far
    float which = frac( id / 20.0 ) * 20.0;
    int   layer = which < 6.5 ? 0 : which < 14.5 ? 1 : 2;
    float box   = _WeatherWrap[ layer ].w;
    float level = float( layer );

    // some fall a bit faster ( in sixteenths , so it's still seamless when the drift goes back round )
    float  quick = 1.0 + floor( r.x * 7.0 ) / 16.0;
    float3 rel   = ( frac( h + _WeatherDrift[ layer ].xyz * quick - _WeatherWrap[ layer ].xyz ) - .5 ) * box;
    float3 vel   = _WeatherFallVel * quick;

    if ( _WeatherKind > .5 && _WeatherKind < 1.5 ) {
        // snow wanders
        float a = _WeatherTime * ( .7 + r.y ) + r.z * 40.0;
        float b = _WeatherTime * ( .5 + r.z ) + r.y * 40.0;
        float w = ( .35 + .5 * r.x ) * ( 1.0 + level );
        rel += float3( sin( a ) , .35 * sin( a * 1.7 ) , cos( b ) ) * w;
        vel += float3( cos( a ) * ( .7 + r.y ) , 0.0 , -sin( b ) * ( .5 + r.z ) ) * w;
    }

    float  dist = length( rel );
    float3 p    = _WeatherCam + rel;

    // in and out at the edge of its box , never all at once . Far ones leave the middle to the near ones
    float a = smoothstep( .5 * box , .34 * box , dist );
    a *= smoothstep( 1.6 + level * box * .06 , 4.2 + level * box * .13 , dist );

    // how much there is here : they come and go one by one
    float4 fall = WeatherFallAt( p );
    float  much = _WeatherKind < .5 ? fall.x : _WeatherKind < 1.5 ? fall.y : fall.z;
    a *= saturate( ( much * 1.12 - r.y ) * 9.0 );

    // not above the clouds it comes from , not under the sea
    if ( _WeatherKind < 1.5 ) a *= smoothstep( _WeatherCeiling + 30.0 , _WeatherCeiling - 40.0 , p.y );
    a *= step( _WeatherSea , p.y );

    // where it was a moment ago , from the camera : at speed they all pull out toward where you're going
    float3 smear = ( vel - _WeatherCamVel * .5 ) * _WeatherSmear; // ( half of it , or it's all speed and no rain )
    float  l     = length( smear );
    float  most  = _WeatherKind < .5 ? 3.4 + level * 1.6 : _WeatherKind < 1.5 ? 1.5 + level * .7 : 6.0 + level * 4.0;
    // slow ones keep the shape of a dab
    float  least = _WeatherKind < .5 ? .5 : _WeatherKind < 1.5 ? .001 : 2.0;
    smear *= clamp( l , least , most ) / max( l , .001 );
    l      = clamp( l , least , most );

    float wide = _WeatherKind < .5 ? .009 + .016 * r.z * r.z : _WeatherKind < 1.5 ? .028 + .05 * r.z * r.z : .05 + .1 * r.z;
    wide *= _WeatherSize * ( 1.0 + level * 1.4 );

    // never thinner than a pixel : fainter instead , or they'd twinkle
    float thin = _WeatherPixel * dist * ( _WeatherKind < 1.5 ? .95 : 1.6 );
    a   *= saturate( wide / max( thin , .00001 ) * .8 + .2 );
    wide = max( wide , thin );

    s.head  = p;
    s.tail  = p - smear;
    s.width = wide;
    s.alpha = a;
    s.seed  = float3( h.x , r.y / max( much * 1.12 , .001 ) , r.z );
    s.slow  = saturate( 1.0 - l / ( wide * 9.0 ) );
    return s;
}

// the corner of its card . x -1 .. 1 across , y 0 the tail .. 1 the head
float3 WeatherStrokeCorner( WeatherStroke s , float2 corner )
{
    float3 along = s.head - s.tail;
    float3 mid   = ( s.head + s.tail ) * .5;
    float3 see   = normalize( mid - _WeatherCam );
    float3 side  = cross( along , see );
    float  l     = length( side );
    // coming straight at you there's no side to it : any will do
    side = l > .0001 ? side / l : normalize( cross( see , float2( 0.0 , 1.0 ).xyx + .001 ) );
    float3 up    = cross( see , side );
    float  wide  = s.width * ( _WeatherKind < .5 ? 2.3 : _WeatherKind < 1.5 ? 1.5 : 3.2 );
    float  half_ = max( length( along - see * dot( along , see ) ) * .5 , 0.0 ) + s.width * 1.3;
    float  flip  = dot( up , along ) < 0.0 ? -1.0 : 1.0;
    return mid + side * corner.x * wide + up * flip * ( corner.y * 2.0 - 1.0 ) * half_;
}

float WeatherBristle( float x , float seed )
{
    return WEATHER_NOISE( float3( x , seed , .37 ) ).x;
}

// one stroke of paint . rgb , a
float4 WeatherPaint( float2 uv , float3 seed , float slow , float3 rd )
{
    float x  = uv.x;
    float y  = uv.y;
    float a  = 0.0;
    float aa = WEATHER_AA( x );

    if ( _WeatherKind < .5 ) {
        // rain : loaded at the head , dry at the tail , and you can see the bristles
        x  *= 2.3;
        aa *= 1.7;
        float body = .16 + .84 * smoothstep( .0 , .85 , y );
        body *= sqrt( saturate( ( 1.0 - y ) * 14.0 ) );
        // a tail thinner than a pixel goes faint , not dotted
        float fine = max( body , min( aa * .75 , .95 ) );
        float rag  = WeatherBristle( y * .55 + seed.x * 9.0 , seed.x ) - .5;
        a = smoothstep( aa , -aa , abs( x + rag * .55 ) - fine ) * body / fine;
        float dry = WeatherBristle( x * .55 + seed.x * 5.0 , y * .16 + seed.z );
        // close enough to see them , the bristles run out toward the tail
        float gap = smoothstep( -.12 , .12 , dry - lerp( .8 , .26 , smoothstep( .0 , .85 , y ) ) );
        a *= lerp( .8 , gap , saturate( 1.3 - aa * 2.0 ) );
        a *= .55 + .4 * dry;
    } else if ( _WeatherKind < 1.5 ) {
        // snow : a dab with a few petals , pulled out into a smear when you're quick
        float2 q   = float2( x * 1.5 , ( y * 2.0 - 1.0 ) * 1.3 );
        float  ang = atan2( q.y , q.x ) + seed.x * 6.283;
        float  r   = .8 + .17 * cos( ang * ( seed.z > .5 ? 6.0 : 5.0 ) ) + .22 * ( WeatherBristle( ang * .12 , seed.x ) - .5 );
        float  dab = smoothstep( aa * 1.5 , -aa * 1.5 , length( q ) - r );
        float  str = smoothstep( aa * 1.5 , -aa * 1.5 , abs( x * 1.5 ) - smoothstep( 0.0 , .7 , y ) * smoothstep( 1.0 , .9 , y ) * .95 );
        str *= smoothstep( .1 , .3 , y + .5 - WeatherBristle( x * .3 + seed.x * 3.0 , y * .2 ) * .9 );
        a = lerp( str , dab , slow );
    } else {
        // sand : long ribbons that wave
        float mid  = sin( y * ( 3.0 + 4.0 * seed.z ) + seed.x * 40.0 + _WeatherTime * 5.0 ) * .52 * ( 1.0 - y * .4 );
        float body = smoothstep( 0.0 , .3 , y ) * smoothstep( 1.0 , .75 , y ) * ( .22 + .2 * seed.x );
        a = smoothstep( aa , -aa , abs( x - mid ) - body );
        float dry = WeatherBristle( ( x - mid ) * .7 + seed.x * 7.0 , y * .1 + seed.z );
        a *= smoothstep( .3 , .5 , dry + .18 );
    }

    // three in four pale , the rest dark , so some of them show whatever they're in front of
    float  which = frac( seed.x * 13.7 + seed.z * 3.1 );
    float  pale  = 1.0 - smoothstep( .38 , .8 , which );
    float3 col   = lerp( _WeatherPaintDark , _WeatherPaintLight , pale );
    col = lerp( col , WEATHER_PAINT_TINT , step( .8 , frac( seed.z * 17.3 + seed.x * 5.1 ) ) * .85 ) * ( .82 + .3 * frac( seed.z * 9.3 ) ) * _WeatherLight;

    // glass : one edge goes red and the other violet
    float3 fringe = WeatherSpectrum( .5 + x * .42 );
    col = lerp( col , col * .45 + fringe * _WeatherLight * .75 , _WeatherPrism * ( .25 + .75 * pale ) * saturate( abs( x ) * 1.3 ) );

    // and the ones at the right angle to the sun carry the rainbow
    float sun = WeatherSunHere();
    if ( _WeatherKind < .5 ) col += WeatherBow( rd ) * _WeatherSunColor * ( .25 + 1.6 * sun ) * _WeatherPrism;
    else if ( _WeatherKind < 1.5 ) col += WeatherHalo( rd ) * _WeatherSunColor * ( .2 + .9 * sun ) * _WeatherPrism * step( .55 , seed.z );
    // lightning catches all of them
    col += WeatherFlashColor() * ( .35 + .65 * fringe ) * .55;
    // sun coming through it from behind
    col += _WeatherSunColor * _WeatherPaintLight * pow( saturate( dot( rd , _WeatherSun ) ) , 9.0 ) * .7 * sun;

    return float4( col , saturate( a ) );
}


/*
    Lightning : a branch of crystal . It grows down from the clouds , lights everything up , then cracks along its joints
    and the pieces drop , each going its own color . All of it from its number , like the rain
*/

float3 _WeatherBoltTop;    // where it comes out of the clouds
float3 _WeatherBoltSpot;   // what it hits
float4 _WeatherBoltNow;    // how old in seconds , its seed , how thick , 1 for slow and soft

// 28 for the trunk , 12 branches of 6 , 12 twigs of 4
#define WeatherBoltPieces 148.0

struct WeatherBolt
{
    float3 a;
    float3 b;
    float  wide;   // half , metres
    float  born;   // 0 .. 1 , when it's reached
    float3 seed;
};

float2 WeatherZig( float x , float seed )
{
    float  i = floor( x );
    float2 a = WeatherHash32( float2( i , seed ) ).xy;
    float2 b = WeatherHash32( float2( i + 1.0 , seed ) ).xy;
    return lerp( a , b , x - i ) - .5;
}

float3 WeatherBoltTrunk( float t )
{
    float  seed = _WeatherBoltNow.y;
    float  high = distance( _WeatherBoltTop , _WeatherBoltSpot );
    float2 o    = WeatherZig( t * 7.0 , seed ) * .3 + WeatherZig( t * 28.0 , seed + 31.0 ) * .085;
    // ( it has to end up where it's going )
    return lerp( _WeatherBoltTop , _WeatherBoltSpot , t ) + float3( o.x , 0.0 , o.y ) * high * saturate( ( 1.0 - t ) * 6.0 );
}

// which way branch j goes , and where it leaves the trunk
float3 WeatherBoltBranch( float j , float u , out float at , out float size )
{
    float3 h    = WeatherHash32( float2( j * 3.7 + 11.0 , _WeatherBoltNow.y ) );
    float3 g    = WeatherHash32( float2( j * 5.1 + 71.0 , _WeatherBoltNow.y ) );
    float  high = distance( _WeatherBoltTop , _WeatherBoltSpot );
    at   = floor( ( .06 + .72 * ( j + h.x ) / 12.0 ) * 28.0 ) / 28.0;
    size = high * ( .1 + .26 * h.y * h.y ) * ( 1.1 - at * .5 );
    float  a   = h.z * 6.2832;
    float3 way = normalize( float3( cos( a ) , -.35 - 1.1 * g.x , sin( a ) ) );
    float2 o   = WeatherZig( u * 6.0 , j * 13.0 + _WeatherBoltNow.y ) * .34 * saturate( u * 6.0 );
    return WeatherBoltTrunk( at ) + ( way * u + float3( o.x , o.y * .6 , o.y ) ) * size;
}

WeatherBolt WeatherBoltPiece( float id )
{
    WeatherBolt p;
    float  high = distance( _WeatherBoltTop , _WeatherBoltSpot );
    float  thick = ( 1.4 + min( high , 850.0 ) * .0042 ) * _WeatherBoltNow.z;
    float  at;
    float  size;
    p.seed = WeatherHash32( float2( id , _WeatherBoltNow.y + 5.0 ) );

    if ( id < 27.5 ) {
        float t = id / 28.0;
        p.a     = WeatherBoltTrunk( t );
        p.b     = WeatherBoltTrunk( t + 1.0 / 28.0 );
        p.wide  = thick * lerp( 1.0 , .62 , t );
        p.born  = t;
    } else if ( id < 99.5 ) {
        float k = id - 28.0;
        float j = floor( k / 6.0 );
        float u = ( k - j * 6.0 ) / 6.0;
        p.a     = WeatherBoltBranch( j , u , at , size );
        p.b     = WeatherBoltBranch( j , u + 1.0 / 6.0 , at , size );
        p.wide  = thick * .52 * ( 1.0 - u * .72 );
        p.born  = at + u * .45;
    } else {
        // twigs off the branches
        float  k = id - 100.0;
        float  j = floor( k / 4.0 );
        float  u = ( k - j * 4.0 ) / 4.0;
        float3 h = WeatherHash32( float2( j * 9.3 + 3.0 , _WeatherBoltNow.y ) );
        float3 from = WeatherBoltBranch( j , .3333333 + .3333333 * step( .5 , h.x ) , at , size );
        float  a   = h.y * 6.2832;
        float3 way = normalize( float3( cos( a ) , -.2 - h.z , sin( a ) ) ) * size * .34;
        float2 o   = WeatherZig( u * 4.0 , j * 7.0 + 400.0 + _WeatherBoltNow.y ) * .5 * saturate( u * 4.0 );
        float2 q   = WeatherZig( u * 4.0 + 1.0 , j * 7.0 + 400.0 + _WeatherBoltNow.y ) * .5;
        p.a     = from + way * u + float3( o.x , 0.0 , o.y ) * size * .3;
        p.b     = from + way * ( u + .25 ) + float3( q.x , 0.0 , q.y ) * size * .3;
        p.wide  = thick * .27 * ( 1.0 - u * .6 );
        p.born  = at + .3 + u * .3;
    }
    // fat ones and thin ones , like a chain of crystals
    p.wide *= .62 + .85 * p.seed.y * p.seed.y;
    return p;
}

// the corner of its card , and what the paint needs . x -1 .. 1 across , y 0 the top .. 1 the bottom .
// how : x how hot , y how much is left , z how broken , w how wide the crystal is in the card
float3 WeatherBoltCorner( WeatherBolt p , float2 corner , out float4 how )
{
    float soft = _WeatherBoltNow.w;
    float age  = _WeatherBoltNow.x;
    float grow = lerp( .11 , .7 , soft );
    float here = age - p.born * grow;
    float hot  = exp( -max( here , 0.0 ) * lerp( 3.6 , 2.2 , soft ) ) * smoothstep( 0.0 , .03 , here ) * lerp( 1.0 , .55 , soft );
    // it cracks from the bottom up
    float crack  = max( age - .34 - ( 1.0 - p.born ) * .3 - p.seed.x * .25 , 0.0 );
    float broken = saturate( crack * 5.0 );

    float3 a   = p.a;
    float3 b   = p.b;
    float3 mid = ( a + b ) * .5;
    // the pieces shrink back from the joints , turn a bit , and drop
    float  left = lerp( 1.06 , .42 + .3 * p.seed.y , broken );
    float3 along = ( b - a ) * .5 * left;
    float  spin  = ( p.seed.z - .5 ) * crack * 2.4;
    along += cross( along , float3( 0.0 , 0.0 , 1.0 ) ) * spin;
    mid.y -= crack * crack * ( 26.0 + 30.0 * p.seed.y );
    mid.xz += _WeatherWind.xz * crack * .5;

    float dist = distance( mid , _WeatherCam );
    float wide = max( p.wide * ( 1.0 + .7 * broken ) , _WeatherPixel * dist * 1.1 );
    how = float4( hot , step( 0.0 , here ) * saturate( ( 1.25 + p.seed.x * .5 - crack ) * 2.2 ) * saturate( p.wide / wide * 1.5 ) , broken , 1.0 / 7.0 );

    float3 see  = normalize( mid - _WeatherCam );
    float3 side = cross( along , see );
    side = side / max( length( side ) , .0001 );
    float  ends = wide * 5.0; // ( room for the glow )
    float3 dir  = along / max( length( along ) , .0001 );
    return mid + side * corner.x * wide * 7.0 + ( along + dir * ends ) * ( corner.y * 2.0 - 1.0 );
}

// long : half its length in crystal widths . rgb already times its a , so the glow can just add
float4 WeatherBoltPaint( float2 uv , float long_ , float3 seed , float4 how )
{
    float x  = uv.x * 7.0;
    float y  = ( uv.y * 2.0 - 1.0 ) * ( long_ + 5.0 );
    float aa = max( WEATHER_AA( uv.x ) * 7.0 , .06 );

    // a crystal : straight sides , pointed ends once it's on its own
    float slim = .8 + 1.8 * how.z; // ( how long the point is )
    float tip  = max( abs( y ) - long_ + slim * .5 , 0.0 ) / slim;
    float edge = abs( x ) - ( 1.0 - tip );
    float body = smoothstep( aa , -aa , edge );

    // two faces and a ridge down it , each flat
    float  ridge = ( seed.y - .5 ) * .9 + y / max( long_ , .1 ) * ( seed.z - .5 ) * .5;
    float  face  = smoothstep( -aa , aa , x - ridge );
    float3 hue   = WeatherSpectrum( frac( seed.x * 3.7 + y / max( long_ , 1.0 ) * .06 ) );
    float3 cold  = lerp( hue * .5 , hue * 1.1 + .35 , face );
    // hot , the light comes out of it split : red down one side , violet down the other , white only down the ridge
    float3 split = WeatherSpectrum( saturate( .5 + ( x - ridge ) * .46 ) );
    float  core  = smoothstep( .75 , .1 , abs( x - ridge ) );
    float3 hot   = lerp( split * ( 1.15 + .5 * face ) + hue * .12 , float3( 2.3 , 2.3 , 2.45 ) , core );
    float  heat  = saturate( how.x * 1.5 );
    float3 col   = lerp( cold * max( _WeatherLight , float3( .35 , .35 , .4 ) ) , hot , heat );

    // round it , the air glows
    float  away = max( length( float2( x , max( abs( y ) - long_ , 0.0 ) ) ) - .6 , 0.0 );
    float3 glow = lerp( WeatherSpectrum( .5 + clamp( x * .16 , -.45 , .45 ) ) , float3( .5 , .5 , 1.0 ) , .45 ) * exp( -away * .8 ) * how.x * .5 * saturate( 1.0 - abs( uv.x ) ) * saturate( ( 1.0 - abs( uv.y * 2.0 - 1.0 ) ) * 4.0 );

    float a = body * how.y;
    return float4( col * a + glow * how.y , a );
}

// how much of it gets through the air to you ( always some , it's lightning )
float WeatherBoltThrough( float dist )
{
    float d = WeatherSkyAt( _WeatherCam ).z;
    return lerp( .3 , 1.0 , exp( -d * dist * .5 ) );
}


/*
    Where rain lands : a ring opening on the sea , or a flick up off the land
*/

// which , and how old . xz where from the camera , y how old ( 0 .. 1 ) , w its number this time round
float4 WeatherLanding( float id , float around )
{
    float3 h    = WeatherHash3( id + 4021.5 );
    float  time = _WeatherTime / ( .34 + .22 * h.z ) + h.y * 17.0;
    float  turn = floor( time );
    float3 g    = WeatherHash3( id * 3.1 + frac( turn * .01373 ) * 977.0 );
    // spread over the land , not stuck to the camera
    float2 base = floor( _WeatherCam.xz / around );
    float2 rel  = frac( g.xy - _WeatherCam.xz / around ) - .5;
    return float4( rel.x * around , time - turn , rel.y * around , g.z );
}

float4 WeatherSplashPaint( float2 uv , float age , float seed , float sea )
{
    float a;
    if ( sea > .5 ) {
        float r   = length( uv );
        float rag = WeatherBristle( atan2( uv.y , uv.x ) * .3 + seed * 9.0 , seed );
        // a couple of loose curls of the brush , thick in one place and gone in the next
        float at  = .18 + .62 * sqrt( age ) + ( rag - .5 ) * .34;
        float fat = max( rag * 1.5 - .5 - age * .3 , 0.0 ) * .15;
        a = smoothstep( fat + .03 , fat , abs( r - at ) ) * step( .02 , fat ) * .75;
        a = max( a , smoothstep( .15 , .06 , r + ( rag - .5 ) * .1 ) * step( age , .22 ) );
    } else {
        // three little flicks
        float2 q = float2( uv.x , uv.y * .5 + .5 );
        a = 0.0;
        for ( int i = 0; i < 3; i++ ) {
            float  k = float( i ) - 1.0;
            float2 c = float2( k * ( .25 + .5 * age ) , .12 + ( .75 - .2 * abs( k ) ) * age * ( 1.55 - age ) );
            float2 d = q - c;
            d = float2( d.x + d.y * k * .5 , d.y );
            a = max( a , smoothstep( .15 , .07 , length( d * float2( 1.7 , .8 ) ) + age * .05 ) );
        }
    }
    float3 col = _WeatherPaintLight * _WeatherLight * 1.05;
    return float4( col , a * ( 1.0 - age * age ) );
}

#endif
