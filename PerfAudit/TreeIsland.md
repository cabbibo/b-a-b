# Perf audit: TreeIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/TreeIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 2497 |
| GameObjects inactive | 229 |
| Renderers total / active | 1786 / 1663 |
| Renderer types | MeshRenderer 1767, TrailRenderer 11, ParticleSystemRenderer 5, LineRenderer 3 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 5,826,572 |
| Tris: active, all LOD levels summed | 7,380,703 |
| Tris: inactive renderers (may turn on at runtime) | 4,860,509 |
| Material slots on active worst-case renderers (draw-call proxy) | 547 |
| ...of which shadow casting | 540 |
| ...of which NOT batching-static | 547 |
| Unique materials | 20 |
| Materials with GPU instancing on | 5 |
| Transparent material slots (queue>=2500) | 21 |
| Unique shaders | 16 |
| LODGroups | 530 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 4 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 465,114 | 347,001 | MeshRenderer | 0 | 1 | On |  | ChurchMain_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Church/ChurchMain/ChurchMain_LOD0 |
| 342,154 | 266,916 | MeshRenderer | 0 | 1 | On |  | ChurchTower_03_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Church/ChurchTower_03/ChurchTower_03_LOD0 |
| 213,196 | 159,662 | MeshRenderer | 0 | 1 | On |  | ChurchTower_04_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Church/ChurchTower_04/ChurchTower_04_LOD0 |
| 163,162 | 130,759 | MeshRenderer | 0 | 1 | On |  | ChurchTower_02_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Church/ChurchTower_02/ChurchTower_02_LOD0 |
| 137,030 | 110,177 | MeshRenderer | 0 | 1 | On |  | ChurchTree_05_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea05/ChurchTree_05/ChurchTree_05_LOD0 |
| 132,060 | 97,165 | MeshRenderer | 0 | 1 | On |  | ChurchCoveredBridge_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Church/ChurchCoveredBridge/ChurchCoveredBridge_LOD0 |
| 120,988 | 101,264 | MeshRenderer | 0 | 1 | On |  | Leaves.008_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.008/Leaves.008_LOD0 |
| 116,692 | 92,045 | MeshRenderer | 0 | 1 | On |  | ChurchTree_07_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea07/ChurchTree_07/ChurchTree_07_LOD0 |
| 114,844 | 93,333 | MeshRenderer | 0 | 1 | On |  | ChurchTree_06_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea06/ChurchTree_06/ChurchTree_06_LOD0 |
| 108,648 | 102,067 | MeshRenderer | 0 | 1 | On |  | Leaves.001_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.001/Leaves.001_LOD0 |
| 108,642 | 90,612 | MeshRenderer | 0 | 1 | On |  | ChurchTree_02_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/ChurchTree_02/ChurchTree_02_LOD0 |
| 107,376 | 88,664 | MeshRenderer | 0 | 1 | On |  | ChurchTree_04_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/ChurchTree_04/ChurchTree_04_LOD0 |
| 107,042 | 96,331 | MeshRenderer | 0 | 1 | On |  | ChurchTower_01_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Church/ChurchTower_01/ChurchTower_01_LOD0 |
| 105,348 | 88,501 | MeshRenderer | 0 | 1 | On |  | Leaves.020_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.020/Leaves.020_LOD0 |
| 99,752 | 94,263 | MeshRenderer | 0 | 1 | On |  | Leaves.007_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.007/Leaves.007_LOD0 |
| 97,196 | 81,652 | MeshRenderer | 0 | 1 | On |  | ChurchTree_03_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/ChurchTree_03/ChurchTree_03_LOD0 |
| 87,804 | 72,313 | MeshRenderer | 0 | 1 | On |  | Leaves.005_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.005/Leaves.005_LOD0 |
| 84,271 | 70,459 | MeshRenderer | 0 | 1 | On |  | Leaves.006_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.006/Leaves.006_LOD0 |
| 83,656 | 59,838 | MeshRenderer | 0 | 1 | On |  | Leaves.002_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.002/Leaves.002_LOD0 |
| 72,924 | 54,517 | MeshRenderer | 0 | 1 | On |  | Leaves.003_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.003/Leaves.003_LOD0 |
| 71,294 | 51,881 | MeshRenderer | 0 | 1 | On |  | NestHome_04_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestHome_04/NestHome_04_LOD0 |
| 68,868 | 50,664 | MeshRenderer | 0 | 1 | On |  | NestHome_05_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestHome_05/NestHome_05_LOD0 |
| 68,652 | 53,875 | MeshRenderer | 0 | 1 | On |  | Leaves.009_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.009/Leaves.009_LOD0 |
| 66,492 | 45,442 | MeshRenderer | 0 | 1 | On |  | NestHome_02_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestHome_02/NestHome_02_LOD0 |
| 62,454 | 44,223 | MeshRenderer | 0 | 1 | On |  | NestHome_01_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestHome_01/NestHome_01_LOD0 |
| 55,452 | 35,227 | MeshRenderer | 0 | 1 | On |  | Man_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Man/Man_LOD0 |
| 52,800 | 39,548 | MeshRenderer | 0 | 1 | On |  | Leaves.004_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Leaves/Leaves.004/Leaves.004_LOD0 |
| 49,344 | 45,802 | MeshRenderer | 0 | 1 | On |  | oaktree_08_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea06/oaktree_08/oaktree_08_LOD0 |
| 49,344 | 45,802 | MeshRenderer | 0 | 1 | On |  | oaktree_08_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea06/oaktree_08 (4)/oaktree_08_LOD0 |
| 49,344 | 45,802 | MeshRenderer | 0 | 1 | On |  | oaktree_08_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea06/oaktree_08 (1)/oaktree_08_LOD0 |
| 49,344 | 45,802 | MeshRenderer | 0 | 1 | On |  | oaktree_08_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea06/oaktree_08 (2)/oaktree_08_LOD0 |
| 49,344 | 45,802 | MeshRenderer | 0 | 1 | On |  | oaktree_08_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea06/oaktree_08 (3)/oaktree_08_LOD0 |
| 47,356 | 35,716 | MeshRenderer | 0 | 1 | On |  | NestHome_07_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestHome_07/NestHome_07_LOD0 |
| 44,222 | 35,997 | MeshRenderer | 0 | 1 | On |  | scrub_02_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea05/scrub_02/scrub_02_LOD0 |
| 40,200 | 26,846 | MeshRenderer | 0 | 1 | On |  | NestBridge_03_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestBridge_03/NestBridge_03_LOD0 |
| 38,968 | 31,828 | MeshRenderer | 0 | 1 | On |  | scrub_03_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea05/scrub_03/scrub_03_LOD0 |
| 38,968 | 31,828 | MeshRenderer | -1 | 1 | On |  | scrub_03_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/ChurchTreeArea05/scrub_03/scrub_03_LOD0 (1) |
| 38,072 | 25,405 | MeshRenderer | 0 | 1 | On |  | NestBridge_02_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestBridge_02/NestBridge_02_LOD0 |
| 37,916 | 27,680 | MeshRenderer | 0 | 1 | On |  | NestHome_03_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Nest/NestHome_03/NestHome_03_LOD0 |
| 36,594 | 31,194 | MeshRenderer | 0 | 1 | On |  | Trunk_02_LOD0 | Islands/Forest/Model | WholeIslandScene/Tree Island/Objects/Main/Trunk/Trunk_02/Trunk_02_LOD0 |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| grass_02_LOD0 | 450 | 2,838 | 1,277,100 | 450 | Islands/Forest/Model |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Islands/Forest/Model | 522 | 5,800,224 | 1 |
| FantasyCrystals/ShardShader | 1 | 19,994 | 1 |
| Custom/CrystalDropCut | 15 | 5,628 | 1 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Custom/CrystalDropLine | 7 | 14 | 1 |
| Standard | 1 | 12 | 3 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|
| tmp animation camera |  | UsePlayerSettings | True | True | None |  | 1000 | -1 | WholeIslandScene/Tree Island/Quests/Grab Water Quest/Animations/LocalCameraAnimator/tmp animation camera |

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| WholeIslandScene/Tree Island/Quests/Grab Water Quest/Water Carrying/Spring/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Tree Island/Quests/Grab Water Quest/Water Carrying/Spring (1)/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Tree Island/Quests/Grab Water Quest/Water Carrying/OnWaterParticles | 300 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Tree Island/Quests/Grab Water Quest/Water Carrying/WhileGathering | 300 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Tree Island/Quests/Grab Water Quest/Water Carrying/WhileCarrying | 300 | 30 | Billboard | 0 |  |  |  | Off |  |

