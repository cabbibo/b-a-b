// What QuillGPUSelection.cs draws with ( clicking on + outlining quill gpu renderers in the Scene view ). Nothing in the game uses it.
Shader "Hidden/QuillGPUSelection"
{
    Properties { _MainTex( "" , 2D ) = "black" {} }

    SubShader
    {
        // 0 : which one it is , and how far away ( meters )
        Pass
        {
            Cull Off ZWrite On ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Id;
            float4 vert( float4 vertex : POSITION ) : SV_POSITION { return UnityObjectToClipPos( vertex ); }
            float4 frag( float4 at : SV_Position ) : SV_Target { return float4( _Id.r , LinearEyeDepth( at.z ) , 0 , 1 ); }
            ENDCG
        }

        // 1 : the outline , round everything drawn in _MainTex
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha , Zero One

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _OutlineColor;

            float4 frag( v2f_img i ) : SV_Target
            {
                float2 px = _MainTex_TexelSize.xy;
                float most = 0;
                for( int y = -2; y <= 2; y++ )
                    for( int x = -2; x <= 2; x++ )
                        if( x * x + y * y <= 5 ) most = max( most , tex2Dlod( _MainTex , float4( i.uv + float2( x , y ) * px , 0 , 0 ) ).r );
                float here = tex2Dlod( _MainTex , float4( i.uv , 0 , 0 ) ).r;
                return float4( _OutlineColor.rgb , saturate( most - here ) );
            }
            ENDCG
        }
    }
}
