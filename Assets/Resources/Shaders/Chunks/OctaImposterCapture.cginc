// The picture taking half of OctaImposter ( the drawing half is OctaImposter.cginc ).
//
// The baker draws every mesh with Hidden/OctaImposterBake , which writes vertex colour + normal + depth.
// If a shader makes its colour or shape some other way ( leaves that turn to the camera , a life value , a texture ) ,
// give it its own pass and the baker uses that one instead :
//
//   Pass
//   {
//       Tags { "LightMode" = "ImposterCapture" }
//       Cull Off
//       CGPROGRAM
//       #pragma vertex vert
//       #pragma fragment frag
//       #include "Assets/Resources/Shaders/Chunks/OctaImposterCapture.cginc"
//
//       ImposterCaptureV2F vert( appdata_full v )
//       {
//           // do whatever the real vert does to the vertex here. _ImposterDir is towards the camera ( root space ) , for leaves that face it
//           return ImposterCaptureVert( v.vertex.xyz , v.normal , v.color );
//       }
//       ImposterCaptureOut frag( ImposterCaptureV2F i )
//       {
//           // color.a = 0 or a clip() for cut out leaves. The last one is the extra map , yours to fill
//           return ImposterCaptureFrag( i , i.color , i.normal , float4( 0 , 0 , 0 , 0 ) );
//       }
//       ENDCG
//   }

#ifndef OCTA_IMPOSTER_CAPTURE
#define OCTA_IMPOSTER_CAPTURE

#include "UnityCG.cginc"
#include "OctaImposter.cginc"

float3   _ImposterDir;      // towards this picture's camera , in the plant's root space
float4x4 _ImposterToRoot;   // this mesh's object space -> the plant's root space
float    _ImposterFlip;     // 1 or -1 : which way up this graphics API draws into textures ( the baker finds out )

struct ImposterCaptureV2F
{
    float4 pos    : SV_POSITION;
    float3 normal : TEXCOORD0;
    float  depth  : TEXCOORD1;
    float4 color  : TEXCOORD2;
};

struct ImposterCaptureOut
{
    float4 color  : SV_Target0;
    float4 normal : SV_Target1;
    float4 extra  : SV_Target2;
};

ImposterCaptureV2F ImposterCaptureVert( float3 vertex , float3 normal , float4 color )
{
    ImposterCaptureV2F o;
    float3 axes = _ImposterAxes.xyz;
    float3 p    = mul( _ImposterToRoot , float4( vertex , 1 ) ).xyz - _ImposterCenter.xyz;
    float3 right , up;
    ImposterBasis( _ImposterDir , right , up );

    // straight on , no perspective , sized to the ellipsoid as this camera sees it
    float3 q = float3( dot( p , right ) / length( axes * right ) , dot( p , up ) / length( axes * up ) , dot( p , _ImposterDir ) / length( axes * _ImposterDir ) );
    o.depth  = q.z * .5 + .5;
    o.pos    = float4( q.x * IMPOSTER_FILL , q.y * IMPOSTER_FILL * _ImposterFlip , 0 , 1 );

    #if defined( SHADER_API_GLCORE ) || defined( SHADER_API_GLES ) || defined( SHADER_API_GLES3 )
        o.pos.z = -q.z * .99;
    #else
        #if defined( UNITY_REVERSED_Z )
            o.pos.z = q.z * .495 + .5;
        #else
            o.pos.z = .5 - q.z * .495;
        #endif
    #endif

    o.normal = mul( (float3x3)_ImposterToRoot , normal );
    o.color  = color;
    return o;
}

ImposterCaptureOut ImposterCaptureFrag( ImposterCaptureV2F i , float4 color , float3 normal , float4 extra )
{
    ImposterCaptureOut o;
    o.color  = float4( color.rgb , 1 );
    o.normal = float4( normalize( normal ) * .5 + .5 , i.depth );
    o.extra  = extra;
    return o;
}

#endif
