# Shouter — Execution Plan

**Sole specification:** `bodycam_master_prompt_v7.md`. This plan intentionally supersedes all earlier plans and prior art-direction notes.

## Product goal

Deliver a complete offline Bodycam-style tactical FPS for Android using the existing Unity **6000.3.31f1** editor and **URP 17.3.0**, with the original supplied map layout retained, the supplied M4 Carbine kept and upgraded rather than rebuilt, one shared tactical human model, tactile first-person handling, full tactical medical/ballistics/AI/modes, professional UI, measured mobile performance, and final release AAB plus APK.

Nothing is "done" because code exists. Completion requires the v7 evidence, runtime, visual, QA and packaging gates. Missing inputs or inaccessible device/build requirements must be recorded in `BLOCKERS.md`; decisions go to `DECISIONS.md`; per-requirement status and evidence go to `PROGRESS.md`.

## Fixed constraints

- No editor or render-pipeline upgrade.
- No purchases. Only user-owned, CC0 or permissively licensed assets; record licences in `CREDITS.md`.
- Preserve the existing map layout and existing gun model. Never redesign or rebuild the gun.
- One gun model and one character model; extras only for ammo, medical items and environment props.
- No crosshair, centre dot, reticle, hit marker or ammunition HUD information in any mode.
- Tunable values live in ScriptableObjects.
- Code, comments, file and asset names in English; final report in Persian.
- Commit each working feature. Work on art copies and keep source assets intact.

## Phase gates and milestone order

### Phase 1 — Audit, Git, architecture and TestDriver
1. Inspect Unity/URP settings, renderer, profiles, camera, lighting, gun, map, all scripts, devices and a baseline screenshot.
2. Measure the M4 model; capture eight views, wireframe and UV layout. Record defects and calibre only after bore/magazine measurements.
3. Establish `Assets/_Game/` architecture, per-folder assembly definitions, interfaces/events, player/weapon/AI states, ScriptableObject data and one Boot scene.
4. Establish TestDriver access to the real Input System and deterministic scenario state.
5. Log every decision, blocker and evidence before advancing.

### Phase 2 — Player, input, HUD, camera, movement and physics
1. Implement full-body camera mounting, spring/damped camera motion, decoupled aim, ADS, lean, crouch, wall proximity and death.
2. Implement physical movement curves, stance, weight shifts, 6-DOF weapon inertia, calibre-based recoil transfer.
3. Implement five-touch Input System ownership, joystick, right-side look/aim, all required action buttons and optional gyro.
4. Build the touch HUD layout editor with profiles, undo/reset, snapping, warnings, safe-area anchors and JSON persistence.
5. Build the professional HUD and required screens. Confirm prohibited reticle/ammo elements are absent.

### Phase 3 — Lens shader and Volume
1. Apply the colour-only global Volume and compare Neutral/ACES without redundant built-in lens effects.
2. Add the custom Render Graph-compatible single fullscreen lens pass after post-processing with colour fetch.
3. Generate the 256×256 repeating point-sampled blue-noise texture and drive noise/rolling shutter at 30 Hz.
4. Expose Low/Medium/High lens presets through `BodycamSettings`.

### Phase 4 — Vertical slice: weapon, arms, fire, reload and a map corner
1. Follow the dimension/reference, blockout, high/low geometry, normal/AO bake and visual review pipeline.
2. Upgrade the original M4 only: geometry defects and small details, moving pivots, UV/PBR bake, all sockets and LODs.
3. Create the single 1.80 m shared character source, its detailed gear, Humanoid rig, LODs and first-person arms from that same source.
4. Author and test the core first-person clips and the weapon fire/reload/audio loop.
5. Pass hand-contact, support-hand IK, deformation and movement review before expanding the vertical slice.

### Phase 5 — Ballistics, effects, wounds, health and medicine
1. Implement calibre-specific fire modes, chamber/magazine state, Muzzle-origin projectile physics, penetration and ricochet.
2. Add pooled muzzle flash, smoke, casings, impact effects and surface-specific decals.
3. Implement the wound-event system, blood settings, decals/masks/pools, body reactions and sound.
4. Implement body-part health, bleeding, fractures, pain, medical inventory/timing/interruption and HUD silhouette.
5. Add stress-driven physiology and modular, interruptible reload handling errors.

