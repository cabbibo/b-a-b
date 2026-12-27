// What Tools > Octahedral Imposter draws with. Nothing in the game uses it.
Shader "Hidden/OctaImposterBake"
{
    CGINCLUDE
    #include "Assets/Resources/Shaders/Chunks/OctaImposterCapture.cginc"
    ENDCG

    SubShader
    {
        // 0 : take one picture of a mesh ( see OctaImposterCapture for giving a shader its own )
        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            struct bakeInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color  : COLOR;
            };

            ImposterCaptureV2F vert( bakeInput vert )
            {
                return ImposterCaptureVert( vert.vertex.xyz , vert.normal , vert.color );
            }

            ImposterCaptureOut frag( ImposterCaptureV2F v )
            {
                return ImposterCaptureFrag( v , v.color , v.normal , float4( 0 , 0 , 0 , 0 ) );
            }
            ENDCG
        }

        // 1 : the big picture -> its real size. Colour , normal and depth only count where the plant is ( premultiplied )
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            sampler2D _BigColor , _BigNormal , _BigExtra;
            float     _BigScale;   // how many times bigger
            float     _BigTexel;

            struct bakeInput  { float4 vertex : POSITION; float4 texcoord : TEXCOORD0; };
            struct bakeV2F    { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            struct bakeOut    { float4 color : SV_Target0; float4 normal : SV_Target1; float4 extra : SV_Target2; float4 depth : SV_Target3; };

            bakeV2F vert( bakeInput vert )
            {
                bakeV2F o;
                o.pos = float4( ( vert.vertex.xy * 2 - 1 ) * float2( 1 , _ImposterFlip ) , 0 , 1 );
                o.uv  = vert.texcoord.xy;
                return o;
            }

            bakeOut frag( bakeV2F v )
            {
                bakeOut o;
                o.color = o.normal = o.extra = o.depth = 0;
                int n = (int)_BigScale;
                for ( int x = 0; x < n; x++ )
                {
                    for ( int y = 0; y < n; y++ )
                    {
                        float4 uv = float4( v.uv + ( float2( x , y ) + .5 - n * .5 ) * _BigTexel , 0 , 0 );
                        float  a  = tex2Dlod( _BigColor , uv ).a > .5 ? 1 : 0;
                        float4 nd = tex2Dlod( _BigNormal , uv );
                        o.color  += float4( tex2Dlod( _BigColor , uv ).rgb , 1 ) * a;
                        o.normal += float4( nd.xyz * 2 - 1 , 1 ) * a;
                        o.extra  += float4( tex2Dlod( _BigExtra , uv ) ) * a;
                        o.depth  += float4( nd.w , 0 , 0 , 1 ) * a;
                    }
                }
                float s = 1 / (float)( n * n );
                o.color *= s; o.normal *= s; o.extra *= s; o.depth *= s;
                return o;
            }
            ENDCG
        }

        // 2 : into the atlas. Where the plant isn't , fill with what's nearby ( from ever smaller mips ) ,
        // so that when the atlas gets its own mips the empty bits don't leak into the edges
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            sampler2D _CellColor , _CellNormal , _CellExtra , _CellDepth;
            float     _CellMips;

            struct bakeInput  { float4 vertex : POSITION; float4 texcoord : TEXCOORD0; };
            struct bakeV2F    { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            struct bakeOut    { float4 color : SV_Target0; float4 normal : SV_Target1; float4 extra : SV_Target2; };

            bakeV2F vert( bakeInput vert )
            {
                bakeV2F o;
                o.pos = float4( ( vert.vertex.xy * 2 - 1 ) * float2( 1 , _ImposterFlip ) , 0 , 1 );
                o.uv  = vert.texcoord.xy;
                return o;
            }

            bakeOut frag( bakeV2F v )
            {
                float4 c = 0 , n = 0 , e = 0 , d = 0;
                float  a = tex2Dlod( _CellColor , float4( v.uv , 0 , 0 ) ).a;
                for ( int i = 0; i <= (int)_CellMips; i++ )
                {
                    float4 uv = float4( v.uv , 0 , i );
                    c = tex2Dlod( _CellColor , uv );
                    n = tex2Dlod( _CellNormal , uv );
                    e = tex2Dlod( _CellExtra , uv );
                    d = tex2Dlod( _CellDepth , uv );
                    if ( c.a > .02 ) break;
                }
                float w = 1 / max( c.a , 1e-4 );
                bakeOut o;
                o.color  = float4( c.rgb * w , a );
                o.normal = float4( normalize( n.xyz + 1e-5 ) * .5 + .5 , d.x * w );
                o.extra  = e * w;
                return o;
            }
            ENDCG
        }
    }
}
