Shader "PostProcessing/Feedback"
{
    /*
     * FeedbackEffect.cs.
     *  pass 0 : the trail . The last trail ( _History ) read three times , red a little further out from the
     *           middle than green , blue a little further in ( Spread ) , all zoomed ( Zoom ) and drifted ( Drift ) ,
     *           tinted , faded ( Keep , from Fade Speed ) , with this frame : lighten ( max ) or mixed in
     *  pass 1 : the trail over this frame , by Amount
     */

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    sampler2D _History;
    sampler2D _FeedbackTrail;
    float     _Keep;
    float     _Amount;
    float     _Spread;
    float     _Zoom;
    float2    _Drift;
    float4    _Tint;
    float     _Lighten;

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

    // where in the last frame this pixel came from ( grown out = read nearer the middle )
    float2 From( float2 uv , float grow )
    {
        return .5 + ( uv - .5 ) / ( 1 + grow ) - _Drift;
    }

    // pass 0 : the trail
    float4 FragTrail( VaryingsDefault i ) : SV_Target
    {
        float2 uv  = i.texcoord;
        float4 src = tex2D( _MainTex , uv );

        float3 ghost;
        ghost.r = tex2D( _History , From( uv , _Zoom + _Spread ) ).r;
        ghost.g = tex2D( _History , From( uv , _Zoom ) ).g;
        ghost.b = tex2D( _History , From( uv , _Zoom - _Spread ) ).b;
        ghost *= _Tint.rgb;

        float3 lighten = max( src.rgb , ghost * _Keep );
        float3 mixed   = lerp( src.rgb , ghost , _Keep );
        return float4( lerp( mixed , lighten , _Lighten ) , 1 );
    }

    // pass 1 : over the picture
    float4 Frag( VaryingsDefault i ) : SV_Target
    {
        float2 uv    = i.texcoord;
        float4 src   = tex2D( _MainTex , uv );
        float3 trail = tex2D( _FeedbackTrail , uv ).rgb;

        float3 withTrail = lerp( trail , max( src.rgb , trail ) , _Lighten );
        return float4( lerp( src.rgb , withTrail , _Amount ) , src.a );
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragTrail
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment Frag
            ENDCG
        }
    }
}
