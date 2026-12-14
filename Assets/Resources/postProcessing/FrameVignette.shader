Shader "PostProcessing/FrameVignette"
{
    /*
     * FrameVignette.cs. v = how much of the picture is left ( 1 at the centre , 0 at the edge ) , then
     * lerp from the vignette colour to the picture by v.
     *
     *  - round : the built in vignette's classic falloff ( same intensity / smoothness / roundness feel )
     *  - matches frame : distance to the nearest screen edge ( in screen heights , so every side
     *    fades the same width ) , fading over intensity * .5 , softened by smoothness
     */

    CGINCLUDE
    sampler2D _MainTex;

    float4 _VignetteColor;
    float  _Intensity;
    float  _Smoothness;
    float  _Roundness;
    float  _Rounded;
    float  _MatchesFrame;

    struct AttributesDefault
    {
        float3 vertex : POSITION;
    };

    struct VaryingsDefault
    {
        float4 vertex : SV_POSITION;
        float2 texcoord : TEXCOORD0;
    };

    VaryingsDefault VertDefault( AttributesDefault v )
    {
        VaryingsDefault o;
        o.vertex   = float4( v.vertex.xy , 0.0 , 1.0 );
        o.texcoord = ( v.vertex.xy + 1.0 ) * 0.5;

        #if UNITY_UV_STARTS_AT_TOP
        o.texcoord = o.texcoord * float2( 1.0 , -1.0 ) + float2( 0.0 , 1.0 );
        #endif

        return o;
    }


    float4 Frag( VaryingsDefault i ) : SV_Target
    {
        float2 uv     = i.texcoord;
        float4 color  = tex2D( _MainTex , uv );
        float  aspect = _ScreenParams.x / _ScreenParams.y;

        float v;

        if ( _MatchesFrame > .5 )
        {
            float2 e = min( uv , 1 - uv );
            e.x *= aspect;                            // into screen heights
            float d     = min( e.x , e.y );
            float width = max( _Intensity * .5 , .0001 );
            v = smoothstep( 0 , 1 , saturate( d / width ) );
            v = pow( v , lerp( 3 , .35 , _Smoothness ) ); // less smooth = harder edge
        }
        else
        {
            // same numbers the built in classic vignette uses
            float  roundness = ( 1 - _Roundness ) * 6 + _Roundness;
            float2 d = abs( uv - .5 ) * _Intensity * 3;
            d.x *= lerp( 1 , aspect , _Rounded );
            d = pow( saturate( d ) , roundness );
            v = pow( saturate( 1 - dot( d , d ) ) , _Smoothness * 5 );
        }

        color.rgb = lerp( _VignetteColor.rgb , color.rgb , v );
        return color;
    }
    ENDCG


    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            ENDCG
        }
    }
}
