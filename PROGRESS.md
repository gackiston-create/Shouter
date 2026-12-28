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
| Camera hierarchy and independent weapon pivot | verified in Unity/Android build | Run 268 generated and launched the Android player; bridge state confirms CameraMotion and WeaponPivot are sibling children under BodyMount. |
| Bodycam camera motion | partially verified; expanded acceptance pending | Run 268 verified live left/right foot animation and 3 foot-contact impulses, ADS FOV 70°→60°, chest follow and camera yaw movement. Breathing, lean, crouch and full settle/death/wall scenarios are added to the next bridge acceptance run. |
| Camera settings data | Unity build verified | The settings asset and lens driver load in run 268; the next bridge run now explicitly asserts lens-driver readiness and idle breathing motion. |
| Chest-bone mount / visible full player body | chest mount verified; full-body visual acceptance remains open | Run 268 binds BodyMount to the player's Humanoid Spine1 chest reference (1.40m calibrated height, 0.10m forward offset); measured follow error was ~0.002m while moving. This closes the missing chest-bone mount fact; separate first-person body/arms/shadow polish remains outside this focused task. |
| Death camera fall and REC STOPPED | implemented; enhanced runtime assertion pending | The bridge now reports sequence start, detached-rig state, measured fall distance and REC STOPPED; the next emulator gate requires all four, not merely the HUD flag. |
| Wall proximity low-ready | implemented; runtime assertion pending | The bridge test now waits for the required low-ready blend near the wall and for the weapon to return to normal away from it. |
| Touch HUD drag editor | implemented; physical gesture acceptance pending | Direct-finger drag, normalized anchors, safe-area clamp and JSON persistence are present. The Android workflow captures the editor and drag states; the expanded bridge test checks normalized movement and persistence. |
| Button size and opacity | implemented; effective-alpha acceptance pending | Per-control size and opacity plus global opacity are implemented. This pass also fixes the joystick ring/knob ignoring its own alpha/visibility; bridge checks the effective alpha and persisted Fire/Joystick edits. |
| Presets and profiles | implemented, runtime verification pending | Two/three/four-finger presets, three editable profiles, profile copy, reset, hide/show, undo, 8 px snap and overlap warning. |
| Five-touch Input System routing | EnhancedTouch implementation present; five-owner runtime test pending | Input System 1.20.2 and EnhancedTouch assign independent per-finger owners. The next emulator scenario requires exactly five owners simultaneously for move, fire, ADS, left lean and right lean, followed by complete release. Physical-phone touch acceptance remains blocked by B03. |
| Layout test-range round trip | implemented; runtime round-trip pending | ShootingRangeSession creates 8 static + 4 moving targets and returns to the editor. The expanded bridge run checks both Fire and Joystick values after editor close/reopen and Test → Range → Return. |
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


### Third Unity compile attempt — 2026-12-26

- Main run `51919150809` passed the Blender character-processing stage and reached Unity C# compilation. It failed only on two null checks in `ShouterTestBridge.cs`: `Touchscreen` is a reference type but not a UnityEngine.Object, so Unity's overloaded `!` and `&&` truthiness operators are not available. The exact compiler errors were CS0023 and CS0019 at lines 219 and 290.
- Corrected both checks to explicit `virtualTouchscreen == null` / `!= null` tests in branch commit `87924c8211ff941f6ad866065169ea8a302de782`.
- The same follow-up PR also reduces the emulator-only automation APK to Mono x86_64 (the CI emulator ABI) and skips the duplicate M4 audit during that test build. The distributable build remains IL2CPP ARM64.
- No APK or emulator result was produced by run `51919150809`; the next main CI run must verify compilation and the complete acceptance script.


### Fourth Unity attempt — input preflight passed; backend corrected

- Run `51921310455` verified the separate Input System preflight: Unity logged `SHOUTER_INPUT_BACKENDS_CONFIGURED=Both`, exited, and the fresh build process logged `SHOUTER_INPUT_BACKENDS=Both`. The chest mount was bound to `Spine1`, the player model/animator loaded, the camera rig hierarchy validated, and the Android scene was generated.
- The automation build then failed with `UnityException: Target architecture not specified` after selecting Mono + x86_64. Unity's scripting-backend documentation lists Android Mono support for ARMv7 only; x86_64 requires IL2CPP. The test build is therefore changed to IL2CPP x86_64, while the distributable remains IL2CPP ARM64. M4 audit is skipped in the automation build because the workflow already performs it earlier.
- No APK or emulator test was produced by this run. Next CI must verify the IL2CPP x86_64 test APK, run the emulator acceptance script, then build/audit the ARM64 release.


