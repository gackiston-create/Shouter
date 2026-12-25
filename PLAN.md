# Shouter — Development Plan

## Product goal
Create a polished, Android-first tactical first-person shooter with a realistic bodycam presentation in Unity 6.3 LTS URP. The target world is a 1 km² outdoor urban-forest map with a dense city district, connected woodland, grounded lighting, photoreal PBR surfaces, a recognizable real-world M4A1 carbine, visible first-person arms/hands, and a rigged human opponent. Combat, responsive movement, believable weapon handling, readable camera effects, and stable mobile performance are core requirements; exploration markers are optional secondary content.

## Visual and world target (supersedes the former indoor-facility art direction)
- [ ] Replace the 28 m enclosed sci-fi corridor with an outdoor urban-forest combat environment.
- [ ] Establish a measured 1,000 m × 1,000 m world footprint. Use a streamed/LOD-aware layout so the full map does not require every prop to remain fully detailed at once.
- [ ] Build a readable playable combat district first: street and sidewalk, believable low-rise urban facades, courtyards, tree lines, dense forest pockets, undergrowth, rocks, debris, and natural transitions between city and woodland.
- [ ] Replace the primitive rifle with a properly authored PBR first-person weapon and add visible, animated first-person arms/hands.
- [ ] Resolve the invisible humanoid opponent using imported-mesh bounds, orientation, material, and renderer diagnostics; verify it in an actual gameplay screenshot.
- [ ] Rebuild the camera look around restrained fisheye/lens distortion, chromatic aberration, film grain, vignette, sensor noise, and realistic motion inertia. Keep the center of the image readable and avoid extreme bloom.
- [ ] Validate the outdoor scene on the Android emulator and measure real rendered frame timing; never infer 60 FPS from video metadata.

## Milestones
- [x] M0 — Repository audit, branch strategy, and toolchain review.
- [x] M1 — Establish the Unity project structure, Android build automation, and first-playable implementation baseline.
- [x] M2 — Compile and validate the shooter systems, generated scene, weapon, and humanoid encounter in Unity CI (run 51332024482).
- [ ] M3 — Produce and verify a debug APK containing the reviewed human character and a playable combat loop.
- [ ] M4 — Tune weapon mass/inertia, recoil transfer, irregular camera response, animation timing, touch controls, and mobile performance.
- [ ] M5 — Final acceptance: device smoke test, visual/animation review, combat loop verification, and install instructions.

## First playable acceptance criteria
- First-person 3D industrial environment with layered architectural detail, fog, practical lights, reflective materials, dust, and URP post-processing.
- Accelerated/decelerated movement, grounded CharacterController dimensions, sprint/crouch, camera bob/sway/roll, and FOV response.
- Responsive keyboard/mouse and persistent mobile touch movement/look controls.
- Bodycam HUD with circular REC indicator, camera/battery readout, reticle, task progress, and mobile controls.
- Responsive primary-fire and reload controls, magazine/reserve ammunition, hitscan collision, spread growth while moving, muzzle flash, transient impact feedback, and target health/defeat state.
- Weapon weight represented through damped positional/angular inertia and coupled camera recoil; recoil recovery is spring-driven with per-shot variation rather than a repeated canned shake.
- Non-graphic combat feedback only; no gruesome injury depiction. The CC0 human opponent and locomotion clips must be reviewed before acceptance.
- Optional scan-and-document loop may remain as secondary facility content.
- Android build workflow uploads an APK artifact.
- No placeholder TODOs in implemented gameplay paths.

## Technical decisions
- Unity 6.3 LTS, URP, Android-first.
- Built-in CharacterController for predictable mobile movement.
- Runtime-generated environment and targets to keep the initial repository asset-light.
- Legacy input enabled for broad compatibility; touch input is handled directly.
- GitHub Actions + GameCI v6 for reproducible CI builds. On the tested v6 path, Unity Personal authenticated and created an entitlement license using UNITY_EMAIL + UNITY_PASSWORD without a UNITY_LICENSE secret. The older v4 workflow failed at activation with no ULF/serial.

## CI licensing/build investigation (2026-12-22)
- [x] Tested the supplied minimal GameCI v6 workflow on isolated branch `ci/test-email-password-only-v6` with only `UNITY_EMAIL` and `UNITY_PASSWORD`.
- [x] Unity Personal account login and entitlement activation succeeded without a `UNITY_LICENSE` secret.
- [x] Confirmed the minimal YAML is insufficient for this repository: generic build fails with `Cannot build untitled scene` because Shouter generates its first scene through a custom editor build method.
- [x] Configured the Android workflow to call `Shouter.Editor.ShouterBuild.BuildAndroid`, export an APK, and upload it as an artifact.
- [x] Investigated three custom-method builds (runs `51131503227`, `51136015149`, `51137803511`): setup and checkout completed, but each remains in `Build with Unity`; upload is pending and all three runs have zero artifacts. GitHub's job-log endpoint returns `BlobNotFound` while these runs remain open.
- [x] Main workflow has a 60-minute job timeout, but GitHub still reports the job as active after that window. The isolated experiment workflow has no explicit timeout. This is consistent with a stuck Unity Builder/runner process; the exact internal cause cannot be proven without the editor log.
- [x] Updated the project editor pin from Unity `6000.3.0f1` with a zero revision placeholder to the official patched Unity 6.3 LTS release `6000.3.31f1` (revision `52445af23368`). Unity identifies this as the fixed 6.3 LTS version for its Android JDK security advisory.
- [x] Checked the run triggered by this version update (`51137803511`): it reached the same Unity Builder hang, so the editor patch alone did not resolve the CI stall.
- [ ] Diagnose the Unity Builder hang using an accessible Editor.log or runner logs; current GitHub log downloads return `BlobNotFound` and the available GitHub connector has no workflow-cancel action.
- [ ] Produce and verify the uploaded APK artifact. Do not mark M2/M3 complete until a successful build and artifact are confirmed.