### Phase 6 — Character and animation
1. Complete character rig, textures, LODs and deformation.
2. Author the full first-person and character animation catalog with appropriate frame rates and Graph Editor polish.
3. Add layered locomotion/upper-body/additive/override animation, foot IK and support-hand IK.
4. Produce per-clip contact sheets and review video at 1× and 0.25×; reject hand penetration, foot slide, popping, flips and magazine teleportation.

### Phase 7 — Map visual upgrade and lighting
1. Preserve and inventory the supplied map. Upgrade materials to PBR and detail geometry without altering routes/cover.
2. Add decals, vertex blends, surface metadata, LODs, static batching, baked occlusion and lightmap UVs.
3. Bake indirect lighting/AO, probes, per-room reflections and HDRI sky/ambient.
4. Add believable practical sources, exposure trigger zones, restrained fog, dust and window shafts.
5. Validate both the combat district and transitions at gameplay distance and close range.

### Phase 8 — Enemies and AI
1. Use the same character and gun for all enemies.
2. Bake NavMesh; sample and score cover; add sight, hearing and detection.
3. Implement the full patrol/suspicious/investigate/combat/cover/treat/flank/search state machine, shared alerts and throttled AI.
4. Run 20 matches per difficulty with thumb-limited TestDriver input; tune win rates to the specified target bands.

### Phase 9 — Modes, flow, settings and tutorial
1. Implement Range, Elimination and Survival with specified targets/enemy/wave counts.
2. Implement splash/menu, mode/difficulty, load, HUD, pause, settings, results, restart and saved best results.
3. Save graphics, controls, HUD layout, audio, gameplay and bodycam settings.
4. Complete tutorial and 10-second auto-quality benchmark.
5. Verify pause/resume, focus loss and Android back handling.

### Phase 10 — Sound, optimization, build size, QA and final polish
1. Complete layered/licensed audio, body-mic dynamics, occlusion, indoor ducking and priority.
2. Measure CPU/GPU, AI/animation/physics, SetPass, visible triangles, memory and GC budgets. Test 15-minute stability.
3. Optimize textures/audio/meshes/animations/shaders; produce a Build Report and fix the top 20 assets.
4. Produce and inspect final release ARM64 APK and AAB; use Play Asset Delivery only if the current base-module limit requires it.
5. Run required EditMode/PlayMode tests, all modes, 10 restarts, device aspect ratios, wall/AI/clip/touch tests, and final videos.
6. Fix or explicitly block every defect. `PROGRESS.md` must end with no `not started` or `in progress` statuses.

## Current execution snapshot

- Repo: `gackiston-create/Shouter`, active branch `main`.
- Unity/URP: 6000.3.31f1 / 17.3.0.
- Current partial implementation includes the 1 km² generated outdoor environment, one imported user M4, one generated enemy humanoid, a limited movement/fire/reload encounter and an Android CI smoke harness.
- This is not yet a complete Bodycam-style game. The full remaining requirements and evidence-based blockers are enumerated in `PROGRESS.md` and `BLOCKERS.md`; the complete per-script keep/replace inventory is in `SCRIPT_AUDIT.md`.
- Latest M4 audit approach: Unity native model importer rather than Blender, because Blender 5.2.5 reports that the supplied source FBX is ASCII and unsupported. The audit build is pending; do not mark it verified before the report and images appear.

## Visual remediation underway — 2026-12-25

The actual character review artifact `Shouter-Field-Operator-Review` failed the v7 visual gate: glove accessories were detached from both hands and the face used a checkerboard panel. The Blender pipeline has been revised to create a curved matte textile balaclava with an eye opening, select only the two left/right palm bones (not finger joints), align each glove to its palm bone, and render eight turntable angles. The same CC0 human source is retained.

