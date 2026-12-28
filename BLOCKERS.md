# Blockers — Bodycam Master Prompt v7

A blocker means the requirement cannot honestly be marked verified with the source files, licensed inputs, tools, or test evidence currently accessible. A blocker may have a partial implementation; the missing acceptance evidence or feature is stated explicitly.

| ID | Requirement area | Blocking fact / missing evidence | Best available fallback |
|---|---|---|---|
| B01 | Original map audit and preservation | The requested source map is not present in the accessible repository. Only the runtime-generated 1 km² outdoor world is available, so the exact source layout, routes and cover placements cannot be compared. | Preserve the current world-builder layout; no deliberate route or cover relocation. |
| B02 | Local development tools | No local Unity editor, Blender executable, ADB device, or working repository clone/DNS is available in this execution environment. Unity/Blender/emulator work must run remotely in Actions. | Use the checked-in Unity/Blender pipeline and collect remote logs/artifacts. |
| B03 | Physical Android acceptance | No physical phone is connected. Battery/thermal behaviour, real GPU timing, touch comfort, haptics, and sustained 15-minute performance are unmeasured. | Record the CI emulator evidence and leave every phone-only metric unverified in PHONE_TEST.md. |
| B04 | Android emulator performance | Latest Forward GLES run 51795164915 captured 43 frames over 18.0225 s (~2.38 FPS); bridge telemetry ranged 1.76–2.14 FPS on SwiftShader. This misses the 30 FPS Low target. SwiftShader is a software renderer and does not predict physical phone performance, but the emulator cannot currently provide an acceptable frame-rate proxy. | Profile CPU/render thread, GC, SetPass, visible triangles and memory; optimize world/URP/lens work without discarding the visual target. Keep GPU timing and physical-device performance explicitly untested until a real device is available. |
| B05 | Full player body and camera mount | The missing chest mount has been corrected: run 268 binds BodyMount to the player's Humanoid Spine1 bone and verifies very small live follow error. Full first-person arms/hands/legs/shadow acceptance remains incomplete and is not part of the current camera/touch task. | Keep the single shared Humanoid source; do not revert to a root-mounted camera. |
| B06 | First-person hands and hand IK | There is no complete first-person arm/hand rig attached to the existing M4, no verified grip-contact measurements, and no support-hand IK test at 60 fps. | Preserve the weapon helper transforms and defer acceptance until a real skinned arm rig and deformation test are produced. |
| B07 | Architecture and scene services | The codebase lacks the required folder-level assembly definitions, dedicated Boot scene, service initialization, explicit player/weapon/AI state machines, IDamageable/ISurface/ISoundListener interfaces, and the required WeaponData/AmmoData/SurfaceData/AIProfile/ModeData assets. | Keep the current build-generated scene stable while architecture migration is deferred. BodycamSettings is the only new settings ScriptableObject so far. |
| B08 | Input System five-touch acceptance | Input System 1.20.2 and EnhancedTouch are now integrated; the touch bridge tracks independent finger ownership and supports move/fire/ADS/sprint/lean simultaneously. The exact five-role owner/release scenario is now in the Android bridge test but has not yet passed. No physical phone is attached, so real-device comfort/latency remain covered by B03. | Keep the runtime implementation; require a passing Android 15 virtual-touch scenario and later physical-device validation. |
| B09 | HUD layout editor and complete UI | Current HUD is still OnGUI. There is no JSON-normalized drag layout editor, profiles, undo/reset/copy, snap/overlap tools, Test shooting-range return, safe-area layout persistence, TMP/SDF typography, SVG control artwork, or the required splash/menu/mode/loading/pause/settings/results/tutorial screens. | The prohibited reticle and ammunition HUD readouts have been removed; only the current REC/objective/HP/basic controls are available. |
| B10 | Camera full behaviour acceptance | The chest camera, 12Hz follow, breathing, foot-bone impulses, lean/crouch response, ADS FOV, death fall/REC STOPPED and wall low-ready are implemented. Run 268 verified chest binding, live follow, 3 foot contacts and ADS FOV. The expanded bridge now measures breathing, lean, crouch, wall blend and detached death fall; this full scenario has not yet passed. | Keep the v7 camera acceptance gate open until the new Android bridge and video evidence pass. |
| B11 | Weapon mechanics and real M4 identification | The M4 is kept, but the caliber is not yet measured from bore and magazine dimensions. Fire rate, trigger mode, capacity, per-magazine counts, chamber +1, slide/bolt state and muzzle velocity are not fully verified against the actual weapon. | Keep the supplied model and log the caliber as unverified. |
| B12 | Weapon PBR and quality gate | M4 UV/mesh/material and 8-angle/wireframe inspection is being shifted to Unity after Blender 5.2.5 rejected the source ASCII FBX. The native Unity audit has not yet passed a complete build and artifact review. | Run audit against the exact Unity-imported model without altering the source FBX. |
| B13 | First-person animation set | There is no authored full first-person clip library for draw, fire variants, tactical/empty reload, ammo/chamber check, sprint, strike, door interaction, medical treatment and selector controls. The current M4 animation is a limited procedural moving-part controller. | Keep existing reload/fire part movement; all other clips remain unverified. |
| B14 | Character animation and deformation | The generated human only has idle/walk/run/backward/strafe/crouch source clips. Combat, hit, death, cover, aim-offset, medical, finger posing and deformation acceptance tests are absent. The character is not yet proven within the specified texture/LOD/bone budgets. | Continue with the single CC0-generated humanoid; do not mark the complete rig/animation gate passed. |
| B15 | Map PBR, geometry and layout gate | The current 1 km² world is runtime primitives and the supplied original map is missing. Procedural PBR texture generation was added, but no successful post-change Unity build or in-game texture review is available yet. Full surface-specific colliders, decals, LODs, occlusion, trim sheets, lightmap UVs and vertex blending are missing. | Retain the generated layout and add no new paths/cover positions; keep texture work provisional until build and screenshot evidence. |
| B16 | Baked lighting and scene atmosphere | The scene uses runtime lighting and fog, not the required baked indirect/shadowmask, GPU lightmaps, probes, per-room baked reflections, verified APV/Light Probe fallback, or trigger-driven exposure adaptation. | Retain the overcast directional/practical light baseline; do not claim baked-light acceptance. |
| B17 | Touchscreen gunplay and recoil parity | Basic fire/reload/ADS controls exist, but the specified calibrated per-caliber recoil, human-thumb handling curves, aim-friction option, gyro, movement/stanced recoil and same-behaviour 30/60 FPS slow-motion verification are absent. | Preserve basic weapon handling and record calibration as blocked pending the actual model caliber and device tests. |
| B18 | Stress and modular reload mistakes | No stress state S, physiological response, reload error probabilities, differentiated fumble animations, magazine handling interruption or mistake audio/animation system exists. | Existing reload timing remains a simple timed reload, not spec-compliant. |
| B19 | Ballistics and material penetration | Current player firing is camera-origin hitscan. There is no stepped Muzzle-origin projectile simulation, velocity/drag/gravity integration, projectile pooling, penetration, ricochet, entry/exit handling or material SurfaceData. | Existing hitscan combat remains a prototype fallback only. |
| B20 | Firing, casing and impact effects | The former collider-dependent hit-spark primitive has been removed in favour of a collider-free pooled mesh, but the complete flash variants, muzzle point-light curve, smoke accumulation, physical casing pool, decals, magazine/chamber presentation and surface response are absent. | Keep the pooled impact mesh and current M4 moving parts; remaining VFX are blocked. |
| B21 | Blood, wound and ragdoll system | There is no WoundEvent-driven pooled blood system, wound mask, skin/clothing decals, pooling/budget verification, body-part reactions, realistic death chain, lens blood, player blood feedback or Full/Reduced/Off system. | No claim that blood or wound requirements are implemented. |
| B22 | Player stamina and interaction | Stamina, 6s/8s recovery, sprint cancellation rules, door push/open, vault checks, cover interactions and specified slope/ceiling validation are absent. | Basic walk/sprint/crouch uses CharacterController only. |
| B23 | Body-part health and medical | Player and enemy use scalar health values. There are no seven-zone health pools, bleeding, fractures, pain, medical inventory/timing/interrupt rules, body silhouette, wound treatment or enemy self-treatment. | Existing scalar health stays as a prototype and is not equivalent to the v7 body-part system. |
| B24 | Enemy AI and cover | One simple waypoint/chase/shoot enemy exists. NavMesh, cover sampling/scoring, sight/hearing model, detection meter, alert-sharing, investigate/search/flank/treat states, up-to-six active enemies and debug fire-origin records are not implemented. | Preserve one combat target as a single-enemy prototype. |
| B25 | Modes and flow | There is no implemented Range, 6-enemy Elimination, wave Survival, menu→mode→loading→play→results flow, saved best result, or full tutorial. The current encounter is a single prototype scene. | Do not label the current encounter a complete mode. |
| B26 | Sound design | The game has simple procedurally generated gunshot/reload clips, not four or more licensed/CC0 variations per event, the 32 voice set, material-specific foley, body-mic compressor, occlusion, indoor ducking or bullet-crack system. | Retain existing generated clips as temporary fallback; no paid or unlicensed audio is introduced. |
| B27 | Performance budgets | No current successful post-change capture provides CPU main/render thread, GPU milliseconds, AI/animation/physics timing, SetPass, visible triangles, runtime memory or 0-B/frame GC measurements. No sustained 15-minute stability run exists. | Keep 30 FPS default and note all missing profiling metrics. |
| B28 | APK/AAB size and release | Existing CI method builds a development APK only. No signed release ARM64 APK or AAB has been built and installed; no verified Build Report largest-asset top-20 review, High stripping/link.xml validation, or Play Asset Delivery decision exists. | Continue using the debug APK as a test artifact only; final store deliverables are blocked. |
| B29 | Interactive TestDriver coverage | An earlier development TestDriver and Android smoke workflow verified only a limited movement/look/fire/reload encounter. It does not expose all required touch actions, teleport/seed, stateful scenario suite, or 20-match difficulty calibration. Current code changes need a new run. | Keep the old smoke path as regression baseline; record the exact missing scenarios. |
| B30 | QA and regression | No complete EditMode/PlayMode suite exists for chamber/reload interruption/body zones/bleeding/medical/penetration/settings; no ten-restart memory test, full match per difficulty, wall/clip/stuck/AI vision test, 16:9–21:9 screen matrix or 1×/0.25× animation review. | Use CI compile and the limited smoke test as partial checks only. |
| B31 | End-to-end acceptance | The project does not yet satisfy all modes, UI flow, animation, full-body, tactical medical, performance, or release-package acceptance. | Keep partial work and report every unmet requirement above as blocked rather than declaring completion. |
| B32 | Character visual quality gate | New artifact 17844253707 confirms that the checkerboard panel is gone and a dark face covering with an eye opening is present, but both glove props still float well outside the actual hands. The Blender report locates the palm-bone anchors at X=±0.739 m, inconsistent with the visible hand mesh. The character still fails the visual gate. | Recompute glove centres from the original mesh vertices weighted to each exact palm bone, convert those vertices through the mesh object's world transform, then parent the fitted glove to the palm bone. Keep the character out of player/first-person use until another eight-view review passes. |

