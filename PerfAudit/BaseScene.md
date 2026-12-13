# Perf audit: BaseScene

Path: `Assets/Scenes/FINAL_SCENES/BaseScene.unity`  

## Summary
| metric | value |
|---|---|
| GameObjects (excl. EditorOnly) | 917 |
| GameObjects inactive | 503 |
| Renderers total / active | 297 / 22 |
| Renderer types | MeshRenderer 203, LineRenderer 34, SpriteRenderer 24, ParticleSystemRenderer 18, TrailRenderer 18 |
| Tris: active, LOD0/no-LOD (worst case if all on screen) | 29,746 |
| Tris: active, all LOD levels summed | 29,746 |
| Tris: inactive renderers (may turn on at runtime) | 176,025 |
| Material slots on active worst-case renderers (draw-call proxy) | 29 |
| ...of which shadow casting | 12 |
| ...of which NOT batching-static | 29 |
| Unique materials | 54 |
| Materials with GPU instancing on | 3 |
| Transparent material slots (queue>=2500) | 60 |
| Unique shaders | 37 |
| LODGroups | 0 |
| Renderers with more materials than submeshes (extra full passes) | 0 |
| Missing/NULL materials or error shader | 34 |

## Top 40 active renderers by tris (LOD0/no-LOD)
| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |
|---:|---:|---|---|---:|---|---|---|---|---|
| 25,354 | 76,062 | MeshRenderer | -1 | 1 | On |  | CRYSTAL_7255153 | FantasyCrystals/ShaderFancy2 | God/Loading Area/Content/pyramid (1) |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Unlit/SkyboxTest | God/SkyboxUpdater/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | PrefabsHolder/wrenCompassPointer |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Custom/triNoiseNormal1 | PrefabsHolder/CollectableHolder/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | PrefabsHolder/miniMapRacePrefab/Sphere |
| 768 | 515 | MeshRenderer | -1 | 1 | On |  | Sphere | Standard | PrefabsHolder/miniMapRacePrefab/Sphere (1) |
| 328 | 984 | MeshRenderer | -1 | 2 | On |  | CentralCrystalLogo | FantasyCrystals/ShardShader_Ether | CentralCrystalLogo |
| 200 | 121 | MeshRenderer | -1 | 1 | On |  | Plane | Unlit/RingShader | PrefabsHolder/CollectableHolder/Plane |
| 12 | 24 | MeshRenderer | -1 | 1 | On |  | Cube | Standard | God/Loading Area/Content/Loading only/Cube (1) |
| 12 | 24 | MeshRenderer | -1 | 1 | On |  | Cube | Standard | PrefabsHolder/CollectableHolder/Cube |
| 0 | 0 | ParticleSystemRenderer | -1 | 2 | Off |  |  | Unlit/ComeToMe2 | God/ParticleSystems/Small Collection  Particle Systems |
| 0 | 0 | ParticleSystemRenderer | -1 | 2 | Off |  |  | Unlit/ComeToMe2 | God/ParticleSystems/Large Collection ParticleSystem |
| 0 | 0 | ParticleSystemRenderer | -1 | 1 | Off |  |  | Unlit/ComeToMe2 | God/ParticleSystems/smallFailParticleSystem |
| 0 | 0 | ParticleSystemRenderer | -1 | 1 | Off |  |  | Unlit/ComeToMe2 | God/ParticleSystems/smallFailParticleSystem (1) |
| 0 | 0 | ParticleSystemRenderer | -1 | 2 | Off |  |  | Unlit/ComeToMe2 | God/ParticleSystems/EatParticleSystem |
| 0 | 0 | ParticleSystemRenderer | -1 | 2 | Off |  |  | Unlit/ComeToMe2 | God/ParticleSystems/Shard Collect |
| 0 | 0 | ParticleSystemRenderer | -1 | 2 | Off |  |  | Unlit/ComeToMe2 | God/ParticleSystems/Fountain |
| 0 | 0 | ParticleSystemRenderer | -1 | 2 | Off |  |  | Unlit/ComeToMe2 | God/FeedbackSystems/skim |
| 0 | 0 | MeshRenderer | -1 | 1 | Off |  | TextMeshPro Mesh | TextMeshPro/Distance Field | God/Text Manager/InfoText |
| 0 | 0 | MeshRenderer | -1 | 1 | Off |  | TextMeshPro Mesh | TextMeshPro/Distance Field | God/Text Manager/smallText |
| 0 | 0 | MeshRenderer | -1 | 1 | Off |  | TextMeshPro Mesh | TextMeshPro/Distance Field | God/Text Manager/largeText |
| 0 | 0 | LineRenderer | -1 | 1 | On |  |  | Unlit/Color | PrefabsHolder/miniMapRacePrefab |

