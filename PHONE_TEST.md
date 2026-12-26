# Physical phone and emulator test record

## Device availability

- No physical Android phone is connected to the available environment.
- Do not infer physical-device frame rate, heat, battery drain, touch comfort or haptics from the CI emulator.
- These device-only values remain untested.

## Last previously verified emulator run

- Workflow run: `51765816562`
- Android emulator: API 35, Pixel 5 profile, x86_64.
- Renderer: `swiftshader_indirect` (software renderer).
- Resolution: 1280 × 720.
- APK was from the earlier source build, before the v7-directed source changes in the current task.
- Gameplay automation captured 34 video frames in 15.467 s (~2.20 FPS based on the recorded frames).
- State assertions from that run: player displacement 4.133 m; camera pitch changed 2.94°; 5 shots fired; one target defeated; magazine changed 25→30 on reload; reserve ammunition 120→115; player health ended at 52/100.
- That run did not verify horizontal yaw, ADS alignment, first-person hands, IK, 16:9/20:9 UI matrix, thermal stability or physical touch.

## Latest v7 build and smoke attempt

- Workflow run: `51776797197`; source commit: `80c815cf6092c4482da9678855be2e6305ae9a8b`.
- Unity 6000.3.31f1 / URP 17.3.0 build: success, 0 errors and 1 warning.
- Development APK: `build/Shouter.apk`, 67,804,775 bytes; CI artifact `Shouter-Android-APK` ID `17845684752`.
- Emulator: Android API 35, Pixel 5 profile, x86_64, 1280×720, density 320, `swiftshader_indirect`.
- Startup screenshot gate failed before combat bridge execution. The image had a Pixel Launcher “isn't responding” system dialog over the game. Android activity dump still showed Shouter as `topResumedActivity`; the game PID existed. This is a launcher/emulator issue, not evidence of a Shouter crash, but it blocks this smoke pass.
- Smoke artifact ID: `17846746118`. M4 inspection artifact ID: `17846208328`. No gameplay video or bridge state assertions were produced in this run.
- The next harness attempt locates the exact Pixel Launcher dialog and taps its accessibility “Wait” control only while Shouter remains foreground. It then recaptures and requires the normal screenshot validation before connecting the bridge.
- Physical phone remains unavailable; device FPS, thermals, battery, multi-touch comfort and haptics remain untested.

## Next run evidence

Update this file with the exact new run/commit, smoke output, video, movement/yaw/fire/reload/ADS results and Android process/logcat status after the rerun. Do not copy the previous baseline values forward as current evidence.

## Physical-device acceptance checklist

- [ ] Install the release ARM64 APK or AAB-derived package.
- [ ] Confirm touch controls, safe areas and notch handling across 16:9–21:9.
- [ ] Verify at least five simultaneous independent touches and no input ownership conflicts.
- [ ] Profile CPU main/render thread, GPU time, frame rate, memory, SetPass and GC allocation.
- [ ] Run continuously for 15 minutes; record sustained FPS, thermals and battery behaviour.
- [ ] Verify haptics/touch comfort with two-thumb play.
- [ ] Capture full-match video, movement, turns, ADS, reload, fire, damage, treatment, pause/resume and screen-off/focus-loss handling.

No physical-device measurements should be entered as passing until the phone has actually been tested.


## Latest Android 15 run — 2026-12-25 (run 51791218674)

- Source commit: `c0e90b84fbbb0b63220f4648ee8ab9228e8708be`.
- Unity 6000.3.31f1 / URP 17.3.0 Android automation build: success, 0 errors / 1 warning.
- Development APK: 67,807,327 bytes. CI artifact `Shouter-Android-APK` ID `17852695035`. This includes the x86_64 emulator architecture and is not the final ARM64 release package.
- M4 inspection artifact: ID `17852201842`; eight unique nonblank views, visible wireframe and UV layout.
- Emulator: Android API 35, Pixel 5 profile, x86_64, Google APIs, SwiftShader GLES renderer. The game launched and the Shouter PID/Unity Activity remained alive and top-resumed.
- Smoke failed before bridge execution. Logcat contains 96 repeated `Universal Render Pipeline/Lit` GLSL link failures due to `GL_MAX_FRAGMENT_UNIFORM_VECTORS` being exceeded (active uniform count 261). The game screenshot was black. A Pixel Launcher “isn't responding” dialog remained after two accessibility Wait taps; SwiftShader also reported failed colour-buffer binding.
- No ADB bridge forward, gameplay video, movement/yaw/fire/damage/reload assertions or runtime frame-rate result were produced.
- Next test uses the same Unity/URP versions but switches mobile rendering mode from Forward+ to Forward. It must confirm no Lit shader link errors, a visible scene and full bridge assertions before this runtime gate can pass.
- A physical Android phone remains unavailable; device FPS, thermals, battery, touch comfort and haptics are untested.


## Latest Android 15 run — Forward GLES and combat smoke (2026-12-25)

- Workflow run: `51795164915`; source commit: `27f43cb669e6a007cfd441c0773e8fee14510fd2`; overall job success.
- Unity 6000.3.31f1 / URP 17.3.0 Android development build: success, 0 errors / 1 warning. Mobile renderer: standard Forward, four additional per-pixel lights. No URP/Lit uniform overflow or shader link errors appeared in the Android logcat.
- Development APK: 67,281,895 bytes; CI artifact `Shouter-Android-APK` ID `17853870153`. This automation build includes x86_64 for CI and is not the final signed ARM64 APK/AAB.
- M4 inspection artifact: ID `17852294934`; 8 unique, nonblank, visually distinct turntable views, visible wireframe and UV layout. The report lists 19 mesh objects, 38,932 vertices, 32,946 triangles, UV0 coverage on every mesh, and 0 counted non-manifold index edges. RightHandGrip still inherited the source origin helper and caliber remains unverified.
- Smoke artifact: ID `17853710813`. Android API 35, Pixel 5 profile, x86_64, Google APIs, SwiftShader GLES, 1280×720 and density 320. Startup screenshot passed: channel standard deviation 64.17, magenta ratio 0, bright-overlay ratio 0.0028. Post-combat screenshot standard deviation 67.14. No Pixel Launcher ANR, no app fatal exception, no GLES Lit uniform overflow, no EGL colour-buffer error.
- TestDriver: 5.867 m movement; 2.94° vertical pitch change; 5 shots consumed (magazine 30→25), enemy health 100→0 and defeated; reload returned magazine 25→30 and reserve 120→115; player survived at 52/100 health. Bridge result: `SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=PASSED`.
- Gameplay MP4: 43 frames over 18.0225 s (~2.38 FPS). Bridge telemetry was 1.76–2.14 FPS. This is a poor software-emulator performance result and fails the 30 FPS target as measured here; it does not establish real-phone FPS because SwiftShader is a software renderer. B04 remains blocked.
- This run does not yet verify horizontal yaw or ADS/FOV response. The next TestDriver iteration adds those assertions. A physical phone remains unavailable, so device GPU time, sustained FPS, thermals, battery, touch comfort and haptics are untested.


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