## Character visual review (latest CI artifact 17844253707)

- Source report: 40,612 triangles, 1.778 m measured height, 65-bone game rig, 46 mesh objects and seven locomotion clips. These are structural checks only, not a quality pass.
- The full-resolution 768×1024 preview and eight 384×512 turntable images were generated successfully. The fitted face covering now replaces the previous checkerboard panel and has a visible eye opening, but its surface is still visually smooth and the fabric appearance needs improvement.
- Both glove props remain detached from the hands in all review angles. The generated report logs left/right palm anchor X positions of +0.7391 m and −0.7391 m; these do not align with the skinned hand geometry in the preview.
- Acceptance status: failed visual quality gate; see B32. The character cannot be accepted for first-person arms or gameplay use yet.

## Historical measured issue

The Android smoke workflow on the earlier main build (run 51765816562) logged a missing `SphereCollider` type when a per-shot impact sphere was constructed. That exact runtime path was replaced with a collider-free mesh pool. The fix is pending a successful new Android run before this defect can be closed.

## Follow-up verification pending

- B32 remains open until the new Blender render is uploaded and all eight character views are inspected. The previous defect image remains historical evidence only.
- M4 reticle suppression is source-level only until a fresh Unity build logs the suppressed count and a current in-game screenshot shows no optic reticle.
- M4 audit output is expected in the dedicated workflow artifact; verify the report, eight turntable views, wireframe and UV layout are present.


