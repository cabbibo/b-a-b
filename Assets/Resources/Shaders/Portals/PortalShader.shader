Shader "AcrossUniverse/PortalShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _OtherWorldCubemap ("Other World Cubemap", Cube) = "_Skybox" {}
        _PortalFadeNormalizer ("Portal Fade Normalizer (unused, reveal is local now)", float) = 0.5
        _PortalAmountShown ("Portal Amount Shown (0 hidden, 1 full)", Range(0, 1)) = 0.5
        _PortalNoiseSize ("Portal Noise Size", float ) = 0.5
        _EdgeWidth ("Edge Width (fraction of portal size)", float) = 0.08
        _EdgeNoise ("Edge Noise (fraction of portal size)", float) = 0.08
        _EdgeNoiseScale ("Edge Noise Scale", float) = 3
        _Color ("Color", Color) = (1,1,1,1)
        _Multiplier ("Multiplier", float) = 1

        [Header(Looking Through The Cubemap)]
        _IOR ("Refraction ( 1 = straight through , lower bends more )", Range(0.5, 1)) = 0.85
        _ChromaticSpread ("Chromatic Spread ( rainbow split between red / green / blue )", Range(0, 0.3)) = 0.12
        _ViewFalloff ("View Falloff ( darker side on , old = 10 )", float) = 2
        _BottomFade ("Bottom Fade ( old UV fade , 0 off )", Range(0, 1)) = 0

        [Header(Ripples From The Middle)]
        _RippleStrength ("Ripple Strength", float) = 0.15
        _RippleFrequency ("Ripple Rings ( across the portal )", float) = 5
        _RippleSpeed ("Ripple Speed", float) = 0.4
        _RippleSquareness ("Ripple Squareness ( 0 circles , 1 the portal's shape )", Range(0, 1)) = 0.7
        _RippleNoise ("Ripple Wobble", float) = 0.08
        _RippleNoiseScale ("Ripple Wobble Scale", float) = 2.5
        _RippleNoiseSpeed ("Ripple Wobble Speed", float) = 0.2
        _RippleGrow ("Ripple Grow ( how far out till full strength , 0 at the middle )", Range(0.01, 1.5)) = 0.6
    }
    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
        }
        LOD 100
        Cull Off


        Pass
        {
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            // make fog work
            #pragma multi_compile_fog


            #include "UnityCG.cginc"
            #include "Assets/Resources/Shaders/Chunks/triNoise3D.cginc"
            #include "Assets/Resources/Shaders/Chunks/snoise3D.cginc"

            samplerCUBE _OtherWorldCubemap;

            float _PortalFadeNormalizer;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2   uv : TEXCOORD0;
                float3   world : TEXCOORD1;
                float3   local : TEXCOORD10;
                float3   eye : TEXCOORD2;
                float3   nor : TEXCOORD3;
                float4   vertex : SV_POSITION;
                float3   t1 : TEXCOORD4;
                float3   t2 : TEXCOORD5;
                float3   t3 : TEXCOORD6;
                float3x3 TBN : TEXCOORD7;
            };

            sampler2D _MainTex;
            float4    _MainTex_ST;

            float3 _BasePosition;


            float _PortalAmountShown;
            float _PortalNoiseSize;

            // set by Portal.cs : where the reveal grows from (mesh local space) and the
            // distance from there to the far corner of the mesh bounds
            float3 _BaseLocal;
            float  _RevealRadius;

            float _EdgeWidth;
            float _EdgeNoise;
            float _EdgeNoiseScale;

            // set by Portal.cs : the middle of the geometry ( local ) and its two flat axes ( w = reach from the middle )
            float3 _RippleCenter;
            float4 _RippleU;
            float4 _RippleV;

            float _RippleStrength;
            float _RippleFrequency;
            float _RippleSpeed;
            float _RippleSquareness;
            float _RippleNoise;
            float _RippleNoiseScale;
            float _RippleNoiseSpeed;
            float _RippleGrow;

            float _IOR;
            float _ChromaticSpread;
            float _ViewFalloff;
            float _BottomFade;

            // how far out p is ( the portal's flat coords : 0 at the middle , 1 at its furthest edge ) : rings that
            // blend from circles to the portal's own rounded-box shape , wobbled. The ripples and the reveal both use it
            float RippleDistance( float2 p )
            {
                float2 a   = abs( p );
                float  box = pow( pow( a.x , 6 ) + pow( a.y , 6 ) , 1.0 / 6 ); // ( a rounded square , no hard corners )
                float  d   = lerp( length( p ) , box , _RippleSquareness );
                return d + snoise( float3( p * _RippleNoiseScale , _Time.y * _RippleNoiseSpeed ) ) * _RippleNoise;
            }

            // refract , but bending too far ( it would be a reflection , refract gives 0 ) : reflect instead , never a NaN
            float3 SafeRefract( float3 eye , float3 nor , float eta )
            {
                float3 r = refract( eye , nor , eta );
                return dot( r , r ) > 1e-6 ? normalize( r ) : reflect( eye , nor );
            }

            // how high the ripple is at p
            float RippleHeight( float2 p )
            {
                float d = RippleDistance( p );

                float wave = sin( ( d * _RippleFrequency - _Time.y * _RippleSpeed ) * 6.2831853 );
                float grow = smoothstep( 0 , _RippleGrow , d ); // ( 0 right at the middle , full by _RippleGrow out )
                return wave * grow / max( _RippleFrequency , .0001 );
            }

            v2f vert( appdata v )
            {
                v2f o;
                o.world  = mul( unity_ObjectToWorld , v.vertex ).xyz;
                o.local  = v.vertex.xyz;
                o.eye    = o.world - _WorldSpaceCameraPos;
                o.nor    = normalize( mul( unity_ObjectToWorld , float4( v.normal , 0 ) ).xyz );
                o.vertex = UnityObjectToClipPos( v.vertex );
                o.uv     = TRANSFORM_TEX( v.uv , _MainTex );
                

                //o.local = v.vertex.xyz;

                if ( dot( normalize( o.eye ) , o.nor ) < 0 )
                {
                    // o.nor = -o.nor;
                }

                float3 fNor = normalize( o.nor );
                float3 fBi  = normalize( cross( fNor , float3( 0 , 1 , 0 ) ) );
                float3 fTan = normalize( cross( fNor , fBi ) );



                // output the tangent space matrix
                o.t1  = float3( fTan.x , fBi.x , fNor.x );
                o.t2  = float3( fTan.y , fBi.y , fNor.y );
                o.t3  = float3( fTan.z , fBi.z , fNor.z );
                o.TBN = float3x3( fTan , fBi , fNor );

                return o;
            }


            float4 _Color;
            float  _Multiplier;

            fixed4 frag( v2f v ) : SV_Target
            {

                // Ddx ddy for nor

                float3 nor = normalize( cross( ddx( v.world ) , ddy( v.world ) ) );

                float3 flatNor = nor;


                nor = v.nor;
                if ( dot( UNITY_MATRIX_V._m20_m21_m22 , nor ) < 0 )
                {
                    nor = -nor;
                }



                // sample the texture
                float3 col = tex2D( _MainTex , v.uv );

                /*
                 * The normal is only the ripples ( no normal map ) : flat to start with , in the portal's
                 * tangent frame with the face normal that was just flipped toward the camera , so the
                 * back of the portal ripples the right way.
                 */
                float3 tNor = float3( 0 , 0 , 1 );

                /*
                 * Ripples : rings going out from the middle of the geometry. Measured in the portal's own
                 * flat axes ( Portal.cs ) so they're the same whatever its size , and the slope of the
                 * rings ( from three samples ) tips the normal , which ripples the refraction.
                 */
                bool   hasRipple  = dot( _RippleU.xyz , _RippleU.xyz ) > .5; // ( Portal.cs has set it )
                float3 fromCenter = v.local - _RippleCenter;
                float2 rp = float2( dot( fromCenter , _RippleU.xyz ) / max( _RippleU.w , .0001 ) , dot( fromCenter , _RippleV.xyz ) / max( _RippleV.w , .0001 ) );

                // the old TBN guess , till we know the ripple's own axes
                float3 tanW = v.TBN[0];
                float3 biW  = v.TBN[1];

                if ( hasRipple ) {
                    // centered over 1% of the portal : smaller and the noise / float error shows up as speckle
                    float  eps = .01;
                    float2 slope = float2( RippleHeight( rp + float2( eps , 0 ) ) - RippleHeight( rp - float2( eps , 0 ) ) ,
                                           RippleHeight( rp + float2( 0 , eps ) ) - RippleHeight( rp - float2( 0 , eps ) ) ) / ( 2 * eps );
                    tNor.xy -= slope * _RippleStrength;

                    tanW = normalize( mul( (float3x3)unity_ObjectToWorld , _RippleU.xyz ) );
                    biW  = normalize( mul( (float3x3)unity_ObjectToWorld , _RippleV.xyz ) );
                }

                tNor = normalize( tNor );

                float3 normal = normalize( tanW * tNor.x + biW * tNor.y + nor * tNor.z );

                float m2 = dot( -normal , normalize( v.eye ) );


                // looking through it into the other world's cubemap : red , green and blue each bend a different
                // amount ( _IOR +- _ChromaticSpread ) , so the ripples split into rainbow edges
                float3 refrR = SafeRefract( normalize( v.eye ) , normal , _IOR + _ChromaticSpread );
                float3 refrG = SafeRefract( normalize( v.eye ) , normal , _IOR );
                float3 refrB = SafeRefract( normalize( v.eye ) , normal , _IOR - _ChromaticSpread );


                col   = texCUBE( _OtherWorldCubemap , refrR );
                col.g = texCUBE( _OtherWorldCubemap , refrG ).g;
                col.b = texCUBE( _OtherWorldCubemap , refrB ).b;

                // darker looking at it side on , and ( optionally ) towards the bottom ( the old fade : View Falloff 10 , Bottom Fade 1 )
                col *= pow( max( m2 , .0001 ) , max( _ViewFalloff , .0001 ) ) * 20 * lerp( 1 , v.uv.y * v.uv.y * v.uv.y , _BottomFade ); // ( pow( 0 , 0 ) is NaN )

                col *= _Color;
                col *= _Multiplier;

                //   col = nor * .5 + .5;
                //  col = flatNor * .5 + .5;
                // col += pow( length( norOffset ) , 10 ) * .3;

                /*
                 * The reveal, in the mesh's local space and in units of the portal's own size :
                 * 0 at the base, 1 at the furthest corner of the mesh. The noise wobbles the
                 * edge (it's sampled in normalised local space so the wobble scales with the
                 * portal too). Amount is stretched so 0 hides even the wobble's peaks and 1
                 * shows past its troughs plus the glowing edge.
                 */
                float3 nLocal   = ( v.local - _BaseLocal ) / max( _RevealRadius , .0001 );
                float  dist     = length( nLocal );
                float  wobble   = snoise( nLocal * _EdgeNoiseScale + float3( 0 , _Time.x * 2 , 0 ) ) * _EdgeNoise;

                // it opens out from the middle of the geometry , in the same rippling rings ( the base point if
                // Portal.cs hasn't set the ripple space ). The corners of the box reach 1.4 , so it goes that far
                float reachMax = 1;
                if ( hasRipple ) {
                    dist     = RippleDistance( rp );
                    reachMax = lerp( 1.42 , 1.12 , _RippleSquareness ) + _RippleNoise;
                }

                float  reach    = _PortalAmountShown * ( reachMax + 2 * _EdgeNoise + _EdgeWidth ) - _EdgeNoise;

                float distToEdge = dist + wobble - reach;


                // outside the shown radius is cut away, the last _EdgeWidth inside burns as the edge
                if ( distToEdge > 0 || _PortalAmountShown <= 0 )
                {
                    discard;
                }
                else if ( distToEdge > -_EdgeWidth )
                {
                    col *= col * ( 100 * ( 2 - ( -distToEdge / max( _EdgeWidth , .0001 ) ) ) );
                }

                if ( v.uv.y < 0 )
                {
                    discard;
                }

                //col *= ( v.uv.y - norOffset.y * .5 ) * 5;


                //col = normal * .5 + .5;

                //  col = v.t1 * .5 + .5;

                // col = normal * .5 + .5;
                //col = normalize( v.eye ) * .5 + .5;

                // never NaN or infinite ( they smear black / garbage over anything drawn on top , and through the bloom )
                col = clamp( col , 0 , 200 );
                return float4( col , 1 );
            }
            ENDCG
        }

    }

    Fallback "Diffuse"
}