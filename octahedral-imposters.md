# Octahedral imposters

**This hasn't run in Unity yet.** The shaders compile against Unity's own includes, the baker compiles against the 2021 editor
( except the two material variant calls, which are newer ), and the pictures I checked were drawn outside Unity with the same shader code.

## Try it

1. Check out `octahedral-imposters`, open the project ( 2022.3.62f3 ).
2. `Tools > Octahedral Imposter > Try it ( oak + pink flower )`. Opens a new scene : mesh on the left, imposter on the right, going away. To the right of that is a grove that switches by itself.
3. `Tools > Octahedral Imposter > Baker` for any other plant : pick the prefab, Bake, then "Make a copy that uses it". "Put it in this prefab" changes every one that's placed.

The oak and the pink flower are already baked : `Extra/Tree/Imposters` and `Extra/Flowers/Imposters`. The real prefabs still use their meshes.

## How it keeps the shader

The maps hold what `quillMainIslandShader` reads, not a lit picture :

| map | rgb | a |
|---|---|---|
| Color | vertex color | is anything here |
| Normal | object normal | depth |

The imposter turns those back into worldPos, normal and color, then runs the same fragment code. Its material is a variant of `quillMainIslandShader.mat`, so tweaks to that one carry over. Shadows, depth writes, instancing and the dithered LOD fade work on it too.

Another shader : see the top of `Chunks/OctaImposter.cginc`. One that makes its color or shape in the shader ( leaves that face the camera, a life value ) needs its own capture pass, see `Chunks/OctaImposterCapture.cginc`. There's a spare Extra map for that.

## Numbers

Triangles ( counted ). The imposter is always 6.

| | LOD0 | LOD1 | LOD2 | LOD3 |
|---|---|---|---|---|
| Oak_01 | 15,465 | 3,782 | 555 | |
| Birch_01 | 7,021 | 5,318 | 3,566 | 2,035 |
| Shrub_01 | 13,212 | 4,372 | 1,431 | 369 |
| cypress_01 | 1,034 | 394 | 148 | 30 |
| flowerPink_01 | 344 | 90 | | |

Texture memory ( worked out, BC7 with mips ) : oak 6 MB, flower 2.7 MB, once per kind of plant. The oak's LOD0 mesh is about 1.2 MB ( estimated ), so this costs memory to save triangles.

Difference from a smooth render of the real oak, 100 pixels tall ( lower is closer ) : LOD0 27, imposter 37, LOD1 42, LOD2 93.

All the plants in view from one Valley spot ( worked out from the scene, imposters under 12% of the screen ) : 402,000 triangles becomes 84,000. The whole frame was about 15.8 million in the Dec 14 capture, so plants aren't the big cost there. `building_02.001` is 287,000 triangles, placed 11 times, with no LOD.

## Weak spots

- Close up it breaks : thin twigs drop out, and there's speckle where leaves overlap gaps. Keep the switch at 12% of the screen or lower.
- Seen from more than 17 degrees underneath it smears. Bake with Lowest view at -1 for things you fly under a lot.
- Strong wind chews up thin trunks. ( `_WindAmount` is 0 on the material now. )
- MSAA doesn't smooth its edges.
- For the flower it's barely worth it : 344 triangles was already cheap.

## Also changed

- `quillMainIslandShader` : the dithered LOD fade now works for meshes too, and the shadow pass can be instanced.
- `Birch_01` : its LOD0 had a fade width of 0.996 that did nothing before. It would now dither all the time, so it's 0.