Total particle systems: 5, sum maxParticles (active): 0

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/Tree Island | 4097 | 13.4 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | On | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| Crest.Spline.SplinePoint | 25 | 25 |  |
| Crest.SplinePointData | 25 | 25 |  |
| Crest.SplinePointDataFlow | 25 | 25 |  |
| Crest.SplinePointDataWaves | 25 | 25 |  |
| CrystalCutter | 7 | 7 | Update |
| SeededCrystalCutter | 7 | 7 |  |
| ConnectWithMagicCurves | 7 | 7 | Update |
| MagicCurve.Curve | 7 | 7 | Update |
| CurvesOnCurve | 7 | 7 | Update |
| CurveMaterialController | 7 | 7 | Update |
| SetGatesOnCurve | 7 | 7 |  |
| CurveOptimizedRenderer | 7 | 7 |  |
| Crest.ShapeFFT | 3 | 4 | OnGUI |
| Crest.OceanDepthCache | 2 | 2 | Update |
| Crest.Spline.Spline | 2 | 2 |  |
| Crest.RegisterHeightInput | 2 | 2 | Update LateUpdate |
| Crest.RegisterFlowInput | 2 | 2 | Update LateUpdate |
| WrenUtils.Scene | 1 | 1 |  |
| WrenSimulationController | 1 | 1 | Update |
| SpawnBirdAtLocation | 1 | 1 | Update |
| OceanRendererMonitor | 1 | 1 | Update |
| IslandController | 1 | 1 | Update |
| BiomeController | 1 | 1 | Update |
| QuestController | 1 | 1 |  |
| SceneWrenCanDo | 1 | 1 | Update |
| ScenePostSettings | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| Portal | 1 | 1 | Update LateUpdate |
| QuillFadeMaterialController | 1 | 1 | Update |
| ShardShaderValues | 1 | 1 | Update |
| PortalCollision | 1 | 1 |  |
| DoubleSideMeshCollision | 1 | 1 | Update |
| IslandCrystalCollection | 1 | 1 | Update |
| CrystalDrop | 1 | 1 | Update LateUpdate |
| CrystalCover | 1 | 1 |  |
| Crest.OceanRenderer | 1 | 2 | LateUpdate |
| IslandData | 1 | 1 | Update |
| SetHeightsOntoTerrainFromGameObjects | 1 | 1 |  |
| ClickPlacer | 1 | 1 |  |
| UnityEngine.Splines.SplineContainer | 1 | 1 |  |
| AbilityTutorial | 1 | 1 |  |
| IslandTutorialStateManager | 1 | 1 |  |
| LerpOnCurveAmount | 0 | 7 | Update |
| IMMATERIA.God | 0 | 1 | LateUpdate |
| AudioListenerTexture | 0 | 1 | LateUpdate |
| IMMATERIA.Data | 0 | 1 |  |
| IMMATERIA.Simulation | 0 | 8 |  |
| IMMATERIA.Particles | 0 | 8 |  |
| IMMATERIA.Life | 0 | 28 |  |
| IMMATERIA.BindAllData | 0 | 1 |  |

## Misc
- AudioSources: 8 (8 active, 8 playOnAwake)
- Canvases: 1
- Rigidbodies: 11, MeshColliders: 85 (non-convex: 85)
- Animators: 1 (cullingMode AlwaysAnimate: 1)
- PlayableDirectors: 4
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
