# Perf capture report

- file: `perf_20261214_061745_ValleyIsland.csv`
- recorded: 2026-12-14 06:17:45 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x1440 , targetFrameRate: -1 , vSyncCount: 1
- length: 28.9s , 1666 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene+ValleyIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 17.4 ( 58 fps ) , median 17.0 , p95 21.8 , p99 23.8 , worst 61.6
- over budget: 58.3% of frames , hitches (>2x budget): 1
- cpu main: avg 11.6 p95 12.9 | render thread: avg 5.11 p95 9.53 | gpu: avg 15.1 p95 20.3
- verdict: GPU bound (gpu 15.1 vs cpu 11.6). CPU-side work won't help much; look at shaders, overdraw, compute passes, resolution, post.
- our measured code (self, all systems): avg 0.94 p95 1.12 ( perf tools themselves: 0.00 , timing overhead est: 0.01 )
- our code by category (avg self): Wren 0.72 , Rendering 0.14 , Crystals 0.08 , Birds 0.00 , Camera 0.00

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Camera.Render | 13.5 | 17.0 | 24.4 |
| Editor overhead | 5.28 | 8.46 | 13.8 |
| Scripts Update | 1.50 | 1.65 | 40.3 |
| Scripts LateUpdate | 1.33 | 1.45 | 1.66 |
| Wait for GPU / render thread | 1.03 | 3.42 | 7.65 |
| Shadow maps | 0.59 | 0.82 | 1.11 |
| Audio | 0.47 | 0.63 | 0.78 |
| Scripts FixedUpdate | 0.32 | 0.51 | 0.96 |
| Particles | 0.20 | 0.24 | 0.37 |
| Physics | 0.20 | 0.30 | 1.10 |
| Update renderers | 0.04 | 0.05 | 0.12 |
| Coroutines | 0.01 | 0.02 | 1.14 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.LateUpdate | Wren | 0.23 | 0.25 | 0.35 | 1.3% | - |
| FullBird.LateUpdate | Wren | 0.21 | 0.22 | 0.32 | 1.2% | - |
| Wren.FixedUpdate | Wren | 0.19 | 0.35 | 0.69 | 1.1% | - |
| CurveOptimizedRenderer.OnCameraPreCull | Rendering | 0.13 | 0.14 | 0.23 | 0.7% | - |
| CrystalDrop.Update | Crystals | 0.08 | 0.08 | 3.94 | 0.5% | - |
| Wren.Update | Wren | 0.06 | 0.08 | 0.18 | 0.3% | - |
| WrenPhysics.Update | Wren | 0.01 | 0.02 | 0.04 | 0.1% | - |
| WrenShardManager.Update | Wren | 0.01 | 0.14 | 0.25 | 0.1% | - |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.02 | 0.0% | - |
| WrenCarrying.LateUpdate | Wren | 0.00 | 0.01 | 0.02 | 0.0% | - |
| PlaceParticlesOnDepthMap.LateUpdate | Rendering | 0.00 | 0.00 | 0.11 | 0.0% | - |
| CrystalDrop.LateUpdate | Crystals | 0.00 | 0.01 | 0.10 | 0.0% | - |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 3.2k | 5.3k | 8.5k |
| Batches | 3.2k | 5.3k | 8.5k |
| SetPass | 526.4 | 1.0k | 1.2k |
| Triangles | 15.77M | 29.09M | 59.79M |
| Shadow casters | 344.7 | 577.0 | 1.1k |
| GC alloc KB / frame | 24.9 | 54.2 | 545.5 |
| GC used MB | 862.3 | 870.8 | 871.8 |
| Total used MB | 7.2k | 7.2k | 7.2k |
| Birds alive | 1.00 | 1.00 | 1.00 |

