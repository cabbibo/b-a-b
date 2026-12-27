Shader "PostProcessing/Clouds"
{
    /*
     * Volumetric clouds you can fly through ( CloudsEffect ). After Schneider's Horizon Zero Dawn cloudscapes ( 2015 ) and
     * the Nubis work after it :
     *
     *  density  : a Perlin-Worley base shape ( CloudShape r ) dilated by worley fbm ( gba ) , shaped over height by the cloud
     *             type ( stratus -> cumulus ) , cut back by the coverage , then eaten at its edges by the detail worley
     *             ( inverted at the bottoms , for wisps ) . Coverage drifts over the map so it isn't the same cloud everywhere.
     *             A second , low , flat layer ( the fog layer ) for the fog-like banks you fly over / through.
     *  marching : from the camera , not from the bottom of the layer , so it works from inside a cloud. Cheap ( base shape
     *             only ) big steps until it hits something , one step back , full detail until it's been empty a while ,
     *             then cheap again. Stops at the scene's depth , at the layer's edge , or once you can't see through.
     *             Steps grow with distance and start a different fraction in each frame. Fades in over the first few metres so flying through isn't a white screen.
     *  light    : 6 samples in a cone toward the sun + one far one ( distant clouds' shadows ) , Beer's law over that , a
     *             dual lobe Henyey-Greenstein ( silver lining ) , 3 octaves of multiple scattering ( Wrenninge ) , the powder
     *             effect ( dark edges facing you away from the sun ) and an ambient that brightens with height.
     *
     *  pass 0 : the clouds , into a smaller buffer : rgb = light scattered toward the camera , a = what's left of the scene
     *  pass 1 : over the scene ( scene * a + rgb )
     *  pass 2 : temporal ( like Horizon's ) : last frame's clouds reprojected and blended in , so the per-frame
     *           offsets average out smooth instead of chunking as you move
     */

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    sampler2D _CloudTex;
    UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );


    float4x4 _CloudCamToWorld; // ( rotation only : the rays never go through the camera's world position , for precision )
    float4   _CloudFrustum;    // projection m00 , m11 , m02 , m12
    float3   _CloudCamPos;
    float3   _CloudCamForward;

    // the authored clouds ( AuthoredCloudRenderer ) are in the scene already , so these have to go round them : how far off
    // they are , and what they look like . On is 0 unless there's one in view , and then none of this does anything
    float     _AuthoredCloudsOn;
    sampler2D _AuthoredCloudDist;
    sampler2D _AuthoredCloudTex;

    #include "Assets/Resources/postProcessing/CloudsCommon.cginc"


    // temporal : this frame's march , its distance , last frame's result , and where the camera was
    sampler2D _CloudCurrent;
    float4    _CloudCurrent_TexelSize;
    sampler2D _CloudDepth;
    sampler2D _CloudHistory;
    float4x4  _CloudPrevVP;     // ( last frame's , rotation only )
    float3    _CloudCamDelta;   // where the camera is from where it was
    float     _CloudHistoryValid;
    float     _CloudHistoryBlend;
    float     _CloudFrame;

    struct CloudOut
    {
        float4 col : SV_Target0; // rgb scattered , a what's left of the scene
        float  dist : SV_Target1; // where the clouds in this pixel are ( for finding them again next frame )
    };

    CloudOut Out( float4 col , float dist )
    {
        CloudOut o;
        o.col  = col;
        o.dist = dist;
        return o;
    }

    float3 CameraRay( float2 uv )
    {
        float2 ndc  = uv * 2 - 1;
        float3 view = float3( ( ndc.x + _CloudFrustum.z ) / _CloudFrustum.x , ( ndc.y + _CloudFrustum.w ) / _CloudFrustum.y , -1 );
        return normalize( mul( ( float3x3 )_CloudCamToWorld , view ) );
    }

    struct AttributesDefault
    {
        float3 vertex : POSITION;
    };

    struct VaryingsDefault
    {
        float4 vertex : SV_POSITION;
        float2 texcoord : TEXCOORD0;
    };

    VaryingsDefault VertDefault( AttributesDefault v )
    {
        VaryingsDefault o;
        o.vertex   = float4( v.vertex.xy , 0.0 , 1.0 );
        o.texcoord = ( v.vertex.xy + 1.0 ) * 0.5;

        #if UNITY_UV_STARTS_AT_TOP
        o.texcoord = o.texcoord * float2( 1.0 , -1.0 ) + float2( 0.0 , 1.0 );
        #endif

        return o;
    }



    // interleaved gradient noise , to hide the steps
    float IGN( float2 px )
    {
        return frac( 52.9829189 * frac( dot( px , float2( .06711056 , .00583715 ) ) ) );
    }


    CloudOut FragClouds( VaryingsDefault v )
    {
        float3 ro = _CloudCamPos;
        float3 rd = CameraRay( v.texcoord );

        // where the scene is
        float rawDepth  = SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture , v.texcoord );
        float sceneDist = Linear01Depth( rawDepth ) > .999 ? 1e9 : LinearEyeDepth( rawDepth ) / max( dot( rd , _CloudCamForward ) , 1e-4 );

        // the slab the layers are in
        float bottom = _CloudBottom;
        float top    = _CloudTop;
        if ( _CloudFogLayer > .5 ) {
            bottom = min( bottom , _CloudFogBottom );
            top    = max( top , _CloudFogTop );
        }

        float tMin , tMax;
        if ( abs( rd.y ) < 1e-5 ) {
            if ( ro.y < bottom || ro.y > top ) return Out( float4( 0 , 0 , 0 , 1 ) , 1e5 );
            tMin = 0;
            tMax = 1e9;
        } else {
            float t0 = ( bottom - ro.y ) / rd.y;
            float t1 = ( top - ro.y ) / rd.y;
            tMin = max( 0 , min( t0 , t1 ) );
            tMax = max( t0 , t1 );
        }
        float slabExit = tMax;
        tMax = min( tMax , min( sceneDist , _CloudMaxDistance ) );

        float  authoredDist = 1e9;
        float4 authored     = float4( 0 , 0 , 0 , 1 );
        if ( _AuthoredCloudsOn > .5 ) {
            authoredDist = tex2Dlod( _AuthoredCloudDist , float4( v.texcoord , 0 , 0 ) ).r;
            authored     = tex2Dlod( _AuthoredCloudTex , float4( v.texcoord , 0 , 0 ) );
            if ( authored.a < .01 ) {
                tMax      = min( tMax , authoredDist ); // can't see past it
                sceneDist = min( sceneDist , authoredDist );
            }
        }
        float  frontT         = -1; // what they were at when they got to it
        float3 frontScattered = 0;

        float  cosTheta  = dot( rd , _CloudSunDir );
        float  T         = 1;
        float3 scattered = 0;

        // smooth steps , growing with distance , starting a different fraction of a step in each frame : the
        // temporal pass averages those together , so the steps don't show and nothing pops as you move
        float lodDistance = _CloudStepSize * _CloudSteps / 8;
        float jitter      = IGN( v.vertex.xy + 5.588238 * _CloudFrame ) * _CloudJitter;
        float t           = tMin + _CloudStepSize * ( 1 + tMin / lodDistance ) * jitter;

        bool  cheap     = true;
        int   empties   = 0;
        float lastEmpty = -1; // the last place known empty , for finding a cloud's edge exactly
        float firstStep = 1;  // the step in from an edge : a different fraction per pixel and frame ( the noise temporal smooths )
        int   steps   = (int)_CloudSteps;
        float distSum = 0 , distWeight = 0;

        for ( int i = 0; i < steps; i++ ) {
            if ( t >= tMax ) break;

            if ( frontT < 0 && t >= authoredDist ) {
                frontT         = T;
                frontScattered = scattered;
            }

            // never so long a thin layer ( the fog ) gets only a sample or two through its thickness
            float  y      = ro.y + rd.y * t;
            float  layerH = _CloudFogLayer > .5 && y < _CloudFogTop + ( _CloudBottom - _CloudFogTop ) * .5 ? _CloudFogTop - _CloudFogBottom : _CloudTop - _CloudBottom;
            float  dt     = min( _CloudStepSize * ( 1 + t / lodDistance ) , layerH / 6 / max( abs( rd.y ) , 1e-3 ) );
            // near detail : finer steps close to you , easing back to normal by the near detail distance
            dt /= lerp( max( 1 , _CloudNearDetail ) , 1 , saturate( t / max( _CloudNearDetailDistance , 1 ) ) );
            float3 p      = ro + rd * t;
            float  spacing = dt;

            if ( cheap ) {
                if ( Density( p , false ) > 0 ) {
                    cheap = false;
                    t     = max( tMin , t - dt ); // one back , so the edge isn't missed
                } else {
                    lastEmpty = t;
                    t += dt * 2;
                }
                continue;
            }

            float dens = Density( p , true );

            // just went in : find the edge exactly between here and the last empty sample , and carry on from it .
            // otherwise the edge lands on whichever step hit it , and the steps move with the camera : bands , and shaking
            if ( dens > 0 && lastEmpty >= 0 ) {
                float a = lastEmpty , b = t;
                for ( int r = 0; r < 6; r++ ) {
                    float m = ( a + b ) * .5;
                    if ( Density( ro + rd * m , true ) > 0 ) b = m; else a = m;
                }
                t    = b;
                p    = ro + rd * t;
                dens = Density( p , true );

                // the edge stays exact , but the steps on from it start a random way in : otherwise every pixel steps
                // through the cloud at the same depths from its edge , and those show as bands
                firstStep = lerp( 1 , max( frac( jitter + .5 ) , .05 ) , saturate( _CloudJitter ) );
            }
            lastEmpty = dens > 0 ? -1 : t;

            float seg = dt * firstStep;
            firstStep = 1;

            if ( dens > 0 ) {
                empties = 0;

                if ( _CloudNearFade > 0 ) dens *= saturate( t / _CloudNearFade );                       // ( optional ) you can see while inside
                dens *= 1 - saturate( ( t - _CloudMaxDistance * .6 ) / ( _CloudMaxDistance * .4 ) );   // out at the far edge

                float  sigma = dens * _CloudDensity;
                float  od    = LightMarch( p , T < .3 );
                float3 light = CloudLight( p , rd , dens , od , cosTheta , max( spacing , 10 ) );

                float trans = exp( -sigma * seg );
                scattered += T * light * ( 1 - trans );
                distSum    += t * T * ( 1 - trans );
                distWeight += T * ( 1 - trans );
                T *= trans;

                if ( T < .01 ) {
                    T = 0;
                    break;
                }
            } else if ( ++empties > 6 ) {
                cheap   = true;
                empties = 0;
            }

            t += seg;
        }

        if ( frontT < 0 ) {
            frontT         = T;
            frontScattered = scattered;
        }

        /*
         * the distant clouds : the same clouds , out past Max Distance to Distant Distance , in the sky only. A skybox
         * of them : a few even samples of the base shape , and one sample toward the sun for the light. They fade in
         * just as the near ones fade out
         */
        if ( _CloudDistant > .5 && sceneDist > 1e8 && T > .01 ) {
            float ds = max( tMin , _CloudMaxDistance * .6 );
            float de = min( slabExit , _CloudDistantDistance );
            int   n  = (int)_CloudDistantSteps;

            if ( de > ds && n > 0 ) {
                float dt = ( de - ds ) / n;

                for ( int k = 0; k < 64; k++ ) {
                    if ( k >= n ) break;

                    float  t    = ds + ( k + jitter ) * dt;
                    float3 p    = ro + rd * t;
                    float  dens = Density( p , false );
                    if ( dens <= 0 ) continue;

                    dens *= saturate( ( t - _CloudMaxDistance * .6 ) / ( _CloudMaxDistance * .4 ) );            // in as the near go
                    dens *= 1 - saturate( ( t - _CloudDistantDistance * .6 ) / ( _CloudDistantDistance * .4 ) ); // out at the far edge

                    float  ls    = _CloudLightStepSize * 6;
                    float  od    = Density( p + _CloudSunDir * ls , false ) * ls * _CloudDensity;
                    float3 light = CloudLight( p , rd , dens , od , cosTheta , max( dt * .1 , 50 ) );

                    float trans = exp( -dens * _CloudDensity * dt );
                    scattered += T * light * ( 1 - trans );
                    distSum    += t * T * ( 1 - trans );
                    distWeight += T * ( 1 - trans );
                    T *= trans;
                    if ( T < .01 ) break;
                }
            }
        }

        // the ones past an authored cloud are seen through it , and it isn't dimmed by them ( the scene * T will , so put that back )
        if ( authoredDist < 1e8 ) {
            float backT = T / max( frontT , 1e-4 );
            scattered = frontScattered + ( scattered - frontScattered ) * authored.a + frontT * authored.rgb * ( 1 - backT );
        }

        return Out( float4( scattered , T ) , distWeight > 1e-4 ? distSum / distWeight : 1e5 );
    }

    /*
     * temporal : last frame's clouds , found again where they were ( by this pixel's cloud distance and last frame's
     * camera ) , kept to within what this frame's neighbours could be ( so nothing smears ) , blended with this frame
     */
    float4 FragTemporal( VaryingsDefault v ) : SV_Target
    {
        float4 cur = tex2D( _CloudCurrent , v.texcoord );
        if ( _CloudHistoryValid < .5 ) return cur;

        float4 lo = cur , hi = cur;
        for ( int y = -1; y <= 1; y++ )
        for ( int x = -1; x <= 1; x++ ) {
            float4 c = tex2D( _CloudCurrent , v.texcoord + float2( x , y ) * _CloudCurrent_TexelSize.xy );
            lo = min( lo , c );
            hi = max( hi , c );
        }

        float  dist  = tex2D( _CloudDepth , v.texcoord ).r;
        float3 rel   = _CloudCamDelta + CameraRay( v.texcoord ) * dist; // ( from last frame's camera , never in big world numbers )
        float4 prev  = mul( _CloudPrevVP , float4( rel , 1 ) );
        float2 puv   = prev.xy / prev.w * .5 + .5;
        if ( prev.w <= 0 || any( puv < 0 ) || any( puv > 1 ) ) return cur;

        float4 history = clamp( tex2D( _CloudHistory , puv ) , lo , hi );
        return lerp( cur , history , _CloudHistoryBlend );
    }

    float4 FragComposite( VaryingsDefault v ) : SV_Target
    {
        float4 scene  = tex2D( _MainTex , v.texcoord );
        float4 clouds = tex2D( _CloudTex , v.texcoord );
        return float4( scene.rgb * clouds.a + clouds.rgb , scene.a );
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragClouds
            #pragma target 4.5
            ENDCG
        }

        Pass // 1
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            ENDCG
        }

        Pass // 2
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragTemporal
            #pragma target 4.5
            ENDCG
        }
    }
}
