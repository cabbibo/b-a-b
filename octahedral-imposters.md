# Octahedral imposters , and LODs for the Valley building

**This hasn't run in Unity yet.** The shaders compile against Unity's own includes, the baker compiles against the 2021 editor
( except the two material variant calls, which are newer ), and the pictures I checked were drawn outside Unity with the same shader code.

## Valley

`ValleyIsland` arrives changed on this branch. Nothing was deleted and nothing moved.

**Ruins.** `Buildings (GPU)` draws all 22 with `QuillGPURenderer`. The old meshes are still there under `Buildings`, hidden. Untick **Use GPU** on it to flip back and compare.
The strokes ( `City/Strokes` , 87,500 ) came out of the meshes that were already in the repo : every loose piece is one stroke, so each got its middle line, width, flat side and color back. Cut ends are flat now, some were rounder.
The 22 copies share their vertices ( **Share Mesh** , new ), about 200 MB of GPU memory in all instead of about 600. **Shadow Reach** ( also new ) keeps shadows from strokes just out of view. The Temple's renderers have both off, as before.

**Trees.** All 1,524 oaks, birches, shrubs and cypresses use the prefabs in `Extra/Tree/Imposters` : an imposter until it's close, then straight to the full mesh with a pop. The object `Imposter Swap` has one number, **Hold Imposter** : 2 = hold twice as close. At 1 an ordinary oak or birch turns at about 80 m, a cypress 60, a shrub 35, on every quality level. It works while playing. In edit mode the scene view's own LOD bias still counts.
Back to the old ones : `Tools > Octahedral Imposter > Trees in this scene : back to mesh LODs`.

Triangles for the camera, worked out from the scene on Ultra ( shadows come on top ) :

| looking from | trees before | after | ruins before | after |
|---|---|---|---|---|
| the Dec 14 capture spot | 1.50M | 0.01M | 4.1M | 1.2M |
| between the towers | 1.77M | 0.03M | 4.1M | 1.2M |
| low in the oaks | 1.28M | 0.29M | 1.6M | 1.1M |

The mesh LODs further down would be lighter for the ruins, about 0.4M from the Dec 14 spot with their distances held the same on Ultra. Strokes give smooth LODs instead, stroke by stroke.

Collision : all 22 ruins , the Temple's way ( `Gpu Collision` on the swap , the collision mesh baked in each `.gpstrokes` import , cooked by `QuillGPUCook` ). Same settings as the Temple : what's drawn at LOD 0 , decimated within 10 cm , strokes from 25 cm. One mesh per building , shared by its copies : 194k , 594k and 386k triangles. A bake has one scale , so I used each building's middle one : the 10 cm is 6 to 16 cm on the smallest and biggest copies.
- The 2 old building1 MeshColliders are still there , switched off. Turn `Gpu Collision` off and they come back , and the stroke ones go.
- Strokes thinner than about 20 cm mostly flatten away , so the bird passes through them.
- See them : the Quill button in the Scene view toolbar > Draw collision.
- The whole change is one commit , revert it to undo.

`ValleyIsland.unity` is in plain git here, not LFS : uploading to LFS is blocked where I work. The `.gitattributes` beside it does that. Delete it and re-add the scene to put it back.

**Look at these first** : the ruins show up at all, their shadows when they're half out of view, a tree popping as you pass it, and the oaks and shrubs in shade.

## Try it

1. Open the project ( 2022.3.62f3 ).
2. `Tools > Octahedral Imposter > Try it ( oak + pink flower )`. Opens a new scene : mesh on the left, imposter on the right, going away. To the right of that is a grove that switches by itself.
3. `Tools > Octahedral Imposter > Baker` for any other plant : pick the prefab, Bake, then "Make a copy that uses it". "Put it in this prefab" changes every one that's placed.

The oak, birch, shrub, cypress and pink flower are already baked : `Extra/Tree/Imposters` and `Extra/Flowers/Imposters`. The original prefabs still use their meshes.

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

Texture memory ( worked out, BC7 with mips ) : oak, birch and shrub 11 MB each, cypress 6 MB, flower 2.7 MB, once per kind of plant. The oak's LOD0 mesh is about 1.2 MB ( estimated ), so this costs memory to save triangles.

Difference from a smooth render of the real oak, 100 pixels tall ( lower is closer ) : LOD0 27, imposter 37, LOD1 42, LOD2 93.

## The flower field

