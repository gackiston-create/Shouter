# Progress — Bodycam Master Prompt v7

Source of truth: the single uploaded `bodycam_master_prompt_v7.md`. This ledger is intentionally granular. "Verified" always requires a concrete log, artifact, device observation, or test result. Code presence by itself is not runtime verification.

## Phase 1 — Audit, repository, architecture and TestDriver

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 0.1–0.5 Autonomous rules, source control, no paid assets, preserve map/gun, forbidden HUD elements | verified | v7 rules are adopted in DECISIONS.md; source M4 is kept; current HUD reticle and ammunition readouts removed in commit e178032. |
| 0.6 Keep the original map layout | blocked (B01) | Source map is not in the repository; generated 1 km² world is retained without deliberate path/cover relocation. |
| 0.7 No reticle/crosshair/hit marker/ammo HUD | in progress | HUD source was edited in e178032; a post-edit screenshot and automated visual check are still required. |
| 0.8 No Unity/editor or render-pipeline upgrade | verified | Unity 6000.3.31f1 and URP 17.3.0 are unchanged. |
| 0.9 Licensing and no purchases | in progress | CC0/MIT human generation sources are recorded; final credit inventory and review still required. |
| 0.10 Git commits per feature | verified | Source changes committed individually on main. |
| 0.11–0.12 Progress and tunables | in progress | This ledger and DECISIONS/BLOCKERS are created. BodycamSettings exists; required weapon/ammo/surface/AI/mode tunables remain missing. |
| 1.1 Unity and URP versions | verified | ProjectVersion.txt = 6000.3.31f1; Packages/manifest.json = URP 17.3.0. |
| 1.2 URP asset/renderer, volume, camera, lighting settings | in progress | Settings are generated in ShouterBuild; latest generated asset has not yet passed a post-change Unity build. |
| 1.3 Existing gun structure, meshes, UVs, textures, scale, moving parts | in progress | User model retained. Unity-native audit and render output implemented; current workflow run 51772308386 is still building. Caliber is intentionally unverified. |
| 1.4 Existing map mesh/material/UV/collider state | blocked (B01) | Original map asset absent. Generated outdoor map source is available but is not the supplied map. |
| 1.5 Existing scripts inventory and keep/replace | verified | Gameplay, HUD, weapon, player, world builder, AI and editor build scripts were reviewed; details are recorded in PLAN.md/BLOCKERS.md. |
| 1.6 "Before" screenshot and 8-angle/wireframe/UV renders | in progress | A current character review artifact (17843910771) has been inspected. The M4 Unity audit output still awaits run 51772308386. |
| 2.1 Folder/assembly architecture | blocked (B07) | Required assembly definitions and complete prescribed folder split are absent. |
| 2.2 Explicit player/weapon/AI state machines | blocked (B07) | Current systems are not v7 state machines. |
| 2.3 IDamageable, ISurface, ISoundListener, events | blocked (B07) | Required interfaces/event-driven boundaries are absent. |
| 2.4 WeaponData, AmmoData, SurfaceData, AIProfile, BodycamSettings, ModeData | blocked (B07) | Only BodycamSettings has been added; remaining data assets/interfaces are absent. |
| 2.5 Boot scene/services/pools/shader warmup | blocked (B07) | The project still generates a single playable scene; dedicated Boot flow is absent. |
| 29 TestDriver baseline | verified (basic scenario) | Run 51795164915 passed movement, vertical pitch, five-shot damage/defeat and reload through the TCP bridge. Horizontal yaw, ADS FOV, Input System action routing and five-touch ownership are still not verified. |

