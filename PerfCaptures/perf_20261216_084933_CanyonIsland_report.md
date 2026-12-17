# Perf capture report

- file: `perf_20261216_084933_CanyonIsland.csv`
- recorded: 2026-12-16 08:49:33 , editor
- gpu: NVIDIA GeForce RTX 3080 , quality: Ultra , resolution: 1469x839 , targetFrameRate: -1 , vSyncCount: 1
- length: 1200.0s , 91745 frames , budget 16.7 ms ( 60 fps )
- scenes: BaseScene+CanyonIsland
- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build.
- units: ms unless noted. "self" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code).

## Overview

- frame: avg 13.1 ( 76 fps ) , median 12.9 , p95 20.1 , p99 22.9 , worst 55.6
- over budget: 12.5% of frames , hitches (>2x budget): 28
- cpu main: avg 9.14 p95 9.94 | render thread: avg 3.00 p95 3.26 | gpu: avg 2.83 p95 13.4
- verdict: CPU main thread bound (main 9.14 vs gpu 2.83). The system tables below say where it goes.
- our measured code (self, all systems): avg 1.18 p95 1.37 ( perf tools themselves: 0.00 , timing overhead est: 0.01 )
- our code by category (avg self): Wren 0.74 , World 0.21 , Rendering 0.19 , Creatures 0.03 , Audio 0.01 , Crystals 0.01 , Camera 0.00

## Engine breakdown (inclusive)

| marker | avg | p95 | max |
|---|---|---|---|
| Scripts LateUpdate | 5.23 | 11.4 | 13.7 |
| Camera.Render | 3.47 | 3.82 | 8.06 |
| Wait for GPU / render thread | 2.42 | 8.90 | 21.8 |
| Scripts Update | 1.16 | 1.29 | 36.7 |
| Shadow maps | 0.82 | 0.95 | 1.52 |
| Audio | 0.49 | 0.54 | 0.76 |
| Scripts FixedUpdate | 0.29 | 0.49 | 37.1 |
| Physics | 0.15 | 0.27 | 0.82 |
| Particles | 0.09 | 0.10 | 0.31 |
| GC.Collect | 0.00 | 0.00 | 13.9 |
| Update renderers | 0.00 | 0.00 | 0.17 |
| Timeline update | 0.00 | 0.00 | 0.11 |
| Coroutines | 0.00 | 0.00 | 0.10 |
| Skinned meshes | 0.00 | 0.00 | 0.10 |
| Animation / Timeline end | 0.00 | 0.00 | 0.10 |

## Our systems (self ms, top 40 by avg)

| system | category | avg | p95 | max | share of frame | in slow frames vs normal |
|---|---|---|---|---|---|---|
| Wren.LateUpdate | Wren | 0.25 | 0.29 | 0.62 | 1.9% | 0.25 vs 0.25 |
| FullBird.LateUpdate | Wren | 0.20 | 0.22 | 0.42 | 1.5% | 0.20 vs 0.20 |
| Wren.FixedUpdate | Wren | 0.20 | 0.33 | 37.0 | 1.5% | 0.36 vs 0.19 |
| CurveOptimizedRenderer.OnCameraPreCull | Rendering | 0.18 | 0.20 | 0.38 | 1.3% | 0.19 vs 0.17 |
| FlameDarkness.Update | World | 0.15 | 0.17 | 3.48 | 1.2% | 0.15 vs 0.15 |
| Wren.Update | Wren | 0.07 | 0.09 | 0.28 | 0.6% | 0.07 vs 0.07 |
| TempleFlames.Update | World | 0.06 | 0.06 | 2.40 | 0.4% | 0.06 vs 0.06 |
| ButterflySpawner.Update | Creatures | 0.03 | 0.03 | 0.23 | 0.2% | 0.02 vs 0.03 |
| WrenPhysics.Update | Wren | 0.01 | 0.02 | 0.38 | 0.1% | 0.01 vs 0.01 |
| PostController.Update | Rendering | 0.01 | 0.01 | 0.14 | 0.1% | 0.01 vs 0.01 |
| IslandAudio.Update | Audio | 0.01 | 0.01 | 0.16 | 0.0% | 0.01 vs 0.01 |
| CrystalDrop.Update | Crystals | 0.01 | 0.01 | 0.12 | 0.0% | 0.01 vs 0.01 |
| WrenCarrying.LateUpdate | Wren | 0.00 | 0.01 | 0.19 | 0.0% | 0.00 vs 0.00 |
| CinematicCameraManager.Update | Camera | 0.00 | 0.01 | 0.22 | 0.0% | 0.00 vs 0.00 |
| PlaceParticlesOnDepthMap.LateUpdate | Rendering | 0.00 | 0.00 | 0.11 | 0.0% | 0.00 vs 0.00 |
| FlameTorchShadows.Update | World | 0.00 | 0.00 | 0.12 | 0.0% | 0.00 vs 0.00 |
| CrystalDrop.LateUpdate | Crystals | 0.00 | 0.00 | 0.01 | 0.0% | 0.00 vs 0.00 |

