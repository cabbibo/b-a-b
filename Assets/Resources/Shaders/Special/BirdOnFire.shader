// Draws the BirdOnFire particles ( one billboard per particle, DrawProcedural count * 6 ).
// Made to look like the carried flame's FireBall particles : the Fireball 7x7 flipbook,
// alpha blended, bright tint + orange emission, fading off to red as it burns out.
Shader "Custom/BirdOnFire"
{
    Properties
    {
        _MainTex ("Flipbook", 2D) = "white" {}
        _Tiles ("Flipbook Tiles ( x , y )", Vector) = (7, 7, 0, 0)
        _Size ("Size", Float) = .35
        _StartColor ("Start Color", Color) = (1.5, 1.3, .7, 1)
        _EndColor ("End Color ( burnt out )", Color) = (1.5, .12, .05, 1)
        _EmissionColor ("Emission", Color) = (3, .97, .05, 1)
        _EmissionAmount ("Emission Amount", Range(0, 1)) = .35
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct Particle
            {
                float3 pos;
                float3 vel;
                float life;
                float seed;
            };

            StructuredBuffer<Particle> _ParticleBuffer;

            sampler2D _MainTex;
            float4 _Tiles;
            float _Size;
            float4 _StartColor;
            float4 _EndColor;
            float4 _EmissionColor;
            float _EmissionAmount;

            // set by BirdOnFire : how much fire is left ( 0 - 1 ), flames shrink + dim with it
            float _FireAmount;
            float _MinSize;

            // close to the camera they fade out ( full at _NearFadeStart away, gone at _NearFadeEnd ),
            // so flying right past the camera doesn't white out the screen
            float _NearFadeStart;
            float _NearFadeEnd;

            struct varyings
            {
                float4 pos  : SV_POSITION;
                float2 uv   : TEXCOORD0;
                float  age  : TEXCOORD1;
                float  life : TEXCOORD2;
                float  near : TEXCOORD3;
            };

            varyings vert(uint id : SV_VertexID)
            {
                varyings o;

                uint base = id / 6;
                uint corner = id % 6;

                Particle p = _ParticleBuffer[base];

                float life = saturate(p.life);
                float age = 1 - life;
                float alive = p.life > 0 ? 1 : 0;

                // pops in quick, then slowly shrinks as it burns out
                float size = _Size * (.6 + .8 * p.seed) * smoothstep(0, .15, age) * (1 - age * .5) * alive;
                size *= lerp(_MinSize, 1, _FireAmount);

                float2 c = float2(-1, -1);
                if (corner == 1) c = float2( 1, -1);
                if (corner == 2) c = float2( 1,  1);
                if (corner == 3) c = float2(-1, -1);
                if (corner == 4) c = float2( 1,  1);
                if (corner == 5) c = float2(-1,  1);

                // random spin, like the particle system's random start rotation
                float a = p.seed * 6.2831 + age * (p.seed - .5) * 2;
                float2 rc = float2(c.x * cos(a) - c.y * sin(a), c.x * sin(a) + c.y * cos(a));

                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float3 world = p.pos + (right * rc.x + up * rc.y) * size;

                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));

                // flipbook frame from age ( top left first, like the particle system )
                float frames = _Tiles.x * _Tiles.y;
                float frame = floor(age * frames * .9999);
                float fx = fmod(frame, _Tiles.x);
                float fy = _Tiles.y - 1 - floor(frame / _Tiles.x);
                o.uv = (c * .5 + .5 + float2(fx, fy)) / _Tiles.xy;

                o.age = age;
                o.life = life;

                float camDist = length(p.pos - _WorldSpaceCameraPos);
                o.near = smoothstep(_NearFadeEnd, max(_NearFadeStart, _NearFadeEnd + .001), camDist);
                return o;
            }

            float4 frag(varyings v) : SV_Target
            {
                float4 tex = tex2D(_MainTex, v.uv);

                float3 col = tex.rgb * lerp(_StartColor.rgb, _EndColor.rgb, v.age);
                col += _EmissionColor.rgb * _EmissionAmount * tex.a * (1 - v.age);

                float alpha = tex.a * saturate(v.life * 3) * lerp(.35, 1, _FireAmount) * v.near;
                return float4(col, alpha);
            }
            ENDCG
        }
    }
}
