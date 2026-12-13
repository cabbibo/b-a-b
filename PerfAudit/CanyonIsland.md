# Perf audit: CanyonIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/CanyonIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 729 |
| GameObjects inactive | 124 |
| Renderers total / active | 483 / 381 |
| Renderer types | MeshRenderer 452, ParticleSystemRenderer 18, TrailRenderer 11, LineRenderer 2 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 6,332,217 |
| Tris: active, all LOD levels summed | 7,587,064 |
| Tris: inactive renderers (may turn on at runtime) | 140,863 |
| Material slots on active worst-case renderers (draw-call proxy) | 133 |
| ...of which shadow casting | 118 |
| ...of which NOT batching-static | 133 |
| Unique materials | 22 |
| Materials with GPU instancing on | 5 |
| Transparent material slots (queue>=2500) | 47 |
| Unique shaders | 17 |
| LODGroups | 85 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 4 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 943,572 | 497,945 | MeshRenderer | 0 | 1 | On |  | Maze_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/Maze/Maze_LOD0 |
| 525,296 | 289,208 | MeshRenderer | 0 | 1 | On |  | temple__ColumnGroupLarge_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnGroupLarge/temple__ColumnGroupLarge_LOD0 |
| 477,046 | 265,622 | MeshRenderer | 0 | 1 | On |  | temple__StairGroupLarge_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__StairGroupLarge/temple__StairGroupLarge_LOD0 |
| 301,462 | 166,057 | MeshRenderer | 0 | 1 | On |  | temple__ColumnDouble.002_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnDouble.002/temple__ColumnDouble.002_LOD0 |
| 277,912 | 153,432 | MeshRenderer | 0 | 1 | On |  | temple__ArchDouble_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ArchDouble/temple__ArchDouble_LOD0 |
| 254,864 | 140,712 | MeshRenderer | 0 | 1 | On |  | temple__ColumnDouble.001_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnDouble.001/temple__ColumnDouble.001_LOD0 |
| 194,940 | 107,404 | MeshRenderer | 0 | 1 | On |  | temple__ArchDouble.001_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ArchDouble.001/temple__ArchDouble.001_LOD0 |
| 192,546 | 106,449 | MeshRenderer | 0 | 1 | On |  | temple__ColumnGroupBIG_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnGroupBIG/temple__ColumnGroupBIG_LOD0 |
| 191,816 | 106,536 | MeshRenderer | 0 | 1 | On |  | temple__Stairs_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Stairs/temple__Stairs_LOD0 |
| 191,702 | 105,655 | MeshRenderer | 0 | 1 | On |  | temple__Arch1_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Arch1/temple__Arch1_LOD0 |
| 138,978 | 76,823 | MeshRenderer | 0 | 1 | On |  | temple__ColumnGroupBroken.001_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnGroupBroken.001/temple__ColumnGroupBroken.001_LOD0 |
| 134,310 | 74,055 | MeshRenderer | 0 | 1 | On |  | temple__Wall_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Wall/temple__Wall_LOD0 |
| 128,560 | 70,846 | MeshRenderer | 0 | 1 | On |  | temple__ColumnBroken.003_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnBroken.003/temple__ColumnBroken.003_LOD0 |
| 126,864 | 66,492 | MeshRenderer | 0 | 1 | On |  | temple_Tree2_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple_Tree2/temple_Tree2_LOD0 |
| 117,336 | 64,660 | MeshRenderer | 0 | 1 | On |  | temple__Dome_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Dome/temple__Dome_LOD0 |
| 104,540 | 58,734 | MeshRenderer | 0 | 1 | On |  | temple__Stairs1_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Stairs1/temple__Stairs1_LOD0 |
| 99,384 | 54,966 | MeshRenderer | 0 | 1 | On |  | temple__Ceiling_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Ceiling (1)/temple__Ceiling_LOD0 |
| 99,384 | 54,966 | MeshRenderer | 0 | 1 | On |  | temple__Ceiling_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/ExtraCovers/temple__Ceiling/temple__Ceiling_LOD0 |
| 99,384 | 54,966 | MeshRenderer | 0 | 1 | On |  | temple__Ceiling_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/ExtraCovers/temple__Ceiling (1)/temple__Ceiling_LOD0 |
| 91,448 | 50,402 | MeshRenderer | 0 | 1 | On |  | temple__Arch3_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Arch3/temple__Arch3_LOD0 |
| 91,374 | 50,881 | MeshRenderer | 0 | 1 | On |  | temple__ColumnGroupBroken.003_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnGroupBroken.003/temple__ColumnGroupBroken.003_LOD0 |
| 86,812 | 48,482 | MeshRenderer | 0 | 1 | On |  | temple__ColumnBrokenGroup1_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnBrokenGroup1/temple__ColumnBrokenGroup1_LOD0 |
| 83,334 | 46,431 | MeshRenderer | 0 | 1 | On |  | temple__ColumnGroupBIG.001_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnGroupBIG.001/temple__ColumnGroupBIG.001_LOD0 |
| 79,920 | 48,000 | MeshRenderer | -1 | 1 | On |  | Curve (1) (curve mesh) | Unlit/MagicThreads | WholeIslandScene/Light Fire/Shade (3)/Curve (1) |
| 78,356 | 43,650 | MeshRenderer | 0 | 1 | On |  | temple__Stairs2_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Stairs2/temple__Stairs2_LOD0 |
| 76,720 | 42,116 | MeshRenderer | 0 | 1 | On |  | temple__Rubble1_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Rubble1/temple__Rubble1_LOD0 |
| 75,852 | 41,820 | MeshRenderer | 0 | 1 | On |  | temple__Arch2_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Arch2/temple__Arch2_LOD0 |
| 69,408 | 36,372 | MeshRenderer | 0 | 1 | On |  | temple_Tree4_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple_Tree4/temple_Tree4_LOD0 |
| 64,632 | 36,062 | MeshRenderer | 0 | 1 | On |  | temple__ColumnGroupBroken.002_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnGroupBroken.002/temple__ColumnGroupBroken.002_LOD0 |
| 52,536 | 28,956 | MeshRenderer | 0 | 1 | On |  | temple__Column1_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Column1/temple__Column1_LOD0 |
| 49,732 | 26,016 | MeshRenderer | 0 | 1 | On |  | temple_Tree3_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple_Tree3/temple_Tree3_LOD0 |
| 48,796 | 27,190 | MeshRenderer | 0 | 1 | On |  | temple__ColumnDouble_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnDouble/temple__ColumnDouble_LOD0 |
| 44,498 | 24,865 | MeshRenderer | 0 | 1 | On |  | temple__ColumnGroupBroken_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__ColumnGroupBroken/temple__ColumnGroupBroken_LOD0 |
| 43,636 | 24,080 | MeshRenderer | 0 | 1 | On |  | temple__Plinth_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Plinth/temple__Plinth_LOD0 |
| 40,116 | 21,404 | MeshRenderer | 0 | 1 | On |  | templegrass_01.007_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/templegrass_01.007/templegrass_01.007_LOD0 |
| 38,952 | 21,462 | MeshRenderer | 0 | 1 | On |  | temple__Rubble4_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Rubble4/temple__Rubble4_LOD0 |
| 36,984 | 20,668 | MeshRenderer | 0 | 1 | On |  | temple__Rubble2_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple__Rubble2/temple__Rubble2_LOD0 |
| 35,894 | 18,797 | MeshRenderer | 0 | 1 | On |  | Big Rocks_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/Big Rocks/Big Rocks_LOD0 |
| 35,560 | 18,708 | MeshRenderer | 0 | 1 | On |  | temple_Tree5_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple_Tree5/temple_Tree5_LOD0 |
| 33,672 | 17,658 | MeshRenderer | 0 | 1 | On |  | temple_Tree1_LOD0 | Canyon/CanyonTempleShader | WholeIslandScene/Temple/PaintedPositions/temple_Tree1/temple_Tree1_LOD0 |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| temple__Rubble_LOD0 | 9 | 2,364 | 21,276 | 9 | Canyon/CanyonTempleShader |
| Sphere | 10 | 768 | 7,680 | 10 | Custom/CrystalDropCut |
| butterflyBody | 10 | 92 | 920 | 10 | Quill/quillTreeShader |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Canyon/CanyonTempleShader | 82 | 6,211,004 | 1 |
| Unlit/MagicThreads | 1 | 79,920 | 1 |
| FantasyCrystals/ShardShader | 1 | 19,994 | 1 |
| Islands/Canyon/Temple Crystal human | 2 | 8,871 | 1 |
| Custom/CrystalDropCut | 15 | 5,628 | 1 |
| NULL | 3 | 2,862 | 0 |
| Standard | 3 | 2,304 | 2 |
| Quill/quillTreeShader | 10 | 920 | 3 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Custom/CrystalDropLine | 7 | 14 | 1 |
| Particles/Standard Unlit | 3 | 0 | 2 |
| Legacy Shaders/Particles/Additive | 2 | 0 | 2 |
| TextMeshPro/Distance Field | 3 | 0 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| WholeIslandScene/Light Fire/Shade (3)/Human1/Light | 10000 | 100 | Billboard | 0 |  |  |  | Off | y |
| WholeIslandScene/Light Fire/Flame Carrying (1)/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/FireBall/FireEmbers (4) | 1000 | 200 | Stretch | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch/Fire (1) | 1000 | 5 | Billboard | 0 |  |  |  | Off | y |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch/Fire (1)/FireEmbers | 1000 | 100 | Stretch | 0 |  |  |  | Off | y |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (6)/Fire (1) | 1000 | 5 | Billboard | 0 |  |  |  | Off | y |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (6)/Fire (1)/FireEmbers | 1000 | 100 | Stretch | 0 |  |  |  | Off | y |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (1)/Fire (1) | 1000 | 5 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (1)/Fire (1)/FireEmbers | 1000 | 100 | Stretch | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (2)/Fire (1) | 1000 | 5 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (2)/Fire (1)/FireEmbers | 1000 | 100 | Stretch | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (3)/Fire (1) | 1000 | 5 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (3)/Fire (1)/FireEmbers | 1000 | 100 | Stretch | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (4)/Fire (1) | 1000 | 5 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (4)/Fire (1)/FireEmbers | 1000 | 100 | Stretch | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (5)/Fire (1) | 1000 | 5 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (5)/Fire (1)/Light | 1000 | 0 | Billboard | 0 |  | y |  | Off |  |
| WholeIslandScene/Light Fire/Flame Carrying (1)/Torch (5)/Fire (1)/FireEmbers | 1000 | 100 | Stretch | 0 |  |  |  | Off |  |

