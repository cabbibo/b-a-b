# Perf audit: ValleyIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/ValleyIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 8933 |
| GameObjects inactive | 953 |
| Renderers total / active | 6978 / 6121 |
| Renderer types | MeshRenderer 6853, TrailRenderer 113, ParticleSystemRenderer 7, LineRenderer 5 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 18,019,118 |
| Tris: active, all LOD levels summed | 23,787,640 |
| Tris: inactive renderers (may turn on at runtime) | 634,190 |
| Material slots on active worst-case renderers (draw-call proxy) | 1746 |
| ...of which shadow casting | 1734 |
| ...of which NOT batching-static | 1739 |
| Unique materials | 28 |
| Materials with GPU instancing on | 5 |
| Transparent material slots (queue>=2500) | 270 |
| Unique shaders | 20 |
| LODGroups | 1682 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 6 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (3) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (6) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (10) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (11) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (12) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (13) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (7) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (8) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (9) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (4) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building3 (5) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building2 (4) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building2 (6) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building2 (7) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building2 (8) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building2 (9) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building2 (5) |
| 153,173 | 173,794 | MeshRenderer | -1 | 1 | On |  | building_01.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building1 |
| 153,173 | 173,794 | MeshRenderer | -1 | 1 | On |  | building_01.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building1 (3) |
| 153,173 | 173,794 | MeshRenderer | -1 | 1 | On |  | building_01.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building1 (4) |
| 153,173 | 173,794 | MeshRenderer | -1 | 1 | On |  | building_01.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building1 (1) |
| 153,173 | 173,794 | MeshRenderer | -1 | 1 | On |  | building_01.001 | Quill/quillMainIslandShader | Enviornment/Buildings/building1 (2) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | FantasyCrystals/ShardShader | Activities/Package Delivery/Carryable/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | FantasyCrystals/ShardShader | Activities/Retrival /Carryable/Central Crystal (1) |
| 19,994 | 28,193 | MeshRenderer | 0 | 1 | On |  | BaseGate_LOD0 | FantasyCrystals/ShardShader | WholeIslandScene/Ether Gate/BaseGate_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |
| 15,460 | 20,853 | MeshRenderer | 0 | 1 | On |  | oak_LOD0 | Quill/quillMainIslandShader | Enviornment/trees/GameObject (1)/Oak_01/oak_LOD0 |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| shrub_LOD0 | 435 | 13,210 | 5,746,350 | 435 | Quill/quillMainIslandShader |
| oak_LOD0 | 285 | 15,460 | 4,406,100 | 285 | Quill/quillMainIslandShader |
| building_02.001 | 11 | 286,989 | 3,156,879 | 11 | Quill/quillMainIslandShader |
| birch_LOD0 | 244 | 7,019 | 1,712,636 | 244 | Quill/quillMainIslandShader |
| cypress_LOD0 | 536 | 1,034 | 554,224 | 536 | Quill/quillMainIslandShader |
| flowerPink_LOD0 | 157 | 344 | 54,008 | 157 | Quill/quillMainIslandShader |
| Sphere | 18 | 768 | 13,824 | 14 | Custom/CrystalDropCut |
| Cube | 8 | 12 | 96 | 8 | Standard |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Quill/quillMainIslandShader | 1679 | 17,923,080 | 1 |
| FantasyCrystals/ShardShader | 3 | 71,026 | 1 |
| Unlit/Waterfall | 7 | 9,470 | 1 |
| Standard | 16 | 6,240 | 3 |
| Custom/CrystalDropCut | 15 | 5,628 | 1 |
| FantasyCrystals/SimpleTriNoiseVolumetric | 3 | 2,304 | 4 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Volumetric/traceWithWater | 7 | 656 | 1 |
| Custom/CrystalDropLine | 7 | 14 | 1 |
| Particles/Standard Unlit | 2 | 0 | 1 |
| NULL | 3 | 0 | 0 |
| Standard (Specular setup) | 1 | 0 | 1 |
| Unlit/ComeToMe2 | 2 | 0 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|
| Cloud |  | UsePlayerSettings | True | True | None |  | 1000 | -1 | Enviornment/Clouds/Cloud |

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| Fauna/BiomePaintPreySpawner/Particle System (1) | 10000 | 1000 | Billboard | 0 |  |  |  | Off | y |
| Fauna/Area Prey Spawner/Particle System | 10000 | 1000 | Billboard | 0 |  |  |  | Off | y |
| Activities/Package Delivery/Carryable/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| Activities/Retrival /Carryable/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| Activities/Race(TODO)/Carryable/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off |  |
| Activities/SpeedTrap (TODO)/Carryable/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off |  |
| Enviornment/Clouds/Cloud Push/PushableCloud | 3000 | 50 | Mesh | 96 | World |  |  | On | y |

