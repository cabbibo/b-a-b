Shader "Islands/Mountain/Skybox"
{

    Properties
    {


        _MainTex("_MainTex", 2D) = "white" {}
        _MapScale("MapScale", float) = 1
        _Fade("_Fade", float) = 1
        _CubeMap("_CubeMap" ,Cube) = "white" {}
        _CubeMap2("_CubeMap2" ,Cube) = "white" {}

        [Header(Clouds)]
        [Toggle] _SkyClouds("Clouds ( the post's , carried on out into the sky )", float) = 1
        _SkyCloudDistance("Cloud Distance", float) = 60000
        _SkyCloudSteps("Cloud Steps", Range(4,128)) = 40
        _SkyCloudSunGlow("Sun Glow", float) = 1
        _SkyCloudSunGlowPower("Sun Glow Tightness", float) = 8
        _SkyCloudSunGlowColor("Sun Glow Color", Color) = (1,.8,.75,1)

    }


    SubShader
    {

        // Draw ourselves after all opaque geometry
        Tags
        {
            "Queue" = "Geometry+100"
        }

        // Grab the screen behind the object into _BackgroundTexture
        GrabPass
        {
            // "_BackgroundTexture"
        }

        Cull Off


        Pass
        {
            CGPROGRAM
            #pragma target 4.5

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            float4 _BaseColor;
            float4 _SampleColor;
            int    _NumSteps;
            float  _Opaqueness;
            float  _ColorMultiplier;
            float  _RefractionBackgroundSampleExtraStep;
            float  _IndexOfRefraction;

            float  _ReflectionSharpness;
            float  _ReflectionMultiplier;
            float4 _ReflectionColor;

            sampler2D _SampleTexture;
            float     _SampleSize;

            sampler2D   _AudioMap;
            samplerCUBE _CubeMap;
            samplerCUBE _CubeMap2;

            float3 _LightDir;

            //A simple input struct for our pixel shader step containing a position.
            struct varyings
            {
                float4 pos : SV_POSITION;
                float3 nor : NORMAL;
                float3 ro : TEXCOORD1;
                float3 rd : TEXCOORD2;
                float3 eye : TEXCOORD3;
                float3 localPos : TEXCOORD4;
                float3 worldNor : TEXCOORD5;
                float3 lightDir : TEXCOORD6;
                float4 grabPos : TEXCOORD7;
                float3 unrefracted : TEXCOORD8;
            };


            sampler2D _BackgroundTexture;


            struct appdata
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
            };

            //Our vertex function simply fetches a point from the buffer corresponding to the vertex index
            //which we transform with the view-projection matrix before passing to the pixel program.
            varyings vert( appdata vertex )
            {



                varyings o;
                float4   p = vertex.position;
                float3   n = vertex.normal; //_NormBuffer[id/3];

                float3 worldPos = mul( unity_ObjectToWorld , float4( p.xyz , 1.0f ) ).xyz;
                o.pos           = UnityObjectToClipPos( float4( p.xyz , 1.0f ) );
                o.nor           = n; //normalize(mul (unity_ObjectToWorld, float4(n.xyz,0.0f)));; 
                o.ro            = p; //worldPos.xyz;
                o.rd            = mul( unity_ObjectToWorld , vertex.position ).xyz - _WorldSpaceCameraPos;
                o.rd            = p; //mul( unity_ObjectToWorld , vertex.position ).xyz - _WorldSpaceCameraPos;

                o.localPos = p.xyz;




                return o;

            }


            float3 hsv( float h , float s , float v )
            {
                return lerp( float3( 1.0 , 1 , 1 ) , clamp( ( abs( frac(
      h + float3( 3.0 , 2.0 , 1.0 ) / 3.0 ) * 6.0 - 3.0 ) - 1.0 ) , 0.0 , 1.0 ) , s ) * v;
            }


            float     _MapScale;
            float     _Fade;
            sampler2D _MainTex;
            #include "Assets/Resources/Shaders/Chunks/noise.cginc"
            #include "Assets/Resources/Shaders/Chunks/generic_desaturate.cginc"

            #include "UnityLightingCommon.cginc"
            #include "Assets/Resources/postProcessing/CloudsCommon.cginc"

            float  _SkyClouds;
            float  _SkyCloudDistance;
            float  _SkyCloudSteps;
            float  _SkyCloudSunGlow;
            float  _SkyCloudSunGlowPower;
            float4 _SkyCloudSunGlowColor;
            float  _CloudsOn; // ( PostParameters : are the clouds on )

            /*
             * the clouds as a background : the same clouds as the post effect ( CloudsCommon , with CloudsEffect's
             * settings ) from where the post's fade out , on to Cloud Distance . Steps spread wider further out ,
             * the shape's read blurrier with distance so it doesn't sparkle , and each cloud's edge is found exactly so
             * it doesn't slide as you move . Brighter around the sun . rgb = the clouds' light , a = how much sky is left
             */
            float4 SkyClouds( float3 rd )
            {
                float3 ro = _WorldSpaceCameraPos;
                float  ry = abs( rd.y ) < 1e-4 ? 1e-4 : rd.y;
                float  t0 = ( _CloudBottom - ro.y ) / ry;
                float  t1 = ( _CloudTop - ro.y ) / ry;
                float  ts = max( max( 0 , min( t0 , t1 ) ) , _CloudMaxDistance * .6 );
                float  te = min( max( t0 , t1 ) , _SkyCloudDistance );

                float  cosTheta = dot( rd , _CloudSunDir );
                float  sun      = saturate( cosTheta );
                float3 glow     = _SkyCloudSunGlowColor.rgb * _SkyCloudSunGlow * ( pow( sun , _SkyCloudSunGlowPower ) + 2 * pow( sun , _SkyCloudSunGlowPower * 20 ) );

                float  T     = 1;
                float3 col   = 0;
                float  lastT = -1;
                int    n     = clamp( ( int )_SkyCloudSteps , 4 , 128 );

                for ( int k = 0; k < 128; k++ ) {
                    if ( k >= n || te <= ts ) break;

                    float f0 = ( float )k / n;
                    float f1 = ( float )( k + 1 ) / n;
                    float t  = lerp( ts , te , f0 * f0 );
                    float dt = lerp( ts , te , f1 * f1 ) - t;

                    // blurrier the further : about what a pixel covers out there
                    CloudLod = max( 0 , log2( t * .0015 * 128 / _CloudShapeScale ) );

                    float3 p    = ro + rd * t;
                    float  dens = Density( p , false );

                    // just went in : the edge exactly
                    if ( dens > 0 && lastT >= 0 ) {
                        float a = lastT , b = t;
                        for ( int r = 0; r < 5; r++ ) {
                            float m = ( a + b ) * .5;
                            if ( Density( ro + rd * m , false ) > 0 ) b = m; else a = m;
                        }
                        t    = b;
                        p    = ro + rd * t;
                        dens = Density( p , false );
                    }
                    lastT = dens > 0 ? -1 : t;
                    if ( dens <= 0 ) continue;

                    dens *= saturate( ( t - _CloudMaxDistance * .6 ) / ( _CloudMaxDistance * .4 ) );        // in as the post's go
                    dens *= 1 - saturate( ( t - _SkyCloudDistance * .7 ) / ( _SkyCloudDistance * .3 ) );    // out at the far edge

                    float  ls    = _CloudLightStepSize * 6;
                    float  od    = Density( p + _CloudSunDir * ls , false ) * ls * _CloudDensity;
                    float3 light = CloudLight( p , rd , dens , od , cosTheta , max( dt * .05 , 50 ) );

                    float trans = exp( -dens * _CloudDensity * dt );
                    col += T * light * ( 1 - trans );
                    T   *= trans;
                    if ( T < .01 ) break;
                }

                CloudLod = 0;

                // clouds toward the sun light up , and a softer halo through the sky between them
                col += glow * ( ( 1 - T ) + T * .3 );
                return float4( col , T );
            }

            float2 GetXYCoordsInPlane( float3 p1 , float3 v1 , float3 up )
            {

                float  distance       = dot( p1 , v1 );
                float3 projectedPoint = p1 - distance * v1;

                float3 right = normalize( cross( v1 , up ) );
                float  x     = dot( projectedPoint , right );
                float  y     = dot( projectedPoint , cross( right , v1 ) );

                return float2( x , y );
            }


            float4x4 rotationMatrix( float3 axis , float angle )
            {
                axis     = normalize( axis );
                float s  = sin( angle );
                float c  = cos( angle );
                float oc = 1.0 - c;

                return float4x4( oc * axis.x * axis.x + c , oc * axis.x * axis.y - axis.z * s , oc * axis.z * axis.x + axis.y * s , 0.0 ,
        oc * axis.x * axis.y + axis.z * s , oc * axis.y * axis.y + c , oc * axis.y * axis.z - axis.x * s , 0.0 ,
        oc * axis.z * axis.x - axis.y * s , oc * axis.y * axis.z + axis.x * s , oc * axis.z * axis.z + c , 0.0 ,
        0.0 , 0.0 , 0.0 , 1.0 );
            }

            float _DayNess;
            float _NightNess;

            //Pixel function returns a solid color for each point.
            float4 frag( varyings v ) : COLOR
            {
                float3 col = 0; //hsv( float(v.face) * .3 , 1,1);

                float3 bf = normalize( abs( v.rd ) );
                bf /= dot( bf , (float3)1 );

                float scale = 20;

                float3 rd = normalize( v.rd );

                float3 m = dot( _WorldSpaceLightPos0.xyz , rd );

                float2 tx = rd.zy * _MapScale;
                float2 ty = rd.xz * _MapScale;
                float2 tz = rd.xy * _MapScale;

                float n = noise( v.rd * .0002 ) + .4 * noise( v.rd * .0006 ) + .1 * noise( v.rd * .001 ); //* .3 + noise(v.rd * .0001) * .6 + noise(v.rd * .0003);


                half4 cx = tex2D( _MainTex , tx ) * bf.x;
                half4 cy = tex2D( _MainTex , ty ) * bf.y;
                half4 cz = tex2D( _MainTex , tz ) * bf.z;
                col      = ( cx + cy + cz ).xyz;
                //col *= 10;

                float sunCol = pow( saturate( m ) , 1000 ) * 20;
                //col = hsv(col.x * .2 + sunCol + dot( _WorldSpaceLightPos0.xyz , float3(0,-1,0)), 0, saturate(col.x * 5- 5*saturate(sunCol)));
                //col += hsv(dot( _WorldSpaceLightPos0.xyz , float3(0,-1,0)),1,saturate(sunCol) ) * 11.8;

                ///col *= tex2D(_AudioMap,n * .1);

                col *= _Fade;
                col = saturate( col );

                float3 starCol = col;

                float a = atan2( rd.x , rd.z );

                float v1 = rd.y + ( .1 * sin( a * 10 + _Time.x + sin( a * 3 + _Time.y ) * .1 ) + .1 * sin( a * 20 + 12.3 + _Time.x * .3 + sin( a * 44 + _Time.y ) * .1 ) ) * .1;; //- .01*sin( _Time.y + sin(rd.x * 20 + _Time.y))- .01*sin( _Time.y  +1321+ sin(rd.y * 15 + sin( _Time.y) * 10 + _Time.y));

                col /= ( .1 + 10 * abs( v1 ) );

                // rd.y = v1;


                // col = (col *.9 + 0) *texCUBE( _CubeMap , rd );
                // col += texCUBE( _CubeMap , rd ).b *.1* v1*v1*v1 * float3(1,.8,.6);
                // rd.y = abs(rd.y);
                col = pow( texCUBE( _CubeMap , float3( rd.x , v1 , rd.y + rd.z * .3 ) ).r , 1 ) * 3; //pow(texCUBE( _CubeMap , rd ).b ,10) * 100;
                // col /= (.03 + 1 *abs(v1));

                col = saturate( col ) * 20;
                // col *= col * col * col * col; 

                // col.xyz += starCol;

                col *= pow( texCUBE( _CubeMap , rd ) , 1 ) * 10; //pow(texCUBE( _CubeMap , rd ).b ,10) * 100;

                col *= _Fade;


                col          = 0;
                float3 tmpRD = rd;
                for ( int i = 0; i < 3; i++ )
                {
                    float3 fPos = _WorldSpaceCameraPos * .1 + v.ro * 100 + tmpRD * i * 10.1f;

                    fPos = mul( rotationMatrix( float3( 0 , 1 , 0 ) , 1 * noise( _Time.y * .04 + fPos * .01 * float3( 1 , 1 , 1 ) ) ) , float4( fPos , 1 ) ).xyz;


                    float v = pow( noise( ( fPos + float3( 0 , _Time.y * 10 , 0 ) ) * .3 * float3( .8 , .2 , 1 ) ) , 2 ); //sin( fPos.x *100 + _Time.x) * .1 + sin( fPos.y *100 + _Time.y) * .1 + sin( fPos.z *100 + _Time.z) * .1;
                    v += noise( fPos * .03 + float3( 0 , _Time.y * .1 , 0 ) ) * 2;
                    //v= floor(v* 2) / 2;
                    v /= 5;

                    tmpRD.y += v * .1;
                    float3 tMap = float3( .5 , 1 - 2 * abs( tmpRD.y ) , 1 - abs( tmpRD.y ) ); // pow( texCUBE( _CubeMap , fPos ) ,1) * 2;

                    if ( i == 0 )
                    {
                        col += float3( v , .2 , .2 ) * ( v + .1 ) * tMap;
                    }
                    else if ( i == 1 )
                    {
                        col += float3( .2 , v , .2 ) * ( v + .1 ) * tMap;;
                    }
                    else if ( i == 2 )
                    {
                        col += float3( .2 , .2 , v ) * ( v + .1 ) * tMap;;
                    }



                }

                //  col = floor(col * 5) / 5;

                col *= pow( saturate( 1 - abs( rd.y + noise( v.ro - float3( 0 , _Time.y * .12 , 0 ) ) - noise( v.ro * 2 + float3( 0 , _Time.y * .1 , 0 ) ) ) ) , 1 );
                col *= length( col ) * length( col ) * 10;


                /// SUN

                for ( int i = 0; i < 3; i++ )
                {
                    float3 fPos = _WorldSpaceCameraPos * .1 + v.ro * 100 + rd * i * 30.1f;
                    col += .5 * float3( 1 , float( i ) * .2 + .4 , .2 ) * pow( noise( fPos * .1 ) , 2 ) * 10 * pow( saturate( dot( _LightDir , -normalize( rd ) ) ) , 101 );
                    col += .2 * float3( 1 , .6 - float( i ) * .2 , .2 ) * pow( noise( fPos * .4 ) , 2 ) * 10 * pow( saturate( dot( _LightDir , -normalize( rd ) ) ) , 101 );


                    float2 xy = GetXYCoordsInPlane( _WorldSpaceCameraPos * .1 + v.ro * 400 + rd * i * 100.1f , _LightDir , float3( 0 , 1 , 0 ) );

                    float ang = atan2( xy.y , xy.x );

                    col += .2 * float3( 1 , float( i ) * .2 + .4 , .2 ) * noise( ang * 10 + float3( 0 , _Time.y * ( i - 1.5 ) * .4 , 0 ) ) * pow( saturate( dot( -_LightDir , rd ) ) , 10 ) * 1; //length(xy) * .01;//length(xy) * .1;//1 / length( xy );// * .0001;


                }


                col *= col;
                col *= _Fade;

                float offset = tex2D( _MainTex , float2( rd.y * .1 , ( atan2( rd.x , rd.z ) + 3.14 ) / 6.28 ) * 10 );
                offset += tex2D( _MainTex , float2( rd.y * .1 , ( atan2( rd.x , rd.z ) + 3.14 ) / 6.28 ) * 20 ) * .8;
                offset += tex2D( _MainTex , float2( rd.y * .1 , ( atan2( rd.x , rd.z ) + 3.14 ) / 6.28 ) * 30 ) * .4;

                // offset += tex2D( _MainTex , float2( rd.y , atan2( rd.x , rd.z ) / 6.28 ) * .2 );
                //offset += tex2D( _MainTex , float2( rd.y , atan2( rd.x , rd.z ) / 6.28 ) * 1.3 );

                float3 cubeCol  = texCUBE( _CubeMap , rd + float3( offset * .1 , 0 , offset * .1 ) ).xyz;
                float3 cubeCol2 = texCUBE( _CubeMap2 , rd + float3( offset * .1 , 0 , offset * .1 ) ).xyz;


                col = 10 * pow( cubeCol , 2 ) * ( saturate( pow( saturate( rd.y ) , 2 ) ) + .1 ); //* 1;
                col = col * saturate( _DayNess * 10 ) + 3 * pow( cubeCol2 , 1 ) * saturate( _NightNess * 10 );
                col = generic_desaturate( col , 0.1 );
                //  col            = offset;
                col = lerp( col * ( offset + 1 ) , col , rd.y * rd.y );

                float lightMatch = dot( normalize( rd ) , _WorldSpaceLightPos0 );
                lightMatch       = ( lightMatch + 1 ) / 2;
                lightMatch *= .5;
                lightMatch += .5;

                col = col * ( ( _LightColor0 * lightMatch ) + ( 1 - lightMatch ) );
                /* if ( lightMatch > .98 )
                 {
                     col = _LightColor0;
                 }*/





                for ( int i = 0; i < 3; i++ )
                {
                    float3 fPos = _WorldSpaceCameraPos * .1 + v.ro * 100 + rd * i * 30.1f;
                    col += .5 * _LightColor0.xyz * float3( 1 , float( i ) * .2 + .8 , 1 ) * pow( noise( fPos * .1 ) , 1 ) * 10 * pow( saturate( dot( _LightDir , -normalize( rd ) ) ) , 101 );
                    col += .2 * _LightColor0.xyz * float3( 1 , 1 , 1 - float( i ) * .2 ) * pow( noise( fPos * .4 ) , 1 ) * 10 * pow( saturate( dot( _LightDir , -normalize( rd ) ) ) , 101 );


                    float2 xy = GetXYCoordsInPlane( _WorldSpaceCameraPos * .1 + v.ro * 400 + rd * i * 100.1f , _LightDir , float3( 0 , 1 , 0 ) );

                    float ang = atan2( xy.y , xy.x );

                    //col += .2 * float3( 1 , float( i ) * .2 + .4 , .2 ) * noise( ang * 10 + float3( 0 , _Time.y * ( i - 1.5 ) * .4 , 0 ) ) * pow( saturate( dot( -_LightDir , rd ) ) , 10 ) * 1; //length(xy) * .01;//length(xy) * .1;//1 / length( xy );// * .0001;


                }


                col.xyz *= float3( 2 , 1.4 , 1.4 );
                col = saturate( col ); // / .8;

                // the clouds , over the sky
                if ( _SkyClouds > .5 && _CloudsOn > .5 ) {
                    float4 clouds = SkyClouds( rd );
                    col = col * clouds.a + clouds.rgb;
                }

                //col = float3( v.ro.x , v.ro.y * 1 , .3 ); // normalize( rd ) * .5; // + .5;


                //col *= 10;
                //col = saturate( col );


                //col = pow( texCUBE( _CubeMap , rd ).xyz , 1 );

                //col += pow( dot( -_LightDir,rd) ,100)* 10;


                //col += pow( dot( _LightDir, -normalize(rd)),30);
                // col *= .5;
                // col += .5;
                // = sin(atan2( rd.x , rd.z) * 10) * .1;
                return float4( col.xyz , 1 ); //saturate(float4(col,3*length(col) ));




            }
            ENDCG

        }
    }

    Fallback Off


}