// Draws targeting over the screen ( WrenTargetingSystem sets everything ). One quad each , so it only fills what it needs :
// 0 the circle , 1 the line and pointer , 2 the one you've got , 3 ( nothing ) , 4 and on a mark each
Shader "Experimental/Targeting"
{
    SubShader
    {
        Tags { "Queue"="Overlay+1000" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "TargetingShapes.cginc"

            float  _Aspect;
            float  _Open;
            float  _Circle;
            float  _Clock;
            float  _LockAge;
            float4 _Pointer;
            float4 _Picked;
            float4 _PickedColor;
            float4 _Lock;
            float4 _LockColor;
            float4 _Marks[ 24 ];
            float4 _MarkColors[ 24 ];

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 p : TEXCOORD0; // in screen heights , from the middle of the quad ( of the screen for 0 and 1 )
                nointerpolation float id : TEXCOORD1;
            };

            v2f vert( uint vid : SV_VertexID )
            {
                v2f o;

                uint id = vid / 6;
                uint k  = vid % 6;
                float2 corner = float2( ( k == 1 || k == 2 || k == 4 ) ? 1 : -1 , ( k == 2 || k == 4 || k == 5 ) ? 1 : -1 );

                float2 center = 0;
                float2 size   = 0;

                if ( id == 0 )
                {
                    size = _Open > 0 ? _Circle * 1.2 + .04 : 0;
                }
                else if ( id == 1 )
                {
                    // round the middle , the pointer and what's picked
                    float2 lo = min( 0 , min( _Pointer.xy , _Picked.w > .01 ? _Picked.xy : 0 ) ) - .05;
                    float2 hi = max( 0 , max( _Pointer.xy , _Picked.w > .01 ? _Picked.xy : 0 ) ) + .05;
                    center = ( lo + hi ) * .5;
                    size   = _Open > 0 ? ( hi - lo ) * .5 : 0;
                }
                else if ( id == 2 )
                {
                    center = _Lock.xy;
                    size   = _Lock.z > 0 ? .14 : 0;
                }
                else if ( id >= 4 )
                {
                    center = _Marks[ id - 4 ].xy;
                    size   = _Marks[ id - 4 ].z > .01 ? .08 : 0;
                }

                float2 at = center + corner * size;
                o.p  = id < 2 ? at : corner * size;
                o.id = id;

                float2 clip = float2( at.x / _Aspect , at.y ) * 2;
                clip.y *= _ProjectionParams.x;                               // ( flipped when it's drawing into a texture )
                o.pos = float4( clip , UNITY_NEAR_CLIP_VALUE , 1 );

                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                float px = 1 / _ScreenParams.y;
                int   id = (int)( i.id + .5 );

                if ( id == 0 ) return aimCircle( i.p , _Pointer.xy , _Open , _Circle , _Clock , px );
                if ( id == 1 ) return aimPointer( i.p , _Pointer.xy , _Picked , _PickedColor.rgb , _Open , _Clock , px );
                if ( id == 2 ) return aimLock( i.p , _Lock.xy , _LockColor.rgb , _Lock.w , _LockAge , _Clock , px );

                float4 mark = _Marks[ id - 4 ];
                return aimMark( i.p , _MarkColors[ id - 4 ].rgb , mark.z , mark.w , _Clock , px );
            }
            ENDCG
        }
    }
}
