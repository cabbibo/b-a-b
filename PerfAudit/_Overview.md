# Perf audit: overview

Generated 2026-12-13 09:16 (edit-mode, static). Runtime-spawned content not included.

## Scenes
| scene | GOs | active renderers | tris worst (LOD0) | tris all LODs | mat slots | materials | rt lights | rt shadow lights | cameras | particle sys | terrains |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| BaseScene | 917 | 22 | 29,746 | 29,746 | 29 | 54 | 1 | 1 | 2 | 18 | 0 |
| CanyonIsland | 729 | 381 | 6,332,217 | 7,587,064 | 133 | 22 | 0 | 0 | 0 | 18 | 3 |
| CaveIsland | 555 | 111 | 407,286 | 416,053 | 108 | 28 | 0 | 0 | 0 | 0 | 3 |
| DesertIsland | 368 | 121 | 2,326,488 | 2,718,015 | 55 | 22 | 0 | 0 | 0 | 7 | 3 |
| IslandIsland | 5660 | 509 | 2,144,347 | 2,832,914 | 445 | 42 | 0 | 0 | 0 | 7 | 3 |
| MountainIsland | 209 | 43 | 32,434 | 41,201 | 40 | 15 | 0 | 0 | 0 | 0 | 3 |
| TreeIsland | 2497 | 1663 | 5,826,572 | 7,380,703 | 547 | 20 | 0 | 0 | 0 | 5 | 3 |
| TutorialIsland | 4522 | 131 | 683,704 | 716,579 | 66 | 46 | 0 | 0 | 0 | 12 | 3 |
| ValhallaIsland | 3867 | 1508 | 6,067,369 | 7,013,414 | 612 | 25 | 1 | 1 | 0 | 7 | 3 |
| ValleyIsland | 8933 | 6121 | 18,019,118 | 23,787,640 | 1746 | 28 | 0 | 0 | 0 | 7 | 3 |
| TheEther | 2858 | 582 | 2,597,214 | 3,299,804 | 276 | 105 | 1 | 1 | 0 | 30 | 1 |

