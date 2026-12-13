# Perf audit: ValhallaIsland

Path: `Assets/Scenes/FINAL_SCENES/Islands/ValhallaIsland.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 3867 |
| GameObjects inactive | 1828 |
| Renderers total / active | 3003 / 1508 |
| Renderer types | MeshRenderer 2891, TrailRenderer 99, ParticleSystemRenderer 7, LineRenderer 6 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 6,067,369 |
| Tris: active, all LOD levels summed | 7,013,414 |
| Tris: inactive renderers (may turn on at runtime) | 5,204,269 |
| Material slots on active worst-case renderers (draw-call proxy) | 612 |
| ...of which shadow casting | 603 |
| ...of which NOT batching-static | 612 |
| Unique materials | 25 |
| Materials with GPU instancing on | 6 |
| Transparent material slots (queue>=2500) | 95 |
| Unique shaders | 19 |
| LODGroups | 676 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 5 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building3 |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building3 (1) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building3 (2) |
| 286,989 | 315,911 | MeshRenderer | -1 | 1 | On |  | building_02.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building3 (3) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building2 |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building2 (1) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building2 (2) |
| 254,503 | 341,898 | MeshRenderer | -1 | 1 | On |  | building_03.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building2 (3) |
| 153,173 | 173,794 | MeshRenderer | -1 | 1 | On |  | building_01.001 | Quill/quillMainIslandShader | WholeIslandScene/City/building1 |
| 32,000 | 31,097 | MeshRenderer | -1 | 2 | On |  | 5 | Quill/quillMainIslandShader | WholeIslandScene/City/Shade (2)/5 |
| 32,000 | 31,097 | MeshRenderer | -1 | 2 | On |  | 5 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/Quests/Grab Water Quest/Shade (1)/5 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |
| 21,430 | 31,596 | MeshRenderer | 0 | 1 | On |  | coralMassive_LOD0 | Quill/quillMainIslandShader | WholeIslandScene/Valhalla Island/OrnamentPlacers/CoralPlacer1 (1)/CoralMassive_01/coralMassive_LOD0 |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|
| coralBranching_LOD0 | 179 | 10,412 | 1,863,748 | 179 | Quill/quillMainIslandShader |
| coralMassive_LOD0 | 47 | 21,430 | 1,007,210 | 47 | Quill/quillMainIslandShader |
| brokenGalley_LOD0 | 12 | 16,962 | 203,544 | 12 | Quill/quillMainIslandShader |
| coralRocks_LOD0 | 51 | 3,784 | 192,984 | 51 | Quill/quillMainIslandShader |
| propeller_LOD0 | 18 | 8,691 | 156,438 | 18 | Quill/quillMainIslandShader |
| brokenBoat_LOD0 | 14 | 6,566 | 91,924 | 14 | Quill/quillMainIslandShader |
| Sphere | 75 | 768 | 57,600 | 75 | Standard |
| Cube | 67 | 12 | 29,052 | 67 | Standard |
| butterflyBody | 30 | 92 | 2,760 | 30 | Quill/quillTreeShader |
| CRYSTAL_606785 | 16 | 52 | 832 | 16 | FantasyCrystals/SimpleTriNoiseVolumetric |

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| Quill/quillMainIslandShader | 336 | 5,932,849 | 1 |
| Standard | 62 | 42,828 | 3 |
| Quill/TriplanarTextureFade | 2 | 39,988 | 1 |
| Unlit/Color | 63 | 28,476 | 1 |
| FantasyCrystals/SinNoiseVolumetric | 20 | 15,360 | 1 |
| NULL | 4 | 2,862 | 0 |
| Quill/quillTreeShader | 30 | 2,760 | 3 |
| FantasyCrystals/SimpleTriNoiseVolumetric | 17 | 1,292 | 2 |
| Unlit/MagicThreads | 1 | 686 | 1 |
| Standard (Specular setup) | 2 | 160 | 1 |
| Painterly/justOutline | 2 | 104 | 2 |
| FantasyCrystals/PortalMaterial | 1 | 4 | 1 |
| TextMeshPro/Distance Field | 2 | 0 | 1 |
| Legacy Shaders/Particles/Alpha Blended Premultiply | 63 | 0 | 1 |
| Particles/Standard Unlit | 2 | 0 | 1 |
| Sprites/Default | 1 | 0 | 1 |
| Unlit/ComeToMe2 | 4 | 0 | 1 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|
| SUN (1) | Directional | Realtime | Soft | 10 | 1 | y | WholeIslandScene/SUN (1) |

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|
| tmp animation camera |  | UsePlayerSettings | True | True | None |  | 1000 | -1 | WholeIslandScene/Valhalla Island/Quests/Grab Water Quest/Animations/LocalCameraAnimator/tmp animation camera |

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| WholeIslandScene/Valhalla Island/Moments/DesertShard/Butterfly Spawner (1)/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off | y |
| WholeIslandScene/Valhalla Island/Moments/DesertShard (1)/Butterfly Spawner (1)/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off | y |
| WholeIslandScene/Valhalla Island/Quests/Grab Water Quest/Water Carrying/Spring/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off | y |
| WholeIslandScene/Valhalla Island/Quests/Grab Water Quest/Water Carrying/Spring (1)/Particle System | 1000 | 30 | Billboard | 0 |  |  |  | Off | y |
| WholeIslandScene/Valhalla Island/Quests/Grab Water Quest/Water Carrying/OnWaterParticles | 300 | 30 | Billboard | 0 |  |  |  | Off | y |
| WholeIslandScene/Valhalla Island/Quests/Grab Water Quest/Water Carrying/WhileGathering | 300 | 30 | Billboard | 0 |  |  |  | Off |  |
| WholeIslandScene/Valhalla Island/Quests/Grab Water Quest/Water Carrying/WhileCarrying | 300 | 30 | Billboard | 0 |  |  |  | Off |  |

Total particle systems: 7, sum maxParticles (active): 22,300

## Terrains
| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/SceneGod/SceneStuff/ButterfliesRed/TransformBuffer/SceneStuff/Old/Terrain_(-2048.00, -332.00, -6144.00) | 4097 | 5 | 1000 | False | 3 | 4096 | 1024 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided |  |
| WholeIslandScene/Valhalla Island | 4097 | 5 | 1000 | False | 4 | 4096 | 0 | 0 | 80 | 1 | 0 | 5000 | 50 | TwoSided | y |

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| BadBoyTrailSegment | 63 | 63 | Update |
| IMMATERIA.Life | 38 | 38 |  |
| Normal.Realtime.RealtimeView | 32 | 32 |  |
| Carryable | 32 | 32 |  |
| Normal.Realtime.RealtimeTransform | 32 | 32 | Update |
| Butterfly | 30 | 33 |  |
| Crest.Spline.SplinePoint | 25 | 25 |  |
| Crest.SplinePointData | 25 | 25 |  |
| Crest.SplinePointDataFlow | 25 | 25 |  |
| Crest.SplinePointDataWaves | 25 | 25 |  |
| IMMATERIA.Body | 17 | 17 |  |
| Shard | 14 | 14 | Update |
| IMMATERIA.Simulation | 12 | 12 |  |
| IMMATERIA.Particles | 12 | 12 |  |
| ClickPlacer | 7 | 14 |  |
| PlayCutScene | 6 | 6 | Update |
| IMMATERIA.TrailSim | 6 | 6 |  |
| IMMATERIA.TrailParticles | 6 | 6 |  |
| IMMATERIA.TrailRibbonTransfer | 6 | 6 |  |
| IMMATERIA.TrailRibbonVerts | 6 | 6 |  |
| IMMATERIA.TrailRibbonTris | 6 | 6 |  |
| SetCountFromOtherParticles | 6 | 6 |  |
| IMMATERIA.BindForm | 6 | 6 |  |
| IMMATERIA.TransferLifeForm | 6 | 6 |  |
| IMMATERIA.InstancedMeshVerts | 4 | 4 |  |
| IMMATERIA.InstancedMeshTris | 4 | 4 |  |
| TerrainPainter | 4 | 4 |  |
| PaintVerts | 4 | 4 |  |
| Crest.ShapeFFT | 3 | 4 | OnGUI |
| BadBoy | 3 | 3 | Update FixedUpdate |
| IMMATERIA.BindFloat | 3 | 3 |  |
| IMMATERIA.Cycle | 3 | 3 |  |
| IMMATERIA.TransformBuffer | 3 | 3 |  |
| IMMATERIA.BindTransformBuffer | 3 | 3 |  |
| ButterflyWingForm | 3 | 3 |  |
| ButterflyWingFromIndex | 3 | 3 |  |
| SetBodyColor | 3 | 3 |  |
| ButterflySpawner | 3 | 3 | Update |
| BindEditorMouseInformation | 3 | 3 |  |
| IMMATERIA.InstancedMeshBinder | 3 | 3 |  |
| IMMATERIA.MeshVerts | 3 | 3 |  |
| IMMATERIA.MeshTris | 3 | 3 |  |
| Crest.OceanDepthCache | 2 | 2 | Update |
| Quest | 2 | 2 |  |
| Portal | 2 | 2 | Update LateUpdate |
| QuillFadeMaterialController | 2 | 2 | Update |
| PortalCollision | 2 | 2 |  |
| ShatterShade | 2 | 2 |  |
| QuestStarter | 2 | 2 |  |
| Crest.Spline.Spline | 2 | 2 |  |

## Misc
- AudioSources: 1 (1 active, 1 playOnAwake)
- Canvases: 1
- Rigidbodies: 68, MeshColliders: 760 (non-convex: 693)
- Animators: 1 (cullingMode AlwaysAnimate: 1)
- PlayableDirectors: 6
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Skybox/Cubemap
- Lightmaps: 0
