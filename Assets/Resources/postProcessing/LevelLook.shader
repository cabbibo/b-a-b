/*
 * How a level looks before and after its main task ( LevelLooks has the settings , MainTask says how far along it is ) .
 * Works on whatever's already been drawn : the color , how far away it is , and which way it faces . Light , color and
 * sky only , nothing that moves through the air ( that's the weather ) . Each level has its own way of being before and
 * after , not one grade with different colors
 */
Shader "Hidden/Custom/LevelLook"
{
    HLSLINCLUDE

    #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"
    #include "Assets/Resources/Shaders/Chunks/MainTask.cginc"
    #include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

    TEXTURE2D_SAMPLER2D( _MainTex , sampler_MainTex );
    TEXTURE2D_SAMPLER2D( _CameraDepthTexture , sampler_CameraDepthTexture );

    float4x4 _InverseProjection;
    float4x4 _CameraToWorld;
    float3   _CameraPos;
    float    _LookSea;      // the sea's height ( -1e9 : no sea ) . It isn't in the depth texture
    float4   _LookBird;     // where the bird is , how far around it is let off
    float    _LookBirdKeep; // how much it's let off
    float3   _LookSun;      // towards the sun

    int    _LookLevel;    // MainTask's levels
    float  _LookBefore;   // how strong each side is
    float  _LookAfter;
    float  _LookEdge;     // and the front of the change
    float  _WeatherFlash; // lightning , right now ( WeatherManager )
    float4 _LookColors[ 8 ];
    float4 _LookNumbers[ 2 ];

    float LookLum( float3 c )
    {
        return dot( c , float3( .3 , .55 , .15 ) );
    }

    float LookHash( float3 p )
    {
        p = frac( p * .3183099 + .1 ) * 17;
        return frac( p.x * p.y * p.z * ( p.x + p.y + p.z ) );
    }

    float LookNoise( float3 x )
    {
        float3 i = floor( x );
        float3 f = frac( x );
        f = f * f * ( 3 - 2 * f );

        return lerp( lerp( lerp( LookHash( i ) , LookHash( i + float3( 1 , 0 , 0 ) ) , f.x ) ,
                           lerp( LookHash( i + float3( 0 , 1 , 0 ) ) , LookHash( i + float3( 1 , 1 , 0 ) ) , f.x ) , f.y ) ,
                     lerp( lerp( LookHash( i + float3( 0 , 0 , 1 ) ) , LookHash( i + float3( 1 , 0 , 1 ) ) , f.x ) ,
                           lerp( LookHash( i + float3( 0 , 1 , 1 ) ) , LookHash( i + float3( 1 , 1 , 1 ) ) , f.x ) , f.y ) , f.z );
    }

    float3 LookWorldPos( float2 uv , float rawDepth )
    {
        // point on the far plane through this pixel , in view space ( looking down -z )
        float4 far = mul( _InverseProjection , float4( uv * 2 - 1 , 1 , 1 ) );
        far.xyz /= far.w;

        float3 viewPos = far.xyz * ( LinearEyeDepth( rawDepth ) / -far.z );
        return mul( _CameraToWorld , float4( viewPos , 1 ) ).xyz;
    }

    // everything a look gets to work with
    struct Seen
    {
        float3 col;  // what the level drew
        float  lum;
        float3 pos;
        float3 dir;  // from the camera
        float3 nor;
        float  dist;
        float  sky;  // 1 on the sky
        float  done; // 0 before , 1 after , here
        float  edge; // 1 on the front of the change
    };


    /*
        Heaven . Before : no light and no distance , snow and sky the same paper , only the darkest rock still shows .
        After : a deep sky , sun on the snow , and rainbow in its shadows
    */

    #define HeavenPaper  _LookColors[ 0 ].rgb
    #define HeavenInk    _LookColors[ 1 ].rgb
    #define HeavenLit    _LookColors[ 2 ].rgb
    #define HeavenShade  _LookColors[ 3 ].rgb
    #define HeavenSky    _LookColors[ 4 ].rgb
    #define HeavenSun    _LookColors[ 5 ].rgb
    #define HeavenVanish _LookNumbers[ 0 ].x
    #define HeavenOpal   _LookNumbers[ 0 ].y
    #define HeavenRays   _LookNumbers[ 0 ].z

    void Heaven( Seen s , out float3 before , out float3 after )
    {
        before = lerp( HeavenPaper , HeavenInk , ( 1 - smoothstep( .02 , .75 , s.lum ) ) * .8 );
        before = lerp( before , HeavenPaper * .94 , 1 - exp( -s.dist / HeavenVanish ) );
        before = lerp( before , HeavenPaper * ( .9 + .08 * LookNoise( s.dir * float3( 5 , 16 , 5 ) ) ) , s.sky );

        float  facing = dot( s.nor , _LookSun );
        float  toSun  = saturate( dot( s.dir , _LookSun ) );
        float3 opal   = zucconi( frac( .18 + .32 * s.nor.x + .25 * s.nor.y + abs( s.pos.y ) * .0009 + .1 * LookNoise( s.pos * .004 ) + 1 ) );
        float  shade  = 1 - smoothstep( -.1 , .6 , facing );

        float3 land = s.col * lerp( HeavenShade , HeavenLit , smoothstep( -.25 , .55 , facing ) );
        land += opal * HeavenOpal * ( .25 + shade ) * smoothstep( .02 , .5 , s.lum );

        // shafts of light around the sun
        float3 side  = normalize( cross( _LookSun , float3( 0 , 1 , .01 ) ) );
        float  angle = atan2( dot( s.dir , side ) , dot( s.dir , cross( side , _LookSun ) ) );
        float  ray   = smoothstep( .45 , .9 , LookNoise( float3( cos( angle ) * 6 , sin( angle ) * 6 , _Time.y * .05 ) ) );

        float3 sky = s.col + HeavenSky * saturate( 1.1 - s.dir.y );
        sky += HeavenSun * pow( toSun , 18 ) * .45 + zucconi( frac( angle * .159 + 1.1 ) ) * ray * pow( toSun , 3 ) * HeavenRays;
        after = lerp( land , sky , s.sky );
    }


    /*
        Temple . Before : night over the whole island , a cold edge on the cliffs , and the little light the bird has
        ( inside , FlameDarkness has its own dark and this steps back ) . After : the light it was keeping , gold
    */

    #define TempleNight    _LookColors[ 0 ].rgb
    #define TempleCold     _LookColors[ 1 ].rgb
    #define TempleLamp     _LookColors[ 2 ].rgb
    #define TempleLit      _LookColors[ 3 ].rgb
    #define TempleShade    _LookColors[ 4 ].rgb
    #define TempleGold     _LookColors[ 5 ].rgb
    #define TempleHorizon  _LookColors[ 6 ].rgb
    #define TempleLampFar  _LookNumbers[ 0 ].x
    #define TempleInside   _LookNumbers[ 0 ].y

    void Temple( Seen s , out float3 before , out float3 after )
    {
        before = s.col * TempleNight + pow( saturate( s.lum ) , 1.6 ) * TempleCold * ( 1 - s.sky );

        float lamp = _LookBird.w > 0 ? exp( -distance( s.pos , _LookBird.xyz ) / max( TempleLampFar , 1 ) ) : 0;
        before += s.col * TempleLamp * lamp * ( .92 + .08 * sin( _Time.y * 9 ) * sin( _Time.y * 5.3 ) ) * ( 1 - s.sky );
        before = lerp( before , s.col , TempleInside );

        after = s.col * lerp( TempleShade , TempleLit , smoothstep( -.1 , .7 , dot( s.nor , _LookSun ) ) );
        after += pow( saturate( s.lum ) , 1.4 ) * TempleGold;
        after = lerp( after , s.col + TempleHorizon * exp( -max( s.dir.y - .05 , 0 ) * 3.2 ) , s.sky );
    }


    /*
        Desert . Before : two flat bruised colors under a copper lid . After : clean light , long gold on the dunes ,
        and gems glinting in the sand
    */

    #define DesertDark    _LookColors[ 0 ].rgb
    #define DesertLight   _LookColors[ 1 ].rgb
    #define DesertCopper  _LookColors[ 2 ].rgb
    #define DesertLid     _LookColors[ 3 ].rgb
    #define DesertWarm    _LookColors[ 4 ].rgb
    #define DesertSkyLow  _LookColors[ 5 ].rgb
    #define DesertSkyHigh _LookColors[ 6 ].rgb
    #define DesertSplit   _LookNumbers[ 0 ].x
    #define DesertGems    _LookNumbers[ 0 ].y
    #define DesertGemSize _LookNumbers[ 0 ].z

    void Desert( Seen s , out float3 before , out float3 after )
    {
        float wobble = .05 * ( LookNoise( s.pos * .5 ) - .5 );
        before = lerp( DesertDark , DesertLight , smoothstep( DesertSplit * .6 , DesertSplit * 1.4 , s.lum + wobble ) );
        float3 lid = lerp( DesertCopper , DesertLid , saturate( s.dir.y * 1.6 ) ) * ( .8 + .4 * LookNoise( s.dir * float3( 2 , 18 , 2 ) ) );
        lid += DesertCopper * smoothstep( .9985 , .9992 , dot( s.dir , _LookSun ) );
        before = lerp( before , lid , s.sky );

        after = s.col * DesertWarm;

        // gems : one in some of the cells of the ground , bigger cells further off so they never shimmer away
        float  cell = max( DesertGemSize , .05 ) * exp2( floor( log2( max( s.dist * .05 , 1 ) ) ) );
        float3 id   = floor( s.pos / cell );
        float  h    = LookHash( id );
        float  at   = length( frac( s.pos / cell ) - .5 );
        float  wink = pow( .5 + .5 * sin( _Time.y * ( 1 + 2 * h ) + h * 90 ) , 12 );
        after += zucconi( frac( h * 9 ) ) * step( .975 , h ) * smoothstep( .4 , 0 , at ) * wink * DesertGems * saturate( s.nor.y * 2 - .6 ) * exp( -s.dist / 900 );

        after = lerp( after , s.col * .5 + lerp( DesertSkyLow , DesertSkyHigh , pow( saturate( s.dir.y * 1.25 ) , .55 ) ) , s.sky );
    }


    /*
        Lighthouse . Before : everything the same wet slate , one lid of cloud over it , and lightning . After : a cloudless
        sky , and gold caught on the water
    */

    #define LighthouseSlate _LookColors[ 0 ].rgb
    #define LighthouseLid   _LookColors[ 1 ].rgb
    #define LighthouseUnder _LookColors[ 2 ].rgb
    #define LighthouseClear _LookColors[ 3 ].rgb
    #define LighthouseLow   _LookColors[ 4 ].rgb
    #define LighthouseHigh  _LookColors[ 5 ].rgb
    #define LighthouseGold  _LookColors[ 6 ].rgb
    #define LighthouseWet   _LookNumbers[ 0 ].x
    #define LighthouseFlash _LookNumbers[ 0 ].y
    #define LighthouseLamp  _LookNumbers[ 0 ].z

    void Lighthouse( Seen s , out float3 before , out float3 after )
    {
        float3 over  = s.dir / ( abs( s.dir.y ) + .35 );
        float  cloud = LookNoise( over * float3( 2.5 , 9 , 2.5 ) + _Time.y * .03 ) * .6 + LookNoise( over * float3( 6 , 20 , 6 ) + _Time.y * .05 ) * .4;
        float3 lid   = lerp( LighthouseLid , LighthouseUnder , smoothstep( .25 , .8 , cloud ) );
        lid = lerp( lid , LighthouseUnder * 1.15 , exp( -max( s.dir.y , 0 ) * 9 ) * .8 );

        // lightning , up in the lid . The weather says when , and lights the rock itself from where it struck ( LightningManager )
        float flash = _WeatherFlash * LighthouseFlash;
        lid *= 1 + flash * 4 * smoothstep( .4 , .8 , cloud );

        // the lamp's out : anything gold loses it too
        float lamp = smoothstep( 1.5 , 3 , s.col.r / ( s.col.b + .01 ) ) * smoothstep( .02 , .1 , s.col.r ) * LighthouseLamp;
        before = pow( saturate( s.lum ) , .8 ) * LighthouseSlate;
        before += pow( saturate( s.lum ) , 2 ) * LighthouseUnder * LighthouseWet * ( .6 + .8 * saturate( s.nor.y ) );
        before = lerp( before , lid , saturate( s.sky + lamp * saturate( s.dir.y * 8 ) ) );

        float water = smoothstep( 1.4 , 2.2 , s.col.b / ( s.col.r + .01 ) ) * ( 1 - s.sky );
        float glint = smoothstep( .6 , .95 , LookNoise( float3( s.pos.x * .22 , _Time.y * .8 , s.pos.z * .22 ) ) * .6
                                           + LookNoise( s.pos * 1.3 + _Time.y ) * .45 ) * smoothstep( .1 , .45 , s.lum );
        after = s.col * LighthouseClear + LighthouseGold * glint * water;
        float3 sky = lerp( LighthouseLow , LighthouseHigh , pow( saturate( s.dir.y ) , .6 ) );
        after = lerp( after , sky * .75 + s.col * .5 , s.sky );
    }


    float4 Frag( VaryingsDefault i ) : SV_Target
    {
        float4 src = SAMPLE_TEXTURE2D( _MainTex , sampler_MainTex , i.texcoord );
        float  raw = SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture , sampler_CameraDepthTexture , i.texcoordStereo );

        Seen s;
        s.col = max( src.rgb , 0 );
        s.lum = LookLum( s.col );
        s.pos = LookWorldPos( i.texcoord , raw );

        // which way it faces , from how the position changes across the pixels next to it
        s.nor = cross( ddy( s.pos ) , ddx( s.pos ) );
        s.nor = dot( s.nor , s.nor ) > 0 ? normalize( s.nor ) : float3( 0 , 1 , 0 );
        if ( dot( s.nor , _CameraPos - s.pos ) < 0 ) s.nor = -s.nor;

        s.dist = distance( s.pos , _CameraPos );
        s.dir  = ( s.pos - _CameraPos ) / max( s.dist , 1e-4 );
        s.sky  = Linear01Depth( raw ) > .999 ? 1 : 0;

        // the sea : see through to the depth texture , so work out where it is
        if ( _CameraPos.y > _LookSea && s.dir.y < -1e-4 ) {
            float toSea = ( _LookSea - _CameraPos.y ) / s.dir.y;

            if ( toSea < s.dist ) {
                s.dist = toSea;
                s.pos  = _CameraPos + s.dir * toSea;
                s.nor  = float3( 0 , 1 , 0 );
                s.sky  = 0;
            }
        }

        // the sky changes as the front gets to about half way across
        float3 where = s.sky > .5 ? _MainTaskWave.xyz + s.dir * max( _MainTaskWave.w , 0 ) * lerp( 1.6 , .2 , smoothstep( .25 , .8 , _MainTaskDone ) ) : s.pos;
        s.done = MainTaskAt( where );
        s.edge = 4 * s.done * ( 1 - s.done );

        float3 before = s.col;
        float3 after  = s.col;

        if ( _LookLevel == 0 )      Heaven( s , before , after );
        else if ( _LookLevel == 1 ) Temple( s , before , after );
        else if ( _LookLevel == 2 ) Desert( s , before , after );
        else if ( _LookLevel == 4 ) Lighthouse( s , before , after );

        before = lerp( s.col , before , _LookBefore );
        after  = lerp( s.col , after , _LookAfter );

        float3 col = lerp( before , after , s.done );
        col += _LookColors[ 7 ].rgb * pow( s.edge , 3 ) * _LookEdge * ( s.col + .15 ) * ( 1 - s.sky );

        // the bird keeps some of its own color , so you never lose it
        float near = _LookBird.w > 0 ? exp( -pow( distance( s.pos , _LookBird.xyz ) / _LookBird.w , 2 ) ) : 0;
        col = lerp( col , s.col , near * _LookBirdKeep * ( 1 - s.sky ) );

        return float4( col , src.a );
    }

    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertDefault
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