## Phase 2 — Player, controls, HUD, camera, movement

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 3.1 Linear, IL2CPP, ARM64 release, Vulkan then GLES3 | in progress | ShouterBuild configuration updated; a post-change Unity build is pending. Development automation retains x86_64 for CI. |
| 3.2 Forward mobile fallback, HDR, MSAA2, scale .85, shadows, additional lights, depth/opaque off, SRP Batcher | verified (renderer mode only) | Unity Android build and Android 15 GLES runtime succeeded using standard Forward; four per-pixel additional lights retained. Other renderer budgets and 30 FPS performance are tracked separately under B04/B16. |
| 3.3 Mobile 30/60 target profiles | in progress | 30 FPS default added; no device-specific High/60 profile benchmarked. |
| 5.1 Chest-mounted body rig/camera hierarchy | blocked (B05) | Camera remains on the Player root; no body chest-bone mount. |
| 5.2 Decoupled aim dead zones, spring follow, breathing, foot contacts, strafe/landing | blocked (B10) | Basic sway/bob exists but not the specified spring/foot-contact model. |
| 5.3 ADS SightAlign/FOV, lean, crouch mount, wall collision | in progress | M4 AimPoint basic alignment and 60° ADS FOV/mobile button added; not yet tested and lean/wall-check are absent. |
| 5.4 Death camera fall and REC STOPPED | blocked (B10) | Not implemented. |
| 6.1 Full single character body, visible legs/feet/shadow | blocked (B05) | No player body. |
| 6.2 Walk/sprint/crouch speeds and response curves | in progress | Speed constants/strafe/backward factors and sprint start/stop response adjusted; 30/60 parity not tested. |
| 6.3 Weapon 6-DOF spring and inertia | in progress | Existing damped weapon motion remains; it is not verified against the specified spring/mass values. |
| 6.4 Caliber recoil impulse propagation through arms to chest | blocked (B06, B11, B17) | No FP arm rig, no verified caliber, and no calibrated 30/60 slow-motion tests. |
| 7.1 Input System, 5-touch ownership, joystick/fire-look controls, DPI scaling, gyro | blocked (B08) | Current input uses legacy touch APIs and only movement/look ownership. |
| 7.2 Complete control set | in progress | Basic move/look/fire/reload/sprint/crouch/ADS only; left fire, lean, heal radial, interact and pause absent. |
| 7.3 HUD layout editor, profiles, undo, snap, test range, JSON save | blocked (B09) | No layout editor or profile persistence. |
| 8.1 Exact HUD elements | in progress | REC, timestamp/unit, objective/count/timer, health value and touch buttons exist; body silhouette/status icons and exact type sizes absent. Reticle and ammo readouts removed in e178032, awaiting screenshot verification. |
| 8.2 Typography, colors, custom icons, safe area, touch-target accessibility | blocked (B09) | OnGUI styles are not the required professional TMP/SDF/SVG design system. |
| 8.3 Splash/menu/mode/loading/HUD/pause/settings/results/tutorial screens | blocked (B09, B25) | Only the in-game prototype HUD exists. |
| 8.4 16:9 and 20:9 screen review | blocked (B30) | No current screenshot matrix. |

## Phase 3 — Lens shader and Volume

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 4.1 Color-only global Volume and Neutral/ACES comparison | in progress | Volume changed to Neutral, Contrast +14, Saturation -18, Exposure 0, Temp -4, Bloom 1.1/.5/.65; runtime comparison not tested. |
| 4.2 Single custom full-screen lens pass after post-processing with color fetch | in progress | Shader, renderer feature, neutral blood texture, 256 noise and driver committed; Unity shader compile and Android render still pending. |
| 4.3 Blue-noise settings, 30 Hz offset and rolling-shutter roll | in progress | Generated noise and driver committed; no successful render evidence yet. |
| 4.4 BodycamSettings Low/Medium/High presets | in progress | ScriptableObject created; no runtime settings UI/save flow yet. |

## Phase 4 — Vertical slice: weapon, arms, fire, reload, sound, map corner

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 9.1 Reference/dimension sheet and blockout/high-poly/low-poly process | blocked (B12) | M4 source audit is pending. Character source dimension sheet and complete modelling contact sheets absent. |
| 9.2 Manifold/normal/overlap/UV and normal/AO bake gates | blocked (B12, B14) | No complete quality gate or bake review. |
| 10.1 Preserve existing M4 shape and design | verified | User-supplied model remains the base asset and is not rebuilt. |
| 10.2 M4 geometry, moving parts, sockets, UV and PBR upgrade | in progress | Current model has procedural part animation and helper nodes; Unity audit has been authored but CI/artifacts pending; no verified bake or quality score. |
| 11.1 One CC0 Humanoid 1.80 m, clothing, rig, LODs, first-person arms | blocked (B05, B06, B14, B32) | Current CI review artifact 17844253707: 40,612 triangles, 1.778 m, 65-bone game rig, 46 mesh objects and seven locomotion clips. The face covering now has an eye opening, but the glove props remain detached. No player-body/first-person arms, LOD or deformation gate. |
| 12.1 Caliber-based live rounds/casings and ejection | blocked (B11, B20) | Caliber unverified; no full cartridge or casing system. |
| 13.1 First-person clips | blocked (B13) | Limited procedural gun parts only. |
| 13.2 Character locomotion, combat, hit/death and medical clips | blocked (B14) | Only a small locomotion set generated. |
| 13.3 Animator layers, foot IK and support-hand IK | blocked (B06, B14) | Not implemented. |
| 14.1 Motion chain, contact-gap, IK and foot-slide numerical gates | blocked (B06, B14) | No skinned FP arms or per-frame animation test harness. |

## Phase 5 — Ballistics, effects, wounds, health, medicine

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 17 bodycam gunplay tuning for touch, damage, recoil, spread, ADS, aim friction | blocked (B11, B17) | Existing simple combat does not match v7 values and has no verified caliber. |
| 18 stress model and modular reload mistakes | blocked (B18) | Absent. |
| 19 muzzle-origin projectile ballistics, drag, gravity, penetration, ricochet | blocked (B19) | Player fire remains camera-origin hitscan. |
| 20 flash/smoke/casings/decals/impact VFX | in progress | Collider-free pooled mesh impact fix committed in 660bacb; rest of system absent and fix awaits post-change emulator logcat. |
| 21 wound events, blood VFX/decals/masks/pools, body reactions and settings | blocked (B21) | Entire system absent. |
| 22 player speeds/stamina/stance/doors/vault | in progress | Speeds and crouch are partially tuned; stamina/doors/vault/sprint cancel rules absent. |
| 23 body-part health, bleed, fracture, pain and medical inventory | blocked (B23) | Only scalar health exists. |