| B33 | Blender visual-review render timeout | Workflow run `51775159850` timed out after seven turntable frames. The next iteration (run `51776797197`, commit `80c815cf`) completed the full-resolution 768×1024 hero preview and all eight 384×512 turntable renders in the same Blender step; the complete character-review artifact `17844253707` contains all nine images and both reports. | **Verified:** eight-view evidence is now generated within the CI budget. Character visual quality remains independently blocked under B32. |


| B32 iteration 2 | Character accessory and balaclava visual gate | Artifact `17844253707` contains all eight turntable images and a full-resolution preview. The two glove props are still visibly floating by the shoulders while the hands remain bare; Blender reports hand anchors at x=±0.739 m and z=1.4283 m. The balaclava still looks like a large hard round mask rather than fitted fabric. | Recompute glove centers from the evaluated skinned hand vertices/vertex groups, parent each glove to its palm pose bone using bone-relative transforms, and reshape the face cover into a close-fitting cloth shell. Do not accept the model before a fresh preview and all eight views pass. |


| B34 | M4 visual audit renderer invalid | Run 51776797197 artifact 17846208328 contains structural M4 stats and UV output, but all eight turntable images and GL.wireframe output are black and pixel-identical. The old audit used Camera.Render in URP and did not validate pixels. | Use the supported URP StandardRequest off-loop render path, reject low-variance/low-coverage images, enforce eight unique view hashes and create a CPU-projected wireframe. Keep the M4 visual gate open until fresh output is visually inspected. |
| B35 | Android smoke blocked by system launcher dialog | Run 51776797197 failed the startup screenshot gate because “Pixel Launcher isn't responding” covered the image; activity diagnostics still show Shouter as top resumed. The combat bridge and gameplay test were not reached. | Inspect Android UI hierarchy. Select only the actual “Wait” accessibility node when this exact launcher ANR is present and Shouter is the resumed game, then recapture and keep strict overlay/crash checks. Rerun and require bridge movement/look/fire/reload assertions. |


