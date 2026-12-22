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
- GitHub Actions + GameCI v6 for reproducible CI builds. On the tested v6 path, Unity Personal authenticated and created an entitlement license using UNITY_EMAIL + UNITY_PASSWORD without a UNITY_LICENSE secret. The older v4 workflow failed at activation with no ULF/serial.

## CI licensing/build investigation (2026-12-22)
- [x] Tested the supplied minimal GameCI v6 workflow on isolated branch `ci/test-email-password-only-v6` with only `UNITY_EMAIL` and `UNITY_PASSWORD`.
- [x] Unity Personal account login and entitlement activation succeeded without `UNITY_LICENSE` (`UnityEntitlementLicense.xml` was updated by the entitlement flow).
- [x] Confirmed the minimal YAML is insufficient for this repository: generic build fails with `Cannot build untitled scene` because Shouter generates its first scene through a custom editor build method.
- [x] Updated the project's Android workflow to GameCI v6 and retained `Shouter.Editor.ShouterBuild.BuildAndroid`, `manualExit`, APK export and artifact upload.
- [ ] Complete the custom-method v6 Android build and verify the uploaded APK artifact. Experimental run #2 was still in progress at the time of this update; do not mark M2/M3 complete until a successful artifact is confirmed.

## Current validation status
- Repository and branch inventory inspected.
- Unity Editor/Android module are not installed in the current execution environment.
- Unity Personal entitlement activation without `UNITY_LICENSE` is validated on GameCI v6.
- Android APK build remains pending; no APK is claimed until a successful workflow artifact is verified.