The M4 prefab setup suppresses reticle-named renderers and reticle material submeshes with a transparent material. The Android workflow now retains the Unity-generated M4 report, eight-angle turntable, wireframe and UV layout as a distinct post-Unity artifact.

These are source changes only. They are **not verified** until the fresh Unity/Blender workflow completes and the output images, reports, APK and emulator test are inspected.

## Final acceptance

Finish only when every v7 requirement is either independently verified with concrete evidence or explicitly blocked with a traceable reason and best fallback. Do not equate successful compilation with runtime, visual or device acceptance. The final Persian report must state what is complete, what is blocked, remaining defects, phone-test status and exact APK/AAB locations.


## Blender review-render performance correction — 2026-12-25

- Run `51775159850` timed out at the 10-minute limit in the character processing step. Its log shows the full-resolution preview completed, while only seven of the eight 768×1024 turntable renders finished; the last recorded render took about nine minutes into the step. The Blender job did not reach FBX export, Unity build or Android smoke test.
- Keep the original 768×1024 front preview at full resolution. Render all eight turntable views at 50% resolution (384×512) for silhouette, fit and accessory inspection, then restore the scene's original render settings before FBX export.
- Upload character review files with `if: always()` and warn-on-missing so partial images remain inspectable after a timeout. The M4 audit has its own post-Unity artifact and is removed from the pre-Unity character artifact.
- This is a pipeline-efficiency change, not a visual pass. B32 stays open until the next complete artifact is reviewed.


## Character review iteration 2 — 2026-12-25

Artifact `17844253707` contains the complete 8-angle review set plus the 768×1024 preview and reports. The Blender performance gate (B33) is resolved for the render/export step: the 50% turntable at 8 Eevee samples completed and the FBX export is 8.32 MB. This does **not** close the character visual gate. The preview still shows floating glove props at shoulder height and an oversized hard-looking face mask; the next iteration derives glove placement from evaluated skinned hand vertices and refits the balaclava as cloth. Unity and emulator results remain pending until run `51776797197` completes.


## Latest verified build and pending runtime/artifact corrections — 2026-12-25

- Workflow run `51776797197` completed Blender character export and Unity Android build successfully. Unity reports `errors=0 warnings=1`; its automation APK was `build/Shouter.apk`, 67,804,775 bytes. This is a development/test APK, not a release deliverable.
- The same run failed in the Android smoke step before the bridge/gameplay scenario started. The startup screenshot and Android activity dump show Shouter still `topResumedActivity` while a system dialog reading “Pixel Launcher isn't responding” covered the image. The old bright-pixel heuristic mislabelled this as an Immersive Mode prompt. The smoke harness now checks the accessibility hierarchy for this exact Pixel Launcher dialog, selects its actual “Wait” node only when Shouter remains the resumed game, recaptures, and keeps the general bright-overlay gate strict.
- The M4 model itself imported and the structural report showed 19 mesh parts, 32,946 triangles, UVs on all meshes and 0 counted non-manifold index edges; however the eight turntable images and GL.wireframe image were all black/identical. The audit was falsely accepting invalid images. It now renders through Unity 6000.3 / URP 17.3's supported `RenderPipeline.StandardRequest` path and validates pixel variance, foreground coverage and unique hashes; wireframe evidence is generated from projected source mesh edges rather than relying on GL.wireframe in SRP.
- The user M4 source remains unchanged. The prefab setup adds six standard socket aliases (Muzzle, EjectionPort, SightAlign, RightHandGrip, LeftHandGrip, MagWell) onto the corresponding existing model nodes; it does not rebuild or redesign the weapon.
- These source corrections are unverified until a fresh CI build uploads a nonblank unique M4 turntable/wireframe, the standardized socket report is complete, and Android smoke reaches and passes the combat bridge.


## M4 PreviewScene compatibility correction — 2026-12-25