| B36 | M4 PreviewScene activation rejected by Unity | Run `51788714946` exited in `ShouterM4Audit.Run()` at line 53 with `ArgumentException: SceneManager.SetActiveScene failed; you can not set a preview scene active`. This was a tool misuse, not an M4 mesh or URP API failure. | Keep the isolated PreviewScene without changing the active scene; render its Base Camera using URP StandardRequest. Verify fresh image artifacts and proceed through APK/emulator before closing B34/B35. |
| B37 | Right-hand M4 grip alias source placement | The same run created `RightHandGrip` from existing `RightHand_IK`, but Unity logged its world/local position as exactly (0,0,0), unlike the left-hand point at (0,0.007,0.3037). It is not safe to treat the origin placeholder as a verified right-hand grip. | Keep the source gun unchanged, report every relevant source socket transform, inspect the imported M4 geometry/diagnostic views, and place a prefab-only alias at the measured grip contact point. |


| B38 | M4 URP audit camera rendered only the PreviewScene clear colour | Run `51789891761` no longer failed on PreviewScene activation, but its first StandardRequest capture measured mean=0.0176, stddev=0.0051, foreground coverage=0.0000. The camera GameObject was moved to the PreviewScene, but `Camera.scene` was never explicitly set to that scene; its culling mask was also restricted to the prefab root layer. | Set `camera.scene = previewScene` as specified by Unity's PreviewScene camera API, use all layers within the isolated scene, assert enabled renderer count and record their layers before rendering. Keep B34 open until eight valid unique views and a wireframe are uploaded. |


