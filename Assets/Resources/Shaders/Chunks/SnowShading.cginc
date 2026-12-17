#include "Assets/Resources/Shaders/Chunks/Tint.cginc"

float3 getShading(float3 worldSpaceLightDirection , float3 worldSpaceCameraDirection , float3  worldSpaceNormal , float3 worldSpaceTangent )
{

    float glint3 = 1;

    /*
     * time of day. the shading below is a lit side and a shadow side and nothing else, which
     * happens to be exactly the two things the tints are, so they go straight on : the warm
     * end of the ramp is lit by the sun and the cold end is lit by the sky. at noon both are
     * white and this whole block is a no-op
     */
    float3 tintSun = SunTint();
    float3 tintSky = SkyTint();

    // sun and sky
    float3 lig = normalize( float3(0.6, .9, 0.5) );
    float3 lightPower =.9;;
    float3 sky = float3(0.7, 0.9, 1.0) * .2  + float3(1,.5,0)*worldSpaceNormal.y*0.4;

    float dif = clamp( dot(worldSpaceNormal, worldSpaceLightDirection), -1.0, 1.0 );

    float rim = clamp( dot(worldSpaceNormal, worldSpaceCameraDirection), .0, 1.0 );
    float3 refl = normalize( reflect( -worldSpaceCameraDirection, worldSpaceNormal ) );
    float reflDot = clamp( dot(refl, worldSpaceLightDirection), 0.0, 1.0 );

    dif =floor(dif * 6)/6;
    rim =floor(rim * 30)/30;
    reflDot = floor(reflDot * 6)/6;

    
    float occ = 1.0f;
    float3  col = 0;//0.45 + 0.3*sin( float3(0.05,0.08,0.10)*(m-1.0) );
                
    /*
     * the diffuse ramp.
     *
     * this used to be two hardcoded colours with the tints on them, and a lit side that only
     * ever got 40% of the way to the lit colour because the lambert term was mapped through
     * (dif+1)/5. that mapping is why the snow never looked like it was being lit by anything :
     * the top of the range was unreachable, so there was no highlight to speak of.
     *
     * now the four stops ARE the range. dif is -1 to 1 and the ramp is 0 to 1, so all four
     * colours are reachable and the one at the top is a real highlight.
     *
     * the legacy line is kept for scenes with no DaytimeHelper publishing a ramp, and the two
     * agree exactly where they meet : the four defaults in the helper are that same old line
     * sampled at the four stops, so a scene that gains a helper does not change at noon
     */
    float3 legacy = lerp(float3(.1,.13,.2) * tintSky, float3(.95,.8,.75) * tintSun,  (dif+1)/5);

    /*
     * and by day the diffuse comes out of the sky cube instead of the ramp entirely, sampled
     * along the normal so a surface is coloured by what it is actually facing.
     *
     * there is no lambert term left in this line when the cube has full say, and that is the
     * intent - the sun is not what is being asked here, the sky is. the sun comes back in two
     * lines down as the rim and the reflection, which is where a low sun on snow actually
     * lives anyway.
     *
     * the weight falls to zero as night comes in, so the four night stops take back over and
     * the mountain goes to whatever colour night was authored to be
     */
    float3 shaded = lerp( ShadeRamp( dif * .5 + .5 ) , SkyCube( worldSpaceNormal ) , SkyCubeWeight() );

    col += lerp( legacy , shaded , RampStrength() );

   // col += sky * sky * .2;

    // rim and reflection are both the sun arriving off a grazing angle, so both are the sun's
    // colour rather than the sky's. this is the pair that actually sells a sunset on snow
    col += pow(1-rim,10) * float3(1,.6,.4) * tintSun * (zucconi(  pow(1-rim,10) ) * .5 + .5);
    col += pow(reflDot ,4) * float3(1,.5,.3) * tintSun * .5;

    return col;
    
}