## Shaders (sorted by tris drawn)
| shader | scenes | mats | renderer slots | tris | passes | keywords | variants (total) | tess/geom | grabpass | multi_compile lines | errors | asset |
|---|---|---:|---:|---:|---:|---:|---:|---|---|---:|---:|---|
| Quill/quillMainIslandShader | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 1 | 12971 | 62,577,845 | 2 | 12 | 18 |  |  | 4 | 0 | Assets/Resources/Shaders/QuillShaders/quillMainIslandShader.shader |
| Quill/TriplanarTexture | TheEther | 2 | 309 | 13,102,520 | 1 | 25 | 792 |  |  | 2 | 0 | Assets/Resources/Shaders/QuillShaders/QuillTriplanarTest.shader |
| Islands/Forest/Model | DesertIsland TreeIsland | 1 | 1695 | 9,021,240 | 2 | 12 | 18 |  |  | 1 | 0 | Assets/Resources/ISLANDS/Forest/Shaders/Forest_Model_Shader.shader |
| Canyon/CanyonTempleShader | CanyonIsland | 1 | 328 | 7,457,084 | 2 | 12 | 18 |  |  | 4 | 0 | Assets/Resources/ISLANDS/Canyon/Shaders/CanyonTempleShader.shader |
| Standard | BaseScene CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TheEther TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 57 | 1385 | 4,814,204 | 5 | 37 | 659,188 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Islands/Island/Model | BaseScene DesertIsland IslandIsland MountainIsland | 3 | 302 | 2,832,364 | 3 | 12 | 19 |  |  | 1 | 0 | Assets/Resources/ISLANDS/Island/Shaders/Island_Model_Shader.shader |
| Quill/TriplanarTextureFade | CaveIsland IslandIsland TheEther TutorialIsland ValhallaIsland | 1 | 627 | 2,463,082 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/Shaders/QuillShaders/QuillTriplanarFade.shader |
| Islands/Desert/Model | DesertIsland | 1 | 20 | 1,992,770 | 2 | 12 | 18 |  |  | 1 | 0 | Assets/Resources/ISLANDS/Desert/Shaders/Desert_Model_Shader.shader |
| Quill/quillTreeShader | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TheEther TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 3 | 1452 | 1,672,628 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/Shaders/QuillShaders/quillTreeShader.shader |
| Quill/TriplanarUVFade | TheEther | 1 | 28 | 1,172,350 | 1 | 25 | 792 |  |  | 2 | 0 | Assets/Resources/Shaders/QuillShaders/QuillTriplanarUVFade.shader |
| FantasyCrystals/ShardShader | BaseScene CanyonIsland CaveIsland DesertIsland TheEther TreeIsland TutorialIsland ValleyIsland | 2 | 751 | 735,858 | 2 | 25 | 785 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/ShardShader.shader |
| Islands/Tutorial/TutorialIslandModel | TutorialIsland | 2 | 349 | 460,796 | 2 | 12 | 18 | geom |  | 4 | 0 | Assets/Resources/ISLANDS/Tutorial/TutorialIslandModel.shader |
| FantasyCrystals/SinNoiseVolumetric | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TheEther TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 2 | 578 | 438,528 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/SinNoiseVolumetric.shader |
| FantasyCrystals/ShardShader_NoCenter | TutorialIsland | 1 | 24 | 424,836 | 2 | 25 | 785 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/ShardShaderNoCenter.shader |
| Islands/Cave/CaveInside2 | CaveIsland | 1 | 1 | 375,918 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/ISLANDS/Cave/Shaders/Cave_Inside_v2.shader |
| FantasyCrystals/SimpleTriNoiseVolumetric | BaseScene CaveIsland IslandIsland TheEther TutorialIsland ValhallaIsland ValleyIsland | 10 | 171 | 304,604 | 2 | 25 | 785 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/SimpleTriNoiseVolumetric.shader |
| Unlit/MagicThreads | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TheEther TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 1 | 75 | 282,368 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/MagicThreads.shader |
| Unlit/Color | BaseScene CaveIsland IslandIsland TutorialIsland ValhallaIsland | 9 | 269 | 115,604 | 1 | 7 | 4 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Quill/TriplanarLava | TheEther | 1 | 7 | 109,564 | 1 | 9 | 8 |  |  | 2 | 0 | Assets/Resources/Shaders/QuillShaders/QuillTriplanarLava.shader |
| FantasyCrystals/ShardShader_Explosion | IslandIsland TutorialIsland | 1 | 10 | 92,720 | 2 | 25 | 785 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/ShardShaderExplosion.shader |
| Map/mapTerrain | BaseScene | 1 | 1 | 79,202 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/mapTerrain.shader |
| FantasyCrystals/ShaderFancy2 | BaseScene TutorialIsland | 1 | 3 | 58,860 | 1 | 25 | 785 |  |  | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/ShaderFancy2.shader |
| Custom/CrystalDropCut | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland ValleyIsland | 1 | 105 | 39,396 | 2 | 25 | 785 |  | y | 0 | 0 | Assets/Resources/Shaders/CrystalDropShaders/CrystalDropCut.shader |
| Painterly/justOutline | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 3 | 219 | 37,164 | 3 | 21 | 151 |  |  | 7 | 0 | Assets/Plugins/ToonSketchShaderPack/Shaders/justOutline.shader |
| Unlit/NestRing | BaseScene TheEther | 1 | 4 | 32,588 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/Special/NestRing.shader |
| Islands/Cave/CrystalCollected | CaveIsland TutorialIsland | 1 | 42 | 27,648 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/ISLANDS/Cave/Shaders/Cave_Inside_CrystalCollected.shader |
| AcrossUniverse/PortalShader | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TheEther TreeIsland TutorialIsland ValleyIsland | 1 | 16 | 20,064 | 1 | 25 | 788 |  |  | 1 | 0 | Assets/Resources/Shaders/Portals/PortalShader.shader |
| Quill/TriplanarUVFade_PULSE | TheEther | 1 | 7 | 17,752 | 1 | 25 | 792 |  |  | 2 | 0 | Assets/Resources/Shaders/QuillShaders/QuillTriplanarUVFade_PULSE.shader |
| Islands/Canyon/Temple Crystal human | CanyonIsland | 1 | 2 | 17,742 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/ISLANDS/Canyon/Shaders/Temple Crystal human.shader |
| Unlit/Waterfall | ValleyIsland | 1 | 7 | 9,470 | 2 | 7 | 4 |  | y | 1 | 0 | Assets/Waterfall/Waterfall.shader |
| Debug/simpleHueAdditive | BaseScene TheEther | 1 | 15 | 6,870 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/Special/simpleHueAdditive.shader |
| FantasyCrystals/CompassShader | BaseScene CaveIsland IslandIsland TheEther TutorialIsland ValhallaIsland | 4 | 33 | 6,144 | 1 | 4 | 1 |  |  | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/CompassShader.shader |
| Unlit/SoccerWall | CaveIsland IslandIsland TheEther TutorialIsland ValhallaIsland ValleyIsland | 3 | 28 | 3,156 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/SoccerWall.shader |
| Particles/Standard Unlit | BaseScene CanyonIsland DesertIsland IslandIsland TheEther TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 7 | 49 | 2,552 | 5 | 26 | 15,464 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Debug/simpleHue | BaseScene | 1 | 9 | 2,438 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/Special/simpleHue.shader |
| Unlit/ComeToMe2 | BaseScene DesertIsland IslandIsland TheEther TutorialIsland ValhallaIsland ValleyIsland | 2 | 74 | 2,400 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/comeToMe.shader |
| Unlit/normal | BaseScene TheEther | 1 | 3 | 2,304 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/normal.shader |
| Unlit/OutlineSphere | TutorialIsland | 1 | 3 | 2,304 | 1 | 4 | 1 |  |  | 1 | 0 | Assets/Resources/Shaders/Special/OutlineSphere.shader |
| Islands/Cave/CrystalUncollected | CaveIsland | 1 | 41 | 2,132 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/ISLANDS/Cave/Shaders/Cave_Inside_CrystalUnCollected.shader |
| FantasyCrystals/TrippyCrystal1 | CanyonIsland IslandIsland TheEther TutorialIsland | 1 | 6 | 1,584 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/TrippyCrystal1.shader |
| Volumetric/CloudsOnShape | MountainIsland TheEther ValleyIsland | 2 | 65 | 1,536 | 3 | 4 | 2 |  | y | 0 | 0 | Assets/Plugins/SebClouds/Resources/Shaders/CloudOnShape.shader |
| Unlit/RingShader | BaseScene IslandIsland TheEther TutorialIsland ValhallaIsland | 1 | 74 | 1,336 | 1 | 4 | 1 |  |  | 1 | 0 | Assets/Resources/Shaders/Special/RingShader.shader |
| Standard (Specular setup) | BaseScene IslandIsland TheEther TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 3 | 23 | 960 | 5 | 37 | 670,452 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Unlit/SkyboxTest | BaseScene | 1 | 1 | 768 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/Debug/SkyboxTest.shader |
| Custom/triNoiseNormal1 | BaseScene | 1 | 1 | 768 | 1 | 25 | 785 |  |  | 0 | 0 | Assets/Resources/Shaders/UnityBased/triNoiseNormal1.shader |
| Debug/ShardToggleGroupDebug | CaveIsland | 1 | 1 | 768 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/Debug/ShardToggleGroupDebug.shader |
| Unlit/Sun | IslandIsland | 1 | 1 | 768 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/Sun.shader |
| Hidden/InternalErrorShader | TheEther | 1 | 1 | 768 | 3 | 7 | 0 |  |  | 0 | 0 | Library/unity default resources |
| FantasyCrystals/ShardShader_Ether | BaseScene | 1 | 2 | 656 | 1 | 25 | 785 |  |  | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/ShardShader_Ether.shader |
| Volumetric/traceWithWater | ValleyIsland | 1 | 8 | 656 | 2 | 25 | 785 |  | y | 0 | 0 | Assets/Resources/Shaders/raytraceShaders/waterWithTrace.shader |
| Battlehub/Wireframe | BaseScene | 1 | 1 | 636 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Plugins/Battlehub/Wireframe/Shaders/Wireframe.shader |
| Wren/pulse | BaseScene TheEther | 1 | 3 | 400 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/pulse.shader |
| VR/SpatialMapping/Wireframe | IslandIsland | 1 | 1 | 200 | 1 | 4 | 1 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| water/trace | TutorialIsland | 1 | 1 | 200 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Resources/Shaders/raytraceShaders/waterShader 1.shader |
| Unlit/Texture | TheEther | 1 | 1 | 200 | 1 | 7 | 4 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Unlit/selector | BaseScene | 1 | 3 | 170 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/selectorShader.shader |
| FantasyCrystals/PortalMaterial | CaveIsland IslandIsland TheEther TutorialIsland ValhallaIsland | 1 | 8 | 156 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/PortalMaterial.shader |
| Unlit/Cloud | BaseScene TheEther | 1 | 12 | 144 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/raytraceShaders/Cloud.shader |
| Unlit/raceBand | TheEther | 1 | 11 | 132 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/raceBand.shader |
| Custom/CrystalDropLine | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland ValleyIsland | 1 | 49 | 98 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/CrystalDropShaders/CrystalDropLine.shader |
| Unlit/Water1 | TheEther | 1 | 1 | 80 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/Water1.shader |
| FantasyCrystals/TrippyCrystal2 | TheEther | 1 | 5 | 60 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/TrippyCrystal2.shader |
| FantasyCrystals/TextureBased | BaseScene TheEther | 1 | 3 | 36 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/TextureSampleBased.shader |
| FantasyCrystals/ShaderFancy3 | BaseScene | 1 | 1 | 24 | 1 | 25 | 785 |  |  | 0 | 0 | Assets/Plugins/FantasyCrystal/Shaders/ShaderFancy3.shader |
| Unlit/uvDiscardBox | TheEther | 1 | 2 | 24 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/uvDiscardBox.shader |
| Unlit/iconShader | BaseScene | 3 | 3 | 6 | 1 | 4 | 1 |  |  | 0 | 0 | Assets/Resources/Shaders/iconShaders/iconShader.shader |
| Unlit/startRingShader | TheEther | 1 | 2 | 4 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/startRingShader.shader |
| Unlit/showDepthMap | BaseScene | 1 | 1 | 2 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/PostProcessing/PlaceParticlesOnDepthMap/showDepthMap.shader |
| Sprites/Diffuse | BaseScene | 1 | 1 | 2 | 3 | 19 | 96 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| SYSTEMS/MagnitizeShader | BaseScene | 1 | 1 | 2 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/SYSTEMS/Magnetize/MagnitizeShader.shader |
| Unlit/Transparent | TheEther ValleyIsland | 2 | 245 | 2 | 1 | 7 | 4 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| TextMeshPro/Distance Field | BaseScene CanyonIsland CaveIsland IslandIsland TheEther TreeIsland TutorialIsland ValhallaIsland | 1 | 209 | 0 | 1 | 11 | 72 |  |  | 5 | 0 | Assets/Plugins/TextMesh Pro/Resources/Shaders/TMP_SDF.shader |
| Sprites/Default | BaseScene IslandIsland TheEther TreeIsland TutorialIsland ValhallaIsland | 1 | 14 | 0 | 1 | 7 | 8 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Legacy Shaders/Particles/VertexLit Blended | BaseScene TheEther | 1 | 8 | 0 | 1 | 9 | 12 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| GUI/Text Shader | BaseScene TheEther | 2 | 5 | 0 | 1 | 4 | 0 |  |  | 0 | 0 | Library/unity default resources |
| Nature/SpeedTree | BaseScene TheEther | 1 | 3 | 0 | 6 | 33 | 21,715 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Legacy Shaders/Particles/Alpha Blended Premultiply | BaseScene CaveIsland DesertIsland IslandIsland TheEther TutorialIsland ValhallaIsland | 2 | 268 | 0 | 1 | 5 | 2 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Unlit/tutorialText | BaseScene TheEther | 1 | 36 | 0 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/UnityBased/tutorialText.shader |
| World/SparklesForever | BaseScene TutorialIsland | 2 | 10 | 0 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/Shaders/QuillShaders/SparklesForever.shader |
| Islands/Forest/Skybox | BaseScene TheEther | 1 | 0 | 0 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Resources/ISLANDS/Forest/Shaders/Forest_Skybox_Shader.shader |
| Unlit/CrystalFill | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TheEther TreeIsland ValleyIsland | 3 | 14 | 0 | 1 | 7 | 4 |  |  | 1 | 0 | Assets/Resources/Shaders/Special/CrystalFill.shader |
| Legacy Shaders/Particles/Additive | CanyonIsland | 2 | 9 | 0 | 1 | 8 | 8 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Unlit/quillTerrain | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 1 | 12 | 0 | 1 | 25 | 800 |  |  | 4 | 0 | Assets/Resources/Shaders/QuillShaders/terrainQuill.shader |
| Nature/Terrain/Standard | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TheEther TreeIsland TutorialIsland ValhallaIsland ValleyIsland | 1 | 10 | 0 | 7 | 28 | 9,624 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Islands/Canyon/Terrain | CanyonIsland | 1 | 1 | 0 | 1 | 25 | 800 |  |  | 4 | 0 | Assets/Resources/ISLANDS/Canyon/Shaders/Canyon_Terrain_Shader.shader |
| Skybox/Cubemap | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland ValhallaIsland ValleyIsland | 1 | 0 | 0 | 1 | 4 | 1 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Islands/Cave/Terrain | CaveIsland | 1 | 1 | 0 | 2 | 12 | 18 |  |  | 1 | 0 | Assets/Resources/ISLANDS/Cave/Shaders/Cave_Terrain_Shader.shader |
| Islands/Island/Terrain | IslandIsland | 1 | 2 | 0 | 2 | 12 | 18 |  |  | 1 | 0 | Assets/Resources/ISLANDS/Island/Shaders/Island_Terrain_Shader.shader |
| TextMeshPro/Mobile/Distance Field | IslandIsland | 1 | 1 | 0 | 1 | 9 | 24 |  |  | 4 | 0 | Assets/Plugins/TextMesh Pro/Resources/Shaders/TMP_SDF-Mobile.shader |
| World/SparklesPickup | IslandIsland TutorialIsland | 1 | 58 | 0 | 1 | 25 | 800 |  |  | 3 | 0 | Assets/Resources/Shaders/QuillShaders/SparklesPickup.shader |
| Islands/Forest/Terrain | TreeIsland | 1 | 1 | 0 | 2 | 12 | 18 |  |  | 1 | 0 | Assets/Resources/ISLANDS/Forest/Shaders/Forest_Terrain_Shader.shader |
| Legacy Shaders/Diffuse | TutorialIsland | 1 | 1 | 0 | 4 | 25 | 784 |  |  | 0 | 0 | Resources/unity_builtin_extra |
| Terrain/mainIslandSkybox1 | TutorialIsland | 1 | 0 | 0 | 2 | 4 | 1 |  | y | 0 | 0 | Assets/Resources/Shaders/UnityBased/Skybox2.shader |
| Unlit/quillTerrain_8Biome | ValleyIsland | 1 | 1 | 0 | 1 | 25 | 800 |  |  | 4 | 0 | Assets/Resources/Shaders/QuillShaders/terrainQuill_8Biome.shader |
| TextMeshPro/Distance Field On Top | TheEther | 1 | 41 | 0 | 1 | 11 | 72 |  |  | 5 | 0 | Assets/Resources/Shaders/Special/TMP_SDF_OnTop.shader |
| Rewired/UI/ColorShift | TheEther | 1 | 1 | 0 | 1 | 4 | 1 |  |  | 0 | 0 | Assets/Plugins/Rewired/Extras/TouchControls/Shaders/ColorShift.shader |

