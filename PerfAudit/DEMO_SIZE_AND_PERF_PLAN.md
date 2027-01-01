# Demo: build size + performance plan (2026-12-23)

Notes on the evidence:
- **Measured** means I timed it in the editor this session: Play mode, Lite on, 2560×1440 Game view, RTX 3080, GPU ms from FrameTimingManager (median of 120 frames, roughly ±0.5 ms).
- **Unverified** means it comes from reading code, not from timing.
- Builds I actually inspected: `Builds/SteamDemo` from Dec 22, through `Library/LastBuild.buildreport`.

---

## 0. Checklist (status)

Demo build: **4.25 GB → 681 MB** (Dec 23, LZ4HC). **Not yet played through to the Ether.**

### Size: done
- [x] Strip For Build on; BuildStrip keeps only used Resources / DNA, drops all Terrain DNA (−2 GB)
- [x] BuildStrip restore: drops a parked file if an identical copy was remade in place (CanyonIsland DNA got rewritten mid-build)
- [x] TutorialIsland: inactive `Terrain` + `Terrain_(-2048…)`, Crest `Ocean`, `EXTRA/TMP/City` tagged EditorOnly (log: scratchpad `editoronly_applied.txt`)
- [x] TheEther: `Isaac_Gates_Center_50K` + inactive duplicate `isaac_gates_09252021` tagged EditorOnly; BaseScene: `TutorialWrenRippedDemo`
- [x] Tutorial Island terrain alphamap + basemap 4096 → 16 (118 → 33 MB)
- [x] All `Terrains/Data/*.exr` Standalone → RGBAHalf
- [x] 18 Ether FBX: tangents None; the 4 Quill triplanar shaders no longer declare tangent / uv1 / uv2, so Optimize Mesh Data strips them (gates 68 → 52 bytes/vert)
- [x] LZ4HC for shipping builds, LZ4 for development builds
- [x] SebClouds `Flight Demo_*Noise` / `Clouds Test_*Noise` left out (only `<build scene>_*Noise` is ever loaded), ≈41 MB uncompressed
- [x] Controller base sprite padded 1762×1165 → 1764×1168 so it compresses (RGBA32 8 MB → DXT5 2 MB)

### Size: decided against / open
- [ ] Island cubemaps (10 × 8 MB): **kept**. TheEther's portals to islands 2–8 show them. Option: a demo-only 256² override during the demo build (≈−60 MB).
- [ ] Audio (92 MB): already Vorbis at quality 100%. Quality 70% ≈ −30 MB, a quality call. Long songs are `DecompressOnLoad` → consider Compressed In Memory (RAM / load time, not size).
- [ ] Mesh compression Low on the gates (quality check needed)
- [ ] Gates → Quill GPU curves (long term)
- [ ] Delete orphan + RemakeOnly DNA from the repo (DNA Audit)

### Performance: not started (section 2 / 3)
- [ ] First launch defaults to Ultra → Medium or auto-pick
- [ ] SkyboxUpdater every frame → every 30, mips once
- [ ] Lights' hard-coded VeryHigh shadow resolution → Use Quality Settings
- [ ] `InterfacePointer` per-frame `print()`, `ShardShaderValues` per-frame SetFloats
- [ ] Body 500 km bounds + always-on shadows
- [ ] Physics max timestep 0.333 → 0.1
- [ ] Opal2.mat `_NumSteps 76`, load screen `pyramid (1)` spectral 4 × 5, Opal post 16 steps
- [ ] Quality tiers wired to PerfController (section 3), render scale
- [ ] Tools: GPU A/B panel, per-system GPU timers, quality preview, Build Size window (section 4)

---

## 1. Build size

The Dec 22 demo build is **4.25 GB**. Here's where that comes from:

