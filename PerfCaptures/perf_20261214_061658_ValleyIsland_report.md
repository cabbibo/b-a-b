# Perf capture report

- file: `perf_20261214_061658_ValleyIsland.csv`
- recorded: 2026-12-14 06:16:58 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x1440 , targetFrameRate: -1 , vSyncCount: 1
- length: 0.0s , 226 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene+ValleyIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 21.9 ( 46 fps ) , median 21.3 , p95 25.1 , p99 26.8 , worst 28.4
- over budget: 100.0% of frames , hitches (>2x budget): 0
- cpu main: avg 16.1 p95 16.5 | render thread: avg 7.08 p95 7.71 | gpu: avg 17.1 p95 19.9
- verdict: CPU main thread bound (main 16.1 vs gpu 17.1). The system tables below say where it goes.
- our measured code (self, all systems): avg 0.79 p95 1.39 ( perf tools themselves: 0.53 , timing overhead est: 0.01 )
- our code by category (avg self): Wren 0.65 , Rendering 0.13 , Birds 0.00 , Crystals 0.00 , Camera 0.00

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Camera.Render | 20.2 | 20.7 | 21.2 |
| Shadow maps | 1.87 | 1.96 | 2.24 |
| Scripts LateUpdate | 1.56 | 1.66 | 1.73 |
| Scripts Update | 1.40 | 1.50 | 2.01 |
| Audio | 0.38 | 0.40 | 0.49 |
| Wait for GPU / render thread | 0.34 | 0.87 | 1.73 |
| Particles | 0.06 | 0.07 | 0.16 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.LateUpdate | Wren | 0.29 | 0.30 | 0.38 | 1.3% | - |
| FullBird.LateUpdate | Wren | 0.27 | 0.28 | 0.37 | 1.2% | - |
| CurveOptimizedRenderer.OnCameraPreCull | Rendering | 0.12 | 0.13 | 0.22 | 0.6% | - |
| Wren.Update | Wren | 0.07 | 0.08 | 0.12 | 0.3% | - |
| WrenPhysics.Update | Wren | 0.01 | 0.01 | 0.02 | 0.1% | - |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.02 | 0.0% | - |
| WrenCarrying.LateUpdate | Wren | 0.00 | 0.01 | 0.02 | 0.0% | - |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 2.2k | 2.2k | 2.2k |
| Batches | 2.2k | 2.2k | 2.2k |
| SetPass | 500.0 | 500.0 | 500.0 |
| Triangles | 4.62M | 4.62M | 4.62M |
| Shadow casters | 357.0 | 357.0 | 357.0 |
| GC alloc KB / frame | 178.3 | 143.7 | 12.6k |
| GC used MB | 895.8 | 905.1 | 906.1 |
| Total used MB | 7.2k | 7.2k | 7.2k |
| Birds alive | 1.00 | 1.00 | 1.00 |

GC: 100% of frames allocate managed memory (avg 178.3 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 0.0 | ValleyIsland | 1784,139,2568 | 28.4 | 16.0 / 17.7 | Camera.Render 20.1 (20.2), Shadow maps 1.84 (1.87), Scripts LateUpdate 1.51 (1.56), Scripts Update 1.37 (1.40), Audio 0.38 (0.38) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 1770,2550 | ValleyIsland | 226 | 21.9 | 25.1 | nothing stands out |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | ValleyIsland | 21.9 | 28.4 | Wren.LateUpdate 0.29 |
