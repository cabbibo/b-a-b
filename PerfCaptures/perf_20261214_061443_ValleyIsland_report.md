# Perf capture report

- file: `perf_20261214_061443_ValleyIsland.csv`
- recorded: 2026-12-14 06:14:43 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x1440 , targetFrameRate: -1 , vSyncCount: 1
- length: 3.3s , 209 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene+ValleyIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 15.7 ( 64 fps ) , median 15.2 , p95 19.1 , p99 20.8 , worst 23.9
- over budget: 15.8% of frames , hitches (>2x budget): 0
- cpu main: avg 11.9 p95 12.5 | render thread: avg 4.27 p95 4.74 | gpu: avg 14.9 p95 17.7
- verdict: GPU bound (gpu 14.9 vs cpu 11.9). CPU-side work won't help much; look at shaders, overdraw, compute passes, resolution, post.
- our measured code (self, all systems): avg 0.98 p95 1.66 ( perf tools themselves: 0.52 , timing overhead est: 0.01 )
- our code by category (avg self): Wren 0.79 , Rendering 0.14 , Crystals 0.05 , Birds 0.00 , Camera 0.00

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Camera.Render | 12.2 | 12.9 | 13.5 |
| Editor overhead | 3.40 | 6.66 | 10.8 |
| Scripts Update | 1.65 | 1.82 | 4.29 |
| Scripts LateUpdate | 1.32 | 1.45 | 1.71 |
| Shadow maps | 0.58 | 0.69 | 0.77 |
| Audio | 0.49 | 0.53 | 0.61 |
| Scripts FixedUpdate | 0.38 | 0.51 | 0.62 |
| Particles | 0.20 | 0.22 | 0.26 |
| Physics | 0.20 | 0.30 | 0.33 |
| Wait for GPU / render thread | 0.13 | 0.56 | 1.09 |
| Update renderers | 0.03 | 0.04 | 0.06 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.FixedUpdate | Wren | 0.25 | 0.33 | 0.43 | 1.6% | - |
| Wren.LateUpdate | Wren | 0.23 | 0.26 | 0.34 | 1.5% | - |
| FullBird.LateUpdate | Wren | 0.21 | 0.23 | 0.27 | 1.3% | - |
| CurveOptimizedRenderer.OnCameraPreCull | Rendering | 0.13 | 0.14 | 0.24 | 0.8% | - |
| Wren.Update | Wren | 0.07 | 0.08 | 0.17 | 0.5% | - |
| CrystalDrop.Update | Crystals | 0.05 | 0.01 | 2.65 | 0.3% | - |
| WrenPhysics.Update | Wren | 0.01 | 0.02 | 0.02 | 0.1% | - |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.01 | 0.1% | - |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 3.3k | 3.5k | 3.5k |
| Batches | 3.3k | 3.4k | 3.5k |
| SetPass | 522.3 | 537.0 | 541.0 |
| Triangles | 18.97M | 22.46M | 22.54M |
| Shadow casters | 387.0 | 408.0 | 415.0 |
| GC alloc KB / frame | 69.8 | 49.5 | 10.4k |
| GC used MB | 804.6 | 805.7 | 805.8 |
| Total used MB | 7.3k | 7.3k | 7.3k |
| Birds alive | 1.00 | 1.00 | 1.00 |

GC: 100% of frames allocate managed memory (avg 69.8 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 0.2 | ValleyIsland | 1920,145,2625 | 23.9 | 12.3 / 15.4 | Camera.Render 12.9 (12.2), Scripts Update 1.66 (1.65), Scripts LateUpdate 1.30 (1.32), Shadow maps 0.58 (0.58), Audio 0.51 (0.49) |
| 1.0 | ValleyIsland | 1908,145,2623 | 20.8 | 11.2 / 14.7 | Camera.Render 12.2 (12.2), Scripts Update 4.09 (1.65), CrystalDrop.Update 2.58 (0.05), Scripts LateUpdate 1.29 (1.32), Shadow maps 0.52 (0.58) |
| 2.0 | ValleyIsland | 1891,146,2620 | 20.9 | 11.1 / 15.6 | Camera.Render 12.2 (12.2), Scripts Update 4.19 (1.65), CrystalDrop.Update 2.64 (0.05), Scripts LateUpdate 1.30 (1.32), Shadow maps 0.52 (0.58) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 1890,2610 | ValleyIsland | 198 | 15.7 | 19.1 | nothing stands out |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | ValleyIsland | 15.7 | 23.9 | Wren.FixedUpdate 0.25 |
