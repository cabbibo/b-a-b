// The crystals round a CrystalDrop's ring ( and flying along its curves ) : the same as its cut crystals ( CrystalDropCut,
// FantasyCrystals/ShardShader ), so they all look alike - rays refracted in through each face ( split r / g / b ), marched
// through moving tri noise + a bright centre orb, coloured off the scene's colour map ( Hue Start + Hue Size x the noise ).
//
// Each one's read straight from the simulation's buffer ( _Particles, CrystalDrop.compute ) by its instance : nor = its
// x, tan = the way it points ( y ), uv.x = its size, uv.y = how bright, debug.y = how far round the ring.
// Drawn with DrawMeshInstancedIndirect ( its values from the CrystalDrop's Look, per draw )
Shader "Custom/CrystalDropCrystal"
{
  Properties {

    _NumSteps("Num Trace Steps",int) = 10
    _DeltaStepSize("DeltaStepSize",float) = .01
    _StepRefractionMultiplier("StepRefractionMultiplier", float) = 0

    _IndexOfRefraction("_IndexOfRefraction",float) = .8
    _ColorSplit("_ColorSplit",float) = .8
    _Contrast("_Constrast",float) = .8
    _ColorMultiplier("_ColorMultiplier",float) = 1

    _CenterOrbOffset ("CenterOrbOffset", Vector) = (0,0,0)
    _CenterOrbFalloff("CenterOrbFalloff", float) = 6
    _CenterOrbFalloffSharpness("CenterOrbFalloffSharpness", float) = 1
    _CenterOrbImportance("CenterOrbImportance", float) = .3

    _NoiseOffset ("NoiseOffset", Vector) = (0,0,0)
    _NoiseSize("NoiseSize", float) = 1
    _NoiseSpeed("NoiseSpeed", float) = 1
    _NoiseImportance("NoiseImportance", float) = 1
    _NoiseSharpness("NoiseSharpness",float) = 1
    _NoiseSubtractor("NoiseSubtractor",float)=0

    [Enum(Y,0,X,1,Z,2,Minus X,3,Minus Y,4,Minus Z,5)] _OutAxis ("Axis As Outwards", Float) = 0

    _HueStart( "_HueStart", float ) = 0
    _HueSize( "_HueSize", float ) = 1
    _Saturation( "_Saturation", float ) = 1
    _Lightness( "_Lightness", float ) = 1
  }


  SubShader{

    Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }

    Cull Off
    Pass{
      Tags { "LightMode" = "ForwardBase" }

      CGPROGRAM

      #pragma target 4.5

      #pragma vertex vert
      #pragma fragment frag

      #include "UnityCG.cginc"
      #include "../Chunks/ColorMap.cginc"

      struct Particle
      {
        float3 pos;
        float3 vel;
        float3 nor;
        float3 tan;
        float2 uv;
        float2 debug;
      };

      StructuredBuffer<Particle> _Particles;

      int _NumSteps;
      float _DeltaStepSize;
      float _NoiseSize;
      float _CenterOrbFalloff;
      float _NoiseImportance;
      float _CenterOrbImportance;
      float _CenterOrbFalloffSharpness;
      float _StepRefractionMultiplier;
      float _NoiseSharpness;
      float _NoiseSpeed;
      float _NoiseSubtractor;
      float _ColorMultiplier;
      float _IndexOfRefraction;
      float3 _CenterOrbOffset;
      float3 _NoiseOffset;

      float _HueStart;
      float _HueSize;
      float _Saturation;
      float _Lightness;

      float _ColorSplit;
      float _Contrast;
      float _OutAxis;

      // the mesh turned so its Out Axis is y ( the way it points : out from the ring ), keeping it right handed
      float3 ToOut( float3 v )
      {
        int a = (int)round( _OutAxis );
        if ( a == 1 ) return float3( -v.y ,  v.x , v.z ); // x out
        if ( a == 2 ) return float3(  v.x ,  v.z , -v.y ); // z out
        if ( a == 3 ) return float3(  v.y , -v.x , v.z ); // -x out
        if ( a == 4 ) return float3( -v.x , -v.y , v.z ); // -y out
        if ( a == 5 ) return float3(  v.x , -v.z , v.y ); // -z out
        return v;
      }


      struct varyings {
        float4 pos : SV_POSITION;
        float3 nor : NORMAL;
        float3 ro : TEXCOORD1;
        float3 unrefracted : TEXCOORD2;
        float3 rdR : TEXCOORD3;
        float3 rdG : TEXCOORD4;
        float3 rdB : TEXCOORD5;
        float  brightness : TEXCOORD6;
        float3 noiseOffset : TEXCOORD7; // its own noise
      };

      struct appdata
      {
        float4 position : POSITION;
        float3 normal : NORMAL;
      };


      // as the shard shader's, only in the crystal's own space from the buffer instead of its object matrix
      varyings vert ( appdata vertex , uint instanceID : SV_InstanceID ){

        Particle part = _Particles[ instanceID ];

        float3 x = part.nor;
        float3 y = part.tan;
        float3 z = cross( x , y );
        float  size = max( part.uv.x , 1e-5 );

        float3 p = ToOut( vertex.position.xyz );
        float3 n = ToOut( vertex.normal );

        float3 worldPos = part.pos + ( x * p.x + y * p.y + z * p.z ) * size;

        // the camera in the crystal's space ( its axes are square to each other : just dot them )
        float3 toCam = ( _WorldSpaceCameraPos - part.pos ) / size;
        float3 localP = float3( dot( toCam , x ) , dot( toCam , y ) , dot( toCam , z ) );
        float3 eye = normalize( localP - p );

        varyings o;
        o.pos = UnityWorldToClipPos( worldPos );
        o.nor = n;
        o.ro = p;
        o.unrefracted = eye;
        o.rdR = refract( eye , -n , _IndexOfRefraction - _ColorSplit * 0 );
        o.rdG = refract( eye , -n , _IndexOfRefraction - _ColorSplit * 1 );
        o.rdB = refract( eye , -n , _IndexOfRefraction - _ColorSplit * 2 );
        o.brightness = part.uv.y;
        o.noiseOffset = float3( instanceID * 1.37 , part.debug.y * 31.7 , instanceID * .71 );

        return o;
      }

      float tri(in float x){return abs(frac(x)-.5);}
      float3 tri3(in float3 p){return float3( tri(p.y+tri(p.z)), tri(p.z+tri(p.x)), tri(p.y+tri(p.x)));}

      float triAdd( in float3 p ){ return (tri(p.x+tri(p.y+tri(p.z)))); }

      float triangularNoise( float3 p ){

        float totalFog = 0;

        p *= _NoiseSize;
        p *= 2;

        p +=  tri3(p.xyz * .3 + _NoiseSpeed * _Time.x* .1 ) *1.6;
        totalFog += triAdd(p.yxz * .3) * .35;

        p +=  tri3(p.xyz * .4 + 121  + _NoiseSpeed * _Time.x* .2) * 1;
        totalFog += triAdd(p.yxz * 1) * .25;

        p +=  tri3(p.xyz * .8 + 31  + _NoiseSpeed * _Time.x * .3) * 1;
        totalFog += triAdd(p.yxz* 1.3) * .15;

        return totalFog;
      }

      static float3 crystalOffset; // ( this crystal's own, set per pixel )

      float t3D( float3 pos ){
        float3 fPos = pos * .05 + _NoiseOffset + crystalOffset;
        return triangularNoise( fPos);
      }

      float3 nT3D( float3 pos ){

        float3 eps = float3(.0001,0,0);

        return t3D(pos) * normalize(
        float3(  t3D(pos + eps.xyy) - t3D(pos - eps.xyy),
        t3D(pos + eps.yxy) - t3D(pos - eps.yxy),
        t3D(pos + eps.yyx) - t3D(pos - eps.yyx) ));
      }


      float4 trace( float3 ro , float3 rd ){

        float dt = _DeltaStepSize;
        float t = 0;
        float c = 0.;
        float3 p = 0;

        float totalSmoke = 0;

        float3 col = 0;

        for(int i =0 ; i < _NumSteps; i++ ){
          t+=dt*exp(-2.*c);
          p = ro - rd * t * 2;

          float3 smoke = nT3D( p * _NoiseSize  );
          float3 nor = normalize(smoke);

          float noiseDensity = saturate(length(smoke) - _NoiseSubtractor);

          noiseDensity =   pow( noiseDensity , _NoiseSharpness)  * _NoiseImportance;

          float centerOrbDensity = ((_CenterOrbImportance)/(pow(length(p-_CenterOrbOffset),_CenterOrbFalloffSharpness) * _CenterOrbFalloff)) ;

          centerOrbDensity -= noiseDensity;

          c = saturate(centerOrbDensity) * .9;

          totalSmoke += c;

          rd = normalize(rd * (1-c*_StepRefractionMultiplier) + nor *  c*_StepRefractionMultiplier);
          col = .99*col;

          float fHue= _HueStart + _HueSize * noiseDensity;

          float3 mapCol = SampleColorMapLooped( fHue ); // ( the scene's colours, not hsv )

          col += lerp( dot( mapCol , float3( .299 , .587 , .114 ) ).xxx , mapCol , _Saturation ) * _Lightness;
        }

        return float4(col * pow( totalSmoke , 3),totalSmoke);
      }


      float4 frag (varyings v) : COLOR {

        crystalOffset = v.noiseOffset;

        float3 col = 0;
        col.r = trace(v.ro, v.rdR).r;
        col.g = trace(v.ro, v.rdG).g;
        col.b = trace(v.ro, v.rdB).b;

        col = pow( length(col), _Contrast) * _ColorMultiplier * col;

        col = saturate(col * .4) / .4;

        return float4( col * v.brightness , 1 );
      }

      ENDCG
    }
  }
}
