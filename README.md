# Shouter

Shouter is an Android-first, first-person atmospheric exploration prototype built with Unity 6.3 LTS and URP.

## Current playable direction

The first slice is a tense, realistic-feeling bodycam-style environmental survey inside a dark industrial facility. It focuses on grounded first-person locomotion, subtle camera inertia, practical lighting, post-processing, environmental detail, and a compact recording HUD. The gameplay loop is to move through the space and document six resonance markers.

This build is non-combat exploration: it does not include weapons, shooting, or gore.

## Open in Unity

1. Open this repository as a Unity project using Unity 6.3 LTS with Android Build Support.
2. Open **Shouter > Create First Playable Scene** from the Unity menu.
3. Press Play.

The Android build method regenerates and validates the scene before building, so recent procedural-world and HUD changes are included.

## Controls

- Desktop: WASD to move, mouse to look, Shift to sprint, C or Ctrl to crouch, Space to scan a focused marker.
- Touch: left side to move, right side to look; on-screen SPRINT, CROUCH/STAND, and SCAN controls are provided.

## Android build

GitHub Actions uses GameCI v6. The current tested Unity Personal activation path uses the account email/password secrets and successfully activated an entitlement without a `UNITY_LICENSE` secret. Secret values must remain in GitHub Actions settings and must never be added to source files.

The workflow uploads the debug APK as `Shouter-Android-APK` and the Unity Editor log as `Shouter-Unity-Diagnostics`. A build is not considered complete until the APK artifact is present and verified.
