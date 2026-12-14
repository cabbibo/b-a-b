# Perf capture report

- file: `perf_20261214_064727_TutorialIsland.csv`
- recorded: 2026-12-14 06:47:27 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x30 , targetFrameRate: -1 , vSyncCount: 1
- length: 63.5s , 5584 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene+TutorialIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 11.4 ( 88 fps ) , median 11.1 , p95 14.6 , p99 18.7 , worst 47.1
- over budget: 1.6% of frames , hitches (>2x budget): 8
- cpu main: avg 7.08 p95 8.03 | render thread: avg 2.57 p95 3.03 | gpu: avg 8.92 p95 11.4
- verdict: comfortably within budget on average; look at the hitch list for spikes.
- our measured code (self, all systems): avg 0.68 p95 0.85 ( perf tools themselves: 0.00 , timing overhead est: 0.00 )
- our code by category (avg self): Wren 0.65 , Rendering 0.01 , Camera 0.01 , Crystals 0.00

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Camera.Render | 5.65 | 6.72 | 8.46 |
| Editor overhead | 3.57 | 6.51 | 26.0 |
| Scripts Update | 1.19 | 1.36 | 2.29 |
| Scripts LateUpdate | 0.90 | 1.00 | 1.21 |
| Wait for GPU / render thread | 0.50 | 0.77 | 35.6 |
| Audio | 0.37 | 0.49 | 0.65 |
| Shadow maps | 0.24 | 0.28 | 0.80 |
| Scripts FixedUpdate | 0.19 | 0.37 | 1.33 |
| Physics | 0.13 | 0.27 | 5.12 |
| Update renderers | 0.06 | 0.07 | 0.18 |
| Particles | 0.03 | 0.03 | 0.14 |
| Coroutines | 0.01 | 0.01 | 2.37 |
| GC.Collect | 0.00 | 0.00 | 12.1 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.LateUpdate | Wren | 0.24 | 0.30 | 0.42 | 2.1% | 0.24 vs 0.24 |
| FullBird.LateUpdate | Wren | 0.21 | 0.23 | 0.39 | 1.8% | 0.20 vs 0.21 |
| Wren.FixedUpdate | Wren | 0.12 | 0.23 | 0.46 | 1.0% | 0.27 vs 0.11 |
| Wren.Update | Wren | 0.07 | 0.08 | 0.23 | 0.6% | 0.07 vs 0.07 |
| WrenPhysics.Update | Wren | 0.01 | 0.02 | 0.30 | 0.1% | 0.01 vs 0.01 |
| CinematicCameraManager.Update | Camera | 0.01 | 0.01 | 0.11 | 0.1% | 0.01 vs 0.01 |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.10 | 0.1% | 0.01 vs 0.01 |
| WrenCarrying.LateUpdate | Wren | 0.00 | 0.01 | 0.04 | 0.0% | 0.00 vs 0.00 |
| WrenShardManager.Update | Wren | 0.00 | 0.00 | 0.24 | 0.0% | 0.00 vs 0.00 |
| PlaceParticlesOnDepthMap.LateUpdate | Rendering | 0.00 | 0.00 | 0.02 | 0.0% | 0.00 vs 0.00 |
| ConnectToCenter.Update | Crystals | 0.00 | 0.01 | 0.77 | 0.0% | 0.00 vs 0.00 |
| Shard.Update | Crystals | 0.00 | 0.00 | 0.10 | 0.0% | 0.00 vs 0.00 |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 1.7k | 2.1k | 4.1k |
| Batches | 1.7k | 2.1k | 4.1k |
| SetPass | 253.6 | 304.0 | 684.0 |
| Triangles | 2.89M | 3.67M | 7.45M |
| Shadow casters | 61.3 | 75.0 | 136.0 |
| GC alloc KB / frame | 22.0 | 51.8 | 461.7 |
| GC used MB | 877.8 | 902.1 | 907.5 |
| Total used MB | 9.7k | 9.7k | 9.7k |

