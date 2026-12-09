 Shader "Islands/Ether/NewTruth"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Size ("Size", float) = .01
        _Saturation ("Saturation", float) = .01
        _ColorMap("_ColorMap",2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "AutoLight.cginc"
    #include "UnityLightingCommon.cginc"

    #include "Assets/Resources/Shaders/Chunks/hsv.cginc"
    #include "Assets/Resources/Shaders/Chunks/snoise.cginc"
    #include "Assets/Resources/Shaders/Chunks/triNoise3D.cginc"
    #include "Assets/Resources/Shaders/Chunks/InverseMatrix.cginc"
    #include "Assets/Resources/Shaders/Chunks/generic_desaturate.cginc"
    ENDCG

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry+8"
        }
        Cull Off

        GrabPass
        {
            "_BackgroundTexture1"
        }

        Pass
        {
            Tags
            {
                "LightMode" = "ForwardBase"
            }
            LOD 100
            Cull Off

            // ( marked so Master Darkness leaves it lit : the top stencil bit, the islands' own stencil values are below it )
            Stencil
            {
                Ref 128
                WriteMask 128
                Comp Always
                Pass Replace
            }

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct Particle
            {
                float3 pos;
                float3 vel;
                float3 nor;
                float3 tan;
                float2 uv;
                float2 debug;
            };

            StructuredBuffer<Particle> _FormBuffer;

            float _Size;
            float _Saturation;
            float _NewTruthAlignAttempt; // ( global )
            float _NewTruthAlignScale;   // ( global : how big they are once aligned, 1 = as usual )
            float4 _NewTruthWhite; // ( global : letting go of the final crystal, seconds to white, seconds back, how white )

            sampler2D _ColorMap;

            struct varyings
            {
                float4 pos : SV_POSITION;
                float3 nor : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 eye : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float  id : TEXCOORD4;
                float3 localCam : TEXCOORD7;
                float3 localPos : TEXCOORD5;
                float3 localRD : TEXCOORD6;
                float2 debug :TEXCOORD8;
                float2 truth : TEXCOORD9; // ( how white it's flashed, how grey : 0 once it's let go of the final crystal )
            };

            /*  float4x4 WorldMatrix(
                  float3 position ,
                  float3 direction ,
                  float3 up ,
                  float3 scale
              )
              {
                  float3 z = normalize( direction );
                  float3 x = normalize( cross( up , z ) );
                  float3 y = cross( z , x );
  
                  return float4x4(
                      float4( x * scale.x , position.x ) ,
                      float4( y * scale.y , position.y ) ,
                      float4( z * scale.z , position.z ) ,
                      float4( 0 , 0 , 0 , 1 )
                  );
              }*/


            float4x4 WorldMatrix(
                float3 position ,
                float3 x ,
                float3 y ,
                float3 z ,
                float3 scale
            )
            {
                x *= scale.x;
                y *= scale.y;
                z *= scale.z;

                return float4x4(
                    x.x , y.x , z.x , position.x ,
                    x.y , y.y , z.y , position.y ,
                    x.z , y.z , z.z , position.z ,
                    0 , 0 , 0 , 1
                );
            }

            float rainbowOffset( float nID )
            {

                float offset = 0;
                if ( abs( nID - 1 ) < .1 )
                {
                    offset = .05;
                }

                if ( abs( nID - 2 ) < .1 )
                {
                    offset = .2;
                }

                if ( abs( nID - 3 ) < .1 )
                {
                    offset = 0.45;
                }

                if ( abs( nID - 4 ) < .1 )
                {
                    offset = .7;
                }


                if ( abs( nID - 5 ) < .1 )
                {
                    offset = .8;
                }

                if ( abs( nID - 6 ) < .1 )
                {
                    offset = .9;
                }
                return offset;
            }

            varyings vert( appdata_full v , uint instanceID : SV_InstanceID )
            {
                varyings o;

                Particle p = _FormBuffer[ instanceID ];

                // ( the compute keeps uv.y above 0 once it's let go of the final crystal, 1 -> 0 as it grows back, and
                // uv.x seconds since : white over _NewTruthWhite.x, back to its color over .y, no grey once it's gone )
                bool  gone    = p.uv.y > 0;
                float aligned = _NewTruthAlignAttempt * ( gone ? smoothstep( 0 , 1 , saturate( p.uv.y ) ) : 1 );
                float t       = p.uv.x;
                float white   = gone ? saturate( min( t / max( _NewTruthWhite.x , .0001 ) , 1 - ( t - _NewTruthWhite.x ) / max( _NewTruthWhite.y , .0001 ) ) ) : 0;
                o.truth = float2( white * _NewTruthWhite.z , gone ? 0 : _NewTruthAlignAttempt );

                float3   z = normalize( p.vel );
                // ( pointing straight up or down : across from that instead )
                float3   across = cross( p.vel , float3( 0 , 1 , 0 ) );
                if ( dot( across , across ) < 1e-12 ) across = cross( p.vel , float3( 1 , 0 , 0 ) );
                float3   x = normalize( across );
                float3   y = normalize( cross( z , x ) );
                float4x4 m = WorldMatrix(
                    p.pos ,
                    x , y , z ,
                    _Size * ( snoise( float2( float( instanceID ) , _Time.x ) + 2 ) ) * lerp( 1 , _NewTruthAlignScale , aligned )
                );

                float3 localPos = v.vertex.xzy - float3( 0 , 0 , .3 );
                float3 worldPos = mul( m , float4( localPos , 1 ) ).xyz;

                o.worldPos = worldPos;
                o.nor      = normalize( mul( m , float4( v.normal , 0 ) ).xyz );
                o.eye      = _WorldSpaceCameraPos - worldPos;
                o.pos      = mul( UNITY_MATRIX_VP , float4( worldPos , 1 ) );
                o.uv       = v.texcoord;
                o.id       = instanceID;

                o.debug = p.debug;

                float4x4 worldToLocal = InverseMatrix( m );

                o.localCam = mul( worldToLocal , float4( _WorldSpaceCameraPos , 1 ) ).xyz;
                o.localRD  = normalize( o.localCam - localPos );

                o.localPos = localPos;

                return o;
            }

            sampler2D _BackgroundTexture1;

            float4 frag( varyings v ) : SV_Target
            {
                float shadow = 1;

                float m  = dot( UNITY_MATRIX_V[ 2 ].xyz , v.nor );
                float m2 = dot( float3( 0 , 1 , 0 ) , v.nor );

                float3 col = hsv( m2 * .4 , _Saturation , 1 );

                float lightness = saturate( m ) * ( shadow * .5 + .5 );
                lightness       = floor( lightness * 2 ) / 2;

                col *= lightness + .1;

                float shadowStep = floor( shadow * 3 ) / 3;

                float3 shadowCol = 0;

                for ( int i = 0; i < 3; i++ )
                {
                    float3 fPos = v.worldPos - normalize( v.eye ) * float( i ) * 1.3;
                    float  nv   = ( snoise( fPos * 10 ) + 1 ) * .5;
                    shadowCol += hsv( (float)i / 3 , 1 , nv );
                }

                shadowCol *= shadowCol;
                shadowCol *= shadowCol;
                shadowCol *= shadowCol;
                shadowCol *= shadowCol;

                shadowCol = length( shadowCol ) * ( shadowCol * .8 + .3 ) * 10;
                shadowCol += .3;
                shadowCol *= float3( .1 , .3 , .6 );
                shadowCol /= clamp( .1 + .1 * length( v.eye ) , 1 , 3 );

                col = shadowStep * col * float3( 1 , .8 , .6 ) * ( length( shadowCol ) + .4 )
                    + clamp( ( 1 - shadowStep ) * length( col ) * length( col ) * 10 , 0.05 , 1 ) * shadowCol;

                float3 eyeDir    = normalize( v.eye );
                float3 refracted = refract( eyeDir , v.nor , 1.0 / 1.33 );

                float3 newPos  = v.worldPos + refracted * .3;
                float4 grabPos = ComputeGrabScreenPos( mul( UNITY_MATRIX_VP , float4( newPos , 1 ) ) );

                float3 bgCol = tex2Dproj( _BackgroundTexture1 , grabPos ).xyz;

                float3 ro = v.localPos;
                float3 rd = v.localRD;

                float3 fog = 0;


                float offset = 0;
                if ( abs( v.debug.y - 1 ) < .1 )
                {
                    offset = .05;
                }

                if ( abs( v.debug.y - 2 ) < .1 )
                {
                    offset = .2;
                }

                if ( abs( v.debug.y - 3 ) < .1 )
                {
                    offset = 0.45;
                }

                if ( abs( v.debug.y - 4 ) < .1 )
                {
                    offset = .7;
                }


                if ( abs( v.debug.y - 5 ) < .1 )
                {
                    offset = .8;
                }

                if ( abs( v.debug.y - 6 ) < .1 )
                {
                    offset = .9;
                }

                for ( int i = 0; i < 30; i++ )
                {
                    float3 fPos = ro - rd * float( i ) * .01;
                    //fPos += float3( 0 , 0.03 , .25 );

                    float nv = triNoise3D( fPos * 3 + v.id , 1 , _Time.x );
                    nv *= nv * nv * 10;

                    if ( length( fPos ) < .05 + nv * .08 ) nv += 1;
                    nv /= 40;

                    //  fog += hsv( float( i ) / 50 - .2 + v.debug.y / 8 , .6 , nv * nv );


                    fog += normalize( tex2D( _ColorMap , float2( -( float( i ) / 100 ) + .05 - offset - nv , 0 ) ) ) * nv * nv; // , .6 , nv * nv );

                }

                col = 100 * fog; ///generic_desaturate( 100 * fog , 1 );


                col = generic_desaturate( col , v.debug.x + ( sin( v.id ) * .1 ) );

                // attempting to align : greyed out ( BindNewTruthData's Align Attempt Amount )
                col = generic_desaturate( col , v.truth.y );
                col *= sin( v.id * 10 ) * .5 + .6;

                col *= normalize( tex2D( _ColorMap , float2( -offset + length( fog ) * 100 + v.id * .01 , 0 ) )
                    )
                    * 1.3 + .6;

                col *= float3( 1 , .7 , 1 );
                col *= 4;

                // let go of the final crystal : a quick flash to white, then back to its own color
                col = lerp( col , max( 1 , max( col.r , max( col.g , col.b ) ) ) , v.truth.x );



                //col *= generic_desaturate( tex2D( _ColorMap , float2( v.debug.y / 8 , 0 ) ).xyz , .5 ); //.// )hsv( v.debug.y / 8 , v.debug.x , 1 );

                return float4( col , 1 );
            }
            ENDCG
        }
    }
}