- Workflow run `51788714946` imported the user M4, created its prefab, suppressed one reticle submesh and generated six aliases, but the audit threw at `SceneManager.SetActiveScene(previewScene)`: Unity does not allow a PreviewScene to become the active SceneManager scene. Unity build therefore exited before the M4 render, APK and emulator steps.
- The audit no longer tries to activate or restore a PreviewScene. It instantiates the model, camera and audit lights into the isolated PreviewScene and submits URP StandardRequests from its Base Camera.
- The M4 audit report now logs exact local/world position and rotation for all found standardized/mechanism sockets. A hand-grip helper at the root origin is explicitly flagged for review rather than silently accepted as a correctly placed grip.
- This remains unverified until the next Unity build runs the URP request path, uploads valid nonblank images and proceeds to Android smoke.


## M4 PreviewScene camera binding correction — 2026-12-25

- Run `51789891761` no longer threw the forbidden PreviewScene activation exception. It reached the first URP render request, but the capture contained only the near-black clear colour (mean 0.0176, stddev 0.0051, foreground 0.0000). This indicates that the audit camera rendered no M4 geometry; the previous code moved the camera GameObject into the PreviewScene but never assigned `Camera.scene`.
- Unity's `Camera.scene` API explicitly scopes a camera to the contents of a `NewPreviewScene`. The camera now sets `camera.scene = previewScene`, verifies the assignment, and uses an all-layer culling mask because the scene itself is the isolation boundary. The audit logs enabled renderer count and their GameObject layers before submitting render requests.
- The fail-fast blank-image gate remains intact; no dark image is accepted or uploaded as M4 evidence. The next Unity run must generate eight nonblank unique views and a nonempty wireframe before Android smoke is allowed to proceed.


## Android GLES rendering compatibility — 2026-12-25

- Workflow run `51791218674` built successfully with Unity 6000.3.31f1 / URP 17.3.0 (0 errors, 1 warning), generated a verified M4 inspection artifact and uploaded a 67,807,327-byte development APK.
- The Android 15 Pixel 5-profile emulator smoke failed before the combat bridge. Shouter was installed, launched, had a live PID and remained the top resumed Unity activity; no Shouter fatal exception was found. However, the SwiftShader/GLES logcat contained 96 repetitions of `Universal Render Pipeline/Lit` failing to link because its fragment shader exceeded `GL_MAX_FRAGMENT_UNIFORM_VECTORS` (reported active uniform count 261). The captured game frame was black; the same session also had a persistent Pixel Launcher ANR dialog and invalid SwiftShader colour-buffer messages.
- The first targeted renderer correction changes the generated mobile Universal Renderer from Forward+ to standard Forward while retaining PBR/Lit materials, per-pixel additional lights and the current four-light cap. This is the v7-permitted Forward fallback because the current software GLES target cannot link the Forward+ Lit shader. No Unity or URP version is changed.
- The next Android 15 run must confirm that the GLES Lit shader links, the first gameplay frame is visibly rendered, the Pixel Launcher ANR no longer recurs (or can be safely dismissed after Shouter renders), and the combat bridge completes movement, look, damage and reload. If the uniform limit remains, reduce additional per-pixel lights in a second isolated iteration rather than stripping the PBR material system prematurely.


## Forward GLES smoke and next weapon/input checks — 2026-12-25

