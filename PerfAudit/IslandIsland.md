# Perf audit: IslandIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/IslandIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 5660 |
| GameObjects inactive | 4594 |
| Renderers total / active | 4500 / 509 |
| Renderer types | MeshRenderer 4128, TrailRenderer 301, LineRenderer 64, ParticleSystemRenderer 7 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 2,144,347 |
| Tris: active, all LOD levels summed | 2,832,914 |
| Tris: inactive renderers (may turn on at runtime) | 12,885,376 |
| Material slots on active worst-case renderers (draw-call proxy) | 445 |
| ...of which shadow casting | 438 |
| ...of which NOT batching-static | 445 |
| Unique materials | 42 |
| Materials with GPU instancing on | 9 |
| Transparent material slots (queue>=2500) | 290 |
| Unique shaders | 31 |
| LODGroups | 739 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 5 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 1,787,716 | 1,927,380 | MeshRenderer | 0 | 1 | On |  | NewLayer2 | Islands/Island/Model | WholeIslandScene/Island Island/Lighthouse/isaac_lighthouse_01/BakedMesh/Root/GameObject/NewLayer2 |
| 37,608 | 23,942 | MeshRenderer | 0 | 1 | On |  | boat_02_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Platform (6)/FloatingBox (1)/boat_02/boat_02_LOD0 |
| 37,608 | 23,942 | MeshRenderer | 0 | 1 | On |  | boat_02_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Platform (6)/FloatingBox (1)/boat_02 (2)/boat_02_LOD0 |
| 37,608 | 23,942 | MeshRenderer | 0 | 1 | On |  | boat_02_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Platform (6)/FloatingBox (1)/boat_02 (1)/boat_02_LOD0 |
| 32,000 | 31,097 | MeshRenderer | -1 | 2 | On |  | 5 | Quill/quillMainIslandShader | WholeIslandScene/Island Island/Lighthouse/Shade (2)/5 |
| 31,612 | 17,462 | MeshRenderer | 0 | 1 | On |  | temple__ArchTop_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Platform (4)/FloatingBox (1)/temple__ArchTop/temple__ArchTop_LOD0 |
| 19,994 | 28,193 | MeshRenderer | 0 | 1 | On |  | BaseGate_LOD0 | Islands/Island/Model | WholeIslandScene/Ether Gate/BaseGate_LOD0 |
| 17,544 | 52,632 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_Explosion | WholeIslandScene/Tutorial Full/TargetManager/Hit Target (1)/Quad/Crysplosion |
| 17,544 | 52,632 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_Explosion | WholeIslandScene/Tutorial Full/TargetManager/Hit Target (2)/Quad/Crysplosion |
| 12,768 | 9,600 | MeshRenderer | -1 | 1 | On |  | Curve (1) (curve mesh) | Unlit/MagicThreads | WholeIslandScene/Curve (1) |
| 12,768 | 9,600 | MeshRenderer | -1 | 1 | On |  | Curve (2) (curve mesh) | Unlit/MagicThreads | WholeIslandScene/Curve (2) |
| 1,431 | 2,903 | MeshRenderer | -1 | 1 | On |  | shrub_LOD2 | NULL | WholeIslandScene/SceneGod/SceneStuff/BushPainter |
| 1,431 | 2,903 | MeshRenderer | -1 | 1 | On |  | shrub_LOD2 | NULL | WholeIslandScene/SceneGod/SceneStuff/vine Painter (1) |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector/bridge_01/bridge1_LOD0 |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector (3)/bridge_01/bridge1_LOD0 |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector (1)/bridge_01/bridge1_LOD0 |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector (2)/bridge_01/bridge1_LOD0 |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector (4)/bridge_01/bridge1_LOD0 |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector (5)/bridge_01/bridge1_LOD0 |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector (6)/bridge_01/bridge1_LOD0 |
| 1,303 | 1,893 | MeshRenderer | 0 | 1 | On |  | bridge1_LOD0 | Islands/Island/Model | WholeIslandScene/Floating City/Connector (7)/bridge_01/bridge1_LOD0 |
| 1,000 | 3,000 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_Explosion | WholeIslandScene/Tutorial Full/TargetManager/Hit Target (1)/Quad/Crysplosion (1) |
| 1,000 | 3,000 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_Explosion | WholeIslandScene/Tutorial Full/TargetManager/Hit Target (2)/Quad/Crysplosion (1) |
| 832 | 550 | MeshRenderer | -1 | 1 | On |  | Capsule | Standard | WholeIslandScene/Floating City/MediumBoat (1)/Hull/Capsule |
| 832 | 550 | MeshRenderer | -1 | 1 | On |  | Capsule | Standard | WholeIslandScene/Floating City/BoatAlignNormal (2)/Capsule |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 0/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 1/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 2/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 3/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 4/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 5/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 6/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | WholeIslandScene/SceneGod/SceneStuff/FlowerPainter1/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | WholeIslandScene/SceneGod/SceneStuff/BushPainter/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | WholeIslandScene/SceneGod/SceneStuff/vine Painter (1)/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Islands/Island/Model | WholeIslandScene/Floating City/ConnectionPoint (2) |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Islands/Island/Model | WholeIslandScene/Floating City/Platform (2)/FloatingBox (1)/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Islands/Island/Model | WholeIslandScene/Floating City/Platform (2)/FloatingBox (1)/Sphere (1) |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Islands/Island/Model | WholeIslandScene/Floating City/Platform (2)/FloatingBox (1)/Sphere (3) |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Islands/Island/Model | WholeIslandScene/Floating City/Platform (2)/FloatingBox (1)/Sphere (2) |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| Sphere | 58 | 768 | 44,544 | 58 | Custom/CrystalDropCut |
| platform_LOD0 | 39 | 594 | 23,166 | 39 | Islands/Island/Model |
| bridge1_LOD0 | 8 | 1,303 | 10,424 | 8 | Islands/Island/Model |
| CRYSTAL_606785 | 177 | 52 | 9,204 | 177 | FantasyCrystals/SimpleTriNoiseVolumetric |
| platform_LOD1 | 23 | 101 | 2,323 | 23 | Islands/Island/Model |
| platform_LOD2 | 23 | 52 | 1,196 | 23 | Islands/Island/Model |
| butterflyBody | 10 | 92 | 920 | 10 | Quill/quillTreeShader |
| Cube | 12 | 12 | 144 | 12 | Standard |
| Quad | 9 | 2 | 18 | 9 | Custom/CrystalDropLine |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Islands/Island/Model | 156 | 2,026,227 | 2 |
| FantasyCrystals/ShardShader_Explosion | 4 | 37,088 | 1 |
| Quill/quillMainIslandShader | 2 | 32,000 | 1 |
| Unlit/MagicThreads | 2 | 25,536 | 1 |
| Painterly/justOutline | 114 | 5,928 | 3 |
| Custom/CrystalDropCut | 15 | 5,628 | 1 |
| Standard | 10 | 4,164 | 6 |
| FantasyCrystals/SimpleTriNoiseVolumetric | 63 | 3,276 | 2 |
| NULL | 2 | 2,862 | 0 |
| Quill/quillTreeShader | 10 | 920 | 3 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Custom/CrystalDropLine | 7 | 14 | 1 |
| Unlit/RingShader | 2 | 4 | 1 |
| World/SparklesPickup | 57 | 0 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|
| SUN (1) | Directional | Realtime | Soft | 10 | 1 |  | WholeIslandScene/SUN (1) |
| SUN (2) | Directional | Realtime | Soft | 10 | 0.84 |  | WholeIslandScene/Island Island/SUN (2) |

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|
| tmp animation camera |  | UsePlayerSettings | True | True | None |  | 1000 | -1 | WholeIslandScene/Island Island/Quests/Grab Water Quest/Animations/LocalCameraAnimator/tmp animation camera |

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| WholeIslandScene/Island Island/Moments/DesertShard/Butterfly Spawner (1)/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off |  |
| WholeIslandScene/Island Island/Moments/DesertShard (1)/Butterfly Spawner (1)/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off |  |
| WholeIslandScene/Island Island/Quests/Grab Water Quest/Water Carrying/Spring/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Island Island/Quests/Grab Water Quest/Water Carrying/Spring (1)/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Island Island/Quests/Grab Water Quest/Water Carrying/OnWaterParticles | 300 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Island Island/Quests/Grab Water Quest/Water Carrying/WhileGathering | 300 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Island Island/Quests/Grab Water Quest/Water Carrying/WhileCarrying | 300 | 30 | Billboard | 0 |  |  |  | Off |  |