## Phase 6 — Character and animation

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 11 character modelling/rig/texture/LOD gates | blocked (B14) | Generator pipeline exists, full character acceptance is not met. |
| 13 all first-person and full-body animation clips | blocked (B13, B14) | Not authored/verified. |
| 14 contact, timing, IK, foot-sliding and interruption review | blocked (B06, B14) | No complete animation review artifacts. |

## Phase 7 — Map and lighting

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 15 preserve supplied map, PBR upgrade, detail, decals, LOD/occlusion/surface data | blocked (B01, B15) | Source map missing; only a basic procedural outdoor environment exists. PBR runtime generation is pending build validation. |
| 16 baked light, APV/probes, reflections, exposure, fog, dust and shafts | blocked (B16) | Only simple dynamic lighting, fog and dust exist; no baked-light pipeline. |

## Phase 8 — Enemies and AI

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 24 NavMesh, cover sampling/scoring, sight/hearing, state machine, team tactics, up to 6 active | blocked (B24) | One basic waypoint/chase/shoot enemy only. |
| 17 difficulty calibration: 20 matches each / win rates | blocked (B24, B29) | Match simulation and calibration suite absent. |

## Phase 9 — Modes, flow, settings and tutorial

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 25 Range mode with 8 static/4 moving targets | blocked (B25) | Absent. |
| 25 Elimination mode with 6 enemies and one life | blocked (B25) | Current scene has only one prototype enemy. |
| 25 Survival waves, breaks, restock | blocked (B25) | Absent. |
| 25 menu, settings, save, result/restart, best result, tutorial and auto quality | blocked (B25, B09) | Absent. |

## Phase 10 — Sound, optimization, packages, QA and final polish

| v7 requirement | Status | Evidence / blocker |
|---|---|---|
| 26 multi-layer gun/footstep/impact audio and body-mic mixer | blocked (B26) | Only simple generated gunshot/reload clips exist. |
| 27 performance budgets, pooling, culling, SRP batching and 15-minute stability | in progress | SRP Batcher configured and impact pooling added; all measured budgets still untested. |
| 28 under-200MB AAB, optimized assets, top-20 Build Report, release stripping and Play Delivery if needed | blocked (B28) | Workflow currently builds development APK only; no AAB/Release artifact or full asset report. |
| 29 emulator interactive TestDriver and full scenario suite | in progress | Android 15 TCP bridge now passes a real movement/look/fire/damage/reload scenario and captures gameplay video. Next run adds horizontal yaw and ADS/FOV assertions; the full v7 mode, medical and multi-touch scenarios are still missing. |
| 30 EditMode/PlayMode tests, full match/restart, clipping/vision/touch/screen/animation review | blocked (B30) | No full QA suite. |
| 31 all modes playable end-to-end, no errors, all budgets and deliverables | blocked (B31) | Too many critical systems and release artefacts remain unverified. |

## Visual remediation — 2026-12-25

| Requirement | Status | Evidence / next gate |
|---|---|---|
| Character visual gate B32: face covering and glove placement | blocked (B32) | New artifact 17844253707: checkerboard panel is replaced by a dark face covering with an eye opening, but both glove props still float outside the hands. Blender's report records palm anchors at X=±0.7391 m, inconsistent with the visible hand mesh. Recalculate glove centres from hand-weighted mesh vertices and repeat the eight-view review. |
| M4 optical reticle prohibition | in progress | Prefab setup now suppresses reticle-named mesh objects and material submeshes; Unity log records the suppressed count. Verify the count and inspect a current in-game screenshot. |
| M4 audit evidence retention | in progress | Workflow now uploads the Unity audit report, turntable images, wireframe and UV layout after editor build. Verify artifact contents. |

| Blender review render performance B33 | verified | Run 51776797197 (commit 80c815cf) generated the 768×1024 hero preview and all eight 384×512 turntable views in artifact 17844253707, with both reports present. This closes the CI render-timeout issue only; it does not pass the character visual gate B32. |

## Build/evidence history

- Earlier baseline Android smoke workflow run: `51765816562` (success); the corresponding emulator capture was 34 frames over 15.467 seconds (~2.20 FPS) using SwiftShader software rendering. It is not a physical-device performance measurement.
- That old run verified limited movement (4.133 m), camera pitch movement (2.94°), 5 fired rounds, enemy defeat, reload from 25 to 30 and reserve from 120 to 115. Horizontal yaw, ADS, hands/IK and the current source edits were not verified by that run.
- Run `51771831274` failed before Unity because Blender 5.2.5 does not import the provided ASCII FBX. Audit now uses Unity's importer. Character review artifact 17843910771 passed its automated export but failed visual review due detached gloves and the checkerboard face panel (B32).
- Run `51775159850` on commit `fe70da7498dd0c494de0a3408a2da55250dc0861` failed in Blender step 12 after its 10-minute limit. The log shows `FieldOperator-turntable-06.png` saved at 09:08 into that step; later output, FBX export, Unity build, emulator smoke and APK were skipped. Artifact upload ran with no files because the review upload was still success-gated. The next commit changes only turntable render resolution and makes review upload unconditional.


