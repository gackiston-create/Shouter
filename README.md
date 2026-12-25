# Shouter

Shouter is an Android-first tactical first-person shooter prototype with a bodycam presentation, built in Unity 6.3 LTS and URP.

## Current playable direction

The first combat slice takes place in a dark industrial facility. It combines grounded first-person movement, a weighted rifle viewmodel, magazine and reload handling, movement-sensitive shot spread, spring-based weapon inertia, coupled camera recoil, and non-graphic hit/defeat feedback.

The Android build pipeline generates a rigged CC0 MakeHuman field operator, adds a pixelated privacy mask in Blender, imports the resulting FBX, and then builds the Unity scene and APK. The human model and its animation quality must be reviewed before the prototype is accepted as polished.

## Open in Unity

1. Open this repository as a Unity project using Unity 6.3 LTS with Android Build Support.
2. Open **Shouter > Create First Playable Scene** from the Unity menu.
3. Press Play.

The Android build method regenerates and validates the scene before building, so current gameplay code and the generated opponent are included.

## Controls

- Desktop: WASD to move, mouse to look, left mouse button to fire, R to reload, Shift to sprint, and C or Ctrl to crouch.
- Touch: left side to move, right side to look; on-screen FIRE, RELOAD, SPRINT, and CROUCH/STAND controls are provided.

## Android build

GitHub Actions uses GameCI v6. The tested Unity Personal activation path uses the account email/password secrets and successfully activated an entitlement without a `UNITY_LICENSE` secret. Secret values must remain in GitHub Actions settings and must never be added to source files.

The workflow uploads the debug APK as `Shouter-Android-APK`, the character review image as `Shouter-Field-Operator-Review`, and the Unity Editor log as `Shouter-Unity-Diagnostics`. A build is not considered complete until the APK artifact is present and verified.
