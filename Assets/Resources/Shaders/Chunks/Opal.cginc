#ifndef OPAL_INCLUDED
#define OPAL_INCLUDED
// opal : light diffracting off tiny stacked silica spheres . The stone is patches ( cells ) , each a lattice at
// its own angle , each flashing its own colour when looked at from the right angle ( Bragg ) . OpalTrace marches
// a ray down into the stone through them , through milky silica that soaks the deep ones up .
// Versions by keyword : _OPAL_FIRE ( white , the default ) , _OPAL_CRYSTAL ( clear , streaks + pinfire ) ,
// _OPAL_BLACK ( black , big harlequin patches ) .
// Used by the text ( Special/BirdOpal.shader ) and the mountain bird ( OpalSurface , below )

#include "Assets/Resources/Shaders/Chunks/zucconi.cginc"


float  _OpalAmount;
float4 _OpalBody;
float  _OpalFire;
float  _OpalScale;
float  _OpalDepth;
float  _OpalSteps;
float  _OpalMilk;
float  _OpalSharpness;
float  _OpalSpacing;
float  _OpalShimmer;
float  _OpalShimmerSpeed;
float  _OpalDome;
float  _OpalDomeWidth;
float  _OpalRefract;
float  _OpalGloss;
float  _OpalGlossPower;
float  _OpalRoundness;
float  _OpalDarkness;
float  _OpalScreen;
float  _OpalScreenScale;
float  _OpalScreenEye;
float  _OpalDimDarkness;
float  _OpalLitBrightness;
float  _OpalDimBrightness;
float  _OpalLitContrast;
float  _OpalDimContrast;
// each step deeper : shifted ( patches ) and its patches grown , so the layers don't line up into one sheet
// ( 0 , 0 unset : as before , the text / bird don't use them )
float3 _OpalStepOffset;
float  _OpalStepGrow;
// Crystal : 0 = its long rolling streaks ( patches 3x tall ) , 1 = even 1:1 patches ( 0 unset : as before )
float  _OpalEvenPatches;

