// Bats , cliff swallows , flying fish , mantas and bees made of whole crystals. Both ends of every crystal are bent by the same
// lines as their skin ( WingedCore.cginc ) and the crystal is stretched between them. The light inside is BirdCrystalCore.cginc.
Shader "Birds/WingedCrystal"
{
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
    #include "Lighting.cginc"
    #include "WingedCore.cginc"
    #include "../BirdBody/BirdCrystalCore.cginc"

    float _Solid;

    // the same as Winged.shader , because the same code fills them
    UNITY_INSTANCING_BUFFER_START( Winged )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingBeat )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingBody )
    #if WINGED_KIND == 0
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingHandL )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingHandR )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingFootL )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _WingFootR )
    #endif
    UNITY_INSTANCING_BUFFER_END( Winged )

    struct appdata
    {
        float4 vertex : POSITION;       // in the crystal: along , across , up
        float4 k  : TEXCOORD0;          // part , side , which bit , 1 = the big one + 2 = fills the skin
        float4 a0 : TEXCOORD1; float4 a1 : TEXCOORD2;      // one end , half width
        float4 b0 : TEXCOORD3; float4 b1 : TEXCOORD4;      // the other , half thickness
        float4 e0 : TEXCOORD5; float4 e1 : TEXCOORD6;      // how wide it is there , random
        float4 tint : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    WingedMoment Now()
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
        return m;
    }

    float3 Spot( float4 k , float4 p , float4 q , WingedMoment m , out float3 N )
    {
        float3 P;
        WingedVertex( float4( k.xy , p.xy ) , float4( p.zw , q.xy ) , float4( q.z , 1 , 0 , k.z ) , m , P , N );
        return P;
    }

    // at: the point in the crystal's own space. eye: the way to the camera there
    float3 Stretch( appdata v , float3 cam , out float3 at , out float3 eye )
    {
        WingedMoment m = Now();
        float3 na , nb , ne;
        float3 A = Spot( v.k , v.a0 , v.a1 , m , na ) , B = Spot( v.k , v.b0 , v.b1 , m , nb );
        float3 D = B - A;
        float  l = max( length( D ) , .0001 );
        float3 d = D / l , n = na + nb;
        if ( dot( n , n ) < .0001 ) n = float3( 0 , 1 , 0 );
        bool plain = v.k.x < .5;
        #if WINGED_KIND == 0 || WINGED_KIND == 2 || WINGED_KIND == 3
        plain = plain || ( v.k.x > 2.5 && v.k.x < 4.5 );
        #endif
        if ( plain ) n = abs( d.y ) > .9 ? float3( 0 , 0 , 1 ) : float3( 0 , 1 , 0 );
        float3 W = cross( n , d );
        W /= max( length( W ) , .0001 );
        float wide = v.a1.w , thick = v.b1.w;
        if ( v.k.w > 1.5 ) {
            float3 E = Spot( v.k , v.e0 , v.e1 , m , ne ) - B;
            E -= d * dot( E , d );
            float w = length( E );
            if ( w > .0001 ) W = normalize( lerp( W * ( dot( W , E ) < 0 ? -1. : 1. ) , E / w , .85 ) );
            wide = max( w * wide , .006 );
        }
        float3 H = cross( d , W );
        const float R = .0815 , TOP = .4999 , LONG = .402;
        at  = float3( v.vertex.y * R , TOP - v.vertex.x * LONG , v.vertex.z * R );
        float3 c = cam - A;
        eye = float3( dot( c , W ) / wide * R , TOP - dot( c , d ) / l * LONG , dot( c , H ) / thick * R ) - at;
        return A + D * v.vertex.x + W * v.vertex.y * wide + H * v.vertex.z * thick;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "IgnoreProjector"="True" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local WINGED_BAT WINGED_SWALLOW WINGED_FISH WINGED_MANTA WINGED_BEE
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos  : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float4 at   : TEXCOORD1;        // in the crystal , random
                float4 eye  : TEXCOORD2;        // w: how solid
                float4 tint : TEXCOORD3;        // a: 1 = the big one
                UNITY_SHADOW_COORDS( 4 )
                UNITY_FOG_COORDS( 5 )
            };

            v2f vert( appdata v )
            {
                UNITY_SETUP_INSTANCE_ID( v );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 at , eye , cam = mul( unity_WorldToObject , float4( _WorldSpaceCameraPos , 1 ) ).xyz;
                float3 P = Stretch( v , cam , at , eye );
                o.wpos = mul( unity_ObjectToWorld , float4( P , 1 ) ).xyz;
                o.pos  = UnityWorldToClipPos( o.wpos );
                bool big = fmod( v.k.w , 2. ) > .5;
                o.at   = float4( at , v.e1.w );
                o.eye  = float4( eye , v.k.x > .5 && v.k.x < 2.5 ? _Solid : 1 );
                #ifndef UNITY_COLORSPACE_GAMMA
                float3 c = GammaToLinearSpace( v.tint.rgb );
                #else
                float3 c = v.tint.rgb;
                #endif
                float4 y = UNITY_ACCESS_INSTANCED_PROP( Winged , _WingBody );
                o.tint = float4( c * ( 1 + ( y.w - .5 ) * .25 ) , big ? 1 : 0 );
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION( atten , i , i.wpos );
                float3 V = normalize( _WorldSpaceCameraPos - i.wpos ) , F = normalize( cross( ddx( i.wpos ) , ddy( i.wpos ) ) + 1e-12 );
                if ( dot( F , V ) < 0 ) F = -F;
                float3 sun = normalize( _WorldSpaceLightPos0.xyz + 1e-6 ) , sunCol = _LightColor0.rgb * atten , c;
                UNITY_BRANCH if ( i.tint.a > .5 ) c = CrystalGem( i.at.xyz , i.eye.xyz , F , V , sun , sunCol , 0 , 1 );
                else                              c = CrystalFeather( i.wpos , i.at.xyz , i.at.w , i.tint.rgb , i.eye.w < .99 ? 1 : 0 , F , V , sun , sunCol , 0 );
                c *= i.eye.w;
                UNITY_APPLY_FOG_COLOR( i.fogCoord , c , unity_FogColor * i.eye.w );
                return float4( c , i.eye.w );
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

            struct v2f { V2F_SHADOW_CASTER; };
            struct caster { float4 vertex; float3 normal; };

            v2f vert( appdata v0 )
            {
                UNITY_SETUP_INSTANCE_ID( v0 );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 at , eye;
                caster v;
                v.vertex = float4( Stretch( v0 , float3( 0 , 9 , 0 ) , at , eye ) , 1 );
                v.normal = float3( 0 , 1 , 0 );
                TRANSFER_SHADOW_CASTER( o )
                return o;
            }
            float4 frag( v2f i ) : SV_Target { SHADOW_CASTER_FRAGMENT( i ) }
            ENDCG
        }
    }
}