| What | MB | Note |
|---|---|---|
| `Assets/Resources/ISLANDS/*` | 1,405 | Forest 501, Island 265, Canyon1 264, Desert 219. The demo uses almost none of it. |
| StreamingAssets `Terrain/*.dna` | 849 | Editable data for TerrainPainter. **Never read in a build** (`runInPlayMode` is off in every scene). |
| `Models/Ether/*` (the gates FBX) | 527 | Quill gates as meshes, with mesh compression off. |
| 2 inactive terrains in TutorialIsland | 252 | `Terrain` + `Terrain_(-2048…)`, `m_IsActive: 0`, nothing references them. They're in every island scene. |
| StreamingAssets `DNA/*.dna` | 177 | The demo reads only 85 MB of it. |
| Tutorial Island terrain | 118 | 4K alphamap = 85 MB, but `TutorialIslandModel.shader` never samples `_Control`. |
| Tutorial painter EXRs | 85 | 4 × 1024² **RGBAFloat** (21 MB each). |
| Cubemaps (MilkyWay 8K, skyboxCubemap, 333) | 74 | Check whether they're still used (SkyboxUpdater makes the sky at runtime). |

**Why nothing got stripped:** the **"Strip For Build" toggle in Build Helper is OFF** (EditorPrefs `BeABird.BuildHelper.Strip = false`). BuildStrip itself also had holes that would have broken a stripped build. I fixed those today (see section 4).

### Steps, in order