`Tools > Octahedral Imposter > Try the flower field` : 20,000 pink flowers to fly round. Tick Every Flower on it to see them all as meshes with no trick.
For the ones on Valley : select their parent and use `Draw selected pink flowers as a field`. It adds one object and hides the originals while it's on. Delete it and they're back.

Close ones are the mesh, far ones ( 45 m ) the imposter. With distance each one grows a little, fewer are drawn to pay for it, and the imposter's cutoff drops from 0.5 to 0.25 so the stem stays whole.

- Grow : size = ( distance / 60 ) ^ 0.25 , so twice as big at 1 km. More than that and clumps turn into a few giants.
- Thin out : drawn = 1 / size ^ 2 , about a quarter at 1 km. The ones that go shrink into the ground first, so nothing pops.
- Color bleed : the baker already does it, for color, normal and depth.

Today Valley has 157 pink flowers. On Ultra they go to LOD1 at about 27 m, which has lost most of its stem, and vanish at about 380 m ( 150 to 580 by size ). On Medium it's a quarter of that.

Counted in the browser version, same shader, 30,000 flowers, one view : today on Ultra 1,480 flowers and 134,000 triangles, every flower as a mesh 7,440 and 670,000, this 3,610 and 89,000. The far quads cover under 0.2 of the screen.

Frame to frame at 35 and 80 m/s it changes about as much as drawing every flower does, with no spikes. Not looked at in motion in Unity.

It's worth it for big fields. For 157 flowers it saves nothing.

## The building ( building3 , mesh building_02.001 )

`Tools > Octahedral Imposter > Try the building` : today's on the left, the LOD version on the right, five distances.
To test it in a scene, select some building3s and use `Swap selected building3s for the LOD version`. It switches the old ones off, it doesn't delete them, and Undo works.

`Assets/Models/WesWrenAssets/City/LODs/building3 LODs.prefab`. Distances are for a 160 m building, the middle size in Valley, at LOD bias 1 ( Medium ). On Ultra it's 4, so four times as far.

| step | triangles | from |
|---|---|---|
| LOD0 | 286,989 , casts shadows with LOD1 | 0 |
| LOD1 | 59,987 | 150 m |
| LOD2 | 19,999 | 350 m |
| Imposter | 6 | 920 m |

How the steps are made : the mesh is 27,036 separate strokes, and most are tiny rust dabs lying on a longer stroke. Each stroke is scored by how much of the picture changes without it, from 48 directions, and the cheapest go first. Dropping the first half of the triangles changes 0.3% of the picture. Then the bars that are left become flat ribbons ( two sided in LOD1 ), and the concrete is simplified inside each stroke.

The imposter is only good small. Bars melt together and you can't look through the floors properly once it's more than about 15% of the screen tall, and flying inside one shows nothing useful.

A whole block as one imposter isn't worth it : 22 buildings are already only 132 triangles, and one picture per block would have to be unique per block and would only hold up from about 3 km.

Triangles in view, worked out from the scene, camera only ( building1 and 2 aren't made, I assumed they shrink the same , LOD bias 1 ) :

| from | buildings | plants |
|---|---|---|
| The Dec 14 capture spot | 4.09 M to 0.38 M | 0.41 M to 0.09 M |
| Between the towers | 4.35 M to 0.64 M | 0.52 M to 0.19 M |
| An activity 470 m away | 5.30 M to 0.14 M | 0.22 M to 0.01 M |
| 400 random views round the city, average | 1.78 M to 0.25 M | 0.16 M to 0.04 M |

Shadows and depth draw these again, so the saving per frame is larger. The same three buildings stand on four other islands too.

Memory goes up : about 4 MB for the two meshes and 11 MB for the imposter, on top of the 40 MB mesh.

LOD0's own shadows leak a little light in places, because LOD1 is slightly thinner. To undo that, turn Cast Shadows on for LOD0 and delete `LOD0 shadow`.

## Weak spots

- Close up it breaks : thin twigs drop out, and there's speckle where leaves overlap gaps. Valley's switch at 35% of the screen height, the cypress at 75%.
- Seen from more than 17 degrees underneath it smears. Bake with Lowest view at -1 for things you fly under a lot.
- Strong wind chews up thin trunks. ( `_WindAmount` is 0 on the material now. )
- MSAA doesn't smooth its edges.
- For the flower it's barely worth it : 344 triangles was already cheap.

## Also changed

- `quillMainIslandShader` : the dithered LOD fade now works for meshes too, and the shadow pass can be instanced.
- `Birch_01` : its LOD0 had a fade width of 0.996 that did nothing before. It would now dither all the time, so it's 0.
