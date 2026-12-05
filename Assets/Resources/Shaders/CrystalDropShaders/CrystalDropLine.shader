// The crystal drop's lines ( the arm lines, from World/SparklesForever : just the part of it that ever showed ).
// Three layers of drifting noise piling up into bright sparkles, coloured from the scene's colour map ( Hue Start + Hue
// Size x whichever layer's brightest there : the CrystalDrop's look sets them ), shaped across the line, and cut away between
// the camera and the bird so it never hides it
Shader "Custom/CrystalDropLine"
{
    Properties
    {
        _HueStart ("Hue Start", Float) = 0
        _HueSize ("Hue Size", Float) = 1
        _NoiseSize ("Noise Size", Float) = 1
        _SolidAmount ("Solid Amount ( 1 solid across, 0 bright only down its middle )", Float) = 1
        _Intensity ("Intensity", Float) = 300
        _Whiteness ("Whiteness ( how much it washes toward white )", Float) = .05
        [Toggle] _AcrossIsX ("Across Is X ( quads : on, line renderers : off )", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "LightMode" = "ForwardBase" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "../Chunks/snoise3D.cginc"
            #include "../Chunks/ColorMap.cginc"

            float  _HueStart;
            float  _HueSize;
            float  _NoiseSize;
            float  _SolidAmount;
            float  _AcrossIsX;
            float  _Intensity;
            float  _Whiteness;
            float3 _WrenPos; // ( set by the bird )

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 eye : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_FOG_COORDS( 3 )
            };

            v2f vert( appdata v )
            {
                v2f o;
                o.worldPos = mul( unity_ObjectToWorld , float4( v.vertex.xyz , 1 ) ).xyz;
                o.pos = mul( UNITY_MATRIX_VP , float4( o.worldPos , 1 ) );
                o.eye = _WorldSpaceCameraPos - o.worldPos;
                o.uv = v.uv;
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float sdCapsule( float3 p , float3 a , float3 b , float r )
            {
                float3 pa = p - a , ba = b - a;
                float  h  = clamp( dot( pa , ba ) / dot( ba , ba ) , 0 , 1 );
                return length( pa - ba * h ) - r;
            }

            float4 frag( v2f i ) : SV_Target
            {
                // never between the camera and the bird
                float ragged = snoise( i.worldPos * 11.3 ) * .2;
                if ( sdCapsule( i.worldPos , _WorldSpaceCameraPos , _WrenPos , 1 ) - ragged < 0 ) discard;

                // three drifting noise layers, a bit further back each. How much they pile up = how bright ; which one's
                // brightest here = where on the colour map ( Hue Start + Hue Size x that ), so the colour follows the hue
                // smoothly ( not each layer's colour piled up : that blew up whichever channel was ahead )
                float3 back = normalize( i.eye );
                float  pile = 0;
                float  hueAt = 0;
                float  weight = 0;

                for ( int layer = 0; layer < 3; layer++ ) {
                    float  nI = layer / 3.0;
                    float3 p = i.worldPos - back * layer * 1.3;
                    float  n = ( snoise( p * _NoiseSize + float3( 3 * nI * _Time.y , _Time.y * ( nI + 1 ) , nI * _Time.y ) + nI * 100 ) + 1 ) * .5;
                    pile += n;

                    float w = n * n * n * n;
                    hueAt += w * nI;
                    weight += w;
                }

                float3 mapCol = SampleColorMapLooped( _HueStart + _HueSize * hueAt / max( weight , 1e-5 ) );

                // only where they pile up : sparkles
                float v = pile * .8;
                v *= v;
                v *= v;
                v *= v;
                v *= v;
                float3 col = v * 1.732 * ( v * mapCol * .8 + _Whiteness ) * 10;
                col /= clamp( .1 + .1 * length( i.eye ) , 2 , 3 );

                // shaped across the line ( brightest down its middle, unless it's solid )
                float across = _AcrossIsX > .5 ? i.uv.x : i.uv.y;
                col *= lerp( pow( .5 - abs( across - .5 ) , 2 ) , 1 , _SolidAmount );

                col *= col * _Intensity;
                if ( length( col ) < .1 ) discard;

                // too bright : turned down by its brightest channel, not clipped, so it keeps its colour ( clipping = white )
                float peak = max( col.r , max( col.g , col.b ) );
                if ( peak > 1 ) col /= peak;

                UNITY_APPLY_FOG( i.fogCoord , col );
                return float4( col , 1 );
            }
            ENDCG
        }
    }
}