## 2026-12-27 — Camera and touch acceptance closure pass

- Run 268 evidence: Unity build and clean ARM64 APK build/audit succeeded. Android bridge confirmed the Spine1 chest mount, a low measured chest-follow error, animated foot bones, 3 detected foot contacts, sibling WeaponPivot and ADS FOV 70°→60°. The run stopped at the yaw-return sample before the touch tests; the subsequent frame-aware test in run 269 was not reached because the startup screenshot was uniformly dark.
- The authored locomotion clip fix is confirmed by Unity logs: Idle, Walk and Run are selected from the real FBX clips, excluding hidden preview clips and crouch-idle as the standing idle.
- This branch adds explicit bridge telemetry for idle camera breathing, chest follow, camera roll/height, death-rig detach/fall, five distinct touch roles, selected control and effective alpha.
- The bridge acceptance test now covers camera lens readiness, breathing, foot contacts, ≤60mm chest follow, yaw/pitch, left/right lean, crouch/stand mount height, five simultaneous touch roles and release, Fire/Joystick size-opacity-position, editor persistence, range round-trip, wall low-ready and detached death fall/REC STOPPED.
- The joystick ring and knob now respect the joystick's own opacity and visibility. The bridge also measures the camera near plane and M4 Aim_Point-to-camera-axis error; ADS must bring SightAlign within 1.5 degrees while FOV moves 70°→60°. Five-touch acceptance additionally verifies that dragging the Fire finger changes camera yaw while all five owners remain held. Screenshot validation retries slow/empty frames, but automation cannot pass without a valid post-gameplay render.
- New branch CI/runtime evidence is required before marking these gates verified. Emulator input is not a substitute for physical Android touch/thermal/performance acceptance.


### 2026-12-27 — Camera/touch acceptance run 270

- Run 52091307855 compiled the project, completed Blender character export, built the clean ARM64 release APK and passed the APK content audit. Android 15 startup screenshot validation passed; the bridge connected and verified camera chest binding, low follow error, 70°→62.69° ADS transition, breathing, foot diagnostics, movement, camera yaw and pitch.
- The run then stopped in the test harness while injecting the sixth virtual finger for the lean-control probe: `TouchPhase` was queued as a 4-byte enum into a 1-byte Input System control. This is a test-driver encoding defect, not evidence of a gameplay touch failure.
- Corrected the injection to queue `(byte)phase` in `ShouterTestBridge`. The full Android acceptance must be rerun; no five-touch, HUD persistence, wall low-ready or death-fall pass is claimed from run 270.


## 2026-12-27 — HUD-first, six-finger acceptance update

- User reprioritized the remaining work: finish HUD settings and six-finger controls first, then complete camera acceptance. No character or weapon art work is in scope until these two gates pass.
- Updated the HUD layout editor with an explicit 6-FINGER preset. It keeps the left-fire and both lean controls visible and places sprint in a dedicated position.
- Replaced the previous five-contact automation scenario with a six-contact scenario on the Android virtual touchscreen. It simultaneously holds movement, fire-drag look, ADS, sprint, left lean and right lean; it asserts six independent owners and verifies clean release.
- These are implementation/test-harness changes only. They are not accepted until the next Android emulator run passes the six-contact and HUD edit/persistence checks. Camera testing follows only after that gate passes.


### 2026-12-27 — Test ordering correction

- Reordered the live Android acceptance script so six-touch ownership/release and HUD editor size, opacity, position, persistence and range round-trip execute before lean/crouch and camera-rig assertions.
- The six-touch probe still verifies fire-drag look while all six contacts are held; camera mount, breathing, look restoration, lean and crouch checks are sequenced after the HUD acceptance marker.
- Commit `9295082b804f2616b3adac490cc01d6f10694ad6` contains the ordering correction. Android runtime result is pending; no acceptance gate is marked passed.

### 2026-12-27 — Six-touch hitbox collision correction

- Reviewed actual 1280×720 hitbox geometry and found the previous Sprint anchor overlapped the Joystick rectangle. The control hit-test checks Joystick first, so Sprint input could be consumed as movement.
- Moved Sprint to normalized x=0.26 in the 6-FINGER preset and moved the automation contact to the corresponding reference coordinate. Commits: `a39e464` (layout), `e74eab4` (test coordinates).
- Fresh Android run 278 is pending. This is a source-level correction, not a verified runtime pass.