## Meshes repeated in this scene (instancing / static batching candidates)
| mesh | count | tris each | total tris | non-static | any mat instancing |
|---|---:|---:|---:|---:|---|

## Shaders used in this scene
| shader | renderer slots | tris drawn with it | materials |
|---|---:|---:|---:|
| FantasyCrystals/ShaderFancy2 | 1 | 25,354 | 1 |
| Standard | 5 | 2,328 | 5 |
| Unlit/SkyboxTest | 1 | 768 | 1 |
| Custom/triNoiseNormal1 | 1 | 768 | 1 |
| FantasyCrystals/ShardShader_Ether | 2 | 328 | 1 |
| Unlit/RingShader | 1 | 200 | 1 |
| Unlit/ComeToMe2 | 14 | 0 | 1 |
| TextMeshPro/Distance Field | 3 | 0 | 1 |
| Unlit/Color | 1 | 0 | 8 |

## Lights
| name | type | mode | shadows | range | intensity | active | path |
|---|---|---|---|---:|---:|---|---|
| SUN (1) | Directional | Realtime | Soft | 10 | 0.84 |  | God/Weather Manager/SunManager/SunRing/SUN (1) |
| Sun | Directional | Realtime | Soft | 10 | 1 | y | God/Weather Manager/SunManager/SunRing/SUN (1)/Sun |

## Cameras (each enabled camera = a full scene render)
| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |
|---|---|---|---|---|---|---|---:|---|---|
| Main Camera | y | Forward | True | True | None |  | 10000 | -1 | God/Main Camera |
| PlaceParticlesOnTerrain | y | UsePlayerSettings | True | True | None |  720x360 | 10000 | 523831 | God/Main Camera/PlaceParticlesOnTerrain |

## Reflection probes
| name | mode | refresh | timeSlicing | resolution | active |
|---|---|---|---|---:|---|
| CubemapSaver | Custom | OnAwake | AllFacesAtOnce | 1024 |  |

## Particle systems (top 30 by maxParticles)
| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |
|---|---:|---:|---|---:|---|---|---|---|---|
| God/ParticleSystems/Small Collection  Particle Systems | 10000 | 0 | Billboard | 0 |  |  | y | Off | y |
| God/ParticleSystems/Large Collection ParticleSystem | 10000 | 0 | Billboard | 0 |  |  | y | Off | y |
| God/ParticleSystems/smallFailParticleSystem | 10000 | 0 | Billboard | 0 |  |  |  | Off | y |
| God/ParticleSystems/smallFailParticleSystem (1) | 10000 | 0 | Billboard | 0 |  |  |  | Off | y |
| God/ParticleSystems/EatParticleSystem | 10000 | 0 | Billboard | 0 |  |  | y | Off | y |
| God/ParticleSystems/Shard Collect | 10000 | 0 | Billboard | 0 |  |  | y | Off | y |
| God/ParticleSystems/Fountain | 10000 | 0 | Billboard | 0 |  |  | y | Off | y |
| God/FeedbackSystems/skim | 10000 | 3000 | Billboard | 0 |  |  | y | Off | y |
| ParticleSystems/Small Collection  Particle Systems | 10000 | 3000 | Billboard | 0 |  |  | y | Off |  |
| PrefabsHolder/Beacon/particles | 2000 | 30 | Billboard | 0 |  |  | y | Off |  |
| TutorialWrenRippedDemo/Beacon/particles | 2000 | 30 | Billboard | 0 |  |  | y | Off |  |
| WrenMain/Beacon/particles | 2000 | 30 | Billboard | 0 |  |  | y | Off |  |
| TutorialWrenRippedDemo/WrenWaterCollector | 1000 | 11 | Billboard | 0 | World |  |  | Off |  |
| TutorialWrenRippedDemo/Beacon/Particle System | 1000 | 30 | Billboard | 0 |  |  | y | Off |  |
| TutorialWrenRippedDemo/Caller/CallSystem | 1000 | 1000 | Billboard | 0 |  |  |  | Off |  |
| WrenMain/WrenWaterCollector | 1000 | 11 | Billboard | 0 | World |  |  | Off |  |
| WrenMain/Beacon/Particle System | 1000 | 30 | Billboard | 0 |  |  | y | Off |  |
| WrenMain/Caller/CallSystem | 1000 | 1000 | Billboard | 0 |  |  |  | Off |  |