## Second character render review — artifact 17844253707 (2026-12-25)

- The new artifact contains all 11 expected outputs: full-resolution `FieldOperator-preview.png`, all eight `FieldOperator-turntable-00..07.png` views, `FieldOperator-report.txt`, and `FieldOperator-Blender-report.txt`. The report confirms FBX export at 8,319,116 bytes, a 65-bone game rig, 40,612 triangles in source GLB and 1.8 m projected height. The 50%-resolution / 8-sample turntable correction therefore resolves the previous Blender timeout (B33).
- B32 still fails visual review. The preview shows both dark glove accessories floating at the outer shoulder area while the character's hands remain visibly bare. Blender report anchors are `LeftHand=(0.7391,-0.0193,1.4283)` and `RightHand=(-0.7391,-0.0193,1.4283)`, confirming the current coordinates do not match the visible hand positions. The new accessory placement must be based on the skinned hand geometry/pose, not the current rest-bone point.
- The balaclava exists and the checkerboard panel is gone, but the image reads as a large hard-looking round mask rather than fitted textile. Reduce its forward offset/depth and reshape it to wrap the lower face, then add subtle cloth surface detail. B32 remains in progress.
- Workflow run `51776797197` generated the character artifact, but Unity/build and emulator acceptance have not yet been confirmed from a completed run status. Do not infer them from the artifact alone.


## Latest CI execution — run 51776797197

| Requirement | Status | Evidence / next gate |
|---|---|---|
| Blender character render/export budget (B33) | verified | All eight turntable frames plus full-size preview and reports exist in artifact 17844253707; Blender step succeeded. |
| Unity Android automation build | verified | Step 16 succeeded on Unity 6000.3.31f1 / URP 17.3.0 with 0 errors and 1 warning. Development APK `build/Shouter.apk`, 67,804,775 bytes; artifact 17845684752. Not a signed release APK/AAB. |
| Android foreground startup and combat bridge | blocked (B35) | Smoke run 51776797197 failed at the startup screenshot gate. The screenshot showed “Pixel Launcher isn't responding”; activity dump kept Shouter `topResumedActivity`. The bridge never ran. Updated harness targets only that exact system dialog using its accessibility “Wait” button; next run must still pass the screenshot gate and then complete gameplay automation. |
| M4 render quality and visual inspection | blocked (B34) | Artifact 17846208328 report measured 19 mesh objects, 32,946 triangles, UV on all meshes, 0 counted non-manifold index edges; the eight turntable images and wireframe were black/identical. Audit changed to URP StandardRequest, per-image pixel/coverage validation, unique view hashes, and CPU projected-edge wireframe. Await next Unity artifact. |
| M4 standard sockets | in progress | Existing M4 nodes map to the six v7 socket aliases; prefab setup now generates and validates aliases. Await next Unity build report and runtime M4 check. |



## Pre-CI source review correction — 2026-12-25

- A manual review of the just-committed M4 CPU wireframe code found that the third triangle-edge call omitted the `edgePixels` set argument. This would be a C# compile-time error. It was corrected before the replacement validation run; B34/B35 remain open pending actual CI output.


## M4 PreviewScene failure and retry — 2026-12-25

| Requirement | Status | Evidence / next gate |
|---|---|---|
| M4 prefab import and reticle suppression | verified (import gate only) | Run 51788714946 logged 19 mesh renderers, 0.847m length, independent magazine and `SHOUTER_RETICLE_SUPPRESSED submeshes=1`; source FBX was not modified. |
| M4 standardized socket aliases | in progress | Six aliases were created. Log positions: Muzzle=(0,0.092,0.497), EjectionPort=(0.020,0.096,0.118), SightAlign=(0,0.160,-0.050), LeftHandGrip=(0,0.007,0.3037), MagWell=(0,0.016,0.135), but RightHandGrip inherited source RightHand_IK at model origin (0,0,0). New audit report explicitly records/flags these placements. |
| M4 URP image audit / Android build | blocked by B36 | Run 51788714946 failed at M4 audit line 53 because Unity forbids activating a PreviewScene via SceneManager.SetActiveScene. Unity did not reach render requests, APK or emulator. The invalid activation/restoration calls are removed; the next CI run must verify the request rendering path. |


## M4 URP render attempt — run 51789891761