| B39 | URP/Lit GLES shader exceeds fragment uniform limit | Run `51791218674` Android 15 SwiftShader/GLES smoke log contains 96 URP/Lit GLSL link failures: `Fragment shader active uniforms exceed GL_MAX_FRAGMENT_UNIFORM_VECTORS (261)`. Game screenshot remained black; no combat bridge was reached. Unity build and M4 audit still succeeded. | Switch the generated mobile renderer from Forward+ to standard Forward, retaining PBR/Lit and per-pixel lights at the existing four-light cap. Re-run Android smoke. If the limit persists, reduce the additional-light cap as a separate measured iteration. |
| B40 | Pixel Launcher ANR persists over startup | Run `51791218674` showed the Pixel Launcher “isn't responding” accessibility dialog twice. Selecting its real Wait node did not remove the dialog; SwiftShader also logged invalid colour-buffer binding. Shouter process remained alive and its Unity activity stayed top-resumed, but the black frame and dialog prevented screenshot acceptance. | First repair the renderer so Shouter produces a valid visible frame; then retest the launcher response. If the launcher alone remains blocked, use a controlled AOSP/GMS emulator startup workaround only after verifying Shouter stays foreground. |


## Resolved runtime blockers — 2026-12-25

- **B39 resolved for the current Android GLES path:** run `51795164915` used standard URP Forward with four per-pixel additional lights. Logcat contains no `GL_MAX_FRAGMENT_UNIFORM_VECTORS` overflow and no URP/Lit link failure. The first gameplay frame is visibly rendered and the combat bridge completed.
- **B40 resolved for the current emulator startup path:** the same run found no Pixel Launcher ANR dialog, the first screenshot passed the visual gate, Shouter remained foreground, and the Android TCP bridge was connected. The emulator's previous black frame and colour-buffer errors were not observed.
- **B37 remains open:** the source `RightHand_IK` is at (0,0,0), so the prefab alias is not accepted. The next change derives `RightHandGrip` from the measured PistolGrip mesh bounds centre and asserts the resulting position in the Unity audit.


## 2026-12-26 — Latest CI evidence and current blockers

- Run `51836171124` completed successfully. The clean release APK passed its ARM64-only content audit at 34,766,570 bytes; the APK archive has 462 entries and contains neither an x86 ABI nor a TestBridge-named file. It is a release build artifact, not the development APK used for emulator interaction testing.
- The Android 15 SwiftShader test passed the extended ADS and yaw checks plus movement, look, fire/damage and reload. ADS changed FOV from 70° to 60.014°; yaw delta was 3.675°. Do not use its approximately 2 FPS as a physical-device benchmark; keep B04/B03 open.
- M4 report `17868174775` now records RightHandGrip at the PistolGrip mesh-bounds centre with 0.000000 m centre error. Reticle submesh suppression and eight unique nonblank inspection views are present. Calibre remains unmeasured.
- Character review `17866969469` disproves the previous assumption that the glove placement was fixed: both glove props still float. The source of error was use of `bone.head_local` transformed through the armature rather than the evaluated skinned hand geometry. New code derives weighted centres from evaluated vertices assigned to the exact palm vertex group and fails instead of guessing if fewer than eight vertices are found. Commit `7bf2624977b2d877546cfbf9bf2288558eb55776` is pending CI and image review. B32 remains open.


## 2026-12-26 — B32 glove iteration failed visual review; replacement in CI

- Review artifact `17890814313` from run `51894298366` still showed both glove props floating beside the hands. Do not mark the glove requirement complete.
- Root cause is not yet proven at the transform level. To avoid another guessed transform, commit `db265af8bee614ff9c6ff429d5a28857741a44bd` removes separate glove primitives and colors only polygons whose vertices are strongly weighted to each palm vertex group. This reuses the character's actual deforming hand surface.
- Run `51895780194` is validating the replacement. If the review shows bare hands, missing material assignment or glove coverage extending into the forearms, adjust group/face selection from measured mesh data rather than reintroducing detached props.


## 2026-12-26 — Blender glove visual subtask accepted; runtime still gated

- Latest run `51897056676`, artifact `17892103106`, reports 3,244 material-assigned faces per hand across the palm and descendant finger/thumb groups. The close-up preview visibly shows fitted charcoal gloves on both hands with no detached props.
- Blender-side visual fit is accepted. Do not close B32 until Unity FBX import, runtime locomotion animation, Android build and smoke are verified.


## 2026-12-26 — Camera and HUD editor remaining blockers

