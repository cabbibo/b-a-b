// Particles/Laser : additive particles in the laser's colour . _Color is set from the laser each time it plays
// ( ConnectToCenter's Laser Start / Laser Hit Particles , a property block ) , times the particle's own colour
// ( keep Start Color white , fade it out with Color Over Lifetime ) . Round soft dots on their own , or a texture
Shader "Particles/Laser"
{
    Properties
    {
        [HDR] _Color ("Color ( set from the laser )", Color) = (1,1,1,1)
        _Brightness ("Brightness", Range(0,20)) = 2
        _MainTex ("Texture ( white = round dots )", 2D) = "white" {}
        _Falloff ("Dot Falloff ( softer edge , higher = smaller core )", Range(.1,8)) = 1.5
        _WhiteCore ("White Core ( hot middle )", Range(0,1)) = .3
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Blend One One
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _Brightness , _Falloff , _WhiteCore;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert( appdata v )
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID( v );
                o.pos = UnityObjectToClipPos( v.vertex );
                o.color = v.color;
                o.uv = TRANSFORM_TEX( v.uv , _MainTex );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                float d = pow( saturate( 1 - length( i.uv * 2 - 1 ) ) , _Falloff ); // ( a round soft dot )
                float a = d * tex2D( _MainTex , i.uv ).r * i.color.a;
                float3 col = lerp( _Color.rgb , 1 , saturate( d * d ) * _WhiteCore ) * i.color.rgb;
                return float4( col * a * _Brightness , 0 );
            }
            ENDCG
        }
    }
}
