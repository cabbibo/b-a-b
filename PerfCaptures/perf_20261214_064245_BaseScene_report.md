# Perf capture report

- file: `perf_20261214_064245_BaseScene.csv`
- recorded: 2026-12-14 06:42:45 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 2560x30 , targetFrameRate: -1 , vSyncCount: 1
- length: 35.4s , 2410 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene → BaseScene+TutorialIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 14.7 ( 68 fps ) , median 11.0 , p95 24.2 , p99 29.5 , worst 3.6k
- over budget: 15.7% of frames , hitches (>2x budget): 10
- cpu main: avg 5.88 p95 6.09 | render thread: avg 1.90 p95 4.90 | gpu: avg 10.2 p95 15.8
- verdict: GPU bound (gpu 10.2 vs cpu 5.88). CPU-side work won't help much; look at shaders, overdraw, compute passes, resolution, post.
- our measured code (self, all systems): avg 0.73 p95 1.08 ( perf tools themselves: 0.00 , timing overhead est: 0.00 )
- our code by category (avg self): Wren 0.71 , Rendering 0.01 , Camera 0.01 , Crystals 0.00

## By scene

| scene | seconds | avg frame | p95 | over budget | top systems (avg) |
|---|---|---|---|---|---|
| BaseScene | 10 | 21.3 | 22.7 | 21% | Wren.LateUpdate 0.23, FullBird.LateUpdate 0.20, Wren.Update 0.01, PostController.Update 0.01 |
| BaseScene+TutorialIsland | 26 | 13.2 | 25.7 | 14% | Wren.FixedUpdate 0.25, Wren.LateUpdate 0.23, FullBird.LateUpdate 0.23, Wren.Update 0.07 |

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Editor overhead | 7.38 | 15.2 | 3.2k |
| Wait for GPU / render thread | 3.77 | 14.2 | 85.1 |
| Camera.Render | 2.91 | 6.41 | 10.5 |
| Scripts Update | 0.95 | 1.27 | 6.90 |
| Scripts LateUpdate | 0.88 | 1.02 | 3.43 |
| Audio | 0.36 | 0.46 | 0.63 |
| Coroutines | 0.29 | 0.02 | 308.5 |
| Scripts FixedUpdate | 0.28 | 0.58 | 17.0 |
| GC.Collect | 0.24 | 0.00 | 299.2 |
| Shadow maps | 0.14 | 0.20 | 0.38 |
| Physics | 0.10 | 0.20 | 2.11 |
| Update renderers | 0.06 | 0.07 | 0.16 |
| Particles | 0.03 | 0.04 | 0.14 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.LateUpdate | Wren | 0.23 | 0.27 | 0.72 | 1.5% | 0.22 vs 0.23 |
| FullBird.LateUpdate | Wren | 0.22 | 0.31 | 0.47 | 1.5% | 0.21 vs 0.22 |
| Wren.FixedUpdate | Wren | 0.20 | 0.43 | 15.4 | 1.4% | 0.33 vs 0.19 |
| Wren.Update | Wren | 0.06 | 0.08 | 0.61 | 0.4% | 0.07 vs 0.06 |
| CinematicCameraManager.Update | Camera | 0.01 | 0.01 | 1.42 | 0.1% | 0.02 vs 0.01 |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.02 | 0.1% | 0.01 vs 0.01 |
| WrenCarrying.LateUpdate | Wren | 0.01 | 0.01 | 0.03 | 0.0% | 0.00 vs 0.01 |
| PlaceParticlesOnDepthMap.LateUpdate | Rendering | 0.00 | 0.01 | 0.03 | 0.0% | 0.00 vs 0.00 |
| WrenPhysics.Update | Wren | 0.00 | 0.00 | 0.08 | 0.0% | 0.00 vs 0.00 |
| ConnectToCenter.Update | Crystals | 0.00 | 0.00 | 0.31 | 0.0% | 0.00 vs 0.00 |
| WrenShardManager.Update | Wren | 0.00 | 0.00 | 0.02 | 0.0% | 0.00 vs 0.00 |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 106.2 | 264.0 | 276.0 |
| Batches | 106.2 | 264.0 | 276.0 |
| SetPass | 111.8 | 262.0 | 274.0 |
| Triangles | 0.48M | 1.21M | 1.21M |
| Shadow casters | 15.5 | 28.0 | 56.0 |
| GC alloc KB / frame | 30.6 | 51.2 | 7.7k |
| GC used MB | 812.7 | 963.5 | 965.4 |
| Total used MB | 9.6k | 9.7k | 9.7k |