## 2026-12-27 — Camera-first branch audit and implementation baseline

- Branch audit: `fix/camera-touch-acceptance-closure` is 42 commits ahead of `main`, 0 behind, and PR #20 is mergeable. It contains chest-mount/foot-contact diagnostics, separate Input System preflight, IL2CPP emulator build, launcher-ANR recovery, and wall/death camera work. Older camera/animator/emulator branches are earlier snapshots; their useful fixes are represented in this integration line. The newer six-finger HUD branch remains separate and untouched.
- Previous Android run 52096093370 built a 41,718,862-byte ARM64 release APK and launched Android 15. It verified chest follow error below 4 mm, near clip 0.03 m, FOV 70→60, lens driver, Humanoid bones, foot contacts and the weapon-pivot sibling. It exposed a dead-zone mismatch: the camera rotated inside the 5-degree hip dead zone.
- The same run measured both human visual bounds at approximately 1.07 m while gameplay capsules were 1.80 m. This confirms the user's observation. Both models are being normalized to 1.80 m with feet aligned to their ground anchors.
- Camera implementation separates weapon aim from camera yaw, uses the v7 dead-zone follow rule, directs hitscan along the muzzle, uses stable frequency/damping springs for rifle handling, and applies 3.8 kg rifle recoil. Chest-mount baseline is 1.40 m (crouch target 1.00 m); saved camera-shake comfort scales procedural shake.
- Camera-only Android acceptance and clean-release smoke tests have been added. No APK has yet been built for these changes. Camera completion and PR #20 merge remain pending one full automation + release smoke run. HUD/six-finger acceptance remains deferred.


## 2026-12-27 — Camera build completed; first runtime gate failed (Run 52136838104)

- Unity Android development build completed and produced `build/Shouter.apk` (53,610,351 bytes). The clean ARM64 release build also completed and passed the APK architecture/content audit at 41,724,202 bytes.
- Android 15 emulator installed/launched the development APK; startup screenshot passed the visual gate at 1280×720 (magenta ratio 0.0000, channel standard deviation 38.69). This rules out the previous black/pink startup failure for this build.
- Camera acceptance connected to the live game bridge but stopped at the very first calibration assertion. Runtime BodyMount telemetry was 1.416 m high and 0.0686 m forward, while the required target is 1.400 m / 0.100 m. The assertion was deliberately strict; no subsequent dynamic camera checks ran.
- Runtime renderer bounds contradicted the editor-side build validation: player 1.9128 m and hostile 1.9005 m, versus the 1.800 m editor bounds report. The hostile's initial renderer feet were also 0.240 m above the hostile root/ground anchor. The current scale validation is therefore insufficient; runtime skinned-mesh bounds and both characters' feet need correcting and validating after animation evaluation.
- Confirmed in the initial live state: chest camera is bound; follow position error 0.00085 m; chest rotation error 0.168°; near clip 0.03 m; hip FOV 70°; lens driver tracks CameraMotion; M4 muzzle socket and sibling weapon pivot exist; app is rendering normally.
- Not verified because the first assertion stopped the run: 5°/1° dead-zone transitions, ADS sight alignment, 30/60 FPS recoil equivalence, foot-contact impulses, landing dip, lean/wall blocking, wall low-ready and death-camera 1 kg / 2 s hold / REC STOPPED.
- The workflow's APK-upload step was skipped after the camera test failure. No APK has been delivered. Run conclusion: failure at initial camera calibration, not a Unity compile/build failure.



## 2026-12-27 — Latest release build and downloadable artifact

- Latest run `52136838104` on commit `7cb06194cc90c2779e9919fcc8d53a56073ee23d`: Unity build succeeded, clean ARM64 release APK build succeeded, and the APK contents audit succeeded. The Android emulator camera acceptance did not pass; it stopped at the standing mount forward-offset check.
- Runtime telemetry from that run also reports player visual height 1.913 m and hostile visual height 1.901 m (not the 1.80 m target); standing mount height 1.416 m and forward offset 0.069 m. Treat these as remaining camera/character calibration defects, not completed acceptance.
- APK upload had been guarded by `if: success()`, so it was skipped when camera acceptance failed even though the clean release APK was built. The upload condition is changed to `if: always()` so the most recent built APK can be delivered for owner evaluation while the remaining acceptance items stay open.


## 2026-12-28 — Owner-directed Phase 1 started

