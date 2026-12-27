// the ring going out when you ping ( WindPing.cs ) : a thin ribbon round you , at your height
Shader "Special/windPingRing"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM

            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            float3 _Centre;
            float  _Radius;
            float  _Fade;
            int    _Segments;

            struct varyings
            {
                float4 pos    : SV_POSITION;
                float  across : TEXCOORD0;
            };

            varyings vert( uint id : SV_VertexID )
            {
                varyings o;

                uint corner = id % 6;
                bool next   = corner == 1 || corner == 2 || corner == 4;
                bool top    = corner == 2 || corner == 4 || corner == 5;

                float angle = float( id / 6 + ( next ? 1 : 0 ) ) / _Segments * 6.28318;
                o.across    = top ? 1 : -1;

                float3 worldPos = _Centre + float3( cos( angle ) * _Radius , o.across * ( .22 + _Radius * .0035 ) , sin( angle ) * _Radius );
                o.pos           = mul( UNITY_MATRIX_VP , float4( worldPos , 1 ) );

                return o;
            }

            float4 frag( varyings v ) : SV_Target
            {
                float a = 1 - abs( v.across );

                float4 col;
                col.rgb = lerp( float3( .09 , .05 , .13 ) , 1 , smoothstep( .25 , .45 , a ) );
                #ifndef UNITY_COLORSPACE_GAMMA
                col.rgb = GammaToLinearSpace( col.rgb );
                #endif
                col.a   = smoothstep( 0 , .3 + fwidth( v.across ) , a ) * _Fade * .95;
                return col;
            }

            ENDCG
        }
    }
    Fallback Off
}
