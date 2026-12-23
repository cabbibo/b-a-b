# Perf capture report

- file: `perf_20261217_165955_DesertIsland.csv`
- recorded: 2026-12-17 16:59:55 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x30 , targetFrameRate: -1 , vSyncCount: 1
- length: 1.1s , 24 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene+DesertIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 49.9 ( 20 fps ) , median 47.9 , p95 97.1 , p99 103.7 , worst 103.7
- over budget: 95.8% of frames , hitches (>2x budget): 15
- cpu main: avg 12.1 p95 17.4 | render thread: avg 2.13 p95 3.60 | gpu: avg 10.7 p95 48.9
- verdict: CPU main thread bound (main 12.1 vs gpu 10.7). The system tables below say where it goes.
- our measured code (self, all systems): avg 1.20 p95 1.74 ( perf tools themselves: 0.00 , timing overhead est: 0.01 )
- our code by category (avg self): Wren 1.08 , Rendering 0.11 , Crystals 0.01 , Camera 0.00

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Editor overhead | 28.5 | 57.3 | 82.5 |
| Wait for GPU / render thread | 25.2 | 79.5 | 86.6 |
| Camera.Render | 4.48 | 4.83 | 4.89 |
| Scripts LateUpdate | 1.65 | 1.93 | 2.22 |
| Scripts Update | 1.50 | 1.74 | 1.86 |
| Scripts FixedUpdate | 0.74 | 1.33 | 1.41 |
| Physics | 0.64 | 1.22 | 1.26 |
| Shadow maps | 0.57 | 0.74 | 0.74 |
| Audio | 0.52 | 0.65 | 0.71 |
| Update renderers | 0.05 | 0.06 | 0.07 |
| Particles | 0.05 | 0.07 | 0.10 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.FixedUpdate | Wren | 0.47 | 0.89 | 0.91 | 0.9% | - |
| Wren.LateUpdate | Wren | 0.27 | 0.33 | 0.38 | 0.5% | - |
| FullBird.LateUpdate | Wren | 0.24 | 0.32 | 0.34 | 0.5% | - |
| Wren.Update | Wren | 0.09 | 0.11 | 0.12 | 0.2% | - |
| CurveOptimizedRenderer.OnCameraPreCull | Rendering | 0.07 | 0.08 | 0.10 | 0.1% | - |
| PostController.Update | Rendering | 0.04 | 0.05 | 0.05 | 0.1% | - |
| WrenPhysics.Update | Wren | 0.01 | 0.02 | 0.02 | 0.0% | - |
| CrystalDrop.Update | Crystals | 0.01 | 0.01 | 0.01 | 0.0% | - |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 924.0 | 1.8k | 1.8k |
| Batches | 922.0 | 1.8k | 1.8k |
| SetPass | 510.8 | 1.0k | 1.0k |
| Triangles | 9.24M | 18.49M | 18.49M |
| Shadow casters | 216.0 | 432.0 | 432.0 |
| GC alloc KB / frame | 61.9 | 77.2 | 82.6 |
| GC used MB | 908.8 | 909.1 | 909.1 |
| Total used MB | 7.7k | 7.7k | 7.7k |

GC: 100% of frames allocate managed memory (avg 61.9 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 0.1 | DesertIsland | 1041,215,-1578 | 96.9 | 11.3 / 50.9 | Camera.Render 4.58 (4.48), Scripts LateUpdate 1.42 (1.65), Scripts Update 1.34 (1.50), Shadow maps 0.60 (0.57), Scripts FixedUpdate 0.53 (0.74) |
| 1.0 | DesertIsland | 1038,214,-1577 | 103.7 | 10.9 / 0.00 | Camera.Render 4.17 (4.48), Scripts LateUpdate 1.76 (1.65), Scripts Update 1.60 (1.50), Scripts FixedUpdate 0.88 (0.74), Physics 0.72 (0.64) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 1050,-1590 | DesertIsland | 24 | 49.9 | 97.1 | nothing stands out |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | DesertIsland | 49.9 | 103.7 | Wren.FixedUpdate 0.47 |
