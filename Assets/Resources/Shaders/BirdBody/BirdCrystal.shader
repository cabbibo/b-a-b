// A bird made of whole crystals. It bends exactly like the painted ones ( BirdBodyCore.cginc ); the light inside is your
// crystal shader's ( BirdCrystalCore.cginc ). BirdCrystals.cs makes one material per species from the BirdCrystalsSO of its name.
Shader "Birds/BirdCrystal"
{
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "BirdBodyCore.cginc"
    #include "BirdCrystalCore.cginc"

    float4 _Place;          // where the big crystal sits in the bird: half width , length , middle; and how glassy the wings are
    float4 _Sheen;
    float  _Shut , _SitLower , _Glint;

    // the same as BirdBody.shader , because the same renderer fills them
    UNITY_INSTANCING_BUFFER_START( Birds )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdBeat )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdBody )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdStand )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdMore )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdLand )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdOdd )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdFeet )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _BirdStep )
    UNITY_INSTANCING_BUFFER_END( Birds )

    struct appdata
    {
        float4 vertex : POSITION;
        float4 a : TEXCOORD0;
        float4 b : TEXCOORD1;
        float4 c : TEXCOORD2;
        float4 d : TEXCOORD3;       // where this corner is in the crystal it belongs to , random
        float4 tint : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    BirdMoment Moment()
    {
        float4 x = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdBeat ) , y = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdBody );
        float4 z = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdStand ) , w = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdMore ) , l = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdLand ) , s = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdStep ) , o = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdOdd ) , f = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdFeet );
        BirdMoment m;
        UNITY_INITIALIZE_OUTPUT( BirdMoment , m );
        m.phase  = x.x; m.amp   = x.y; m.fold     = x.z; m.turn    = x.w;
        m.spread = y.x; m.seed  = y.y; m.sit      = y.z; m.heave   = y.w;
        m.look   = z.x; m.pitch = z.y;
        m.open   = max( 0 , w.x ); m.raise = max( 0 , -w.x ); m.level = w.z; m.lift     = w.w; m.time = _Time.y;
        m.ahead  = l.x; m.tail  = l.y;
        m.reach  = s.z; m.upright = s.w;
        m.odd    = o;
        m.legR   = float4( z.z , l.z , s.x , f.x ); m.legL = float4( z.w , l.w , s.y , f.y ); m.toes = float2( o.w , f.z );
        return m;
    }

    // where it is in the world
    float3 Place( appdata v )
    {
        BirdMoment m = Moment();
        float3 P , N , T;
        if ( v.a.x > 7.5 ) P = v.b.xyz;                 // the big one doesn't bend
        else {
            BirdCorner k;
            k.a = v.a; k.b = v.b; k.c = v.c; k.d = float4( 0 , 0 , 0 , v.d.w ); k.tint = v.tint;
            if ( v.a.x < .5 ) k.c.x *= 1 - _Shut * m.sit * m.fold;
            BirdVertex( k , m , P , N , T );
        }
        float3 w = mul( unity_ObjectToWorld , float4( P , 1 ) ).xyz;
        w.y -= _SitLower * m.sit * length( float3( unity_ObjectToWorld._m00 , unity_ObjectToWorld._m10 , unity_ObjectToWorld._m20 ) );
        return w;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "IgnoreProjector"="True" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos  : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float4 at   : TEXCOORD1;        // in the crystal , random
                float3 eye  : TEXCOORD2;        // the way to the camera , for the big crystal
                float4 tint : TEXCOORD3;        // a: 1 = the big one
                UNITY_SHADOW_COORDS( 4 )
                UNITY_FOG_COORDS( 5 )
            };

            v2f vert( appdata v )
            {
                UNITY_SETUP_INSTANCE_ID( v );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                o.wpos = Place( v );
                o.pos  = UnityWorldToClipPos( o.wpos );
                o.at   = v.d;
                float3 e = mul( unity_WorldToObject , float4( _WorldSpaceCameraPos , 1 ) ).xyz;
                o.eye  = float3( e.x / _Place.x , ( e.z - _Place.z ) / _Place.y , e.y / _Place.x ) - v.d.xyz;
                float4 seed = UNITY_ACCESS_INSTANCED_PROP( Birds , _BirdBody );
                #ifndef UNITY_COLORSPACE_GAMMA
                float3 c = GammaToLinearSpace( v.tint.rgb );
                #else
                float3 c = v.tint.rgb;
                #endif
                o.tint = float4( c * ( 1 + ( seed.y - .5 ) * .2 ) , v.a.x > 7.5 ? 1 : 0 );      // no two quite alike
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
                UNITY_BRANCH if ( i.tint.a > .5 ) c = CrystalGem( i.at.xyz , i.eye , F , V , sun , sunCol , _Sheen.rgb , _Glint );
                else                              c = CrystalFeather( i.wpos , i.at.xyz , i.at.w , i.tint.rgb , _Place.w , F , V , sun , sunCol , _Sheen.rgb );
                UNITY_APPLY_FOG( i.fogCoord , c );
                return float4( c , 1 );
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

            struct v2f { V2F_SHADOW_CASTER; };
            struct caster { float4 vertex; float3 normal; };

            v2f vert( appdata v0 )
            {
                UNITY_SETUP_INSTANCE_ID( v0 );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                caster v;
                v.vertex = mul( unity_WorldToObject , float4( Place( v0 ) , 1 ) );
                v.normal = float3( 0 , 1 , 0 );
                TRANSFER_SHADOW_CASTER( o )
                return o;
            }
            float4 frag( v2f i ) : SV_Target { SHADOW_CASTER_FRAGMENT( i ) }
            ENDCG
        }
    }
}