| Requirement | Status | Evidence / next gate |
|---|---|---|
| PreviewScene activation fix | verified | The previous `SceneManager.SetActiveScene(previewScene)` exception did not recur. |
| M4 render visibility | blocked (B38) | Unity created the prefab, suppressed one reticle submesh and created all six aliases. The first StandardRequest capture returned only clear colour: mean 0.0176, stddev 0.0051, foreground 0.0000. The camera GameObject had been moved into the PreviewScene but `Camera.scene` was not explicitly assigned, and its culling mask was restricted to the prefab root layer. The camera now explicitly targets PreviewScene, includes all layers, and logs enabled renderers/layers. |
| APK and Android smoke | not reached | Unity build exited at the fail-fast blank-render check; no APK, M4 audit artifact or emulator run was produced. |



## Android GLES renderer compatibility — run 51791218674

| Requirement | Status | Evidence / next gate |
|---|---|---|
| Unity Android automation build | verified | Unity 6000.3.31f1 / URP 17.3.0, 0 errors, 1 warning. Development APK 67,807,327 bytes; artifact 17852695035. This is not a release ARM64 APK/AAB. |
| M4 audit render evidence | verified (visual audit only) | Artifact 17852201842: eight nonblank unique views, wireframe, UV layout, 19 mesh objects, 32,946 triangles, UV0 on all meshes and 0 counted non-manifold index edges. RightHand_IK at model origin and caliber remain open defects. |
| Android runtime first frame | blocked (B39/B40) | Android step 23 failed before bridge. Logcat: 96 URP/Lit GLES fragment link errors with 261 active fragment uniforms; startup screenshot black. Shouter remained resumed/alive, but a Pixel Launcher ANR and SwiftShader colour-buffer errors were also present. Try the v7 Forward fallback on the next run. |
| Android combat bridge | not reached | No ADB TCP forward; no movement/look/fire/reload assertions or video from this run. |
| Physical phone acceptance | blocked (B03) | No physical Android device is attached; no phone FPS/thermals/touch comfort/haptics data. |



## Forward GLES runtime acceptance — run 51795164915

| Requirement | Status | Evidence / next gate |
|---|---|---|
| 3.2 Mobile URP renderer compatibility | verified | Unity 6000.3.31f1 / URP 17.3.0; generated Android renderer is standard Forward, four additional per-pixel lights retained. Build success, 0 errors / 1 warning. No URP/Lit fragment-uniform-overflow messages in logcat. |
| 29 Android TestDriver smoke baseline | verified (limited scenario) | ADB TCP bridge connected. Player moved 5.867 m; vertical camera pitch changed 2.94°; 5 shots reduced enemy health 100→0; enemy defeated; reload magazine 25→30 and reserve 120→115; player remained alive at 52/100. Horizontal yaw and ADS FOV are not yet covered by this run and are added to the next test. |
| Android first-frame rendering / Pixel Launcher | verified | Startup screenshot at 1280×720: channel stddev 64.17, magenta 0.0000, overlay 0.0028. No Pixel Launcher ANR found, no Shouter fatal exception, no GLES Lit uniform overflow. |
| M4 audit rendering | verified (visual audit only) | Artifact 17852294934: eight unique nonblank views, wireframe and UV layout. 19 mesh parts, 32,946 triangles, 0 counted non-manifold index edges; reticle suppressed. Original user FBX unchanged. |
| M4 RightHandGrip alignment | in progress (B37) | New report still shows RightHandGrip at model origin because it inherited source RightHand_IK. New prefab correction targets PistolGrip mesh bounds centre and adds a numerical audit gate. |
| Android software-renderer performance | blocked (B04) | 43 captured frames in 18.0225 s (~2.38 FPS); bridge telemetry ~1.76–2.14 FPS under SwiftShader. This misses the 30 FPS Low target on the CI emulator, although software-renderer performance is not representative of a physical device. No physical phone is available. |
| Full physical Android acceptance | blocked (B03) | No physical phone; FPS, GPU time, thermals, battery, touch comfort and haptics remain unmeasured. |
| Full v7 TestDriver | in progress | Next test adds horizontal yaw, ADS state and actual camera FOV checks. Five-touch Input System routing and the full scenario suite remain outstanding. |



## Latest complete pipeline — 2026-12-26 — run 51836171124

| Gate | Result | Evidence |
|---|---|---|
| Unity Android automation build | verified | Build step passed on Unity 6000.3.31f1 / URP 17.3.0. |
| Clean release APK | verified (package audit) | `Shouter-Release.apk` 34,766,570 bytes; 462 archive entries; only `arm64-v8a`; required `libil2cpp.so` and `libunity.so` present; no x86/x86_64 or TestBridge-named entry. Artifact `17868039897`. |
| Android 15 emulator smoke | verified (limited scenario) | Artifact `17869845134`; screenshot 1280×720 valid; ADS true and FOV 70→60.014; horizontal yaw delta 3.675°; movement 5.867 m; pitch 2.94°; five shots defeat enemy; reload 25→30, reserve 120→115. `SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=PASSED`. |
| M4 inspection | verified (structural and render audit) | Artifact `17868174775`; 19 meshes, 32,946 triangles, all UV0, eight unique nonblank views, wireframe, one reticle submesh suppressed. RightHandGrip now equals PistolGrip mesh-bounds centre with zero measured error. Calibre still unverified. |
| Character visual quality | blocked (B32) | Artifact `17866969469` still shows both gloves floating beside the torso. New evaluated-skinned-vertex placement code committed as `7bf2624977b2d877546cfbf9bf2288558eb55776`; next run and all eight views must be inspected. |
| Performance | blocked (B04/B03) | SwiftShader emulator telemetry is approximately 1.58–2.14 FPS. This is not a phone measurement. No physical Android device is attached, so 30 FPS, thermals and touch acceptance remain unverified. |
| Full v7 acceptance | blocked (B01–B31) | Core modes, menus, tactical medical/ballistics, complete AI, animation review, full input/HUD editor, sound, optimization and full QA remain incomplete. |


