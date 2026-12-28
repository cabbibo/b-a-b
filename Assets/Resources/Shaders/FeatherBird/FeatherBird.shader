// Feathers , beaks , eyes and bones of the birds in FeatherBirds.cs. The feather drawing is your bird's own; the colours
// come from FeatherBirdSO , painted along each feather so bars line up from one to the next.
Shader "Birds/FeatherBird"
{
    Properties
    {
        _MainTex ( "Feather drawing" , 2D ) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Assets/Resources/Shaders/Chunks/hash.cginc"
    #include "FeatherBirdStruct.cginc"

    struct Corner { float3 pos , nor; float2 uv; };
    StructuredBuffer<Corner>     _Corners;
    StructuredBuffer<FeatherOut> _Feathers;

    void Place( uint corner , uint which , out float3 P , out float3 N , out float2 uv , out float2 along , out float4 what )
    {
        FeatherOut f = _Feathers[which]; Corner c = _Corners[corner];
        float4 p = float4( c.pos , 1 );
        what = f.what;
        if ( what.x > 6.5 && what.x < 7.5 ) { float u = saturate( ( .008 - p.x ) / .055 ); p.z += f.more.x * u * u; }       // the beak curves down
        P = float3( dot( f.x , p ) , dot( f.y , p ) , dot( f.z , p ) );
        // some are stretched: the normal goes the other way about
        float3 a = float3( f.x.x , f.y.x , f.z.x ) , b = float3( f.x.y , f.y.y , f.z.y ) , d = float3( f.x.z , f.y.z , f.z.z );
        N = normalize( a * ( c.nor.x / max( dot( a , a ) , 1e-9 ) ) + b * ( c.nor.y / max( dot( b , b ) , 1e-9 ) ) + d * ( c.nor.z / max( dot( d , d ) , 1e-9 ) ) + float3( 0 , 1e-6 , 0 ) );
        uv = c.uv; along = float2( -c.pos.z / .4 , c.pos.x / .07 );
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+8" }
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
            #include "Assets/Resources/Shaders/Chunks/hsv.cginc"

            sampler2D _MainTex;
            float4 _Paint[44] , _Bare[3];
            float _Ink , _Bright;

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 uv    : TEXCOORD0;           // on the drawing , along and across the feather
                float3 wpos  : TEXCOORD1;
                float3 nor   : TEXCOORD2;
                nointerpolation float4 what : TEXCOORD3;
                UNITY_SHADOW_COORDS( 4 )
                UNITY_FOG_COORDS( 5 )
            };

            struct Spot { float4 vertex; };
            v2f vert( uint corner : SV_VertexID , uint which : SV_InstanceID )
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                Place( corner , which , o.wpos , o.nor , o.uv.xy , o.uv.zw , o.what );
                o.pos = UnityWorldToClipPos( o.wpos );
                Spot v; v.vertex = float4( o.wpos , 1 );       // some of Unity's shadow macros want one
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            // which coat: 0 primaries 1 secondaries 2 coverts 3 shoulder 4 head 5 back 6 breast 7 belly 8 rump 9 tail 10 crest
            int Which( float4 a )
            {
                float r = hash( a.w * 3.17 ) - .5;
                if ( a.x < .5 ) return a.y > .56 ? 0 : 1;
                if ( a.x < 1.5 ) return 2;
                if ( a.x < 3.5 ) return 3;
                if ( a.x > 5.5 ) return 10;
                if ( a.x > 4.5 ) return 9;
                float t = a.y + r * .07 , up = cos( ( a.z - .25 ) * 6.2832 ) + r * .5;
                if ( t < .27 ) return 4;
                if ( t > .74 ) return up > -.2 ? 8 : 7;
                if ( up > .15 ) return 5;
                return t < .52 ? 6 : 7;
            }

            float3 Coat( float4 a , float2 v , out float shimmer , out float hue )
            {
                shimmer = hue = 0;
                if ( a.x > 6.5 ) return _Bare[(int)( a.x - 6.5 )].rgb;
                int i = Which( a ) * 4;
                float4 A = _Paint[i] , B = _Paint[i + 1] , C = _Paint[i + 2] , D = _Paint[i + 3];
                float  u = v.x + ( hash( a.w * 7.7 ) - .5 ) * .035 - abs( v.y ) * .03;
                float3 c = A.rgb;
                for ( int k = 0; k < 4; k++ ) c = lerp( c , B.rgb , k < A.w ? 1 - smoothstep( D.x * .5 - .012 , D.x * .5 + .012 , abs( u - B.w + k * D.w ) ) : 0 );
                c = lerp( c , C.rgb , smoothstep( C.w - .012 , C.w + .012 , u ) );
                shimmer = D.y; hue = D.z;
                return c * ( 1 + ( hash( a.w * 1.31 ) - .5 ) * .16 );         // no two quite alike
            }

            float4 frag( v2f i ) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION( atten , i , i.wpos );
                float3 N = normalize( i.nor ) , V = normalize( _WorldSpaceCameraPos - i.wpos ) , L = normalize( _WorldSpaceLightPos0.xyz );
                float  sun = dot( N , L ) , shimmer , hue;
                float3 c = Coat( i.what , i.uv.zw , shimmer , hue );
                float  rim = 1 - abs( dot( N , V ) );
                c += hsv( hue + rim * .26 , .72 , 1 ) * ( shimmer * rim * sqrt( rim ) * ( .35 + .65 * max( sun , 0 ) ) );
                c *= lerp( 1 , tex2D( _MainTex , i.uv.xy ).rgb * 1.15 , i.what.x > 6.5 ? .35 : _Ink );
                // light comes through feathers , so the side away from the sun is never black
                float3 sky = max( 0 , ShadeSH9( float4( N , 1 ) ) );
                float3 col = c * ( sky + _LightColor0.rgb * ( atten * ( .42 + .58 * max( sun , 0 ) + .16 * max( -sun , 0 ) ) ) ) * _Bright;
                if ( i.what.x > 7.5 && i.what.x < 8.5 ) col += _LightColor0.rgb * pow( max( dot( reflect( -V , N ) , L ) , 0 ) , 60 ) * 1.6;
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

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert( uint corner : SV_VertexID , uint which : SV_InstanceID )
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 P , N; float2 uv , along; float4 what;
                Place( corner , which , P , N , uv , along , what );
                #if defined( SHADOWS_CUBE ) && !defined( SHADOWS_DEPTH_CUBE_MAP )
                o.vec = P - _LightPositionRange.xyz;
                o.pos = UnityWorldToClipPos( P );
                #else
                o.pos = UnityApplyLinearShadowBias( UnityWorldToClipPos( P ) );
                #endif
                return o;
            }
            float4 frag( v2f i ) : SV_Target { SHADOW_CASTER_FRAGMENT( i ) }
            ENDCG
        }
    }
}