- Workflow run `51795164915`, commit `27f43cb669e6a007cfd441c0773e8fee14510fd2`, completed successfully. Unity 6000.3.31f1 / URP 17.3.0 produced an Android development APK with 0 errors and 1 warning (67,281,895 bytes). The mobile Universal Renderer used standard Forward with four per-pixel additional lights; no URP/Lit fragment-uniform-overflow errors remained in Android logcat.
- Android 15 Pixel 5-profile / x86_64 / SwiftShader smoke passed end-to-end. The first screenshot was visibly rendered at 1280×720 (channel standard deviation 64.17, magenta 0, bright-overlay 0.0028); post-combat screenshot standard deviation was 67.14. The Pixel Launcher ANR did not recur, Shouter stayed foreground, ADB TCP forwarding worked, and M4 runtime validation markers were present.
- The existing TestDriver proved 5.867 m player displacement, 2.94° vertical camera pitch change, five rounds consumed, enemy health 100→0, enemy defeated, magazine 25→30 on reload, reserve 120→115 and player alive at 52/100 health. Combat bridge result: `SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=PASSED`.
- Gameplay recording: 43 frames over 18.0225 s, about 2.38 FPS. The bridge telemetry ranged approximately 1.76–2.14 FPS. This is a severe SwiftShader/software-renderer performance failure against the 30 FPS target, even though the rendering/logic smoke passed. It is not a physical-phone measurement; no real phone is connected. Keep performance acceptance blocked and do not call this build generally playable.
- M4 inspection artifact `17852294934` again contains eight distinct nonblank views, visible wireframe and UV layout. Report: 18 enabled renderers, 19 meshes, 38,932 vertices, 32,946 triangles, 0 counted non-manifold index edges and complete UV0 coverage. The reticle remains suppressed. Two M4 quality items remain: RightHandGrip is incorrectly copied from the original RightHand_IK at (0,0,0), and caliber has not been measured from bore/magazine geometry.
- Smoke artifact `17853710813`; APK artifact `17853870153`; character review artifact `17852022311`. The current development APK includes the emulator build target and is not the final signed ARM64 release APK/AAB.
- Next weapon correction derives the prefab-only RightHandGrip alias from the measured PistolGrip mesh-bounds centre; the source FBX and source RightHand_IK are preserved. The runtime part animator will prefer this valid alias.
- The TestDriver is being expanded to measure horizontal yaw and actual ADS FOV response as well as movement, vertical pitch, fire/damage and reload. This is a development test bridge, not yet the v7-compliant Input System path.


## Forward GLES smoke and next weapon/input checks — 2026-12-25

- Workflow run `51795164915`, commit `27f43cb669e6a007cfd441c0773e8fee14510fd2`, completed successfully. Unity 6000.3.31f1 / URP 17.3.0 produced an Android development APK with 0 errors and 1 warning (67,281,895 bytes). The mobile Universal Renderer used standard Forward with four per-pixel additional lights; no URP/Lit fragment-uniform-overflow errors remained in Android logcat.
- Android 15 Pixel 5-profile / x86_64 / SwiftShader smoke passed end-to-end. The first screenshot was visibly rendered at 1280×720 (channel standard deviation 64.17, magenta 0, bright-overlay 0.0028); post-combat screenshot standard deviation was 67.14. The Pixel Launcher ANR did not recur, Shouter stayed foreground, ADB TCP forwarding worked, and M4 runtime validation markers were present.
- The existing TestDriver proved 5.867 m player displacement, 2.94° vertical camera pitch change, five rounds consumed, enemy health 100→0, enemy defeated, magazine 25→30 on reload, reserve 120→115 and player alive at 52/100 health. Combat bridge result: `SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=PASSED`.
- Gameplay recording: 43 frames over 18.0225 s, about 2.38 FPS. The bridge telemetry ranged approximately 1.76–2.14 FPS. This is a severe SwiftShader/software-renderer performance failure against the 30 FPS target, even though the rendering/logic smoke passed. It is not a physical-phone measurement; no real phone is connected. Keep performance acceptance blocked and do not call this build generally playable.
- M4 inspection artifact `17852294934` again contains eight distinct nonblank views, visible wireframe and UV layout. Report: 18 enabled renderers, 19 meshes, 38,932 vertices, 32,946 triangles, 0 counted non-manifold index edges and complete UV0 coverage. The reticle remains suppressed. Two M4 quality items remain: RightHandGrip is incorrectly copied from the original RightHand_IK at (0,0,0), and caliber has not been measured from bore/magazine geometry.
- Smoke artifact `17853710813`; APK artifact `17853870153`; character review artifact `17852022311`. The current development APK includes the emulator build target and is not the final signed ARM64 release APK/AAB.
- Next weapon correction derives the prefab-only RightHandGrip alias from the measured PistolGrip mesh-bounds centre; the source FBX and source RightHand_IK are preserved. The runtime animator will prefer this alias.
- The TestDriver is being expanded to measure horizontal yaw and actual ADS FOV response as well as movement, vertical pitch, fire/damage and reload. This is a development test bridge, not yet the v7-compliant Input System path.


