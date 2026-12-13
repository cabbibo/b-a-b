# Perf audit: TheEther

Path: `Assets/Scenes/FINAL_SCENES/TheEther.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 2858 |
| GameObjects inactive | 1826 |
| Renderers total / active | 2022 / 582 |
| Renderer types | MeshRenderer 1935, ParticleSystemRenderer 30, TrailRenderer 25, LineRenderer 19, SpriteRenderer 13 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 2,597,214 |
| Tris: active, all LOD levels summed | 3,299,804 |
| Tris: inactive renderers (may turn on at runtime) | 18,012,228 |
| Material slots on active worst-case renderers (draw-call proxy) | 276 |
| ...of which shadow casting | 180 |
| ...of which NOT batching-static | 276 |
| Unique materials | 105 |
| Materials with GPU instancing on | 6 |
| Transparent material slots (queue>=2500) | 368 |
| Unique shaders | 45 |
| LODGroups | 240 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 21 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 333,748 | 290,173 | MeshRenderer | 0 | 1 | On |  | gate_005_0000.001_LOD0 | Quill/TriplanarUVFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/blue/ISLAND PORTAL/gate_005_0000.001/gate_005_0000.001_LOD0 |
| 268,044 | 317,207 | MeshRenderer | -1 | 1 | On |  | envrocks_00_0000 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/envrocks_00_0000 |
| 222,654 | 228,458 | MeshRenderer | -1 | 1 | On |  | center_00_0000 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/Center Platform |
| 115,474 | 135,129 | MeshRenderer | 0 | 1 | On |  | rocks_006_0000.001_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/yellow/rocks_006_0000/rocks_006/rocks_006_0000.001_LOD0 |
| 90,042 | 103,507 | MeshRenderer | 0 | 1 | On |  | gate_003_0000.001_LOD0 | Quill/TriplanarUVFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/MAGENTA/VALLEY PORTAL/gate_003/gate_003_0000.001_LOD0 |
| 87,899 | 101,302 | MeshRenderer | 0 | 1 | On |  | gate_01_0000.001_LOD0 | Quill/TriplanarUVFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/INDIGO/CAVE PORTAL/gate_001/gate_01_0000.001_LOD0 |
| 85,275 | 97,975 | MeshRenderer | 0 | 1 | On |  | gate_002_0000.001_LOD0 | Quill/TriplanarUVFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/Orange/CANYON PORTAL/gate_002/gate_002_0000.001_LOD0 |
| 82,117 | 98,791 | MeshRenderer | -1 | 1 | On |  | lighthouseTip | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Blue/lighthouseIsland2/lighthouseTip |
| 79,450 | 101,811 | MeshRenderer | 0 | 1 | On |  | rocks_002_0000.001_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/Orange/rocks_002_0000/rocks_002/rocks_002_0000.001_LOD0 |
| 79,440 | 82,371 | MeshRenderer | 0 | 1 | On |  | gate_006_0000.001_LOD0 | Quill/TriplanarUVFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/yellow/DESERT PORTAL/gate_006/gate_006_0000.001_LOD0 |
| 70,686 | 82,334 | MeshRenderer | 0 | 1 | On |  | rocks_007_0000.001_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/green/rocks_007_0000/rocks_007/rocks_007_0000.001_LOD0 |
| 69,778 | 79,661 | MeshRenderer | 0 | 1 | On |  | gate_007_0000.001_LOD0 | Quill/TriplanarUVFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/green/FOREST PORTAL/gate_007_0000.001/gate_007_0000.001_LOD0 |
| 67,573 | 86,540 | MeshRenderer | 0 | 1 | On |  | rocks_004_0000.001_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/red/rocks_004_0000/rocks_004/rocks_004_0000.001_LOD0 |
| 63,993 | 81,801 | MeshRenderer | 0 | 1 | On |  | rocks_001_0000.001_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/INDIGO/rocks_001_0000/rocks_001/rocks_001_0000.001_LOD0 |
| 63,821 | 73,700 | MeshRenderer | 0 | 1 | On |  | gate_004_0000.001_LOD0 | Quill/TriplanarUVFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/red/MOUNTAIN PORTAL/gate_004/gate_004_0000.001_LOD0 |
| 45,780 | 59,046 | MeshRenderer | 0 | 1 | On |  | rocks_003_0000.001_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/MAGENTA/rocks_003_0000/rocks_003/rocks_003_0000.001_LOD0 |
| 42,525 | 54,506 | MeshRenderer | 0 | 1 | On |  | rocks_005_0000.001_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/blue/rocks_005_0000/rocks_005/rocks_005_0000.001_LOD0 |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Red/CrystalRed/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | FantasyCrystals/ShardShader | TheEther/Individual Color Sections/Orange/CrystalOrange/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Yellow/CrystalYellow/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Green/CrystalGreen/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Blue/CrystalBlue/Central Crystal (1) |
| 25,516 | 76,548 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_1351665 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Violet/CrystalViolet/Central Crystal (1) |
| 21,000 | 20,077 | MeshRenderer | -1 | 1 | Off |  | indigopath_center_0000 | Quill/TriplanarLava | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/INDIGO/indigopath_center_0000 |
| 19,994 | 28,193 | MeshRenderer | 0 | 1 | On |  | BaseGate_LOD0 | Quill/TriplanarTextureFade | TheEther/GatePositioner/isaac_gates_09202021/TutorialGate/BaseGate_LOD0 |
| 19,152 | 16,729 | MeshRenderer | -1 | 1 | Off |  | greenpath_center_0000 | Quill/TriplanarLava | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/green/greenpath_center_0000 |
| 16,962 | 12,596 | MeshRenderer | 0 | 1 | On |  | brokenGalley_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Yellow/brokenGalley_9_17_2022 (1)/brokenGalley_LOD0 |
| 16,962 | 12,596 | MeshRenderer | 0 | 1 | On |  | brokenGalley_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Yellow/brokenGalley_9_17_2022 (2)/brokenGalley_LOD0 |
| 16,930 | 28,918 | MeshRenderer | 0 | 1 | On |  | whaleSkeleton_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Violet/whaleSkeleton_9_17_2022 (2)/whaleSkeleton_LOD0 |
| 16,930 | 28,918 | MeshRenderer | 0 | 1 | On |  | whaleSkeleton_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Violet/whaleSkeleton_9_17_2022 (3)/whaleSkeleton_LOD0 |
| 15,834 | 15,525 | MeshRenderer | -1 | 1 | Off |  | bluepath_center_0000 | Quill/TriplanarLava | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/blue/bluepath_center_0000 |
| 15,078 | 13,664 | MeshRenderer | -1 | 1 | Off |  | purplepath_center_0000 | Quill/TriplanarLava | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/MAGENTA/purplepath_center_0000 |
| 13,723 | 19,917 | MeshRenderer | 0 | 1 | On |  | cedar_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Green/Cedar_01/cedar_LOD0 |
| 13,552 | 12,408 | MeshRenderer | -1 | 1 | Off |  | orangepath_center_0000 | Quill/TriplanarLava | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/Orange/orangepath_center_0000 |
| 13,210 | 16,236 | MeshRenderer | 0 | 1 | On |  | shrub_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Red/shrub3_lod (2)/shrub_LOD0 |
| 13,210 | 16,236 | MeshRenderer | 0 | 1 | On |  | shrub_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Red/shrub3_lod (1)/shrub_LOD0 |
| 13,210 | 16,236 | MeshRenderer | 0 | 1 | On |  | shrub_LOD0 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Green/shrub3_lod/shrub_LOD0 |
| 12,516 | 13,437 | MeshRenderer | -1 | 1 | Off |  | yellowpath_center_0000 | Quill/TriplanarLava | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/yellow/yellowpath_center_0000 |
| 12,432 | 13,678 | MeshRenderer | -1 | 1 | Off |  | redpath_center_0000 | Quill/TriplanarLava | TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/red/redpath_center_0000 |
| 10,609 | 18,874 | MeshRenderer | -1 | 1 | On |  | lighthouseIsland5 | Quill/TriplanarTextureFade | TheEther/Individual Color Sections/Blue/lighthouseIsland2/lighthouseIsland5 |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| bridge1_LOD0 | 18 | 1,303 | 23,454 | 18 | Quill/TriplanarTextureFade |
| cypress_LOD0 | 15 | 1,034 | 15,510 | 15 | Quill/TriplanarTextureFade |
| platform_LOD0 | 15 | 594 | 8,910 | 15 | Quill/TriplanarTextureFade |
| support2_LOD0 | 30 | 112 | 3,360 | 30 | Quill/TriplanarTextureFade |
| TextMeshPro Mesh | 35 | 0 | 0 | 35 | TextMeshPro/Distance Field |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Quill/TriplanarTextureFade | 163 | 1,619,863 | 1 |
| Quill/TriplanarUVFade | 7 | 810,003 | 1 |
| Quill/TriplanarLava | 7 | 109,564 | 1 |
| FantasyCrystals/ShardShader | 2 | 25,568 | 2 |
| Quill/TriplanarUVFade_PULSE | 7 | 17,752 | 1 |
| AcrossUniverse/PortalShader | 8 | 14,464 | 1 |
| TextMeshPro/Distance Field | 35 | 0 | 1 |
| Particles/Standard Unlit | 3 | 0 | 4 |
| Unlit/ComeToMe2 | 10 | 0 | 2 |
| TextMeshPro/Distance Field On Top | 34 | 0 | 1 |
| Standard (Specular setup) | 2 | 0 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|
| MainLight | Directional | Realtime | Soft | 10 | 1 | y | TheEther/MainLight |

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|
| GoldenHour |  | UsePlayerSettings | True | True | None |  512x512 | 2000 | -1 | TheEther/MainLight/GoldenHour |

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| TheEther/TutorialFinished/PreySpawner/PreyManager/Particle System | 10000 | 1000 | Billboard | 0 |  |  |  | Off |  |
| TheEther/TutorialFinished/SecondReveal/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off |  |
| TheEther/TutorialFinished/SecondReveal/BugSpawner/bugSpawnner/Particle System | 10000 | 1000 | Billboard | 0 |  |  |  | Off |  |
| TheEther/TutorialFinished/SecondReveal/BigCollectionParticleSystem | 10000 | 10000 | Billboard | 0 |  |  | y | Off |  |
| TheEther/TutorialFinished/SecondReveal/Small Collection  Particle Systems (1) | 10000 | 3000 | Billboard | 0 |  |  | y | Off |  |
| TheEther/oldStuff/Tutorial OLD/ShatterSystem | 10000 | 1000 | Billboard | 0 |  |  |  | Off |  |
| TheEther/TutorialFinished/Race/torus1/Particle System | 4668 | 693.3 | Billboard | 0 |  |  |  | Off |  |
| TheEther/Individual Color Sections/Red/CrystalRed/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Individual Color Sections/Orange/CrystalOrange/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Individual Color Sections/Yellow/CrystalYellow/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Individual Color Sections/Green/CrystalGreen/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Individual Color Sections/Blue/CrystalBlue/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Individual Color Sections/Indigo/CrystalIndigo/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off |  |
| TheEther/Individual Color Sections/Violet/CrystalViolet/FireBall | 4000 | 40 | Billboard | 0 |  |  |  | Off | y |
| TheEther/oldStuff/TutorialWren/Beacon/particles | 2000 | 30 | Billboard | 0 |  |  | y | Off |  |
| TheEther/GatePositioner/isaac_gates_09202021/BakedMesh/Root/blue/ISLAND PORTAL/Particle System | 1000 | 10 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Central Crystal/CrystalCollection/CollectSystem | 1000 | 1000 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Central Crystal/CrystalCollection/DropSystem | 1000 | 1000 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Central Crystal/CrystalCollection/IndicatorSystem | 1000 | 300 | Billboard | 0 |  |  |  | Off | y |
| TheEther/Central Crystal/crystalPiece/Center LookAt (1) | 1000 | 300 | Billboard | 0 |  |  |  | Off | y |
| TheEther/ParticleSystemes/Center LookAt | 1000 | 100 | Billboard | 0 | Planes |  | y | Off | y |
| TheEther/oldStuff/Tutorial OLD/Sphere/Particle System | 1000 | 10 | Billboard | 0 | Planes |  | y | Off |  |
| TheEther/oldStuff/Tutorial OLD/Sphere/Particle System (1) | 1000 | 100 | Billboard | 0 | Planes |  | y | Off |  |
| TheEther/oldStuff/Tutorial OLD/Sphere/Particle System (2) | 1000 | 1000 | Billboard | 0 | Planes |  | y | Off |  |
| TheEther/oldStuff/Tutorial OLD/Sphere (2)/Particle System | 1000 | 10 | Billboard | 0 | Planes |  | y | Off |  |
| TheEther/oldStuff/Tutorial OLD/Sphere (2)/Particle System (1) | 1000 | 100 | Billboard | 0 | Planes |  | y | Off |  |
| TheEther/oldStuff/Tutorial OLD/Sphere (2)/Particle System (2) | 1000 | 1000 | Billboard | 0 | Planes |  | y | Off |  |
| TheEther/oldStuff/TutorialWren/WrenWaterCollector | 1000 | 11 | Billboard | 0 | World |  |  | Off |  |
| TheEther/oldStuff/TutorialWren/Beacon/Particle System | 1000 | 30 | Billboard | 0 |  |  | y | Off |  |
| TheEther/oldStuff/TutorialWren/Caller/CallSystem | 1000 | 1000 | Billboard | 0 |  |  |  | Off |  |

Total particle systems: 30, sum maxParticles (active): 30,000

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| TheEther/oldStuff/terrainTutorial/Terrain |  | 5 | 1000 | False |  |  |  |  | 250 | 1 |  | 5000 | 50 | TwoSided |  |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| IMMATERIA.Life | 54 | 72 |  |
| QuillFadeMaterialController | 45 | 48 | Update |
| IMMATERIA.Simulation | 24 | 32 |  |
| IMMATERIA.Particles | 24 | 32 |  |
| IMMATERIA.Body | 17 | 29 |  |
| PlaySound | 16 | 28 |  |
| IMMATERIA.BindForm | 15 | 19 |  |
| SetCountFromOtherParticles | 14 | 18 |  |
| PlayCutScene | 10 | 15 | Update |
| MagicCurve.Curve | 9 | 21 | Update |
| Portal | 8 | 9 | Update LateUpdate |
| PortalCollision | 8 | 8 |  |
| IMMATERIA.BindTransform | 8 | 8 |  |
| DrawInstancedMesh | 8 | 8 | Update |
| ShardShaderValues | 8 | 18 | Update |
| IMMATERIA.TrailSim | 8 | 10 |  |
| IMMATERIA.TrailParticles | 8 | 10 |  |
| IMMATERIA.TrailRibbonTransfer | 8 | 10 |  |
| IMMATERIA.TrailRibbonVerts | 8 | 10 |  |
| IMMATERIA.TrailRibbonTris | 8 | 10 |  |
| IMMATERIA.TransferLifeForm | 7 | 13 |  |
| CutScenePathFollow | 7 | 7 | LateUpdate |
| IslandCrystalCollection | 7 | 7 | Update |
| SelfCycle | 7 | 7 | LateUpdate |
| BindCollectionDataAdd | 7 | 7 |  |
| IMMATERIA.TransformBuffer | 7 | 9 |  |
| IMMATERIA.BindTransformBuffer | 7 | 9 |  |
| ButterflyWingForm | 7 | 9 |  |
| ButterflyWingFromIndex | 7 | 9 |  |
| SetBodyColor | 7 | 10 |  |
| ButterflySpawner | 7 | 8 | Update |
| Booster | 7 | 47 | Update |
| Normal.Realtime.RealtimeView | 6 | 22 |  |
| Normal.Realtime.RealtimeTransform | 6 | 20 | Update |
| Carryable | 6 | 7 |  |
| CrystalCollectable | 6 | 7 | Update LateUpdate |
| IMMATERIA.Cycle | 3 | 6 |  |
| SpawnBirdAtLocation | 2 | 2 | Update |
| ClosedCurveFlatMesh | 2 | 7 |  |
| WrenUtils.Scene | 1 | 1 |  |
| WrenSimulationController | 1 | 1 | Update |
| EtherAudio | 1 | 1 | Update |
| ScenePostSettings | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| EtherTutorialStateManager | 1 | 1 |  |
| WalkingTutorial | 1 | 1 |  |
| TMPro.TextMeshPro | 1 | 178 |  |
| Phrases | 1 | 1 | Update |
| IMMATERIA.God | 1 | 1 | LateUpdate |
| IMMATERIA.Data | 1 | 1 |  |

## Misc
- AudioSources: 35 (16 active, 15 playOnAwake)
- Canvases: 1
- Rigidbodies: 25, MeshColliders: 264 (non-convex: 196)
- Animators: 88 (cullingMode AlwaysAnimate: 88)
- PlayableDirectors: 16
- Ambient: Skybox, fog: True ExponentialSquared, skybox: Islands/Forest/Skybox
- Lightmaps: 0
