Shader "FantasyCrystals/ShardShader_Ether"
{
    /*
     * The Ether feathers look (Islands/Ether/Feathers) on crystal shards.
     *
     * What the feathers actually show is their last trace : march into the feather through
     * triNoise3D, every step coloured by its depth (hsv( i / steps )), plus a glowing core.
     * Same thing here, except :
     *
     *  - it's a normal mesh (CrystalCutter shards) instead of the feather buffers
     *  - the core sits at each shard's own centre (uv2.xyz) instead of the feather's fixed spot
     *  - each shard's noise is seeded by its shard id (uv2.w), like each feather by its id
     *  - _Scale maps shard units to feather units, so big shards don't turn to mush
     *
     * The defaults are the feather's numbers.
     */

    Properties
    {
        _Scale("Scale (shard units -> feather units, lower for bigger shards)", float) = 1
        _Steps("Steps", Range(1, 60)) = 30
        _StepSize("Step Size", float) = .01
        _Refraction("Refraction", float) = .8

        [Header(Noise)]
        _NoiseSize("Noise Size", float) = 3
        _NoiseSpeed("Noise Speed", float) = 1

        [Header(Core)]
        _CoreSize("Core Size", float) = .04
        _CoreGrow("Core Grows With Noise", float) = .08
        _CoreOffset("Core Offset (from shard centre, feather units)", Vector) = (0,0,0,0)

        [Header(Colour)]
        _Brightness("Brightness", float) = 50
        _HueStart("Hue Start", float) = 0
        _HueSize("Hue Size (how much of the rainbow the depth runs through)", float) = 1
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
            #include "Assets/Resources/Shaders/Chunks/hsv.cginc"
            #include "Assets/Resources/Shaders/Chunks/triNoise3D.cginc"

            float  _Scale;
            float  _Steps;
            float  _StepSize;
            float  _Refraction;

            float  _NoiseSize;
            float  _NoiseSpeed;

            float  _CoreSize;
            float  _CoreGrow;
            float4 _CoreOffset;

            float  _Brightness;
            float  _HueStart;
            float  _HueSize;


            struct appdata
            {
                float4 position : POSITION;
                float4 uv2 : TEXCOORD2; // xyz shard centre, w shard id (CrystalCutter)
            };

            struct varyings
            {
                float4 pos : SV_POSITION;
                float3 localPos : TEXCOORD0;   // relative to the shard centre
                float3 localRD : TEXCOORD1;    // towards the camera
                nointerpolation float id : TEXCOORD2;
            };


            varyings vert( appdata v )
            {
                varyings o;

                float3 p = v.position.xyz;

                o.pos = UnityObjectToClipPos( float4( p , 1.0 ) );

                float3 camLocal = mul( unity_WorldToObject , float4( _WorldSpaceCameraPos , 1 ) ).xyz;
                o.localRD  = normalize( camLocal - p );
                o.localPos = ( p - v.uv2.xyz ) * _Scale;
                o.id       = v.uv2.w;

                return o;
            }


            float4 frag( varyings v ) : COLOR
            {
                float3 ro = v.localPos;
                float3 rd = v.localRD;

                // flat face normal, same as the feathers
                float3 localNor = normalize( cross( ddy( v.localPos ) , ddx( v.localPos ) ) );
                rd = refract( rd , localNor , _Refraction );

                int    steps = clamp( (int)_Steps , 1 , 60 );
                float3 fog   = 0;

                for ( int i = 0; i < steps; i++ )
                {
                    float3 fPos = ro - rd * float( i ) * _StepSize - _CoreOffset.xyz;

                    float n = triNoise3D( fPos * _NoiseSize + v.id , _NoiseSpeed , _Time.x );

                    n *= n * n * 10;

                    if ( length( fPos ) < _CoreSize + n * _CoreGrow )
                    {
                        n += 1;
                    }

                    n /= 40;

                    fog += hsv( _HueStart + _HueSize * float( i ) / steps , 1 , n * n );
                }

                // the feathers used 50 for 30 steps, keep it the same brightness whatever the step count
                float3 col = _Brightness * fog * 30 / steps;

                return float4( col , 1 );
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
