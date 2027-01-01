// One cut crystal , drawn many times. For feathers the mesh only says which corner is which: where the corners are comes with each one ,
// so a feather , a body and the smallest drop are all the same 24 points. The stones that figures are made of have a mesh for each cut. Flat sides , five tones , as on the Gemstone birds page.
Shader "Birds/GemBird"
{
    Properties
    {
        _Shine ( "Shine" , Range( 0 , 2 ) ) = 1
        _Clear ( "How far you see into the natural crystals" , Range( 0 , 1 ) ) = .6
        _Sky   ( "Light from the sky" , Range( 0 , 2 ) ) = 1
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"

    float _Shine , _Sky , _Clear;

    UNITY_INSTANCING_BUFFER_START( Gem )
        UNITY_DEFINE_INSTANCED_PROP( float4 , _GemShape )     // the corner on the left: how far along , how far out. Then the right one
        UNITY_DEFINE_INSTANCED_PROP( float4 , _GemPaint )     // color , how thick
        UNITY_DEFINE_INSTANCED_PROP( float4 , _GemLine )      // color of its lines , how it's drawn: 0 plain , 1 lead lines , 2 pen , 3 hatched. + .5: a small one
    UNITY_INSTANCING_BUFFER_END( Gem )

    struct appdata
    {
        float4 vertex : POSITION;       // x: which corner. 0 root , 1 tip , 2 right , 3 ridge , 4 left , 5 keel
        float3 bary   : TEXCOORD0;      // where in its side
        float2 real   : TEXCOORD1;      // x 1: the corner is really there. y: which side of a natural crystal , 0 for all the others
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float3 Corner( float3 v , float real )
    {
        if ( real > .5 ) return v;
        float c = v.x;
        float4 s = UNITY_ACCESS_INSTANCED_PROP( Gem , _GemShape );
        float  T = UNITY_ACCESS_INSTANCED_PROP( Gem , _GemPaint ).w , mid = ( s.x + s.z ) * .5 , off = ( s.w - s.y ) * .3;
        if ( c < .5 )  return 0;
        if ( c < 1.5 ) return float3( 0 , 0 , 1 );
        if ( c < 2.5 ) return float3( s.w , 0 , s.z );
        if ( c < 3.5 ) return float3( off , T * .62 , mid * .94 );
        if ( c < 4.5 ) return float3( -s.y , 0 , s.x );
        return float3( off , -T * .38 , mid );
    }

    // The sides at the back of a natural crystal , seen through the one in front: where the look comes out again , six sides and the three of its point.
    // at: x and y 1 at the outside , z along it. Gives how light the one it meets is
    float Behind( float3 at , float3 way , float odd )
    {
        float far = 9 , which = 0;
        [unroll] for ( int j = 0; j < 9; j++ ) {
            float  a = ( j < 6 ? j : j * 2 + .5 ) * 1.0472 + odd * 6.28;
            float3 n = j < 6 ? float3( cos( a ) , sin( a ) , 0 ) : float3( cos( a ) * .3 , sin( a ) * .3 , 1 );
            float  d = dot( n , way ) , t = ( ( j < 6 ? .9 : 1.02 ) - dot( n , at ) ) / max( d , 1e-4 );
            if ( d > 1e-4 && t < far ) { far = max( t , 0 ); which = j + 1; }
        }
        return frac( which * .618 + odd * 3.7 );
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float3 wpos  : TEXCOORD0;
                float3 bary  : TEXCOORD1;
                nointerpolation float3 paint : TEXCOORD2;
                nointerpolation float4 lines : TEXCOORD3;
                UNITY_SHADOW_COORDS( 4 )
                UNITY_FOG_COORDS( 5 )
                float3 in0   : TEXCOORD6;       // where in the crystal , and the way the look goes , in its own measures
                float3 in1   : TEXCOORD7;
                nointerpolation float side : TEXCOORD8;
            };

            v2f vert( appdata v )
            {
                UNITY_SETUP_INSTANCE_ID( v );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                float3 at = Corner( v.vertex.xyz , v.real.x );
                o.wpos  = mul( unity_ObjectToWorld , float4( at , 1 ) ).xyz;
                float3x3 m = transpose( (float3x3)unity_ObjectToWorld ); float3 look = o.wpos - _WorldSpaceCameraPos;
                o.in0   = float3( at.x * 2 , at.y , at.z );
                o.in1   = float3( dot( m[0] , look ) * 2 / max( dot( m[0] , m[0] ) , 1e-9 ) , dot( m[1] , look ) / max( dot( m[1] , m[1] ) , 1e-9 ) , dot( m[2] , look ) / max( dot( m[2] , m[2] ) , 1e-9 ) );
                o.side  = v.real.y;
                o.pos   = UnityWorldToClipPos( o.wpos );
                o.bary  = v.bary;
                o.paint = UNITY_ACCESS_INSTANCED_PROP( Gem , _GemPaint ).rgb;
                o.lines = UNITY_ACCESS_INSTANCED_PROP( Gem , _GemLine );
                UNITY_TRANSFER_SHADOW( o , 0 );
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float3 Lin( float3 c )
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace( c );
                #else
                return c;
                #endif
            }

            float4 frag( v2f i ) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION( atten , i , i.wpos );
                float3 V = normalize( _WorldSpaceCameraPos - i.wpos ) , N = normalize( cross( ddx( i.wpos ) , ddy( i.wpos ) ) + 1e-12 );
                if ( dot( N , V ) < 0 ) N = -N;
                float3 sun = normalize( _WorldSpaceLightPos0.xyz + float3( 0 , 1e-5 , 0 ) );
                float  e = dot( N , sun ) , kind = floor( i.lines.a + .01 ) , fine = frac( i.lines.a + .01 ) > .3;
                if ( i.side > 0 ) e += ( i.side - .55 ) * .5;       // no two sides of a natural crystal take the light alike

                // five tones: two toward its ink , itself , two toward the light
                float3 ink = i.lines.rgb , pale = float3( 1 , .985 , .92 ) , c = i.paint;
                float3 t0 = lerp( c , ink , .44 ) , t1 = lerp( c , ink , .19 ) , t3 = lerp( c , pale , .42 ) , t4 = lerp( c , pale , .74 );
                float3 k = e < -.35 ? t0 : e < .16 ? t1 : e < .62 ? c : e < .88 ? t3 : t4;

                if ( i.side > 0 ) {
                    float b = Behind( i.in0 , normalize( normalize( i.in1 ) + float3( i.side - .55 , frac( i.side * 7 ) - .5 , 0 ) * .8 ) , .37 );
                    k = lerp( k , b < .33 ? t0 : b < .55 ? c : b < .8 ? t3 : t4 , _Clear * saturate( dot( N , V ) ) );
                }

                // how far from the nearest edge of this side , in pixels
                float3 w = fwidth( i.bary ) , d3 = i.bary / max( w , 1e-5 );
                float  edge = min( d3.x , min( d3.y , d3.z ) );
                if ( kind == 1 ) k = lerp( fine ? t1 : ink , k , smoothstep( fine ? .3 : .8 , fine ? .9 : 1.9 , edge ) );
                if ( kind == 2 ) { float wob = sin( dot( i.wpos , float3( 31 , 17 , 23 ) ) + floor( _Time.y * 7 ) * 1.7 ) * .5; k = lerp( c , float3( .985 , .96 , .90 ) , smoothstep( .9 , 2.2 , edge + wob ) ); }
                if ( kind == 3 ) {
                    float gap = e < .16 ? 4.5 : e < .62 ? 6.5 : e < .88 ? 9.5 : 0 , l = gap > 0 ? abs( frac( ( i.pos.x + i.pos.y ) / gap ) - .5 ) * gap : 9;
                    k = e < -.35 ? c : lerp( c , pale , smoothstep( .5 , 1.3 , l ) );
                    k = lerp( c , k , smoothstep( .5 , 1.4 , edge ) );
                }

                float3 sky = max( 0 , ShadeSH9( float4( N , 1 ) ) ) , dome = max( 0 , ShadeSH9( float4( 0 , 1 , 0 , 1 ) ) );
                float3 light = lerp( dome , sky , .5 ) * _Sky + _LightColor0.rgb * atten * ( .62 + .24 * saturate( e ) );
                float3 col = Lin( saturate( k ) ) * light;
                if ( kind != 2 && kind != 3 ) {
                    // a glint when a side catches the sun , and a thin bright rim against the sky
                    float3 H = normalize( sun + V );
                    col += _LightColor0.rgb * atten * pow( saturate( dot( N , H ) ) , 70 ) * .8 * _Shine;
                    col += Lin( t3 ) * sky * pow( 1 - saturate( dot( N , V ) ) , 4 ) * .55 * _Shine;
                }
                UNITY_APPLY_FOG( i.fogCoord , col );
                return float4( col , 1 );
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
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; };
            struct caster { float4 vertex; float3 normal; };

            v2f vert( appdata v0 )
            {
                UNITY_SETUP_INSTANCE_ID( v0 );
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                caster v;
                v.vertex = float4( Corner( v0.vertex.xyz , v0.real.x ) , 1 );
                v.normal = float3( 0 , 1 , 0 );
                TRANSFER_SHADOW_CASTER( o )
                return o;
            }
            float4 frag( v2f i ) : SV_Target { SHADOW_CASTER_FRAGMENT( i ) }
            ENDCG
        }
    }
}