## 2026-12-26 — glove iteration review and next CI

- Visual review of artifact `17890814313` (run `51894298366`) still showed two detached dark glove props beside the hands. This is an explicit failed visual check; the iteration is not accepted.
- The separate accessory approach has been removed. Commit `db265af8bee614ff9c6ff429d5a28857741a44bd` now assigns the charcoal glove material to the actual skinned hand polygons, using the exact left/right palm vertex groups and strict face-count assertions. The gloves should deform with the hand mesh and cannot float as separate objects.
- Fresh CI run `51895780194` is in progress. Its first character-generation dependency steps passed; no Blender/Unity/Android result is claimed yet.
- Keep B32 open until the new character review image and Unity/Android checks are inspected. Performance remains blocked on SwiftShader/physical-device evidence; full v7 acceptance remains incomplete.


## 2026-12-26 — Skinned gloves finally pass Blender visual review

- Run `51897056676` generated artifact `17892103106`. The Blender report confirms left and right hand chains, including index/middle/ring/pinky/thumb descendants; 3,244 hand-surface faces assigned on each side.
- Close-up inspection of the generated preview shows dark glove material covering both palms and fingers and following the existing hand mesh, with no floating glove objects. This is the first accepted Blender-side glove fit.
- Unity import/build remains in progress at `Build with Unity`; runtime animation and Android smoke are not yet verified. B32 remains open pending that downstream evidence.


## Character readability polish — 2026-12-26

| Requirement | Status | Evidence / blocker |
|---|---|---|
| Reduce oversized head while preserving full-body scale | implemented, runtime verification pending | `TeamVisualIdentity` applies a conservative 0.90 × 0.92 × 0.90 scale to the Humanoid head bone only. |
| Differentiate friendly and hostile combatants | implemented, runtime verification pending | Team identity supports muted blue friendly and muted red hostile fabric armbands on both upper arms; the current generated opponent is assigned Hostile. |
| Validate hostile identity and both armbands in generated scene | implemented, Unity build pending | `ShouterBuild.ValidateGeneratedScene` now rejects a missing/wrong faction identity or anything other than two armband renderers. |
| Review final proportions and team readability on Android | pending | Requires successful Unity build, emulator screenshot and visual inspection. |


### Android verification and second visual refinement — 2026-12-26

