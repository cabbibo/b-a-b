// The tunnel of air behind a bird ( WrenWake ). Seven strands round it , one for each island's colour , slowly winding along
// it. Each one is a run of long thin leaves rather than a solid line , so you can see out from the inside.
Shader "Experimental/Wake"
{
    Properties
    {
        _Strength ( "How solid" , Range( 0 , 1 ) ) = .75
        _Width ( "Strand width ( of the tunnel's radius )" , Range( .01 , .4 ) ) = .09
        _Wind ( "Meters to wind once round" , Float ) = 140
        _Flow ( "How fast the leaves run along it ( meters a second )" , Float ) = 14
        _Leaf ( "Leaf length ( meters )" , Float ) = 22
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "Assets/Resources/Shaders/Chunks/hsv.cginc"

            #define STRANDS 7

            struct WakePoint
            {
                float3 position;
                float  born;
                float3 direction;
                float  along;
                float3 up;
                float  starts;
            };

            StructuredBuffer<WakePoint> _Points;

            float _Radius;
            float _Lasts;
            float _Now;
            float _Strength;
            float _Width;
            float _Wind;
            float _Flow;
            float _Leaf;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float  side : TEXCOORD0;   // -1 to 1 across the strand
                float  along : TEXCOORD1;  // meters
                float  fade : TEXCOORD2;
                nointerpolation float strand : TEXCOORD3;
                float  eye : TEXCOORD4;
            };

            v2f vert( uint vid : SV_VertexID )
            {
                v2f o;

                uint quad    = vid / 6;
                uint k       = vid % 6;
                uint strand  = quad % STRANDS;
                uint segment = quad / STRANDS;

                uint  end  = ( k == 1 || k == 2 || k == 4 ) ? 1 : 0;
                float side = ( k == 2 || k == 4 || k == 5 ) ? 1 : -1;

                WakePoint a = _Points[ segment ];
                WakePoint b = _Points[ segment + 1 ];
                WakePoint q = a;
                if ( end == 1 ) q = b;

                float age  = _Now - q.born;
                float grow = saturate( age / .5 );
                grow = 1 - ( 1 - grow ) * ( 1 - grow );                      // opens out behind the bird
                float old  = saturate( ( _Lasts - age ) / ( _Lasts * .3 ) );

                float  turn  = ( strand / (float)STRANDS + q.along / _Wind ) * 6.28318531;
                float3 right = normalize( cross( q.up , q.direction ) );
                float3 up    = cross( q.direction , right );
                float3 out2  = right * cos( turn ) + up * sin( turn );
                float3 round2 = -right * sin( turn ) + up * cos( turn );

                float  r = _Radius * ( .15 + .85 * grow ) * ( 1 + .25 * ( 1 - old ) );
                float3 world = q.position + out2 * r + round2 * side * _Width * _Radius * grow;

                o.pos    = mul( UNITY_MATRIX_VP , float4( world , 1 ) );
                o.side   = side;
                o.along  = q.along;
                o.fade   = old * grow;
                o.strand = strand;
                o.eye    = distance( world , _WorldSpaceCameraPos );

                // two different wakes , not joined : no triangle between them
                if ( b.starts > .5 ) o.pos = 0;

                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                // leaves running along it , each strand out of step with the next
                float l    = i.along / _Leaf + i.strand * .37 - _Now * _Flow / _Leaf;
                float t    = frac( l );
                float leaf = sin( t * 3.14159265 );
                leaf = pow( leaf , .8 ) * ( .55 + .45 * ( 1 - t ) );

                float edge = leaf - abs( i.side );
                float w    = fwidth( i.side ) + .001;
                float a    = saturate( edge / w + .5 );

                // fades right up close , so you aren't flying through a wall of them
                a *= i.fade * _Strength * saturate( ( i.eye - 1.5 ) / 5 );
                if ( a < .004 ) discard;

                float3 c = hsv( i.strand / STRANDS , .5 , 1 );
                c = lerp( c , 1 , .35 * saturate( edge * 1.5 ) );            // paler down its middle
                return float4( c * a , a );
            }
            ENDCG
        }
    }
}