GC: 100% of frames allocate managed memory (avg 22.0 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 29.7 | TutorialIsland | 1988,89,2278 | 39.4 | 10.5 / 9.05 | Camera.Render 6.23 (5.65), Scripts Update 1.15 (1.19), Scripts LateUpdate 0.86 (0.90), Scripts FixedUpdate 0.35 (0.19), Audio 0.30 (0.37) |
| 42.8 | TutorialIsland | 2236,174,2516 | 47.1 | 7.31 / 25.9 | Camera.Render 4.83 (5.65), Scripts Update 1.22 (1.19), Scripts LateUpdate 0.91 (0.90), Scripts FixedUpdate 0.32 (0.19), Shadow maps 0.26 (0.24) |
| 43.5 | TutorialIsland | 2243,179,2522 | 38.0 | 7.29 / 23.1 | Camera.Render 4.31 (5.65), Scripts Update 1.09 (1.19), Scripts LateUpdate 0.82 (0.90), Audio 0.27 (0.37), Shadow maps 0.26 (0.24) |
| 44.1 | TutorialIsland | 2250,183,2528 | 42.3 | 7.51 / 27.5 | Camera.Render 4.41 (5.65), Scripts Update 1.12 (1.19), Scripts LateUpdate 0.87 (0.90), Scripts FixedUpdate 0.33 (0.19), Shadow maps 0.25 (0.24) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 2010,2250 | TutorialIsland | 29 | 16.0 | 22.6 | Camera.Render +0.83, GC.Collect +0.52, GPU +0.38, Scripts FixedUpdate +0.10 |
| 1950,2190 | TutorialIsland | 91 | 11.9 | 15.0 | Camera.Render +0.83 |
| 1830,2010 | TutorialIsland | 136 | 11.9 | 14.7 | Camera.Render +0.42, Scripts Update +0.14, Audio +0.12, WrenShardManager.Update +0.10 |
| 2130,2490 | TutorialIsland | 25 | 11.8 | 15.6 | GPU +1.42, Camera.Render +0.91, Audio +0.08 |
| 1350,1530 | TutorialIsland | 132 | 11.8 | 14.9 | Camera.Render +0.62 |
| 1830,2070 | TutorialIsland | 31 | 11.8 | 14.9 | Camera.Render +0.67, Audio +0.13 |
| 1890,2190 | TutorialIsland | 81 | 11.8 | 15.1 | Camera.Render +0.81 |
| 1950,2250 | TutorialIsland | 159 | 11.7 | 14.9 | Camera.Render +0.80, GPU +0.05 |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | TutorialIsland | 11.6 | 16.5 | Wren.LateUpdate 0.24 |
| 5 | TutorialIsland | 11.4 | 19.7 | Wren.LateUpdate 0.24 |
| 10 | TutorialIsland | 11.5 | 17.5 | Wren.LateUpdate 0.24 |
| 15 | TutorialIsland | 11.5 | 16.9 | Wren.LateUpdate 0.24 |
| 20 | TutorialIsland | 11.7 | 18.0 | Wren.LateUpdate 0.24 |
| 25 | TutorialIsland | 12.1 | 39.4 | Wren.LateUpdate 0.24 |
| 30 | TutorialIsland | 11.6 | 17.9 | Wren.LateUpdate 0.24 |
| 35 | TutorialIsland | 11.7 | 17.9 | Wren.LateUpdate 0.24 |
| 40 | TutorialIsland | 14.2 | 47.1 | Wren.LateUpdate 0.24 |
| 45 | TutorialIsland | 10.4 | 16.5 | Wren.LateUpdate 0.24 |
| 50 | TutorialIsland | 10.2 | 17.4 | Wren.LateUpdate 0.24 |
| 55 | TutorialIsland | 9.74 | 15.0 | Wren.LateUpdate 0.24 |
| 60 | TutorialIsland | 11.1 | 18.0 | Wren.LateUpdate 0.24 |