## Textures referenced by scene materials: 80, 290.4 MB (GPU, editor-platform estimate)

| MB | size | format | mips | readable | maxSize | compression | crunch | scenes | used by | asset |
|---:|---|---|---|---|---:|---|---|---|---|---|
| 85.33 | 8192x8192 | BC7 | 14 |  | 8192 | CompressedHQ |  | CaveIsland IslandIsland TreeIsland | terrainMat:Cave_Terrain_Shader mat:Island_Terrain_Shader terrainMat:Island_Terrain_Shader terrainMat:Forest_Terrain_Shader | Assets/Resources/ISLANDS/Island/WorldMachineData/island_island_5_7_2025_Detail 1.png |
| 32.00 | 2048x2048 | BC7 | 12 |  | 2048 | CompressedHQ |  | BaseScene TheEther | skybox | Assets/Plugins/MilkyWay/Texture/MilkyWayPanorama8K.jpg |
| 24.00 | 1024x1024 | RGBA32 | 1 |  |  |  |  | BaseScene CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | skybox | Assets/Resources/Skybox/skyboxCubemap.cubemap |
| 10.67 | 4096x4096 | DXT1 | 13 |  | 4096 | Compressed |  | CaveIsland IslandIsland TreeIsland | terrainMat:Cave_Terrain_Shader mat:Island_Terrain_Shader terrainMat:Island_Terrain_Shader terrainMat:Forest_Terrain_Shader | Assets/Resources/ISLANDS/Island/WorldMachineData/island_island_5_7_2025_Detail.png |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | BaseScene CaveIsland IslandIsland TutorialIsland ValhallaIsland TheEther | mat:wrenCompassTip mat:wrenCompassBAse mat:targetablePointTip mat:targetablePointBase | Assets/Textures/IMG_0010.png |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CanyonIsland | mat:fireball | Assets/Plugins/EffectExamples/FireExplosionEffects/Textures/Fireball.tif |
| 5.33 | 2048x2048 | DXT5 | 12 | y | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainMat:quillTerrain terrainMat:Canyon_Terrain_Shader | Assets/Textures/colorMapMainIsland1.png |
| 5.33 | 2048x2048 | BC7 | 12 |  | 2048 | CompressedHQ |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Sand_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Sand_Normal.tif |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Sand_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Sand_MaskMap.tif |
| 5.33 | 2048x2048 | BC7 | 12 |  | 2048 | CompressedHQ |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Pebbles_C_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Pebbles_C_Normal.tif |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Pebbles_C_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Pebbles_C_MaskMap.tif |
| 5.33 | 2048x2048 | BC7 | 12 |  | 2048 | CompressedHQ |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Muddy_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Snow_Normal.tif |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Muddy_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Muddy_MaskMap.tif |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Heather_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Heather_MaskMap.tif |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CaveIsland IslandIsland TreeIsland | terrainMat:Cave_Terrain_Shader mat:Island_Terrain_Shader terrainMat:Island_Terrain_Shader terrainMat:Forest_Terrain_Shader | Assets/Resources/ISLANDS/Island/WorldMachineData/normalsAndAO.png |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CaveIsland IslandIsland TreeIsland | terrainMat:Cave_Terrain_Shader mat:Island_Terrain_Shader terrainMat:Island_Terrain_Shader terrainMat:Forest_Terrain_Shader | Assets/Resources/ISLANDS/Island/WorldMachineData/waterFlowMask IslandIsland2 Water Flowmap 4097.png |
| 5.33 | 2048x2048 | DXT5 | 12 |  | 2048 | Compressed |  | CaveIsland IslandIsland TreeIsland | terrainMat:Cave_Terrain_Shader mat:Island_Terrain_Shader terrainMat:Island_Terrain_Shader terrainMat:Forest_Terrain_Shader | Assets/PostProcessing/PlaceParticlesOnDepthMap/old-books/textures/016_BooksPaper_low_DefaultMaterial_BaseCol.png |
| 5.33 | 2048x2048 | BC7 | 12 |  | 2048 | CompressedHQ |  | TreeIsland | terrainMat:Forest_Terrain_Shader | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Muddy_Normal.tif |
| 2.73 | 2048x1400 | DXT5 | 1 |  | 2048 | Compressed |  | BaseScene TheEther | mat:tutorialText | Assets/Textures/wrenTut_cameraGround.png |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | BaseScene CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | mat:Island_Model_Shader mat:quillMainIslandShader mat:CanyonTempleShader mat:Desert_Model_Shader | Assets/Plugins/FantasyLight/Textures/grid.png |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | BaseScene DesertIsland IslandIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | mat:comeToMe2 | Assets/Textures/spriteSprite.png |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | CanyonIsland | mat:fireball | Assets/Plugins/EffectExamples/FireExplosionEffects/Textures/FireBallEmission.tif |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | CanyonIsland | mat:FlameRoundYellowParticle | Assets/Plugins/EffectExamples/FireExplosionEffects/Textures/FlameRoundParticleSheet.tif |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | CanyonIsland | mat:FlameParticle | Assets/Plugins/EffectExamples/FireExplosionEffects/Textures/FlameParticleSheet.tif |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainMat:quillTerrain terrainMat:Canyon_Terrain_Shader | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Black_Sand_BaseColor.tif |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Sand_TerrainLayer | Assets/Plugins/TerrainSampleAssets/Textures/Terrain/Sand_BaseColor.tif |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | TreeIsland | terrainMat:Forest_Terrain_Shader | Assets/Resources/ISLANDS/Forest/Tree Island_TopDown_2048.png |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | ValleyIsland | terrainMat:terrainQuill_8Biome | Assets/Terrains/valleyIslandGood DataInfo 4096.png |
| 2.67 | 2048x2048 | DXT1 | 12 |  | 2048 | Compressed |  | TheEther | mat:GridLess mat:grid | Assets/Plugins/FantasyCrystal/Textures/grid.png |
| 1.33 | 512x2048 | DXT5 | 12 |  | 2048 | Compressed |  | ValleyIsland | mat:MyTreeBoard | Assets/Models/plantModels/BillboardTests/Texture.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | BaseScene CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | mat:Island_Model_Shader mat:quillMainIslandShader mat:CanyonTempleShader mat:Desert_Model_Shader | Assets/Plugins/EffectExamples/Magic Effects/Textures/IceNormals.tif |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | BaseScene CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | mat:Island_Model_Shader mat:quillMainIslandShader mat:CanyonTempleShader terrainMat:Cave_Terrain_Shader | Assets/Plugins/FantasyTree/textures/painterly2.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 1024 | Compressed |  | BaseScene CaveIsland IslandIsland TutorialIsland ValhallaIsland TheEther | mat:wrenCompassTip mat:wrenCompassBAse mat:targetablePointTip mat:targetablePointBase | Assets/Plugins/Standard Assets/Environment/SpeedTree/Conifer/Conifer_Desktop_Atlas_Billboards.tga |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | BaseScene | mat:ring | Assets/Textures/ring1.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | BaseScene | mat:PlaceBeacon | Assets/Textures/addBeacon 1.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | BaseScene | mat:MoveToLocation | Assets/Textures/TeleportToLocation.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | BaseScene | mat:RemoveBeacon | Assets/Textures/removeBeacon.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | mat:Temple Crystal human terrainLayer:Pebbles_C_TerrainLayer mat:Cave_Inside_CrystalUncollected mat:Cave_Inside_CrystalCollected | Assets/ImmatFull/Shaders/Full/FishScene/MAterials/painterly2.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | CanyonIsland CaveIsland IslandIsland TutorialIsland | mat:Temple Crystal human mat:Cave_Inside_CrystalUncollected mat:Cave_Inside_CrystalCollected mat:Cave_Inside | Assets/Plugins/ToonSketchShaderPack/Textures/painterly2_normalSharp.png |
| 1.33 | 1024x1024 | BC7 | 11 |  | 2048 | CompressedHQ |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainMat:quillTerrain terrainMat:Canyon_Terrain_Shader | Assets/Plugins/TerrainSampleAssets/Textures/Details/BushDry_BaseColor.tif |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainMat:quillTerrain terrainMat:Canyon_Terrain_Shader | Assets/Models/plantModels/Textures/grassNormalSeemless.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Muddy_TerrainLayer terrainMat:terrainQuill_8Biome | Assets/Textures/Painterly2.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Heather_TerrainLayer | Assets/Plugins/ToonSketchShaderPack/Textures/PainterlyMaps/painterly1.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 1024 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | terrainLayer:Heather_TerrainLayer | Assets/Plugins/Standard Assets/Environment/TerrainAssets/SurfaceTextures/MudRockyNormals.bmp |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | ValleyIsland | mat:LakePondFinal | Assets/Plugins/Crest/Crest/Textures/WaveNormals/WaveNormals.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | ValleyIsland | terrainMat:terrainQuill_8Biome | Assets/ImmatFull/Shaders/Full/FishScene/MAterials/painterly1.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | ValleyIsland | terrainMat:terrainQuill_8Biome | Assets/Plugins/ToonSketchShaderPack/Textures/PainterlyMaps/painterly2.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | TheEther | mat:FadeUV_Pulse mat:FadeUV | Assets/Plugins/EffectExamples/Misc Effects/Textures/Clouds.tif |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | TheEther | mat:unlit3 | Assets/Textures/feather1.png |
| 1.33 | 1024x1024 | DXT5 | 11 |  | 2048 | Compressed |  | TheEther | mat:cuttofDiffuse | Assets/Textures/ring2.png |
| 1.00 | 1024x1024 | Alpha8 | 1 |  |  |  |  | IslandIsland | mat:LiberationSans SDF Material | Assets/Plugins/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset |
| 0.67 | 1024x1024 | DXT1 | 11 |  | 2048 | Compressed |  | BaseScene TheEther | mat:PurpleTexture | Assets/Plugins/FantasyCrystal/Textures/Rock033_1K_Color.png |
| 0.67 | 1024x1024 | DXT1 | 11 |  | 2048 | Compressed |  | BaseScene TheEther | skybox | Assets/Models/plantModels/Textures/grassColorSeemless.jpg |
| 0.67 | 1024x1024 | DXT1 | 11 |  | 2048 | Compressed |  | TheEther | mat:Opal2 | Assets/Plugins/FantasyCrystal/Textures/Metal019_1K_Roughness.png |
| 0.33 | 256x1024 | DXT5 | 11 |  | 1024 | Compressed |  | BaseScene TheEther | mat:Branches_1 | Assets/Plugins/Standard Assets/Environment/SpeedTree/Conifer/ConiferBark_Normal.tga |
| 0.33 | 512x512 | DXT5 | 10 |  | 2048 | Compressed |  | BaseScene IslandIsland TutorialIsland ValhallaIsland TheEther | mat:RingMat | Assets/Plugins/EffectExamples/WeaponEffects/Textures/SandDecalNormal.tif |
| 0.33 | 512x512 | DXT5 | 10 |  | 2048 | Compressed |  | CaveIsland IslandIsland TutorialIsland ValhallaIsland TheEther | mat:quillTriplanarFade | Assets/Plugins/EffectExamples/WaterEffects/Textures/CloudsParticleSheet.tif |
| 0.33 | 512x512 | DXT5 | 10 |  | 1024 | Compressed |  | CaveIsland IslandIsland TutorialIsland ValhallaIsland TheEther | mat:quillTriplanarFade mat:QuillTriplanarLava mat:quillTriplanar | Assets/Plugins/Standard Assets/Effects/TessellationShaders/Textures/CliffNormals.png |
| 0.33 | 512x512 | DXT5 | 10 |  | 2048 | Compressed |  | TheEther | mat:Twinkle | Assets/Plugins/EffectExamples/Smoke & Steam Effects/Textures/Twinkle.png |
| 0.25 | 512x512 | Alpha8 | 1 |  |  |  |  | BaseScene CanyonIsland CaveIsland IslandIsland TreeIsland TutorialIsland ValhallaIsland TheEther | mat:Texturina-VariableFont_opsz,wght SDF Material | Assets/Resources/XTRAS/Texturina-VariableFont_opsz,wght SDF.asset |
| 0.25 | 512x512 | Alpha8 | 1 |  |  |  |  | TheEther | mat:Texturina-VariableFont_opsz,wght SDF Material | Assets/Resources/XTRAS/Texturina-VariableFont_opsz,wght SDF 1.asset |
| 0.17 | 256x1024 | DXT1 | 11 |  | 1024 | Compressed |  | BaseScene TheEther | mat:Branches_1 | Assets/Plugins/Standard Assets/Environment/SpeedTree/Conifer/ConiferBark.tga |
| 0.17 | 512x512 | DXT1 | 10 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | mat:auburn mat:QuillTriplanarLava | Assets/Plugins/Crest/Crest/Textures/Caustics/Caustics_tex_color.png |
| 0.17 | 512x512 | DXT1 | 10 |  | 2048 | Compressed |  | ValleyIsland | mat:LakePondFinal | Assets/Plugins/Crest/Crest/Textures/Foam2.png |
| 0.13 | 128x128 | BC6H | 8 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValleyIsland TheEther | mat:PortalShader | Assets/Scenes/OldScenes/NewMap/ReflectionProbe-0.exr |
| 0.08 | 2048x64 | DXT1 | 12 |  | 2048 | Compressed |  | CanyonIsland CaveIsland TutorialIsland | mat:Temple Crystal human mat:Cave_Inside_CrystalUncollected mat:Cave_Inside_CrystalCollected mat:Cave_Inside | Assets/Plugins/ToonSketchShaderPack/Textures/ColorMaps/zucconiSpectrum2.png |
| 0.08 | 256x256 | DXT5 | 9 |  | 2048 | Compressed |  | BaseScene TheEther | mat:DustMoteParticle | Assets/Plugins/EffectExamples/Misc Effects/Textures/DustMoteParticle.png |
| 0.08 | 256x256 | DXT5 | 9 |  | 2048 | Compressed |  | BaseScene TheEther | mat:ElectricalSparks | Assets/Plugins/EffectExamples/Misc Effects/Textures/SparkParticle.tif |
| 0.06 | 256x256 | Alpha8 | 1 |  |  |  |  | BaseScene TheEther | mat:Font Material | Library/unity default resources |
| 0.06 | 256x256 | Alpha8 | 1 |  |  |  |  | TheEther | mat:Font Material | Assets/Plugins/TextMesh Pro/Fonts/LiberationSans.ttf |
| 0.04 | 256x256 | DXT1 | 9 |  | 2048 | Compressed |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValleyIsland TheEther | mat:PortalShader | Assets/Plugins/OceanFinal_1/Water Normal.png |
| 0.03 | 256x256 | DXT1 | 1 |  | 2048 | Compressed |  | TheEther | mat:quillTriplanar | Assets/Plugins/SebClouds/Resources/Blue/LDR_LLL1_0.png |
| 0.02 | 128x128 | DXT5 | 8 | y | 256 | Compressed |  | TutorialIsland | mat:waterShader | Assets/Plugins/Standard Assets/Environment/Water/Water4/Textures/SmallWaves.png |
| 0.02 | 64x64 | RGBA32 | 7 |  |  |  |  | BaseScene DesertIsland IslandIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | mat:Default-ParticleSystem | Resources/unity_builtin_extra |
| 0.02 | 64x64 | RGBA32 | 7 |  |  |  |  | BaseScene CanyonIsland DesertIsland TheEther | mat:Default-Particle mat:EmbersParticle mat:Embers | Resources/unity_builtin_extra |
| 0.02 | 64x64 | RGB24 | 7 |  |  |  |  | BaseScene DesertIsland TutorialIsland ValleyIsland TheEther | mat:Test1 | Resources/unity_builtin_extra |
| 0.01 | 128x128 | DXT1 | 8 |  | 256 | Compressed |  | TutorialIsland | mat:TutorialIsland_Model | Assets/Plugins/Standard Assets/Effects/Projectors/Textures/Grid.psd |
| 0.01 | 64x64 | DXT5 | 7 |  | 1024 | Compressed |  | BaseScene | mat:MagnitizeShader | Assets/Plugins/Rewired/Extras/ControlMapper/Images/icon-invert.png |
| 0.00 | 256x16 | DXT1 | 9 |  | 2048 | Compressed |  | ValleyIsland | mat:Blue Clouds | Assets/Plugins/ToonSketchShaderPack/Textures/ColorMaps/blueFade.png |
| 0.00 | 256x8 | DXT1 | 9 |  | 2048 | Compressed |  | MountainIsland ValleyIsland TheEther | mat:Clouds1 | Assets/Textures/ColorMaps/IMG_0557.PNG |

