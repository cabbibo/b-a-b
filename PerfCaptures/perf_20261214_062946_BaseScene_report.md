# Perf capture report

- file: `perf_20261214_062946_BaseScene.csv`
- recorded: 2026-12-14 06:29:46 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x30 , targetFrameRate: -1 , vSyncCount: 1
- length: 453.1s , 24388 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene → BaseScene+ValleyIsland → BaseScene+TheEther → BaseScene+CanyonIsland → BaseScene+TreeIsland → BaseScene+TutorialIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 18.6 ( 54 fps ) , median 16.0 , p95 27.7 , p99 39.0 , worst 14.2k
- over budget: 43.8% of frames , hitches (>2x budget): 480
- cpu main: avg 11.7 p95 14.9 | render thread: avg 3.60 p95 6.74 | gpu: avg 14.4 p95 24.7
- verdict: GPU bound (gpu 14.4 vs cpu 11.7). CPU-side work won't help much; look at shaders, overdraw, compute passes, resolution, post.
- our measured code (self, all systems): avg 2.02 p95 3.84 ( perf tools themselves: 0.00 , timing overhead est: 0.01 )
- our code by category (avg self): Wren 0.88 , Rendering 0.65 , Camera 0.32 , Compute 0.07 , Creatures 0.04 , World 0.03 , Crystals 0.01 , Audio 0.01 , Cycles 0.01 , Birds 0.00

## By scene

