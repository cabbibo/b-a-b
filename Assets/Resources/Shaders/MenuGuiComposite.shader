// the menu's own post ( MenuGuiPost ) laid over the screen : its colour is premultiplied ( the text drawn onto
// see-through black ) , how solid it is comes from the copy taken before the post ( _Mask : posts don't all keep
// that ) . So what the post adds outside the letters ( glow , grain ) adds on , the letters cover
Shader "Hidden/MenuGuiComposite"
{
	Properties
	{
		_MainTex ("Texture", 2D) = "black" {}
		_Mask ("Mask ( before the post )", 2D) = "black" {}
	}

	SubShader
	{
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
		Cull Off ZWrite Off ZTest Always
		Blend One OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _MainTex;
			sampler2D _Mask;

			struct v2f
			{
				float4 pos   : SV_POSITION;
				float2 uv    : TEXCOORD0;
				fixed4 color : COLOR;
			};

			v2f vert(appdata_full v)
			{
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.texcoord.xy;
				o.color = v.color;
				return o;
			}

			fixed4 frag(v2f i) : SV_Target
			{
				float4 c = tex2D(_MainTex, i.uv);
				c.rgb = max(c.rgb, 0);
				c.a = saturate(tex2D(_Mask, i.uv).a);
				return c * i.color.a;
			}
			ENDCG
		}
	}
}
