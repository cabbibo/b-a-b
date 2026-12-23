// The tube around the walking path in the Ether ( PathSafeZone , on a TubeAlongCurve : uv x along it , y around ) .
// It's the background itself , bent ( opaque , not laid over it ) . Hit it and ripples run along the tube from the hit , bending the background behind with a bit of chromatic aberration .
// Shimmer : a faint wobble all the time , running along the tube ( to see it's there , in edit mode too : Scene view's
// Always Refresh ) , 0 = off , stronger round the wren ( Proximity ) , with a little rim light . The ripples bend the
// surface's normal hard ( Ripple Bend ) , refracting the background through it . Drawn just before the other transparent things ( the path's curve stays on top , unbent )
Shader "IMMAT/Ether/PathSafeZonePulse"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _PulseSpeed ("Pulse Speed ( along the tube , tube radii a second )", float) = 3
        _PulseLife ("Pulse Life ( seconds )", float) = 1.5
        _PulseAttack ("Pulse Full Strength At ( of its life , then fades out till the end )", Range(.01,1)) = .1
        [HDR] _PulseColor ("Pulse Color ( multiplied in , at full strength )", Color) = (1,1,1,1)
        _RingWidth ("Ring Width ( tube radii )", float) = .25
        _RingCount ("Ripples ( 1 - 4 )", Range(1,4)) = 3
        _RippleSpacing ("Ripple Spacing ( tube radii )", float) = .6
        _Around ("Around ( 0 = rings round the tube , 1 = circles from the hit )", Range(0,1)) = .3
        _Distortion ("Distortion", float) = .04
        _Aberration ("Chromatic Aberration", float) = .015
        _Brightness ("Brightness", float) = 1.4
        _CoreWhite ("Ring Center White ( 0 = off )", Range(0,1)) = 1
        _CoreWidth ("Ring Center Width ( of the ring )", Range(.02,1)) = .25
        _RippleBend ("Ripple Bend ( how hard the ripples tip the normal )", float) = 3
        _RippleRefraction ("Ripple Refraction", float) = .1

        _Shimmer ("Shimmer ( 0 = off )", Range(0,1)) = .15
        _ShimmerRepeat ("Shimmer Waves Along The Tube", float) = 40
        _ShimmerSpeed ("Shimmer Speed ( - = the other way )", float) = 1

        _Proximity ("Proximity ( extra shimmer round the wren )", Range(0,2)) = .6
        _ProxRadius ("Proximity Radius ( tube radii )", float) = .6
        _ProxGlow ("Proximity Glow ( how much of Proximity Glow Color , round the wren , 0 = off )", Range(0,1)) = 1
        [HDR] _ProxGlowColor ("Proximity Glow Color ( multiplied in )", Color) = (1.5,1.5,1.5,1)

        _RimColor ("Rim Color", Color) = (1,1,1,1)
        _Rim ("Rim ( multiplier added at full rim : 2 = the background x3 there , 0 = off )", float) = 2
        _RimPower ("Rim Power", float) = 3

        [HideInInspector] _PulseAge ("Pulse Age", float) = 1000
        [HideInInspector] _ShimmerFade ("Shimmer Fade", float) = 1
        [HideInInspector] _WrenPos ("Wren", Vector) = (100000,100000,100000,0)
        [HideInInspector] _TubeSize ("Tube Size", Vector) = (1,1,0,0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" "IgnoreProjector"="True" }

        Cull Off
        ZWrite Off

        GrabPass
        {
            "_SafeZoneBackground"
        }

        // only the nearest bit of the tube draws ( not one bit over another , where it overlaps itself ) : its depth first ...
        Pass
        {
            ZWrite On
            ColorMask 0

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 vert( float4 v : POSITION ) : SV_POSITION { return UnityObjectToClipPos( v ); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }

        // ... then the tube , just there ...
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            #define TAU 6.28318530718

            sampler2D _SafeZoneBackground;

            float4 _Color;
            float  _PulseSpeed;
            float  _PulseLife;
            float  _PulseAttack;
            float4 _PulseColor;
            float  _RingWidth;
            float  _RingCount;
            float  _RippleSpacing;
            float  _Around;
            float  _Distortion;
            float  _Aberration;
            float  _Brightness;
            float  _CoreWhite;
            float  _CoreWidth;
            float  _RippleBend;
            float  _RippleRefraction;
            float  _Proximity;
            float  _ProxRadius;
            float  _ProxGlow;
            float4 _ProxGlowColor;
            float4 _RimColor;
            float  _Rim;
            float  _RimPower;
            float  _Shimmer;
            float  _ShimmerRepeat;
            float  _ShimmerSpeed;

            // set by PathSafeZone
            float3 _HitPos;
            float2 _HitUV;    // along , around
            float2 _TubeSize; // length , radius
            float  _PulseAge;
            float  _ShimmerFade; // 0 -> 1 : growing in ( once the first cut scene's done )
            float3 _WrenPos;

            struct v2f
            {
                float4 pos  : SV_POSITION;
                float4 grab : TEXCOORD0;
                float2 uv   : TEXCOORD1;
                float3 world : TEXCOORD2;
                float3 nor  : TEXCOORD3;
            };

            v2f vert( appdata_base v )
            {
                v2f o;
                o.pos  = UnityObjectToClipPos( v.vertex );
                o.grab = ComputeGrabScreenPos( o.pos );
                o.uv   = v.texcoord.xy;
                o.world = mul( unity_ObjectToWorld , v.vertex ).xyz;
                o.nor  = UnityObjectToWorldNormal( v.normal );
                return o;
            }

            float4 frag( v2f i ) : SV_Target
            {
                // how far from the hit , over the tube : along it , and round it ( squashed by Around )
                float dAlong  = abs( i.uv.x - _HitUV.x ) * _TubeSize.x;
                float aDiff   = abs( i.uv.y - _HitUV.y );
                float dAround = min( aDiff , 1 - aDiff ) * TAU * _TubeSize.y;
                float d       = sqrt( dAlong * dAlong + dAround * dAround * _Around * _Around ) / max( _TubeSize.y , 1e-4 ); // ( in tube radii )

                float front = _PulseAge * _PulseSpeed;
                // full strength Pulse Attack of the way through its life , then slowly down to nothing at the end
                float age01 = _PulseAge / max( _PulseLife , 1e-4 );
                float life  = saturate( age01 / _PulseAttack ) * saturate( ( 1 - age01 ) / max( 1 - _PulseAttack , 1e-4 ) );
                life        = life * life * ( 3 - 2 * life );

                // a droplet : the front ring , and a few fainter ones trailing behind it
                float wave  = 0;
                float slope = 0; // ( which way the ring leans : pushes the background out on its front , in on its back )
                float core  = 0; // ( just the middle of each ring : white )

                [unroll]
                for ( int k = 0; k < 4; k++ )
                {
                    float on = step( k , _RingCount - 1 ) * step( 0 , front - k * _RippleSpacing );
                    float r  = front - k * _RippleSpacing;
                    float x  = ( d - r ) / _RingWidth;
                    float g  = exp( -x * x ) * pow( .6 , k ) * on;
                    wave  += g;
                    slope += -2 * x * g;
                    core  += exp( -x * x / ( _CoreWidth * _CoreWidth ) ) * pow( .6 , k ) * on;
                }

                wave  *= life;
                slope *= life;
                core   = saturate( core * life ) * _CoreWhite;

                // the shimmer : waves running along the tube , wobbling round it ( whole turns round : no seam )
                float st    = _Time.y * _ShimmerSpeed;
                float phase = i.uv.x * _ShimmerRepeat * TAU - st * 3;
                float s1 = sin( phase + sin( i.uv.y * TAU * 3 + st * .5 ) * .8 ) * sin( i.uv.y * TAU * 2 + phase * .25 );
                float s2 = sin( phase * 1.3 + i.uv.y * TAU - st ) * sin( i.uv.y * TAU * 4 - phase * .2 );
                // stronger round the wren
                float prox    = length( i.world - _WrenPos ) / ( max( _TubeSize.y , 1e-4 ) * max( _ProxRadius , 1e-4 ) );
                prox          = exp( -prox * prox ) * _Proximity;

                float sh      = ( _Shimmer + prox ) * _ShimmerFade;
                float shimmer = sh * ( .5 + .5 * s1 );

                float2 uv = i.grab.xy / i.grab.w;

                // out from the hit , on screen
                float4 hitClip = mul( UNITY_MATRIX_VP , float4( _HitPos , 1 ) );
                float4 hitGrab = ComputeGrabScreenPos( hitClip );
                float2 dir     = hitClip.w > 0 ? uv - hitGrab.xy / hitGrab.w : float2( 0 , 1 );
                dir /= max( length( dir ) , 1e-4 );

                // the ripples tip the surface's normal ( out from the hit , along the surface ) : the background refracts through it
                float3 n     = normalize( i.nor );
                float3 away  = i.world - _HitPos;
                away        -= n * dot( away , n );
                away         = normalize( away + 1e-5 );
                float3 bent  = normalize( n + away * slope * _RippleBend );
                float2 bend  = mul( (float3x3)UNITY_MATRIX_V , bent - n ).xy;

                float2 off = bend * _RippleRefraction + float2( s1 , s2 ) * sh * _Distortion;
                float2 ab  = dir * wave * _Aberration + float2( s2 , s1 ) * shimmer * _Aberration;

                float show = saturate( wave + shimmer );

                float3 col;
                col.r = tex2D( _SafeZoneBackground , uv + off + ab ).r;
                col.g = tex2D( _SafeZoneBackground , uv + off ).g;
                col.b = tex2D( _SafeZoneBackground , uv + off - ab ).b;

                col *= lerp( 1 , _Brightness , show ) * lerp( 1 , _Color.rgb , show );
                col *= lerp( 1 , _PulseColor.rgb , saturate( wave ) ); // ( the ripples , at full strength : that color )

                // a little rim light ( glancing angles , the inside of the tube too ) , through the bent normal : a multiplier ,
                // 1 normally , up to 1 + Rim at full rim
                float3 view = normalize( _WorldSpaceCameraPos - i.world );
                float  rim  = pow( 1 - abs( dot( bent , view ) ) , _RimPower );
                col *= 1 + _RimColor.rgb * rim * _Rim * _ShimmerFade * saturate( .6 + .4 * s1 + prox );

                // and round the wren , the background multiplied by the glow color
                col *= lerp( 1 , _ProxGlowColor.rgb , saturate( prox * _ProxGlow * _ShimmerFade ) );

                col  = lerp( col , 1 , core );

                // the background itself ( bent ) , not laid over it : where nothing's happening it's just the background
                return float4( col , 1 );
            }
            ENDCG
        }

        // ... and the scene's depth put back ( things outside the tube drawn after it aren't hidden behind it )
        Pass
        {
            ZWrite On
            ZTest Always
            ColorMask 0

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );

            struct v2f
            {
                float4 pos    : SV_POSITION;
                float4 screen : TEXCOORD0;
            };

            v2f vert( float4 v : POSITION )
            {
                v2f o;
                o.pos    = UnityObjectToClipPos( v );
                o.screen = ComputeScreenPos( o.pos );
                return o;
            }

            float4 frag( v2f i , out float depth : SV_Depth ) : SV_Target
            {
                depth = SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture , i.screen.xy / i.screen.w );
                return 0;
            }
            ENDCG
        }
    }
}