| # | Step | Saves (demo) | Quality cost | Risk |
|---|---|---|---|---|
| 1 | Tick **Strip For Build** (BuildStrip fixed today: Terrain DNA always left out, DNA kept by actual Form use, keep list completed) | **≈2.0 GB** (Resources 1,089 + Terrain 848 + DNA 91), dry run measured | none | Run DemoDevelopment once and play through to the Ether |
| 2 | Delete the 2 inactive terrains in TutorialIsland (and the other island scenes) | 252 MB | none | Low (no references) |
| 3 | Tutorial terrain: alphamap resolution 4096 → 16 | 85 MB disk + about 85 MB VRAM | none (the shader doesn't read it) | Low. Back up the .asset first. |
| 4 | Painter EXRs: Float → Half (override format RGBAHalf) | about 42 MB per island | none expected (half is exact for integers up to 2048) | Low. Check wind/biome values. |
| 5 | Mesh compression **Low** on the biggest FBX (Ether gates, Desert Main, Maze, leaves), *or* LZ4HC build compression | about 300–600 MB install size | possible vertex snapping on thin strokes, so compare visually | Medium |
| 6 | Long term: the Ether gates become curves through the Quill GPU path | about 500 MB | none | It's the GPU renderer project |
| 7 | Delete the orphan DNA (27 MB) + RemakeOnly DNA (44 MB) from the repo (**DNA Audit**) | repo only | none | Recycle Bin, can be undone |

Realistic demo target: **about 1.5–1.9 GB** after steps 1–4, and below that with 5–6.

Notes:
- Steam already compresses downloads. Smaller files still mean less install size, faster loads and faster uploads.
- `Builds/` holds about 80 GB of old builds (SteamReleaseDevelopment alone is 35 GB). That's worth cleaning, separately from all this.

### DNA facts (DNA Audit scan)

| Category | Count | Size | Meaning |
|---|---|---|---|
| Demo | 69 | 85 MB | Read by Forms in the demo scenes, the prefabs they use, or Resources prefabs |
| Build | 4 | 19 MB | Only full-game island scenes read these |
| RemakeOnly | 9 | 44 MB | Every Form using them has `alwaysRemake`, so they're never read. The biggest is `entity9509765`, 41 MB, Canyon. |
| Orphan | 18 | 27 MB | Nothing uses them. They're left over from God's `SaveAllForms` / `FullRebuild` renames. |
| **Missing** | 22 | – | A scene Form has a saveName but there's no file. That Form **rebuilds at every load** and then writes a file into the build folder. TheEther has 8: FlowerPainter1 (1–3) `flowersTutorialGold_*`, ToInstance ×3, Instance Mesh On Particles ×3. TutorialIsland:WindParticles is another. Saving those in the editor speeds up Ether loads. |

Heads-up: `God.FullRebuild()` calls `Saveable.DeleteAll()`, which wipes **every** island's DNA, not just this one's.

---

## 2. Performance: what's actually expensive (measured)

### Start / loading screen: 18.8–20 ms GPU on a 3080

This is the first thing every player sees. It's also more expensive than gameplay.

| Turned off | GPU saved | Note |
|---|---|---|
| **`pyramid (1)`** crystal (`ShaderFancy2`, `_SpectralSamples` 4 × `_NumSteps` 5, 3 m from camera) | **≈6.1 ms** | Spectral 2 → 3.3 ms, spectral 1 → 1.1 ms. Scales linearly. |
| **Opal** post (LoadScreenPP `Steps` = 16) | **≈5.9 ms** | Steps 6 → 1.5 ms, steps 3 → 1.1 ms |
| SkyboxUpdater (6 faces × 1024² ARGBHalf **every frame**, plus `GenerateMips` inside the per-face loop, so 6 mip builds) | ≈1.4 ms | |
| MSAA 4× (Ultra) | ≈1.4 ms | |
| Astigma | ≈1.2 ms | |
| GUI Post menu camera (second PPv2 stack on a full-res ARGBHalf RT) | ≈1.2 ms | |
| Spater | ≈1.0 ms | |
| Bloom | ≈0.8 ms | |
| Outline, CA, shadows | each under 0.4 ms | |
| Main camera off entirely | → **1.5 ms floor** | |

### Tutorial intro (sky sequence, start of the save): 12.6 ms GPU

- **6.1 ms of it is still there with the main camera OFF.** That's off-screen work: IMMATERIA compute, SkyboxUpdater (≈1.9 ms here) and similar.
- The whole post stack is ≈2.1 ms; Astigma is ≈0.8 of that.
- Shadows, shadow distance, MSAA and lodBias: under 0.3 ms each here, because there's little geometry.
- **Not measured:** the full island with its painters and simulations. Measuring it means loading a game-state preset, which overwrites your save, so I didn't do it.

### Scaling to low end (rough)

- A GTX 1050 Ti is about 1/5–1/6 of a 3080, and Intel iGPU / Steam Deck class about 1/8–1/12.
- At 1080p (0.56× the pixels of 1440p), the load screen alone would land around 50–70 ms on a 1050 Ti, which is 15–20 fps.
- Almost everything I timed was **per-pixel** cost. So a **render-resolution scale** is the most effective single knob for weak GPUs.

### Pure waste (no visual change, do this for every tier)

| Fix | Why | Expected |
|---|---|---|
| **First launch defaults to Ultra.** No `PerfController.asset` exists, so the code default is `defaultLevel = Ultra`: shadows 6000 m / 4 cascades / VeryHigh, MSAA 4×, lodBias 4. | Every new player starts on the heaviest setting. Make an asset, default to Medium, or auto-pick from `SystemInfo.graphicsMemorySize`. Also make Ultra sane (about 300 m shadows: 6000 m spreads 4 cascades over 6 km and blurs nearby shadows). | big on low end |
| SkyboxUpdater: `framesPerUpdate 1 → 30+` (or only when the sky changes), mips once after all 6 faces | God.prefab + BaseScene override set it to 1 | 1.4–1.9 ms |
| Lights hard-code `shadowResolution VeryHigh` (God.prefab Sun, TheEther light) | Quality presets can't lower it. Set to "Use Quality Settings". | tier control |
| `InterfacePointer.cs:261-262` calls `print()` **every frame** when there's an object of interest, plus 3 `ToArray()`s | Log writes in a player are slow | CPU |
| `ShardShaderValues.Update` writes 14 `SetFloat("…")` by string per renderer every frame (45 in TutorialIsland directly, more through prefabs) | The values never change. Apply in OnEnable / OnValidate and cache IDs. | CPU |
| `Body._WhileLiving`: `Graphics.DrawProcedural` with **500,000 m bounds** and **ShadowCastingMode.On hard-coded** | Never culled, and drawn into every shadow cascade | GPU, scene-dependent |
| Physics `Maximum Allowed Timestep 0.333` | A slow frame can run 16 physics steps (spiral of death on weak CPUs). Use 0.1. | low-end stability |
| Load: `5b building simulations` had a **3.2 s single frame** despite `incrementalStartup` | Visible hitch | load feel |
| Opal2.mat `_NumSteps 76.46` (Ether, 5 crystals) | Probably a typo-level value | GPU in the Ether (unverified ms) |
| Unverified: painters' `TransferScaleColor` re-run every frame on static data (Tutorial about 1.5M verts, Ether about 1.27M) | A `selfStop` / dirty flag would make it free | check in the profiler first |

---

## 3. Quality tiers: what I'd change in each

High = how it looks now, minus the pure waste above. Medium is what most players should get. Low is "iGPU / Steam Deck / old laptop".

| Knob | Low | Medium | High |
|---|---|---|---|
| **Render scale** (new: camera renders to a scaled RT, UI stays native) | 0.6–0.7 | 0.85 | 1.0 |
| Crystal shaders: a global multiplier on `_SpectralSamples` / `_NumSteps` (ShaderFancy2/3, ShardShader, TrippyCrystal, SinNoiseVolumetric), one `Shader.SetGlobalFloat` plus about 1 line per shader | spectral 1, steps ×0.5 | spectral 2 | as authored |
| Opal post steps (cap) | 3 | 6 | 10–16 |
| Astigma | off | half samples / dirs | as authored |
| Bloom | fastMode, diffusion 5, no dirt | fastMode | as authored |
| DOF | off | as authored | as authored |
| AO (Pre-Splosion) | off | off | on |
| Chromatic Aberration | fastMode | fastMode | as authored |
| MSAA | 0 | 2× | 4× |
| Shadows | hard, 60 m, 1–2 cascades, Low res, Bodies don't cast | soft, 150 m, 2 cascades, High | soft, 300 m, 4 cascades, VeryHigh |
| SkyboxUpdater | 256², every 60 frames | 512², every 30 | 1024², every 10 |
| GUI Post menu camera | half res | full | full |
| SebClouds `numStepsLight` / step | 1 / coarser | 2 | 2 |
| Ether_Feathers refraction loop (hard-coded 30) | 8 | 15 | 30 (make it a uniform) |
| IMMATERIA Form counts via `PerfController.detail` (nothing reads it yet) | ×0.4 | ×0.7 | ×1 |
| Prey `maxPray` / `lodFarStride` | 50 / 4 | 80 / 3 | 100 / 3 |
| Audio real voices | 24 | 32 | 32 |
| vSync / cap | vSync, 30 fallback | vSync 60 | vSync |

Hooking this up:
- PerfController already has `OnLevelChanged` and `detail`, but nothing listens to them.
- One small `QualityHooks` component on God could listen and push these values:
  - global shader floats
  - post caps applied in `PostParameters` (so PostController stops overriding them)
  - light shadow resolution
  - the sky updater's rate and resolution
- Form counts are the expensive part, because a count change rebuilds the Form and the .dna was baked at one count. Do that one last.

Bigger CPU lever, for later: **Mono → IL2CPP**, roughly 1.5–3× faster scripts. Needs a test pass for Normcore, Rewired and reflection under stripping.

---

## 4. Tools: what exists, what I added, what I'd add

### Added today
- **Bird Island → DNA Audit** (`Assets/Editor/DnaAuditWindow.cs`):
  - Scans every scene and prefab as text, streamed line by line and cached by file timestamp. The first scan takes about 50 s, because the scenes are 2 GB of text; later scans are fast.
  - Shows every .dna as Demo / Build / Elsewhere / RemakeOnly / Orphan / Missing, plus all Terrain DNA, with who uses each.
  - Can tick orphans and move them to the Recycle Bin (asks first), and save a markdown report to `PerfAudit/`.
- **BuildStrip** now uses `DnaAuditWindow.UsedBy()`:
  - DNA is kept only if a demo or build Form actually reads it.
  - **All Terrain DNA is left out.**
  - The keep list gained the by-name loads that would have broken a stripped build: `postProcessing/Clouds/`, `postProcessing/LUTs/`, Mountain's `snowNormalMap`, `Prefabs/God`, **`TargetMark`** (Normcore `Realtime.Instantiate` by name, which *was* being stripped) and `WrenMain`.

### What exists (it's good)
Perf overlay (F10), captures + Perf Captures window, GPU Probe (Sweep / Dump frame), Heavy Meshes, PerfAudit, Perf Build, Lite mode, Quill Debug.

### Problems I hit while measuring
1. **The GPU number reads 0 most frames.** On DX11, `FrameTimingManager` only reports GPU time on some frames. `Perf.cs:427` takes `timings[0]` blindly, so the overlay shows 0 GPU. Fix: take the newest frame with `gpuFrameTime > 0` (what my sampler did).
2. **`enableFrameTimingStats: 0`**, so non-dev builds (the Perf Build) have no GPU or CPU frame times at all. Turn it on; the cost is negligible.
3. **PostController re-applies the post toggles every frame.** Any sweep that turns an effect off gets silently undone, and the GPU Probe's post rows can't work. Measuring needs PostController paused.
4. GPU Probe can't see compute, `DrawProcedural` or CommandBuffers. That's most of IMMATERIA, and with the camera off that work was 6 ms of the intro.
5. The editor always forces Ultra, so you can't preview Light or Medium, and captures don't record the level.
6. The Perf Build builds every ticked scene without `BUILD_DEMO`, so it isn't the demo.

### Next tools I'd build (in this order)
1. **GPU A/B panel** (in GPU Probe): automates exactly what I did by hand today. For each named toggle it pauses what's needed (PostController), toggles, waits, records median GPU ms, and restores. Rows:
   - each post effect
   - each crystal material's spectral / steps
   - sky updater, shadows, MSAA, menu camera
   - each God's Lifes (compute) and Bodies (draws)
   - camera off (the floor)

   Output is one table per spot. It also works on full islands, and on any build with frame timing on.
2. **Per-system GPU timers:** `CommandBuffer.BeginSample` / `ProfilingSampler` around each Life dispatch, Body draw and custom post effect. Then the dev-build Profiler (and `Recorder.gpuElapsedNanoseconds` in the overlay) shows GPU ms per system, not one total.
3. **Quality preview:** a toolbar dropdown Light / Medium / Ultra in Play mode, recorded in captures. Plus a `-perfLevel` argument for builds.
4. **Benchmark flight:** replay a recorded capture path through Tutorial → Ether at each tier, giving one number per tier per build. Run it on a real low-end machine; a Steam Deck or a 1050-class laptop is worth more than any editor number.
5. **Build Size window:** reads `Library/LastBuild.buildreport` (per scene / folder / type / largest assets), flags uncompressed textures, inactive-object references and float EXRs, and puts the DNA Audit in a tab.
6. Put everything under one **Bird Island → Perf** menu and the toolbar Perf dropdown. Today these tools are split across `Bird Island/`, `Tools/Wren/` and `Window/Analysis/`.

---

## 5. Suggested order

1. Tick Strip, build DemoDevelopment, play through to the Ether (**≈−2 GB**).
2. Pure-waste fixes in section 2 (default level, sky updater, light shadow resolution, prints, Body bounds/shadows, physics timestep).
3. Delete the inactive terrains, alphamap → 16, EXR → half (**≈−380 MB**).
4. Crystal global multiplier + post caps wired to PerfController (Low / Medium / High). Look at the start screen at each tier.
5. Render scale.
6. GPU A/B panel + per-system GPU timers. Then measure the full Tutorial island and the Ether properly, and tune Form counts.
7. Mesh compression / LZ4HC test, then the gates to curves.
