// the arrows a ping leaves in the wind ( WindPing.cs , windPing.compute )
Shader "Special/windPingArrow"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM

            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            // same as in windPing.compute
            struct Arrow
            {
                float3 pos;
                float3 dir;
                float  strength;
                float  size;
                float  alpha;
                float  flash;
            };

            StructuredBuffer<Arrow> _Arrows;

            float _NearSize;
            float _FarSize;
            float _Range;
            float _DarkEdge;

            struct varyings
            {
                float4 pos   : SV_POSITION;
                float2 q     : TEXCOORD0;
                float3 color : TEXCOORD1;
                float3 info  : TEXCOORD2; // alpha , flash , tail
            };


            varyings vert( uint id : SV_VertexID , uint which : SV_InstanceID )
            {
                varyings o;
                Arrow    a = _Arrows[ which ];

                float3 toCam = _WorldSpaceCameraPos - a.pos;
                float  dist  = length( toCam );
                float3 side  = cross( a.dir , toCam / dist );
                float  sideways = length( side ); // 0 when it's pointing right at you
                side /= max( sideways , .0001 );

                float size = lerp( _NearSize , _FarSize , smoothstep( 15 , _Range , dist ) ) * lerp( .45 , 1.15 , a.strength ) * a.size;
                float tail = lerp( 1.3 , 2.9 , a.strength ); // stronger wind , longer tail

                uint2 corner = uint2( id == 1 || id == 2 || id == 4 , id == 2 || id == 4 || id == 5 );

                // along it , across it : in the units of the magnetize logo
                o.q = float2( corner.x ? .1 : -.17 * tail - .02 , corner.y ? .098 : -.098 );

                float3 worldPos = a.pos + ( a.dir * o.q.x + side * o.q.y * lerp( .3 , 1 , sideways ) ) * size / .4;

                // colour is which way it's blowing : round the rainbow for the compass , white for up , dark for down
                float  hue = atan2( a.dir.x , a.dir.z ) / 6.2832 + .5;
                float3 c   = saturate( abs( frac( hue + float3( 0 , .667 , .333 ) ) * 6 - 3 ) - 1 );
                c          = lerp( dot( c , float3( .3 , .55 , .15 ) ) , c , .86 );
                c          = lerp( c , a.dir.y > 0 ? float3( 1 , 1 , 1 ) : c * .35 , abs( a.dir.y ) * ( a.dir.y > 0 ? .75 : 1 ) );

                o.color = c;
                o.info  = float3( a.alpha * smoothstep( 12 , 30 , dist ) * smoothstep( .06 , .3 , sideways ) , a.flash , tail );
                o.pos   = mul( UNITY_MATRIX_VP , float4( worldPos , 1 ) );

                return o;
            }


            // one arrow out of the magnetize logo , straightened . > 0 inside
            float arrow( float2 q , float tail )
            {
                float u = q.x < 0 ? q.x / tail : q.x;
                float a = clamp( 10 * atan2( q.y , .4 - u ) , -3.1416 , 3.1416 );
                float c = cos( a );
                float s = sin( a );

                float head = min( .05 * ( c + .5 ) - u , u );

                float k    = 10 / ( .4 - u );
                float body = ( c - .5 + 3 * u ) / sqrt( 9 + k * k * s * s );

                return max( head , min( body , .02 - u ) );
            }


            float4 frag( varyings v ) : SV_Target
            {
                float d     = arrow( v.q , v.info.z );
                float pixel = max( fwidth( v.q.x ) , fwidth( v.q.y ) ) + .000001;

                float inside = saturate( d / pixel + .5 );
                float edge   = saturate( ( d + clamp( pixel * 2.2 , .004 , .016 ) ) / pixel + .5 );

                float3 c = lerp( lerp( v.color , 1 , .12 ) , 1 , min( v.info.y , .9 ) );

                float4 col;
                col.rgb = lerp( float3( .09 , .05 , .13 ) , c , inside ); // the dark edge keeps it readable on a bright sky
                #ifndef UNITY_COLORSPACE_GAMMA
                col.rgb = GammaToLinearSpace( col.rgb );
                #endif
                col.a   = lerp( edge * _DarkEdge , 1 , inside ) * v.info.x;

                clip( col.a - .004 );
                return col;
            }

            ENDCG
        }
    }
    Fallback Off
}
