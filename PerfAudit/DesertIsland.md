# Perf audit: DesertIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/DesertIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 368 |
| GameObjects inactive | 179 |
| Renderers total / active | 195 / 121 |
| Renderer types | MeshRenderer 175, TrailRenderer 11, ParticleSystemRenderer 7, LineRenderer 2 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 2,326,488 |
| Tris: active, all LOD levels summed | 2,718,015 |
| Tris: inactive renderers (may turn on at runtime) | 531,859 |
| Material slots on active worst-case renderers (draw-call proxy) | 55 |
| ...of which shadow casting | 42 |
| ...of which NOT batching-static | 55 |
| Unique materials | 22 |
| Materials with GPU instancing on | 7 |
| Transparent material slots (queue>=2500) | 13 |
| Unique shaders | 17 |
| LODGroups | 22 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 3 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 1,162,018 | 916,536 | MeshRenderer | 0 | 1 | On |  | shipcoral_LOD0 | Islands/Desert/Model | DesertIsland/Desert Island/Models/shipcoral.001/shipcoral_LOD0 |
| 401,440 | 292,014 | MeshRenderer | 0 | 1 | On |  | whale_LOD0 | Islands/Desert/Model | DesertIsland/Desert Island/Models/whale/whale_LOD0 |
| 85,744 | 60,954 | MeshRenderer | 0 | 1 | On |  | shipsupportrock_02_LOD0 | Islands/Desert/Model | DesertIsland/Desert Island/Models/Main/shipsupportrock_02.001/shipsupportrock_02_LOD0 |
| 71,294 | 51,881 | MeshRenderer | 0 | 1 | On |  | NestHome_04_LOD0 | Islands/Forest/Model | NestHome_04/NestHome_04_LOD0 |
| 68,868 | 50,664 | MeshRenderer | 0 | 1 | On |  | NestHome_05_LOD0 | Islands/Forest/Model | NestHome_05/NestHome_05_LOD0 |
| 66,492 | 45,442 | MeshRenderer | 0 | 1 | On |  | NestHome_02_LOD0 | Islands/Forest/Model | NestHome_02/NestHome_02_LOD0 |
| 63,002 | 49,278 | MeshRenderer | 0 | 1 | On |  | shipsupportrock_01_LOD0 | Islands/Desert/Model | DesertIsland/Desert Island/Models/Main/shipsupportrock_01/shipsupportrock_01_LOD0 |
| 63,002 | 49,278 | MeshRenderer | 0 | 1 | On |  | shipsupportrock_01_LOD0 | Islands/Desert/Model | DesertIsland/Desert Island/Models/Main/shipsupportrock_01 (1)/shipsupportrock_01_LOD0 |
| 62,454 | 44,223 | MeshRenderer | 0 | 1 | On |  | NestHome_01_LOD0 | Islands/Forest/Model | NestHome_01/NestHome_01_LOD0 |
| 47,356 | 35,716 | MeshRenderer | 0 | 1 | On |  | NestHome_07_LOD0 | Islands/Forest/Model | NestHome_07/NestHome_07_LOD0 |
| 37,916 | 27,680 | MeshRenderer | 0 | 1 | On |  | NestHome_03_LOD0 | Islands/Forest/Model | NestHome_03/NestHome_03_LOD0 |
| 36,532 | 24,708 | MeshRenderer | 0 | 1 | On |  | NestHome_06_LOD0 | Islands/Forest/Model | NestHome_06/NestHome_06_LOD0 |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | FantasyCrystals/ShardShader | CrystalCollection/CrystalBlue (2)/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | FantasyCrystals/ShardShader | CrystalCollection/CrystalBlue (1)/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | FantasyCrystals/ShardShader | CrystalCollection/CrystalBlue/Central Crystal (1) |
| 19,994 | 28,193 | MeshRenderer | 0 | 1 | On |  | BaseGate_LOD0 | Islands/Island/Model | DesertIsland/Desert Island/Ether Gate/BaseGate_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (8)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (2)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (4)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (5)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (6)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Quill/quillMainIslandShader | CrystalCollection/HalfColumn_01 (7)/halfColumn_LOD0 |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 0/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 1/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 2/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 3/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 4/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 5/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 6/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | Sphere |
| 700 | 400 | MeshRenderer | 0 | 1 | On |  | MainGateClosedFlatMesh | AcrossUniverse/PortalShader | DesertIsland/Desert Island/Ether Gate/BaseGate_Portal |
| 36 | 108 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 0 |
| 36 | 108 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 1 |
| 36 | 108 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 6 |
| 32 | 96 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 4 |
| 32 | 96 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 5 |
| 28 | 84 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | DesertIsland/Desert Island/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 3 |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| halfColumn_LOD0 | 9 | 6,302 | 56,718 | 9 | Quill/quillMainIslandShader |
| Sphere | 8 | 768 | 6,144 | 8 | Custom/CrystalDropCut |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Islands/Desert/Model | 5 | 1,775,206 | 1 |
| Islands/Forest/Model | 7 | 390,912 | 1 |
| FantasyCrystals/ShardShader | 3 | 76,548 | 1 |
| Quill/quillMainIslandShader | 9 | 56,718 | 1 |
| Islands/Island/Model | 1 | 19,994 | 1 |
| Custom/CrystalDropCut | 15 | 5,628 | 1 |
| Standard | 1 | 768 | 4 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Custom/CrystalDropLine | 7 | 14 | 1 |
| Unlit/ComeToMe2 | 6 | 0 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| CrystalCollection/CrystalBlue (2)/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| CrystalCollection/CrystalBlue (1)/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| CrystalCollection/CrystalBlue/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| CrystalCollection/Updraft | 1000 | 30 | Billboard | 0 |  |  | y | Off |  |
| CrystalCollection/CrystalCollector/CollectSystem | 1000 | 1000 | Billboard | 0 |  |  |  | Off | y |
| CrystalCollection/CrystalCollector/DropSystem | 1000 | 1000 | Billboard | 0 |  |  |  | Off | y |
| CrystalCollection/CrystalCollector/IndicatorSystem | 1000 | 300 | Billboard | 0 |  |  |  | Off | y |

