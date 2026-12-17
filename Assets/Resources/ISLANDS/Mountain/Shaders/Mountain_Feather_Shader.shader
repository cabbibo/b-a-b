// Upgrade NOTE: replaced '_Object2World' with 'unity_ObjectToWorld'

Shader "Islands/Mountain/Feathers"
{
    Properties
    {

        _Color ("Color", Color) = (1,1,1,1)
        _Size ("Size", float) = .01
        _Saturation ("Saturation", float) = .01



        _IsBody("Is body" , float ) = 0

        _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}

        // the mountain snow ( MountainSnow.cginc : the terrain's look )
        _GlintStrength ("Glint Strength", Float) = 20
        // metres a sparkle is across , about
        _GlintSize ("Glint Size", Float) = .1
        _RimStrength ("Rim Strength", Float) = 1
        _RimPower ("Rim Power", Float) = 4
        _RimColor ("Rim Color", Color) = (1, .85, .95, 1)
        _RimZucconi ("Rim Zucconi", Range(0, 1)) = .3
        _RimSunSide ("Rim Sun Side", Range(0, 1)) = .5

        // opal ( Chunks/Opal.cginc , as the Bird Opal text ) instead of the snow
        [ToggleUI] _OpalOn ("Opal ( off = the mountain snow )", Float) = 1
        [KeywordEnum(Fire, Crystal, Black)] _Opal ("Opal Version", Float) = 0
        _OpalBody ("Opal Body Tint", Color) = (1,1,1,1)
        _OpalFire ("Opal Fire ( flash brightness )", Range(0,8)) = 2
        _OpalScale ("Opal Patch Scale ( patches per metre )", float) = 12
        _OpalDepth ("Opal Depth ( metres it traces in )", float) = .06
        _OpalSteps ("Opal Trace Steps", Range(1,16)) = 6
        _OpalMilk ("Opal Milkiness", Range(0,100)) = 25
        _OpalSharpness ("Opal Flash Sharpness", Range(1,64)) = 10
        _OpalSpacing ("Opal Colour Spread", Range(0,6)) = 2
        _OpalShimmer ("Opal Shimmer", Range(0,1)) = .3
        _OpalShimmerSpeed ("Opal Shimmer Speed", Range(0,4)) = .4
        _OpalRefract ("Opal Refraction", Range(0,1)) = .5
        _OpalGloss ("Opal Gloss", Range(0,4)) = 1
        _OpalGlossPower ("Opal Gloss Sharpness", Range(2,256)) = 60
        _OpalRoundness ("Opal Roundness", Range(0,1)) = .7
        _OpalDarkness ("Opal Darkness ( contrast )", Range(0,1)) = 0
    }


    CGINCLUDE
    #pragma skip_variants SHADOWS_CUBE SHADOWS_DEPTH
    #include "AutoLight.cginc"
    #include "UnityLightingCommon.cginc"
    #include "Assets/Resources/Shaders/Chunks/hsv.cginc"

    //A simple input struct for our pixel shader step containing a position.
    struct varyings
    {
        float4 pos : SV_POSITION;
        float3 nor : TEXCOORD0;
        float3 worldPos : TEXCOORD1;
        float3 eye : TEXCOORD2;
        float3 debug : TEXCOORD3;
        float2 uv : TEXCOORD4;
        float2 uv2 : TEXCOORD6;
        float  id : TEXCOORD5;
        float  randID : TEXCOORD13;
        float  hue : TEXCOORD10;
        float  offset : TEXCOORD11;
        float  baseHue : TEXCOORD12;
        int    feather:TEXCOORD7;
        float4 data1:TEXCOORD9;
        float  collectionType:TEXCOORD14;
        float3 barycentric : TEXCOORD15;
        float3 glintPos : TEXCOORD16; // the feather's own space , in metres : the sparkles stay on it
        UNITY_SHADOW_COORDS( 8 )
    };


    [maxvertexcount(3)]
    void geom( triangle varyings input[ 3 ] , inout TriangleStream<varyings> triStream )
    {
        varyings o;
        //  float3 normal = normalize(cross(input[1].vertex - input[0].vertex, input[2].vertex - input[0].vertex));

        float3 normal = float3( 0 , 1 , 0 );


        o             = input[ 0 ];
        o.barycentric = float3( 1 , 0 , 0 );
        triStream.Append( o );

        o             = input[ 1 ];
        o.barycentric = float3( 0 , 1 , 0 );
        triStream.Append( o );

        o             = input[ 2 ];
        o.barycentric = float3( 0 , 0 , 1 );
        triStream.Append( o );


        triStream.RestartStrip();
    }


    float getGrid( float3 barys , float size , float offset )
    {

        float val = max( max( sin( barys.x * size ) , sin( barys.y * size ) ) , sin( barys.z * size ) );
        val -= offset;
        val /= ( 1 - offset );
        val = clamp( val , 0 , 1 );
        return val;
    }
    ENDCG






    SubShader
    {

        Tags
        {
            "Queue" = "Geometry+8"
        }
        GrabPass
        {
            "_BackgroundTexture1"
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
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #pragma target 4.5
            // make fog work
            #pragma multi_compile_fogV
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            #include "UnityCG.cginc"
            #include "Assets/Resources/ISLANDS/Mountain/Shaders/MountainSnow.cginc"
            #include "Assets/Resources/Shaders/Chunks/Opal.cginc"
            #pragma shader_feature_local _OPAL_FIRE _OPAL_CRYSTAL _OPAL_BLACK
            float _OpalOn;


            uniform int    _Count;
            uniform float  _Size;
            uniform float3 _Color;

            float _Saturation;

            uniform int _TrisPerMesh;

            struct Vert
            {
                float3 pos;
                float3 nor;
                float2 uv;
            };


            #include "Assets/Resources/Shaders/Chunks/FeatherStruct.cginc"

            StructuredBuffer<Vert>    _VertBuffer;
            StructuredBuffer<int>     _TriBuffer;
            StructuredBuffer<Feather> _FeatherBuffer;


            uniform float _BodyShardRendered;

            bool GetShown( int id )
            {

            }


            //uniform float4x4 worldMat;

            sampler2D _MainTex;


            #include "Assets/Resources/Shaders/Chunks/hash.cginc"
            uniform float4x4 _Transform;
            uniform int      _NumberMeshes;

            float _Hue1;
            float _Hue2;
            float _Hue3;
            float _Hue4;

            float _IsBody;


            float _TotalShardsInBody;
            float _NumShards;
            float _TmpNumShards;
            float _ONumShards;

            //Our vertex function simply fetches a point from the buffer corresponding to the vertex index
            //which we transform with the view-projection matrix before passing to the pixel program.
            varyings vert( uint id : SV_VertexID )
            {

                varyings o;

                int     base      = id / _TrisPerMesh;
                int     alternate = id % _TrisPerMesh;
                Feather feather   = _FeatherBuffer[ base ];

                int whichMesh = int( feather.featherType );
                //int(floor(hash(float(base)) * float(_NumberMeshes)));// %4;


                float4x4 baseMatrix = feather.ltw;
                Vert     v          = _VertBuffer[ _TriBuffer[ alternate + whichMesh * _TrisPerMesh ] ];


                float3 pos = v.pos;

                if ( feather.id > _NumShards )
                {
                    //pos *= 0;
                }




                // o.data1 = feather.newData1;
                o.worldPos = mul( baseMatrix , float4( pos , 1 ) ).xyz; //extra;
                o.id       = float( base );
                o.feather  = whichMesh;

                o.baseHue = _Hue1;

                o.hue    = _Hue1;
                o.randID = feather.id;



                if ( whichMesh == 1 ) { o.hue = _Hue2; }
                if ( whichMesh == 2 ) { o.hue = _Hue3; }
                if ( whichMesh == 3 ) { o.hue = _Hue4; }
                if ( whichMesh == 4 ) { o.hue = _Hue4; }

                o.collectionType = feather.type;





                //o.data1 = feather.newData1;
                o.nor = normalize( mul( baseMatrix , float4( v.nor , 0 ) ).xyz );
                o.pos = mul( UNITY_MATRIX_VP , float4( o.worldPos , 1.0f ) );
                o.uv  = v.uv;
                o.eye = _WorldSpaceCameraPos - o.worldPos;
                UNITY_TRANSFER_SHADOW( o , o.worldPos );

                o.glintPos = mul( (float3x3)baseMatrix , v.pos ) + MountainSnowOffset( float( base ) );


                return o;

            }

            sampler2D _FullColorMap;
            #include "Assets/Resources/Shaders/Chunks/snoise.cginc"


            sampler2D   _BackgroundTexture1;
            samplerCUBE _Skybox;


            // the mountain's snow : the pink ramp , sparkles and the rim ( MountainSnow.cginc )
            float4 frag( varyings v ) : COLOR
            {
                fixed  shadow = UNITY_SHADOW_ATTENUATION( v , v.worldPos );
                float  jitter = frac( 52.9829189 * frac( dot( v.pos.xy , float2( .06711056 , .00583715 ) ) ) );
                float3 col    = _OpalOn > .5 ? OpalSurface( v.worldPos , v.nor , v.glintPos , jitter ) * lerp( .6 , 1 , shadow )
                                             : MountainSnow( v.worldPos , v.nor , v.glintPos , shadow );
                return float4( col , 1 );
            }
            ENDCG

        }







































        // SHADOW PASS

        Pass
        {
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            Tags
            {
                "Queue" = "Geometry+100"
            }

            Fog
            {
                Mode Off
            }
            ZWrite On
            ZTest LEqual
            Cull Off
            Offset 1, 1
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma fragmentoption ARB_precision_hint_fastest

            #include "UnityCG.cginc"
            #include "Assets/Resources/Shaders/Chunks/ShadowCasterPos.cginc"


            struct Vert
            {
                float3 pos;
                float3 nor;
                float2 uv;
            };

            #include "Assets/Resources/Shaders/Chunks/FeatherStruct.cginc"
            int                       _TrisPerMesh;
            StructuredBuffer<Vert>    _VertBuffer;
            StructuredBuffer<Feather> _FeatherBuffer;
            StructuredBuffer<int>     _TriBuffer;

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float3 nor : NORMAL;
                float3 worldPos : TEXCOORD1;
                float2 uv : TEXCOORD0;
                float4 data1 : TEXCOORD2;
            };

            float _TotalShardsInBody;
            float _NumShards;
            float _TmpNumShards;
            float _ONumShards;


            v2f vert( appdata_base input , uint id : SV_VertexID )
            {
                v2f o;


                //             UNITY_INITIALIZE_OUTPUT(v2f, o);


                int base      = id / _TrisPerMesh;
                int alternate = id % _TrisPerMesh;


                Feather feather = _FeatherBuffer[ base ];


                int whichMesh = int( feather.featherType );
                //int(floor(hash(float(base)) * float(_NumberMeshes)));// %4;


                float4x4 baseMatrix = feather.ltw;
                Vert     v          = _VertBuffer[ _TriBuffer[ alternate + whichMesh * _TrisPerMesh ] ];

                o.worldPos = mul( baseMatrix , float4( v.pos , 1 ) ).xyz; //extra;

                o.nor = normalize( mul( baseMatrix , float4( v.nor , 0 ) ).xyz );

                if ( feather.id > _NumShards )
                {
                    o.worldPos *= 0;
                }

                o.pos = mul( UNITY_MATRIX_VP , float4( o.worldPos , 1.0f ) );



                float4 position = ShadowCasterPos( o.worldPos , o.nor );
                o.pos           = UnityApplyLinearShadowBias( position );


                // UNITY_TRANSFER_SHADOW(o,o.worldPos);

                return o;

            }

            float4 frag( v2f i ) : COLOR
            {
                SHADOW_CASTER_FRAGMENT( i )
            }
            ENDCG
        }






    }



}