## Counts and memory

| counter | avg | p95 | max |
|---|---|---|---|
| Draw calls | 1.0k | 1.1k | 1.1k |
| Batches | 1.0k | 1.1k | 1.1k |
| SetPass | 346.3 | 351.0 | 351.0 |
| Triangles | 22.82M | 23.06M | 23.06M |
| Shadow casters | 515.6 | 521.0 | 521.0 |
| GC alloc KB / frame | 36.5 | 37.5 | 1.2k |
| GC used MB | 1.2k | 1.3k | 1.5k |
| Total used MB | 15.9k | 16.0k | 16.2k |

GC: 100% of frames allocate managed memory (avg 36.5 KB/frame). Steady per-frame allocation leads to GC.Collect hitches.

## Worst frames (spaced ≥0.5s apart)

| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |
|---|---|---|---|---|---|
| 2.5 | CanyonIsland | 2606,992,2400 | 50.3 | 5.48 / 0.00 | Camera.Render 4.04 (3.47), Scripts Update 1.16 (1.16), Scripts LateUpdate 0.99 (5.23), Shadow maps 0.37 (0.82), Audio 0.33 (0.49) |
| 16.1 | CanyonIsland | 2604,992,2399 | 50.2 | 10.2 / 0.00 | Scripts LateUpdate 3.75 (5.23), Camera.Render 3.74 (3.47), Scripts Update 1.31 (1.16), Shadow maps 0.96 (0.82), Audio 0.48 (0.49) |
| 268.9 | CanyonIsland | 2604,992,2399 | 48.3 | 12.5 / 13.1 | Camera.Render 3.31 (3.47), Scripts LateUpdate 3.25 (5.23), Scripts Update 1.19 (1.16), Shadow maps 0.74 (0.82), Audio 0.50 (0.49) |
| 370.0 | CanyonIsland | 2604,992,2399 | 47.5 | 12.7 / 14.4 | Camera.Render 3.48 (3.47), Scripts LateUpdate 3.34 (5.23), Scripts Update 1.39 (1.16), Shadow maps 0.84 (0.82), Audio 0.50 (0.49) |
| 421.6 | CanyonIsland | 2604,992,2399 | 48.1 | 13.3 / 14.3 | Scripts Update 36.7 (1.16), GC.Collect 12.3 (0.00), Camera.Render 4.10 (3.47), Scripts LateUpdate 3.88 (5.23), Shadow maps 0.77 (0.82) |
| 473.2 | CanyonIsland | 2604,992,2399 | 50.1 | 12.5 / 13.4 | Camera.Render 3.67 (3.47), Scripts LateUpdate 3.41 (5.23), Scripts Update 1.21 (1.16), Shadow maps 0.85 (0.82), Audio 0.49 (0.49) |
| 525.4 | CanyonIsland | 2604,992,2399 | 48.8 | 13.4 / 14.9 | Camera.Render 3.53 (3.47), Scripts LateUpdate 3.27 (5.23), Scripts Update 1.24 (1.16), Shadow maps 0.81 (0.82), Audio 0.47 (0.49) |
| 578.0 | CanyonIsland | 2604,992,2399 | 50.0 | 12.9 / 13.1 | Camera.Render 3.29 (3.47), Scripts LateUpdate 3.24 (5.23), Scripts Update 1.25 (1.16), Shadow maps 0.78 (0.82), Audio 0.48 (0.49) |
| 631.1 | CanyonIsland | 2604,992,2399 | 49.0 | 12.1 / 13.9 | Camera.Render 3.33 (3.47), Scripts LateUpdate 3.20 (5.23), Scripts Update 1.25 (1.16), Shadow maps 0.78 (0.82), Scripts FixedUpdate 0.57 (0.29) |
| 684.7 | CanyonIsland | 2604,992,2399 | 49.4 | 12.1 / 0.00 | Scripts FixedUpdate 37.1 (0.29), Wren.FixedUpdate 37.0 (0.20), GC.Collect 13.1 (0.00), Camera.Render 4.13 (3.47), Scripts LateUpdate 3.72 (5.23) |
| 738.7 | CanyonIsland | 2604,992,2399 | 49.1 | 12.8 / 14.1 | GC.Collect 13.1 (0.00), Camera.Render 3.34 (3.47), Scripts LateUpdate 3.27 (5.23), Scripts Update 1.23 (1.16), Shadow maps 0.81 (0.82) |
| 793.2 | CanyonIsland | 2604,992,2399 | 49.3 | 12.9 / 15.0 | Camera.Render 3.35 (3.47), Scripts LateUpdate 3.24 (5.23), Scripts Update 1.28 (1.16), Shadow maps 0.79 (0.82), Audio 0.49 (0.49) |
| 848.3 | CanyonIsland | 2604,992,2399 | 48.2 | 12.1 / 13.5 | GC.Collect 13.4 (0.00), Camera.Render 3.42 (3.47), Scripts LateUpdate 3.25 (5.23), Scripts Update 1.29 (1.16), Shadow maps 0.84 (0.82) |
| 903.8 | CanyonIsland | 2604,992,2399 | 53.1 | 12.7 / 14.1 | Camera.Render 3.92 (3.47), Scripts LateUpdate 3.23 (5.23), Scripts Update 1.20 (1.16), Shadow maps 0.75 (0.82), Audio 0.49 (0.49) |
| 960.8 | CanyonIsland | 2604,992,2399 | 55.6 | 14.8 / 17.0 | Scripts LateUpdate 3.56 (5.23), Camera.Render 3.44 (3.47), Scripts Update 1.36 (1.16), Shadow maps 0.78 (0.82), Audio 0.50 (0.49) |