GC: 100% of frames allocate managed memory (avg 24.9 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 3.9 | ValleyIsland | 1686,148,2542 | 23.4 | 12.1 / 17.0 | Camera.Render 14.5 (13.5), Scripts Update 1.41 (1.50), Scripts LateUpdate 1.32 (1.33), Shadow maps 0.59 (0.59), Audio 0.46 (0.47) |
| 4.7 | ValleyIsland | 1707,146,2549 | 24.2 | 11.1 / 0.00 | Camera.Render 13.9 (13.5), Scripts Update 1.37 (1.50), Scripts LateUpdate 1.27 (1.33), Shadow maps 0.61 (0.59), Audio 0.47 (0.47) |
| 5.6 | ValleyIsland | 1730,150,2549 | 23.7 | 11.9 / 0.00 | Camera.Render 17.3 (13.5), Scripts Update 1.37 (1.50), Scripts LateUpdate 1.26 (1.33), Audio 0.54 (0.47), Shadow maps 0.48 (0.59) |
| 6.2 | ValleyIsland | 1750,149,2545 | 24.7 | 11.7 / 18.4 | Camera.Render 6.63 (13.5), Scripts Update 1.33 (1.50), Scripts LateUpdate 1.21 (1.33), Shadow maps 0.51 (0.59), Scripts FixedUpdate 0.42 (0.32) |
| 7.5 | ValleyIsland | 1782,144,2518 | 25.0 | 11.3 / 0.00 | Camera.Render 14.8 (13.5), Scripts Update 1.35 (1.50), Scripts LateUpdate 1.34 (1.33), Shadow maps 0.52 (0.59), Audio 0.46 (0.47) |
| 9.5 | ValleyIsland | 1851,135,2489 | 25.9 | 11.8 / 0.00 | Camera.Render 15.0 (13.5), Scripts Update 1.43 (1.50), Scripts LateUpdate 1.31 (1.33), Audio 0.68 (0.47), Shadow maps 0.57 (0.59) |
| 10.2 | ValleyIsland | 1875,132,2490 | 23.7 | 12.3 / 0.00 | Camera.Render 15.0 (13.5), Scripts Update 1.40 (1.50), Scripts LateUpdate 1.26 (1.33), Shadow maps 0.67 (0.59), Audio 0.56 (0.47) |
| 12.1 | ValleyIsland | 1932,128,2486 | 26.2 | 11.6 / 18.7 | Camera.Render 15.5 (13.5), Scripts Update 1.51 (1.50), Scripts LateUpdate 1.31 (1.33), Shadow maps 0.62 (0.59), Audio 0.55 (0.47) |
| 13.9 | ValleyIsland | 1995,121,2514 | 61.6 | 12.4 / 14.8 | Scripts Update 40.3 (1.50), Camera.Render 12.0 (13.5), Scripts LateUpdate 1.36 (1.33), Shadow maps 0.63 (0.59), Audio 0.60 (0.47) |
| 17.0 | ValleyIsland | 1988,125,2551 | 24.5 | 12.5 / 20.4 | Camera.Render 24.4 (13.5), Scripts Update 1.43 (1.50), Scripts LateUpdate 1.29 (1.33), Scripts FixedUpdate 0.96 (0.32), Shadow maps 0.67 (0.59) |
| 18.2 | ValleyIsland | 1988,125,2551 | 24.0 | 12.4 / 0.00 | Camera.Render 14.7 (13.5), Scripts Update 4.19 (1.50), CrystalDrop.Update 2.83 (0.08), Scripts LateUpdate 1.38 (1.33), Shadow maps 0.70 (0.59) |
| 19.2 | ValleyIsland | 1988,125,2551 | 24.7 | 11.6 / 16.7 | Camera.Render 11.7 (13.5), Scripts Update 1.30 (1.50), Scripts LateUpdate 1.23 (1.33), Shadow maps 0.66 (0.59), Audio 0.43 (0.47) |
| 24.8 | ValleyIsland | 1988,125,2551 | 26.0 | 11.8 / 16.9 | Camera.Render 14.6 (13.5), Scripts Update 1.43 (1.50), Scripts LateUpdate 1.43 (1.33), Shadow maps 0.60 (0.59), Audio 0.52 (0.47) |
| 25.3 | ValleyIsland | 1988,125,2554 | 24.5 | 15.6 / 16.0 | Camera.Render 14.8 (13.5), Scripts Update 1.58 (1.50), Scripts LateUpdate 1.29 (1.33), Shadow maps 0.65 (0.59), Audio 0.54 (0.47) |
| 27.5 | ValleyIsland | 2005,127,2594 | 24.2 | 11.4 / 13.8 | Camera.Render 11.6 (13.5), Scripts LateUpdate 1.39 (1.33), Scripts Update 1.35 (1.50), Shadow maps 0.66 (0.59), Audio 0.51 (0.47) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 1770,2550 | ValleyIsland | 77 | 20.0 | 23.5 | Camera.Render +2.86, GPU +2.04, Scripts FixedUpdate +0.12, Wren.FixedUpdate +0.11 |
| 1830,2490 | ValleyIsland | 84 | 19.7 | 22.9 | GPU +1.96, Camera.Render +1.31, Scripts FixedUpdate +0.11, Audio +0.11 |
| 1770,2490 | ValleyIsland | 36 | 19.4 | 22.7 | GPU +1.91, Camera.Render +0.66, Scripts FixedUpdate +0.11, Wren.FixedUpdate +0.10 |
| 1710,2550 | ValleyIsland | 117 | 19.1 | 23.5 | Camera.Render +2.17, GPU +1.58, Scripts FixedUpdate +0.08, Wren.FixedUpdate +0.08 |
| 1890,2490 | ValleyIsland | 107 | 17.9 | 22.6 | GPU +0.20, Audio +0.13, Scripts FixedUpdate +0.08, Wren.FixedUpdate +0.08 |
| 2010,2550 | ValleyIsland | 730 | 17.5 | 20.9 | Camera.Render +0.89, GPU +0.44, Shadow maps +0.05 |
| 2010,2490 | ValleyIsland | 41 | 17.4 | 19.7 | Scripts Update +0.90, Audio +0.11, Wren.FixedUpdate +0.09, Scripts FixedUpdate +0.09 |
| 1950,2490 | ValleyIsland | 98 | 17.1 | 22.6 | Audio +0.11, Shadow maps +0.09, Wren.FixedUpdate +0.08, Scripts FixedUpdate +0.08 |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | ValleyIsland | 15.7 | 24.2 | Wren.LateUpdate 0.23 |
| 5 | ValleyIsland | 19.9 | 25.9 | Wren.FixedUpdate 0.29 |
| 10 | ValleyIsland | 17.3 | 61.6 | Wren.FixedUpdate 0.27 |
| 15 | ValleyIsland | 17.7 | 24.7 | Wren.LateUpdate 0.23 |
| 20 | ValleyIsland | 17.3 | 26.0 | Wren.LateUpdate 0.23 |
| 25 | ValleyIsland | 16.6 | 24.5 | Wren.FixedUpdate 0.27 |
