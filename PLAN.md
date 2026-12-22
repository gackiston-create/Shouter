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
- Repository and branch inventory inspected.
- Unity Editor/Android module are not installed in the current execution environment.
- Unity Personal entitlement activation without a `UNITY_LICENSE` secret is validated on GameCI v6.
- The previous custom-method jobs are stuck in the Unity Builder step and have no artifacts.
- The Unity version change is committed, but its run is also stuck at the Unity Builder step; do not claim the upgrade fixed the CI hang.
- Android APK build remains pending; no APK is claimed until a successful workflow artifact is verified.


## Secret exposure audit (2026-12-22)
- [x] Inspected the current tracked file trees across all 8 repository branches; no high-confidence credential patterns, private-key blocks, credential-bearing URLs, or plaintext credential assignments were found.
- [x] Inspected the reachable commit diffs across all listed branch histories; no high-confidence GitHub/AWS/Google/Slack/JWT tokens, private keys, or hardcoded password/token assignments were detected.
- [x] Inspected the three completed Unity-related GitHub Actions job logs available to the connector; no matching credential patterns were detected. GitHub's log output masked the workflow's `UNITY_EMAIL`, `UNITY_PASSWORD`, and built-in `GITHUB_TOKEN` values.
- [x] Inspected PR #4 metadata and discussion; no credential patterns or secret literals were found.
- [x] Confirmed the Unity license entitlement generated in the runner was not present in the tracked repository trees or artifacts returned for the checked build runs.
- [ ] GitHub Secret Scanning alert state could not be read through the available GitHub connector (the endpoint is not exposed); repository secret values are intentionally unreadable. The audit therefore establishes no evidence of exposure in accessible repository content/logs, not a guarantee about inaccessible settings or active-run logs.
- [ ] The three still-running Unity jobs have unavailable log archives (`BlobNotFound`); inspect their logs if GitHub makes them available after completion. No evidence of a leak has been found so far, so no credential rotation or history rewrite was performed.
