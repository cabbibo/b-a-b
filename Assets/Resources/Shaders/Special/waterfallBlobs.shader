// Draws WaterfallBlobs.cs : the drops added together , then the water where there's enough of them
Shader "Hidden/WaterfallBlobs"
{
    CGINCLUDE
    #pragma target 4.5
    #include "UnityCG.cginc"

    float4x4 _BlobView , _BlobViewProj;
    float4 _BlobLens; // how wide the view is at 1 meter ( half ) , pixels
    float3 _BlobEye , _BlobSunDir;
    float4 _BlobSunColor;
    float4 _Shape;  // size , stretch , how much is water , foam
    float4 _Optics; // refraction , reflection , light steps
    float4 _Water;
    sampler2D _CameraDepthTexture;
    ENDCG

    SubShader
    {
        Cull Off

        // the drops
        Pass
        {
            ZTest Always ZWrite Off
            Blend One One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Assets/Waterfall/WaterfallMist.cginc"

            StructuredBuffer<float4> _Flow , _FlowSides , _FlowTimes;
            uint  _Samples , _Drops;
            float _DropsNow;

            struct varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float4 drop : TEXCOORD1; // depth , size , foam , speed
                nointerpolation float2 along : TEXCOORD2; // the way it's going on screen
            };

            varyings vert( uint id : SV_VertexID )
            {
                varyings o;
                uint corner = id % 6;
                uint drop   = id / 6;
                uint strand = drop / _Drops;
                uint which  = drop % _Drops;

                // spread out evenly in time , then somewhere else across it each time around
                float  lives = _Time.y / max( _FlowTimes[strand].x , .01 ) + ( which + MistRandom( drop , 0 , 3 ).x ) / _Drops;
                float  t     = frac( lives );
                float3 r     = MistRandom( drop , ( uint )floor( lives ) , 4 );
                float3 r2    = MistRandom( drop , ( uint )floor( lives ) , 5 );

                float s  = t * ( _Samples - 1 );
                uint  i0 = strand * _Samples + min( ( uint )s , _Samples - 2 );
                float f  = s - floor( s );
                float4 here = lerp( _Flow[i0] , _Flow[i0 + 1] , f );
                float4 side = lerp( _FlowSides[i0] , _FlowSides[i0 + 1] , f );
                float3 going = normalize( _Flow[i0 + 1].xyz - _Flow[i0].xyz + float3( 0 , -1e-4 , 0 ) );
                float  wide  = length( side.xyz );

                // as big as it takes to cover the bit of water that goes by per drop , so bigger where it's fast or wide.
                // On a thin strand they can't be , so they get longer instead
                float size  = sqrt( here.w * wide * _FlowTimes[strand].y ) * _Shape.x * lerp( .6 , 1.3 , r.y );
                float most  = wide * .5 + .15;
                float extra = clamp( size / most , 1 , 4 );
                size  = min( size , most );

                // streaks , not balls , once it's going
                float streak = lerp( 1 , 1.6 , saturate( here.w / 12 ) * saturate( _Shape.y ) );
                size  /= streak;
                extra *= streak * streak;
                size *= saturate( t * 25 ) * saturate( ( 1 - t ) * 25 ) * saturate( _DropsNow - which );

                // it wanders a bit , and jumps up off of where it's hit something
                float3 at = here.xyz + side.xyz * ( r.x - .5 ) * .95;
                at.y += ( r2.y * r2.y * side.w * 1.5 + sin( _Time.y * 3 + r2.z * 6.28 ) * .1 ) * size;

                float3 v    = mul( _BlobView , float4( at , 1 ) ).xyz;
                float3 vDir = mul( ( float3x3 )_BlobView , going );
                float2 along = length( vDir.xy ) > .05 ? normalize( vDir.xy ) : float2( 0 , -1 );
                float  longer = extra + _Shape.y * min( here.w * .06 , 2 ) * length( vDir.xy );

                float2 uv = float2( corner == 1 || corner == 2 || corner == 4 , corner == 2 || corner == 4 || corner == 5 ) * 2 - 1;
                float2 across = float2( -along.y , along.x );
                float3 vPos = v + float3( across * uv.x * size + along * uv.y * size * longer , 0 );

                // ( back to the world , so there's only the one projection )
                float3 world = _BlobEye + mul( vPos , ( float3x3 )_BlobView );
                o.pos   = mul( _BlobViewProj , float4( world , 1 ) );
                o.uv    = uv;
                o.drop  = float4( -v.z , size , side.w , here.w );
                o.along = along;
                if ( size <= .001 || -v.z < .3 ) o.pos = float4( 0 , 0 , -10 , 1 );
                return o;
            }

            void frag( varyings v , out float4 field : SV_Target0 , out float4 look : SV_Target1 )
            {
                float d = dot( v.uv , v.uv );
                if ( d >= 1 ) discard;

                float2 screen = v.pos.xy / ceil( _BlobLens.zw * .5 );
                float  ground = LinearEyeDepth( SAMPLE_DEPTH_TEXTURE_LOD( _CameraDepthTexture , float4( screen , 0 , 0 ) ) );
                float  depth  = v.drop.x - v.drop.y * sqrt( 1 - d );

                // fades into the ground instead of getting cut off by it ( half a drop can be under it , the strands lie right on it )
                float w = ( 1 - d ) * ( 1 - d ) * saturate( ( ground - depth + v.drop.y * .5 ) / max( v.drop.y , .01 ) );

                float2 across = float2( -v.along.y , v.along.x );
                field = float4( across * v.uv.x + v.along * v.uv.y , depth , 1 ) * w;
                look  = float4( v.drop.z , v.drop.w , v.drop.y , 0 ) * w;
            }
            ENDCG
        }

        // the water
        Pass
        {
            ZTest Always ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Assets/Resources/Shaders/Chunks/SunShadows.cginc"

            sampler2D _BlobField , _BlobLook , _BlobBehind;
            float4 _BlobField_TexelSize;
            samplerCUBE _Skybox;

            float4 vert( uint id : SV_VertexID ) : SV_POSITION
            {
                return float4( id == 1 ? 3 : -1 , id == 2 ? 3 : -1 , .5 , 1 );
            }

            float4 frag( float4 pos : SV_POSITION , out float zed : SV_Depth ) : SV_Target
            {
                float2 there = pos.xy / _BlobLens.zw;                                                // on what we're drawing onto
                float2 uv    = _ProjectionParams.x > 0 ? float2( there.x , 1 - there.y ) : there; // on our own ( upside down from it if that's the screen itself )

                float4 field = tex2Dlod( _BlobField , float4( uv , 0 , 0 ) );
                float  water = field.w - _Shape.z;
                clip( water );

                float4 look  = tex2Dlod( _BlobLook , float4( uv , 0 , 0 ) ) / field.w;
                float  depth = field.z / field.w;

                // which way it faces : the drops' own roundness , and which way there's less water
                float2 px = _BlobField_TexelSize.xy * 1.5;
                float2 thinner = float2(
                    tex2Dlod( _BlobField , float4( uv - float2( px.x , 0 ) , 0 , 0 ) ).w - tex2Dlod( _BlobField , float4( uv + float2( px.x , 0 ) , 0 , 0 ) ).w ,
                    tex2Dlod( _BlobField , float4( uv - float2( 0 , px.y ) , 0 , 0 ) ).w - tex2Dlod( _BlobField , float4( uv + float2( 0 , px.y ) , 0 , 0 ) ).w );
                float  dropPixels = max( look.z / max( depth * _BlobLens.y , .01 ) * _BlobLens.w * .25 , 1 );
                float2 bend = field.xy / field.w * .8 + thinner / field.w * dropPixels * .25;
                bend /= max( length( bend ) , 1 ) * 1.05;
                float3 vNor = float3( bend , sqrt( 1 - dot( bend , bend ) ) );

                float3 vPos  = float3( ( uv * 2 - 1 ) * _BlobLens.xy * depth , -depth );
                float3 world = _BlobEye + mul( vPos , ( float3x3 )_BlobView );
                float3 nor   = mul( vNor , ( float3x3 )_BlobView );
                float3 rd    = normalize( world - _BlobEye );

                float4 clipPos = mul( _BlobViewProj , float4( world , 1 ) );
                zed = clipPos.z / clipPos.w;

                float shadow = GetSunShadowsAttenuation_PCF5x5( world + nor , depth , 0 ).x;
                float3 sun   = _BlobSunColor.rgb * ( shadow * .7 + .3 );

                // what's behind it , bent ( as far as a drop's thick )
                float  thick = saturate( water / 3 );
                float2 push  = -vNor.xy * _Optics.x * look.z * ( .4 + thick ) / max( depth , 1 ) / _BlobLens.xy * .5;
                if ( _ProjectionParams.x > 0 ) push.y = -push.y;
                float3 behind = tex2Dlod( _BlobBehind , float4( there + push , 0 , 0 ) ).rgb;
                float3 col    = behind * lerp( 1 , _Water.rgb , .35 + .65 * thick );

                // light , in steps
                float lit = saturate( dot( nor , _BlobSunDir ) * .5 + .5 );
                lit  = floor( lit * _Optics.z + .5 ) / _Optics.z;
                col += _Water.rgb * sun * lit * ( .12 + .2 * thick );

                float  fres = .04 + .96 * pow( 1 - saturate( dot( nor , -rd ) ) , 5 );
                col = lerp( col , texCUBElod( _Skybox , float4( reflect( rd , nor ) , 2 ) ).rgb , saturate( fres + .06 ) * _Optics.y );

                float glint = pow( saturate( dot( reflect( rd , nor ) , _BlobSunDir ) ) , 40 );
                col += sun * step( .35 , glint ) * shadow;

                // white where it's broken up , and round its edge like the mesh has
                float broken = look.x * ( .2 + 1.1 * dot( bend , bend ) );
                float edge   = 1 - smoothstep( 0 , .35 * _Shape.z + .05 , water );
                float white  = saturate( max( broken , edge * .6 ) * _Shape.w );
                white = floor( white * _Optics.z + .5 ) / _Optics.z;
                col = lerp( col , sun * ( .65 + .35 * lit ) , white );

                return float4( col , 1 );
            }
            ENDCG
        }
    }
}
