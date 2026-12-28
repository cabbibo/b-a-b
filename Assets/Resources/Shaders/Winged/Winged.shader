// Draws bats , cliff swallows , flying fish , mantas and bees. All the bending and the paint are in WingedCore.cginc ,
// which the phone page uses too. One draw per kind , made by WingedDraw.cs.
Shader "Birds/Winged"
{
    Properties
    {
        [HideInInspector] _SrcBlend ( "Src" , Float ) = 1
        [HideInInspector] _DstBlend ( "Dst" , Float ) = 0
    }

    CGINCLUDE
    #if defined( WINGED_SWALLOW )
        #define WINGED_KIND 1
    #elif defined( WINGED_FISH )
        #define WINGED_KIND 2
    #elif defined( WINGED_MANTA )
        #define WINGED_KIND 3
    #elif defined( WINGED_BEE )
        #define WINGED_KIND 4
    #else
        #define WINGED_KIND 0
    #endif
    #include "UnityCG.cginc"
    #include "WingedCore.cginc"

    UNITY_INSTANCING_BUFFER_START( Winged )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingBeat )     // phase , beat , fold left , fold right
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingBody )     // lift , pose , turn , luck
    #if WINGED_KIND == 0
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingHandL )    // where it's going , and how much
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingHandR )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingFootL )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingFootR )
    #endif
    UNITY_INSTANCING_BUFFER_END( Winged )

    struct appdata
    {
        float4 vertex : POSITION;       // the flat pattern , for bounds and previews
        float4 a : TEXCOORD0;           // part , side , along , across
        float4 b : TEXCOORD1;
        float4 n : TEXCOORD2;           // normal , which bit
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    void Bend( appdata v , out float3 P , out float3 N , out float luck )
    {
        float4 x = UNITY_ACCESS_INSTANCED_PROP( Winged , _WingBeat ) , y = UNITY_ACCESS_INSTANCED_PROP( Winged , _WingBody );
        WingedMoment m;
        m.phase = x.x; m.beat = x.y; m.foldL = x.z; m.foldR = x.w;
        m.lift  = y.x; m.pose = y.y; m.turn  = y.z; m.luck  = y.w;
        m.time  = _Time.y;
        m.handL = 0; m.handR = 0; m.footL = 0; m.footR = 0;
        #if WINGED_KIND == 0
        m.handL = UNITY_ACCESS_INSTANCED_PROP( Winged , _WingHandL ); m.handR = UNITY_ACCESS_INSTANCED_PROP( Winged , _WingHandR );
        m.footL = UNITY_ACCESS_INSTANCED_PROP( Winged , _WingFootL ); m.footR = UNITY_ACCESS_INSTANCED_PROP( Winged , _WingFootR );
        #endif
        luck    = y.w;
        WingedVertex( v.a , v.b , v.n , m , P , N );
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "IgnoreProjector"="True" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend [_SrcBlend] [_DstBlend]

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local WINGED_BAT WINGED_SWALLOW WINGED_FISH WINGED_MANTA WINGED_BEE
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos  : SV_POSITION;
                float4 a    : TEXCOORD0;
                float3 b    : TEXCOORD1;
                float3 wpos : TEXCOORD2;
                float3 nor  : TEXCOORD3;
                float2 bit  : TEXCOORD4;        // which bit , luck
                UNITY_SHADOW_COORDS( 5 )
                UNITY_FOG_COORDS( 6 )
            };

            v2f vert( appdata v )
            {
                UNITY_SETUP_INSTANCE_ID( v );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 P , N; float luck;
                Bend( v , P , N , luck );
                v.vertex = float4( P , 1 );
                o.wpos = mul( unity_ObjectToWorld , v.vertex ).xyz;
                o.pos  = UnityWorldToClipPos( o.wpos );
                o.nor  = mul( (float3x3)unity_ObjectToWorld , N );     // only ever scaled evenly
                o.a    = v.a;
                o.b    = v.b.xyz;
                #if WINGED_KIND == 3
                if ( v.a.x > .5 && v.a.x < 2.5 ) o.b = float3( v.a.z * .5 * v.a.y , 0 , v.b.z );      // a manta's paint is laid out flat
                #endif
                o.bit  = float2( v.n.w , luck );
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                float2 px = max( fwidth( i.a.zw ) , .001 );
                WingedPaint w = WingedColour( i.a , i.b , floor( i.bit.x + .5 ) , frac( i.bit.y ) , px );
                #ifdef UNITY_COLORSPACE_GAMMA
                w.paint = LinearToGammaSpace( w.paint );
                #endif
                UNITY_LIGHT_ATTENUATION( atten , i , i.wpos );
                float3 N = normalize( i.nor ) , V = normalize( _WorldSpaceCameraPos - i.wpos ) , L = normalize( _WorldSpaceLightPos0.xyz );
                if ( dot( N , V ) < 0 ) N = -N;
                float3 sun = _LightColor0.rgb * atten , sky = max( 0 , ShadeSH9( float4( N , 1 ) ) );
                float  nl  = dot( N , L );

                float3 col = w.paint * ( sky + sun * max( ( nl + .2 ) / 1.2 , 0 ) );
                // skin , fins and wings light up from behind
                col += w.paint * w.thin * sun * ( max( -nl , 0 ) * .55 + pow( max( dot( -V , L ) , 0 ) , 3 ) * .8 );
                col += w.paint * w.thin * sky * .3;
                float nh = max( dot( N , normalize( L + V ) ) , 0 );
                col += w.shine * ( sun * ( pow( nh , 40 ) * .7 + pow( nh , 8 ) * .09 ) + sky * pow( 1 - max( dot( N , V ) , 0 ) , 3 ) * .8 );
                col += w.paint * w.glow;
                // a rim of sky , so shapes read in a dark cave
                col += sky * .16 * pow( 1 - max( dot( N , V ) , 0 ) , 2.5 );

                col *= w.alpha;
                UNITY_APPLY_FOG_COLOR( i.fogCoord , col , unity_FogColor * w.alpha );
                return float4( col , w.alpha );
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local WINGED_BAT WINGED_SWALLOW WINGED_FISH WINGED_MANTA WINGED_BEE
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float part : TEXCOORD1;
            };

            struct caster { float4 vertex; float3 normal; };      // what Unity's shadow macros look for

            v2f vert( appdata v0 )
            {
                UNITY_SETUP_INSTANCE_ID( v0 );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 P , N; float luck;
                Bend( v0 , P , N , luck );
                caster v;
                v.vertex = float4( P , 1 );
                v.normal = N;
                TRANSFER_SHADOW_CASTER( o )
                o.part = v0.a.x;
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                #if WINGED_KIND == 4
                clip( abs( i.part - 1.5 ) - .75 );      // a bee's wings are glass
                #endif
                SHADOW_CASTER_FRAGMENT( i )
            }
            ENDCG
        }
    }
}
