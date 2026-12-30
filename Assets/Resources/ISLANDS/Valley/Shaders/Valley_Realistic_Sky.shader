Shader "Islands/Valley/Realistic Sky"
{
    /*
     * A real atmosphere : sunlight scattered by air ( blue ) and haze ( white , glowing round the sun ) , with ozone ,
     * marched through a planet's atmosphere . So the color all comes from where the sun is : blue at noon , paler at the
     * horizon , orange and red as it sets , then dark . Over that the sun , high thin cirrus , and at night the moon and stars .
     *
     * From SunManager : _SunDirection ( the moon's at night ) , _SunColor , _DayNess and _NightNess
     */
    Properties
    {
        _Fade("_Fade", float) = 1
        _Exposure("Exposure", Range(0,4)) = 1
        _Tint("Tint", Color) = (1,1,1,1)
        _SunColorAmount("How much the light's color tints it", Range(0,1)) = .25

        [Header(Air)]
        _Air("Air ( the blue )", Range(0,4)) = 1
        _Haze("Haze ( the white , round the sun and at the horizon )", Range(0,10)) = .5
        _Ozone("Ozone ( bluer dusk )", Range(0,4)) = 1
        _GroundColor("Under The Horizon", Color) = (.25,.3,.35,1)

        [Header(Sun and Moon)]
        _SunSize("Sun Size ( 1 is real )", Range(0,10)) = 2
        _SunBrightness("Sun Brightness", Range(0,20)) = 6
        _MoonSize("Moon Size ( 1 is real )", Range(0,10)) = 3
        _MoonBrightness("Moon Brightness", Range(0,4)) = 1

        [Header(Cirrus)]
        _Cirrus("Amount", Range(0,1)) = .45
        _CirrusOpacity("Opacity", Range(0,1)) = .6
        _CirrusSize("Size ( km )", Range(1,60)) = 14
        _CirrusSpeed("Speed", Range(0,10)) = 1

        [Header(Paint)]
        [NoScaleOffset] _PainterlyLightMap("Painterly Map", 2D) = "gray" {}
        _Strokes("Stroke Strength", Range(0,1)) = .6
        _StrokeSmear("Smear The Colors Along Them", Range(0,1)) = .5
        _StrokeSize("Stroke Size", Range(.1,4)) = 1.2
        _StrokeParallax("Parallax ( how much they slide as you fly )", Range(0,4)) = 1

        [Header(Night)]
        _NightBrightness("Night Sky Brightness", Range(0,4)) = 1
        _Stars("Stars", Range(0,4)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float  _Fade , _Exposure , _SunColorAmount;
            float4 _Tint , _GroundColor;
            float  _Air , _Haze , _Ozone;
            float  _SunSize , _SunBrightness , _MoonSize , _MoonBrightness;
            float  _Cirrus , _CirrusOpacity , _CirrusSize , _CirrusSpeed;
            float  _NightBrightness , _Stars;
            float  _Strokes , _StrokeSmear , _StrokeSize , _StrokeParallax;
            sampler2D _PainterlyLightMap;

            float3 _SunDirection;
            float4 _SunColor;
            float  _DayNess , _NightNess;

            struct varyings
            {
                float4 pos : SV_POSITION;
                float3 rd : TEXCOORD0;
            };

            varyings vert( float4 vertex : POSITION )
            {
                varyings o;
                o.pos = UnityObjectToClipPos( vertex );
                o.rd  = vertex.xyz; // ( the sky's mesh is around the middle , here and in SkyboxUpdater's cubemap )
                return o;
            }

            // in km
            static const float PlanetR = 6371;
            static const float AirTop  = 6471;
            static const float EyeR    = 6371.3;

            static const float3 AirScatter  = float3( .0058 , .0135 , .0331 );
            static const float  HazeScatter = .004;
            static const float3 OzoneAbsorb = float3( .00065 , .00188 , .000085 );

            // how much air , haze and ozone there is this high up . ( deep in the planet it's huge , so that's its shadow )
            float3 Amounts( float r )
            {
                float h = max( r - PlanetR , -150 );
                return float3( exp( -h / 8 ) * _Air , exp( -h / 1.2 ) * _Haze , saturate( 1 - abs( h - 25 ) / 15 ) * _Ozone );
            }

            float3 Through( float3 amounts )
            {
                return exp( -min( AirScatter * amounts.x + HazeScatter * 1.1 * amounts.y + OzoneAbsorb * amounts.z , 80 ) );
            }

            float ExitDistance( float3 p , float3 d , float r )
            {
                float b = dot( p , d );
                return -b + sqrt( max( b * b - dot( p , p ) + r * r , 0 ) );
            }

            // what's left of the sun's light at p
            float3 SunThrough( float3 p , float3 sun )
            {
                const int n = 8;
                float  far = ExitDistance( p , sun , AirTop );
                float3 sum = 0;

                for ( int i = 0; i < n; i++ ) {
                    float f0 = ( float )i / n;
                    float f1 = ( i + 1.0 ) / n;
                    float t0 = far * f0 * f0;
                    float t1 = far * f1 * f1;
                    sum += Amounts( length( p + sun * ( t0 + t1 ) * .5 ) ) * ( t1 - t0 );
                }

                return Through( sum );
            }

            float HazePhase( float c , float g )
            {
                return .0796 * ( 1 - g * g ) / pow( max( 1 + g * g - 2 * g * c , 1e-4 ) , 1.5 );
            }

            // the light scattered toward us . through : what's left of anything behind it
            float3 Atmosphere( float3 rd , float3 sun , out float3 through )
            {
                const int n = 20;
                float3 eye   = float3( 0 , EyeR , 0 );
                float  far   = ExitDistance( eye , rd , AirTop );
                float  c     = dot( rd , sun );
                float  airP  = .0597 * ( 1 + c * c );
                float  hazeP = HazePhase( c , .78 );
                float3 sum   = 0;
                float3 light = 0;

                for ( int i = 0; i < n; i++ ) {
                    float  f0 = ( float )i / n;
                    float  f1 = ( i + 1.0 ) / n;
                    float  t0 = far * f0 * f0;
                    float  dt = far * f1 * f1 - t0;
                    float3 p  = eye + rd * ( t0 + dt * .5 );
                    float3 a  = Amounts( length( p ) ) * dt;

                    float3 seen = Through( sum + a * .5 ) * SunThrough( p , sun );
                    sum += a;

                    // ( + a bit from every way , for light that's bounced more than once )
                    light += seen * ( AirScatter * a.x * ( airP + .03 ) + HazeScatter * a.y * ( hazeP + .03 ) );
                }

                through = Through( sum );
                return light * 20;
            }

            float Hash( float2 p )
            {
                float3 q = frac( p.xyx * .1031 );
                q += dot( q , q.yzx + 33.33 );
                return frac( ( q.x + q.y ) * q.z );
            }

            float3 Hash3( float3 p )
            {
                p = frac( p * float3( .1031 , .1030 , .0973 ) );
                p += dot( p , p.yxz + 33.33 );
                return frac( ( p.xxy + p.yxx ) * p.zyx );
            }

            float Noise( float2 p )
            {
                float2 i = floor( p );
                float2 f = p - i;
                f = f * f * ( 3 - 2 * f );
                return lerp( lerp( Hash( i ) , Hash( i + float2( 1 , 0 ) ) , f.x ) , lerp( Hash( i + float2( 0 , 1 ) ) , Hash( i + 1 ) , f.x ) , f.y );
            }

            float Fbm( float2 p )
            {
                float v = 0 , a = .5;
                for ( int i = 0; i < 5; i++ ) {
                    v += a * Noise( p );
                    p = mul( float2x2( .8 , -.6 , .6 , .8 ) , p ) * 2.07 + 17.3;
                    a *= .5;
                }
                return v;
            }

            // ice blown out into streaks , 9 km up
            float CirrusAt( float3 rd , out float dist )
            {
                dist = ExitDistance( float3( 0 , EyeR , 0 ) , rd , PlanetR + 9 );
                float2 p = rd.xz * dist / max( _CirrusSize , .1 ) + _Time.y * _CirrusSpeed * .002 * float2( 1 , .3 );
                p = mul( float2x2( .86 , .5 , -.5 , .86 ) , p );

                float2 bend    = float2( Fbm( p * .6 + 3.1 ) , Fbm( p * .6 + 47.7 ) ) - .5;
                float  patches = Fbm( p * .35 + bend + 11 );
                float  streaks = Fbm( ( p + bend * 1.6 ) * float2( 1 , 4.5 ) );

                float d = smoothstep( 1.08 - _Cirrus , 1.6 - _Cirrus , patches * .8 + streaks * .6 );
                return d * smoothstep( 0 , .12 , rd.y ); // too squashed to look like anything right at the horizon
            }

            float3 StarsAt( float3 rd )
            {
                float3 col = 0;

                // small ones , then fewer bigger ones
                for ( int i = 0; i < 2; i++ ) {
                    float3 p    = rd * ( i == 0 ? 170 : 70 );
                    float3 cell = floor( p );
                    float3 h    = Hash3( cell + i * 71 );
                    float  d    = length( p - cell - .3 - .4 * h );
                    float  b    = pow( frac( h.x * 91.7 + h.y * 13.1 ) , 9 );
                    float  wink = .8 + .2 * sin( _Time.y * ( 1 + h.z * 4 ) + h.x * 60 );
                    col += b * wink * smoothstep( i == 0 ? .16 : .08 , 0 , d ) * lerp( float3( 1 , .8 , .6 ) , float3( .7 , .85 , 1 ) , h.z );
                }

                return col * 2;
            }

            // brush strokes on 3 sheets , each higher up than the last , so they slide over each other as you fly
            void StrokesAt( float3 rd , out float4 strokes[3] , out float4 soft[3] ) // ( soft : blurrier )
            {
                float4 middle = tex2Dlod( _PainterlyLightMap , float4( 0 , 0 , 0 , 12 ) );
                for ( int i = 0; i < 3; i++ ) {
                    float  up   = 1500 * ( 1 + i * .9 );
                    float  size = up * max( _StrokeSize , .01 ) * ( 1 - i * .2 );
                    float2 p    = ( rd.xz / ( rd.y + .25 ) * up + _WorldSpaceCameraPos.xz * _StrokeParallax ) / size + i * 5.3;
                    p += ( float2( Noise( p * 1.3 + 7 ) , Noise( p * 1.3 + 71 ) ) - .5 ) * .5; // bent , so they aren't all in a row
                    float c , s;
                    sincos( .5 + i * .45 , s , c );
                    float2 uv = float2( p.x * c - p.y * s , p.x * s + p.y * c );
                    strokes[i] = tex2D( _PainterlyLightMap , uv ) - middle;
                    soft[i]    = tex2Dbias( _PainterlyLightMap , float4( uv , 0 , 2.5 ) ) - middle;
                }
            }

            float4 frag( varyings v ) : SV_Target
            {
                float3 look = normalize( v.rd );
                float3 sun  = dot( _SunDirection , _SunDirection ) > .01 ? normalize( _SunDirection ) : normalize( _WorldSpaceLightPos0.xyz + float3( 0 , 1e-4 , 0 ) );
                bool   day  = _DayNess > 0 || _NightNess <= 0;

                // under the horizon it's the horizon's , going to the ground's color
                float3 rd = normalize( float3( look.x , max( look.y , .002 ) , look.z ) );

                // every stroke takes its color from a bit away from where it is , so the sky's own colors get smeared into them
                float4 strokes[3] , soft[3];
                StrokesAt( rd , strokes , soft );
                float3 aside = normalize( float3( rd.z , 0 , -rd.x ) + 1e-4 );
                float2 smear = float2( soft[0].g + soft[2].b , soft[1].g + soft[0].b * .5 ) * _StrokeSmear * .25 * saturate( rd.y * 3 + .1 );
                float3 clean = rd;
                rd = rd + aside * smear.x + float3( 0 , 1 , 0 ) * smear.y;
                rd = normalize( float3( rd.x , max( rd.y , .002 ) , rd.z ) );

                float3 through;
                float3 sky     = Atmosphere( rd , sun , through );
                float  c       = dot( look , sun );
                float  above   = smoothstep( -.002 , .002 , look.y );
                float  bright  = day ? 1 : .025 * _NightBrightness; // the moon's the same , just much dimmer
                float3 light   = lerp( 1 , _SunColor.rgb / max( max( _SunColor.r , max( _SunColor.g , _SunColor.b ) ) , .001 ) , _SunColorAmount );
                float3 col     = sky * bright * light;

                // the sky's own glow once the sun's gone
                col += float3( .004 , .008 , .022 ) * _NightBrightness * ( 1 + 1.5 * pow( 1 - rd.y , 4 ) );

                float dark = saturate( 1 - dot( col , float3( .3 , .6 , .1 ) ) * 12 );
                col += StarsAt( clean ) * _Stars * 1.5 * dark * dark * through * above;

                float3 disc = 0;
                if ( day ) {
                    float r    = .00465 * _SunSize;
                    float away = length( look - sun ) / max( r , 1e-5 );
                    float edge = sqrt( saturate( 1 - away * away ) );
                    disc = _SunBrightness * ( .4 + .6 * edge ) * smoothstep( 1 , .92 , away ) * step( 0 , c );
                } else {
                    float  r     = .0045 * _MoonSize;
                    float3 right = normalize( cross( float3( 0 , 1 , .001 ) , sun ) );
                    float2 on    = float2( dot( look , right ) , dot( look , cross( sun , right ) ) ) / max( r , 1e-5 );
                    float  away  = length( on );
                    float  seas  = smoothstep( .35 , .65 , Fbm( on * 1.7 + 5 ) );
                    float  moon  = smoothstep( 1 , .94 , away ) * step( 0 , c );
                    col = lerp( col , col * .2 , moon * above ); // no stars through it
                    disc = _MoonBrightness * lerp( .45 , 1 , seas ) * moon * float3( 1 , .97 , .9 );
                    disc += _MoonBrightness * .04 * exp( -away * .35 ) * step( 0 , c );
                }
                col += disc * through * above;

                // cirrus : lit by the sun up there ( still pink after it's set down here ) and by the sky
                if ( _Cirrus > 0 && _CirrusOpacity > 0 && look.y > 0 ) {
                    float  dist;
                    float  ice  = CirrusAt( rd , dist ) * _CirrusOpacity;
                    float3 lit  = 1.3 * SunThrough( float3( 0 , EyeR , 0 ) + rd * dist , sun ) * ( .55 + 1.2 * HazePhase( c , .7 ) ) * bright * light;
                    float  near = exp( -dist / 90 ); // further ones go into the haze
                    col = lerp( col , lit + col * .55 , saturate( ice ) * near );
                }

                col = lerp( _GroundColor.rgb * col , col , lerp( smoothstep( -.1 , 0 , look.y ) , 1 , above ) );

                // then lighter and darker strokes : the brighter it is the more of them , like the terrain's
                float  lit4   = saturate( dot( 1 - exp( -col * _Exposure ) , float3( .3 , .6 , .1 ) ) ) * 2.99;
                float4 which  = saturate( 1 - abs( lit4 - float4( 0 , 1 , 2 , 3 ) ) );
                float  stroke = dot( strokes[0] , which ) * .5 + dot( strokes[1] , which ) * .3 + dot( strokes[2] , which ) * .2;
                col *= 1 + stroke * _Strokes * float3( .9 , .75 , .5 ) * smoothstep( -.05 , .05 , look.y );

                // eases into white instead of clipping . the sun itself stays brighter than that , for bloom
                col = 1 - exp( -col * _Exposure * .8 );
                col += disc * through * above * ( day ? .5 : 0 );

                return float4( max( col * _Tint.rgb * _Fade , 0 ) , 1 );
            }
            ENDCG
        }
    }

    Fallback Off
}