| scene | seconds | avg frame | p95 | over budget | top systems (avg) |
|---|---|---|---|---|---|
| BaseScene | 40 | 48.2 | 32.9 | 21% | CinematicCameraManager.Update 8.64, PlaceParticlesOnDepthMap.LateUpdate 0.69, Wren.LateUpdate 0.23, FullBird.LateUpdate 0.20 |
| BaseScene+ValleyIsland | 66 | 18.3 | 22.2 | 75% | Wren.LateUpdate 0.23, FullBird.LateUpdate 0.21, Wren.FixedUpdate 0.20, CurveOptimizedRenderer.OnCameraPreCull 0.17 |
| BaseScene+TheEther | 105 | 17.0 | 20.9 | 31% | Wren.FixedUpdate 0.67, Wren.LateUpdate 0.23, FullBird.LateUpdate 0.21, ButterflySpawner.Update 0.15 |
| BaseScene+CanyonIsland | 105 | 23.6 | 36.9 | 72% | Wren.FixedUpdate 0.44, Wren.LateUpdate 0.24, CurveOptimizedRenderer.OnCameraPreCull 0.21, FullBird.LateUpdate 0.20 |
| BaseScene+TreeIsland | 84 | 17.8 | 21.2 | 52% | PlaceParticlesOnDepthMap.LateUpdate 2.49, CurveOptimizedRenderer.OnCameraPreCull 0.27, Wren.LateUpdate 0.23, Wren.FixedUpdate 0.23 |
| BaseScene+TutorialIsland | 54 | 11.6 | 17.5 | 5% | Wren.LateUpdate 0.23, FullBird.LateUpdate 0.20, Wren.FixedUpdate 0.11, Wren.Update 0.07 |

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Camera.Render | 8.47 | 16.9 | 576.5 |
| Editor overhead | 6.06 | 14.5 | 14.2k |
| Scripts Update | 2.37 | 3.78 | 1.9k |
| Scripts LateUpdate | 1.82 | 4.40 | 445.9 |
| Wait for GPU / render thread | 1.78 | 10.4 | 225.6 |
| Shadow maps | 0.86 | 1.46 | 4.82 |
| Scripts FixedUpdate | 0.50 | 1.39 | 11.8 |
| Audio | 0.41 | 0.56 | 1.17 |
| Physics | 0.26 | 0.57 | 67.1 |
| Coroutines | 0.24 | 0.02 | 351.7 |
| GC.Collect | 0.18 | 0.00 | 332.0 |
| Particles | 0.07 | 0.21 | 1.15 |
| Update renderers | 0.06 | 0.12 | 0.62 |
| Timeline update | 0.00 | 0.00 | 0.49 |
| Animation / Timeline end | 0.00 | 0.00 | 0.11 |
| Animation / Timeline begin | 0.00 | 0.00 | 0.05 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| PlaceParticlesOnDepthMap.LateUpdate | Rendering | 0.51 | 2.71 | 445.0 | 2.7% | 0.34 vs 0.36 |
| Wren.FixedUpdate | Wren | 0.34 | 1.08 | 11.6 | 1.8% | 0.46 vs 0.31 |
| CinematicCameraManager.Update | Camera | 0.32 | 0.06 | 1.9k | 1.7% | 3.82 vs 0.04 |
| Wren.LateUpdate | Wren | 0.23 | 0.26 | 0.78 | 1.3% | 0.24 vs 0.23 |
| FullBird.LateUpdate | Wren | 0.21 | 0.23 | 0.40 | 1.1% | 0.20 vs 0.21 |
| CurveOptimizedRenderer.OnCameraPreCull | Rendering | 0.12 | 0.25 | 185.6 | 0.6% | 0.40 vs 0.06 |
| Wren.Update | Wren | 0.07 | 0.08 | 0.86 | 0.4% | 0.07 vs 0.07 |
| ButterflySpawner.Update | Creatures | 0.04 | 0.16 | 3.82 | 0.2% | 0.03 vs 0.05 |
| FlameDarkness.Update | World | 0.02 | 0.16 | 5.57 | 0.1% | 0.11 vs 0.00 |
| NewTruth : NewTruth | Compute | 0.02 | 0.06 | 15.4 | 0.1% | 0.01 vs 0.02 |
| DrawInstancedMesh.Update | Rendering | 0.02 | 0.06 | 0.18 | 0.1% | 0.00 vs 0.02 |
| CollectionCrown : NewTruth | Compute | 0.01 | 0.06 | 3.07 | 0.1% | 0.01 vs 0.02 |
| IslandAudio.Update | Audio | 0.01 | 0.01 | 218.6 | 0.1% | 0.17 vs 0.00 |
| CrystalDrop.Update | Crystals | 0.01 | 0.08 | 35.9 | 0.1% | 0.04 vs 0.00 |
| WrenShardManager.Update | Wren | 0.01 | 0.13 | 1.02 | 0.1% | 0.00 vs 0.02 |
| WrenPhysics.Update | Wren | 0.01 | 0.02 | 0.68 | 0.1% | 0.01 vs 0.01 |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.12 | 0.0% | 0.01 vs 0.01 |
| TempleFlames.Update | World | 0.01 | 0.08 | 2.44 | 0.0% | 0.04 vs 0.00 |
| SDFFromMesh : GetDepth | Compute | 0.01 | 0.03 | 0.38 | 0.0% | 0.00 vs 0.01 |
| RibbonTransfer : CrystalWorms | Compute | 0.01 | 0.02 | 0.19 | 0.0% | 0.00 vs 0.01 |
| ParticlesCurlAroundSDF : Flow | Compute | 0.00 | 0.02 | 0.37 | 0.0% | 0.00 vs 0.01 |
| WrenCarrying.LateUpdate | Wren | 0.00 | 0.01 | 0.12 | 0.0% | 0.00 vs 0.00 |
| TutorialGrass : CollisionWren | Compute | 0.00 | 0.02 | 0.31 | 0.0% | 0.00 vs 0.01 |
| BasicTrailFlow : Flow | Compute | 0.00 | 0.02 | 0.36 | 0.0% | 0.00 vs 0.00 |
| BindCollectionDataAdd | Cycles | 0.00 | 0.02 | 0.25 | 0.0% | 0.00 vs 0.00 |
| TubeTransfer : TutGrass | Compute | 0.00 | 0.01 | 0.15 | 0.0% | 0.00 vs 0.00 |
| TutorialGrass : Constraint | Compute | 0.00 | 0.01 | 0.32 | 0.0% | 0.00 vs 0.00 |
| RaceRing : Flow | Compute | 0.00 | 0.01 | 0.13 | 0.0% | 0.00 vs 0.00 |
| TrailFollow : Flow | Compute | 0.00 | 0.01 | 0.11 | 0.0% | 0.00 vs 0.00 |
| SDFFromMesh : GetNormal | Compute | 0.00 | 0.01 | 0.28 | 0.0% | 0.00 vs 0.00 |
| DataForm | Cycles | 0.00 | 0.01 | 0.13 | 0.0% | 0.00 vs 0.00 |
| BindTransform | Cycles | 0.00 | 0.00 | 0.07 | 0.0% | 0.00 vs 0.00 |
| CrystalDrop.LateUpdate | Crystals | 0.00 | 0.00 | 1.22 | 0.0% | 0.00 vs 0.00 |
| PreyManager.TickBirds | Birds | 0.00 | 0.00 | 0.44 | 0.0% | 0.00 vs 0.00 |
| PreyManager.Update | Birds | 0.00 | 0.00 | 0.64 | 0.0% | 0.00 vs 0.00 |
| BindTrailSimValues | Cycles | 0.00 | 0.00 | 0.09 | 0.0% | 0.00 vs 0.00 |
| BindWrenRepel | Cycles | 0.00 | 0.00 | 0.17 | 0.0% | 0.00 vs 0.00 |
| BoostSim | Cycles | 0.00 | 0.00 | 0.10 | 0.0% | 0.00 vs 0.00 |
| Particles | Cycles | 0.00 | 0.00 | 0.02 | 0.0% | 0.00 vs 0.00 |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 1.7k | 5.2k | 19.9k |
| Batches | 1.7k | 5.2k | 19.9k |
| SetPass | 445.0 | 770.0 | 1.7k |
| Triangles | 18.98M | 48.07M | 105.62M |
| Shadow casters | 406.6 | 1.0k | 2.7k |
| GC alloc KB / frame | 72.8 | 78.5 | 0.10M |
| GC used MB | 900.5 | 989.3 | 1.0k |
| Total used MB | 9.6k | 11.0k | 11.0k |
| Birds alive | 0.15 | 1.00 | 1.00 |

