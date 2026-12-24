// UI images in opal : the same screen space opal as the menu / tutorial text ( Bird Opal , Opal.cginc ) , in the
// sprite's shape ( its alpha ) . The image's colour only picks the look , like the text's : bright ( the yellow ) =
// Opal Darkness / Lit Brightness , dark ( the brown copies ) = Dim Darkness / Dim Brightness . Its alpha fades it.
// The Menu Controller keeps the _Opal values the same as the menu text's ( Tutorial Image Material ).
Shader "UI/Bird Opal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint ( only picks the look , and fades )", Color) = (1,1,1,1)

        [KeywordEnum(Fire, Crystal, Black)] _Opal ("Opal Version", Float) = 0
        _OpalBody           ("Opal Body Tint", Color) = (1,1,1,1)
        _OpalFire           ("Opal Fire", Range(0,8)) = 2
        _OpalScale          ("Opal Patch Scale", float) = 6
        _OpalEvenPatches    ("Opal Even Patches ( Crystal : 0 = tall streaks , 1 = 1:1 )", Range(0,1)) = 0
        _OpalRoundness      ("Opal Roundness", Range(0,1)) = .7
        _OpalDarkness       ("Opal Darkness", Range(0,1)) = 0
        _OpalDepth          ("Opal Depth", float) = .4
        _OpalSteps          ("Opal Trace Steps", Range(1,16)) = 8
        _OpalMilk           ("Opal Milkiness", Range(0,20)) = 3
        _OpalSharpness      ("Opal Flash Sharpness", Range(1,64)) = 10
        _OpalSpacing        ("Opal Colour Spread", Range(0,6)) = 2
        _OpalShimmer        ("Opal Shimmer", Range(0,1)) = .3
        _OpalShimmerSpeed   ("Opal Shimmer Speed", Range(0,4)) = .4
        _OpalScreenScale    ("Opal Screen Scale", float) = 10
        _OpalScreenEye      ("Opal Screen Eye Distance", Range(0.2,5)) = 1
        _OpalDimDarkness    ("Opal Dim Darkness", Range(0,1)) = 0
        _OpalLitBrightness  ("Opal Lit Brightness", Range(0,4)) = 1
        _OpalDimBrightness  ("Opal Dim Brightness", Range(0,4)) = 1
        _OpalLitContrast    ("Opal Lit Contrast", Range(-1,4)) = 0
        _OpalDimContrast    ("Opal Dim Contrast", Range(-1,4)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #pragma shader_feature_local _OPAL_FIRE _OPAL_CRYSTAL _OPAL_BLACK

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "../Chunks/Opal.cginc"

            sampler2D _MainTex;
            fixed4    _Color;
            float4    _ClipRect;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
                float4 world    : TEXCOORD1;
                float2 iri      : TEXCOORD2;  // screen heights from the middle , times Screen Scale
                float3 view     : TEXCOORD3;
            };

            v2f vert( appdata v )
            {
                v2f o;
                o.world  = v.vertex;
                o.vertex = UnityObjectToClipPos( v.vertex );
                o.uv     = v.uv;
                o.color  = v.color * _Color;

                // the same screen space as the text's ( _OpalScreen ) : -aspect/2 .. aspect/2 , -.5 .. .5
                float2 screen = o.vertex.xy / o.vertex.w * .5 * float2( _ScreenParams.x / _ScreenParams.y , 1 );
                o.iri  = screen * _OpalScreenScale;
                o.view = normalize( float3( -screen , -_OpalScreenEye ) );
                return o;
            }

            fixed4 frag( v2f i ) : SV_Target
            {
                float a = tex2D( _MainTex , i.uv ).a * i.color.a;
            #ifdef UNITY_UI_CLIP_RECT
                a *= UnityGet2DClipping( i.world.xy , _ClipRect );
            #endif
            #ifdef UNITY_UI_ALPHACLIP
                clip( a - .001 );
            #endif

                float3 view = normalize( i.view );
                view.z = -abs( view.z );
                float  st = _Time.y * _OpalShimmerSpeed;
                view = normalize( view + float3( sin( st ) , cos( st * .77 ) , 0 ) * _OpalShimmer * .3 );
                float3 rd = -view;

                float jitter = frac( 52.9829189 * frac( dot( i.vertex.xy , float2( .06711056 , .00583715 ) ) ) );
                float trans;
                float3 fire = OpalTrace( float3( i.iri , 0 ) , rd , float3( 0 , 0 , -1 ) , jitter , trans );

                // bright colour : the lit look , dark : the dim one ( as the text )
                float dim = saturate( ( 1 - max( i.color.r , max( i.color.g , i.color.b ) ) ) * 2 );
                float dark = lerp( _OpalDarkness , _OpalDimDarkness , dim );
                float3 opal = OpalBody() * _OpalBody.rgb * lerp( .35 , 1 , 1 - trans * .7 ) * ( 1 - dark * .9 )
                            + fire * _OpalFire * OpalFireScale() * ( 1 + dark );
                float contrast = lerp( _OpalLitContrast , _OpalDimContrast , dim );
                opal = pow( max( opal , 0 ) , max( 1 + dark + contrast , .05 ) );
                opal *= lerp( _OpalLitBrightness , _OpalDimBrightness , dim );

                return fixed4( opal , a );
            }
            ENDCG
        }
    }
}
