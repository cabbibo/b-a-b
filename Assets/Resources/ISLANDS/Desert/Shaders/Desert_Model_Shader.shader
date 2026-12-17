Shader "Islands/Desert/Model"
{
    Properties
    {
        _MainModelColor("MainModelColor",Color)=(1,1,1,1)
        _HighLightColor("HighLightColor", Color) = (1,1,1,1)
        _LowLightColor("LowLightColor", Color) = (0,0,0,1)
        _Color ("Color", Color) = (1,1,1,1)
        _BackfaceColor("BackfaceColor", Color )= (1,1,1,1)
        _Size ("Size", float) = .01
        _Fade ("Fade", float) = 1
        _FadeLocation ("_FadeLocation",Vector) = (0,0,0)
        _WindDirection ("_WindDirection",Vector) = (1,0,0)
        _WindAmount ("_WindAmount",float) = 1
        _WindChangeSpeed ("_WindChangeSpeed",float) = 1
        _WindChangeSize ("_WindChangeSize",float) = 1


        _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}

        _NormalMap ("Normal Map", 2D) = "bump" {}
        _TriplanarMultiplier ("TriplanarMultiplier", Vector) = (1,1,1)
        _TriplanarSharpness ("TriplanarSharpness", float) = 1
        _TriplanarNormalWeight ("TriplanarNormalWeight", float) = 1

        _TextureShadingWeights( "Texture Shading Weight" , Vector ) = ( 0,1,2,3)

        _PainterlyLightMap("PainterlyLightMap", 2D) = "white" {}


        _OutlineAmount("OutlineAmount", float) = .1
        _OutlineColor("OutlineColor", Color) = (0,0,0,1)

        _ShadowStrength("ShadowStrength", float) = 1

        _PainterlyLightImportance("PainterlyLightImportance", float) = 1

        _OverallMultiplier("OverallMultiplier", float) = 1


        _StencilMask ("Stencil Mask", Int) = 9

        _SandGlintScale ("Glint Scale", float) = 1
        _SandGlintStrength ("Glint Strength", float) = 5



    }









    CGINCLUDE
    #include "Assets/Resources/Shaders/Chunks/QuillShaderIncludes.cginc"
    #include "Assets/Resources/Shaders/Chunks/zucconi.cginc"
    #include "Assets/Resources/Shaders/Chunks/triNoise3D.cginc"
    #include "Assets/Resources/Shaders/Chunks/SandShading.cginc"

    float3 TraceColor( float3 eye , float3 pos )
    {
        float3 traceCol = 0;
        float  numSteps = 3;
        for ( int i = 0; i < numSteps; i++ )
        {
            float  ni   = (float)i / numSteps;
            float3 fPos = pos - normalize( eye ) * float( i ) * 5.3;
            // float  v    = noise( .9 * fPos * ( ni * 1 + 2 ) + .3 * float3( _Time.y * sin( ni * 200 ) , _Time.y * sin( ni * 100 ) , _Time.y * sin( ni * 300 ) ) );
            float v = triNoise3D( fPos * .1 + ni * 100 , .4 , _Time.y );
            traceCol += zucconi( v * 1 + ni );
        }

        traceCol /= numSteps;
        return traceCol;
    }
    ENDCG





    SubShader
    {

        Pass
        {

            // Giving our selves stencil info 
            // for our outline shader to use
            Stencil
            {
                Ref [_StencilMask]
                Comp always
                Pass replace
                ZFail keep
            }
            Tags
            {
                "RenderType"="Opaque" "LightMode" = "ForwardBase"
            }
            LOD 100
            Cull Off


            CGPROGRAM
            #pragma vertex SetVaryings_UNITY
            #pragma fragment frag
            #include "Assets/Resources/Shaders/Chunks/SelfShadowingVertPragmas.cginc"
            #include "Assets/Resources/Shaders/Chunks/Oversaturate.cginc"


            float4 _MainModelColor;

            float4 frag( FullVaryingData v ) : COLOR
            {


                LightingData lightingData;
                float3       col;

                fixed shadow = UNITY_SHADOW_ATTENUATION( v , v.worldPos ); // * .5 + .5;

                shadow = shadow * _ShadowStrength + ( 1 - _ShadowStrength );

                GetLightingData( v.worldPos , v.eye , v.nor , _WorldSpaceLightPos0.xyz , lightingData );

                float3 fNor         = normalize( lerp( lightingData.flatNormal , v.nor , 1 ) );
                float3 triplanarNor = triplanarNormal( v.worldPos , fNor , v.tspace0 , v.tspace1 , v.tspace2 , v.offsetAmount * .1 );


                float3 traceCol = TraceColor( v.eye , v.worldPos );

                float3 shadowCol = pow( traceCol , 6 ) * .1; //* traceCol * traceCol * .1;
                shadowCol        = length( shadowCol ) * v.color;

                shadowCol = lerp( shadowCol , 0 , saturate( length( v.eye ) * .01 ) );

                col = v.color; //lerp( v.color * (shadowCol * .5+.5) ,shadowCol,1-shadow);

                float  lightMatch      = saturate( dot( _WorldSpaceLightPos0 , triplanarNor ) );
                float  normalMatch     = saturate( dot( v.eye , triplanarNor ) );
                float  reflectionMatch = saturate( dot( reflect( -_WorldSpaceLightPos0 , triplanarNor ) , normalize( v.eye ) ) );
                float  scale           = length( ObjectScale() );
                float4 painterlyColor  = PainterlyColor(
                    v.worldPos ,
                    triplanarNor ,
                    ( lightMatch * shadow + reflectionMatch * 3 + pow( normalMatch , 10 ) * .4 ) ,
                    ( GetXYInLightSpace( v.worldPos ) * _TriplanarMultiplier.xy )
                );

                float4 painterlyColor2 = PainterlyColor(
                    v.worldPos ,
                    triplanarNor ,
                    ( lightMatch * shadow + reflectionMatch * 3 * shadow + pow( normalMatch , 10 ) * .4 ) ,
                    ( GetXYInLightSpace( v.worldPos ) * _TriplanarMultiplier.xy ).yx
                );



                col = lerp( 1 , lerp( painterlyColor , painterlyColor2 , 0 ) , _PainterlyLightImportance );

                col += shadowCol * .2 * ( 1 - shadow );
                col *= v.color * 2.;




                // col *= _LightColor0;
                col *= _OverallMultiplier;
                //col = traceCol;




                col = ( v.color * v.color * v.color );
                // col = oversaturate( v.color - _MainModelColor.xyz * 1 , 10 );
                col = v.color * v.color + .2 * oversaturate( v.color - _MainModelColor.xyz * .2 , 10 );
                col = lerp( col , generic_desaturate( 1 - col , .3 ) * .04 , 1 - saturate( shadow ) );


                col *= traceCol * traceCol * traceCol + .8;

                // snow / sand glints, only on the lit side so the shade keeps its look
                float3 glintNor = dot( fNor , v.eye ) < 0 ? -fNor : fNor;
                col += saturate( shadow ) * SandGlint( _WorldSpaceLightPos0.xyz , normalize( v.eye ) , glintNor , SandGlintWorldUV( v.worldPos , glintNor ) );
                //  col = oversaturate( v.color , 2.3 );
                // col *= lerp( float3( .0 , .0 , .0 ) , float3( 1 , 0 , 0 ) , shadow );
                //col = shadow;
                DoWrenDiscard( v.worldPos );


                if ( lightingData.eyeMatch - length( traceCol ) * 1 < 0 && shadow < .2 )
                {

                    float  lerpVal      = -( lightingData.eyeMatch - length( traceCol ) * 1 );
                    float3 highlightCol = pow( traceCol , 6 ) * float3( .2 , .2 , 15 ) * 30;
                    col                 = lerp( col , col * col * 1000 * highlightCol , lerpVal );
                }



                return float4( col , 1 );
            }
            ENDCG
        }



        // shadow caster rendering pass, implemented manually
        // using macros from UnityCG.cginc
        /* Pass
         {
 
 
             Cull OFF
             ZWrite ON
             ZTest ON
 
 
 
             CGPROGRAM
             #pragma vertex SetVaryingsOutline_UNITY
             #pragma fragment frag2
 
 
             float4 frag2( FullVaryingData v ) : SV_Target
             {
                 LightingData lightingData;
                 GetLightingData( v.worldPos , v.eye , v.nor , _WorldSpaceLightPos0.xyz , lightingData );
 
 
                 float3 traceCol = TraceColor( v.eye , v.worldPos );
                 if ( lightingData.eyeMatch - length( traceCol ) * .01 < .2 )
                 {
                     // discard;
                 }
 
                 // float4 col = float4( _OutlineColor.xyz * v.color * 6 * ( 1 - lightingData.eyeMatch ) , 1 );
                 float4 col = float4( _OutlineColor.xyz * v.color , 1 );
                 //col.xyz    = generic_desaturate( col , 0 );
 
                 // col = v.color;
                 //col        = v.color;
                 col.xyz *= traceCol;
 
                 col.xyz = pow( traceCol , 10 ) * 10;
                 return col;
 
             }
             ENDCG
         }*/







        // shadow caster rendering pass, implemented manually
        // using macros from UnityCG.cginc
        Pass
        {
            Tags
            {
                "LightMode"="ShadowCaster"
            }

            Cull Off
            CGPROGRAM
            #pragma vertex SetShadowVaryings_UNITY
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            float4 frag( FullVaryingData i ) : SV_Target
            {
                LightingData lightingData;
                GetLightingData( i.worldPos , i.eye , i.nor , _WorldSpaceLightPos0.xyz , lightingData );
                /*  float3 traceCol = TraceColor( i.eye , i.worldPos );
                  if ( lightingData.eyeMatch - length( traceCol ) * .1 < .1 )
                  {
                      // discard;
                  }*/
                SHADOW_CASTER_FRAGMENT( i );


            }
            ENDCG
        }





    }

}