## Current validation status
- Repository and branch inventory inspected; gameplay work remains on `gameplay/bodycam-quality-slice`, while `main` is still only the toolchain baseline.
- Unity Editor is not installed in the assistant's local execution environment; the project is built remotely in GitHub Actions with Unity 6.3.31f1 and Android Build Support.
- Unity Personal entitlement activation through `UNITY_EMAIL` + `UNITY_PASSWORD` without a `UNITY_LICENSE` secret is validated on GameCI v6.
- Latest combat-lane repair built successfully in Android workflow run `51332024482` (commit `6cce2b0a`); Unity scene generation and validation passed, including `SHOUTER_COMBAT_LINE_OF_SIGHT_VALIDATED`, six scan markers, URP, humanoid import, seven locomotion/stance clips, camera, HUD, weapon, and PlayerVitals.
- Latest CI APK using Unity 6.3 NamedBuildTarget APIs and Medium stripping: 21,801,914 bytes; SHA-256 `7e963a632bef9496d5c5f745ae89c0d0a559f8c0619af5d106f059d42bf6c21a`; ZIP integrity passed. Unity BuildPlayer reported Succeeded, 0 errors, and 0 build warnings; obsolete-API compiler warnings are gone.
- High stripping produced a 21,184,162-byte APK, about 618 KB smaller than Medium. Medium remains selected until runtime validation confirms High stripping is safe; the current package is about 21.8 MB.
- Physical-device installation, actual rendered gameplay, touch behavior, audio, combat behavior, and sustained frame-rate remain unverified. Do not mark final acceptance or deliver a user-facing build until those checks are completed.
- The APK is not delivered in this repair pass, in accordance with the user's instruction to withhold it until the game is fixed.
 
## Secret exposure audit (2026-12-22)
- [x] Inspected the current tracked file trees across all 8 repository branches; no high-confidence credential patterns, private-key blocks, credential-bearing URLs, or plaintext credential assignments were found.
- [x] Inspected the reachable commit diffs across all listed branch histories; no high-confidence GitHub/AWS/Google/Slack/JWT tokens, private keys, or hardcoded password/token assignments were detected.
- [x] Inspected the three completed Unity-related GitHub Actions job logs available to the connector; no matching credential patterns were detected. GitHub's log output masked the workflow's `UNITY_EMAIL`, `UNITY_PASSWORD`, and built-in `GITHUB_TOKEN` values.
- [x] Inspected PR #4 metadata and discussion; no credential patterns or secret literals were found.
- [x] Confirmed the Unity license entitlement generated in the runner was not present in the tracked repository trees or artifacts returned for the checked build runs.
- [ ] GitHub Secret Scanning alert state could not be read through the available GitHub connector (the endpoint is not exposed); repository secret values are intentionally unreadable. The audit therefore establishes no evidence of exposure in accessible repository content/logs, not a guarantee about inaccessible settings or active-run logs.
- [ ] The three still-running Unity jobs have unavailable log archives (`BlobNotFound`); inspect their logs if GitHub makes them available after completion. No evidence of a leak has been found so far, so no credential rotation or history rewrite was performed.


