// drops , threads and bubbles ( OceanSplash.cs )
Shader "Special/oceanDrops"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM

            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "Assets/Resources/Shaders/Chunks/ColorMap.cginc"

            // same as in OceanSplash.cs
            struct Drop
            {
                float4 pos; // , size
                float4 vel; // , 1 drop , 2 bubble , 3 thread ( + how old it is , 0 - 1 )
                float  random;
            };

            StructuredBuffer<Drop> _Drops;

            sampler2D _WaterBehind;

            float2 _DropsNear;
            float2 _ThreadsNear;
            float  _Rainbow;
            float  _Bend;
            float  _CameraUnder;
            float3 _ToSun;
            float3 _SunColor;

            struct varyings
            {
                float4 pos    : SV_POSITION;
                float2 q      : TEXCOORD0; // -1 - 1 across it
                float4 grab   : TEXCOORD1;
                nointerpolation float4 info : TEXCOORD2; // kind , size on screen , random , how far away
                float3 side   : TEXCOORD3;
                float3 along  : TEXCOORD4;
                float3 toDrop : TEXCOORD5;
            };


            varyings vert( uint id : SV_VertexID , uint which : SV_InstanceID )
            {
                varyings o;
                Drop     d = _Drops[ which ];

                float2 corners[6] = { float2(-1,-1) , float2(-1,1) , float2(1,1) , float2(-1,-1) , float2(1,1) , float2(1,-1) };
                float2 q = corners[ id ];

                float3 to   = d.pos.xyz - _WorldSpaceCameraPos;
                float  dist = max( length( to ) , .001 );
                to /= dist;

                // stretched the way it's going , as you see it
                float3 up     = UNITY_MATRIX_V[1].xyz;
                float3 across = d.vel.xyz - to * dot( d.vel.xyz , to );
                float  speed  = length( across );
                float3 y      = speed > .001 ? across / speed : normalize( up - to * dot( up , to ) );
                float3 x      = normalize( cross( y , to ) );

                float  size   = d.pos.w;
                float  kind   = d.vel.w;
                float3 worldPos;

                if ( kind > 2.5 ) {
                    float fade = smoothstep( _ThreadsNear.x , _ThreadsNear.y , dist );
                    size    *= fade;
                    worldPos = d.pos.xyz + x * q.x * ( .028 + size * .04 ) * fade + y * q.y * size;
                } else {
                    size         *= smoothstep( _DropsNear.x , _DropsNear.y , dist );
                    float stretch = kind < 1.5 ? 1 + min( speed * .075 , 4 ) : 1;
                    worldPos      = d.pos.xyz + ( x * q.x / sqrt( stretch ) + y * q.y * stretch ) * size;
                }

                o.pos    = mul( UNITY_MATRIX_VP , float4( worldPos , 1 ) );
                o.q      = q;
                o.grab   = ComputeGrabScreenPos( o.pos );
                o.info   = float4( kind , size / dist * UNITY_MATRIX_P._m11 , d.random , dist );
                o.side   = x;
                o.along  = y;
                o.toDrop = to;

                return o;
            }


            float3 Behind( float2 uv )
            {
                return tex2Dlod( _WaterBehind , float4( uv , 0 , 0 ) ).rgb;
            }

            float3 Edge( float x )
            {
                // back and forth over the colours of the island , staying out of the dark end
                return SampleColorMap( abs( frac( x ) * 2 - 1 ) * .75 );
            }

            // which way is this on the screen ( in the copy's uv )
            float2 OnScreen( float3 dir )
            {
                float2 v = mul( (float3x3)UNITY_MATRIX_V , dir ).xy;
                v.x *= _ScreenParams.y / _ScreenParams.x;
                return v;
            }


            float4 frag( varyings v ) : SV_Target
            {
                float  kind   = v.info.x;
                float  random = v.info.z;
                float2 uv     = v.grab.xy / v.grab.w;
                float  r2     = dot( v.q , v.q );


                // a thread : thin , then beads on it , then only beads
                if ( kind > 2.5 ) {
                    float old = frac( kind );
                    float y   = v.q.y;
                    float yy  = y + .13 * sin( y * 4 + random * 60 ) + .05 * sin( y * 11 + random * 20 );
                    float n   = 4 + floor( random * 5 );

                    float neck  = 1 + old * 2.2 * cos( yy * n * 3.1416 + random * 20 ) * ( .7 + .5 * sin( y * 7 + random * 90 ) );
                    float width = .62 * sqrt( max( 1 - y * y , 0 ) ) * max( neck , 0 ) / ( 1 + old * 1.3 );
                    float d     = abs( v.q.x + .35 * sin( y * 2 + random * 30 ) * ( 1 - old ) );
                    float pixel = fwidth( v.q.x );

                    float a = smoothstep( width + pixel , width - pixel * .5 , d ) * smoothstep( 1 , .75 , old );
                    float t = saturate( d / max( width , .01 ) );

                    // lit by the sky over it
                    float3 light = Behind( saturate( uv + OnScreen( float3( 0 , .3 , 0 ) ) ) );
                    float3 col   = Behind( saturate( uv + OnScreen( v.side ) * ( v.q.x * .05 * _Bend ) ) );
                    col = lerp( max( light * 1.35 , col ) + _SunColor * .22 , lerp( col , Edge( random + y * .3 ) , _Rainbow ) , t * t * .85 );

                    a *= lerp( .95 , .6 , t ) * ( _CameraUnder > .5 ? .3 : 1 );
                    return float4( col * a , a );
                }


                if ( r2 > 1 ) discard;

                float  z    = sqrt( max( 1 - r2 , 0 ) );
                float3 nor  = normalize( v.side * v.q.x + v.along * v.q.y - v.toDrop * z );
                float  edge = smoothstep( 1 , 1 - max( fwidth( r2 ) * 1.6 , .04 ) , r2 );

                if ( kind < 1.5 ) {
                    // a drop : a lens . What's behind it , upside down , split into colours a little
                    float2 off = OnScreen( nor ) * -( .26 + v.info.y * 1.6 ) * _Bend;
                    float3 col = float3( Behind( saturate( uv + off * .88 ) ).r , Behind( saturate( uv + off ) ).g , Behind( saturate( uv + off * 1.12 ) ).b );

                    // and a little of the sky over it , so it isn't black against a black sea
                    float3 light = Behind( saturate( uv + OnScreen( float3( 0 , .35 , 0 ) ) ) );
                    col = max( col , light * lerp( .3 , .75 , saturate( .5 + .5 * dot( nor , UNITY_MATRIX_V[1].xyz ) ) ) );

                    float rim = pow( 1 - z , 2.2 );
                    col  = lerp( col , Edge( random + r2 * .55 ) , rim * .6 * _Rainbow * 1.6 );
                    col += _SunColor * pow( saturate( dot( reflect( v.toDrop , nor ) , _ToSun ) ) , 40 ) * 1.5;

                    float a = edge * lerp( .62 , 1 , rim ) * ( _CameraUnder > .5 ? .25 : 1 );
                    return float4( col * a , a );
                } else {
                    // a bubble : nearly nothing in the middle , a bright edge on top
                    float  rim   = smoothstep( .55 , .97 , r2 );
                    float2 s     = float2( dot( nor , UNITY_MATRIX_V[0].xyz ) , dot( nor , UNITY_MATRIX_V[1].xyz ) );
                    float  top   = .5 + .5 * s.y;
                    float  shine = smoothstep( .2 , 0 , length( s - float2( -.36 , .42 ) ) );

                    // the water around it , brighter
                    float3 water = Behind( saturate( uv + OnScreen( nor ) * .06 * _Bend ) );
                    float  light = dot( water , float3( .3 , .59 , .11 ) );
                    float3 col   = lerp( water * 2 , ( water * 4 + light * 2 + .1 ) , rim * top );
                    col  = lerp( col , Edge( random + s.y * .35 + s.x * .2 ) * ( light * 2.5 + .1 ) , .75 * rim * _Rainbow );
                    float a = edge * ( rim * ( .35 + .65 * top ) + .05 ) + shine * .9;
                    col  = lerp( col , water * 4 + light * 2 + .15 , shine );

                    a = saturate( a ) * exp( -v.info.w * .03 ) * ( _CameraUnder > .5 ? 1 : .15 );
                    return float4( col * a , a );
                }
            }

            ENDCG
        }
    }
    Fallback Off
}