## Current execution — 2026-12-26

- Latest full pipeline run `51836171124` passed all 27 build, audit, Android emulator smoke and upload steps. The release APK is `Shouter-Release.apk` (34,766,570 bytes), ARM64-only, with no `ShouterTestBridge` or x86 payload. The APK artifact is `17868039897`.
- Android 15 emulator smoke passed ADS/FOV (70° to 60.014°), horizontal yaw (3.675°), movement (5.867 m), pitch (2.94°), five-shot enemy defeat and reload (25 to 30, reserve 120 to 115). This remains a software SwiftShader run, with ~1.6–2.1 FPS telemetry; it does not establish physical-device performance.
- The M4 inspection artifact `17868174775` now confirms a prefab-only RightHandGrip at the PistolGrip bounds centre with 0.000000 m centre error, 18 renderers, 19 mesh objects, 32,946 triangles, UV0 coverage on all meshes, eight unique renders and one suppressed reticle submesh. Calibre is still unverified.
- Character artifact `17866969469` still visibly fails B32: both glove props float away from the hands. The new change `7bf2624977b2d877546cfbf9bf2288558eb55776` replaces rest-bone anchors with weighted evaluated skinned-hand vertices. It is awaiting fresh Blender/Unity/Android CI and visual inspection.
- Phase 1 is substantially established but the full v7 game remains incomplete. Keep all missing systems, full QA and physical-device gates open; do not label the game complete or generally playable.


## 2026-12-26 follow-up — glove correction remains an active gate

The first two glove iterations were rejected by the actual review image: both separate glove props still appeared detached from the hands. The newest implementation replaces accessory spheres entirely with dark glove material assigned directly to polygons of the original skinned hand mesh, selected through each palm bone's vertex-group weights. This makes the glove surface deform with the hand rather than relying on independent prop transforms. Commit `db265af8bee614ff9c6ff429d5a28857741a44bd` is in CI run `51895780194`. Do not close B32 until the generated FBX, Unity import and fresh multi-view review prove both gloves cover the hands correctly.


## 2026-12-26 — Blender glove fit now visually accepted; Unity gate pending

The latest Blender review artifact from run `51897056676` shows both gloves fitted to palms and fingers with no detached accessories. The Blender report records 3,244 assigned faces for each hand, covering the palm plus all finger/thumb descendant groups. The close-up visual review confirms the charcoal material follows the hands. This closes the Blender-side visual subtask only; keep B32 open until Unity imports the FBX, runtime animation preserves the fit, and the fresh Android build/test passes.


## Character readability polish — head proportions and faction identity

- Correct the generated humanoid's oversized head silhouette at the Humanoid head bone without changing the shared 1.80 m body scale.
- Distinguish factions with restrained, physically fitted upper-arm fabric bands rather than recolouring the entire uniform: muted blue for friendly and muted red for hostile.
- Keep faction identity configurable through `TeamVisualIdentity`; generated hostile must expose two armbands and pass scene validation.
- Verify the result in Unity import, Android runtime and screenshot review before calling the visual change complete.

- After first Android evidence, tighten the head/helmet scale further (0.82 X/Z, 0.84 Y) and slightly enlarge the upper-arm faction bands so the blue/red identifiers remain readable at gameplay distance.


## Camera rig and touch HUD editor implementation — 2026-12-26

