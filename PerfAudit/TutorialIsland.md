# Perf audit: TutorialIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/TutorialIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 4522 |
| GameObjects inactive | 4276 |
| Renderers total / active | 3509 / 131 |
| Renderer types | MeshRenderer 3282, TrailRenderer 200, LineRenderer 15, ParticleSystemRenderer 12 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 683,704 |
| Tris: active, all LOD levels summed | 716,579 |
| Tris: inactive renderers (may turn on at runtime) | 9,045,046 |
| Material slots on active worst-case renderers (draw-call proxy) | 66 |
| ...of which shadow casting | 60 |
| ...of which NOT batching-static | 66 |
| Unique materials | 46 |
| Materials with GPU instancing on | 7 |
| Transparent material slots (queue>=2500) | 123 |
| Unique shaders | 32 |
| LODGroups | 477 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 6 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 79,920 | 48,000 | MeshRenderer | -1 | 1 | On |  | Curve (curve mesh) | Unlit/MagicThreads | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/Curve |
| 33,500 | 100,500 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShaderFancy2 | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/BASE |
| 32,594 | 97,782 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/CenterCrystalExplosion_7 |
| 32,594 | 97,782 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/CenterCrystalExplosion_6 |
| 32,594 | 97,782 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/CenterCrystalExplosion_5 |
| 32,594 | 97,782 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/CenterCrystalExplosion_4 |
| 32,594 | 97,782 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/CenterCrystalExplosion_3 |
| 32,594 | 97,782 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/CenterCrystalExplosion_2 |
| 32,594 | 97,782 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/CenterCrystalExplosion _1 |
| 19,994 | 28,193 | MeshRenderer | 0 | 1 | On |  | BaseGate_LOD0 | Quill/TriplanarTextureFade | TutorialIsland/Tutorial Island/GATE/BaseGate_LOD0 |
| 19,350 | 58,050 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_4254991 | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (1)/Hit Target (1)/Crysplosion RING (1) |
| 19,350 | 58,050 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_4254991 | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (2)/Hit Target (1)/Crysplosion RING (1) |
| 19,350 | 58,050 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_4254991 | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (3)/Hit Target (1)/Crysplosion RING (1) |
| 19,350 | 58,050 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_4254991 | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (4)/Hit Target (1)/Crysplosion RING (1) |
| 19,350 | 58,050 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_4254991 | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (5)/Hit Target (1)/Crysplosion RING (1) |
| 19,350 | 58,050 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_4254991 | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (6)/Hit Target (1)/Crysplosion RING (1) |
| 19,350 | 58,050 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_4254991 | FantasyCrystals/ShardShader_NoCenter | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (7)/Hit Target (1)/Crysplosion RING (1) |
| 17,544 | 52,632 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_Explosion | TutorialIsland/Tutorial Full/TargetManager/Hit Target (1)/Quad/Crysplosion |
| 17,544 | 52,632 | MeshRenderer | -1 | 1 | On |  |  | FantasyCrystals/ShardShader_Explosion | TutorialIsland/Tutorial Full/TargetManager/Hit Target (2)/Quad/Crysplosion |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (1)/Ring/lil Y (1)/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (1)/Ring/lil Y (1)/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (1)/Ring/lil Y (1)/HalfColumn_01 (2)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (2)/Ring (1)/lil Y/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (2)/Ring (1)/lil Y/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (2)/Ring (1)/lil Y/HalfColumn_01 (2)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (3)/Ring (2)/lil Y (1)/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (3)/Ring (2)/lil Y (1)/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (3)/Ring (2)/lil Y (1)/HalfColumn_01 (2)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (4)/Ring (3)/lil Y (2)/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (4)/Ring (3)/lil Y (2)/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (4)/Ring (3)/lil Y (2)/HalfColumn_01 (2)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (5)/Ring (4)/lil Y (1)/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (5)/Ring (4)/lil Y (1)/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (5)/Ring (4)/lil Y (1)/HalfColumn_01 (2)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (6)/Ring (5)/lil Y (1)/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (6)/Ring (5)/lil Y (1)/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (6)/Ring (5)/lil Y (1)/HalfColumn_01 (2)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (7)/Ring (5)/lil Y (1)/HalfColumn_01 (1)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (7)/Ring (5)/lil Y (1)/HalfColumn_01 (3)/halfColumn_LOD0 |
| 6,302 | 4,937 | MeshRenderer | 0 | 1 | On |  | halfColumn_LOD0 | Islands/Tutorial/TutorialIslandModel | TutorialIsland/Tutorial Island/Collection for ping tutorial/Hit Shard Center (7)/Ring (5)/lil Y (1)/HalfColumn_01 (2)/halfColumn_LOD0 |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| halfColumn_LOD0 | 21 | 6,302 | 132,342 | 21 | Islands/Tutorial/TutorialIslandModel |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| FantasyCrystals/ShardShader_NoCenter | 19 | 379,668 | 1 |
| Islands/Tutorial/TutorialIslandModel | 21 | 132,342 | 1 |
| Unlit/MagicThreads | 1 | 79,920 | 1 |
| FantasyCrystals/ShardShader_Explosion | 4 | 37,088 | 1 |
| FantasyCrystals/ShaderFancy2 | 2 | 33,506 | 1 |
| Quill/TriplanarTextureFade | 1 | 19,994 | 1 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Standard | 1 | 480 | 6 |
| Unlit/RingShader | 3 | 6 | 1 |
| TextMeshPro/Distance Field | 4 | 0 | 1 |
| World/SparklesForever | 7 | 0 | 1 |
| Unlit/ComeToMe2 | 2 | 0 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|
| tmp animation camera |  | UsePlayerSettings | True | True | None |  | 1000 | -1 | TutorialIsland/Tutorial Island/Quests/Grab Water Quest/Animations/LocalCameraAnimator/tmp animation camera |

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| TutorialIsland/Tutorial Island/Collection for ping tutorial/ConnectionsToCenter/Fountain | 10000 | 111 | Billboard | 0 |  |  | y | Off | y |
| TutorialIsland/Tutorial Island/Moments/DesertShard/Butterfly Spawner (1)/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off |  |
| TutorialIsland/Tutorial Island/Moments/DesertShard (1)/Butterfly Spawner (1)/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off |  |
| TutorialIsland/Tutorial Island/Collection for ping tutorial/Holy Crystal/FireBall Active | 4000 | 0 | Billboard | 0 |  |  |  | Off |  |
| TutorialIsland/Tutorial Island/Collection for ping tutorial/Holy Crystal/FireBall Passive | 4000 | 0 | Billboard | 0 |  |  |  | Off |  |
| TutorialIsland/Tutorial Full/clouds | 3000 | 715.6 | Mesh | 96 |  |  |  | Off |  |
| TutorialIsland/Tutorial Full/WindCircleBorder (1)/Particle System | 1000 | 100 | Mesh | 112 |  |  |  | Off |  |
| TutorialIsland/Tutorial Island/Quests/Grab Water Quest/Water Carrying/Spring/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off |  |
| TutorialIsland/Tutorial Island/Quests/Grab Water Quest/Water Carrying/Spring (1)/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off |  |
| TutorialIsland/Tutorial Island/Quests/Grab Water Quest/Water Carrying/OnWaterParticles | 300 | 30 | Billboard | 0 |  |  |  | Off |  |
| TutorialIsland/Tutorial Island/Quests/Grab Water Quest/Water Carrying/WhileGathering | 300 | 30 | Billboard | 0 |  |  |  | Off |  |
| TutorialIsland/Tutorial Island/Quests/Grab Water Quest/Water Carrying/WhileCarrying | 300 | 30 | Billboard | 0 |  |  |  | Off |  |

