/*

    BirdCapture's gamepad overlay ( see CaptureGamepadOverlay.cs ).

    Pass 0  draws the controller into its own texture : the art's alpha is the shape , the vertex
            colour is the colour ( so line art comes out white , the body black ) . The texture
            ends up premultiplied
    Pass 1  lays that texture over a finished frame ( pixel coordinates , after post processing )
    Pass 2  the same from a command buffer inside a camera , before its post processing ( the
            quad is already in clip space )
    Pass 3  the drawn controller over a soft dark shadow of itself ( its alpha blurred ) , so the
            white lines read over anything
    Pass 4  rubs out : what's under the shape goes ( the Bird Face outline is its body traced round ,
            then the body taken out )

*/
Shader "Hidden/BirdCaptureOverlay"
{
    Properties
    {
        _MainTex ( "Texture" , 2D ) = "white" {}
        _Opacity ( "Opacity" , Float ) = 1
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4    _MainTex_TexelSize;
    float     _Opacity;
    float     _ShadowRadius; // texture pixels
    float     _Shadow;       // how dark

    struct appdata
    {
        float4 vertex : POSITION;
        float2 uv     : TEXCOORD0;
        float4 color  : COLOR;
    };

    struct v2f
    {
        float4 pos   : SV_POSITION;
        float2 uv    : TEXCOORD0;
        float4 color : COLOR;
    };

    v2f vert( appdata v )
    {
        v2f o;
        o.pos   = UnityObjectToClipPos( v.vertex );
        o.uv    = v.uv;
        o.color = v.color;
        return o;
    }

    v2f vertClip( appdata v )
    {
        v2f o;
        o.pos    = float4( v.vertex.xy , 0 , 1 );
        o.pos.y *= _ProjectionParams.x; // flipped when drawing into a texture on DirectX
        o.uv     = v.uv;
        o.color  = v.color;
        return o;
    }

    float4 fragShape( v2f i ) : SV_Target
    {
        return float4( i.color.rgb , i.color.a * tex2D( _MainTex , i.uv ).a );
    }

    float4 fragComposite( v2f i ) : SV_Target
    {
        return tex2D( _MainTex , i.uv ) * _Opacity;
    }

    // a disc of taps , golden angle spiral , heavier in the middle
    float4 fragShadow( v2f_img i ) : SV_Target
    {
        float4 s = tex2D( _MainTex , i.uv );
        float  a = 0 , w = 0;

        for ( int k = 0; k < 32; k++ ) {
            float  r  = sqrt( ( k + .5 ) / 32. );
            float  an = k * 2.39996;
            float2 o  = float2( cos( an ) , sin( an ) ) * r * _ShadowRadius * _MainTex_TexelSize.xy;
            float  wt = 1. - r * .8;
            a += tex2D( _MainTex , i.uv + o ).a * wt;
            w += wt;
        }

        float shadow = saturate( a / w * _Shadow );
        return s + float4( 0 , 0 , 0 , shadow ) * ( 1. - s.a ); // premultiplied , the shape over its shadow
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha , One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragShape
            ENDCG
        }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ColorMask RGB

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragComposite
            ENDCG
        }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ColorMask RGB

            CGPROGRAM
            #pragma vertex vertClip
            #pragma fragment fragComposite
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragShadow
            ENDCG
        }

        Pass
        {
            Blend Zero OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragShape
            ENDCG
        }
    }
}
