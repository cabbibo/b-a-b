# Perf audit: CaveIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/CaveIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 555 |
| GameObjects inactive | 359 |
| Renderers total / active | 367 / 111 |
| Renderer types | MeshRenderer 285, TrailRenderer 77, LineRenderer 5 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 407,286 |
| Tris: active, all LOD levels summed | 416,053 |
| Tris: inactive renderers (may turn on at runtime) | 2,531,917 |
| Material slots on active worst-case renderers (draw-call proxy) | 108 |
| ...of which shadow casting | 101 |
| ...of which NOT batching-static | 108 |
| Unique materials | 28 |
| Materials with GPU instancing on | 5 |
| Transparent material slots (queue>=2500) | 86 |
| Unique shaders | 23 |
| LODGroups | 2 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 3 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 375,918 | 421,493 | MeshRenderer | -1 | 1 | On |  | NewLayer1 | Islands/Cave/CaveInside2 | WholeIslandScene/isaac_cave_04012024/BakedMesh/Root/NewLayer1 |
| 19,994 | 28,193 | MeshRenderer | 0 | 1 | On |  | BaseGate_LOD0 | FantasyCrystals/ShardShader | WholeIslandScene/Ether Gate/BaseGate_LOD0 |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 0/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 1/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 2/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 3/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 4/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 5/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | WholeIslandScene/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 6/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Debug/ShardToggleGroupDebug | WholeIslandScene/ShardToggleGroup/Renderer |
| 700 | 400 | MeshRenderer | 0 | 1 | On |  | MainGateClosedFlatMesh | AcrossUniverse/PortalShader | WholeIslandScene/Ether Gate/BaseGate_Portal |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalCollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (5) |
| 52 | 156 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_606785 | Islands/Cave/CrystalUncollected | WholeIslandScene/ShardToggleGroup/PersistantToggeableShard/Shard (2) |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| Sphere | 8 | 768 | 6,144 | 8 | Custom/CrystalDropCut |
| CRYSTAL_606785 | 82 | 52 | 4,264 | 82 | Islands/Cave/CrystalUncollected |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Islands/Cave/CaveInside2 | 1 | 375,918 | 1 |
| FantasyCrystals/ShardShader | 1 | 19,994 | 1 |
| Custom/CrystalDropCut | 15 | 5,628 | 1 |
| Islands/Cave/CrystalUncollected | 41 | 2,132 | 1 |
| Islands/Cave/CrystalCollected | 41 | 2,132 | 1 |
| Debug/ShardToggleGroupDebug | 1 | 768 | 1 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Custom/CrystalDropLine | 7 | 14 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/Cave Island | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| Shard | 41 | 41 | Update |
| CrystalCutter | 7 | 7 | Update |
| SeededCrystalCutter | 7 | 7 |  |
| ConnectWithMagicCurves | 7 | 7 | Update |
| MagicCurve.Curve | 7 | 7 | Update |
| CurvesOnCurve | 7 | 7 | Update |
| CurveMaterialController | 7 | 7 | Update |
| SetGatesOnCurve | 7 | 7 |  |
| CurveOptimizedRenderer | 7 | 7 |  |
| WrenUtils.Scene | 1 | 1 |  |
| IslandController | 1 | 1 | Update |
| BiomeController | 1 | 1 | Update |
| ScenePostSettings | 1 | 1 | Update |
| SceneWrenCanDo | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| Portal | 1 | 2 | Update LateUpdate |
| QuillFadeMaterialController | 1 | 2 | Update |
| ShardShaderValues | 1 | 1 | Update |
| PortalCollision | 1 | 2 |  |
| DoubleSideMeshCollision | 1 | 1 | Update |
| IslandCrystalCollection | 1 | 1 | Update |
| CrystalDrop | 1 | 1 | Update LateUpdate |
| CrystalCover | 1 | 1 |  |
| Crest.OceanRenderer | 1 | 1 | LateUpdate |
| Crest.OceanDepthCache | 1 | 1 | Update |
| Crest.ShapeFFT | 1 | 1 | OnGUI |
| IslandData | 1 | 1 | Update |
| ShardToggleGroup | 1 | 1 | Update |
| ClickPlacer | 1 | 1 |  |
| AssignShardMaterialsToShards | 1 | 1 | Update |
| AbilityTutorial | 1 | 1 |  |
| IslandTutorialStateManager | 1 | 1 |  |
| LerpOnCurveAmount | 0 | 7 | Update |
| Biome | 0 | 1 |  |
| Quest | 0 | 1 |  |
| PlayCutScene | 0 | 3 | Update |
| TMPro.TextMeshPro | 0 | 3 |  |
| BadBoyManager | 0 | 1 |  |
| BadBoyTrailSegment | 0 | 63 | Update |
| BadBoy | 0 | 3 | Update FixedUpdate |
| ShatterShade | 0 | 1 |  |
| QuestStarter | 0 | 1 |  |
| IMMATERIA.God | 0 | 1 | LateUpdate |
| AudioListenerTexture | 0 | 1 | LateUpdate |
| IMMATERIA.Data | 0 | 1 |  |
| IMMATERIA.Simulation | 0 | 8 |  |
| IMMATERIA.Particles | 0 | 8 |  |
| IMMATERIA.Life | 0 | 28 |  |
| IMMATERIA.BindAllData | 0 | 1 |  |
| IMMATERIA.TrailSim | 0 | 4 |  |

## Misc
- AudioSources: 8 (8 active, 8 playOnAwake)
- Canvases: 1
- Rigidbodies: 14, MeshColliders: 76 (non-convex: 10)
- Animators: 1 (cullingMode AlwaysAnimate: 1)
- PlayableDirectors: 4
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
