// The bird's bones in the Canyon ( BirdSkeleton , set by ScenePostSettings' Bones Material ) : Islands/Ether/Bones' placing,
// with the crystal person's look ( CanyonCrystal.cginc ) in each bone's own space , slid yellow along the colour map
Shader "Islands/Canyon/Bones"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Size ("Size", float) = .01

        _TriplanarMap ("TriplanarMap", 2D) = "white" {}
        _TriplanarNormalMap ("TriplanarNormal", 2D) = "white" {}
        _TriplanarSharpness ("_TriplanarSharpness", float) = 1
        _TriplanarMultiplier ("TriplanarMultiplier", Vector) = (1,1,1)
        _ColorMap("_ColorMap",2D)="white"{}
        _PatternScale("Pattern Scale ( bone space -> pattern )", float) = 50
        _ColorMapOffset("Color Map Offset ( - yellower , + redder )", float) = -.13
    }

    SubShader
    {
        Cull Off

        Tags
        {
            "Queue" = "Geometry+8"
        }

        Pass
        {
            LOD 100
            Cull Off
            Tags
            {
                "LightMode" = "ForwardBase"
            }

            CGPROGRAM
            #pragma target 4.5

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_instancing
            #pragma instancing_options procedural:setup

            #include "UnityCG.cginc"
            #include "Assets/Resources/ISLANDS/Canyon/Shaders/CanyonCrystal.cginc"

            struct FullTransform
            {
                float4x4 fullMatrix;
                float3   pos;
                float3   vel;
                float2   debug;
            };

            StructuredBuffer<FullTransform> _FinalTransformBuffer;

            uniform int   _Count;
            float         _PatternScale;

            struct varyings
            {
                float4 pos : SV_POSITION;
                float3 nor : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 localPos : TEXCOORD2; // in the bone's own space ( scaled into the pattern , its own offset ) : the pattern sticks to it
                float3 localRd : TEXCOORD3;  // the view ray in that space
                float3 localNor : TEXCOORD4;
            };

            varyings vert( appdata_full v , uint instanceID : SV_InstanceID )
            {
                varyings o;

                FullTransform ft = _FinalTransformBuffer[ instanceID ];

                float4x4 worldMat = ft.fullMatrix;

                float3 worldPos = mul( worldMat , float4( v.vertex.xyz , 1 ) ).xyz;
                float3 worldNor = mul( worldMat , float4( v.normal.xyz , 0 ) ).xyz;

                if ( instanceID >= _Count )
                {
                    worldPos = 0;
                    worldNor = float3( 0 , 1 , 0 );
                }

                o.worldPos = worldPos;
                o.nor      = normalize( worldNor );
                o.pos      = mul( UNITY_MATRIX_VP , float4( o.worldPos , 1.0f ) );

                // bone space , each bone its own spot in the pattern ( bones stretch , so the ray's only roughly right : fine for this )
                o.localPos = v.vertex.xyz * _PatternScale + CanyonCrystalOffset( float( instanceID ) );
                o.localNor = v.normal.xyz;
                o.localRd  = mul( transpose( (float3x3)worldMat ) , o.worldPos - _WorldSpaceCameraPos );

                return o;
            }

            float4 frag( varyings v ) : COLOR
            {
                float3 rd  = normalize( v.worldPos - _WorldSpaceCameraPos );
                float3 col = CanyonCrystal( v.localPos , v.localRd , v.localNor , v.nor , rd );
                return float4( col , 1 );
            }
            ENDCG
        }
    }

    Fallback Off
}
