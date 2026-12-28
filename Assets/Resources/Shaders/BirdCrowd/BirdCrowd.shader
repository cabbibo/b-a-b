// A flock bird that's drawn from a buffer of places ( CrowdBird ) instead of a GameObject. The bending and the colour
// are BirdBody's own , so it's the same bird. For flocks you're near , and far ones that are still big on screen.
Shader "Birds/BirdCrowd"
{
    Properties
    {
        _MainTex ( "Paint" , 2D ) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "../BirdBody/BirdBodyCore.cginc"
    #include "CrowdDraw.cginc"

    sampler2D _MainTex;
    float4 _CrowdStand;         // from the feet to the middle of the body: up , forward. then how upright it stands , lift of a beat

    struct appdata
    {
        float4 vertex : POSITION;
        float4 a : TEXCOORD0;
        float4 b : TEXCOORD1;
        float4 c : TEXCOORD2;
        float4 d : TEXCOORD3;
        float4 tint : COLOR;
    };

    void Bend( appdata v , CrowdBird k , out float3 W , out float3 N , out float3 T )
    {
        BirdMoment m = (BirdMoment)0;
        float nose = _CrowdStand.z * k.sit;
        m.phase    = k.phase; m.amp = k.amp; m.fold = k.sit; m.turn = k.bank * .8 * ( 1 - k.sit );
        m.spread   = lerp( .4 + abs( k.bank ) * .4 , .05 , k.sit ); m.seed = k.seed; m.sit = k.sit;
        m.heave    = -cos( 6.2831853 * ( k.phase - _Beat0.z * .55 ) ) * _CrowdStand.w * k.amp;
        m.look     = k.sit * sin( floor( _Time.y * .6 + k.seed * 40. ) * 12.9898 + k.seed * 78. ) * .9;
        m.pitch    = nose;
        m.legAngle = lerp( 80. * .0174533 , nose , k.sit ); m.legDown = k.sit;
        m.level    = k.sit; m.time = _Time.y;

        BirdCorner q;
        q.a = v.a; q.b = v.b; q.c = v.c; q.d = v.d; q.tint = v.tint;
        float3 P;
        BirdVertex( q , m , P , N , T );
        float3x3 R = CrowdTurn( k , nose );
        float    s = k.size * .5;
        float3   f = normalize( float3( k.facing.x , 0 , k.facing.z ) + float3( 0 , 0 , 1e-5 ) );
        W = k.pos + mul( R , P ) * s + ( float3( 0 , _CrowdStand.x , 0 ) + f * _CrowdStand.y ) * ( s * k.sit ) + float3( 0 , m.heave * s , 0 );
        N = mul( R , N ); T = mul( R , T );
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "IgnoreProjector"="True" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos  : SV_POSITION;
                float2 uv   : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                float3 nor  : TEXCOORD2;
                float3 tan  : TEXCOORD3;
                float4 tint : TEXCOORD4;
                float3 mv   : TEXCOORD5;        // surface , along the feather
                UNITY_SHADOW_COORDS( 6 )
                UNITY_FOG_COORDS( 7 )
            };

            v2f vert( appdata v , uint id : SV_InstanceID )
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                CrowdBird k = _Placed[_First + id];
                float3 W , N , T;
                Bend( v , k , W , N , T );
                v.vertex = float4( W , 1 );
                o.wpos = W;
                o.pos  = UnityWorldToClipPos( W );
                o.nor  = N;
                o.tan  = T;
                o.uv   = v.d.xy;
                o.tint = float4( v.tint.rgb * ( 1 + ( k.seed - .5 ) * .16 ) , v.tint.a );       // no two quite alike
                o.mv   = float3( v.d.z , v.a.z , 1 );
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                float4 t = tex2D( _MainTex , i.uv );
                float  a = t.a * i.tint.a;
                clip( a - .45 );

                UNITY_LIGHT_ATTENUATION( atten , i , i.wpos );
                #ifndef UNITY_COLORSPACE_GAMMA
                float3 paint = t.rgb * GammaToLinearSpace( i.tint.rgb );
                #else
                float3 paint = t.rgb * i.tint.rgb;
                #endif
                float3 N = normalize( i.nor ) , V = normalize( _WorldSpaceCameraPos - i.wpos );
                float3 sky = max( 0 , ShadeSH9( float4( dot( N , V ) < 0 ? -N : N , 1 ) ) );
                float3 shine;
                float3 col = BirdShade( paint , N , i.tan , V , i.mv.y , (int)( i.mv.x + .5 ) ,
                                        normalize( _WorldSpaceLightPos0.xyz ) , _LightColor0.rgb * atten , sky , shine );
                col += shine;
                UNITY_APPLY_FOG( i.fogCoord , col );
                return float4( col , 1 );
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
            };

            v2f vert( appdata v0 , uint id : SV_InstanceID )
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 W , N , T;
                Bend( v0 , _Placed[_First + id] , W , N , T );
                // Unity's own macros want an object matrix , and there's none here: W is already in the world
                #if defined( SHADOWS_CUBE ) && !defined( SHADOWS_CUBE_IN_DEPTH_TEX )
                o.vec = W - _LightPositionRange.xyz;
                o.pos = UnityWorldToClipPos( W );
                #else
                o.pos = UnityApplyLinearShadowBias( UnityWorldToClipPos( W ) );
                #endif
                o.uv = v0.d.xy;
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                clip( tex2D( _MainTex , i.uv ).a - .45 );
                SHADOW_CASTER_FRAGMENT( i )
            }
            ENDCG
        }
    }
}
