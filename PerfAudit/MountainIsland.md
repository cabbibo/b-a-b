# Perf audit: MountainIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/MountainIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 209 |
| GameObjects inactive | 68 |
| Renderers total / active | 97 / 43 |
| Renderer types | MeshRenderer 84, TrailRenderer 11, LineRenderer 2 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 32,434 |
| Tris: active, all LOD levels summed | 41,201 |
| Tris: inactive renderers (may turn on at runtime) | 99,899 |
| Material slots on active worst-case renderers (draw-call proxy) | 40 |
| ...of which shadow casting | 33 |
| ...of which NOT batching-static | 40 |
| Unique materials | 15 |
| Materials with GPU instancing on | 5 |
| Transparent material slots (queue>=2500) | 12 |
| Unique shaders | 12 |
| LODGroups | 1 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 3 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 19,994 | 28,193 | MeshRenderer | 0 | 1 | On |  | BaseGate_LOD0 | Islands/Island/Model | MountainIsland/Ether Gate/BaseGate_LOD0 |
| 1,431 | 2,903 | MeshRenderer | -1 | 1 | On |  | shrub_LOD2 | NULL | MountainIsland/SceneGod/SceneStuff/BushPainter |
| 1,431 | 2,903 | MeshRenderer | -1 | 1 | On |  | shrub_LOD2 | NULL | MountainIsland/SceneGod/SceneStuff/vine Painter (1) |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 0/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 1/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 2/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 3/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 4/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 5/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 6/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | MountainIsland/SceneGod/SceneStuff/FlowerPainter1/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | MountainIsland/SceneGod/SceneStuff/BushPainter/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | MountainIsland/SceneGod/SceneStuff/vine Painter (1)/Sphere |
| 700 | 400 | MeshRenderer | 0 | 1 | On |  | MainGateClosedFlatMesh | AcrossUniverse/PortalShader | MountainIsland/Ether Gate/BaseGate_Portal |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 92 | 112 | MeshRenderer | -1 | 1 | On |  | butterflyBody | Quill/quillTreeShader | MountainIsland/SceneGod/SceneStuff/ButterfliesRed/bugSpawnner/BugTest (1) Variant(Clone)/butterflyBody |
| 36 | 108 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 0 |
| 36 | 108 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 1 |
| 36 | 108 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 6 |
| 32 | 96 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 4 |
| 32 | 96 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 5 |
| 28 | 84 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 3 |
| 28 | 84 | MeshRenderer | -1 | 1 | On |  | Crystal Cover | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Cover |
| 24 | 72 | MeshRenderer | -1 | 1 | On |  |  | Custom/CrystalDropCut | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CentralCrystal/Radial 2 |
| 12 | 24 | MeshRenderer | -1 | 1 | On |  | Cube | Volumetric/CloudsOnShape | MountainIsland/OverheadCloud |
| 2 | 4 | MeshRenderer | -1 | 1 | Off |  | Quad | Custom/CrystalDropLine | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 0/Arm Line |
| 2 | 4 | MeshRenderer | -1 | 1 | Off |  | Quad | Custom/CrystalDropLine | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 1/Arm Line |
| 2 | 4 | MeshRenderer | -1 | 1 | Off |  | Quad | Custom/CrystalDropLine | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 2/Arm Line |
| 2 | 4 | MeshRenderer | -1 | 1 | Off |  | Quad | Custom/CrystalDropLine | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 3/Arm Line |
| 2 | 4 | MeshRenderer | -1 | 1 | Off |  | Quad | Custom/CrystalDropLine | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 4/Arm Line |
| 2 | 4 | MeshRenderer | -1 | 1 | Off |  | Quad | Custom/CrystalDropLine | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 5/Arm Line |
| 2 | 4 | MeshRenderer | -1 | 1 | Off |  | Quad | Custom/CrystalDropLine | MountainIsland/Ether Gate/IslandCrystalCollection/CrystalDropProcedural (1)/Generated/CrystalPoint 6/Arm Line |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| Sphere | 10 | 768 | 7,680 | 10 | Custom/CrystalDropCut |
| butterflyBody | 10 | 92 | 920 | 10 | Quill/quillTreeShader |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Islands/Island/Model | 1 | 19,994 | 1 |
| Custom/CrystalDropCut | 15 | 5,628 | 1 |
| NULL | 2 | 2,862 | 0 |
| Standard | 3 | 2,304 | 2 |
| Quill/quillTreeShader | 10 | 920 | 3 |
| AcrossUniverse/PortalShader | 1 | 700 | 1 |
| Custom/CrystalDropLine | 7 | 14 | 1 |
| Volumetric/CloudsOnShape | 1 | 12 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| MountainIsland/Mountain Island | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |
| MountainIsland/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| MountainIsland/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| IMMATERIA.Life | 28 | 28 |  |
| IMMATERIA.Body | 13 | 13 |  |
| Butterfly | 10 | 11 |  |
| IMMATERIA.Simulation | 8 | 8 |  |
| IMMATERIA.Particles | 8 | 8 |  |
| CrystalCutter | 7 | 7 | Update |
| SeededCrystalCutter | 7 | 7 |  |
| ConnectWithMagicCurves | 7 | 7 | Update |
| MagicCurve.Curve | 7 | 7 | Update |
| CurvesOnCurve | 7 | 7 | Update |
| CurveMaterialController | 7 | 7 | Update |
| SetGatesOnCurve | 7 | 7 |  |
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
| IMMATERIA.Cycle | 2 | 2 |  |
| SetCountFromOtherParticles | 2 | 2 |  |
| IMMATERIA.BindForm | 2 | 2 |  |
| WrenUtils.Scene | 1 | 1 |  |
| IslandController | 1 | 1 | Update |
| ScenePostSettings | 1 | 1 | Update |
| SceneWrenCanDo | 1 | 1 | Update |
| ActivityManager | 1 | 1 |  |
| CloudMaster | 1 | 1 | Update |
| Portal | 1 | 1 | Update LateUpdate |
| QuillFadeMaterialController | 1 | 1 | Update |
| PortalCollision | 1 | 1 |  |
| IslandCrystalCollection | 1 | 1 | Update |
| CrystalDrop | 1 | 1 | Update LateUpdate |
| CrystalCover | 1 | 1 |  |
| IslandData | 1 | 1 | Update |
| IMMATERIA.God | 1 | 1 | LateUpdate |
| AudioListenerTexture | 1 | 1 | LateUpdate |
| IMMATERIA.Data | 1 | 1 |  |
| IMMATERIA.BindAllData | 1 | 1 |  |
| IMMATERIA.TransformBuffer | 1 | 1 |  |
| IMMATERIA.BindTransformBuffer | 1 | 1 |  |

## Misc
- AudioSources: 8 (8 active, 8 playOnAwake)
- Canvases: 1
- Rigidbodies: 11, MeshColliders: 6 (non-convex: 6)
- Animators: 2 (cullingMode AlwaysAnimate: 2)
- PlayableDirectors: 1
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
