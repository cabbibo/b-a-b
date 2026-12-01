Shader "FantasyCrystals/ShaderFancy3"
{
    /*
     * ShaderFancy2 plus _HueChangeAlongAxis : the hue also walks along the spectrum as you move
     * through the crystal in that direction (object space). The direction is which way the
     * colours run, the length is how fast : (0,1,0) = one trip round the spectrum per unit up.
     *
     * ShaderFancy2 was ShardShader_NoCenter, rebuilt around Zucconi's spectral colour :
     *
     *  - DISPERSION IS SPECTRAL. Instead of three traces for R, G and B, the ray is traced at
     *    _SpectralSamples wavelengths across the spectrum, each bent by its own index of
     *    refraction, and each tinted by zucconi( wavelength ). Summed and normalised, white
     *    stays white and the split edges smear into proper rainbows instead of RGB fringes.
     *
     *  - THE SMOKE COLOUR IS SPECTRAL TOO. The hue ramp that used to go through hsv() goes
     *    through zucconi(), so the noise colours run through a real spectrum.
     *
     *  - EVERY CRYSTAL HAS ITS OWN NOISE. The shard ID in uv2.w (written by CrystalCutter)
     *    pushes the noise lookup to its own spot, so no two shards share a pattern.
     *
     *  - No explosion, no centre orb, no grab pass (it was grabbed and never used).
     */

    Properties
    {
        _NumSteps("Num Trace Steps", int) = 10
        _DeltaStepSize("DeltaStepSize", float) = .01
        _StepRefractionMultiplier("StepRefractionMultiplier", float) = 0

        [Header(Spectral Dispersion)]
        _SpectralSamples("Spectral Samples (traces per pixel)", Range(1, 8)) = 4
        _IndexOfRefraction("IndexOfRefraction", float) = .8
        _ColorSplit("ColorSplit (IOR spread across the spectrum)", float) = .8
        _Contrast("Contrast", float) = .8
        _ColorMultiplier("ColorMultiplier", float) = 1

        [Header(Noise)]
        _NoiseOffset("NoiseOffset", Vector) = (0,0,0)
        _NoiseSize("NoiseSize", float) = 1
        _NoiseSpeed("NoiseSpeed", float) = 1
        _NoiseImportance("NoiseImportance", float) = 1
        _NoiseSharpness("NoiseSharpness", float) = 1
        _NoiseSubtractor("NoiseSubtractor", float) = 0

        [Header(Per Crystal)]
        _IDNoiseOffset("ID Noise Offset (how far apart each crystal's noise is)", float) = 37
        _IDHueOffset("ID Hue Offset (how much each crystal's colour shifts)", float) = .5

        [Header(Spectrum Colour)]
        _HueStart("HueStart", float) = 0
        _HueSize("HueSize", float) = 1
        _Saturation("Saturation", float) = 1
        _Lightness("Lightness", float) = 1
        _HueChangeAlongAxis("HueChangeAlongAxis (hue shift per unit along this direction, object space)", Vector) = (0,0,0,0)
    }


    SubShader
    {
        Tags
        {
            "Queue" = "Geometry"
        }

        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 4.5

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "Assets/Resources/Shaders/Chunks/zucconi.cginc"

            int    _NumSteps;
            float  _DeltaStepSize;
            float  _StepRefractionMultiplier;

            float  _SpectralSamples;
            float  _IndexOfRefraction;
            float  _ColorSplit;
            float  _Contrast;
            float  _ColorMultiplier;

            float3 _NoiseOffset;
            float  _NoiseSize;
            float  _NoiseSpeed;
            float  _NoiseImportance;
            float  _NoiseSharpness;
            float  _NoiseSubtractor;

            float  _IDNoiseOffset;
            float  _IDHueOffset;

            float  _HueStart;
            float  _HueSize;
            float  _Saturation;
            float  _Lightness;
            float4 _HueChangeAlongAxis;


            struct appdata
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 uv2 : TEXCOORD2; // xyz shard centre, w shard id (CrystalCutter)
            };

            struct varyings
            {
                float4 pos : SV_POSITION;
                float3 nor : NORMAL;
                float3 ro : TEXCOORD1;
                float3 eye : TEXCOORD2;
                nointerpolation float id : TEXCOORD3;
                nointerpolation float3 idOffset : TEXCOORD4;
            };


            // a fixed, well scattered point per shard id
            float3 hash3( float n )
            {
                return frac( sin( n * float3( 12.9898 , 78.233 , 37.719 ) + float3( 0.0 , 1.7 , 4.3 ) ) * 43758.5453 );
            }


            varyings vert( appdata v )
            {
                varyings o;

                float3 p = v.position.xyz;

                o.pos = UnityObjectToClipPos( float4( p , 1.0 ) );
                o.nor = v.normal;
                o.ro  = p;

                float3 camLocal = mul( unity_WorldToObject , float4( _WorldSpaceCameraPos , 1 ) ).xyz;
                o.eye = normalize( camLocal - p );

                o.id       = v.uv2.w;
                o.idOffset = ( hash3( v.uv2.w ) * 2 - 1 ) * _IDNoiseOffset;

                return o;
            }


            // ------------------------------------------------------------------ noise

            float tri( in float x ) { return abs( frac( x ) - .5 ); }

            float3 tri3( in float3 p )
            {
                return float3( tri( p.y + tri( p.z ) ) , tri( p.z + tri( p.x ) ) , tri( p.y + tri( p.x ) ) );
            }

            float triAdd( in float3 p ) { return tri( p.x + tri( p.y + tri( p.z ) ) ); }

            float triangularNoise( float3 p )
            {
                float total = 0;

                p *= _NoiseSize * 2;

                p += tri3( p.xyz * .3 + _NoiseSpeed * _Time.x * .1 ) * 1.6;
                total += triAdd( p.yxz * .3 ) * .35;

                p += tri3( p.xyz * .4 + 121 + _NoiseSpeed * _Time.x * .2 ) * 1;
                total += triAdd( p.yxz * 1 ) * .25;

                p += tri3( p.xyz * .8 + 31 + _NoiseSpeed * _Time.x * .3 ) * 1;
                total += triAdd( p.yxz * 1.3 ) * .15;

                return total;
            }

            // each crystal looks its noise up from its own spot (idOffset)
            float t3D( float3 pos , float3 idOffset )
            {
                return triangularNoise( pos * .05 + _NoiseOffset + idOffset );
            }

            float3 nT3D( float3 pos , float3 idOffset )
            {
                float3 eps = float3( .0001 , 0 , 0 );

                return t3D( pos , idOffset ) * normalize( float3(
                    t3D( pos + eps.xyy , idOffset ) - t3D( pos - eps.xyy , idOffset ) ,
                    t3D( pos + eps.yxy , idOffset ) - t3D( pos - eps.yxy , idOffset ) ,
                    t3D( pos + eps.yyx , idOffset ) - t3D( pos - eps.yyx , idOffset ) ) );
            }


            // ------------------------------------------------------------------ colour

            // zucconi in place of hsv : a hue in 0-1 walks a real spectrum
            float3 spectrum( float h , float s , float v )
            {
                return lerp( float3( 1 , 1 , 1 ) , zucconi( frac( h ) ) , s ) * v;
            }


            float4 trace( float3 ro , float3 rd , float hueOffset , float3 idOffset )
            {
                float  dt = _DeltaStepSize;
                float  t  = 0;
                float  c  = 0;
                float3 p  = 0;

                float  totalSmoke = 0;
                float3 col        = 0;

                for ( int i = 0; i < _NumSteps; i++ )
                {
                    t += dt * exp( -2. * c );
                    p = ro - rd * t * 2;

                    float3 smoke = nT3D( p * _NoiseSize , idOffset );
                    float3 nor   = normalize( smoke );

                    float noiseDensity = saturate( length( smoke ) - _NoiseSubtractor );
                    noiseDensity = pow( noiseDensity , _NoiseSharpness ) * _NoiseImportance;

                    c = saturate( noiseDensity );
                    totalSmoke += c;

                    rd  = normalize( rd * ( 1 - c * _StepRefractionMultiplier ) + nor * c * _StepRefractionMultiplier );
                    col = .99 * col;

                    float fHue = _HueStart + _HueSize * noiseDensity + _HueSize * hueOffset * .5
                               + dot( p , _HueChangeAlongAxis.xyz );
                    col += spectrum( fHue , _Saturation , _Lightness );
                }

                return float4( col * pow( totalSmoke , 3 ) , totalSmoke );
            }


            float4 frag( varyings v ) : COLOR
            {
                float3 n = normalize( v.nor );

                // each crystal drifts through the spectrum on its own phase
                float hueOffset = sin( v.id * 1.618 + 100 + _Time.x * _NoiseSpeed ) * _IDHueOffset * 2;

                /*
                 * One trace per wavelength. Short wavelengths (blue end, low lambda) bend the
                 * most, matching the old R/G/B traces which bent R least and B most. Each trace
                 * is tinted by the colour of its wavelength and the sum is divided by the sum
                 * of the tints, so a white crystal stays white and only the edges separate.
                 */
                int    samples = clamp( (int)_SpectralSamples , 1 , 8 );
                float3 col     = 0;
                float3 weight  = 0;

                for ( int s = 0; s < samples; s++ )
                {
                    float  lambda = ( s + .5 ) / samples;          // 0 = blue end, 1 = red end
                    float3 tint   = zucconi( lambda * .999 );
                    float  ior    = _IndexOfRefraction - _ColorSplit * 2 * ( 1 - lambda );
                    float3 rd     = refract( v.eye , -n , ior );

                    col    += trace( v.ro , rd , hueOffset , v.idOffset ).rgb * tint;
                    weight += tint;
                }

                col /= max( weight , .0001 );

                col = pow( length( col ) , _Contrast ) * _ColorMultiplier * col;
                col = saturate( col * .8 ) / .8;

                return float4( col , 1 );
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