## Bodycam quality pass (2026-12-22)
- [x] Created isolated branch `gameplay/bodycam-quality-slice` from the latest development branch; the earlier branch and PR remain untouched.
- [x] Reworked first-person locomotion with acceleration/deceleration, walk/sprint/crouch speeds, smooth crouch height, grounded capsule dimensions, and persistent touch movement input. The prior mobile implementation cleared movement input every frame; this was corrected.
- [x] Added restrained bodycam camera response: gait bob, lateral sway/roll, subtle sensor movement, and sprint FOV shift. Camera pitch is preserved independently to avoid cumulative roll drift.
- [x] Added a detailed recording HUD with circular REC indicator, camera and battery readouts, reticle focus state, task progress, movement state, and touch controls.
- [x] Expanded the procedural facility with layered structural detail, ceiling practicals, reflective floor treatment, service trays, marker halos, dust particles, fog, and URP bloom/vignette/grain/color/chromatic treatment.
- [x] Fixed scene regeneration: every CI build now regenerates the scene, instead of silently reusing an old saved scene after gameplay changes.
- [x] Added scene validation for player, camera, HUD, and six markers; added persistence for generated materials and VolumeProfile assets.
- [x] Added Unity Editor log capture, reduced import worker counts, and per-branch build concurrency to the Android workflow. These diagnostics are intended to identify the previously stuck Unity Builder step.
- [x] Updated README controls and corrected its GameCI v6 Personal activation note.
- [x] Tested a CC0 rigged human download source in Blender; its download endpoint explicitly rejected bulk downloads and returned a block page instead of a model. No restriction was bypassed and the invalid file was not used.
- [x] Switched to an open-source, reproducible MakeHuman CC0 character-generation pipeline (MIT generator code pinned to commit `3d78dcad462feeeb64db7fe667a7c34105a10a45`). The selected adult field-operator preset exports only idle/walk/run/backward/strafe/crouch clips; combat clips and props are excluded.
- [x] Added Blender processing to add a rounded checkerboard privacy mask bound to the head bone and export a Unity-ready FBX. The mask texture is packed for FBX compatibility.
- [x] Added a Unity Humanoid FBX postprocessor that enables looping only for safe locomotion/stance clips.
- [x] Added an animator-driven patrol component for a non-combat field operator; it remains unattached until the FBX is reviewed and imported successfully.
- [x] Generated the first CC0 character GLB successfully: 40,612 triangles, 1.778 m source height, 65-bone game rig, 4.82 MB GLB, and seven selected locomotion/stance clips.
- [x] First Blender processing attempt exposed an axis assumption error (the imported character's rig basis did not match the assumed Blender Z-up orientation). The script now derives up/front/right from the source rig basis before placing the head-bound mosaic; no incorrect FBX was accepted.
- [ ] Inspect generated character preview, rig, retained clips, and FBX import in Unity before adding it to the scene.
- [x] Unity compile validation isolated the earlier stall: the project had not enabled the built-in Animation module, so `Animator` could not resolve. Enabled `com.unity.modules.animation` plus the required IMGUI and ParticleSystem modules used by the new HUD and dust system.
- [x] Changed GameCI's `manualExit` to false for both validation and Android workflows. The custom methods still exit explicitly on success/failure, while Unity's batchmode `-quit` now prevents an indefinite wait if a compile error prevents the method from running.
- [ ] Re-run Unity compile and scene validation to confirm the module fix and catch any remaining compiler issues.
- [ ] Unity compile and Android build validation; the latest branch run must finish and produce logs/APK before claiming success.
- [ ] Device testing and visual/animation acceptance remain pending. Do not call the first APK complete if character quality, movement, UI, or stability fail inspection.
- [x] Android run 51332024482 completed and produced a verified APK artifact; the Unity Editor log file was not uploaded because the workflow path did not find it, but the complete Actions job log contains the scene/build validation markers.
- [x] Added a Humanoid import postprocessor and AnimatorController/patrol setup code, including URP material conversion; final scene hookup remains gated on a reviewed FBX.

## Build iteration speed
- [x] Added a GitHub Actions cache for the pinned MakeHuman CC0 source data and generated asset bundle, keyed by the character-generator commit and asset setup scripts.
- [x] Seeded the cache successfully in run 51335348846; the first run used the cache-miss path and saved the asset bundle at job completion.
- [ ] Confirm a cache hit and reduced setup time on the next clean workflow run.

## Human character asset provenance
- Character generation source: `gustavtk/3d-gen-TU`, MIT code at pinned commit `3d78dcad462feeeb64db7fe667a7c34105a10a45`; MakeHuman character data is CC0 1.0. The full-body front preview was inspected with the pixelated visor visible, and Unity successfully imported the Humanoid Avatar plus seven locomotion/stance clips. In-game animation and visual quality still require device/play-mode review.
- Blender 5.2.5 is available through the repository's verified cached setup action. It is used to apply the privacy mask and export FBX.


## Tactical shooter pivot and weapon handling (2026-12-22)
- [x] Replaced the exploration-only product definition with a tactical first-person shooter goal; shooting and combat are first-class acceptance criteria.
- [x] Added a procedural rifle viewmodel with separate receiver, handguard, barrel, stock, grip, magazine, optic and muzzle components.
- [x] Added magazine/reserve ammunition, primary fire, reload timing, movement-sensitive spread, hitscan collision, muzzle light, transient tracer and non-graphic impact response.
- [x] Added mass-scaled spring/damper weapon translation and rotation; mouse/touch look motion feeds weapon inertia.
- [x] Added coupled camera recoil with per-shot pitch/yaw/roll variation and damped recovery; bodycam motion now layers this with movement response and low-amplitude non-repeating noise.
- [x] Added a target health/defeat component with restrained hit flash and non-graphic incapacitation state.
- [x] Added mobile FIRE/RELOAD controls and an ammunition readout; desktop controls are LMB to fire and R to reload.
- [x] Wired the generated CC0 Humanoid opponent into scene generation when its reviewed FBX is present.
- [x] Integrated the pinned CC0 character generation and Blender FBX export directly into the Android workflow, ensuring the humanoid is imported before Unity scene generation rather than relying on a cross-workflow artifact handoff.
- [x] Re-ran character generation and Blender FBX export successfully in run 51332024482.
- [x] Unity compile/scene validation of the combat code passed in run 51332024482; the opening sightline hit the Field Operator and the Android package was produced.
- [ ] Do not claim actual gunplay or device behavior verified until runtime checks pass.
- [x] Inspected the generated full-body character preview and confirmed successful Unity Humanoid import with seven locomotion/stance clips.
- [ ] Review the character in actual gameplay; the review render is a static rest pose, not an animation test.
- [ ] Tune recoil/handling by hands-on playtest; the current spring parameters are an initial physics-based implementation, not a final realism claim.


## CI entitlement contention and character review (2026-12-22)
- [x] Confirmed the Unity CI failures were caused by Unity Personal reporting zero free entitlement groups while multiple stale Unity build runs were active in the same repository; this was a licensing-seat contention issue, not yet evidence of a C# compile failure.
- [x] Added a pre-build cleanup step that cancels stale Unity build/validation runs and waits for the Personal entitlement to be released.
- [x] Serialized Android and manual validation workflows under one repository-wide Unity Personal concurrency group; automatic parallel validation was disabled to avoid competing with the APK build.
- [x] Successfully generated the CC0 field-operator FBX (about 8.1 MB) with a 66-bone rig, seven locomotion/stance clips, and a head-bone-bound pixelated privacy mask.
- [ ] Improve the character review camera framing: the current preview crops the lower body, so it is not sufficient for full-body visual acceptance.
- [ ] Re-run the serialized Android pipeline and confirm Unity licensing, C# compilation, scene validation, and APK upload.


## Preview review correction (2026-12-22)
- [x] Downloaded and inspected the generated character review image instead of accepting it from a successful Blender exit code alone.
- [x] Rejected the first preview: the camera's global-Y up hint produced an overhead/rolled composition that did not show a usable full-body front view. The model/FBX is not visually accepted yet.
- [x] Updated the preview camera to use the humanoid rig's own right/up/forward basis and added those axes to the Blender report for diagnosis.
- [ ] Rebuild the character preview and verify a clear, upright, full-body front view with the pixelated visor visible.
- [ ] Inspect Unity Humanoid import and actual in-scene animation before accepting the opponent model.
- [ ] The currently running Android build (run 51148900858) has reached Unity's build step but has not yet produced diagnostics or an APK artifact. A follow-up run for the preview-camera correction is queued by the repository's serialized Unity workflow.


## APK delivery checkpoint (2026-12-22, run 51156595304)
- [x] Unity 6.3.31f1 Android build completed successfully on GitHub Actions.
- [x] Unity generated and validated the first playable scene: `SHOUTER_SCENE_VALIDATED markers=6 camera=Bodycam Camera`.
- [x] Unity build method verified the APK output: `SHOUTER_APK_VERIFIED path=/github/workspace/build/Shouter.apk bytes=21569340`.
- [x] GitHub Actions reported `Build succeeded` and uploaded artifact `Shouter-Android-APK` (artifact ID `17595510362`).
- [x] Downloaded the artifact and verified that it contains `Shouter.apk` (21,569,340 bytes; SHA-256 `1bd9aa68460cc7ae56852ae18fb05191a68e8ba31f8e0a798f796b441678a629`).
- [ ] APK has not yet been installed/launched on a physical Android device; build success is not a device-playtest claim.
- [ ] Character review remains blocked: the generated preview PNG is a blank dark frame despite the FBX report showing 66 bones and seven locomotion/stance clips. Do not accept the character's visual quality until the preview/Unity import is corrected and reviewed.
- [ ] Gunplay, touch controls, movement feel, visual quality, and frame-rate still require hands-on device acceptance. Current implementation is an initial playable candidate, not a Bodycam-quality result.
- [ ] The diagnostics upload step warned that `unity-editor.log` was not found at the workspace root; retrieve/fix the actual Unity log path in the next iteration.
- [ ] Continue from this APK: install/runtime smoke test, correct character preview/import, and improve the weapon/animation/camera response based on actual playtesting.


## User-reported Android visual regression and correction (2026-12-23)
- [x] Reviewed the user's Android screenshot: the 3D world rendered solid magenta while the recording HUD remained visible; the right-side touch controls were visibly compressed and clipped against the bottom edge.
- [x] Identified the magenta frame as a render-pipeline shader compatibility failure, not a HUD color issue. Added active-render-pipeline shader selection and support checks in the follow-up gameplay commits; this still requires a successful Android build and device verification.
- [x] Found a project configuration gap during the audit: URP 17.3.0 was installed, but the repository contained no serialized URP pipeline/renderer assets or Graphics settings assignment. The editor build now creates a persistent Universal Renderer + URP asset and assigns it to both the default Graphics pipeline and active Quality override before generating materials; it fails validation if URP is not active.

- [x] Redesigned the mobile touch layout for a two-thumb arrangement with larger action targets, separated secondary actions, and safe-area margins.
- [x] Fixed a concrete safe-area sizing defect in `BodycamHUD.DrawTouchButtons`: the group height previously reserved two secondary-button rows even though the FIRE button was taller, allowing it to extend below the safe area. The group now reserves `secondaryH + gap + fireH`.
- [x] Added explicit Always Included references for the URP Lit, Simple Lit, Unlit, and Particles/Unlit shaders used through runtime `Shader.Find`; Unity's documented build behavior strips shaders referenced only by name, which can produce magenta materials.
- [x] Android build log confirms URP is active with UniversalRenderer and explicitly includes all four runtime shaders (Lit, Simple Lit, Unlit, Particles/Unlit); generated scene validation passed with six markers.
- [x] Built and downloaded the updated ARM64 Android APK from workflow run 51188583567. APK is 21,749,386 bytes; ZIP integrity passed; SHA-256 `78afa73fcad524b47fabff657d85060d703e5c802c66cc652a4a66551feac6ba`.
- [ ] Install and launch this APK on a physical Android device to verify the magenta screen is gone and the new HUD fits the screen. The current build is successful, but no device runtime test has been performed.
- [ ] Verify the complete mobile HUD on the user's landscape aspect ratio: all four actions fully visible, non-overlapping, comfortably touchable, and inside the safe area.
- [x] Researched Android touch-target guidance and mobile-FPS HUD patterns: interactive targets should be at least 48dp with 8dp+ separation; movement stays in the lower-left thumb zone and primary fire is the dominant right-side action. The Activision Call of Duty: Mobile controls guide also documents customizable button size, opacity, and fixed fire/joystick placement.
- [x] Changed HUD scaling to account for physical screen density as well as resolution, and increased control spacing to 16 scaled pixels so high-DPI phones do not inherit undersized touch targets. Secondary action height is 80 scaled pixels; density scaling now reaches 2.4x on high-density phones and is capped by available landscape height so the 48dp target is preserved where the physical screen can accommodate it.
- [x] Replaced the default square Unity button skin with a custom rounded, nine-slice-friendly HUD texture so the action cluster has a deliberate visual hierarchy instead of stock rectangular controls.
- [x] Reworked the primary mobile action into a large circular FIRE control with a separate circular RELOAD control, while keeping Sprint/Crouch in a secondary column. Hit testing uses the same computed rectangles as the visible controls.
- [x] Moved the mobile ammunition readout to the top-center information lane so it stays clear of the thumb controls even on compact landscape screens.
- [x] Fixed touch ownership: the look-input bridge now excludes the exact HUD button hit rectangles instead of reserving only a small lower-right corner, preventing Sprint/Crouch/Reload presses from also rotating the camera.

- [x] Diagnosed the blank character review render: the Blender camera basis used a reflected (-forward) axis, producing a matrix with determinant -1 rather than a valid camera rotation. Corrected camera +Z to use the rig's +forward axis, widened framing, and added a luminance-variance check that fails the workflow if the preview is effectively blank. The pixel scan uses Blender's bulk `foreach_get` path to avoid millions of slow per-pixel RNA reads. Added a 10-minute cap to the Blender preview/export step; moved the workflow concurrency group to v2 so the optimized retry can start and cancel the stuck prior render instead of waiting behind it.
- [x] Changed the character review render to a full-body rest pose with a wider camera frame; the FBX export restores the Idle action afterward. The visor remains bone-parented throughout.
- [x] Verified the regenerated character preview is upright, front-facing, full-body, and the pixelated visor is visible; FBX height is normalized to 1.778 m. The preview is a rest-pose review image, not a gameplay animation acceptance test. The latest preview still rendered the operator horizontally from an overhead angle; preview orientation is now derived from the imported head-bone axis rather than assuming GLB up/forward metadata. The first corrected-axis run exposed that the source mesh is 2.82 units tall; the exporter now normalizes FBX global scale to a 1.778 m character height instead of rejecting the valid source scale. A subsequent preview is now upright and fully visible, but it shows the character's back; the preview/visor direction has been reversed and framing tightened for a front-facing acceptance image. The next render reached the contrast guard at 0.02083 (not a blank image, but too dark under the old 0.025 cutoff); preview lighting/exposure are stronger and the guard now rejects near-uniform output below 0.012.
- [ ] Verify gameplay geometry, lighting, character visibility, and touch interaction before producing another user-facing APK.
- [x] Delivered a new APK candidate after the shader fix and latest mobile HUD pass; CI and archive integrity passed. Physical-device launch, pink-screen disappearance, touch comfort, and frame-rate acceptance remain open and must be checked on the user's Android device.
- [x] Latest HUD pass (commit aba36949): base UI scale now follows the landscape short edge and physical DPI; the right-thumb cluster is rebalanced with a dominant fire target, reload above it, and separated sprint/crouch controls inside the safe area. A fresh Android build is required before delivering this HUD revision.

- [x] Latest HUD-redesign build 51191730664 completed successfully (commit aba36949). Unity confirms URP + UniversalRenderer, four runtime shaders are included, and scene validation passes with six markers and Bodycam Camera.
- [x] Latest APK downloaded and verified: 21,749,154 bytes; ZIP integrity passed; SHA-256 `f532ea458cbf581dad960aef55f95171a1d54f3894710d7029fc5cc7ff2935d7`.
- [ ] Run the latest APK on a physical Android device; no device/emulator runtime session is available in this environment, so visual and touch behavior are not yet independently verified.

## Android package-size reduction pass (2026-12-23)
- [x] Audited the Android build path and confirmed ARM64-only output, engine-code stripping, and IL2CPP are already enabled; the previous verified APK was about 21.75 MB, not 70 MB. APK size and installed size are different measurements.
- [x] Raised Android managed-code stripping from Medium to High to remove managed engine/package code not reachable from the player.
- [ ] Wait for the new Unity Android CI build and verify that High stripping does not break runtime-required systems.
- [ ] Compare the new APK byte size against the previous 21,749,154-byte build and inspect the archive contents before claiming a size improvement.
- [ ] Do not trade away gameplay systems, opponent assets, audio, or touch controls solely to hit an arbitrary package-size target.
- [ ] Physical-device gameplay and visual acceptance remain outstanding; a smaller APK alone does not make the game acceptable.

## Android runtime verification (2026-12-23)
- [x] Added a repeatable API 35 Android emulator smoke test using a dual-architecture ARM64 + x86_64 APK on an x86_64 Google APIs image.
- [x] Added screenshot checks that reject a mostly-magenta render or a nearly uniform/blank frame.
- [x] Added runtime log markers for hostile engagement/fire, player damage, target hits/defeat, and reload completion so the smoke test verifies the combat loop, not just startup.
- [x] Corrected the automated reload tap to the actual on-screen button center and clear stale emulator logcat before launch.
- [x] Added the first-launch Android immersive-mode confirmation dismissal; the prior test captured the OS tutorial instead of the game.
- [x] First emulator attempt exposed a runner filesystem permission issue before emulator boot (`EACCES` creating `/home/runner/.android/avd`); the Unity build itself completed successfully with zero compiler errors and warnings.
- [x] Added explicit ownership repair for the Android SDK's AVD directory before emulator startup.
- [x] Emulator now boots, installs the dual-architecture APK, and captures valid non-magenta screenshots. The first combat smoke attempt was blocked by Android 15's one-time immersive-mode onboarding dialog, which covered the game and intercepted all test input.
- [x] Added the Android 15 'Got it' prompt dismissal and a bright-overlay detector. The first tap coordinate was taken from the scaled chat preview rather than the original 2340x1080 pixels; image analysis identified the actual button center at (1693, 520), now used by the smoke test.
- [ ] Re-run the emulator test and inspect actual gameplay screenshots/logcat.
- [ ] Physical-device visual, touch, audio, and sustained-performance acceptance remain required.

## Combat and mobile-input repair pass (2026-12-23)
- [x] Corrected the mobile HUD hit-test geometry: touch ownership now uses the exact same DPI scale, safe-area margins, and button rectangles as the visible HUD. The previous code used different dimensions and scaling, so pressing action buttons could also be interpreted as camera-look input.
- [x] Added lightweight procedural rifle-report and magazine-handling audio clips at runtime; no large sound library is bundled.
- [x] Converted the generated field operator from a passive patrol into a hostile encounter: it detects the player, approaches to engagement distance, fires line-of-sight hitscan attacks, and uses spatial shot audio and short-lived tracers.
- [x] Added player health state and a live health readout to the bodycam HUD.
- [x] Added scene validation requiring the player health component.
- [x] Removed a combat obstruction discovered during raycast review: the six survey markers had solid colliders directly between the player and opponent. They are now trigger-only, and the scan focus ray explicitly includes triggers, so they remain scannable without blocking bullets or enemy line of sight.
- [x] Found and removed a second line-of-sight failure: central concrete piers sat directly between the opening player spawn and opponent. Repositioned structural piers to the side lanes and added an editor validation that requires the player's opening ray to hit the opponent rather than an obstruction.
- [x] Root cause identified from run 51299699153: the imported humanoid had no gameplay collider at all, so raycasts returned no hit. Added a dedicated capsule trigger hitbox and changed combat raycasts to include it; scene validation now explicitly checks for the hitbox and tests the opening sightline against it.
- [x] Re-reviewed the complete opening ray path and found the six scan markers included trigger colliders, so the center-column marker could intercept combat rays even after the humanoid hitbox fix. Moved the two center-column markers off the firing lane while preserving all six scan targets.
- [x] Re-ran Unity/Android build in run 51332024482; the opening combat sightline validation passed, all six markers remained present, and Android BuildPlayer completed with zero errors and zero build warnings.
- [ ] Run the new API 35 Android emulator smoke test to verify launch/rendering, hostile engagement/fire, player damage, firing damage, target defeat, reload, movement/look input, and crash-free runtime. The test APK now includes ARM64 and x86_64 native binaries so the x86_64 emulator can execute the same build.
- [ ] Verify sound, touch comfort, and sustained frame-rate on a physical Android device before final acceptance.
- [x] Rebuilt the rifle viewmodel from a mix of rounded primitives and layered weapon details (barrel, muzzle brake, optic lens, rail teeth, vents, charging handle, bolt cover, and grip) instead of relying only on rectangular blocks.
- [x] Unity 6.3.31f1 Android build completed successfully on run 51294434697 (commit 05b5cafd): zero compiler/build errors and zero warnings; URP + UniversalRenderer active; all four runtime shaders included; humanoid opponent and seven locomotion/stance clips imported; generated scene validation passed with six scan markers, Bodycam Camera, weapon, HUD, and PlayerVitals.
- [x] Downloaded the resulting APK artifact internally and verified ZIP integrity. APK size: 21,184,254 bytes; SHA-256: `47d33f3f3e031b29a4169bb5932dbaeb1294329ceb7722adf0a14866fbdf5ce1`. This is a build/package verification only, not a physical-device playtest.
- [ ] Verify on a physical Android device that HUD taps no longer rotate the camera, weapon/reload audio is audible, the opponent pursues and damages the player, and player health updates.
- [ ] Inspect the actual in-game scene and character animation before accepting visual quality. CI success alone is not device or visual acceptance.


## Shared mobile-agent infrastructure (2026-12-23)
- [x] Added a repository-owned composite action at `.github/actions/setup-mobile-agent` for pinned Appium MCP 3.4.1.
- [x] Added a branch/workflow-independent npm cache key so future jobs can restore the downloaded package instead of reinstalling it each time.
- [x] Added root `.mcp.json` registration for the Appium MCP agent-focused profile, plus a toolchain guide and pinned version manifest.
- [x] Kept the toolchain opt-in: the Android workflow exposes a manual boolean and invokes the shared action only when enabled.
- [x] Reused the existing KVM Android emulator rather than starting a nested Docker-Android emulator in each CI job.
- [x] Validated the composite action in GitHub Actions on both the gameplay branch and default branch (runs 51353844974 and 51354135317). A second default-branch run (51354313587) logged an explicit cache hit for `shouter-appium-mcp-Linux-X64-3.4.1-node24-v1` and passed.
- [x] Added a development-only Unity TCP bridge with state snapshots and move/look/fire/reload commands; the Android workflow includes it only when the mobile-agent input is enabled.
- [x] Added a host-side Python combat exercise and wired it to ADB reverse for opt-in runs.
- [ ] Validate the Unity bridge end-to-end in a development APK; the current standard build lane does not compile this bridge unless explicitly enabled.
- [x] Added the shared action, MCP config, version pin, and lightweight validation workflow directly to `main` (default-branch commit `b83512d680bb63d1f4a81b1b4294dcd6b0b9bd24`); the default-branch cache was seeded and a later run confirmed reuse.

## Interactive Android playtest and capture (2026-12-23)
- [x] Confirmed Android APK build, emulator installation, app launch, and non-magenta rendered gameplay screenshot on run 51362842815.
- [x] Located a deterministic automation-build risk: bridge inclusion depended on an environment variable read inside the Unity editor build method. Replaced that implicit dependency with an explicit `BuildAndroidAutomation` entry point that always attaches the bridge and requests a Development Build.
- [x] Added bridge startup retries and failure-time Android diagnostics (logcat, activity state, ADB forwarding table, and process ID).
- [ ] Verify the new build log contains `SHOUTER_AUTOMATION_BRIDGE_INCLUDED` and `SHOUTER_AUTOMATION_BRIDGE_READY`.
- [ ] Verify interactive movement, camera look, firing with enemy damage, and reload through the host-to-emulator TCP bridge.
- [ ] Record and inspect an actual Android emulator gameplay video showing the interactive test; upload the MP4 as CI evidence.
- [ ] Do not report interactive playability until all bridge actions produce verified state changes and the recording is reviewed.


## Gameplay-first visual correction (2026-12-23)
- [x] Reconfirmed the latest Android emulator capture is a real runtime capture, not a mockup. It still shows a severely overexposed scene and the human opponent is not visually identifiable.
- [x] Rejected the 1280x720 gameplay recording as an acceptance artifact: ffprobe reports 34 frames over 16.21 seconds (about 2.1 FPS), not 60 FPS. No frame duplication or re-encoding will be used to fake the target.
- [x] Changed the next iteration's priority from toolchain/automation work to visible in-game results.
- [x] Reduced excessive scene lighting and bloom: directional light 22→0.85, point lights 560→32, guide lights 32→4, marker lights 18→2.5, bloom 0.38→0.12, and reduced LED emission. This is a visual correction to be verified in the next Android capture, not yet accepted as successful.
- [ ] Verify the new rendered scene and confirm the opponent is clearly visible at runtime; if not, fix the FBX transform/import or spawn placement based on evidence.
- [ ] Replace the blocky weapon viewmodel with a detailed model and add visible first-person arms.
- [x] Add generated tiling albedo and tangent-space normal textures to concrete, painted wall, trim and steel materials; verify the runtime result in the next Android capture before acceptance.
- [ ] Achieve and verify genuine near-60-FPS gameplay capture; current capture is approximately 2.1 FPS and is rejected.
- [ ] Re-run the interactive combat test after each visual change and inspect the resulting screenshot/video before accepting it.

- [ ] Replace the primitive rifle viewmodel and add visible first-person arms; current viewmodel is still assembled from primitive shapes and is not accepted as final quality.


## Outdoor urban-forest conversion (2026-12-23)
- [x] Replaced the runtime scene entry point so the former enclosed sci-fi corridor is no longer generated.
- [x] Added a measured 1,000 m × 1,000 m ground footprint and a central asphalt avenue with sidewalks, worn markings, and roadside details.
- [x] Added a low-rise urban district with street-facing apartment windows, balconies, shopfronts, drain pipes, and varied building heights.
- [x] Added two forest belts with varied tree crowns, understory shrubs, roadside grass, and rubble to blend woodland into the city.
- [x] Rebalanced outdoor ambient light, warm directional sunlight, atmospheric fog, and a restrained bodycam lens profile with vignette, grain, chromatic aberration, and mild lens distortion.
- [x] Extended the camera far clip for the outdoor map and replaced floating cyan scan spheres with grounded field-evidence objects.
- [ ] Run Unity Android build and inspect the new outdoor scene screenshot; the source changes are not visually accepted until the render is reviewed.
- [ ] Confirm the generated humanoid opponent is visible and correctly scaled in the outdoor scene.
- [ ] Replace the block-built viewmodel with a properly sourced, PBR-textured M4A1 asset and add visible first-person arms/hands. A real firearm model must be recognizable and correctly credited/licensed; no fictional weapon design.
- [ ] Validate outdoor mobile performance and real frame timing. The previous emulator recording averaged about 3.6 FPS, so it is not acceptable as a performance result.

- [x] Added a CI conversion path for Stein Games' real M4A1 model from the Free Classic Weapons Pack (CC0 1.0), including PBR textures and source credit.
- [x] Updated the first-person weapon controller to load the imported M4A1 model when the FBX is available; the procedural M4A1 geometry remains only as a build fallback.
- [ ] Verify the imported model's axis, scale, texture fidelity, and framing in an actual Android screenshot before accepting the weapon.

- [x] First Android runtime review confirmed the outdoor scene and imported M4A1 load, but exposed a black sky, insufficient visible street vegetation, and an incorrectly oriented/bright weapon.
- [x] Corrected the camera to render a persisted procedural skybox, added street-side trees, aligned the M4A1 with the camera axis, and applied a dark anodized finish.
- [ ] Rebuild and compare a new Android capture; confirm the sky, trees, and M4A1 framing/materials visually.
- [ ] Add and verify a believable first-person arms/hands model; the current capture still has no visible arms.
- [ ] Resolve the enemy visibility problem; a clearly recognizable human opponent is not yet verified in the runtime capture.


## User reference and weapon-source compliance (2026-12-24)
- [x] Reviewed the two user-provided visual references: overcast urban street with mature trees and dense shrubs; dark forest floor with leaf litter, exposed roots, and limited bodycam visibility.
- [x] Confirmed the intended world footprint remains exactly 1,000 m × 1,000 m; preserve a continuous transition between the urban district and woodland rather than separate maps.
- [ ] Replace the current Stein Games CC0 M4A1 with the user's exact requested Sketchfab asset: https://sketchfab.com/3d-models/fn-m4a1-carbine-93a8617059be4a368377453bea900a7e . Do not import, redistribute, or ship this asset until its model-specific license and all attribution/usage conditions are directly verified.
- [ ] Capture the Sketchfab model's exact license, creator attribution, and download terms in an asset notice inside the repository before integration. A generic Sketchfab site license or another M4A1 model's CC0 license is not evidence for this model.
- [ ] If the model-specific license is not visible or does not permit the intended game distribution, request the license details from the user or obtain written permission; do not silently substitute another model.
- [ ] Review the latest Android run (51431296044) and inspect its emulator screenshots before accepting the procedural outdoor world, skybox, or M4A1 presentation.
- [ ] Replace placeholder spherical/capsule foliage with licensed, realistic tree, shrub, ground-cover, and terrain assets; retain mobile LOD/instancing constraints and validate the close-range view against the supplied references.
- [ ] Add and verify first-person arms/hands that correctly support the selected rifle; do not claim the first-person weapon presentation is complete while arms are absent.

## Weapon and character model quality pass (2026-12-24)
- [x] Created isolated branch `gameplay/bodycam-model-quality` from the current bodycam gameplay branch; existing development branches remain untouched.
- [x] Audited the active Android pipeline: it generates a rigged MakeHuman CC0 field operator, processes the character in Blender, converts the CC0 M4A1 source model to FBX, imports both into Unity, builds an APK, and runs an Android emulator smoke test.
- [x] Found and corrected a visual regression in the imported M4A1 path: Unity previously replaced every imported material slot with one flat black material, discarding the source model's PBR surface appearance. The viewmodel now retains each source material slot and transfers base color, base/normal/metallic/occlusion textures, metallic and smoothness into URP Lit materials.
- [ ] Verify the preserved M4A1 materials in the generated Android build and inspect the character preview/rig/animation output.
- [ ] Improve the weapon's independently animated magazine, bolt and trigger; current firing/reload gameplay timing is not proof of moving-part animation.
- [ ] Confirm the generated character meets the 1.80 m target, has the required tactical clothing/vest/gloves/helmet, four LOD levels, and usable first-person arms; the current pipeline's successful FBX export alone does not establish these acceptance checks.
- [ ] Review emulator screenshots and smoke-test logs before accepting either model.


## Follow-up model normalization pass (2026-12-24)
- [x] Corrected the Blender character export normalization target from 1.778 m to the 1.80 m specification.
- [x] Corrected the review report to record the selected Idle action instead of incorrectly labeling the preview as REST_POSE.
- [ ] Re-run the Android workflow for commit c5c57f2462a1dd36e099b84adebae80ce4333e88 and inspect the fresh Blender preview, FBX report, Unity import, and emulator evidence.
- [ ] The GitHub Actions connector returned no workflow runs for the new commit (push, pull_request, or workflow_dispatch lookup); the source change is committed but runtime verification is still blocked.
- [ ] Character LODs, dedicated first-person arms, and weapon moving-part animation remain unimplemented/unverified; the helmet and glove additions are basic attached geometry, not final photorealistic equipment.


## User-provided M4 Carbine asset review (2026-12-25)
- [x] Received and inspected `M4_Carbine_Unity_v4.zip`; package contains `M4_Carbine.fbx`, a Unity Editor setup script, a Persian README, and the complete texture set.
- [x] Confirmed the FBX hierarchy contains 19 independent mesh geometries: Body, FlashHider, PistolGrip, Stock, ChargingHandle, BoltCarrier, DustCover, Trigger, FireSelector, MagRelease, BoltRelease, Magazine, Magazine_Rounds, Suppressor, Foregrip, Scope, Scope_LensFront, Scope_LensRear, and Scope_Reticle.
- [x] Confirmed seven helper nodes are included: Muzzle_Point, SuppressorMuzzle_Point, Eject_Point, Aim_Point, RightHand_IK, LeftHand_IK, and Magazine_Socket.
- [x] Confirmed three 4096x4096 PBR texture sets (BaseColor, Normal, MetallicSmoothness, AO) for body/parts/attachments, plus a 1024x1024 reticle texture and five named source materials.
- [x] Read the supplied animation guide: separate local-transform motion instructions are provided for Magazine, Suppressor, Foregrip, Scope, ChargingHandle, BoltCarrier, DustCover, Trigger, FireSelector, MagRelease, BoltRelease, and Stock.
- [x] Confirmed the FBX contains no embedded AnimationStack/AnimationCurve tracks, skin deformers, or skeletal rig. The moving parts are separate mesh transforms; gameplay animation must be authored in Unity using those transforms, with hand animation handled separately.
- [x] Read the supplied `M4CarbineSetup.cs`; it generates a Built-in/URP prefab and creates material assets from the provided textures. It does not itself wire reload/fire/ADS behavior into Shouter.
- [x] Add a modular M4 Carbine runtime adapter that prioritizes `Resources/M4_Carbine`, uses the model's real muzzle/ejection helpers, and drives the firing trigger, normal bolt cycle, last-round rear lockback, spent-casing ejection, 6 cm magazine drop/insertion, and one-way forward bolt release after an empty reload.
- [x] Add an Editor URP prefab builder that remaps all five PBR materials, validates all required moving-part/helper nodes, preserves FBX hierarchy, and checks that the imported rifle has a plausible sub-1.5 m world-space size using FBX file-unit conversion.
- [x] Update Android CI to restore the user's model ZIP from `tools/assets/M4_Carbine_Unity_Android_Optimized.zip`, skip the unrelated fallback rifle when the custom model is present, and validate the generated Resources prefab.
- [x] Prepare an Android-optimized copy of the user's ZIP locally (24,273,541 bytes / 23.15 MiB): preserve all 19 mesh parts, seven helper nodes, and PBR channels; downsample body textures to 2K, attachments/parts to 1.5K, and AO/reticle to 1K. ZIP CRC validation passed. This optimized archive is not yet in the GitHub branch. SHA-256: `b2194f4eba514359f4f5a391fcd3e65b2a488e113acb10efb16f720e9db5b969`.
- [ ] Replace the previous viewmodel with the user model in a built Android player; the ZIP must first be added to the branch at `tools/assets/M4_Carbine_Unity_Android_Optimized.zip`.
- [ ] Verify first-person framing, helper alignment, casing ejection, 6 cm magazine swap, rear bolt lockback, and forward release in Android runtime capture; the emulator smoke script now requires model-load and reload-animation markers when the user bundle is present.
- [x] Adapt the prefab setup for Shouter's URP/Android texture-memory budget, preserve/import helper points for muzzle and casing ejection, expose the model's hand/aim sockets, and validate the converted FBX scale at prefab-build time. ADS and first-person hand rig hookup remain pending.
- [x] Implement transform-driven scripted reload and weapon-part animation from the supplied guide; runtime timing, pivot direction, and visual fidelity remain unverified until tested with the imported prefab.
- [ ] Verify first-person framing, the right-hand grip alignment, left-hand foregrip alignment, muzzle alignment, reticle, and a complete reload sequence in an Android gameplay capture.
- [ ] Remove the previous external M4A1 download step only after the new user-supplied model is imported, builds, and passes visual/runtime checks.


## Main consolidation and map architecture review (2026-12-25)
- [x] Audited all 11 non-main branches against the default branch and selected `gameplay/bodycam-quality-slice` as the most complete continuous gameplay implementation; did not blindly merge superseded or incompatible M4 importer versions and stale Blender experiments.
- [x] Merged the selected gameplay branch into `main` while preserving the user-uploaded root-level `M4_Carbine_Unity_Android_Optimized.zip`. Consolidation merge commit: `ac3e0c2b35e977b44a951220f41392ef47bbc000`.
- [x] Updated the Android workflow to trigger from `main` and restore the custom rifle bundle from either the current root-level ZIP path or the legacy `tools/assets/` path. Workflow fix commit: `60952802f4351c3a17f71ee0e56bce156b94cdd9`.
- [x] Closed the obsolete draft PR #5 for the alternative M4 importer; its expected `Assets/Art/Gun/M4_Carbine` source path does not match the current bundle/importer path and its compatibility wrapper targets the legacy weapon loader.
- [x] Removed all superseded branch refs using the controlled repository cleanup workflow. GitHub branch listing confirmed `main` is the only remaining branch; cleanup workflow run `51766470966` succeeded.
- [x] Confirmed the root-level custom M4 ZIP is present (24,273,541 bytes) and the main Android workflow successfully extracted it and validated the FBX and body BaseColor texture. The legacy fallback-model import step was skipped successfully because the custom model was present.
- [x] Generated the CC0 field-operator asset and processed it with Blender in the current main build; its review artifact was uploaded.
- [ ] Current main Android build: run `51765816562`, commit `60952802f4351c3a17f71ee0e56bce156b94cdd9`. Unity Build is still running at the last check; do not mark M3 complete until BuildPlayer, APK artifact, Android emulator launch, and scripted move/look/fire/reload tests finish successfully.
- [ ] Confirm Unity logs show `SHOUTER_M4_CARBINE_IMPORTED` and `SHOUTER_USER_M4_CARBINE_RESOURCE_VALIDATED`, followed by runtime custom-M4 viewmodel/reload markers. The bundle restore step alone is not proof of a successful prefab or runtime model.
- [ ] Inspect Android emulator screenshots/video and verify the automated gameplay bridge causes movement, camera-look change, ammo use plus enemy damage, and reload completion. This will be an automated emulator exercise, not a human/manual play session.
- [ ] Review M4 first-person framing, actual PBR appearance, socket alignment, and moving-part animation. The imported asset includes no embedded skeletal animation or hand rig; transform-driven weapon-part animation is code-authored, and first-person arms/hand binding remain separate acceptance items.

### Map structure assessment (source-code review only)
- [x] Verified the procedural ground footprint: Unity's 10 m plane is scaled by 100 on X/Z, producing a nominal 1,000 m × 1,000 m area (1 km²).
- [x] Confirmed the blockout contains a continuous 18 m central avenue, sidewalks, 12 low-rise buildings in a narrow urban strip, 92 forest-belt trees, 28 additional street trees, 84 shrubs, 70 grass clumps, plus roadside props and rubble.
- [ ] The current map is a primitive-based blockout, not AAA-ready world architecture: flat plane, narrow city strip, sparse forest belts, no authored terrain height variation, no meaningful secondary road/path network, no world partition/streaming or LOD/culling strategy, and no verified navigation mesh/path graph for the whole map.
- [ ] Keep all visual upgrades out of this consolidation pass. Structural world-system work should precede the later graphics polish and be validated separately.


## Main Android build and emulator runtime review (2026-12-25)
- [x] Built Android Development APK from consolidated `main` in Actions run `51765816562` (source gameplay commit `60952802f4351c3a17f71ee0e56bce156b94cdd9`); Unity BuildPlayer succeeded with 0 errors and 1 warning. APK artifact was retained internally and not sent to the user.
- [x] Confirmed the uploaded root-level custom M4 bundle was restored and imported by Unity: `Assets/Resources/M4_Carbine.prefab`, 19 mesh renderers, 7 helper nodes, independent magazine, world bounds approx. 0.06 × 0.31 × 0.85 m, measured length 0.847 m. Unity emitted `SHOUTER_M4_CARBINE_IMPORTED` and `SHOUTER_USER_M4_CARBINE_RESOURCE_VALIDATED`.
- [x] Confirmed runtime M4 viewmodel and reload validation markers: `SHOUTER_USER_M4_CARBINE_RUNTIME_VALIDATED`. The user-provided rifle visibly appears in the emulator capture; first-person arms/hand binding and ADS/hand socket alignment are not verified.
- [x] Android 15 (API 35), x86_64 Pixel 5 profile emulator launched the APK at 1280×720. Startup and post-combat screenshots passed image sanity checks; no magenta render failure was detected.
- [x] Automated TCP-bridge test verified 4.133 m movement, a 2.94° vertical camera-pitch change, five rounds consumed, enemy health reduced to zero, enemy defeat state true, magazine restored from 25 to 30 and reserve ammunition reduced from 120 to 115. Player remained alive at 52/100 health.
- [x] Android smoke workflow completed successfully and captured a gameplay MP4 (34 frames / 15.467 s) plus screenshots and logcat. This is a scripted automation test, not a human/manual playtest.
- [ ] Horizontal camera yaw was not exercised: the automation test sent `look x=0, y=-28`, so only vertical pitch changed. Do not mark horizontal look accepted on this evidence.
- [ ] Runtime performance is not accepted. The captured MP4 contains 34 frames over 15.467 s (~2.20 FPS); bridge telemetry during the test reported roughly 1.30–2.07 FPS. The run used a headless Android 15 emulator with SwiftShader software rendering, so physical Android performance is still unknown, but this test does not meet a playable performance target.
- [ ] The post-combat screenshot visibly shows repeated red Development Console messages: `Can't add component because class 'SphereCollider' doesn't exist`. The source of these runtime messages has not yet been identified; do not dismiss them merely because Unity's editor build reported zero errors.
- [ ] Re-run runtime acceptance after resolving the visible console messages, test horizontal yaw, and profile on a real Android GPU/device before calling the game fully playable.
