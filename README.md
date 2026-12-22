# Shouter

Shouter is an Android-first, first-person 3D exploration prototype built with Unity 6 LTS and URP.

## Current playable slice
Explore a compact atmospheric facility, move with touch controls (or WASD + mouse in the Editor), and scan the luminous environmental markers to complete the objective.

## Open in Unity
1. Install Unity 6 LTS with the Android Build Support module.
2. Open this repository as a Unity project.
3. Open **Shouter > Create First Playable Scene** from the Unity menu.
4. Press Play. In the Editor, use WASD, mouse look, and Space to scan.

## Android build
The GitHub Actions workflow builds a debug APK and uploads it as an Actions artifact. GameCI's Personal-license workflow requires UNITY_LICENSE in addition to UNITY_EMAIL and UNITY_PASSWORD. Never put credentials in source files or chat.

## Controls
- Desktop: WASD to move, mouse to look, Space to scan.
- Touch: left side to move, right side to look, SCAN button to mark a target.
