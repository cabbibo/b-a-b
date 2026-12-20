/*
    The blur / metaball looks for the splats ( PlaceParticlesOnDepthMap , splat look ). The splats are drawn off to the side first
    ( BasicDebug pass 1 ) into :
      _SplatLookColor : premultiplied colour , coverage
      _SplatLookDepth : eye depth * coverage , coverage
    then :
      pass 0 : blur ( either one , along _BlurDir )
      pass 1 : depth wise blur , for the metaballs : splats far apart in depth don't melt into one another
      pass 2 : a normal map from the blurred depth ( -> _SplatNormals , world normal + mask in alpha ) , the metaball's shape
      pass 3 : blur composite , over the scene ( no depth : see _ForegroundMode )
      pass 4 : metaball composite , shaded with _SplatNormals , over the scene
    The metaball composite writes its depth out ( SV_Depth ) and depth tests it. The blur one has no depth , it keeps the
    foreground in front by looking ( _ForegroundMode ).

    Same idea as CheapMetaballs in analog snowboarding , just built in pipeline , and with coverage carried along so the
    blobs merge ( the blurred coverage is the metaball field , _Threshold is where its surface is )
*/
Shader "Splats/SplatLook"
{
    Properties
    {
        [Header(Blur)]
        _BlurSize("Blur Size ( texels per tap )", Range(0, 8)) = 1.5
        _DepthSigma("Depth Sigma ( metaball : how much a depth gap stops the blur )", Float) = 1
        _DepthFalloff("Depth Falloff ( far splats blur less )", Float) = 0

        [Header(Metaball Shape)]
        _Threshold("Threshold", Range(0, 1)) = .35
        _EdgeSoftness("Edge Softness", Range(0.001, .5)) = .05
        _EdgeRound("Edge Round", Range(0, 4)) = 1.5
        _EdgeRoundWidth("Edge Round Width", Range(0.01, 1)) = .4

        [Header(Metaball Shading)]
        _Shading("Shading ( 0 is the flat splat colour )", Range(0, 1)) = 1
        _LightColor("Light Colour", Color) = (1, 1, 1, 1)
        _LightWrap("Light Wrap", Range(0, 1)) = .5
        _Ambient("Ambient", Range(0, 1)) = .35
        _SpecTint("Specular Colour", Color) = (1, 1, 1, 1)
        _SpecStrength("Specular Strength", Range(0, 4)) = .6
        _SpecPower("Specular Power", Float) = 32
        _RimColor("Rim Colour", Color) = (1, 1, 1, 1)
        _RimStrength("Rim Strength", Range(0, 2)) = .3
        _RimPower("Rim Power", Float) = 4
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;

    sampler2D _SplatLookColor;
    sampler2D _SplatLookDepth;
    sampler2D _SplatNormals;

    // blur composite , keeping the foreground ( bird , crystals .. ) in front without any depth test :
    //   0 : nothing kept ( background drawn , the splats go over all of it )
    //   1 : outline only : wherever the foreground depth ( PlaceParticlesOnDepthMap ) is what the scene shows
    //   2 : background off : wherever the camera's depth has anything ( only the foreground's drawn )
    float     _ForegroundMode;
    sampler2D _SplatForegroundDepth;
    sampler2D _CameraDepthTexture;

    float4   _SplatTexel;       // 1 / w , 1 / h , w , h of the look textures
    float2   _BlurDir;
    float4   _SplatProj;        // camera projection m00 , m11
    float4x4 _SplatCamToWorld;
    float4   _SplatLightDir;

    float _BlurSize;
    float _DepthSigma;
    float _DepthFalloff;

    float _Threshold;
    float _EdgeSoftness;
    float _EdgeRound;
    float _EdgeRoundWidth;

    float  _Shading;
    float4 _LightColor;
    float  _LightWrap;
    float  _Ambient;
    float4 _SpecTint;
    float  _SpecStrength;
    float  _SpecPower;
    float4 _RimColor;
    float  _RimStrength;
    float  _RimPower;


    // the composites : the big triangle , same as the outline effect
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


    // ( eye depth * coverage , coverage ) -> eye depth
    float EyeDepth( float2 s ) { return s.r / max( s.g , 1e-4 ); }

    // view space position from a uv + eye depth ( camera looks down -z )
    float3 ViewPos( float2 uv , float eye )
    {
        float2 ndc = uv * 2 - 1;
        return float3( ndc.x / _SplatProj.x , ndc.y / _SplatProj.y , -1 ) * eye;
    }

    // eye depth -> what's in the depth buffer
    float RawDepth( float eye ) { return ( 1.0 / eye - _ZBufferParams.w ) / _ZBufferParams.z; }


    static const int BLUR_TAPS = 4;

    // pass 0 : plain , everything's premultiplied so this is all it takes
    float4 FragBlur( v2f_img i ) : SV_Target
    {
        float2 stepUV = _BlurDir * _SplatTexel.xy * _BlurSize;

        float4 sum  = 0;
        float  wsum = 0;

        for ( int k = -BLUR_TAPS; k <= BLUR_TAPS; k++ )
        {
            float w = exp( -k * k / 8.0 );
            sum  += tex2D( _MainTex , i.uv + stepUV * k ) * w;
            wsum += w;
        }

        return sum / wsum;
    }

    // pass 1 : depth wise ( bilateral ) , on _SplatLookDepth. Empty pixels still count , they're what pull the coverage
    // down at the edges ( the metaball falloff )
    float4 FragBlurDepth( v2f_img i ) : SV_Target
    {
        float2 c  = tex2D( _MainTex , i.uv ).rg;
        float  dc = EyeDepth( c );

        float  depthScale = c.g > 1e-4 ? 1.0 / max( 1.0 + dc * _DepthFalloff , .0001 ) : 1;
        float2 stepUV     = _BlurDir * _SplatTexel.xy * _BlurSize * depthScale;

        float2 sum  = 0;
        float  wsum = 0;

        for ( int k = -BLUR_TAPS; k <= BLUR_TAPS; k++ )
        {
            float2 s = tex2D( _MainTex , i.uv + stepUV * k ).rg;
            float  w = exp( -k * k / 8.0 );

            if ( s.g > 1e-4 && c.g > 1e-4 )
            {
                w *= exp( -abs( EyeDepth( s ) - dc ) * _DepthSigma );
            }

            sum  += s * w;
            wsum += w;
        }

        return float4( sum / wsum , 0 , 0 );
    }

    // pass 2 : the normal map. The blurred depth gives the surface , the blurred coverage gives the outline ( _Threshold )
    // and rounds the normals off toward it ( _EdgeRound ) so every blob reads as a blob , not a flat card
    float4 FragNormals( v2f_img i ) : SV_Target
    {
        float2 dx = float2( _SplatTexel.x , 0 );
        float2 dy = float2( 0 , _SplatTexel.y );

        float2 sc = tex2D( _MainTex , i.uv ).rg;
        float  mask = smoothstep( _Threshold - _EdgeSoftness , _Threshold + _EdgeSoftness , sc.g );

        if ( mask <= 0 )
        {
            return float4( .5 , .5 , 1 , 0 );
        }

        float2 sr = tex2D( _MainTex , i.uv + dx ).rg;
        float2 sl = tex2D( _MainTex , i.uv - dx ).rg;
        float2 su = tex2D( _MainTex , i.uv + dy ).rg;
        float2 sd = tex2D( _MainTex , i.uv - dy ).rg;

        float3 pc = ViewPos( i.uv , EyeDepth( sc ) );

        // a neighbour with nothing in it has no depth , so it borrows the centre's
        float3 pr = sr.g > 1e-3 ? ViewPos( i.uv + dx , EyeDepth( sr ) ) : pc;
        float3 pl = sl.g > 1e-3 ? ViewPos( i.uv - dx , EyeDepth( sl ) ) : pc;
        float3 pu = su.g > 1e-3 ? ViewPos( i.uv + dy , EyeDepth( su ) ) : pc;
        float3 pd = sd.g > 1e-3 ? ViewPos( i.uv - dy , EyeDepth( sd ) ) : pc;

        float3 dpdx = pr - pl;
        float3 dpdy = pu - pd;

        float3 n = normalize( -pc );

        if ( length( dpdx ) > 1e-6 && length( dpdy ) > 1e-6 )
        {
            n = normalize( cross( dpdx , dpdy ) );

            if ( dot( n , -pc ) < 0 )
            {
                n = -n;
            }
        }

        // out from the middle of the blob ( down the coverage ) , more the closer to the edge
        float2 coverageGrad = float2( sr.g - sl.g , su.g - sd.g );

        if ( length( coverageGrad ) > 1e-5 )
        {
            float edge = 1 - saturate( ( sc.g - _Threshold ) / _EdgeRoundWidth );
            n = normalize( n + float3( -normalize( coverageGrad ) , 0 ) * edge * _EdgeRound );
        }

        float3 worldNormal = normalize( mul( (float3x3)_SplatCamToWorld , n ) );

        return float4( worldNormal * .5 + .5 , mask );
    }


    struct FragOut
    {
        float4 color : SV_Target;
        float  depth : SV_Depth;
    };

    float IsFar( float raw )
    {
        #if UNITY_REVERSED_Z
        return raw <= 1e-6 ? 1 : 0;
        #else
        return raw >= 1 - 1e-6 ? 1 : 0;
        #endif
    }

    // pass 3 : the blurred splats laid over the screen , no depth at all ( see _ForegroundMode )
    float4 FragCompositeBlur( VaryingsDefault i ) : SV_Target
    {
        float2 uv = i.texcoord;
        float4 c  = tex2D( _SplatLookColor , uv );
        clip( c.a - .002 );

        if ( _ForegroundMode > 1.5 )
        {
            if ( IsFar( tex2D( _CameraDepthTexture , uv ).r ) < .5 ) discard;
        }
        else if ( _ForegroundMode > .5 )
        {
            float fg    = tex2D( _SplatForegroundDepth , uv ).r;
            float scene = tex2D( _CameraDepthTexture , uv ).r;
            if ( IsFar( fg ) < .5 && LinearEyeDepth( fg ) <= LinearEyeDepth( scene ) * 1.01 + .05 ) discard;
        }

        return c;
    }

    // pass 4
    FragOut FragCompositeMetaball( VaryingsDefault i )
    {
        float4 nt = tex2D( _SplatNormals , i.texcoord );
        clip( nt.a - .002 );

        float3 n = normalize( nt.xyz * 2 - 1 );

        float4 c    = tex2D( _SplatLookColor , i.texcoord );
        float3 base = c.rgb / max( c.a , 1e-4 );

        float  eye     = EyeDepth( tex2D( _SplatLookDepth , i.texcoord ).rg );
        float3 viewPos = ViewPos( i.texcoord , eye );

        float3 V = normalize( mul( (float3x3)_SplatCamToWorld , -viewPos ) );
        float3 L = normalize( _SplatLightDir.xyz );

        float diffuse = saturate( ( dot( n , L ) + _LightWrap ) / ( 1 + _LightWrap ) );
        float spec    = pow( saturate( dot( n , normalize( L + V ) ) ) , _SpecPower ) * _SpecStrength;
        float rim     = pow( 1 - saturate( dot( n , V ) ) , _RimPower ) * _RimStrength;

        float3 shaded = base * _LightColor.rgb * lerp( _Ambient , 1 , diffuse ) + _SpecTint.rgb * spec + _RimColor.rgb * rim;
        float3 col    = lerp( base , shaded , _Shading );

        FragOut o;
        o.color = float4( col * nt.a , nt.a );
        o.depth = RawDepth( eye );
        return o;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragBlur
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragBlurDepth
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragNormals
            ENDCG
        }

        Pass
        {
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragCompositeBlur
            ENDCG
        }

        Pass
        {
            ZTest LEqual
            ZWrite On
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragCompositeMetaball
            ENDCG
        }
    }
}
