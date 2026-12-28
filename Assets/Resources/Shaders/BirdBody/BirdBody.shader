// Draws a flock bird. All the bending is in BirdBodyCore.cginc. One material per species is made at
// run time from BirdBody.mat ( solid ) and BirdBodyBlur.mat ( the see-through wings of a hummingbird ).
Shader "Birds/BirdBody"
{
    Properties
    {
        _MainTex ( "Paint" , 2D ) = "white" {}
        [Toggle( BIRD_BLUR )] _Blur ( "Blurred wings" , Float ) = 0
        [Enum( UnityEngine.Rendering.BlendMode )] _SrcBlend ( "Src" , Float ) = 1
        [Enum( UnityEngine.Rendering.BlendMode )] _DstBlend ( "Dst" , Float ) = 0
        [Enum( Off , 0 , On , 1 )] _ZWriteOn ( "Depth write" , Float ) = 1
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "BirdBodyCore.cginc"

    sampler2D _MainTex;

    UNITY_INSTANCING_BUFFER_START( Birds )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdBeat )     // phase , amp , fold , turn
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdBody )     // tail spread , random , perched , heave
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdStand )    // head turn , pitch , which way each leg points: right , left
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdMore )     // wings open while perched ( below 0: wings raised , landing ) , opacity , head level , coverts lifted
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdLand )     // wings forward , tail down , how far each ankle is bent: right , left
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdOdd )      // right wing against left: drawn in , beating harder , held higher; right toes shut
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdFeet )     // each leg out to the side: right , left; left toes shut
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdStep )     // how each foot is turned: right , left; neck out ( 1 ) and up ( 2 ) , head turned back upright
    UNITY_INSTANCING_BUFFER_END( Birds )

    // a buffer of its own: the one above is as big as one may be
    UNITY_INSTANCING_BUFFER_START( BirdsFollow )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdLag )      // wings behind the body: roll , yaw , up and down
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdTrailA )   // the tail , root to end: sideways and up , six times
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdTrailB )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdTrailC )
    UNITY_INSTANCING_BUFFER_END( BirdsFollow )

    struct appdata
    {
        float4 vertex : POSITION;       // only the resting shape, for bounds and previews
        float4 a : TEXCOORD0;
        float4 b : TEXCOORD1;
        float4 c : TEXCOORD2;
        float4 d : TEXCOORD3;
        float4 tint : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    BirdMoment Moment()
    {
        float4 x = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdBeat ) , y = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdBody );
        float4 z = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdStand ) , w = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdMore ) , l = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdLand ) , s = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdStep ) , o = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdOdd ) , f = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdFeet );
        BirdMoment m;
        m.phase  = x.x; m.amp   = x.y; m.fold     = x.z; m.turn    = x.w;
        m.spread = y.x; m.seed  = y.y; m.sit      = y.z; m.heave   = y.w;
        m.look   = z.x; m.pitch = z.y;
        m.open   = max( 0 , w.x ); m.raise = max( 0 , -w.x ); m.level = w.z; m.lift     = w.w; m.time = _Time.y;
        m.ahead  = l.x; m.tail  = l.y;
        m.reach  = s.z; m.upright = s.w;
        m.odd    = o;
        m.legR   = float4( z.z , l.z , s.x , f.x ); m.legL = float4( z.w , l.w , s.y , f.y ); m.toes = float2( o.w , f.z );
        float4 ta = UNITY_ACCESS_INSTANCED_PROP( BirdsFollow , _BirdTrailA ) , tb = UNITY_ACCESS_INSTANCED_PROP( BirdsFollow , _BirdTrailB ) , tc = UNITY_ACCESS_INSTANCED_PROP( BirdsFollow , _BirdTrailC );
        m.lag = UNITY_ACCESS_INSTANCED_PROP( BirdsFollow , _BirdLag ).xyz;
        m.trail[0] = ta.xy; m.trail[1] = ta.zw; m.trail[2] = tb.xy; m.trail[3] = tb.zw; m.trail[4] = tc.xy; m.trail[5] = tc.zw;
        return m;
    }

    void Bend( appdata v , out float3 P , out float3 N , out float3 T )
    {
        BirdCorner k;
        k.a = v.a; k.b = v.b; k.c = v.c; k.d = v.d; k.tint = v.tint;
        BirdVertex( k , Moment() , P , N , T );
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
            ZWrite [_ZWriteOn]

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #pragma shader_feature_local BIRD_BLUR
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
                float3 mv   : TEXCOORD5;        // surface , along the feather , opacity
                UNITY_SHADOW_COORDS( 6 )
                UNITY_FOG_COORDS( 7 )
            };

            v2f vert( appdata v )
            {
                UNITY_SETUP_INSTANCE_ID( v );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 P , N , T;
                Bend( v , P , N , T );
                v.vertex = float4( P , 1 );
                o.wpos = mul( unity_ObjectToWorld , v.vertex ).xyz;
                o.pos  = UnityWorldToClipPos( o.wpos );
                o.nor  = mul( (float3x3)unity_ObjectToWorld , N );     // birds are only ever scaled evenly
                o.tan  = mul( (float3x3)unity_ObjectToWorld , T );
                o.uv   = v.d.xy;
                float4 seed = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdBody );
                o.tint = float4( v.tint.rgb * ( 1 + ( seed.y - .5 ) * .16 ) , v.tint.a );       // no two quite alike
                o.mv   = float3( v.d.z , v.a.z , UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdMore ).y );
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                float4 t = tex2D( _MainTex , i.uv );
                float  a = t.a * i.tint.a;
                #if BIRD_BLUR
                clip( a - .01 );
                #else
                clip( a - .45 );
                #endif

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
                #if BIRD_BLUR
                a *= i.mv.z;
                col = col * a + shine * i.mv.z * .5;
                UNITY_APPLY_FOG_COLOR( i.fogCoord , col , unity_FogColor * a );
                return float4( col , a );
                #else
                col += shine;
                UNITY_APPLY_FOG( i.fogCoord , col );
                return float4( col , 1 );
                #endif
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
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
            };

            struct caster { float4 vertex; float3 normal; };      // what Unity's shadow macros look for

            v2f vert( appdata v0 )
            {
                UNITY_SETUP_INSTANCE_ID( v0 );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 P , N , T;
                Bend( v0 , P , N , T );
                caster v;
                v.vertex = float4( P , 1 );
                v.normal = N;
                TRANSFER_SHADOW_CASTER( o )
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
