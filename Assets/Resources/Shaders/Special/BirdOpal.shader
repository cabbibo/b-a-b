// Bird Text made of opal : TextMeshPro/Bird Text , with the face traced down into an opal stone.
// Opal's colour is light diffracting off tiny stacked silica spheres : the stone is made of patches ( cells ) ,
// each a lattice at its own angle , each flashing its own colour when you look at it from the right angle
// ( Bragg ) . Each pixel marches a ray down into the stone through those patches , through milky silica that
// soaks it up the deeper it goes , and the letters are domed like a polished cabochon ( refracting the trace ,
// with a gloss highlight ) . Three versions ( Opal Version ) :
//   Fire    : white precious opal , milky blue white body , bright patches of every colour
//   Crystal : crystal / jelly opal , clear glowing body , long rolling streaks of flash deep down + pinfire
//   Black   : black opal , a near black body with big saturated harlequin ( square ) patches
Shader "TextMeshPro/Bird Opal" {

Properties {
	[KeywordEnum(Fire, Crystal, Black)] _Opal ("Opal Version", Float) = 0
	_OpalAmount			("Opal Amount ( 0 = the face colour )", Range(0,1)) = 1
	_ColorMultiplier	("Color Multiplier ( the whole thing , to turn it down )", Range(0,2)) = 1
	_OpalBody			("Opal Body Tint", Color) = (1,1,1,1)
	_OpalFire			("Opal Fire ( flash brightness )", Range(0,8)) = 2
	_OpalScale			("Opal Patch Scale ( patches per unit )", float) = 2
	_OpalEvenPatches	("Opal Even Patches ( Crystal : 0 = tall streaks , 1 = 1:1 )", Range(0,1)) = 0
	_OpalRoundness		("Opal Roundness ( 0 = sharp edged patches , 1 = round soft blobs )", Range(0,1)) = .7
	_OpalDarkness		("Opal Darkness ( contrast : darker stone , brighter flash )", Range(0,1)) = 0
	_OpalDepth			("Opal Depth ( how far down it traces , units )", float) = .6
	_OpalSteps			("Opal Trace Steps", Range(1,16)) = 8
	_OpalMilk			("Opal Milkiness ( soaks the deep flash up )", Range(0,20)) = 3
	_OpalSharpness		("Opal Flash Sharpness ( narrower angle each patch flashes at )", Range(1,64)) = 10
	_OpalSpacing		("Opal Colour Spread ( how much the colour shifts with angle )", Range(0,6)) = 2
	_OpalShimmer		("Opal Shimmer ( drift , so still text still plays )", Range(0,1)) = .3
	_OpalShimmerSpeed	("Opal Shimmer Speed", Range(0,4)) = .4
	_OpalDome			("Opal Dome ( cabochon roundness )", Range(0,4)) = 1
	_OpalDomeWidth		("Opal Dome Width ( pixels in from the edge )", Range(1,40)) = 8
	_OpalRefract		("Opal Refraction ( the dome bending the trace )", Range(0,2)) = .5
	_OpalGloss			("Opal Gloss", Range(0,4)) = 1
	_OpalGlossPower		("Opal Gloss Sharpness", Range(2,256)) = 60
	// a Screen Space Overlay canvas ( the menu ) has no camera to tilt against and its units are pixels : this
	// puts the stone ( and the bands ) on the screen instead , measured in screen heights , looked at from an eye
	// out in front of the screen's middle ( so the play changes across the screen )
	[ToggleUI] _OpalScreen	("Opal Screen Space ( on for menu / overlay text )", Float) = 0
	_OpalScreenScale	("Opal Screen Scale ( units per screen height )", float) = 10
	_OpalScreenEye		("Opal Screen Eye Distance ( screen heights , nearer = more change across it )", Range(0.2,5)) = 1
	// the text's colour picks between these ( the menu greys the options that aren't selected ) : white = Opal
	// Darkness and Opal Lit Brightness , grey = Opal Dim Darkness
	_OpalDimDarkness	("Opal Dim Darkness ( grey text , the menu's unselected : contrast / darkness )", Range(0,1)) = 0
	_OpalLitBrightness	("Opal Lit Brightness ( white text , the menu's selected )", Range(0,4)) = 1
	_OpalDimBrightness	("Opal Dim Brightness ( grey text )", Range(0,4)) = 1
	_OpalLitContrast	("Opal Lit Contrast ( white text , more on top of its darkness )", Range(-1,4)) = 0
	_OpalDimContrast	("Opal Dim Contrast ( grey text )", Range(-1,4)) = 0

	_IriFace			("Iridescence Face", Range(0,1)) = 1
	_IriOutline			("Iridescence Outline", Range(0,1)) = 0.5
	_IriOutlineOffset	("Iridescence Outline Hue Offset", Range(0,1)) = 0.5
	_IriBrightness		("Iridescence Brightness", Range(-30,30)) = 1.2
	_IriScale			("Iridescence Band Scale", float) = 1
	_IriAngle			("Iridescence Band Angle", Range(0, 6.2831853)) = 0.8
	_IriContour			("Iridescence Contour Bands", Range(-10,10)) = 2
	_IriView			("Iridescence View Shift", Range(-5,5)) = 0.5
	_IriSpeed			("Iridescence Speed", Range(-2,2)) = 0.1
	_IriNoise			("Iridescence Noise ( 0 lines , 1 noise )", Range(0,1)) = 1
	_IriNoiseSize		("Iridescence Noise Size", float) = 0.5
	_IriNoiseBands		("Iridescence Noise Bands", Range(0,5)) = 1.5
	_IriNoiseSpeed		("Iridescence Noise Speed", Range(-2,2)) = 0.15

	[HDR]_ShineColor	("Shine Color", Color) = (1,1,1,0)
	_ShineScale			("Shine Scale", float) = 0.25
	_ShineWidth			("Shine Width", Range(0.001,0.5)) = 0.08
	_ShineSpeed			("Shine Speed", Range(-2,2)) = 0.3

	[ToggleUI] _Solid		("Solid ( cut out , no see through )", Float) = 1
	_SolidCutoff		("Solid Cutoff", Range(0.01,1)) = 0.5

	[Enum(UnityEngine.Rendering.CompareFunction)] _ZTestMode ("ZTest", Float) = 4
	// set by BirdTextShaderGUI's 'Transparent' : off = writes depth , drawn as solid cut out ( so it can cast shadows )
	[HideInInspector] _ZWrite ("ZWrite", Float) = 0
	[HideInInspector] _ShadowColorMask ("Shadow Color Mask", Float) = 15
	[HideInInspector] _DstBlend ("Dst Blend", Float) = 10

	_FaceTex			("Face Texture", 2D) = "white" {}
	_FaceUVSpeedX		("Face UV Speed X", Range(-5, 5)) = 0.0
	_FaceUVSpeedY		("Face UV Speed Y", Range(-5, 5)) = 0.0
	[HDR]_FaceColor		("Face Color", Color) = (1,1,1,1)
	_FaceDilate			("Face Dilate", Range(-1,1)) = 0

	[HDR]_OutlineColor	("Outline Color", Color) = (0,0,0,1)
	_OutlineTex			("Outline Texture", 2D) = "white" {}
	_OutlineUVSpeedX	("Outline UV Speed X", Range(-5, 5)) = 0.0
	_OutlineUVSpeedY	("Outline UV Speed Y", Range(-5, 5)) = 0.0
	_OutlineWidth		("Outline Thickness", Range(0, 1)) = 0
	_OutlineSoftness	("Outline Softness", Range(0,1)) = 0

	_Bevel				("Bevel", Range(0,1)) = 0.5
	_BevelOffset		("Bevel Offset", Range(-0.5,0.5)) = 0
	_BevelWidth			("Bevel Width", Range(-.5,0.5)) = 0
	_BevelClamp			("Bevel Clamp", Range(0,1)) = 0
	_BevelRoundness		("Bevel Roundness", Range(0,1)) = 0

	_LightAngle			("Light Angle", Range(0.0, 6.2831853)) = 3.1416
	[HDR]_SpecularColor	("Specular", Color) = (1,1,1,1)
	_SpecularPower		("Specular", Range(0,4)) = 2.0
	_Reflectivity		("Reflectivity", Range(5.0,15.0)) = 10
	_Diffuse			("Diffuse", Range(0,1)) = 0.5
	_Ambient			("Ambient", Range(1,0)) = 0.5

	_BumpMap 			("Normal map", 2D) = "bump" {}
	_BumpOutline		("Bump Outline", Range(0,1)) = 0
	_BumpFace			("Bump Face", Range(0,1)) = 0

	_ReflectFaceColor	("Reflection Color", Color) = (0,0,0,1)
	_ReflectOutlineColor("Reflection Color", Color) = (0,0,0,1)
	_Cube 				("Reflection Cubemap", Cube) = "black" { /* TexGen CubeReflect */ }
	_EnvMatrixRotation	("Texture Rotation", vector) = (0, 0, 0, 0)


	[HDR]_UnderlayColor	("Border Color", Color) = (0,0,0, 0.5)
	_UnderlayOffsetX	("Border OffsetX", Range(-1,1)) = 0
	_UnderlayOffsetY	("Border OffsetY", Range(-1,1)) = 0
	_UnderlayDilate		("Border Dilate", Range(-1,1)) = 0
	_UnderlaySoftness	("Border Softness", Range(0,1)) = 0

	[HDR]_GlowColor			("Color", Color) = (0, 1, 0, 0.5)
	_GlowOffset			("Offset", Range(-1,1)) = 0
	_GlowInner			("Inner", Range(0,1)) = 0.05
	_GlowOuter			("Outer", Range(0,1)) = 0.05
	_GlowPower			("Falloff", Range(1, 0)) = 0.75

	_WeightNormal		("Weight Normal", float) = 0
	_WeightBold			("Weight Bold", float) = 0.5

	_ShaderFlags		("Flags", float) = 0
	_ScaleRatioA		("Scale RatioA", float) = 1
	_ScaleRatioB		("Scale RatioB", float) = 1
	_ScaleRatioC		("Scale RatioC", float) = 1

	_MainTex			("Font Atlas", 2D) = "white" {}
	_TextureWidth		("Texture Width", float) = 512
	_TextureHeight		("Texture Height", float) = 512
	_GradientScale		("Gradient Scale", float) = 5.0
	_ScaleX				("Scale X", float) = 1.0
	_ScaleY				("Scale Y", float) = 1.0
	_PerspectiveFilter	("Perspective Correction", Range(0, 1)) = 0.875
	_Sharpness			("Sharpness", Range(-1,1)) = 0

	_VertexOffsetX		("Vertex OffsetX", float) = 0
	_VertexOffsetY		("Vertex OffsetY", float) = 0

	_MaskCoord			("Mask Coordinates", vector) = (0, 0, 32767, 32767)
	_ClipRect			("Clip Rect", vector) = (-32767, -32767, 32767, 32767)
	_MaskSoftnessX		("Mask SoftnessX", float) = 0
	_MaskSoftnessY		("Mask SoftnessY", float) = 0

	_StencilComp		("Stencil Comparison", Float) = 8
	_Stencil			("Stencil ID", Float) = 0
	_StencilOp			("Stencil Operation", Float) = 0
	_StencilWriteMask	("Stencil Write Mask", Float) = 255
	_StencilReadMask	("Stencil Read Mask", Float) = 255

	_CullMode			("Cull Mode", Float) = 0
	_ColorMask			("Color Mask", Float) = 15
}

SubShader {

	Tags
	{
		"Queue"="Transparent"
		"IgnoreProjector"="True"
		"RenderType"="Transparent"
	}

	Stencil
	{
		Ref [_Stencil]
		Comp [_StencilComp]
		Pass [_StencilOp]
		ReadMask [_StencilReadMask]
		WriteMask [_StencilWriteMask]
	}

	Cull [_CullMode]
	ZWrite [_ZWrite]
	Lighting Off
	Fog { Mode Off }
	ZTest [_ZTestMode]
	Blend One [_DstBlend]
	ColorMask [_ColorMask]

	Pass {
		CGPROGRAM
		#pragma target 3.0
		#pragma vertex VertShader
		#pragma fragment PixShader
		#pragma shader_feature __ BEVEL_ON
		#pragma shader_feature __ UNDERLAY_ON UNDERLAY_INNER
		#pragma shader_feature __ GLOW_ON

		#pragma multi_compile __ UNITY_UI_CLIP_RECT
		#pragma multi_compile __ UNITY_UI_ALPHACLIP
		#pragma shader_feature_local _OPAL_FIRE _OPAL_CRYSTAL _OPAL_BLACK

		#include "UnityCG.cginc"
		#include "UnityUI.cginc"
		#include "Assets/Plugins/TextMesh Pro/Resources/Shaders/TMPro_Properties.cginc"
		#include "Assets/Plugins/TextMesh Pro/Resources/Shaders/TMPro.cginc"
		#include "../Chunks/zucconi.cginc"
		#include "../Chunks/snoise.cginc"

		float _IriFace;
		float _IriOutline;
		float _IriOutlineOffset;
		float _IriBrightness;
		float _Solid;
		float _SolidCutoff;
		float _ColorMultiplier;
		float _IriScale;
		float _IriAngle;
		float _IriContour;
		float _IriView;
		float _IriSpeed;
		float _IriNoise;
		float _IriNoiseSize;
		float _IriNoiseBands;
		float _IriNoiseSpeed;

		float4 _ShineColor;
		float _ShineScale;
		float _ShineWidth;
		float _ShineSpeed;

		struct vertex_t {
			UNITY_VERTEX_INPUT_INSTANCE_ID
			float4	position		: POSITION;
			float3	normal			: NORMAL;
			fixed4	color			: COLOR;
			float2	texcoord0		: TEXCOORD0;
			float2	texcoord1		: TEXCOORD1;
		};


		struct pixel_t {
			UNITY_VERTEX_INPUT_INSTANCE_ID
			UNITY_VERTEX_OUTPUT_STEREO
			float4	position		: SV_POSITION;
			fixed4	color			: COLOR;
			float2	atlas			: TEXCOORD0;		// Atlas
			float4	param			: TEXCOORD1;		// alphaClip, scale, bias, weight
			float4	mask			: TEXCOORD2;		// Position in object space(xy), pixel Size(zw)
			float3	viewDir			: TEXCOORD3;

		#if (UNDERLAY_ON || UNDERLAY_INNER)
			float4	texcoord2		: TEXCOORD4;		// u,v, scale, bias
			fixed4	underlayColor	: COLOR1;
		#endif
			float4 textures			: TEXCOORD5;
			float4 iri				: TEXCOORD6;		// object position(xy), view shift(z), brightness(w)
			float3 opalView			: TEXCOORD7;		// toward the camera , object space
		};

		// Used by Unity internally to handle Texture Tiling and Offset.
		float4 _FaceTex_ST;
		float4 _OutlineTex_ST;

		#include "../Chunks/Opal.cginc"

		pixel_t VertShader(vertex_t input)
		{
			pixel_t output;

			UNITY_INITIALIZE_OUTPUT(pixel_t, output);
			UNITY_SETUP_INSTANCE_ID(input);
			UNITY_TRANSFER_INSTANCE_ID(input,output);
			UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

			float bold = step(input.texcoord1.y, 0);

			float4 vert = input.position;
			vert.x += _VertexOffsetX;
			vert.y += _VertexOffsetY;

			float4 vPosition = UnityObjectToClipPos(vert);

			float2 pixelSize = vPosition.w;
			pixelSize /= float2(_ScaleX, _ScaleY) * abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
			float scale = rsqrt(dot(pixelSize, pixelSize));
			scale *= abs(input.texcoord1.y) * _GradientScale * (_Sharpness + 1);
			if (UNITY_MATRIX_P[3][3] == 0) scale = lerp(abs(scale) * (1 - _PerspectiveFilter), scale, abs(dot(UnityObjectToWorldNormal(input.normal.xyz), normalize(WorldSpaceViewDir(vert)))));

			float weight = lerp(_WeightNormal, _WeightBold, bold) / 4.0;
			weight = (weight + _FaceDilate) * _ScaleRatioA * 0.5;

			float bias =(.5 - weight) + (.5 / scale);

			float alphaClip = (1.0 - _OutlineWidth * _ScaleRatioA - _OutlineSoftness * _ScaleRatioA);

		#if GLOW_ON
			alphaClip = min(alphaClip, 1.0 - _GlowOffset * _ScaleRatioB - _GlowOuter * _ScaleRatioB);
		#endif

			alphaClip = alphaClip / 2.0 - ( .5 / scale) - weight;

		#if (UNDERLAY_ON || UNDERLAY_INNER)
			float4 underlayColor = _UnderlayColor;
			underlayColor.rgb *= underlayColor.a;

			float bScale = scale;
			bScale /= 1 + ((_UnderlaySoftness*_ScaleRatioC) * bScale);
			float bBias = (0.5 - weight) * bScale - 0.5 - ((_UnderlayDilate * _ScaleRatioC) * 0.5 * bScale);

			float x = -(_UnderlayOffsetX * _ScaleRatioC) * _GradientScale / _TextureWidth;
			float y = -(_UnderlayOffsetY * _ScaleRatioC) * _GradientScale / _TextureHeight;
			float2 bOffset = float2(x, y);
		#endif

			// Generate UV for the Masking Texture
			float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
			float2 maskUV = (vert.xy - clampedRect.xy) / (clampedRect.zw - clampedRect.xy);

			// Support for texture tiling and offset
			float2 textureUV = UnpackUV(input.texcoord1.x);
			float2 faceUV = TRANSFORM_TEX(textureUV, _FaceTex);
			float2 outlineUV = TRANSFORM_TEX(textureUV, _OutlineTex);


			output.position = vPosition;
			output.color = input.color;
			output.atlas =	input.texcoord0;
			output.param =	float4(alphaClip, scale, bias, weight);
			output.mask = half4(vert.xy * 2 - clampedRect.xy - clampedRect.zw, 0.25 / (0.25 * half2(_MaskSoftnessX, _MaskSoftnessY) + pixelSize.xy));
			output.viewDir =	mul((float3x3)_EnvMatrix, _WorldSpaceCameraPos.xyz - mul(unity_ObjectToWorld, vert).xyz);
			#if (UNDERLAY_ON || UNDERLAY_INNER)
			output.texcoord2 = float4(input.texcoord0 + bOffset, bScale, bBias);
			output.underlayColor =	underlayColor;
			#endif
			output.textures = float4(faceUV, outlineUV);

			// tilting the text against the camera slides the colors around ( like real iridescence )
			float3 objView = ObjSpaceViewDir(vert);
			// ( a Screen Space Overlay canvas can give zero here : normalizing it was NaN , and the whole letter black )
			objView = dot(objView, objView) > 1e-8 ? normalize(objView) : float3(0, 0, -1);
			float2 iriPos = vert.xy;
			if (_OpalScreen > .5) {
				// ( -aspect/2 .. aspect/2 , -.5 .. .5 : screen heights from the middle )
				float2 screen = vPosition.xy / vPosition.w * .5 * float2(_ScreenParams.x / _ScreenParams.y, 1);
				iriPos = screen * _OpalScreenScale;
				objView = normalize(float3(-screen, -_OpalScreenEye)); // toward the eye ( the text faces -z )
			}
			output.iri = float4(iriPos, objView.x + objView.y, _IriBrightness);
			output.opalView = objView;

			return output;
		}


		fixed4 PixShader(pixel_t input) : SV_Target
		{
			UNITY_SETUP_INSTANCE_ID(input);

			float c = tex2D(_MainTex, input.atlas).a;

		#ifndef UNDERLAY_ON
			clip(c - input.param.x);
		#endif

			float	scale	= input.param.y;
			float	bias	= input.param.z;
			float	weight	= input.param.w;
			float	sd = (bias - c) * scale;

			float outline = (_OutlineWidth * _ScaleRatioA) * scale;
			float softness = (_OutlineSoftness * _ScaleRatioA) * scale;

			half4 faceColor = _FaceColor;
			half4 outlineColor = _OutlineColor;

			faceColor.rgb *= input.color.rgb;

			faceColor *= tex2D(_FaceTex, input.textures.xy + float2(_FaceUVSpeedX, _FaceUVSpeedY) * _Time.y);
			outlineColor *= tex2D(_OutlineTex, input.textures.zw + float2(_OutlineUVSpeedX, _OutlineUVSpeedY) * _Time.y);

			// Iridescence : bands across the text ( straight lines , or swirly noise ) + bands following each letter's edge + view shift + time
			float2 bandDir = float2(cos(_IriAngle), sin(_IriAngle));
			float bandPos = dot(input.iri.xy, bandDir);
			float noiseBands = snoise(float3(input.iri.xy * _IriScale * _IriNoiseSize, _Time.y * _IriNoiseSpeed)) * _IriNoiseBands;
			float hue = lerp(bandPos * _IriScale, noiseBands, _IriNoise)
					  + (c - 0.5) * _IriContour
					  + input.iri.z * _IriView
					  + _Time.y * _IriSpeed;

			faceColor.rgb = lerp(faceColor.rgb, faceColor.rgb * zucconi(frac(hue)) * input.iri.w, _IriFace);
			outlineColor.rgb = lerp(outlineColor.rgb, outlineColor.rgb * zucconi(frac(hue + _IriOutlineOffset)) * input.iri.w, _IriOutline);

			// Opal : the dome ( from how far in from the letter's edge ) , the trace down into it , the gloss on top
			float inside = saturate(-sd / _OpalDomeWidth);
			float dome = sqrt(1 - (1 - inside) * (1 - inside)); // a round cabochon edge
			float2 domeNor = float2(-ddx(dome), ddy(dome)) * _OpalDomeWidth * _OpalDome;

			float3 view = normalize(input.opalView);
			view.z = -abs(view.z); // from the back too : seen as if from the front ( the trace always goes into the stone )
			float  st = _Time.y * _OpalShimmerSpeed;
			view = normalize(view + float3(sin(st), cos(st * .77), 0) * _OpalShimmer * .3); // the play drifts a little on its own
			float3 rd = normalize(-view + float3(domeNor * _OpalRefract, 0));

			float jitter = frac(52.9829189 * frac(dot(input.position.xy, float2(.06711056, .00583715))));
			float trans;
			float3 opalFire = OpalTrace(float3(input.iri.xy, 0), rd, float3(0, 0, -1), jitter, trans);
			// white text : Opal Darkness , brighter by Lit Brightness . grey ( half or less ) : Dim Darkness
			float dim = saturate((1 - max(input.color.r, max(input.color.g, input.color.b))) * 2);
			float dark = lerp(_OpalDarkness, _OpalDimDarkness, dim);
			float3 opal = OpalBody() * _OpalBody.rgb * lerp(.35, 1, 1 - trans * .7) * (1 - dark * .9)
						+ opalFire * _OpalFire * OpalFireScale() * (1 + dark);
			float contrast = lerp(_OpalLitContrast, _OpalDimContrast, dim);
			opal = pow(max(opal, 0), max(1 + dark + contrast, .05)); // ( the contrast : darks go darker , bright flash stays )
			opal *= lerp(_OpalLitBrightness, _OpalDimBrightness, dim);

			faceColor.rgb = lerp(faceColor.rgb, opal, _OpalAmount);

			faceColor = GetColor(sd, faceColor, outlineColor, outline, softness);

			// the polish : a highlight off the dome
			float3 domeN = normalize(float3(domeNor, 1));
			float  gloss = pow(saturate(dot(domeN, normalize(float3(-.35, .55, 1)))), _OpalGlossPower);
			faceColor.rgb += gloss * _OpalGloss * faceColor.a * _OpalAmount;

			// Shine : a bright band that sweeps across the text ( off while Shine Color alpha is 0 )
			float shinePos = frac(bandPos * _ShineScale - _Time.y * _ShineSpeed);
			float shine = saturate(1 - abs(shinePos - 0.5) / _ShineWidth);
			faceColor.rgb += _ShineColor.rgb * _ShineColor.a * shine * shine * faceColor.a;

		#if BEVEL_ON
			float3 dxy = float3(0.5 / _TextureWidth, 0.5 / _TextureHeight, 0);
			float3 n = GetSurfaceNormal(input.atlas, weight, dxy);

			float3 bump = UnpackNormal(tex2D(_BumpMap, input.textures.xy + float2(_FaceUVSpeedX, _FaceUVSpeedY) * _Time.y)).xyz;
			bump *= lerp(_BumpFace, _BumpOutline, saturate(sd + outline * 0.5));
			n = normalize(n- bump);

			float3 light = normalize(float3(sin(_LightAngle), cos(_LightAngle), -1.0));

			float3 col = GetSpecular(n, light);
			faceColor.rgb += col*faceColor.a;
			faceColor.rgb *= 1-(dot(n, light)*_Diffuse);
			faceColor.rgb *= lerp(_Ambient, 1, n.z*n.z);

			fixed4 reflcol = texCUBE(_Cube, reflect(input.viewDir, -n));
			faceColor.rgb += reflcol.rgb * lerp(_ReflectFaceColor.rgb, _ReflectOutlineColor.rgb, saturate(sd + outline * 0.5)) * faceColor.a;
		#endif

		#if UNDERLAY_ON
			float d = tex2D(_MainTex, input.texcoord2.xy).a * input.texcoord2.z;
			faceColor += input.underlayColor * saturate(d - input.texcoord2.w) * (1 - faceColor.a);
		#endif

		#if UNDERLAY_INNER
			float d = tex2D(_MainTex, input.texcoord2.xy).a * input.texcoord2.z;
			faceColor += input.underlayColor * (1 - saturate(d - input.texcoord2.w)) * saturate(1 - sd) * (1 - faceColor.a);
		#endif

		#if GLOW_ON
			float4 glowColor = GetGlowColor(sd, scale);
			faceColor.rgb += glowColor.rgb * glowColor.a;
		#endif

		// Alternative implementation to UnityGet2DClipping with support for softness.
		#if UNITY_UI_CLIP_RECT
			half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
			faceColor *= m.x * m.y;
		#endif

		#if UNITY_UI_ALPHACLIP
			clip(faceColor.a - 0.001);
		#endif

		faceColor.rgb *= _ColorMultiplier;

		// Solid : the letters themselves don't blend with what's behind ( so they stay rainbow over
		// bright white ) , their soft edge is cut instead. Vertex alpha ( a menu option's dimmed
		// offColor , CanvasGroup fades ) still blends as normal , dithering it looked speckled / greyed
		if (_Solid > 0.5) {
			clip(faceColor.a - _SolidCutoff);
			return float4(faceColor.rgb / max(faceColor.a, 0.0001), 1) * input.color.a;
		}

  		return faceColor * input.color.a;
		}

		ENDCG
	}

	// shadows ( and the camera's depth texture ) , the letters cut out of the distance field. Only used when it's
	// in a Geometry queue ( BirdTextShaderGUI , Transparent off ) and the renderer has Cast Shadows on
	Pass {
		Name "ShadowCaster"
		Tags { "LightMode"="ShadowCaster" }
		ZWrite On ZTest LEqual Cull Off Blend Off ColorMask [_ShadowColorMask] // ( 0 on a UI canvas's text : a canvas draws every pass , this one included )

		CGPROGRAM
		#pragma target 3.0
		#pragma vertex VertShadow
		#pragma fragment FragShadow
		#pragma multi_compile_shadowcaster
		#include "UnityCG.cginc"

		sampler2D _MainTex;
		float _FaceDilate;
		float _ScaleRatioA;

		struct appdata_shadow {
			float4 vertex : POSITION;
			float3 normal : NORMAL;
			float2 uv : TEXCOORD0;
		};

		struct v2f_shadow {
			V2F_SHADOW_CASTER;
			float2 uv : TEXCOORD1;
		};

		v2f_shadow VertShadow(appdata_shadow v)
		{
			v2f_shadow o;
			TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
			o.uv = v.uv;
			return o;
		}

		float4 FragShadow(v2f_shadow i) : SV_Target
		{
			// .5 is the letter's edge in the distance field , the face dilate pushes it out
			clip(tex2D(_MainTex, i.uv).a - (.5 - _FaceDilate * _ScaleRatioA * .5));
			SHADOW_CASTER_FRAGMENT(i)
		}
		ENDCG
	}
}

Fallback "TextMeshPro/Mobile/Distance Field"
CustomEditor "BirdTextShaderGUI"
}