- Added runtime hierarchy Player/BodyMount/CameraMotion/Bodycam Camera; the rifle now mounts on a sibling WeaponPivot under CameraMotion, rather than being a child of the Camera transform.
- Replaced sine-loop camera bob with spring-damped motion and distance-triggered alternating foot-contact impulses plus a 6 cm landing dip. Added breathing, idle sensor motion, strafe/lean roll, wall-checked lean input, crouch camera-height transition, ADS FOV 70→60, and hip/ADS yaw dead zones.
- Added the death camera fall: detach the rig, 1 kg rigidbody fall, two-second hold, freeze and REC STOPPED. Added an allocation-free 0.78 m spherecast and 0.15 s weapon low-ready blend near walls.
- Extended Android smoke coverage to open the HUD editor and drag a control, saving before/after screenshots. This is pending the next full run.
- Added camera tuning values to the existing BodycamSettings ScriptableObject. The generated scene now validates the camera hierarchy.
- Added a touch HUD layout data model with normalized screen anchors, safe-area clamping, per-control size (60–160%), per-control opacity (10–100%), global opacity, drag placement, 8 px snap, overlap warnings, hide/show, per-button/all reset, undo, two/three/four-finger presets, three editable profiles and profile copy. Layout is persisted as JSON in PlayerPrefs and the joystick hit region follows its edited position.
- These are implementation changes, not yet accepted. Fresh Unity compile, emulator visual/touch interaction, ADS/lean/crouch and release APK checks are required.
- Known v7 gaps remain: the player has no full-body Humanoid mesh/chest bone, so BodyMount currently follows the Player root rather than a chest bone; death-camera fall/REC STOPPED, wall-proximity low-ready, Input System five-touch ownership, the dedicated shooting-range Test flow and the complete tactical HUD/screens are not implemented. Do not mark the camera or layout requirements fully verified until those gaps are closed or explicitly blocked.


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


## Focused milestone — Bodycam camera and six-finger HUD acceptance (2026-12-27)

Scope is deliberately limited to the two requested areas: complete the bodycam camera rig and verify touch HUD movement, sizing, opacity and six simultaneous fingers.

Acceptance gates:
1. Build the Android automation player and the clean ARM64 release; audit the release payload.
2. Verify chest-bone binding, ≤60mm follow error, animated foot contacts, breathing, horizontal/vertical look, ADS FOV, lean, crouch mount, wall low-ready and death-camera detach/fall/REC STOPPED on Android.
3. Verify six independent simultaneous Input System owners (move, fire-drag look, ADS, sprint, left lean and right lean), clean release, per-button position/size/opacity, effective joystick alpha, JSON persistence and Test → Range → Return preservation.
4. Keep screenshot validation strict. Retry late/empty capture frames, but require a valid post-gameplay render before the CI gate passes.
5. Keep physical-phone acceptance explicitly open when no device is connected. Do not equate emulator input with real-device touch comfort.

No unrelated game systems are in scope for this milestone.


## Updated acceptance order — 2026-12-27

1. Complete the mobile HUD and six-finger control acceptance first. Verify six concurrent independent touch owners (move, fire-drag look, ADS, sprint, left lean, right lean), release cleanup, HUD layout editor interaction, per-control size/opacity/position changes, and settings persistence on Android emulator.
2. Only after HUD/six-finger acceptance passes, complete the bodycam camera acceptance: chest follow, breathing/footstep response, horizontal and vertical look, ADS alignment/FOV, lean, crouch, wall proximity, and death-camera sequence. Diagnose real gameplay behavior; do not loosen thresholds to hide failures.
3. Do not begin character-size or art-polish tasks until both acceptance gates above pass.

Six simultaneous fingers supersede the earlier five-finger requirement.

## Six-touch layout collision correction — 2026-12-27

- Geometry review found the 6-FINGER Sprint hitbox overlapped the Joystick hitbox at 1280×720. Because Joystick is checked first, Sprint could be misclassified as movement.
- Moved Sprint from normalized anchor x=0.19 to x=0.26 and updated the virtual-touch probe to the matching point. The change is not accepted until Android emulator telemetry confirms all six independent owners.


## 2026-12-27 — Camera-first completion order (supersedes the previous HUD-first queue)

