# Perf capture report

- file: `perf_20261214_061711_ValleyIsland.csv`
- recorded: 2026-12-14 06:17:11 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x1440 , targetFrameRate: -1 , vSyncCount: 1
- length: 0.5s , 39 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene+ValleyIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 14.3 ( 70 fps ) , median 13.8 , p95 17.4 , p99 18.9 , worst 18.9
- over budget: 12.8% of frames , hitches (>2x budget): 0
- cpu main: avg 9.52 p95 10.7 | render thread: avg 2.84 p95 3.22 | gpu: avg 9.45 p95 11.5
- verdict: comfortably within budget on average; look at the hitch list for spikes.
- our measured code (self, all systems): avg 0.86 p95 1.98 ( perf tools themselves: 0.55 , timing overhead est: 0.01 )
- our code by category (avg self): Wren 0.71 , Rendering 0.13 , Crystals 0.01 , Birds 0.00 , Camera 0.00

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Camera.Render | 8.10 | 8.56 | 8.70 |
| Editor overhead | 4.31 | 7.33 | 7.72 |
| Scripts Update | 1.60 | 1.97 | 2.29 |
| Scripts LateUpdate | 1.31 | 1.43 | 1.44 |
| Wait for GPU / render thread | 0.38 | 0.94 | 0.99 |
| Shadow maps | 0.35 | 0.39 | 0.41 |
| Audio | 0.33 | 0.39 | 0.39 |
| Scripts FixedUpdate | 0.27 | 0.40 | 0.42 |
| Physics | 0.23 | 0.37 | 0.99 |
| Particles | 0.20 | 0.25 | 0.26 |
| Update renderers | 0.05 | 0.06 | 0.07 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.LateUpdate | Wren | 0.23 | 0.25 | 0.32 | 1.6% | - |
| FullBird.LateUpdate | Wren | 0.21 | 0.22 | 0.24 | 1.5% | - |
| Wren.FixedUpdate | Wren | 0.18 | 0.26 | 0.28 | 1.2% | - |
| CurveOptimizedRenderer.OnCameraPreCull | Rendering | 0.12 | 0.14 | 0.15 | 0.9% | - |
| Wren.Update | Wren | 0.08 | 0.10 | 0.12 | 0.5% | - |
| WrenPhysics.Update | Wren | 0.01 | 0.02 | 0.02 | 0.1% | - |
| CrystalDrop.Update | Crystals | 0.01 | 0.01 | 0.01 | 0.1% | - |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.01 | 0.1% | - |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 1.4k | 1.5k | 1.5k |
| Batches | 1.4k | 1.5k | 1.5k |
| SetPass | 460.5 | 463.0 | 463.0 |
| Triangles | 4.31M | 5.22M | 5.23M |
| Shadow casters | 130.4 | 150.0 | 150.0 |
| GC alloc KB / frame | 289.3 | 55.1 | 10.4k |
| GC used MB | 840.6 | 840.8 | 840.8 |
| Total used MB | 7.1k | 7.1k | 7.1k |
| Birds alive | 1.00 | 1.00 | 1.00 |

GC: 100% of frames allocate managed memory (avg 289.3 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 1650,2550 | ValleyIsland | 39 | 14.3 | 17.4 | nothing stands out |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | ValleyIsland | 14.3 | 18.9 | Wren.LateUpdate 0.23 |