- Unity build, clean ARM64 release APK build/audit, Android 15 emulator combat smoke test and automated gameplay bridge all passed in run [51898593191](https://github.com/gackiston-create/Shouter/actions/runs/51898593191).
- Emulator evidence confirms gameplay starts, the Field Operator appears in the encounter, combat completes, and the final screenshot passes image validation (1280×720, magenta ratio 0.0000).
- Release APK: 34,771,374 bytes; 462 entries; only `arm64-v8a`; required Unity/IL2CPP libraries present; no ShouterTestBridge payload. APK audit passed.
- Visual review showed the head/helmet silhouette still deserved a stronger reduction and the team bands needed more visual weight. A second refinement is now committed: head bone 0.82 X/Z and 0.84 Y; armbands widened and shifted slightly along the upper arm. New Android visual validation is pending.


## Camera and touch HUD implementation — 2026-12-26

| Requirement | Status | Evidence / remaining gate |
|---|---|---|
| Camera hierarchy and independent weapon pivot | implemented, CI pending | RuntimeWorldBuilder creates Player/BodyMount/CameraMotion/Camera; WeaponController creates a sibling WeaponPivot. ShouterBuild now validates the scene hierarchy. Requires Unity build and runtime log verification. |
| Bodycam camera motion | implemented, runtime verification pending | Spring-damped mount/camera motion, breathing, sensor idle noise, foot-distance contact impulses, strafe/lean roll, crouch height, ADS FOV and yaw dead zones are implemented. Requires emulator video review at 30/60 target profiles. |
| Camera settings data | implemented, CI pending | BodycamSettings now owns mount height/forward offset, mount spring, FOV, breathing, foot impulses, camera spring and lean tuning. |
| Chest-bone mount / visible full player body | blocked (B05) | Current Player has no full-body Humanoid mesh/Animator or chest bone. BodyMount is a root-mounted fallback, not a chest-bone mount. |
| Death camera fall and REC STOPPED | implemented, runtime verification pending | Camera rig detaches on player death, falls under a 1 kg Rigidbody, holds for two seconds, freezes and changes HUD to REC STOPPED. Requires a scripted death test and emulator video review. |
| Wall proximity low-ready | implemented, runtime verification pending | Allocation-free spherecast probes 0.78 m ahead and smoothly blends the independent weapon pivot down/back over 0.15 s. Requires wall-distance emulator scenarios. |
| Touch HUD drag editor | implemented, runtime verification pending | Direct finger drag, normalized anchors, safe-area clamp and persistent JSON layout are implemented. |
| Button size and opacity | implemented, runtime verification pending | Per-control 60–160% size and 10–100% opacity, plus global opacity. |
| Presets and profiles | implemented, runtime verification pending | Two/three/four-finger presets, three editable profiles, profile copy, reset, hide/show, undo, 8 px snap and overlap warning. |
| Five-touch Input System routing | blocked (B08) | Touch routing still uses legacy Input.touches; controls have configurable hit ownership but the required Input System package/action map and five-touch owner model are not implemented. |
| Layout test-range round trip | blocked (B09/B25) | No shooting-range mode or menu flow exists yet, so the editor's Test → Range → Return loop is unavailable. |
| Final touch/editor acceptance | pending | Requires successful Unity CI, screenshots and direct emulator interaction on at least 16:9 and 20:9 layouts. |


## 2026-12-26 camera and touch continuation status

- Feature branch: `feat/v7-camera-touch-finalization`; current implementation is not yet accepted or complete.
- Player and hostile now share the FieldOperator Humanoid source. The player's camera chest-bone reference and player-root calibration are serialized into the generated scene; BodyMount is calibrated to 1.40 m above the root with a 0.10 m forward offset and follows at 12 Hz.
- Footstep camera impulses now use left/right Humanoid foot-bone ground-contact transitions rather than distance-driven periodic bob. WeaponPivot is a sibling of CameraMotion under BodyMount; it follows camera motion through transform synchronization, while WeaponMotion retains independent spring offsets. Hitscan starts at the muzzle.
- Input System 1.20.2 and EnhancedTouch are added. The project enables both input backends; the touch bridge assigns independent ownership per finger, supports five simultaneous contacts, fire-drag aim, DPI-scaled look, floating joystick, sprint lock and optional gyro.
- Layout editing retains normalized JSON profiles, size/opacity/position controls, safe-area dragging, undo/reset/copy/snap/overlap handling and the new shooting-range round-trip (8 static + 4 moving targets).
- TestDriver now includes a virtual Input System touchscreen scenario for five simultaneous contacts and telemetry for chest-follow error, touch owners, range targets, wall blend and death-camera recording stop.
- The first main CI run `51917360140` completed Blender asset preparation but failed at C# compilation because `Gyroscope` was ambiguous between UnityEngine and Input System. The feature branch fixes this with an explicit `InputGyroscope` alias. No APK, Unity scene build, emulator install or gameplay test was produced by that failed run.
- Full Screen Space Overlay uGUI/SDF migration remains open; the current layout editor still uses OnGUI. Emulator and physical-device verification are still required before any feature is marked complete.


### Follow-up CI result — 2026-12-26

- Main workflow run `51918343447` reached Unity compilation and failed only in `ShouterTestBridge.cs`: eight newly added command responses had one extra level of backslash escaping, producing CS1002/CS1056. No scene build, APK or emulator session was produced.
- Corrected all eight response literals in feature branch commit `b168e74bdcfbffce28ea94327bb48f337ebc4f95`. The follow-up PR also corrects the virtual touch coordinate origin, exposes actual size/opacity/position state for acceptance, removes the extra fake preset, ignores the player's own hierarchy for muzzle raycasts, and adds foot-contact/weapon-sibling telemetry.
- This fix is source-reviewed only; it must pass the next Unity compile and emulator run before any acceptance claim.


## 2026-12-27 — HUD and six-finger acceptance pass (active)

- User requested strict order: complete and test HUD + six-finger input first; only then resume camera acceptance.
- Preserved the user's newer fix/v7-touch-test-and-hud work as the base for this focused branch.
- Input telemetry now distinguishes Reload, Sprint, Lean Left and Lean Right owners in addition to Move, Fire and ADS.
- Test bridge can select a HUD control by ID; selected control is exposed in state for deterministic verification.
- Android bridge scenario upgraded from five to six simultaneous fingers: Move, Fire/drag-look, ADS, Reload, Lean Left and Lean Right. It waits for all six owners and all six role counters, checks fire-drag camera yaw response, then verifies complete release.
- HUD acceptance independently edits Fire and Joystick size/opacity, moves Fire, closes/reopens the editor to verify persistence, and retains the existing Test → Range → Return check.
- No Unity/Android run has yet been produced for this branch. The HUD milestone remains open until the new six-finger test passes in the Android emulator. Camera work is intentionally deferred.


## 2026-12-27 — Acceptance harness correction

- Source review found that the six-finger Python scenario called `wait_for_state` without defining it. Added bounded polling with a timeout and last-state diagnostics; this prevented a predictable runtime NameError from being mistaken for an input failure.
- Added explicit joystick-owner telemetry and assertion, so six generic owners cannot falsely pass while the Move touch is misrouted.
- Added live lean amount telemetry and separate Lean Left / Lean Right response checks after the six-touch hold. Both controls must physically affect the player, not merely increment touch-owner counters.
- Reordered the acceptance script so six-finger input and HUD editor checks run before camera-system acceptance gates, matching the required milestone order.
- At that point validation was pending in run 285; later harness hardening is included in run 288. No Unity compile, emulator, or HUD pass is claimed until run 288 completes.


## 2026-12-27 — Final acceptance harness hardening

- Corrected the HUD persistence test: Fire is now reselected and its size, opacity, and both position coordinates are checked after editor reopen; Joystick is checked independently. The Test → Range → Return comparison now compares Joystick against its own saved state rather than Fire's state.
- The six-finger scenario releases the Fire finger immediately after the simultaneous-hold proof, preventing the held button from consuming the magazine during later HUD setup. The controlled combat test now compares ammunition and enemy health against a fresh pre-fire baseline.
- Restored chest-mount, chest-follow, and sibling-weapon camera assertions after the HUD/touch section. This preserves the required order: HUD and six fingers first, camera system second.
- Latest source commit: `95c098d39cace4f8b646b1b645d4bad9798891f6`; latest camera-gate follow-up: `d5d4c1cb274c3c8c7cf5a0a8d270278a7f8e2539`. Run 288 reached the Unity build stage and was superseded by the final joystick-response assertion. Current validation run: 52115581893 (run 289). Runtime acceptance remains unverified until its emulator test finishes.


## 2026-12-27 — Unity compile failure isolated and corrected

- Android workflow run 52115581893 (run 289) completed Blender preparation but failed at Unity C# compilation before APK generation. The exact compiler errors were CS0023 and CS0019 in ShouterTestBridge.cs: UnityEngine.InputSystem.Touchscreen is a UnityEngine.Object and cannot be tested with implicit boolean operators.
- Replaced both virtual-touchscreen truthiness checks with explicit null comparisons. This is committed as fbb37f9511d007ca83f20c438f81eafca818397a.
- Tightened the six-finger gate: Move is now distinguished from a touch that actually owns the Joystick HUD control. Added joystick-specific owner tracking and bridge telemetry; the Python acceptance test now requires exactly one active joystick owner during the six-finger hold and zero after release.
- These are source corrections only. The next Unity compile and Android emulator run must pass before HUD acceptance can close. Camera work remains deferred.


- Source review found one remaining HUD defect before acceptance: the Joystick ring and knob currently multiply only by global opacity, ignoring the Joystick's own per-control opacity. This means the editor can save a joystick opacity value that is not reflected in the rendered control. The rendering path and test telemetry will be corrected and included in a subsequent Android run; HUD acceptance remains open.


## 2026-12-27 — Run 293: C# compiles; Unity Android player build blocked by input-backend define mismatch

- The explicit Touchscreen null-check fix compiled successfully. Unity generated the scene and completed 462 build graph tasks, including player script assemblies; the earlier CS0023/CS0019 errors are resolved.
- Android player build then failed with Unity's class-layout compatibility error for URP Core's `UnityEngine.Rendering.DebugActionDesc`: Editor serialization expected `axisTrigger`, while the Android player assembly contained `buttonAction`. The build log shows `EnsureInputSystemBackends` changed `PlayerSettings.activeInputHandler` to Both inside the already-running Editor process. This changed player compilation defines without restarting the Editor that had compiled the Editor-side URP assembly.
- Added a dedicated first Editor invocation to configure Both and exit; the actual Android build now starts in a fresh Editor process with matching defines. This is a root-cause fix, not a build-error suppression.
- Also corrected the discovered Joystick per-control opacity rendering defect: ring and knob now use effective Joystick alpha (per-control × global). The bridge exposes effective alpha and the acceptance test verifies Fire and Joystick effective alpha persistence.
- The six-finger test now spends one round before the simultaneous hold and requires the Reload finger to replenish ammunition, so Reload is tested as an action rather than only an owner count.
- Run 293 produced no APK and did not reach emulator testing. Next run must pass the two-stage Unity build, then the Android six-finger/HUD test. Camera acceptance remains after the HUD gate.


## 2026-12-27 — Run 294: automation APK builds; release-only compile guard found

- The two-process input-backend fix worked: Unity's development Android build completed with 0 errors and produced an 82,660,315-byte dual-architecture test APK. The previous URP DebugActionDesc class-layout mismatch did not recur.
- The clean ARM64 build then exposed one release-only compile error: TouchInputBridge referenced its development-only `automationBridge` field unconditionally when setting ADS. Wrapped the override check in `UNITY_EDITOR || DEVELOPMENT_BUILD` and made release builds set ADS directly.
- Python harness syntax validation passed. Emulator testing was skipped because the clean ARM64 build failed before the smoke-test step. No six-finger runtime pass is claimed yet.
