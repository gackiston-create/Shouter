# Shouter — Development Plan

## Product goal
Create a polished, Android-first first-person exploration game in Unity 6 LTS URP. The first playable slice is a compact atmospheric training facility where the player navigates smoothly, studies the environment, and scans luminous non-human markers. Priorities: visual quality, responsive movement, readable feedback, stable mobile performance, and a reproducible APK build.

## Milestones
- [x] M0 — Repository audit, branch strategy, and toolchain review.
- [x] M1 — Establish the Unity project structure, Android build automation, and first-playable implementation baseline.
- [ ] M2 — Run Unity compilation and automated validation; fix all reported issues.
- [ ] M3 — Produce and verify a debug APK artifact on GitHub Actions.
- [ ] M4 — Device-oriented performance pass (60 FPS target, scalable 30/45 FPS profiles), touch feel, and visual polish.
- [ ] M5 — Final acceptance: clean build, smoke-test checklist, documented install/run steps.

## First playable acceptance criteria
- First-person 3D environment with procedural geometry and atmospheric lighting.
- Responsive keyboard/mouse fallback and mobile touch movement/look controls.
- A scan-and-mark interaction for luminous environmental markers; no weapon or combat simulation.
- Clear on-screen objective, scan feedback, and completion state.
- Android build workflow uploads an APK artifact.
- No placeholder TODOs in implemented gameplay paths.

## Technical decisions
- Unity 6 LTS, URP, Android-first.
- Built-in CharacterController for predictable mobile movement.
- Runtime-generated environment and targets to keep the initial repository asset-light.
- Legacy input enabled for broad compatibility; touch input is handled directly.
- GitHub Actions + GameCI for reproducible CI builds. Personal Unity licenses additionally require the UNITY_LICENSE secret; email/password alone are not sufficient for the documented GameCI personal-license flow.

## Current validation status
- Repository and branch inventory inspected.
- Unity Editor/Android module are not installed in the current execution environment.
- CI compilation/build remains pending; no APK is claimed until a successful workflow artifact is verified.