Total particle systems: 18, sum maxParticles (active): 80,000

## MonoBehaviours (top 50 by active count)
Missing scripts: 0

| type | active | total | per-frame messages |
|---|---:|---:|---|
| UnityEngine.UI.Image | 46 | 97 |  |
| TMPro.TextMeshProUGUI | 25 | 43 |  |
| ControllerUIFeedbackGroup | 24 | 24 |  |
| MenuOption | 7 | 19 |  |
| Biome | 7 | 7 |  |
| CaptureCamera | 6 | 6 |  |
| UnityEngine.UI.RawImage | 4 | 11 |  |
| UnityEngine.UI.AspectRatioFitter | 4 | 8 | Update |
| UnityEngine.UI.CanvasScaler | 3 | 5 |  |
| TMPro.TextMeshPro | 3 | 7 |  |
| UnityEngine.UI.GraphicRaycaster | 2 | 4 |  |
| BiomeController | 2 | 2 | Update |
| AudioListenerTexture | 2 | 2 | LateUpdate |
| UnityEngine.UI.Mask | 2 | 5 |  |
| WrenUtils.God | 1 | 1 | Update |
| SceneController | 1 | 1 | Update |
| FullState | 1 | 1 | Update |
| WrenCanDo | 1 | 2 |  |
| MenuEvents | 1 | 1 |  |
| MenuController | 1 | 1 | Update LateUpdate |
| MenuSelector | 1 | 1 | Update |
| GameStatePanel | 1 | 1 | Update |
| WeatherManager | 1 | 1 | Update |
| SunManager | 1 | 1 | Update |
| LookAtCenter | 1 | 1 | Update |
| SetShadowMapAsGlobalTexture | 1 | 1 | Update |
| SetGlobalLightDir | 1 | 1 | Update |
| StarManager | 1 | 1 | Update |
| RainbowManager | 1 | 1 | Update |
| RainManager | 1 | 1 | Update |
| Normal.Realtime.Realtime | 1 | 1 | Update |
| WrenMaker | 1 | 1 | Update |
| Normal.Realtime.RealtimeView | 1 | 15 |  |
| NetworkStorage | 1 | 1 |  |
| OverallCameraManager | 1 | 1 | FixedUpdate |
| LerpTo | 1 | 1 | Update |
| SlideCameraManager | 1 | 1 |  |
| TargetingCameraManager | 1 | 1 | FixedUpdate |
| CinematicCameraManager | 1 | 1 | Update |
| PointOfInterestCameraController | 1 | 1 | Update |
| CutSceneCameraManager | 1 | 1 | Update |
| UnityEngine.Rendering.PostProcessing.PostProcessLayer | 1 | 1 | OnRenderImage OnPreRender OnPostRender |
| DepthTexture | 1 | 1 |  |
| Crest.UnderwaterRenderer | 1 | 1 | LateUpdate OnPreRender |
| SafeCameraPositionSet | 1 | 1 | LateUpdate |
| CustomFog | 1 | 1 | Update |
| SetGlobalCameraInfo | 1 | 1 | Update |
| UnityEngine.Rendering.PostProcessing.PostProcessVolume | 1 | 1 | Update |
| PostController | 1 | 1 | Update |
| SetCameraInShadow | 1 | 1 | FixedUpdate |

## Misc
- AudioSources: 209 (201 active, 1 playOnAwake)
- Canvases: 5
- Rigidbodies: 2, MeshColliders: 6 (non-convex: 6)
- Animators: 2 (cullingMode AlwaysAnimate: 2)
- PlayableDirectors: 0
- Ambient: Skybox, fog: False ExponentialSquared, skybox: Islands/Forest/Skybox
- Lightmaps: 0
