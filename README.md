# Shouter

Shouter is an **offline, Android-first tactical first-person shooter prototype** built with Unity 6.3.31f1 and URP 17.3.0. Its target direction is a restrained, grounded bodycam presentation rather than an arcade HUD.

## Current prototype

The current repository contains a generated 1 km² outdoor urban/woodland world, a user-supplied M4 Carbine model, a generated CC0 tactical humanoid opponent, basic first-person movement, firing/reload handling, an objective/health/REC HUD and an Android CI build/smoke-test workflow.

This is still a prototype. It does not yet include every feature in the v7 master specification: the full player body and hands, complete menus/modes, full tactical health/medicine, ballistic penetration, advanced enemy AI, animation catalog, baked lighting, measured phone performance and release AAB are not yet accepted. See `PROGRESS.md` and `BLOCKERS.md`.

## Open in Unity

1. Open this repository with **Unity 6000.3.31f1** and Android Build Support.
2. Select **Shouter > Create First Playable Scene**.
3. Press **Play** in the Editor.

The Android workflow regenerates the first playable scene, imports the user-provided M4 model and generated humanoid, builds a development APK, and runs its current automated emulator smoke test.

## Current controls

**Desktop (Editor):**
- WASD — move
- Mouse — look
- Left mouse — fire
- Right mouse — aim down sights
- R — reload
- Shift — sprint
- C or Ctrl — crouch

**Touch (current basic prototype):**
- Left side — floating movement joystick
- Right side — drag to look
- FIRE — hold to shoot
- RELOAD — reload
- SPRINT — hold to sprint
- CROUCH/STAND — toggle stance
- ADS — hold to aim down sights

Not all v7 controls are implemented yet. There is no numeric ammunition HUD or centre reticle.

## Build artifacts

GitHub Actions currently produces a **development APK** for testing, including x86_64 for the Android emulator. A release-only ARM64 APK and Android App Bundle (AAB) are still required by the v7 specification and are not yet available.

Unity Personal activation in the repository's tested GameCI v6 workflow succeeded using the configured account secrets; secret values must remain in GitHub Actions settings and must never be copied into source files.

## Project records

- `PLAN.md` — v7 phase plan.
- `PROGRESS.md` — requirement-by-requirement evidence status.
- `DECISIONS.md` — autonomous technical/design decisions.
- `BLOCKERS.md` — unmet requirements and access/evidence blockers.
- `PHONE_TEST.md` — physical device/performance test record.
- `CREDITS.md` — external asset sources and licences.
- `SCRIPT_AUDIT.md` — current script inventory and keep/replace decisions.
