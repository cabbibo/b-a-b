// The crystals that follow the wren , each one in the color and the cut of the crystal it was in the bird you caught.
// How they move is in ShardTrail.compute. What each looks like is written by ShardTrail when it is collected: four float4 for each , see ShardLook.
// One that came from somewhere else ( a race , a skim ) has no look: a small gem in the color of its type , like it always was.
Shader "Birds/CrystalTrail"
{
    Properties
    {
        _Shine ( "Shine" , Range( 0 , 2 ) ) = 1
        _Sky   ( "Light from the sky" , Range( 0 , 2 ) ) = 1
        _Glow  ( "Glow of its own" , Range( 0 , 1 ) ) = .25
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            struct Shard { float3 pos , vel , nor , ogPos; float life , type; float2 debug; };
            struct Corner1 { float3 at , where; };

            StructuredBuffer<Shard>   _ShardBuffer;
            StructuredBuffer<float4>  _LookBuffer;      // 4 for each
            StructuredBuffer<Corner1> _CutBuffer;       // _CutCorners for each cut , the feather first
            int   _Count , _CutCorners;
            float _Shine , _Sky , _Glow , _Long;
            float _Between;                             // how far this frame is from the step before ( ogPos ) to the last one ( pos )

            struct v2f
            {
                float4 pos  : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float3 bary : TEXCOORD1;
                nointerpolation float3 paint : TEXCOORD2;
                nointerpolation float3 ink   : TEXCOORD3;
                UNITY_FOG_COORDS( 4 )
            };

            float  Rand( float n ) { return frac( sin( n * 12.9898 ) * 43758.5453 ); }
            float3 Hue( float h )  { return saturate( abs( frac( h + float3( 0 , 2. / 3 , 1. / 3 ) ) * 6 - 3 ) - 1 ); }

            // the same six corners a feather has in GemBird
            float3 Feather( float c , float4 s , float T )
            {
                float mid = ( s.x + s.z ) * .5 , off = ( s.w - s.y ) * .3;
                if ( c < .5 )  return 0;
                if ( c < 1.5 ) return float3( 0 , 0 , 1 );
                if ( c < 2.5 ) return float3( s.w , 0 , s.z );
                if ( c < 3.5 ) return float3( off , T * .62 , mid * .94 );
                if ( c < 4.5 ) return float3( -s.y , 0 , s.x );
                return float3( off , -T * .38 , mid );
            }

            v2f vert( uint id : SV_VertexID )
            {
                v2f o; UNITY_INITIALIZE_OUTPUT( v2f , o );
                uint which = id / (uint)_CutCorners , corner = id % (uint)_CutCorners;
                Shard s = _ShardBuffer[which];
                float4 shape = _LookBuffer[which * 4] , paint = _LookBuffer[which * 4 + 1] , ink = _LookBuffer[which * 4 + 2] , size = _LookBuffer[which * 4 + 3];
                float r = Rand( which + 1 );
                bool told = size.w > .5;
                if ( !told ) { size = float4( .5 , .5 , .3 , 12 + 1 ); paint = float4( s.type > 6.5 ? float3( 1 , 1 , 1 ) : lerp( 1 , Hue( s.type / 7 ) , .8 ) , 0 ); ink = float4( .2 , .1 , .3 , 0 ); }
                int cut = (int)( size.w - .5 );                 // 0 the feather , 1 and up the cuts
                Corner1 c = _CutBuffer[cut * _CutCorners + corner];
                float3 v = cut == 0 ? Feather( c.at.x , shape , paint.w ) : c.at * float3( size.y , size.z , 1 );
                v.z -= .5;                                      // round its own middle

                // big stones stay the big ones , only less so than in the bird
                float l = _Long * clamp( sqrt( size.x / .5 ) , .55 , 1.9 ) * sqrt( max( s.life , 0 ) );
                float3 fwd = dot( s.vel , s.vel ) > 1e-8 ? normalize( s.vel ) : float3( 0 , 1 , 0 );
                float3 side = abs( fwd.y ) > .95 ? float3( 1 , 0 , 0 ) : float3( 0 , 1 , 0 ) , x = normalize( cross( side , fwd ) ) , y = cross( fwd , x );
                float  a = r * 6.2832 + _Time.y * ( r - .5 ) * 3; float2 sc; sincos( a , sc.x , sc.y );
                float3 X = x * sc.y + y * sc.x , Y = y * sc.y - x * sc.x;
                o.wpos  = lerp( s.ogPos , s.pos , _Between ) + ( X * v.x + Y * v.y + fwd * v.z ) * l;
                o.pos   = s.life > 0 && which < (uint)_Count ? UnityWorldToClipPos( o.wpos ) : float4( 0 , 0 , 0 , 1 );
                o.bary  = c.where; o.paint = paint.rgb; o.ink = ink.rgb;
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
                float3 V = normalize( _WorldSpaceCameraPos - i.wpos ) , N = normalize( cross( ddx( i.wpos ) , ddy( i.wpos ) ) + 1e-12 );
                if ( dot( N , V ) < 0 ) N = -N;
                float3 sun = normalize( _WorldSpaceLightPos0.xyz + float3( 0 , 1e-5 , 0 ) );
                float  e = dot( N , sun );
                // the same five tones the birds have
                float3 pale = float3( 1 , .985 , .92 ) , c = i.paint , t3 = lerp( c , pale , .42 );
                float3 k = e < -.35 ? lerp( c , i.ink , .44 ) : e < .16 ? lerp( c , i.ink , .19 ) : e < .62 ? c : e < .88 ? t3 : lerp( c , pale , .74 );
                float3 sky = max( .18 , ShadeSH9( float4( N , 1 ) ) );
                float3 light = sky * _Sky + _LightColor0.rgb * ( .62 + .24 * saturate( e ) ) + _Glow;
                float3 col = Lin( saturate( k ) ) * light , H = normalize( sun + V );
                col += _LightColor0.rgb * pow( saturate( dot( N , H ) ) , 70 ) * .8 * _Shine;
                col += Lin( t3 ) * sky * pow( 1 - saturate( dot( N , V ) ) , 4 ) * .55 * _Shine;
                UNITY_APPLY_FOG( i.fogCoord , col );
                return float4( col , 1 );
            }
            ENDCG
        }
    }
}