Total particle systems: 7, sum maxParticles (active): 15,000

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| DesertIsland/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| DesertIsland/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| DesertIsland/Desert Island | 513 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| CrystalCutter | 7 | 7 | Update |
| SeededCrystalCutter | 7 | 7 |  |
| ConnectWithMagicCurves | 7 | 7 | Update |
| MagicCurve.Curve | 7 | 7 | Update |
| CurvesOnCurve | 7 | 7 | Update |
| CurveMaterialController | 7 | 7 | Update |
| SetGatesOnCurve | 7 | 7 |  |
| CurveOptimizedRenderer | 7 | 7 |  |
| Normal.Realtime.RealtimeView | 3 | 3 |  |
| Normal.Realtime.RealtimeTransform | 3 | 3 | Update |
| Carryable | 3 | 3 |  |
| CrystalCollectable | 3 | 3 | Update LateUpdate |
| ShardShaderValues | 3 | 3 | Update |
| WrenUtils.Scene | 1 | 1 |  |
| WrenSimulationController | 1 | 1 | Update |
| SpawnBirdAtLocation | 1 | 1 | Update |
| OceanRendererMonitor | 1 | 1 | Update |
| IslandController | 1 | 1 | Update |
| BiomeController | 1 | 1 | Update |
| QuestController | 1 | 1 |  |
| ScenePostSettings | 1 | 1 | Update |
| SceneWrenCanDo | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| Crest.OceanRenderer | 1 | 2 | LateUpdate |
| Crest.OceanDepthCache | 1 | 2 | Update |
| Crest.ShapeFFT | 1 | 4 | OnGUI |
| IslandData | 1 | 1 | Update |
| SetHeightsOntoTerrainFromGameObjects | 1 | 1 |  |
| Portal | 1 | 1 | Update LateUpdate |
| QuillFadeMaterialController | 1 | 1 | Update |
| PortalCollision | 1 | 1 |  |
| IslandCrystalCollection | 1 | 1 | Update |
| CrystalDrop | 1 | 1 | Update LateUpdate |
| CrystalCover | 1 | 1 |  |
| AbilityTutorial | 1 | 1 |  |
| IslandTutorialStateManager | 1 | 1 |  |
| CrystalCollector | 1 | 1 | Update |
| IMMATERIA.God | 0 | 1 | LateUpdate |
| AudioListenerTexture | 0 | 1 | LateUpdate |
| IMMATERIA.Data | 0 | 1 |  |
| IMMATERIA.Simulation | 0 | 8 |  |
| IMMATERIA.Particles | 0 | 8 |  |
| IMMATERIA.Life | 0 | 28 |  |
| IMMATERIA.BindAllData | 0 | 1 |  |
| IMMATERIA.TrailSim | 0 | 4 |  |
| IMMATERIA.TrailParticles | 0 | 4 |  |
| IMMATERIA.BindFloat | 0 | 3 |  |
| IMMATERIA.TrailRibbonTransfer | 0 | 4 |  |
| IMMATERIA.Body | 0 | 13 |  |
| IMMATERIA.TrailRibbonVerts | 0 | 4 |  |

## Misc
- AudioSources: 11 (8 active, 8 playOnAwake)
- Canvases: 1
- Rigidbodies: 14, MeshColliders: 26 (non-convex: 26)
- Animators: 1 (cullingMode AlwaysAnimate: 1)
- PlayableDirectors: 0
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