1. Audit branches against `main`; use `fix/camera-touch-acceptance-closure` as the camera integration line (42 commits ahead, 0 behind, PR #20 mergeable). Keep the six-finger HUD branch separate. Do not delete branches with unique unreviewed work.
2. Complete the camera/weapon rig in one implementation pass: weapon-first dead-zone aim, stable 6-DOF rifle springs and recoil, muzzle-directed shots, chest mount height, comfort scaling, and runtime telemetry.
3. Normalize both humanoid instances to 1.80 m and place boot soles on their ground anchors; validate player and hostile visual bounds.
4. Build once after implementation. Run camera-only Android 15 acceptance, then smoke-test the clean ARM64 release APK in the same emulator session. HUD acceptance is deferred to the owner's APK test.
5. Merge the validated camera integration PR into main; only then clean up branches proven redundant. Deliver only after automation and clean-release smoke checks pass.


## 2026-12-27 — Runtime acceptance findings from Android run 52136838104

- The first complete Unity Android build and clean ARM64 release build succeeded. The app launched in Android 15 emulator and passed the initial screenshot render gate.
- Fix next: make live BodyMount telemetry exactly 1.40 m high and 0.10 m forward (observed 1.416 / 0.0686 m).
- Fix next: move human scale validation to the actual evaluated SkinnedMeshRenderer bounds in play mode and ground both characters. Editor-time report said 1.80 m, while live measured player 1.9128 m / enemy 1.9005 m and hostile feet were +0.240 m above root anchor.
- Then rerun full camera-only acceptance from the beginning. No later camera system has yet been runtime-accepted. Keep HUD and six-finger work deferred.


## Owner-directed Phase 1 — playable FPS core (2026-12-28)

**Priority and authority:** The owner's latest explicit gameplay and UI requirements override conflicting details in the older v7 specification. Use v7 only as supplemental technical reference and acceptance-detail source. Do not silently restore any v7 requirement that conflicts with the owner's directions.

### In-scope defects to close
1. Enemy death ragdoll must preserve full character proportions and collapse/fall naturally; diagnose root scale, Animator-to-Rigidbody handoff, joint setup and ground collision rather than masking the symptom.
2. Rebuild camera placement and behavior as a coherent human/bodycam rig; validate framing, body/chest relation, motion, and camera/weapon interaction in runtime.
3. Bind both hands to the M4 using a real arm/weapon rig and hand IK. Sprint uses a coherent low-ready carry pose; ordinary walking retains the normal weapon-ready pose. No independently drifting hands or weapon.
4. Replace the broken HUD layout/settings panel with the owner's requested visual design and working controls: square gear icon; black panel/background; white buttons with centered black labels; Save and Cancel; selected-control size percentage slider; opacity slider below it; camera sensitivity slider. Moving/resizing/fading controls previews immediately; Save persists without restarting; Cancel restores the pre-edit state. Settings must survive app restart.
5. **Explicitly out of scope:** do not redesign the map, map structure, terrain or environment art in this phase.
6. Rework movement, peek/lean, sprint, weapon handling and firing as connected systems. Add believable weapon mass/inertia, individualized recoil and return, and movement/stace influence. Avoid generic one-pattern shake or cosmetic-only weapon lowering.
7. Repair all settings interactions and persistence; every visible control must have a verified action.
8. Investigate the reported dry/unnatural camera rotation through runtime measurements and visual review; retain independent camera/weapon aim where appropriate, but provide natural inertial coupling and coherent body response.

### Execution order
A. Audit current main and in-flight camera/HUD branches; do not merge an unverified PR or discard unique work.
B. Complete and runtime-verify camera placement, aim response, body follow, lens, movement interaction and death behavior.
C. Complete the arm/weapon rig, walk/sprint poses, peek/lean and weapon physics/recoil.
D. Fix and verify enemy ragdoll.
E. Rebuild HUD settings to the owner's design, including working Save/Cancel, size, opacity, sensitivity, drag positioning and durable persistence.
F. Run integrated Android emulator tests, inspect screenshots/video and logs, fix failures, then build a clean installable APK for owner testing.

### Acceptance rule
No source-only claim counts as completion. Verify behavior in a built Android runtime. The phase is complete only when all eight owner-reported issues are fixed or a concrete external blocker is recorded. Keep the existing Unity 6000.3.31f1 + URP 17.3.0, Android-first scope, user-supplied M4 and existing map untouched. Commit each working step. Update PROGRESS.md, DECISIONS.md and BLOCKERS.md as evidence changes.