| ID | Blocker | Evidence / impact | Next action |
|---|---|---|---|
| B41 | Full-body visual acceptance after chest camera integration | The camera now binds to the generated Humanoid Spine1 reference and run 268 verifies its live follow. Remaining first-person body/arms/shadow polish is separate from the current camera motion gate. | Keep the one shared Humanoid model; preserve the verified chest binding. |
| B42 | Camera runtime behaviour acceptance | Run 268 verified chest follow, footstep impulses and ADS FOV, but stopped before the full behaviour scenario. The new bridge requires breathing, lean, crouch mount, wall low-ready, death-camera detach/fall distance and REC STOPPED. | Pass the expanded Android bridge and inspect its gameplay capture; do not lower numeric acceptance thresholds to fit the SwiftShader emulator. |
| B43 | HUD layout/touch acceptance | Normalized drag, safe-area clamp, size/opacity, profiles/undo/snap, EnhancedTouch ownership and 8-static/4-moving shooting range exist in source. The joystick's individual alpha/visibility bug was fixed in this pass. The new bridge test checks actual Fire/Joystick size, alpha, anchor, persistence and Range round-trip; runtime proof and 16:9/20:9/physical-phone checks remain open. | Keep per-button alpha on every visual element; require the passing Android acceptance run and later phone validation. |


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


## 2026-12-27 — Camera and touch closure work

- B05's chest-bone mount claim is no longer accurate: run 268 logged SHOUTER_CAMERA_CHEST_BONE_BOUND=Spine1, validated the camera hierarchy, and reported approximately 2mm follow error while moving. B05 now tracks only the remaining full-body visual work.
- B08's missing Input System claim is no longer accurate: Input System 1.20.2 and EnhancedTouch are present. Independent six-finger ownership still needs the expanded Android acceptance run; physical touch acceptance remains blocked by B03.
- B10's missing camera features claim is no longer accurate. Core spring/breath/foot/lean/crouch/ADS/death/wall systems exist; run 268 verified foot contacts and ADS. The expanded live behaviour suite is still pending.
- A blank first screenshot in run 269 prevented the interactive bridge from running, despite a live Unity process and successful APK build/audit. The startup screenshot gate now retries slow frames, but still requires a valid post-gameplay screenshot to pass; this is not a waiver of render validation.
- The focused branch adds camera/touch telemetry, a stricter 60mm chest-follow requirement, lean/crouch tests, exact six-role ownership/release, per-control effective alpha, persistence/range round-trip and measured death-camera fall/detach assertions.


## 2026-12-27 — B08/B10 acceptance rerun

- Run 52091307855 reached Android 15 gameplay and validated startup rendering, chest camera telemetry, ADS FOV movement, breathing, movement and look. It failed before the touch-owner tests because the virtual touch harness sent a 4-byte `TouchPhase` enum to the 1-byte phase control.
- Fixed the harness encoding by queueing the phase as a byte. Await a fresh emulator run before closing B08 or B10. The failure did not establish a defect in player touch ownership.


## Active acceptance blockers — 2026-12-27

- HUD/six-finger gate: pending fresh Android emulator run after replacing the five-touch scenario with six simultaneous controls. Must verify all six owners, fire-drag aim, sprint and clean release, then editor adjustment/position/persistence and range round-trip.
- Camera gate: pending; previous emulator run stopped at horizontal-look restoration error (1.133 degrees against a 1.0-degree threshold), before touch tests. Do not treat camera as accepted and do not relax the threshold without diagnosing the source.
- CI SwiftShader performance is very low (about 1–2 FPS in the prior run); timing-sensitive input assertions must distinguish actual gameplay defects from emulator scheduling artifacts, with evidence.


- Acceptance script order corrected: HUD/six-finger and layout persistence now run before lean/crouch and camera-rig checks. The updated Android run is pending; this is not a pass.

## Active six-touch geometry check — 2026-12-27

- Source geometry review found Sprint/Joystick hitbox overlap in the previous 6-FINGER preset. Fixed by moving Sprint to normalized x=0.26 and updating automation coordinates. Awaiting fresh Android run 278; prior run 276 was superseded before the six-touch probe. No HUD pass claimed.


## B44 — Bodycam camera acceptance and human visual scale (active)

