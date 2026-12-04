// MakeMeshOutOfCrystals : one DrawMeshInstancedIndirect per crystal mesh. Each instance reads its
// transform ( from the simulation ) and color ( from the mesh ) out of the buffers, _Offset in.
//
// The look is the Ether crystals' ( FantasyCrystals/ShardShader ) : a trace through each crystal in
// its own mesh space ( refracted, noise + a center orb, split per color ), tinted by the mesh's color.
// The object space it traces in comes from each crystal's own transform instead of unity_ObjectToWorld.
Shader "Custom/CrystalInstanced"
{
    Properties
    {
        // the colorful Ether crystals' values ( what their ShardShaderValues set, not ShardShader.mat's )
        _HueFromMesh ("Hue From Mesh ( each crystal's hue = the mesh's color there )", Range(0, 1)) = 1
        _MeshColorAmount ("Mesh Color Amount ( also tint by it )", Range(0, 1)) = 0

        _NumSteps ("Num Trace Steps", int) = 3
        _DeltaStepSize ("DeltaStepSize", float) = .1
        _StepRefractionMultiplier ("StepRefractionMultiplier", float) = 0

        _IndexOfRefraction ("_IndexOfRefraction", float) = .8
        _ColorSplit ("_ColorSplit", float) = .05
        _Contrast ("_Constrast", float) = 2.65
        _ColorMultiplier ("_ColorMultiplier", float) = .44

        _CenterOrbOffset ("CenterOrbOffset", Vector) = (0,0,0)
        _CenterOrbFalloff ("CenterOrbFalloff", float) = 2.53
        _CenterOrbFalloffSharpness ("CenterOrbFalloffSharpness", float) = .3
        _CenterOrbImportance ("CenterOrbImportance", float) = .4

        _NoiseOffset ("NoiseOffset", Vector) = (0,0,0)
        _NoiseSize ("NoiseSize", float) = 4
        _NoiseSpeed ("NoiseSpeed", float) = 10
        _NoiseImportance ("NoiseImportance", float) = 1.03
        _NoiseSharpness ("NoiseSharpness", float) = 1
        _NoiseSubtractor ("NoiseSubtractor", float) = .2

        _HueStart ("_HueStart", float) = .5
        _HueSize ("_HueSize", float) = 1
        _Saturation ("_Saturation", float) = 1
        _Lightness ("_Lightness", float) = 1.98
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    struct CrystalHome
    {
        float3 pos;
        float  scale;
        float4 rot;
        float4 color;
        float3 normal;
        float  meshType;
        float  zStretch;
        float3 extra;
    };

    StructuredBuffer<float4x4>    _Transforms;
    StructuredBuffer<CrystalHome> _Homes;
    int                           _Offset;

    // the crystal mesh fitted to 1 across, its base on the surface : xyz = the point that goes on the
    // surface ( the bottom of the axis that points out ), w = 1 / its biggest size.
    // Then stretched along its own Z : all of them by _ZStretch, each by its own zStretch
    float4 _CrystalMeshFit;
    float  _ZStretch;

    float Stretch( uint i )
    {
        float zs = _Homes[ i ].zStretch;
        return _ZStretch * ( zs > 0 ? zs : 1 ); // 0 = generated before per crystal stretch
    }

    float3 FitCrystal( float3 v , float stretch )
    {
        float3 p = ( v - _CrystalMeshFit.xyz ) * _CrystalMeshFit.w;
        p.z *= stretch;
        return p;
    }

    // and back : fitted space -> the mesh's own space ( where the trace happens )
    float3 UnfitCrystal( float3 p , float stretch )
    {
        p.z /= max( stretch , 1e-4 );
        return p / _CrystalMeshFit.w + _CrystalMeshFit.xyz;
    }

    // world -> fitted space, for this instance's transform ( rotation + uniform scale + position )
    float3 WorldToFitted( float4x4 m , float3 world )
    {
        float3 x = float3( m._m00 , m._m10 , m._m20 );
        float3 y = float3( m._m01 , m._m11 , m._m21 );
        float3 z = float3( m._m02 , m._m12 , m._m22 );
        float  s = max( length( x ) , 1e-6 );
        float3 d = world - float3( m._m03 , m._m13 , m._m23 );
        return float3( dot( d , x ) , dot( d , y ) , dot( d , z ) ) / ( s * s );
    }
    ENDCG

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            float _MeshColorAmount;
            float _HueFromMesh;

            int    _NumSteps;
            float  _DeltaStepSize;
            float  _NoiseSize;
            float  _CenterOrbFalloff;
            float  _NoiseImportance;
            float  _CenterOrbImportance;
            float  _CenterOrbFalloffSharpness;
            float  _StepRefractionMultiplier;
            float  _NoiseSharpness;
            float  _NoiseSpeed;
            float  _NoiseSubtractor;
            float  _ColorMultiplier;
            float  _IndexOfRefraction;
            float3 _CenterOrbOffset;
            float3 _NoiseOffset;
            float  _HueStart;
            float  _HueSize;
            float  _Saturation;
            float  _Lightness;
            float  _ColorSplit;
            float  _Contrast;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct varyings
            {
                float4 pos         : SV_POSITION;
                float3 nor         : NORMAL;
                float3 ro          : TEXCOORD1;
                float3 unrefracted : TEXCOORD2;
                float3 rdR         : TEXCOORD3;
                float3 rdG         : TEXCOORD4;
                float3 rdB         : TEXCOORD5;
                float4 color       : TEXCOORD6;
                float  hue         : TEXCOORD7; // this crystal's hue start ( from the mesh's color )
            };

            // hue ( 0 - 1 ) of an rgb color
            float RgbHue( float3 c )
            {
                float4 k = float4( 0 , -1. / 3. , 2. / 3. , -1 );
                float4 p = c.g < c.b ? float4( c.bg , k.wz ) : float4( c.gb , k.xy );
                float4 q = c.r < p.x ? float4( p.xyw , c.r ) : float4( c.r , p.yzx );
                float  d = q.x - min( q.w , q.y );
                return abs( q.z + ( q.w - q.y ) / ( 6 * d + 1e-10 ) );
            }

            varyings vert( appdata v , uint inst : SV_InstanceID )
            {
                uint     i       = (uint)_Offset + inst;
                float4x4 m       = _Transforms[ i ];
                float    stretch = Stretch( i );

                float3 world = mul( m , float4( FitCrystal( v.vertex.xyz , stretch ) , 1 ) ).xyz;

                // the camera, in this crystal's own mesh space ( what unity_WorldToObject did for the original )
                float3 localCam = UnfitCrystal( WorldToFitted( m , _WorldSpaceCameraPos ) , stretch );

                float3 p   = v.vertex.xyz;
                float3 n   = v.normal;
                float3 eye = normalize( localCam - p );

                varyings o;
                o.pos         = UnityWorldToClipPos( world );
                o.nor         = n;
                o.ro          = p;
                o.unrefracted = eye;
                o.rdR         = refract( eye , -n , _IndexOfRefraction - _ColorSplit * 0 );
                o.rdG         = refract( eye , -n , _IndexOfRefraction - _ColorSplit * 1 );
                o.rdB         = refract( eye , -n , _IndexOfRefraction - _ColorSplit * 2 );
                o.color       = _Homes[ i ].color;
                o.hue         = lerp( _HueStart , RgbHue( o.color.rgb ) , _HueFromMesh );
                return o;
            }

            float  tri( in float x ) { return abs( frac( x ) - .5 ); }
            float3 tri3( in float3 p ) { return float3( tri( p.y + tri( p.z ) ) , tri( p.z + tri( p.x ) ) , tri( p.y + tri( p.x ) ) ); }
            float  triAdd( in float3 p ) { return tri( p.x + tri( p.y + tri( p.z ) ) ); }

            float triangularNoise( float3 p )
            {
                float totalFog = 0;

                p *= _NoiseSize;
                p *= 2;

                p += tri3( p.xyz * .3 + _NoiseSpeed * _Time.x * .1 ) * 1.6;
                totalFog += triAdd( p.yxz * .3 ) * .35;

                p += tri3( p.xyz * .4 + 121 + _NoiseSpeed * _Time.x * .2 ) * 1;
                totalFog += triAdd( p.yxz * 1 ) * .25;

                p += tri3( p.xyz * .8 + 31 + _NoiseSpeed * _Time.x * .3 ) * 1;
                totalFog += triAdd( p.yxz * 1.3 ) * .15;

                return totalFog;
            }

            float t3D( float3 pos )
            {
                return triangularNoise( pos * .05 + _NoiseOffset );
            }

            float3 nT3D( float3 pos )
            {
                float3 eps = float3( .0001 , 0 , 0 );

                return t3D( pos ) * normalize( float3(
                    t3D( pos + eps.xyy ) - t3D( pos - eps.xyy ) ,
                    t3D( pos + eps.yxy ) - t3D( pos - eps.yxy ) ,
                    t3D( pos + eps.yyx ) - t3D( pos - eps.yyx ) ) );
            }

            float3 hsv( float h , float s , float v )
            {
                return lerp( float3( 1.0 , 1 , 1 ) , clamp( ( abs( frac( h + float3( 3.0 , 2.0 , 1.0 ) / 3.0 ) * 6.0 - 3.0 ) - 1.0 ) , 0.0 , 1.0 ) , s ) * v;
            }

            float4 trace( float3 ro , float3 rd , float hueStart )
            {
                float  dt = _DeltaStepSize;
                float  t  = 0;
                float  c  = 0.;
                float3 p  = 0;

                float  totalSmoke = 0;
                float3 col        = 0;

                for ( int i = 0; i < _NumSteps; i++ )
                {
                    t += dt * exp( -2. * c );
                    p = ro - rd * t * 2;

                    float3 smoke = nT3D( p * _NoiseSize );
                    float3 nor   = normalize( smoke );

                    float noiseDensity = saturate( length( smoke ) - _NoiseSubtractor );
                    noiseDensity       = pow( noiseDensity , _NoiseSharpness ) * _NoiseImportance;

                    float centerOrbDensity = ( ( _CenterOrbImportance ) / ( pow( length( p - _CenterOrbOffset ) , _CenterOrbFalloffSharpness ) * _CenterOrbFalloff ) );

                    c = saturate( centerOrbDensity + noiseDensity );
                    centerOrbDensity -= noiseDensity;

                    c = saturate( centerOrbDensity ) * .9;

                    totalSmoke += c;

                    rd  = normalize( rd * ( 1 - c * _StepRefractionMultiplier ) + nor * c * _StepRefractionMultiplier );
                    col = .99 * col;

                    float fHue = hueStart + _HueSize * noiseDensity;
                    col += hsv( fHue , _Saturation , _Lightness );
                }

                return float4( col * pow( totalSmoke , 3 ) , totalSmoke );
            }

            float4 frag( varyings v ) : SV_Target
            {
                float3 col = 0;

                col.r = trace( v.ro , v.rdR , v.hue ).r;
                col.g = trace( v.ro , v.rdG , v.hue ).g;
                col.b = trace( v.ro , v.rdB , v.hue ).b;

                col = pow( length( col ) , _Contrast ) * _ColorMultiplier * col;
                col = saturate( col * .4 ) / .4;

                // tinted by the mesh's color where this crystal sits
                col *= lerp( float3( 1 , 1 , 1 ) , v.color.rgb , _MeshColorAmount );

                return float4( col , 1 );
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            struct appdata
            {
                float4 vertex : POSITION;
            };

            float4 vert( appdata v , uint inst : SV_InstanceID ) : SV_POSITION
            {
                uint     i  = (uint)_Offset + inst;
                float4x4 m  = _Transforms[ i ];
                float3   wp = mul( m , float4( FitCrystal( v.vertex.xyz , Stretch( i ) ) , 1 ) ).xyz;
                return UnityApplyLinearShadowBias( UnityWorldToClipPos( wp ) );
            }

            float4 frag() : SV_Target
            {
                return 0;
            }
            ENDCG
        }
    }
}
