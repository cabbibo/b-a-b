Shader "PostProcessing/OutlineEffect"
{
    /*
     * Outline (OutlineEffect.cs). For each pixel, look at its 4 neighbours `thickness` pixels away :
     *
     *  - depth edge : the biggest depth jump to a neighbour, as a fraction of this pixel's
     *    distance (so far away things don't outline everything, close things aren't missed)
     *  - colour edge : the biggest brightness jump to a neighbour
     *
     * past their thresholds (soft over `softness`), faded in / out by distance, then mixed
     * toward the outline colour.
     *
     * Soft line ( _SoftStrength > 0 ) : under the sharp one , the same depth edge looked for in 3 rings of
     * 8 samples out to _SoftThickness , closer rings count more , so it spreads into a soft halo.
     *
     * _OnlyOutline = 1 ( the splats' "only render background outline" ) : everything that isn't an edge
     * becomes _BackgroundColor , so just the outlines of the scene are left.
     */

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;

    // HalftoneEffect's copy of the picture from before its dots. When the outline runs after the halftone it finds
    // its colour edges ( and colour from scene ) in that , so it outlines the scene , not every dot
    sampler2D _HalftoneCleanTex;
    float     _UseHalftoneClean;
    sampler2D _CameraDepthTexture;

    float4 _OutlineColor;
    float  _Strength;
    float  _Thickness;
    float  _DepthThreshold;
    float  _ColorThreshold;
    float  _ColorImportance;
    float  _Softness;
    float  _StartDistance;
    float  _EndDistance;
    float  _DistanceFade;
    float  _OutlineSky;
    float  _OnlyOutline;
    float  _SoftStrength;
    float4 _SoftColor;
    float  _SoftThickness;
    float  _FrameFade;
    float  _ColorFromScene; // 0 = the outline colours , 1 = the scene's own colour under the line
    float  _ColorMultiplier; // times both line colours ( after the scene's mixed in )

    // wobbly lines : where the edges are looked for is pushed around by noise
    float _NoiseSize;      // noise cells per screen height
    float _NoiseSpeed;
    float _NoisePower;     // how far , pixels at 1080p. 0 = off
    float _NoiseAnimateOn; // 0 : moves smoothly. 2 : on twos ( a new step every 2 frames at 24 fps ) , 3 : on threes ..

    sampler2D _ForegroundDepth;
    float     _HasForeground;
    float4 _BackgroundColor;


    float OutlineEyeDepth( float z )
    {
        return rcp( _ZBufferParams.z * z + _ZBufferParams.w );
    }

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

    // pass 1 : for a plain Blit ( a 0..1 quad through the matrices , not the stack's big triangle )
    struct AttributesBlit
    {
        float4 vertex : POSITION;
        float2 uv : TEXCOORD0;
    };

    VaryingsDefault VertBlit( AttributesBlit v )
    {
        VaryingsDefault o;
        o.vertex   = UnityObjectToClipPos( v.vertex );
        o.texcoord = v.uv;
        return o;
    }


    float Depth( float2 uv ) { return OutlineEyeDepth( tex2D( _CameraDepthTexture , uv ).r ); }

    float3 SceneColor( float2 uv ) { return _UseHalftoneClean > .5 ? tex2D( _HalftoneCleanTex , uv ).rgb : tex2D( _MainTex , uv ).rgb; }

    float Brightness( float2 uv ) { return dot( SceneColor( uv ) , float3( .299 , .587 , .114 ) ); }

    // the sky is at the far plane
    float IsSky( float d ) { return d > _ProjectionParams.z * .99 ? 1 : 0; }


    float OutlineHash( float2 p ) { return frac( sin( dot( p , float2( 127.1 , 311.7 ) ) ) * 43758.5453 ); }

    float OutlineValueNoise( float2 p )
    {
        float2 i = floor( p );
        float2 f = frac( p );
        f = f * f * ( 3 - 2 * f );

        return lerp( lerp( OutlineHash( i ) , OutlineHash( i + float2( 1 , 0 ) ) , f.x ) ,
                     lerp( OutlineHash( i + float2( 0 , 1 ) ) , OutlineHash( i + 1 ) , f.x ) , f.y );
    }

    float2 NoisyUV( float2 uv )
    {
        if ( _NoisePower <= 0 ) return uv;

        float t = _Time.y;

        if ( _NoiseAnimateOn > 0 )
        {
            float step = _NoiseAnimateOn / 24.0;
            t = floor( t / step ) * step;
        }

        float2 p = uv * float2( _ScreenParams.x / _ScreenParams.y , 1 ) * _NoiseSize + t * _NoiseSpeed;
        float2 n = float2( OutlineValueNoise( p ) , OutlineValueNoise( p + 17.3 ) ) * 2 - 1;

        return uv + n * _NoisePower * ( _ScreenParams.y / 1080.0 ) / _ScreenParams.xy;
    }


    // how much sharp line ( edge ) and soft line ( softEdge ) this pixel gets. useColor = 0 : depth edges only
    void Edges( float2 uv , float useColor , out float edge , out float softEdge )
    {
        uv = NoisyUV( uv );

        // thickness in pixels at 1080p, so it looks the same at any resolution
        float2 px = _Thickness * ( _ScreenParams.y / 1080.0 ) / _ScreenParams.xy;

        float2 offsets[4] = { float2( px.x , 0 ) , float2( -px.x , 0 ) , float2( 0 , px.y ) , float2( 0 , -px.y ) };

        float d      = Depth( uv );
        float b      = Brightness( uv );
        float nearD  = d;
        float depthJ = 0;
        float colorJ = 0;
        float sky    = IsSky( d );

        for ( int i = 0; i < 4; i++ )
        {
            float nd = Depth( uv + offsets[i] );

            // against the sky : only counts if we want outlines on the sky
            float skyJump = abs( IsSky( nd ) - IsSky( d ) );

            if ( skyJump < .5 || _OutlineSky > .5 )
            {
                depthJ = max( depthJ , abs( nd - d ) / max( min( nd , d ) , .0001 ) );
                sky = min( sky , IsSky( nd ) );
            }

            nearD  = min( nearD , nd );
            colorJ = max( colorJ , abs( Brightness( uv + offsets[i] ) - b ) );
        }

        float soft      = max( _Softness , .0001 );
        float depthEdge = smoothstep( _DepthThreshold , _DepthThreshold + soft , depthJ );
        float colorEdge = smoothstep( _ColorThreshold , _ColorThreshold + soft , colorJ ) * _ColorImportance * ( 1 - sky ) * useColor;
        edge            = saturate( max( depthEdge , colorEdge ) );

        // only between start and end distance, faded at both ends (by the nearest side of the edge)
        float fade = max( _DistanceFade , .0001 );
        edge *= saturate( ( nearD - _StartDistance ) / fade + 1 ) * saturate( ( _EndDistance - nearD ) / fade );

        // soft line : depth edges out to _SoftThickness , fading with distance from the edge
        softEdge = 0;
        if ( _SoftStrength > 0 )
        {
            float2 spx = _SoftThickness * ( _ScreenParams.y / 1080.0 ) / _ScreenParams.xy;

            for ( int ring = 1; ring <= 3; ring++ )
            {
                float r = ring / 3.0;
                for ( int k = 0; k < 8; k++ )
                {
                    float  a  = k * 0.785398 + ring * 0.39; // turn each ring a bit so it doesn't look like spokes
                    float2 o  = float2( cos( a ) , sin( a ) ) * spx * r;
                    float  nd = Depth( uv + o );

                    if ( abs( IsSky( nd ) - IsSky( d ) ) > .5 && _OutlineSky < .5 ) continue;

                    float j = abs( nd - d ) / max( min( nd , d ) , .0001 );
                    softEdge = max( softEdge , smoothstep( _DepthThreshold , _DepthThreshold + soft , j ) * ( 1.333 - r ) );
                }
            }

            softEdge = saturate( softEdge ) * saturate( ( nearD - _StartDistance ) / fade + 1 ) * saturate( ( _EndDistance - nearD ) / fade );
        }

        // fade off towards the edges of the screen ( same width on every side , in screen heights )
        if ( _FrameFade > 0 )
        {
            float2 e = min( uv , 1 - uv );
            e.x *= _ScreenParams.x / _ScreenParams.y;
            float f = smoothstep( 0 , _FrameFade , min( e.x , e.y ) );
            edge     *= f;
            softEdge *= f;
        }
    }

    float4 Frag( VaryingsDefault v ) : SV_Target
    {
        float2 uv    = v.texcoord;
        float4 color = tex2D( _MainTex , uv );

        float edge , softEdge;
        Edges( uv , 1 , edge , softEdge );

        float3 scene    = SceneColor( uv );
        float3 lineCol  = lerp( _OutlineColor.rgb , scene , _ColorFromScene ) * _ColorMultiplier;
        float3 softCol  = lerp( _SoftColor.rgb , scene , _ColorFromScene ) * _ColorMultiplier;

        color.rgb = lerp( color.rgb , _BackgroundColor.rgb , _OnlyOutline );
        color.rgb = lerp( color.rgb , softCol , softEdge * _SoftStrength * _SoftColor.a );
        color.rgb = lerp( color.rgb , lineCol , edge * _Strength * _OutlineColor.a );
        return color;
    }

    // splats , outline only background , in two steps around the splats :
    //   pass 2 ( before them ) : keep the foreground , the rest becomes the background colour with its depth pushed back
    //   pass 3 ( after them )  : the outlines laid over the top ( splats included ) , not over the foreground
    float IsForeground( float2 uv )
    {
        float sceneLin = OutlineEyeDepth( tex2D( _CameraDepthTexture , uv ).r );
        float fgLin    = OutlineEyeDepth( tex2D( _ForegroundDepth , uv ).r );

        // the foreground is what the scene shows here ( not something it's hidden behind )
        return _HasForeground > .5 && IsSky( fgLin ) < .5 && fgLin <= sceneLin * 1.01 + .05 ? 1 : 0;
    }

    struct FragOut
    {
        float4 color : SV_Target;
        float  depth : SV_Depth;
    };

    FragOut FragComposite( VaryingsDefault i )
    {
        float2 uv       = i.texcoord;
        float  sceneRaw = tex2D( _CameraDepthTexture , uv ).r;
        float  isFg     = IsForeground( uv );

        #if UNITY_REVERSED_Z
        float far = 0;
        #else
        float far = 1;
        #endif

        FragOut o;
        o.color = isFg > .5 ? tex2D( _MainTex , uv ) : float4( _BackgroundColor.rgb , 1 );
        o.depth = isFg > .5 ? sceneRaw : far;
        return o;
    }

    // premultiplied : soft line under the sharp line , over whatever's there ( Blend One OneMinusSrcAlpha )
    float4 FragOverlay( VaryingsDefault i ) : SV_Target
    {
        float2 uv = i.texcoord;
        if ( IsForeground( uv ) > .5 ) return 0;

        float edge , softEdge;
        Edges( uv , 1 , edge , softEdge ); // _MainTex is still the copy of the scene from before the splats

        float3 scene   = tex2D( _MainTex , uv ).rgb;
        float3 lineCol = lerp( _OutlineColor.rgb , scene , _ColorFromScene ) * _ColorMultiplier;
        float3 softCol = lerp( _SoftColor.rgb , scene , _ColorFromScene ) * _ColorMultiplier;

        float sa = saturate( softEdge * _SoftStrength * _SoftColor.a );
        float ea = saturate( edge * _Strength * _OutlineColor.a );

        float4 o;
        o.rgb = softCol * sa * ( 1 - ea ) + lineCol * ea;
        o.a   = 1 - ( 1 - sa ) * ( 1 - ea );
        return o;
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

        Pass
        {
            CGPROGRAM
            #pragma vertex VertBlit
            #pragma fragment Frag
            ENDCG
        }

        Pass
        {
            ZWrite On

            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragComposite
            ENDCG
        }

        Pass
        {
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex VertDefault
            #pragma fragment FragOverlay
            ENDCG
        }
    }
}
