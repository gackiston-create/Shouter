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

## New build

Pending a successful CI build and a new post-v7 smoke-test artifact. Update this file only with the exact workflow run, commit hash, emulator configuration, artifact paths, logs and measurements returned by the run.

## Physical-device acceptance checklist

- [ ] Install the release ARM64 APK or AAB-derived package.
- [ ] Confirm touch controls, safe areas and notch handling across 16:9–21:9.
- [ ] Verify at least five simultaneous independent touches and no input ownership conflicts.
- [ ] Profile CPU main/render thread, GPU time, frame rate, memory, SetPass and GC allocation.
- [ ] Run continuously for 15 minutes; record sustained FPS, thermals and battery behaviour.
- [ ] Verify haptics/touch comfort with two-thumb play.
- [ ] Capture full-match video, movement, turns, ADS, reload, fire, damage, treatment, pause/resume and screen-off/focus-loss handling.

No physical-device measurements should be entered as passing until the phone has actually been tested.