GC: 100% of frames allocate managed memory (avg 72.8 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 8.7 | BaseScene | 0,0,0 | 1.6k | 4.09 / 12.6 | Coroutines 312.6 (0.24), GC.Collect 297.5 (0.18), Camera.Render 2.49 (8.47), Scripts LateUpdate 1.44 (1.82), Scripts Update 1.22 (2.37) |
| 10.2 | ValleyIsland | 0,0,0 | 969.0 | 152.3 / 5.16 | Camera.Render 170.3 (8.47), CurveOptimizedRenderer.OnCameraPreCull 156.6 (0.12), Scripts Update 156.1 (2.37), Scripts LateUpdate 30.7 (1.82), CrystalDrop.Update 1.46 (0.01) |
| 90.3 | BaseScene | 1989,93,2558 | 14.2k | 4.19 / 7.65 | Camera.Render 1.96 (8.47), Scripts Update 1.25 (2.37), Scripts LateUpdate 0.84 (1.82), Coroutines 0.32 (0.24), Audio 0.27 (0.41) |
| 93.8 | TheEther | 1989,93,2558 | 3.1k | 10.0 / 8.38 | Scripts LateUpdate 6.57 (1.82), Camera.Render 5.56 (8.47), Scripts Update 5.13 (2.37), CollectionCrown : NewTruth 3.07 (0.01), FullBird.LateUpdate 0.38 (0.21) |
| 96.1 | TheEther | 250,-6,-238 | 737.0 | 7.18 / 10.5 | Coroutines 313.3 (0.24), GC.Collect 305.1 (0.18), Physics 17.1 (0.26), Scripts Update 10.2 (2.37), Scripts FixedUpdate 4.44 (0.50) |
| 162.6 | BaseScene | 129,107,144 | 1.3k | 5.48 / 8.78 | Camera.Render 2.34 (8.47), Scripts Update 1.45 (2.37), Scripts LateUpdate 0.85 (1.82), Shadow maps 0.26 (0.86), Wren.LateUpdate 0.24 (0.23) |
| 166.6 | CanyonIsland | 129,107,144 | 3.5k | 115.5 / 0.00 | CurveOptimizedRenderer.OnCameraPreCull 185.6 (0.12), Scripts Update 144.2 (2.37), Scripts LateUpdate 2.51 (1.82), Camera.Render 2.22 (8.47), IslandAudio.Update 1.22 (0.01) |
| 168.4 | CanyonIsland | 2866,1131,2164 | 785.1 | 6.40 / 9.16 | Coroutines 326.7 (0.24), GC.Collect 318.2 (0.18), Physics 67.1 (0.26), Camera.Render 33.4 (8.47), Scripts Update 2.15 (2.37) |
| 270.7 | BaseScene | 2853,1130,2146 | 1.9k | 4.60 / 0.00 | Scripts Update 1.9k (2.37), CinematicCameraManager.Update 1.9k (0.32), Camera.Render 2.23 (8.47), Scripts LateUpdate 0.90 (1.82), Physics 0.84 (0.26) |
| 291.7 | BaseScene | -178,-168,283 | 1.6k | 4.82 / 8.79 | Scripts Update 1.6k (2.37), CinematicCameraManager.Update 1.6k (0.32), Camera.Render 2.26 (8.47), Scripts LateUpdate 0.87 (1.82), Audio 0.31 (0.41) |
| 294.7 | TreeIsland | -178,-168,283 | 2.4k | 10.2 / 12.8 | Scripts Update 145.1 (2.37), CurveOptimizedRenderer.OnCameraPreCull 131.7 (0.12), Camera.Render 131.1 (8.47), Scripts LateUpdate 7.64 (1.82), CrystalDrop.Update 1.04 (0.01) |
| 378.8 | BaseScene | 3112,1453,3348 | 1.9k | 4.76 / 0.00 | Scripts Update 1.9k (2.37), CinematicCameraManager.Update 1.9k (0.32), Camera.Render 2.30 (8.47), Scripts LateUpdate 0.87 (1.82), Physics 0.86 (0.26) |
| 381.3 | TheEther | -177,-166,255 | 740.0 | 6.89 / 11.3 | Coroutines 331.0 (0.24), GC.Collect 322.2 (0.18), Physics 14.6 (0.26), Scripts Update 5.41 (2.37), Camera.Render 4.88 (8.47) |
| 398.2 | BaseScene | -27,-50,103 | 1.7k | 5.09 / 8.56 | Scripts Update 1.7k (2.37), CinematicCameraManager.Update 1.7k (0.32), Camera.Render 2.26 (8.47), Physics 1.85 (0.26), Scripts LateUpdate 0.98 (1.82) |
| 399.6 | TutorialIsland | -27,-50,103 | 756.0 | 112.3 / 1.65 | Camera.Render 8.48 (8.47), Scripts Update 5.46 (2.37), Scripts LateUpdate 0.87 (1.82), ConnectToCenter.Update 0.32 (0.00), Shadow maps 0.24 (0.86) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 2010,2550 | BaseScene | 40 | 386.0 | 247.9 | Coroutines +7.75, GC.Collect +7.43, GPU +1.65 |
| -30,90 | BaseScene | 44 | 78.3 | 394.1 | GPU +48.5, CinematicCameraManager.Update +37.3, Scripts Update +36.9, PlaceParticlesOnDepthMap.LateUpdate +9.61 |
| 3090,3330 | BaseScene | 40 | 76.8 | 131.6 | CinematicCameraManager.Update +46.0, Scripts Update +45.7, Coroutines +8.05, GC.Collect +7.72 |
| 150,150 | CanyonIsland | 60 | 75.0 | 53.0 | Coroutines +3.47, CurveOptimizedRenderer.OnCameraPreCull +3.16, GPU +2.72, Scripts Update +1.21 |
| 2850,2130 | BaseScene | 41 | 73.3 | 124.8 | CinematicCameraManager.Update +48.5, Scripts Update +48.2, Coroutines +7.85, GC.Collect +7.50 |
| 2010,2550 | TheEther | 58 | 71.0 | 71.7 | Coroutines +2.45, NewTruth : NewTruth +0.31, CollectionCrown : NewTruth +0.11 |
| 150,150 | BaseScene | 40 | 66.2 | 185.3 | Coroutines +8.57, GC.Collect +8.12 |
| -150,270 | TreeIsland | 46 | 65.7 | 16.8 | GPU +3.45, CurveOptimizedRenderer.OnCameraPreCull +2.87, Scripts Update +2.70, CrystalDrop.Update +0.13 |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | BaseScene | 12.7 | 26.4 | Wren.LateUpdate 0.23 |
| 5 | BaseScene | 23.4 | 1.6k | Wren.LateUpdate 0.23 |
| 10 | ValleyIsland | 24.3 | 969.0 | CurveOptimizedRenderer.OnCameraPreCull 0.77 |
| 15 | ValleyIsland | 18.4 | 26.6 | Wren.FixedUpdate 0.32 |
| 20 | ValleyIsland | 17.8 | 29.5 | Wren.FixedUpdate 0.33 |
| 25 | ValleyIsland | 18.1 | 45.7 | Wren.FixedUpdate 0.30 |
| 30 | ValleyIsland | 18.2 | 42.1 | Wren.FixedUpdate 0.27 |
| 35 | ValleyIsland | 18.0 | 24.4 | Wren.LateUpdate 0.24 |
| 40 | ValleyIsland | 18.2 | 24.6 | Wren.LateUpdate 0.24 |
| 45 | ValleyIsland | 18.0 | 32.6 | Wren.LateUpdate 0.23 |
| 50 | ValleyIsland | 17.8 | 27.6 | Wren.FixedUpdate 0.28 |
| 55 | ValleyIsland | 17.5 | 42.0 | Wren.LateUpdate 0.23 |
| 60 | ValleyIsland | 18.3 | 52.7 | Wren.LateUpdate 0.24 |
| 65 | ValleyIsland | 17.4 | 35.0 | Wren.LateUpdate 0.23 |
| 70 | ValleyIsland | 17.2 | 23.7 | Wren.FixedUpdate 0.24 |
| 75 | BaseScene | 21.9 | 410.4 | Wren.LateUpdate 0.24 |
| 90 | BaseScene | 298.3 | 14.2k | NewTruth : NewTruth 0.30 |
| 95 | TheEther | 23.9 | 737.0 | Wren.FixedUpdate 0.26 |
| 100 | TheEther | 17.1 | 32.7 | Wren.LateUpdate 0.23 |
| 105 | TheEther | 16.1 | 23.2 | Wren.LateUpdate 0.23 |
| 110 | TheEther | 17.1 | 23.8 | Wren.FixedUpdate 0.89 |
| 115 | TheEther | 14.6 | 27.4 | Wren.FixedUpdate 0.74 |
| 120 | TheEther | 16.5 | 28.0 | Wren.FixedUpdate 0.82 |
| 125 | TheEther | 16.2 | 33.6 | Wren.FixedUpdate 0.84 |
| 130 | TheEther | 14.8 | 24.5 | Wren.FixedUpdate 0.81 |
| 135 | TheEther | 17.1 | 55.5 | Wren.FixedUpdate 0.91 |
| 140 | TheEther | 18.5 | 36.1 | Wren.FixedUpdate 1.00 |
| 145 | TheEther | 14.2 | 19.4 | Wren.FixedUpdate 0.76 |
| 151 | TheEther | 14.5 | 97.0 | Wren.FixedUpdate 0.76 |
| 156 | TheEther | 14.8 | 22.2 | Wren.FixedUpdate 0.70 |
| 161 | BaseScene | 66.2 | 1.3k | Wren.LateUpdate 0.26 |
| 167 | CanyonIsland | 43.2 | 3.5k | CurveOptimizedRenderer.OnCameraPreCull 1.13 |
| 172 | CanyonIsland | 23.4 | 38.4 | Wren.FixedUpdate 0.55 |
| 177 | CanyonIsland | 16.5 | 232.5 | IslandAudio.Update 1.02 |
| 182 | CanyonIsland | 22.9 | 31.0 | Wren.FixedUpdate 0.50 |
| 187 | CanyonIsland | 16.9 | 29.3 | Wren.FixedUpdate 0.39 |
| 192 | CanyonIsland | 18.0 | 30.2 | Wren.FixedUpdate 0.38 |
| 197 | CanyonIsland | 17.7 | 37.7 | Wren.FixedUpdate 0.35 |
| 202 | CanyonIsland | 22.6 | 101.4 | Wren.FixedUpdate 0.43 |
| 207 | CanyonIsland | 26.7 | 56.8 | Wren.FixedUpdate 0.53 |
| 212 | CanyonIsland | 24.6 | 35.8 | Wren.FixedUpdate 0.51 |
| 217 | CanyonIsland | 29.4 | 54.1 | Wren.FixedUpdate 0.55 |
| 222 | CanyonIsland | 28.4 | 64.3 | Wren.FixedUpdate 0.53 |
| 227 | CanyonIsland | 27.3 | 45.3 | Wren.FixedUpdate 0.53 |
| 232 | CanyonIsland | 25.7 | 61.3 | Wren.FixedUpdate 0.50 |
| 237 | CanyonIsland | 25.4 | 79.4 | Wren.FixedUpdate 0.33 |
| 242 | CanyonIsland | 26.1 | 53.8 | Wren.LateUpdate 0.23 |
| 247 | CanyonIsland | 27.4 | 59.4 | Wren.FixedUpdate 0.60 |
| 252 | CanyonIsland | 25.3 | 73.8 | Wren.FixedUpdate 0.52 |
| 257 | CanyonIsland | 22.7 | 52.7 | Wren.FixedUpdate 0.56 |
| 262 | CanyonIsland | 20.1 | 52.6 | Wren.FixedUpdate 0.43 |
| 267 | CanyonIsland | 36.6 | 1.9k | CinematicCameraManager.Update 14.6 |
| 272 | TheEther | 17.7 | 731.2 | Wren.FixedUpdate 0.48 |
| 277 | TheEther | 15.9 | 27.8 | Wren.FixedUpdate 0.82 |
| 282 | TheEther | 14.2 | 19.8 | Wren.FixedUpdate 0.70 |
| 287 | TheEther | 22.9 | 1.6k | CinematicCameraManager.Update 7.53 |
| 292 | BaseScene | 48.7 | 2.4k | PlaceParticlesOnDepthMap.LateUpdate 1.50 |
| 297 | TreeIsland | 17.6 | 25.4 | PlaceParticlesOnDepthMap.LateUpdate 2.68 |
| 302 | TreeIsland | 16.3 | 23.8 | PlaceParticlesOnDepthMap.LateUpdate 2.30 |
| 307 | TreeIsland | 17.4 | 27.8 | PlaceParticlesOnDepthMap.LateUpdate 2.54 |
| 312 | TreeIsland | 15.1 | 25.4 | PlaceParticlesOnDepthMap.LateUpdate 1.88 |
| 317 | TreeIsland | 17.4 | 27.0 | PlaceParticlesOnDepthMap.LateUpdate 2.55 |
| 322 | TreeIsland | 16.1 | 22.7 | PlaceParticlesOnDepthMap.LateUpdate 2.15 |
| 327 | TreeIsland | 16.0 | 35.7 | PlaceParticlesOnDepthMap.LateUpdate 2.10 |
| 332 | TreeIsland | 16.8 | 26.6 | PlaceParticlesOnDepthMap.LateUpdate 2.34 |
| 337 | TreeIsland | 18.2 | 24.1 | PlaceParticlesOnDepthMap.LateUpdate 2.72 |
| 342 | TreeIsland | 17.7 | 24.5 | PlaceParticlesOnDepthMap.LateUpdate 2.60 |
| 347 | TreeIsland | 16.2 | 23.5 | PlaceParticlesOnDepthMap.LateUpdate 2.20 |
| 352 | TreeIsland | 17.3 | 25.6 | PlaceParticlesOnDepthMap.LateUpdate 2.53 |
| 357 | TreeIsland | 16.9 | 40.5 | PlaceParticlesOnDepthMap.LateUpdate 2.43 |
| 362 | TreeIsland | 17.4 | 27.0 | PlaceParticlesOnDepthMap.LateUpdate 2.72 |
| 367 | TreeIsland | 20.1 | 25.2 | PlaceParticlesOnDepthMap.LateUpdate 3.51 |
| 372 | TreeIsland | 21.4 | 531.8 | PlaceParticlesOnDepthMap.LateUpdate 3.66 |
| 379 | BaseScene | 31.2 | 1.9k | CinematicCameraManager.Update 8.48 |
| 384 | TheEther | 15.6 | 21.9 | Wren.FixedUpdate 0.81 |
| 389 | TheEther | 18.1 | 24.7 | Wren.FixedUpdate 0.90 |
| 394 | TheEther | 37.1 | 1.7k | CinematicCameraManager.Update 12.3 |
| 399 | BaseScene | 13.0 | 756.0 | Wren.LateUpdate 0.24 |
| 404 | TutorialIsland | 11.0 | 16.1 | Wren.LateUpdate 0.23 |
| 409 | TutorialIsland | 10.9 | 16.5 | Wren.LateUpdate 0.23 |
| 414 | TutorialIsland | 10.7 | 15.4 | Wren.LateUpdate 0.23 |
| 419 | TutorialIsland | 10.5 | 18.0 | Wren.LateUpdate 0.23 |
| 424 | TutorialIsland | 10.8 | 33.6 | Wren.LateUpdate 0.23 |
| 429 | TutorialIsland | 10.6 | 15.8 | Wren.LateUpdate 0.23 |
| 434 | TutorialIsland | 10.6 | 17.5 | Wren.LateUpdate 0.23 |
| 439 | TutorialIsland | 12.3 | 33.5 | Wren.LateUpdate 0.23 |
| 444 | TutorialIsland | 20.9 | 39.2 | Wren.LateUpdate 0.23 |
| 449 | TutorialIsland | 11.1 | 31.5 | Wren.LateUpdate 0.23 |