Total particle systems: 12, sum maxParticles (active): 10,000

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| TutorialIsland/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| TutorialIsland/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| TutorialIsland/Tutorial Island | 4097 | 24 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| ShardShaderValues | 25 | 728 | Update |
| CrystalCluster | 24 | 40 |  |
| CrystalCutter | 24 | 726 | Update |
| Crysplosion | 23 | 29 | Update |
| Target | 14 | 17 | Update |
| CinematicCamera | 7 | 9 |  |
| Shard | 7 | 23 | Update |
| SetColorOfChildrenRenderers | 7 | 7 |  |
| PlayCutScene | 4 | 10 | Update |
| TMPro.TextMeshPro | 4 | 26 |  |
| ChangeSkyboxFade | 2 | 2 | Update |
| WrenUtils.Scene | 1 | 1 |  |
| WrenSimulationController | 1 | 1 | Update |
| SpawnBirdAtLocation | 1 | 1 | Update |
| OceanRendererMonitor | 1 | 1 | Update |
| IslandController | 1 | 1 | Update |
| BiomeController | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| QuestController | 1 | 1 |  |
| ScenePostSettings | 1 | 1 | Update |
| TutorialIslandTutorialStateManager | 1 | 1 | Update |
| TargetManager | 1 | 2 | Update |
| PingTutorial | 1 | 1 |  |
| CarryTutorial | 1 | 1 |  |
| TakeOffTutorial | 1 | 1 |  |
| FlyingTutorial | 1 | 1 | Update |
| TutorialTakeoffCard | 1 | 1 | Update |
| AudioLoopChunk | 1 | 1 | Update |
| Grid | 1 | 1 | LateUpdate |
| IslandData | 1 | 1 | Update |
| Portal | 1 | 3 | Update LateUpdate |
| QuillFadeMaterialController | 1 | 3 | Update |
| OnCrystalDroppedAtPortal | 1 | 1 | Update |
| PortalCollision | 1 | 3 |  |
| ColorManagerForCenterConnection | 1 | 1 | Update |
| ConnectToCenter | 1 | 1 | Update |
| MagicCurve.Curve | 1 | 3 | Update |
| CurvesOnCurve | 1 | 1 | Update |
| CurveMaterialController | 1 | 3 | Update |
| SetGatesOnCurve | 1 | 1 |  |
| UnityEngine.UI.CanvasScaler | 0 | 2 |  |
| UnityEngine.UI.Image | 0 | 222 |  |
| TMPro.TextMeshProUGUI | 0 | 33 |  |
| UnityEngine.UI.Mask | 0 | 5 |  |
| UnityEngine.UI.RawImage | 0 | 11 |  |
| UnityEngine.UI.AspectRatioFitter | 0 | 8 | Update |
| UnityEngine.UI.Outline | 0 | 28 |  |
| UnityEngine.UI.Shadow | 0 | 1 |  |
| TutorialCardTrigger | 0 | 3 | Update |
| WindCircle | 0 | 1 | Update |

## Misc
- AudioSources: 7 (2 active, 2 playOnAwake)
- Canvases: 2
- Rigidbodies: 170, MeshColliders: 565 (non-convex: 497)
- Animators: 4 (cullingMode AlwaysAnimate: 4)
- PlayableDirectors: 11
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Terrain/mainIslandSkybox1
- Lightmaps: 0