Total particle systems: 7, sum maxParticles (active): 0

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/Island Island | 4097 | 27.9 | 4269 | False | 4 | 4096 | 128 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| Shard | 63 | 77 | Update |
| IMMATERIA.Life | 28 | 48 |  |
| ShardGroup | 19 | 19 | Update |
| IMMATERIA.Body | 13 | 21 |  |
| CrystalCutter | 11 | 11 | Update |
| Butterfly | 10 | 235 |  |
| MagicCurve.Curve | 9 | 10 | Update |
| CurvesOnCurve | 9 | 9 | Update |
| CurveMaterialController | 9 | 10 | Update |
| SetGatesOnCurve | 9 | 9 |  |
| IMMATERIA.Simulation | 8 | 16 |  |
| IMMATERIA.Particles | 8 | 16 |  |
| KeepOnSurface | 8 | 8 | Update FixedUpdate |
| TransformAsConnection | 8 | 8 | Update |
| SeededCrystalCutter | 7 | 7 |  |
| ConnectWithMagicCurves | 7 | 7 | Update |
| CurveOptimizedRenderer | 7 | 7 |  |
| ShardShaderValues | 5 | 5 | Update |
| QuillFadeMaterialController | 4 | 5 | Update |
| IMMATERIA.TrailSim | 4 | 8 |  |
| IMMATERIA.TrailParticles | 4 | 8 |  |
| IMMATERIA.TrailRibbonTransfer | 4 | 8 |  |
| IMMATERIA.TrailRibbonVerts | 4 | 8 |  |
| IMMATERIA.TrailRibbonTris | 4 | 8 |  |
| IMMATERIA.TransferLifeForm | 4 | 8 |  |
| IMMATERIA.InstancedMeshVerts | 4 | 4 |  |
| IMMATERIA.InstancedMeshTris | 4 | 4 |  |
| TerrainPainter | 4 | 4 |  |
| PaintVerts | 4 | 4 |  |
| Crysplosion | 4 | 4 | Update |
| CrystalCluster | 4 | 4 |  |
| Crest.SphereWaterInteraction | 4 | 4 | LateUpdate |
| PlayCutScene | 3 | 10 | Update |
| IMMATERIA.BindFloat | 3 | 3 |  |
| BindEditorMouseInformation | 3 | 3 |  |
| IMMATERIA.InstancedMeshBinder | 3 | 3 |  |
| IMMATERIA.MeshVerts | 3 | 3 |  |
| IMMATERIA.MeshTris | 3 | 3 |  |
| IMMATERIA.Cycle | 2 | 3 |  |
| SetCountFromOtherParticles | 2 | 10 |  |
| IMMATERIA.BindForm | 2 | 10 |  |
| Target | 2 | 2 | Update |
| WrenUtils.Scene | 1 | 1 |  |
| WrenSimulationController | 1 | 1 | Update |
| SpawnBirdAtLocation | 1 | 1 | Update |
| OceanRendererMonitor | 1 | 1 | Update |
| IslandController | 1 | 1 | Update |
| BiomeController | 1 | 1 | Update |
| ScenePostSettings | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |

## Misc
- AudioSources: 15 (10 active, 10 playOnAwake)
- Canvases: 1
- Rigidbodies: 280, MeshColliders: 825 (non-convex: 758)
- Animators: 3 (cullingMode AlwaysAnimate: 3)
- PlayableDirectors: 11
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
