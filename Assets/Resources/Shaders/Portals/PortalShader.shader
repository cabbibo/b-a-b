Shader "AcrossUniverse/PortalShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _OtherWorldCubemap ("Other World Cubemap", Cube) = "_Skybox" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _PortalFadeNormalizer ("Portal Fade Normalizer (unused, reveal is local now)", float) = 0.5
        _PortalAmountShown ("Portal Amount Shown (0 hidden, 1 full)", Range(0, 1)) = 0.5
        _PortalNoiseSize ("Portal Noise Size", float ) = 0.5
        _EdgeWidth ("Edge Width (fraction of portal size)", float) = 0.08
        _EdgeNoise ("Edge Noise (fraction of portal size)", float) = 0.08
        _EdgeNoiseScale ("Edge Noise Scale", float) = 3
        _Color ("Color", Color) = (1,1,1,1)
        _Multiplier ("Multiplier", float) = 1
        _NormalScale("Normal Map Scale" , float ) = 1
        _NormalStrength("Normal Map Strength" , float ) = 1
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
            sampler2D   _NormalMap;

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
            float _NormalScale;
            float _NormalStrength;

            // set by Portal.cs : where the reveal grows from (mesh local space) and the
            // distance from there to the far corner of the mesh bounds
            float3 _BaseLocal;
            float  _RevealRadius;

            float _EdgeWidth;
            float _EdgeNoise;
            float _EdgeNoiseScale;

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


            float3 MapNormal( float3 nor , float3 t1 , float3 t2 , float3 t3 , float2 uv , float val )
            {
                float3 tnormal = UnpackNormal( tex2D( _NormalMap , uv ) );
                // transform normal from tangent to world space
                float3 n;
                n.x = dot( t1 , tnormal );
                n.y = dot( t2 , tnormal );
                n.z = dot( t3 , tnormal );

                return normalize( lerp( nor , normalize( n ) , val ) );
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
                 * The normal comes from the normal map. UnpackNormal handles textures imported
                 * as "Normal map" (and plain ones). The tangent-space result is put on the
                 * tangent frame from the vertex shader, but with the face normal that was just
                 * flipped toward the camera, so the back of the portal bumps the right way.
                 * _NormalStrength 0 = flat, 1 = the map as authored.
                 */
                float3 tNor = UnpackNormal( tex2D( _NormalMap , v.uv * _NormalScale ) );
                tNor.xy *= _NormalStrength;

                float3 tanW = v.TBN[0];
                float3 biW  = v.TBN[1];

                float3 normal = normalize( tanW * tNor.x + biW * tNor.y + nor * tNor.z );

                float m2 = dot( -normal , normalize( v.eye ) );


                float3 refrR = normalize( refract( normalize( v.eye ) , normalize( normal ) , .95 ) );
                float3 refrG = normalize( refract( normalize( v.eye ) , normalize( normal ) , .9 ) );
                float3 refrB = normalize( refract( normalize( v.eye ) , normalize( normal ) , .85 ) );


                col   = texCUBE( _OtherWorldCubemap , refrR );
                col.g = texCUBE( _OtherWorldCubemap , refrG ).g;
                col.b = texCUBE( _OtherWorldCubemap , refrB ).b;

                col *= pow( m2 , 10 ) * 20 * v.uv.y * v.uv.y * v.uv.y; //abs( m );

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
                float  reach    = _PortalAmountShown * ( 1 + 2 * _EdgeNoise + _EdgeWidth ) - _EdgeNoise;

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

                return float4( col , 1 );
            }
            ENDCG
        }

    }

    Fallback "Diffuse"
}