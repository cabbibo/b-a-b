Shader "PostProcessing/ColorFinish"
{
    /*
     * One pass each for WhiteBalanceEffect , SplitToningEffect , LutEffect , HalftoneEffect ( separate effects so
     * they can be put in any order in PostParameters ) :
     *
     *  0 white balance : the post stack's own ( temperature / tint -> lms scale , done in linear )
     *  1 split toning  : URP's , soft light towards one colour in the shadows and another in the highlights
     *  2 LUT           : a standard strip LUT ( width = height * height ) , lerped in by contribution
     *  3 halftone      : dots on a rotated grid , one grid per ink. Mono = ink on paper , CMYK = four inks
     *
     * all but the white balance happen in gamma ( display ) space , which is the space LUTs are made in and the
     * one URP split tones in. Colours come in with SetVector so they stay as picked
     */

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;

    float3 _ColorBalance;

    float4 _SplitShadows;
    float4 _SplitHighlights;
    float  _SplitBalance;

    sampler2D _Lut;
    float3    _LutParams; // 1 / width , 1 / height , height - 1
    float     _LutContribution;

    float  _HalftoneSize;
    float  _HalftoneAngle;
    float  _HalftoneCMYK;
    float4 _HalftoneInk;
    float4 _HalftonePaper;
    float  _HalftoneBlend;
    float  _HalftoneSoftness;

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


    float3 ToGamma( float3 c )
    {
        #ifdef UNITY_COLORSPACE_GAMMA
        return c;
        #else
        return LinearToGammaSpace( max( c , 0 ) );
        #endif
    }

    float3 ToLinear( float3 c )
    {
        #ifdef UNITY_COLORSPACE_GAMMA
        return c;
        #else
        return GammaToLinearSpace( c );
        #endif
    }

    float4 Sample( float2 uv )
    {
        return tex2Dlod( _MainTex , float4( uv , 0 , 0 ) );
    }


    // ---------------------------------------------------------------- white balance

    // the post stack's ( Colors.hlsl )
    static const float3x3 LIN_2_LMS_MAT = {
        3.90405e-1 , 5.49941e-1 , 8.92632e-3 ,
        7.08416e-2 , 9.63172e-1 , 1.35775e-3 ,
        2.31082e-2 , 1.28021e-1 , 9.36245e-1
    };

    static const float3x3 LMS_2_LIN_MAT = {
        2.85847e+0 , -1.62879e+0 , -2.48910e-2 ,
        -2.10182e-1 , 1.15820e+0 , 3.24281e-4 ,
        -4.18120e-2 , -1.18169e-1 , 1.06867e+0
    };

    float4 FragWhiteBalance( VaryingsDefault i ) : SV_Target
    {
        float4 c = Sample( i.texcoord );
        c.rgb = mul( LMS_2_LIN_MAT , mul( LIN_2_LMS_MAT , c.rgb ) * _ColorBalance );
        return c;
    }


    // ---------------------------------------------------------------- split toning

    // URP's
    float3 SoftLight( float3 base , float3 blend )
    {
        float3 r1 = 2.0 * base * blend + base * base * ( 1.0 - 2.0 * blend );
        float3 r2 = sqrt( base ) * ( 2.0 * blend - 1.0 ) + 2.0 * base * ( 1.0 - blend );
        float3 t  = step( 0.5 , blend );
        return r2 * t + ( 1.0 - t ) * r1;
    }

    float4 FragSplitToning( VaryingsDefault i ) : SV_Target
    {
        float4 c = Sample( i.texcoord );
        float3 g = ToGamma( c.rgb );

        float  t          = saturate( Luminance( saturate( g ) ) + _SplitBalance );
        float3 shadows    = lerp( .5 , _SplitShadows.rgb , 1 - t );
        float3 highlights = lerp( .5 , _SplitHighlights.rgb , t );
        g = SoftLight( g , shadows );
        g = SoftLight( max( g , 0 ) , highlights );

        return float4( ToLinear( g ) , c.a );
    }


    // ---------------------------------------------------------------- LUT

    // the post stack's ApplyLut2D , strip format where width = height * height
    float3 ApplyLut2D( float3 uvw )
    {
        float3 so = _LutParams;
        uvw.z *= so.z;
        float shift = floor( uvw.z );
        uvw.xy = uvw.xy * so.z * so.xy + so.xy * 0.5;
        uvw.x += shift * so.y;
        return lerp(
            tex2Dlod( _Lut , float4( uvw.xy , 0 , 0 ) ).rgb ,
            tex2Dlod( _Lut , float4( uvw.xy + float2( so.y , 0 ) , 0 , 0 ) ).rgb ,
            uvw.z - shift );
    }

    float4 FragLut( VaryingsDefault i ) : SV_Target
    {
        float4 c = Sample( i.texcoord );
        float3 g = ToGamma( c.rgb );
        g = lerp( g , ApplyLut2D( saturate( g ) ) , _LutContribution );
        return float4( ToLinear( g ) , c.a );
    }


    // ---------------------------------------------------------------- halftone

    float2 Rotate( float2 p , float a )
    {
        float s = sin( a );
        float c = cos( a );
        return float2( c * p.x - s * p.y , s * p.x + c * p.y );
    }

    // how much of one ink the colour wants. 0 - 2 = c m y , 3 = k , anything else = mono ( darkness )
    float InkAmount( float3 g , int ink )
    {
        g = saturate( g );
        float  k   = 1 - max( g.r , max( g.g , g.b ) );
        float3 cmy = ( 1 - g - k ) / max( 1 - k , .0001 );

        if ( ink == 0 ) return cmy.x;
        if ( ink == 1 ) return cmy.y;
        if ( ink == 2 ) return cmy.z;
        if ( ink == 3 ) return k;
        return 1 - Luminance( g );
    }

    // 0 - 1 coverage of this pixel by its cell's dot , on a grid turned by angle. The dot's size comes
    // from the colour at the middle of the cell , so every dot is round
    float HalftoneDot( float2 px , float angle , int ink )
    {
        float cell = max( _HalftoneSize * _ScreenParams.y / 1080 , 1 );

        float2 p      = Rotate( px , angle ) / cell;
        float2 center = floor( p ) + .5;
        float2 local  = p - center;

        float2 centerUV = Rotate( center * cell , -angle ) / _ScreenParams.xy;
        float  amount   = InkAmount( ToGamma( Sample( centerUV ).rgb ) , ink );

        float r  = sqrt( amount ) * .7071; // a full cell's dot just touches its neighbours
        float aa = max( .75 / cell , _HalftoneSoftness * .5 );
        return 1 - smoothstep( r - aa , r + aa , length( local ) );
    }

    float4 FragHalftone( VaryingsDefault i ) : SV_Target
    {
        float4 c  = Sample( i.texcoord );
        float3 g  = ToGamma( c.rgb );
        float2 px = i.texcoord * _ScreenParams.xy;
        float  a  = radians( _HalftoneAngle );
        float3 ht;

        if ( _HalftoneCMYK > .5 )
        {
            // the printing angles : c 15 , m 75 , y 0 , k 45 , all turned with the angle
            float cy = HalftoneDot( px , a - radians( 30 ) , 0 );
            float ma = HalftoneDot( px , a + radians( 30 ) , 1 );
            float ye = HalftoneDot( px , a - radians( 45 ) , 2 );
            float k  = HalftoneDot( px , a , 3 );

            // each ink takes away the light it absorbs
            ht = _HalftonePaper.rgb
                 * ( 1 - cy * float3( 1 , 0 , 0 ) )
                 * ( 1 - ma * float3( 0 , 1 , 0 ) )
                 * ( 1 - ye * float3( 0 , 0 , 1 ) )
                 * ( 1 - k );
        }
        else
        {
            ht = lerp( _HalftonePaper.rgb , _HalftoneInk.rgb , HalftoneDot( px , a , 4 ) );
        }

        g = lerp( g , ht , _HalftoneBlend );
        return float4( ToLinear( g ) , c.a );
    }
    ENDCG


    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragWhiteBalance
            ENDCG
        }

        Pass // 1
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragSplitToning
            ENDCG
        }

        Pass // 2
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragLut
            ENDCG
        }

        Pass // 3
        {
            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragHalftone
            #pragma target 3.5
            ENDCG
        }
    }
}
