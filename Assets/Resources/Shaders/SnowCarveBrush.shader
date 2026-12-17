// SnowCarve's brush , drawn over its carve texture ( terrain wide , 0 = untouched snow , 1 = pressed all the way down )
//  pass 0 : a line pressed in , from _From to _To ( uv ) , _RadiusUV wide , _Depth deep . Max : only ever deeper
//  pass 1 : the snow filling back in , everywhere , by _Refill
Shader "Hidden/SnowCarveBrush"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        float2 _From;
        float2 _To;
        float2 _RadiusUV;
        float  _Depth;
        float  _Refill;
        ENDCG

        Pass // 0
        {
            BlendOp Max
            Blend One One

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag( v2f_img i ) : SV_Target
            {
                // in radii , so it's round on a terrain that isn't square
                float2 q  = i.uv / _RadiusUV;
                float2 a  = _From / _RadiusUV;
                float2 ab = _To / _RadiusUV - a;
                float  h  = saturate( dot( q - a , ab ) / max( dot( ab , ab ) , 1e-8 ) );
                float  d  = length( q - a - ab * h );

                float s = saturate( 1 - d );
                s = s * s * ( 3 - 2 * s ); // a soft rounded bank , not a cut
                return s * _Depth;
            }
            ENDCG
        }

        Pass // 1
        {
            BlendOp RevSub
            Blend One One

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag( v2f_img i ) : SV_Target
            {
                return _Refill;
            }
            ENDCG
        }
    }
}