GC: 100% of frames allocate managed memory (avg 30.6 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 9.1 | BaseScene | 0,0,0 | 3.6k | 4.52 / 12.0 | Coroutines 300.9 (0.29), GC.Collect 286.1 (0.24), Camera.Render 1.97 (2.91), Scripts LateUpdate 1.39 (0.88), Scripts Update 1.15 (0.95) |
| 9.7 | BaseScene | 0,0,0 | 115.0 | 9.75 / 17.0 | Camera.Render 1.98 (2.91), Scripts Update 1.34 (0.95), Physics 0.82 (0.10), Scripts LateUpdate 0.81 (0.88), Scripts FixedUpdate 0.45 (0.28) |
| 10.5 | TutorialIsland | 0,0,0 | 767.4 | 9.19 / 3.05 | Camera.Render 9.47 (2.91), Scripts Update 6.70 (0.95), Scripts LateUpdate 1.30 (0.88), ConnectToCenter.Update 0.31 (0.00), Audio 0.23 (0.36) |
| 11.4 | TutorialIsland | 725,2651,753 | 346.4 | 4.04 / 11.2 | Coroutines 308.5 (0.29), GC.Collect 299.2 (0.24), Scripts FixedUpdate 17.0 (0.28), Wren.FixedUpdate 15.4 (0.20), Camera.Render 10.5 (2.91) |
| 22.1 | TutorialIsland | 725,2651,753 | 29.8 | 5.54 / 15.4 | Camera.Render 1.85 (2.91), Scripts Update 0.85 (0.95), Scripts LateUpdate 0.82 (0.88), Audio 0.33 (0.36), Wren.LateUpdate 0.22 (0.23) |
| 22.9 | TutorialIsland | 725,2651,753 | 30.9 | 4.33 / 16.7 | Camera.Render 1.86 (2.91), Scripts Update 0.86 (0.95), Scripts LateUpdate 0.80 (0.88), Audio 0.33 (0.36), Wren.LateUpdate 0.21 (0.23) |
| 24.3 | TutorialIsland | 725,2651,753 | 31.0 | 5.43 / 15.0 | Camera.Render 1.98 (2.91), Scripts Update 0.83 (0.95), Scripts LateUpdate 0.82 (0.88), Audio 0.37 (0.36), Wren.LateUpdate 0.22 (0.23) |
| 25.2 | TutorialIsland | 725,2651,753 | 31.2 | 5.31 / 15.8 | Camera.Render 1.83 (2.91), Scripts LateUpdate 0.93 (0.88), Scripts Update 0.91 (0.95), Scripts FixedUpdate 0.49 (0.28), Wren.FixedUpdate 0.38 (0.20) |
| 26.8 | TutorialIsland | 725,2651,753 | 30.2 | 4.91 / 16.6 | Camera.Render 1.94 (2.91), Scripts LateUpdate 0.85 (0.88), Scripts Update 0.82 (0.95), Scripts FixedUpdate 0.50 (0.28), Audio 0.40 (0.36) |
| 27.3 | TutorialIsland | 725,2651,753 | 30.3 | 6.15 / 15.6 | Camera.Render 1.78 (2.91), Scripts LateUpdate 0.80 (0.88), Scripts Update 0.79 (0.95), Scripts FixedUpdate 0.49 (0.28), Audio 0.40 (0.36) |
| 28.4 | TutorialIsland | 725,2651,753 | 32.0 | 6.53 / 15.2 | Camera.Render 1.69 (2.91), Scripts LateUpdate 0.80 (0.88), Scripts Update 0.79 (0.95), Audio 0.42 (0.36), Wren.LateUpdate 0.21 (0.23) |
| 29.4 | TutorialIsland | 725,2651,753 | 29.6 | 5.90 / 15.4 | Camera.Render 1.73 (2.91), Scripts Update 0.92 (0.95), Scripts LateUpdate 0.82 (0.88), Scripts FixedUpdate 0.58 (0.28), Wren.FixedUpdate 0.47 (0.20) |
| 32.9 | TutorialIsland | 725,2651,753 | 31.5 | 5.63 / 15.5 | Camera.Render 2.04 (2.91), Scripts Update 0.87 (0.95), Scripts LateUpdate 0.81 (0.88), Audio 0.44 (0.36), Wren.LateUpdate 0.22 (0.23) |
| 34.1 | TutorialIsland | 725,2651,753 | 30.3 | 5.59 / 15.9 | Camera.Render 1.90 (2.91), Scripts LateUpdate 1.04 (0.88), Scripts Update 0.92 (0.95), Scripts FixedUpdate 0.51 (0.28), Wren.FixedUpdate 0.38 (0.20) |
| 35.3 | TutorialIsland | 725,2651,753 | 31.3 | 5.79 / 15.8 | Camera.Render 1.85 (2.91), Scripts LateUpdate 0.71 (0.88), Scripts Update 0.59 (0.95), Scripts FixedUpdate 0.51 (0.28), Wren.FixedUpdate 0.39 (0.20) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 30,30 | TutorialIsland | 44 | 29.6 | 22.5 | Scripts Update +0.18 |
| 30,30 | BaseScene | 455 | 21.3 | 22.7 | GC.Collect +0.39, Coroutines +0.37, Scripts Update +0.28 |
| 750,750 | TutorialIsland | 1911 | 12.8 | 25.7 | Camera.Render +0.30, GPU +0.09, Scripts FixedUpdate +0.05, Wren.FixedUpdate +0.05 |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | BaseScene | 12.4 | 25.5 | Wren.LateUpdate 0.23 |
| 5 | BaseScene | 93.8 | 3.6k | Wren.LateUpdate 0.24 |
| 10 | TutorialIsland | 14.3 | 767.4 | Wren.LateUpdate 0.24 |
| 15 | TutorialIsland | 9.38 | 18.2 | Wren.LateUpdate 0.23 |
| 20 | TutorialIsland | 13.0 | 31.2 | Wren.FixedUpdate 0.26 |
| 25 | TutorialIsland | 15.7 | 32.0 | Wren.FixedUpdate 0.30 |
| 31 | TutorialIsland | 15.7 | 31.5 | Wren.FixedUpdate 0.31 |
