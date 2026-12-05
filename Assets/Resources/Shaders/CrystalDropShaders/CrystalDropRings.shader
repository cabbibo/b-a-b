// CrystalDrop's completed rings : clear bright white rings on one quad, one for every full ring done,
// _Inner meters out then each _Spacing further, _Width thick ( all in meters, the quad is _QuadRadius x 2 across )
Shader "Custom/CrystalDropRings"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Brightness ("Brightness", Float) = 2
        _HueStart ("Hue Start", Float) = 0
        _HueSize ("Hue Size", Float) = 1
        _RingCount ("Ring Count", Float) = 1
        _QuadRadius ("Quad Radius", Float) = 3
        _Inner ("Inner", Float) = 2
        _Spacing ("Spacing", Float) = .5
        _Width ("Width", Float) = .08
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Blend SrcAlpha One // adds light : bright
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "../Chunks/ColorMap.cginc"

            float4 _Color;
            float  _Brightness;
            float  _RingCount;
            float  _QuadRadius;
            float  _Inner;
            float  _Spacing;
            float  _Width;
            float  _HueStart;
            float  _HueSize;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS( 1 )
            };

            v2f vert( appdata v )
            {
                v2f o;
                o.pos = UnityObjectToClipPos( v.vertex );
                o.uv = v.uv;
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                // meters from the middle
                float d = length( i.uv - .5 ) * 2 * _QuadRadius;

                // the nearest ring's distance, if it's one we've done
                float k = round( ( d - _Inner ) / max( _Spacing , 1e-4 ) );
                k = clamp( k , 0 , max( _RingCount - 1 , 0 ) );
                float edge = abs( d - ( _Inner + k * _Spacing ) );

                // solid in the middle of its width, soft at its edges ( a pixel or so, however far away )
                float aa = fwidth( d ) * 1.5;
                float a = 1 - smoothstep( _Width * .5 - aa , _Width * .5 + aa , edge );

                float3 ringCol = SampleColorMap( _HueStart + _HueSize * k / max( _RingCount , 1 ) ); // ( which ring )
                float3 col = ringCol * _Color.rgb * _Brightness * a;
                UNITY_APPLY_FOG_COLOR( i.fogCoord , col , float4( 0 , 0 , 0 , 0 ) ); // additive : fades to nothing in fog
                return float4( col , a );
            }
            ENDCG
        }
    }
}