Total particle systems: 18, sum maxParticles (active): 14,000

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/Canyon Island | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| IMMATERIA.Life | 28 | 28 |  |
| Slide | 17 | 17 | Update |
| IMMATERIA.Body | 13 | 13 |  |
| Butterfly | 10 | 11 |  |
| MagicCurve.Curve | 8 | 22 | Update |
| CurvesOnCurve | 8 | 22 | Update |
| CurveMaterialController | 8 | 22 | Update |
| SetGatesOnCurve | 8 | 22 |  |
| IMMATERIA.Simulation | 8 | 8 |  |
| IMMATERIA.Particles | 8 | 8 |  |
| ConnectWithMagicCurves | 7 | 15 | Update |
| CrystalCutter | 7 | 7 | Update |
| SeededCrystalCutter | 7 | 7 |  |
| CurveOptimizedRenderer | 7 | 7 |  |
| IMMATERIA.TrailSim | 4 | 4 |  |
| IMMATERIA.TrailParticles | 4 | 4 |  |
| IMMATERIA.TrailRibbonTransfer | 4 | 4 |  |
| IMMATERIA.TrailRibbonVerts | 4 | 4 |  |
| IMMATERIA.TrailRibbonTris | 4 | 4 |  |
| IMMATERIA.TransferLifeForm | 4 | 4 |  |
| IMMATERIA.InstancedMeshVerts | 4 | 4 |  |
| IMMATERIA.InstancedMeshTris | 4 | 4 |  |
| TerrainPainter | 4 | 4 |  |
| PaintVerts | 4 | 4 |  |
| IMMATERIA.BindFloat | 3 | 3 |  |
| BindEditorMouseInformation | 3 | 3 |  |
| IMMATERIA.InstancedMeshBinder | 3 | 3 |  |
| IMMATERIA.MeshVerts | 3 | 3 |  |
| IMMATERIA.MeshTris | 3 | 3 |  |
| ShardShaderValues | 2 | 3 | Update |
| IMMATERIA.Cycle | 2 | 2 |  |
| SetCountFromOtherParticles | 2 | 2 |  |
| IMMATERIA.BindForm | 2 | 2 |  |
| WrenUtils.Scene | 1 | 1 |  |
| IslandController | 1 | 1 | Update |
| BiomeController | 1 | 1 | Update |
| ScenePostSettings | 1 | 1 | Update |
| SceneWrenCanDo | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| IslandAudio | 1 | 1 | Update |
| Portal | 1 | 1 | Update LateUpdate |
| QuillFadeMaterialController | 1 | 1 | Update |
| PortalCollision | 1 | 1 |  |
| DoubleSideMeshCollision | 1 | 1 | Update |
| IslandCrystalCollection | 1 | 1 | Update |
| CrystalDrop | 1 | 1 | Update LateUpdate |
| CrystalCover | 1 | 1 |  |
| IMMATERIA.God | 1 | 1 | LateUpdate |
| AudioListenerTexture | 1 | 1 | LateUpdate |
| IMMATERIA.Data | 1 | 1 |  |

## Misc
- AudioSources: 26 (12 active, 12 playOnAwake)
- Canvases: 1
- Rigidbodies: 11, MeshColliders: 95 (non-convex: 95)
- Animators: 1 (cullingMode AlwaysAnimate: 1)
- PlayableDirectors: 1
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
