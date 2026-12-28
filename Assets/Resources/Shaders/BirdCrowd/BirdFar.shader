// A bird that's only a few pixels big: 12 triangles that flap , wearing a little picture of the real bird from above
// and from below ( BirdStamp takes it once , when the kind first appears ).
Shader "Birds/BirdFar"
{
    Properties
    {
        _Stamp ( "Picture" , 2D ) = "white" {}
    }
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
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "../BirdBody/BirdBodyCore.cginc"
            #include "CrowdDraw.cginc"

            sampler2D _Stamp;

            struct v2f
            {
                float4 pos  : SV_POSITION;
                float2 uv   : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                float3 nor  : TEXCOORD2;
                UNITY_FOG_COORDS( 3 )
            };

            // vertex: x = out along the wing ( -1.15 .. 1.15 ) , z = forward
            v2f vert( float4 vertex : POSITION , uint id : SV_InstanceID )
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT( v2f , o );
                CrowdBird  k = _Placed[_First + id];
                BirdMoment m = (BirdMoment)0;
                m.phase = k.phase; m.amp = k.amp; m.seed = k.seed;

                // the same beat as the full bird: shoulder to wrist , wrist to tip
                float side = vertex.x < 0 ? -1 : 1 , q = abs( vertex.x );
                float a1 = BirdBend( .25 , 0 , m ) , a2 = BirdBend( .75 , 0 , m );
                float w1 = clamp( q - .08 , 0 , .42 ) , w2 = max( q - .5 , 0 );
                float tuck = 1 - .5 * _Beat1.w * k.amp * BirdStroke( k.phase ).z;
                float2 p = float2( min( q , .08 ) , 0 ) + tuck * ( w1 * float2( cos( a1 ) , sin( a1 ) ) + w2 * float2( cos( a2 ) , sin( a2 ) ) );
                float  an = q > .5 ? a2 : q > .08 ? a1 : 0;
                float3 P = float3( p.x * side * lerp( 1 , .2 , k.sit ) , p.y * ( 1 - k.sit ) + k.sit * .18 , vertex.z );
                float3 N = float3( -sin( an ) * side , cos( an ) , 0 );

                float3x3 R = CrowdTurn( k , k.sit * .6 );
                // This bird is as thin as paper. The smaller it gets the more it tips to face you , or seen from the side it's gone
                float3 V    = _WorldSpaceCameraPos - k.pos;
                float  d    = max( .01 , length( V ) );
                float  seen = k.size * abs( UNITY_MATRIX_P._m11 ) / ( 2 * d );      // share of the screen's height
                float3 up   = mul( R , float3( 0 , 1 , 0 ) ) , fw = mul( R , float3( 0 , 0 , 1 ) );
                V /= d;
                float  on   = dot( up , V );
                up = normalize( up + V * ( ( on < 0 ? -1 : 1 ) * .75 * ( 1 - abs( on ) ) * saturate( ( .021 - seen ) / .011 ) ) );
                fw = normalize( fw - up * dot( fw , up ) );
                R  = transpose( float3x3( cross( up , fw ) , up , fw ) );
                o.wpos = k.pos + mul( R , P ) * k.size * .5;
                o.nor  = mul( R , N );
                o.pos  = UnityWorldToClipPos( o.wpos );
                o.uv   = float2( vertex.x / 1.15 , vertex.z / 1.15 ) * .5 + .5;
                UNITY_TRANSFER_FOG( o , o.pos );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                float3 V = normalize( _WorldSpaceCameraPos - i.wpos ) , N = normalize( i.nor );
                bool under = dot( N , V ) < 0;
                float4 t = tex2D( _Stamp , float2( i.uv.x * .5 + ( under ? .5 : 0 ) , i.uv.y ) );
                // small pictures of thin things fade away: let less count as bird the smaller it gets
                float2 px = fwidth( i.uv ) * float2( 128 , 128 );
                clip( t.a - .4 / ( 1 + max( 0 , log2( max( px.x , px.y ) ) ) ) );
                float3 c  = t.rgb / max( t.a , .05 );
                float  nl = dot( under ? -N : N , normalize( _WorldSpaceLightPos0.xyz ) );
                float3 sky = max( 0 , ShadeSH9( float4( under ? -N : N , 1 ) ) );
                c *= sky + _LightColor0.rgb * ( max( 0 , ( nl + .35 ) / 1.35 ) + max( 0 , -nl ) * .22 );
                UNITY_APPLY_FOG( i.fogCoord , c );
                return float4( c , 1 );
            }
            ENDCG
        }
    }
}