float3 OpalHash(float3 p)
{
    p = frac(p * float3(.1031, .1030, .0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

// the patch p is in : its id , and how far from its edge ( 0 on the edge )
// Black's patches are squarer ( the harlequin pattern ) : chebyshev distance
void OpalCells(float3 p, out float3 id, out float edge, out float center)
{
    float3 cell = floor(p);
    float3 f = frac(p);
    float d1 = 8, d2 = 8;
    id = 0;
    [unroll] for (int z = -1; z <= 1; z++)
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++) {
        float3 o = float3(x, y, z);
        float3 r = o + OpalHash(cell + o) * .8 + .1 - f;
        float d = length(r);
    #if _OPAL_BLACK
        d = lerp(max(abs(r.x), max(abs(r.y), abs(r.z))), d, _OpalRoundness);
    #endif
        if (d < d1) { d2 = d1; d1 = d; id = cell + o; }
        else if (d < d2) { d2 = d; }
    }
    edge = d2 - d1;
    center = d1;
}

// one patch's flash : its lattice faces a random way ( mostly out of the surface , toward you ) . It only
// diffracts strongly when you look down that way ( Bragg ) , and the colour is set by the angle you look at it
// outward : the surface's front ( the text's is -z )
float3 OpalFlash(float3 id, float3 view, float3 outward)
{
    float3 h = OpalHash(id + 17.1);
    // shimmer : each patch rocks on its own ( its own phase and speed ) , so they don't all move together
    float3 phase = OpalHash(id + 41.3) * 6.2832;
    float  st = _Time.y * _OpalShimmerSpeed * (.6 + h.y * .8);
    float3 wobble = sin(st + phase) * _OpalShimmer * .5;
    float3 n = normalize(OpalHash(id + 3.7) * 2 - 1 + outward * (1.2 + h.z) + wobble);
    float  c = saturate(dot(n, view));
    float  flash = pow(c, _OpalSharpness);
    // some patches are dead , as in real stones
    flash *= smoothstep(.15, .4, h.z);
    float lambda = frac(h.x * 1.7 + h.y + (1 - c) * _OpalSpacing * 4 + sin(st * .7 + phase.x) * _OpalShimmer * .1);
    return zucconi(lambda) * flash;
}

// down into the stone from start ( on its surface ) along rd
float3 OpalTrace(float3 start, float3 rd, float3 outward, float jitter, out float trans)
{
    float3 sum = 0;
    trans = 1;
    float  stepLen = _OpalDepth / max(_OpalSteps, 1);
    float3 view = -rd;

    [loop] for (int i = 0; i < 16; i++) {
        if (i >= (int)_OpalSteps) break;
        float t = (i + jitter) * stepLen;
        float3 p = start + rd * t;
        float3 q = p * _OpalScale / pow(1 + _OpalStepGrow, i) + _OpalStepOffset * i;
    #if _OPAL_CRYSTAL
        q.y *= lerp(.3, 1, _OpalEvenPatches); // long rolling streaks
    #endif
        float3 id; float edge; float center;
        OpalCells(q, id, edge, center);
        // sharp : the whole patch , dark seams between . round : a soft blob around each patch's middle
        float shape = lerp(smoothstep(0, .12, edge), 1 - smoothstep(.15, .5, center), _OpalRoundness);
        float3 flash = OpalFlash(id, view, outward) * shape;

    #if _OPAL_CRYSTAL
        // pinfire : tiny bright points , much smaller patches
        float3 pid; float pedge; float pcenter;
        OpalCells(p * _OpalScale * 6, pid, pedge, pcenter);
        flash += OpalFlash(pid, view, outward) * smoothstep(.2, .5, pedge) * .6;
    #endif

        sum += trans * flash * stepLen * _OpalScale;
        trans *= exp(-_OpalMilk * stepLen);
    }
    return sum;
}

// the stone's own colour ( the milk , what the light scatters off )
float3 OpalBody()
{
#if _OPAL_BLACK
    return float3(.02, .025, .045);
#elif _OPAL_CRYSTAL
    return float3(.45, .55, .68);
#else
    return float3(.8, .85, .93);
#endif
}

float OpalFireScale()
{
#if _OPAL_BLACK
    return 1.6;
#elif _OPAL_CRYSTAL
    return 1.3;
#else
    return 1;
#endif
}

// a 3D surface made of opal ( the bird ) : traced in from pos ( a space that moves with it , in metres ) ,
// the view bent into the stone by its normal , milky body + fire , a gloss on top . worldPos / nor are world
float3 OpalSurface(float3 worldPos, float3 nor, float3 pos, float jitter)
{
    float3 camDir = normalize(_WorldSpaceCameraPos - worldPos);
    nor = normalize(nor);
    if (dot(nor, camDir) < 0) nor = -nor; // two sided

    float3 view = camDir; // ( the shimmer's per patch now , in OpalFlash )
    float3 rd = refract(-view, nor, 1 / 1.45);
    if (dot(rd, rd) < .001) rd = -nor;
    rd = normalize(lerp(-view, rd, saturate(_OpalRefract)));

    float trans;
    float3 fire = OpalTrace(pos, rd, nor, jitter, trans);
    float3 col = OpalBody() * _OpalBody.rgb * lerp(.35, 1, 1 - trans * .7) * (1 - _OpalDarkness * .9)
               + fire * _OpalFire * OpalFireScale() * (1 + _OpalDarkness);
    col = pow(max(col, 0), 1 + _OpalDarkness);

    // the polish : the sun off it , and a little fresnel
    float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
    float  gloss = pow(saturate(dot(reflect(-camDir, nor), lightDir)), _OpalGlossPower);
    float  fres = pow(1 - saturate(dot(nor, camDir)), 4);
    col += (gloss + fres * .3) * _OpalGloss;
    return col;
}

#endif