- Created isolated integration branch `feature/phase1-player-core` from the latest camera acceptance line at `49630588aa2598870da6d304d619c52238ce96e7`; no existing branches or PRs were deleted or merged.
- Audited current main, PR #20 camera branch and PR #21 six-finger HUD branch. Main still contains legacy camera control and OnGUI HUD code; PR #20 contains a substantially newer chest-mounted camera, damped decoupled aim, weapon inertia/recoil, muzzle-origin fire and camera acceptance harness. PR #20 remains unmerged and requires Android runtime acceptance. PR #21 is based on a separate older HUD branch and is not yet integrated.
- A new Android camera acceptance workflow for PR #20 was started on 2026-12-28 (run `52234825467`); result is pending at this checkpoint. An earlier concurrent run `52234813365` was cancelled. No camera pass is claimed.
- Recorded the owner's eight requirements and made them authoritative over conflicting v7 details. Map redesign is explicitly excluded from Phase 1.
- Next: inspect the latest camera run and its failure evidence; close camera defects before integrating arm/weapon animation, ragdoll and the owner-specified HUD settings redesign.


## 2026-12-28 — First concrete defect fix: enemy death scale and ragdoll

- Source audit found the exact cause of the reported ~10 cm enemy collapse: `CombatTarget.ApplyDamage` explicitly set the entire enemy root's local scale to `(1, 0.12, 1)` on defeat. This was not a mysterious physics solver issue; the code directly flattened the whole character.
- Removed the destructive root-scale assignment. Added a humanoid-bone ragdoll builder with dormant rigidbodies, segment colliders and CharacterJoint links; on death it disables the Animator, activates the physical rig and applies an impact impulse while preserving the character root scale.
- Added bridge telemetry and a dedicated Android ragdoll acceptance script to verify rig construction, active physics bodies and unchanged root scale before/after death.
- Status: implementation committed on `feature/phase1-player-core`; Unity compilation and Android runtime verification are still pending. Do not mark ragdoll complete until the APK test passes and the fall is visually reviewed.


## 2026-12-28 — Owner-specified HUD settings redesign implemented (runtime test pending)

- Replaced the text-based rectangular LAYOUT control with a square gear button and matching touch hitbox.
- Rebuilt the layout panel as a black surface with white controls and centered black labels. It now exposes Save and Cancel plus three sliders: selected button size (60–160%), selected button opacity (10–100%), and look sensitivity (0.03–0.25).
- Replaced the broken implicit GUI-only button handling with explicit touch hit-testing for Save, Cancel and each slider. Tapping a HUD control selects it; dragging moves it. Live edits are transactional: Save commits to PlayerPrefs; Cancel restores the original saved layout and sensitivity. Look sensitivity is loaded on game startup.
- Added Android touch acceptance that taps the gear, selects/drags a control, changes all three sliders, verifies Cancel rollback, repeats with Save, and forces a settings reload to verify persistence. The Android workflow now runs this test plus the new ragdoll test after camera acceptance.
- Status: source changes committed; the first integrated Android CI run `52235690852` is queued. Visual/touch acceptance is not yet verified.


## 2026-12-28 — Weapon-hand integration and sprint carry pose added

- The M4 import setup already validates dedicated `RightHandGrip` and `LeftHand_IK` sockets. Added a Humanoid Animator IK driver that binds both player hands to those M4 sockets, so arm animation follows the weapon rather than drifting independently.
- Enabled IK Pass on the generated humanoid Animator Controller. Added hand-target presence and hand-to-socket error telemetry for runtime acceptance.
- Added a smooth transition to a lowered M4 carry pose only while sprinting; walking retains the standard ready position. The weapon's mass/recoil springs remain active on top of the stance offset.
- Added Android acceptance for idle/walk/sprint hand alignment and low-ready transition. The test returns the player to the starting position before camera acceptance.
- Status: source implementation committed. Android build and visual/runtime verification remain pending in run `52236033121`.


## 2026-12-28 — Character review preview inspection

- Downloaded and inspected the generated Field Operator review preview and turntable before the Unity build finished.
- Body proportions and clothing are generally coherent, but the added olive helmet is visibly oversized relative to the head from front and rear views. This conflicts with the owner's earlier correction about oversized character heads.
- The Blender report confirms the helmet is generated as a separate head-bone accessory. Next asset pass should reduce helmet width/depth/height and rim radius, then regenerate the preview and re-check all 8 angles before accepting the model. This is not a map task and should not be hidden by camera framing.