## Hotspots by place (60 m cells, ≥20 frames, by avg frame time)

| center x,z | scene | frames | avg frame | p95 | systems above their usual here |
|---|---|---|---|---|---|
| 2610,2370 | CanyonIsland | 91475 | 13.1 | 20.1 | nothing stands out |
| 2610,2430 | CanyonIsland | 270 | 7.43 | 8.73 | GPU +3.36, Camera.Render +0.13, Update renderers +0.07 |

## Timeline (5s buckets)

| t (s) | scene | avg frame | worst | top system (self avg) |
|---|---|---|---|---|
| 0 | CanyonIsland | 8.07 | 50.3 | Wren.LateUpdate 0.26 |
| 5 | CanyonIsland | 7.57 | 20.7 | Wren.LateUpdate 0.26 |
| 10 | CanyonIsland | 7.66 | 34.0 | Wren.LateUpdate 0.26 |
| 15 | CanyonIsland | 13.4 | 50.2 | Wren.LateUpdate 0.26 |
| 20 | CanyonIsland | 13.6 | 36.8 | Wren.LateUpdate 0.26 |
| 25 | CanyonIsland | 13.2 | 32.0 | Wren.LateUpdate 0.25 |
| 30 | CanyonIsland | 13.2 | 29.5 | Wren.LateUpdate 0.25 |
| 35 | CanyonIsland | 13.2 | 31.4 | Wren.LateUpdate 0.25 |
| 40 | CanyonIsland | 13.2 | 26.2 | Wren.LateUpdate 0.25 |
| 45 | CanyonIsland | 13.2 | 33.0 | Wren.LateUpdate 0.25 |
| 50 | CanyonIsland | 13.2 | 26.6 | Wren.LateUpdate 0.25 |
| 55 | CanyonIsland | 13.2 | 26.5 | Wren.LateUpdate 0.25 |
| 60 | CanyonIsland | 13.2 | 29.7 | Wren.LateUpdate 0.25 |
| 65 | CanyonIsland | 13.2 | 29.5 | Wren.LateUpdate 0.25 |
| 70 | CanyonIsland | 13.4 | 47.0 | Wren.LateUpdate 0.26 |
| 75 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.26 |
| 80 | CanyonIsland | 13.3 | 29.4 | Wren.LateUpdate 0.26 |
| 85 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 90 | CanyonIsland | 13.3 | 32.7 | Wren.LateUpdate 0.25 |
| 95 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 100 | CanyonIsland | 13.2 | 31.9 | Wren.LateUpdate 0.26 |
| 105 | CanyonIsland | 13.2 | 31.9 | Wren.LateUpdate 0.25 |
| 110 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 115 | CanyonIsland | 13.2 | 22.6 | Wren.LateUpdate 0.25 |
| 120 | CanyonIsland | 13.2 | 45.6 | Wren.LateUpdate 0.25 |
| 125 | CanyonIsland | 13.2 | 29.2 | Wren.LateUpdate 0.25 |
| 130 | CanyonIsland | 13.2 | 26.6 | Wren.LateUpdate 0.25 |
| 135 | CanyonIsland | 13.2 | 29.9 | Wren.LateUpdate 0.25 |
| 140 | CanyonIsland | 13.2 | 26.7 | Wren.LateUpdate 0.25 |
| 145 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 150 | CanyonIsland | 13.2 | 31.9 | Wren.LateUpdate 0.25 |
| 155 | CanyonIsland | 13.2 | 22.7 | Wren.LateUpdate 0.25 |
| 160 | CanyonIsland | 13.1 | 26.9 | Wren.LateUpdate 0.25 |
| 165 | CanyonIsland | 13.2 | 45.8 | Wren.LateUpdate 0.25 |
| 170 | CanyonIsland | 13.2 | 28.8 | Wren.LateUpdate 0.25 |
| 175 | CanyonIsland | 13.2 | 26.5 | Wren.LateUpdate 0.25 |
| 180 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.25 |
| 185 | CanyonIsland | 13.2 | 32.5 | Wren.LateUpdate 0.25 |
| 190 | CanyonIsland | 13.2 | 26.8 | Wren.LateUpdate 0.25 |
| 195 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 200 | CanyonIsland | 13.1 | 32.2 | Wren.LateUpdate 0.25 |
| 205 | CanyonIsland | 13.2 | 26.6 | Wren.LateUpdate 0.25 |
| 210 | CanyonIsland | 13.2 | 24.6 | Wren.LateUpdate 0.25 |
| 215 | CanyonIsland | 13.3 | 46.2 | Wren.LateUpdate 0.25 |
| 220 | CanyonIsland | 13.2 | 26.8 | Wren.LateUpdate 0.25 |
| 225 | CanyonIsland | 13.2 | 29.9 | Wren.LateUpdate 0.25 |
| 230 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.25 |
| 235 | CanyonIsland | 13.2 | 23.1 | Wren.LateUpdate 0.25 |
| 240 | CanyonIsland | 13.1 | 30.1 | Wren.LateUpdate 0.25 |
| 245 | CanyonIsland | 13.2 | 23.4 | Wren.LateUpdate 0.25 |
| 250 | CanyonIsland | 13.2 | 30.1 | Wren.LateUpdate 0.25 |
| 255 | CanyonIsland | 13.2 | 29.3 | Wren.LateUpdate 0.25 |
| 260 | CanyonIsland | 13.2 | 29.0 | Wren.LateUpdate 0.25 |
| 265 | CanyonIsland | 13.3 | 48.3 | Wren.LateUpdate 0.25 |
| 270 | CanyonIsland | 13.2 | 32.9 | Wren.LateUpdate 0.25 |
| 275 | CanyonIsland | 13.2 | 29.3 | Wren.LateUpdate 0.25 |
| 280 | CanyonIsland | 13.2 | 29.3 | Wren.LateUpdate 0.25 |
| 285 | CanyonIsland | 13.2 | 31.7 | Wren.LateUpdate 0.25 |
| 290 | CanyonIsland | 13.2 | 30.1 | Wren.LateUpdate 0.25 |
| 295 | CanyonIsland | 13.2 | 26.3 | Wren.LateUpdate 0.25 |
| 300 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 305 | CanyonIsland | 13.2 | 32.7 | Wren.LateUpdate 0.25 |
| 310 | CanyonIsland | 13.2 | 28.6 | Wren.LateUpdate 0.25 |
| 315 | CanyonIsland | 13.3 | 46.0 | Wren.LateUpdate 0.25 |
| 320 | CanyonIsland | 13.1 | 28.9 | Wren.LateUpdate 0.25 |
| 325 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 330 | CanyonIsland | 13.2 | 29.5 | Wren.LateUpdate 0.25 |
| 335 | CanyonIsland | 13.2 | 29.5 | Wren.LateUpdate 0.25 |
| 340 | CanyonIsland | 13.2 | 32.5 | Wren.LateUpdate 0.25 |
| 345 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 350 | CanyonIsland | 13.2 | 32.0 | Wren.LateUpdate 0.25 |
| 355 | CanyonIsland | 13.2 | 23.6 | Wren.LateUpdate 0.25 |
| 361 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 366 | CanyonIsland | 13.3 | 47.5 | Wren.LateUpdate 0.25 |
| 371 | CanyonIsland | 13.2 | 26.7 | Wren.LateUpdate 0.25 |
| 376 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 381 | CanyonIsland | 13.1 | 29.0 | Wren.LateUpdate 0.25 |
| 386 | CanyonIsland | 13.2 | 23.1 | Wren.LateUpdate 0.25 |
| 391 | CanyonIsland | 13.2 | 26.1 | Wren.LateUpdate 0.25 |
| 396 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 401 | CanyonIsland | 13.1 | 32.3 | Wren.LateUpdate 0.25 |
| 406 | CanyonIsland | 13.2 | 31.9 | Wren.LateUpdate 0.25 |
| 411 | CanyonIsland | 13.2 | 28.9 | Wren.LateUpdate 0.25 |
| 416 | CanyonIsland | 13.2 | 29.6 | Wren.LateUpdate 0.25 |
| 421 | CanyonIsland | 13.3 | 48.1 | Wren.LateUpdate 0.25 |
| 426 | CanyonIsland | 13.2 | 23.1 | Wren.LateUpdate 0.25 |
| 431 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 436 | CanyonIsland | 13.2 | 32.1 | Wren.LateUpdate 0.25 |
| 441 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.26 |
| 446 | CanyonIsland | 13.1 | 26.5 | Wren.LateUpdate 0.25 |
| 451 | CanyonIsland | 13.2 | 27.2 | Wren.LateUpdate 0.26 |
| 456 | CanyonIsland | 13.2 | 29.4 | Wren.LateUpdate 0.25 |
| 461 | CanyonIsland | 13.2 | 29.5 | Wren.LateUpdate 0.25 |
| 466 | CanyonIsland | 13.2 | 29.4 | Wren.LateUpdate 0.25 |
| 471 | CanyonIsland | 13.3 | 50.1 | Wren.LateUpdate 0.26 |
| 476 | CanyonIsland | 13.2 | 26.4 | Wren.LateUpdate 0.25 |
| 481 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 486 | CanyonIsland | 13.2 | 31.7 | Wren.LateUpdate 0.25 |
| 491 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 496 | CanyonIsland | 13.2 | 26.4 | Wren.LateUpdate 0.25 |
| 501 | CanyonIsland | 13.2 | 29.2 | Wren.LateUpdate 0.25 |
| 506 | CanyonIsland | 13.2 | 29.3 | Wren.LateUpdate 0.25 |
| 511 | CanyonIsland | 13.1 | 29.6 | Wren.LateUpdate 0.25 |
| 516 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.25 |
| 521 | CanyonIsland | 13.4 | 48.8 | Wren.LateUpdate 0.25 |
| 526 | CanyonIsland | 13.1 | 30.1 | Wren.LateUpdate 0.25 |
| 531 | CanyonIsland | 13.2 | 28.9 | Wren.LateUpdate 0.25 |
| 536 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 541 | CanyonIsland | 13.2 | 26.8 | Wren.LateUpdate 0.25 |
| 546 | CanyonIsland | 13.2 | 32.0 | Wren.LateUpdate 0.25 |
| 551 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.25 |
| 556 | CanyonIsland | 13.1 | 28.4 | Wren.LateUpdate 0.25 |
| 561 | CanyonIsland | 13.1 | 29.9 | Wren.LateUpdate 0.25 |
| 566 | CanyonIsland | 13.2 | 31.9 | Wren.LateUpdate 0.25 |
| 571 | CanyonIsland | 13.2 | 29.1 | Wren.LateUpdate 0.25 |
| 576 | CanyonIsland | 13.3 | 50.0 | Wren.LateUpdate 0.25 |
| 581 | CanyonIsland | 13.2 | 29.3 | Wren.LateUpdate 0.25 |
| 586 | CanyonIsland | 13.1 | 26.8 | Wren.LateUpdate 0.25 |
| 591 | CanyonIsland | 13.2 | 25.7 | Wren.LateUpdate 0.25 |
| 596 | CanyonIsland | 13.2 | 29.8 | Wren.LateUpdate 0.25 |
| 601 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 606 | CanyonIsland | 13.2 | 28.7 | Wren.LateUpdate 0.25 |
| 611 | CanyonIsland | 13.2 | 29.7 | Wren.LateUpdate 0.25 |
| 616 | CanyonIsland | 13.1 | 29.8 | Wren.LateUpdate 0.25 |
| 621 | CanyonIsland | 13.2 | 26.5 | Wren.LateUpdate 0.25 |
| 626 | CanyonIsland | 13.3 | 30.1 | Wren.LateUpdate 0.25 |
| 631 | CanyonIsland | 13.2 | 49.0 | Wren.LateUpdate 0.26 |
| 636 | CanyonIsland | 13.2 | 26.1 | Wren.LateUpdate 0.25 |
| 641 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 646 | CanyonIsland | 13.2 | 29.6 | Wren.LateUpdate 0.25 |
| 651 | CanyonIsland | 13.2 | 31.4 | Wren.LateUpdate 0.25 |
| 656 | CanyonIsland | 13.2 | 29.0 | Wren.LateUpdate 0.25 |
| 661 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 666 | CanyonIsland | 13.2 | 29.4 | Wren.LateUpdate 0.25 |
| 671 | CanyonIsland | 13.2 | 29.6 | Wren.LateUpdate 0.25 |
| 676 | CanyonIsland | 13.2 | 29.6 | Wren.LateUpdate 0.26 |
| 681 | CanyonIsland | 13.3 | 49.4 | Wren.FixedUpdate 0.30 |
| 686 | CanyonIsland | 13.2 | 23.2 | Wren.LateUpdate 0.25 |
| 691 | CanyonIsland | 13.1 | 32.2 | Wren.LateUpdate 0.25 |
| 696 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 701 | CanyonIsland | 13.2 | 26.1 | Wren.LateUpdate 0.25 |
| 706 | CanyonIsland | 13.2 | 26.5 | Wren.LateUpdate 0.25 |
| 711 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 716 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 721 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 726 | CanyonIsland | 13.2 | 26.4 | Wren.LateUpdate 0.25 |
| 731 | CanyonIsland | 13.2 | 32.7 | Wren.LateUpdate 0.25 |
| 736 | CanyonIsland | 13.3 | 49.1 | Wren.LateUpdate 0.26 |
| 741 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 746 | CanyonIsland | 13.2 | 29.3 | Wren.LateUpdate 0.25 |
| 751 | CanyonIsland | 13.2 | 29.6 | Wren.LateUpdate 0.25 |
| 756 | CanyonIsland | 13.2 | 26.0 | Wren.LateUpdate 0.25 |
| 761 | CanyonIsland | 13.2 | 26.6 | Wren.LateUpdate 0.25 |
| 766 | CanyonIsland | 13.2 | 32.0 | Wren.LateUpdate 0.25 |
| 771 | CanyonIsland | 13.1 | 26.8 | Wren.LateUpdate 0.25 |
| 776 | CanyonIsland | 13.2 | 32.1 | Wren.LateUpdate 0.25 |
| 781 | CanyonIsland | 13.2 | 32.1 | Wren.LateUpdate 0.25 |
| 786 | CanyonIsland | 13.2 | 26.4 | Wren.LateUpdate 0.25 |
| 791 | CanyonIsland | 13.3 | 49.3 | Wren.LateUpdate 0.26 |
| 796 | CanyonIsland | 13.2 | 32.7 | Wren.LateUpdate 0.25 |
| 801 | CanyonIsland | 13.2 | 29.0 | Wren.LateUpdate 0.25 |
| 806 | CanyonIsland | 13.2 | 32.7 | Wren.LateUpdate 0.25 |
| 811 | CanyonIsland | 13.2 | 29.4 | Wren.LateUpdate 0.25 |
| 816 | CanyonIsland | 13.2 | 23.2 | Wren.LateUpdate 0.25 |
| 821 | CanyonIsland | 13.2 | 28.5 | Wren.LateUpdate 0.25 |
| 826 | CanyonIsland | 13.2 | 29.0 | Wren.LateUpdate 0.25 |
| 831 | CanyonIsland | 13.2 | 28.8 | Wren.LateUpdate 0.25 |
| 836 | CanyonIsland | 13.2 | 27.6 | Wren.LateUpdate 0.25 |
| 841 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 846 | CanyonIsland | 13.3 | 48.2 | Wren.LateUpdate 0.25 |
| 851 | CanyonIsland | 13.2 | 26.2 | Wren.LateUpdate 0.25 |
| 856 | CanyonIsland | 13.2 | 27.0 | Wren.LateUpdate 0.25 |
| 861 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 866 | CanyonIsland | 13.2 | 32.5 | Wren.LateUpdate 0.25 |
| 871 | CanyonIsland | 13.2 | 29.7 | Wren.LateUpdate 0.25 |
| 876 | CanyonIsland | 13.2 | 29.6 | Wren.LateUpdate 0.25 |
| 881 | CanyonIsland | 13.2 | 26.4 | Wren.LateUpdate 0.25 |
| 886 | CanyonIsland | 13.2 | 23.9 | Wren.LateUpdate 0.25 |
| 891 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 896 | CanyonIsland | 13.2 | 29.4 | Wren.LateUpdate 0.25 |
| 901 | CanyonIsland | 13.3 | 53.1 | Wren.LateUpdate 0.25 |
| 906 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 911 | CanyonIsland | 13.2 | 28.7 | Wren.LateUpdate 0.25 |
| 916 | CanyonIsland | 13.2 | 32.4 | Wren.LateUpdate 0.25 |
| 921 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.25 |
| 926 | CanyonIsland | 13.2 | 26.8 | Wren.LateUpdate 0.25 |
| 931 | CanyonIsland | 13.2 | 32.9 | Wren.LateUpdate 0.25 |
| 936 | CanyonIsland | 13.2 | 26.6 | Wren.LateUpdate 0.25 |
| 941 | CanyonIsland | 13.2 | 32.1 | Wren.LateUpdate 0.25 |
| 946 | CanyonIsland | 13.1 | 29.0 | Wren.LateUpdate 0.25 |
| 951 | CanyonIsland | 13.2 | 29.7 | Wren.LateUpdate 0.25 |
| 956 | CanyonIsland | 13.6 | 55.6 | Wren.LateUpdate 0.25 |
| 961 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 966 | CanyonIsland | 13.2 | 26.2 | Wren.LateUpdate 0.25 |
| 971 | CanyonIsland | 13.2 | 29.5 | Wren.LateUpdate 0.26 |
| 976 | CanyonIsland | 13.2 | 29.2 | Wren.LateUpdate 0.25 |
| 981 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 986 | CanyonIsland | 13.2 | 31.8 | Wren.LateUpdate 0.25 |
| 991 | CanyonIsland | 13.2 | 26.6 | Wren.LateUpdate 0.25 |
| 996 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.25 |
| 1001 | CanyonIsland | 13.2 | 31.9 | Wren.LateUpdate 0.25 |
| 1006 | CanyonIsland | 13.3 | 44.1 | Wren.LateUpdate 0.25 |
| 1011 | CanyonIsland | 13.2 | 32.3 | Wren.LateUpdate 0.25 |
| 1016 | CanyonIsland | 13.2 | 30.3 | Wren.LateUpdate 0.25 |
| 1021 | CanyonIsland | 13.2 | 29.0 | Wren.LateUpdate 0.25 |
| 1027 | CanyonIsland | 13.2 | 28.4 | Wren.LateUpdate 0.25 |
| 1032 | CanyonIsland | 13.2 | 26.4 | Wren.LateUpdate 0.25 |
| 1037 | CanyonIsland | 13.2 | 32.0 | Wren.LateUpdate 0.25 |
| 1042 | CanyonIsland | 13.2 | 28.5 | Wren.LateUpdate 0.25 |
| 1047 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.25 |
| 1052 | CanyonIsland | 13.2 | 43.0 | Wren.LateUpdate 0.25 |
| 1057 | CanyonIsland | 13.2 | 31.6 | Wren.LateUpdate 0.25 |
| 1062 | CanyonIsland | 13.2 | 32.6 | Wren.LateUpdate 0.25 |
| 1067 | CanyonIsland | 13.2 | 26.9 | Wren.LateUpdate 0.26 |
| 1072 | CanyonIsland | 13.1 | 32.5 | Wren.LateUpdate 0.25 |
| 1077 | CanyonIsland | 13.2 | 28.6 | Wren.LateUpdate 0.25 |
| 1082 | CanyonIsland | 13.2 | 29.2 | Wren.LateUpdate 0.25 |
| 1087 | CanyonIsland | 13.2 | 28.8 | Wren.LateUpdate 0.25 |
| 1092 | CanyonIsland | 13.1 | 31.9 | Wren.LateUpdate 0.25 |
| 1097 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 1102 | CanyonIsland | 13.3 | 47.3 | Wren.LateUpdate 0.25 |
| 1107 | CanyonIsland | 13.1 | 28.9 | Wren.LateUpdate 0.25 |
| 1112 | CanyonIsland | 13.2 | 29.5 | Wren.LateUpdate 0.25 |
| 1117 | CanyonIsland | 13.1 | 29.5 | Wren.LateUpdate 0.25 |
| 1122 | CanyonIsland | 13.2 | 26.8 | Wren.LateUpdate 0.25 |
| 1127 | CanyonIsland | 13.1 | 25.8 | Wren.LateUpdate 0.25 |
| 1132 | CanyonIsland | 13.2 | 32.5 | Wren.LateUpdate 0.25 |
| 1137 | CanyonIsland | 13.2 | 32.7 | Wren.LateUpdate 0.25 |
| 1142 | CanyonIsland | 13.2 | 25.8 | Wren.LateUpdate 0.25 |
| 1147 | CanyonIsland | 13.2 | 27.0 | Wren.LateUpdate 0.25 |
| 1152 | CanyonIsland | 13.3 | 43.5 | Wren.LateUpdate 0.25 |
| 1157 | CanyonIsland | 13.2 | 32.2 | Wren.LateUpdate 0.25 |
| 1162 | CanyonIsland | 13.2 | 29.8 | Wren.LateUpdate 0.25 |
| 1167 | CanyonIsland | 13.2 | 29.2 | Wren.LateUpdate 0.25 |
| 1172 | CanyonIsland | 13.2 | 29.2 | Wren.LateUpdate 0.25 |
| 1177 | CanyonIsland | 13.2 | 26.1 | Wren.LateUpdate 0.25 |
| 1182 | CanyonIsland | 13.1 | 29.0 | Wren.LateUpdate 0.25 |
| 1187 | CanyonIsland | 13.2 | 30.0 | Wren.LateUpdate 0.25 |
| 1192 | CanyonIsland | 13.2 | 29.4 | Wren.LateUpdate 0.25 |
| 1197 | CanyonIsland | 13.3 | 26.5 | Wren.LateUpdate 0.25 |