- Prior evidence: Android run 52096093370 launched the game but failed the old yaw test. It exposed that the camera consumed weapon aim inside the hip dead zone. v7 requires the weapon to lead and camera/body to follow only after the dead zone.
- The same run measured player and hostile renderer bounds at approximately 1.07 m while gameplay capsules were 1.80 m. This explains the undersized human appearance. The selected integration line normalizes both models to 1.80 m and validates bounds/ground alignment.
- New camera implementation and camera-only harness are committed but have not yet been compiled or run. Do not mark the camera or model scale verified until Android automation passes and the clean ARM64 release APK launches without a crash.
- HUD layout, six-finger touch, physical-phone comfort/performance and thermal behavior are intentionally deferred.


## B44 update — 2026-12-27 Android camera run 52136838104

- Unity produced the development APK (53,610,351 bytes) and clean ARM64 release APK (41,724,202 bytes); APK audit passed. Android 15 emulator installed/launched the development build and the startup render screenshot passed.
- First live camera acceptance assertion failed: actual BodyMount telemetry 1.416 m height / 0.0686 m forward versus 1.400 m / 0.100 m target.
- A more serious discrepancy: editor validation reported both visual models at 1.800 m, but live bridge measured player 1.9128 m and hostile 1.9005 m; hostile renderer feet were 0.240 m above its ground/root anchor. Must fix the runtime measurement/normalization after skinned animation and explicitly verify foot grounding.
- Live positive checks: chest mount exists, position follow error 0.00085 m, rotation error 0.168°, camera near clip 0.03 m, hip FOV 70°, lens is attached to CameraMotion, M4 muzzle and weapon-pivot sibling present, rendered startup frame healthy.
- The test terminated at initial calibration, so all later dynamic camera assertions remain unverified. APK artifact upload was skipped. Do not merge PR #20 or issue the APK as validated until a rerun passes.



## B45 — Latest build available, camera acceptance not yet passed

- Run `52136838104`: Unity build, clean ARM64 APK build, and APK content audit succeeded. Android 15 camera acceptance failed at the initial standing mount forward-offset assertion (measured 0.0686 m versus the then-tested 0.08–0.12 m band).
- Same runtime snapshot: player rendered height 1.9128 m and hostile 1.9005 m, above the 1.80 m ±0.05 m target; camera mount height 1.416 m, chest position follow error 0.00085 m, chest rotation error 0.168°, near clip 0.03 m. Later camera checks were not reached in this run.
- APK upload was skipped solely because workflow used `if: success()` after the camera test failure. Workflow now always uploads the already-built clean release APK; this is a test build for owner evaluation, not a fully camera-accepted release.


## B46 — Humanoid ragdoll runtime verification pending (2026-12-28)

- Root cause of the visible 10 cm collapse was found in `CombatTarget.ApplyDamage`: death explicitly changed the whole enemy root scale to Y=0.12. That assignment has been removed.
- A bone-based ragdoll implementation and runtime acceptance instrumentation are committed on `feature/phase1-player-core`. It builds physical bodies on humanoid torso/head/arms/legs/feet and activates them only when defeated.
- Blocker status: awaiting a Unity Android compile, emulator death test, and visual inspection. A successful compile alone will not close this item.


## B47 — First-person hand rig and HUD settings require Android acceptance (2026-12-28)

- Weapon-hand IK is now wired to the validated M4 `RightHandGrip` and `LeftHand_IK` sockets; the generated Animator Controller has IK Pass enabled. A smooth sprint-only low-ready weapon pose is implemented. Runtime hand-to-socket error and sprint pose telemetry are exposed.
- The HUD editor now has explicit mobile touch hit-testing for Save, Cancel and all three sliders, plus transactional persistence. A touch-driven Android acceptance script exercises the actual gear button, button drag, size, opacity, sensitivity, Save and Cancel.
- No source-level implementation is considered accepted until run `52236033121` builds and the Android emulator tests pass. Inspect the gameplay video for visible arm/weapon alignment and the new settings panel.


## B48 — Generated helmet proportions need correction (2026-12-28)

- The latest Field Operator preview artifact shows the olive combat helmet is visibly too large from front and rear views. The helmet is a separate bone-parented accessory in `tools/blender/process_field_operator.py`.
- Before accepting the character asset, reduce the helmet shell and impact-rim dimensions, regenerate the FBX, and inspect all turntable angles. The current Android build uses the current asset; this correction requires a subsequent asset/build pass.