Total particle systems: 7, sum maxParticles (active): 31,000

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/Valley Island | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| Slide | 89 | 125 | Update |
| EmitFromPoints | 11 | 11 | Update |
| LavaOfTheFloor | 8 | 8 | Update |
| CrystalCutter | 7 | 7 | Update |
| SeededCrystalCutter | 7 | 7 |  |
| ConnectWithMagicCurves | 7 | 7 | Update |
| MagicCurve.Curve | 7 | 7 | Update |
| CurvesOnCurve | 7 | 7 | Update |
| CurveMaterialController | 7 | 7 | Update |
| SetGatesOnCurve | 7 | 7 |  |
| CurveOptimizedRenderer | 7 | 7 |  |
| UnityEngine.ProBuilder.ProBuilderMesh | 7 | 7 |  |
| UnityEngine.ProBuilder.PolyShape | 7 | 7 |  |
| Waterfall | 7 | 7 | Update |
| ClickPlacer | 5 | 5 |  |
| Activity | 5 | 7 | Update |
| ActivityLeavingHelper | 5 | 5 |  |
| ShardShaderValues | 3 | 5 | Update |
| PreyWing | 3 | 3 | Update |
| ActivityStarted | 2 | 6 | Update |
| Normal.Realtime.RealtimeView | 2 | 4 |  |
| Normal.Realtime.RealtimeTransform | 2 | 4 | Update |
| Carryable | 2 | 4 |  |
| AddToTargetingCamera | 2 | 2 |  |
| WrenUtils.Scene | 1 | 1 |  |
| WrenSimulationController | 1 | 1 | Update |
| OceanRendererMonitor | 1 | 1 | Update |
| IslandController | 1 | 1 | Update |
| BiomeController | 1 | 1 | Update |
| QuestController | 1 | 1 |  |
| ScenePostSettings | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| Portal | 1 | 1 | Update LateUpdate |
| QuillFadeMaterialController | 1 | 1 | Update |
| PortalCollision | 1 | 1 |  |
| DoubleSideMeshCollision | 1 | 1 | Update |
| IslandCrystalCollection | 1 | 1 | Update |
| CrystalDrop | 1 | 1 | Update LateUpdate |
| CrystalCover | 1 | 1 |  |
| BiomeMusic | 1 | 1 | Update |
| Crest.OceanRenderer | 1 | 1 | LateUpdate |
| Crest.OceanDepthCache | 1 | 1 | Update |
| Crest.ShapeFFT | 1 | 3 | OnGUI |
| IslandData | 1 | 1 | Update |
| BiomePaintPreyManager | 1 | 1 | Update |
| PreyManager | 1 | 1 | Update |
| PreyController | 1 | 1 |  |
| PreyTail | 1 | 1 | Update |
| ManaPool | 1 | 1 | Update |
| ActivityArea | 1 | 7 | Update |

## Misc
- AudioSources: 43 (28 active, 25 playOnAwake)
- Canvases: 1
- Rigidbodies: 118, MeshColliders: 1703 (non-convex: 1696)
- Animators: 1 (cullingMode AlwaysAnimate: 1)
- PlayableDirectors: 1
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
