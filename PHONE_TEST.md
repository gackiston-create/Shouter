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
