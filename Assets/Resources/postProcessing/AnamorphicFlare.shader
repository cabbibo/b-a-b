Shader "PostProcessing/AnamorphicFlare"
{
    /*
     * the anamorphic lens flare ( AnamorphicFlareEffect.cs ) : the bright parts stretched sideways into streaks.
     *   0 : the bright parts , into a short low texture
     *   1 : blurred sideways , _AnamorphicStep texels apart ( doubling each pass )
     *   2 : the streaks added back over the picture , tinted
     */

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

    sampler2D _MainTex;
    float4    _MainTex_TexelSize;
    sampler2D _AnamorphicStreak;
    float     _AnamorphicIntensity;
    float     _AnamorphicThreshold;
    float     _AnamorphicKnee;
    float     _AnamorphicStep;
    float4    _AnamorphicTint;
    float     _AnamorphicRainbow;

    struct AttributesDefault
    {
        float3 vertex : POSITION;
    };

    struct VaryingsDefault
    {
        float4 vertex : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    VaryingsDefault Vert( AttributesDefault v )
    {
        VaryingsDefault o;
        o.vertex = float4( v.vertex.xy , 0 , 1 );
        o.uv     = ( v.vertex.xy + 1 ) * .5;
        #if UNITY_UV_STARTS_AT_TOP
        o.uv = o.uv * float2( 1 , -1 ) + float2( 0 , 1 );
        #endif
        return o;
    }

    // the bright parts , with a soft knee around the threshold
    float4 FragBright( VaryingsDefault i ) : SV_Target
    {
        float3 col  = tex2D( _MainTex , i.uv ).rgb;
        float  b    = max( col.r , max( col.g , col.b ) );
        float  knee = max( _AnamorphicKnee , .0001 );
        float  soft = clamp( b - _AnamorphicThreshold + knee , 0 , 2 * knee );
        soft = soft * soft / ( 4 * knee );
        float  keep = max( soft , b - _AnamorphicThreshold ) / max( b , .0001 );
        return float4( col * keep , 1 );
    }

    // sideways , 7 taps _AnamorphicStep texels apart
    float4 FragStreak( VaryingsDefault i ) : SV_Target
    {
        float  dx  = _MainTex_TexelSize.x * _AnamorphicStep;
        float3 sum = 0;
        float  w   = 0;
        [unroll] for ( int k = -3; k <= 3; k++ ) {
            float kw = 4 - abs( k );
            sum += tex2D( _MainTex , i.uv + float2( dx * k , 0 ) ).rgb * kw;
            w   += kw;
        }
        return float4( sum / w , 1 );
    }

    float4 FragComposite( VaryingsDefault i ) : SV_Target
    {
        float3 col    = tex2D( _MainTex , i.uv ).rgb;
        float3 streak = tex2D( _AnamorphicStreak , i.uv ).rgb;

        // the rainbow : dimmer streak = further out from the light , so it runs the colours outward
        float  fade = saturate( 1 - length( streak ) );
        float3 tint = _AnamorphicTint.rgb * lerp( 1 , zucconi( fade ) * 1.5 , _AnamorphicRainbow );

        col += streak * tint * _AnamorphicIntensity;
        return float4( col , 1 );
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBright
            ENDCG
        }

        Pass // 1
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment FragStreak
            ENDCG
        }

        Pass // 2
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment FragComposite
            ENDCG
        }
    }
}