(top 80 shown, full list in textures.csv)

- Uncompressed (RGBA32/RGB24/ARGB32/RGBAFloat/RGBAHalf): 4
- Read/Write enabled: 2 (5.4 MB, doubled in RAM)
- No mipmaps (on 3D materials causes shimmer + cache misses): 8
- 4K or larger: 2

## Meshes: 943 unique, 3,507.9 MB

| tris | verts | instances | tris x inst | MB | readable | 32-bit idx | compression | scenes | asset |
|---:|---:|---:|---:|---:|---|---|---|---|---|
| 42,742 | 30,758 | 305 | 13,036,310 | 4.48 | y |  | Off | TheEther | Assets/Models/plantModels/grassText1.fbx :: grass_01.001 |
| 10,412 | 17,977 | 895 | 9,318,740 | 2.45 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/coralBranching_9_17_2022.fbx :: coralBranching_LOD0 |
| 286,989 | 315,911 | 27 | 7,748,703 | 37.90 |  | y | Off | CaveIsland IslandIsland TutorialIsland ValhallaIsland ValleyIsland | Assets/Models/WesWrenAssets/City/building3.fbx :: building_02.001 |
| 13,210 | 16,236 | 438 | 5,785,980 | 2.26 | y |  | Off | ValleyIsland TheEther | Assets/Models/plantModels/Trees/shrub3_lod.fbx :: shrub_LOD0 |
| 21,430 | 31,596 | 267 | 5,721,810 | 4.34 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland | Assets/Resources/ISLANDS/Desert/Models/Old/coralMassive_9_17_2022.fbx :: coralMassive_LOD0 |
| 254,503 | 341,898 | 22 | 5,599,066 | 39.74 |  | y | Off | CaveIsland IslandIsland TutorialIsland ValhallaIsland ValleyIsland | Assets/Models/WesWrenAssets/City/building2.fbx :: building_03.001 |
| 15,460 | 20,853 | 285 | 4,406,100 | 2.88 | y |  | Off | ValleyIsland | Assets/Models/plantModels/Trees/oak3_lod.fbx :: oak_LOD0 |
| 2,371,278 | 1,610,794 | 1 | 2,371,278 | 263.20 |  | y | Off | TreeIsland | Assets/Models/WesTests/isaac_tree_04092024/isaac_tree_04092024.fbx :: leaves |
| 4,372 | 7,144 | 438 | 1,914,936 | 0.98 | y |  | Off | ValleyIsland TheEther | Assets/Models/plantModels/Trees/shrub3_lod.fbx :: shrub_LOD1 |
| 1,787,716 | 1,927,380 | 1 | 1,787,716 | 290.90 |  | y | Off | IslandIsland | Assets/Models/lighthouseExtra/isaac_lighthouse_01.fbx :: NewLayer2 |
| 1,991 | 4,595 | 895 | 1,781,945 | 0.62 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/coralBranching_9_17_2022.fbx :: coralBranching_LOD1 |
| 7,019 | 10,470 | 247 | 1,733,693 | 1.44 | y |  | Off | ValleyIsland TheEther | Assets/Models/plantModels/Trees/BIRCH_2.fbx :: birch_LOD0 |
| 1,526,268 | 1,682,007 | 1 | 1,526,268 | 253.09 |  | y | Off | TheEther | Assets/Models/Ether/isaac_gates_09252021/isaac_gates_09252021.fbx :: base_0000 |
| 153,173 | 173,794 | 9 | 1,378,557 | 20.74 |  | y | Off | CaveIsland IslandIsland TutorialIsland ValhallaIsland ValleyIsland | Assets/Models/WesWrenAssets/City/building1.fbx :: building_01.001 |
| 6,566 | 5,127 | 198 | 1,300,068 | 0.74 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/brokenBoat_9_17_2022.fbx :: brokenBoat_LOD0 |
| 2,838 | 3,697 | 450 | 1,277,100 | 0.40 |  |  | Off | TreeIsland | Assets/Resources/ISLANDS/Forest/Models/grass_02.fbx :: grass_02_LOD0 |
| 4,416 | 9,110 | 267 | 1,179,072 | 1.23 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland | Assets/Resources/ISLANDS/Desert/Models/Old/coralMassive_9_17_2022.fbx :: coralMassive_LOD1 |
| 1,162,018 | 916,536 | 1 | 1,162,018 | 117.50 |  | y | Off | DesertIsland | Assets/Resources/ISLANDS/Desert/Models/Main.fbx :: shipcoral_LOD0 |
| 3,782 | 5,625 | 285 | 1,077,870 | 0.77 | y |  | Off | ValleyIsland | Assets/Models/plantModels/Trees/oak3_lod.fbx :: oak_LOD1 |
| 4,003 | 5,557 | 247 | 988,741 | 0.77 | y |  | Off | ValleyIsland TheEther | Assets/Models/plantModels/Trees/BIRCH_2.fbx :: birch_LOD1 |
| 943,572 | 497,945 | 1 | 943,572 | 63.39 |  | y | Off | CanyonIsland | Assets/Resources/ISLANDS/Canyon1/Models/Maze.fbx :: Maze_LOD0 |
| 16,962 | 12,596 | 55 | 932,910 | 1.83 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/brokenGalley_9_17_2022.fbx :: brokenGalley_LOD0 |
| 914,872 | 1,018,219 | 1 | 914,872 | 153.00 |  | y | Off | TreeIsland | Assets/Models/WesTests/isaac_tree_04092024/isaac_tree_04092024.fbx :: trunk |
| 768 | 515 | 1143 | 877,824 | 0.07 | y |  |  | BaseScene CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | Library/unity default resources :: Sphere |
| 3,784 | 6,265 | 210 | 794,640 | 0.86 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/coralRocks_9_17_2022.fbx :: coralRocks_LOD0 |
| 3,651 | 2,933 | 198 | 722,898 | 0.42 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/brokenBoat_9_17_2022.fbx :: brokenBoat_LOD1 |
| 32,000 | 31,097 | 22 | 704,000 | 4.40 |  |  | Off | CanyonIsland CaveIsland IslandIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | Assets/Models/EnviornmentObjects/twins_16.fbx :: 5 |
| 1,431 | 2,903 | 456 | 652,536 | 0.39 | y |  | Off | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | Assets/Models/plantModels/Trees/shrub3_lod.fbx :: shrub_LOD2 |
| 8,691 | 7,278 | 75 | 651,825 | 1.04 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland | Assets/Resources/ISLANDS/Desert/Models/Old/propeller_9_17_2022.fbx :: propeller_LOD0 |
| 16,930 | 28,918 | 37 | 626,410 | 3.95 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/whaleSkeleton_9_17_2022.fbx :: whaleSkeleton_LOD0 |
| 608,280 | 792,817 | 1 | 608,280 | 116.75 |  | y | Off | IslandIsland | Assets/Models/lighthouseExtra/lighthouseFull_400k.fbx :: NewLayer2.001 |
| 1,034 | 1,510 | 586 | 605,924 | 0.21 |  |  | Off | CanyonIsland IslandIsland TutorialIsland ValleyIsland TheEther | Assets/Resources/ISLANDS/Mountain/Models/cypress.fbx :: cypress_LOD0 |
| 25,516 | 76,548 | 21 | 535,836 | 4.67 | y | y |  | DesertIsland TutorialIsland ValleyIsland TheEther | Assets/Plugins/FantasyCrystal/SavedCrystals/CRYSTAL_1351665.asset :: CRYSTAL_1351665 |
| 525,296 | 289,208 | 1 | 525,296 | 36.30 |  | y | Off | CanyonIsland | Assets/Resources/ISLANDS/Canyon1/Models/temple__ColumnGroupLarge.fbx :: temple__ColumnGroupLarge_LOD0 |
| 832 | 550 | 579 | 481,728 | 0.07 | y |  |  | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | Library/unity default resources :: Capsule |
| 477,046 | 265,622 | 1 | 477,046 | 33.21 |  | y | Off | CanyonIsland | Assets/Resources/ISLANDS/Canyon1/Models/temple__StairGroupLarge.fbx :: temple__StairGroupLarge_LOD0 |
| 465,114 | 347,001 | 1 | 465,114 | 45.06 |  | y | Off | TreeIsland | Assets/Resources/ISLANDS/Forest/Models/ChurchMain.fbx :: ChurchMain_LOD0 |
| 504 | 1,244 | 895 | 451,080 | 0.17 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/coralBranching_9_17_2022.fbx :: coralBranching_LOD2 |
| 222,654 | 228,458 | 2 | 445,308 | 34.73 |  | y | Off | TheEther | Assets/Models/Ether/isaac_gates_09252021/isaac_gates_09252021.fbx :: center_00_0000 |
| 423,570 | 156,082 | 1 | 423,570 | 29.94 |  | y | Off | DesertIsland | Assets/Resources/ISLANDS/Desert/Models/landmass_01.001.fbx :: landmass_01.001 |
| 401,440 | 292,014 | 1 | 401,440 | 38.15 |  | y | Off | DesertIsland | Assets/Resources/ISLANDS/Desert/Models/whale.fbx :: whale_LOD0 |
| 383,586 | 340,426 | 1 | 383,586 | 52.93 |  | y | Off | TheEther | Assets/Models/Ether/isaac_gates_09252021/isaac_gates_09252021.fbx :: gate_005_0000 |
| 375,918 | 421,493 | 1 | 375,918 | 63.27 |  | y | Off | CaveIsland | Assets/Models/WesTests/isaac_cave_04012024/isaac_cave_04012024.fbx :: NewLayer1 |
| 120,988 | 101,264 | 3 | 362,964 | 12.81 |  | y | Off | TreeIsland | Assets/Resources/ISLANDS/Forest/Models/Leaves.008.fbx :: Leaves.008_LOD0 |
| 39,158 | 65,064 | 9 | 352,422 | 8.89 |  |  | Off | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland | Assets/Models/Old/Most_MonolithDecimateTest_Lower 1.fbx :: most.002 |
| 1,284 | 3,022 | 267 | 342,828 | 0.41 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland | Assets/Resources/ISLANDS/Desert/Models/Old/coralMassive_9_17_2022.fbx :: coralMassive_LOD2 |
| 342,154 | 266,916 | 1 | 342,154 | 34.31 |  | y | Off | TreeIsland | Assets/Resources/ISLANDS/Forest/Models/ChurchTower_03.fbx :: ChurchTower_03_LOD0 |
| 6,302 | 4,937 | 54 | 340,308 | 0.71 |  |  | Off | DesertIsland IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Canyon/Models/halfColumn.fbx :: halfColumn_LOD0 |
| 1,353 | 2,358 | 247 | 334,191 | 0.32 | y |  | Off | ValleyIsland TheEther | Assets/Models/plantModels/Trees/BIRCH_2.fbx :: birch_LOD2 |
| 333,748 | 290,173 | 1 | 333,748 | 45.28 |  | y | Off | TheEther | Assets/Models/Ether/gate_005_0000.001.fbx :: gate_005_0000.001_LOD0 |
| 19,994 | 28,193 | 16 | 319,904 | 3.89 |  |  | Off | CanyonIsland CaveIsland DesertIsland IslandIsland MountainIsland TreeIsland TutorialIsland ValhallaIsland ValleyIsland TheEther | Assets/Models/EnviornmentObjects/baseGate.fbx :: BaseGate_LOD0 |
| 301,462 | 166,057 | 1 | 301,462 | 20.84 |  | y | Off | CanyonIsland | Assets/Resources/ISLANDS/Canyon1/Models/temple__ColumnDouble.002.fbx :: temple__ColumnDouble.002_LOD0 |
| 299,194 | 183,133 | 1 | 299,194 | 30.60 |  | y | Off | TreeIsland | Assets/Models/WesTests/isaac_tree_04092024/isaac_tree_04092024.fbx :: houses |
| 99,384 | 54,966 | 3 | 298,152 | 5.75 |  |  | Off | CanyonIsland | Assets/Resources/ISLANDS/Canyon1/Models/temple__Ceiling.fbx :: temple__Ceiling_LOD0 |
| 277,912 | 153,432 | 1 | 277,912 | 19.24 |  | y | Off | CanyonIsland | Assets/Resources/ISLANDS/Canyon1/Models/temple__ArchDouble.fbx :: temple__ArchDouble_LOD0 |
| 268,044 | 317,207 | 1 | 268,044 | 47.28 |  | y | Off | TheEther | Assets/Models/Ether/isaac_gates_09252021/isaac_gates_09252021.fbx :: envrocks_00_0000 |
| 266,248 | 163,134 | 1 | 266,248 | 22.28 |  | y | Off | TreeIsland | Assets/Resources/ISLANDS/Forest/Models/ground.fbx :: Ground_LOD0 |
| 1,225 | 2,484 | 210 | 257,250 | 0.34 |  |  | Off | IslandIsland TutorialIsland ValhallaIsland TheEther | Assets/Resources/ISLANDS/Desert/Models/Old/coralRocks_9_17_2022.fbx :: coralRocks_LOD1 |
| 254,864 | 140,712 | 1 | 254,864 | 17.64 |  | y | Off | CanyonIsland | Assets/Resources/ISLANDS/Canyon1/Models/temple__ColumnDouble.001.fbx :: temple__ColumnDouble.001_LOD0 |
| 49,344 | 45,802 | 5 | 246,720 | 5.11 |  |  | Off | TreeIsland | Assets/Resources/ISLANDS/Forest/Models/oaktree_08.fbx :: oaktree_08_LOD0 |

(top 60 shown, full list in meshes.csv)

- Read/Write enabled meshes: 160 (159.5 MB, kept in CPU RAM too)
- Meshes saved inside scenes (no asset path): 100

## Quality settings (current level: Ultra)

- pixelLightCount 4, shadows All, shadowResolution VeryHigh, shadowDistance 6000, cascades 4
- antiAliasing 2, anisotropic ForceEnable, lodBias 1, maxLOD 0, globalTextureMipmapLimit 0, softParticles True, realtimeReflectionProbes True, vSync 1
