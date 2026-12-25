# Existing script inventory and keep/replace decisions

This inventory is for the currently accessible `main` tree at the v7 audit. Decisions are based on the v7 document only.

## Unity C# scripts

| Script | Current responsibility | Decision | Rationale / target |
|---|---|---|---|
| `Assets/Editor/FieldOperatorModelPostprocessor.cs` | Imports the generated FieldOperator as a Humanoid with clips and remaps materials to URP Lit. | **Keep, then improve** | It is part of the one-character asset pipeline. Extend with explicit rig/clip/LOD validation; do not make a second human model. |
| `Assets/Editor/FirstPlayableSceneMenu.cs` | Adds the `Shouter/Create First Playable Scene` editor menu item. | **Keep temporarily** | Useful editor convenience; the final game flow must be Boot → menu → mode → play and must not depend on this menu at runtime. |
| `Assets/Editor/ShouterBuild.cs` | Generates URP assets, first playable scene, combatant, persistent runtime assets and Android development build. | **Keep, refactor** | It is the reproducible CI entry point, but scene/runtime responsibilities must move into the specified Boot/services and per-scene content. |
| `Assets/Editor/ShouterM4Audit.cs` | Inspects the imported user M4 via Unity, counts mesh/material/UV data and creates turntable/wire/UV images. | **Keep** | Non-destructive audit of the actual asset consumed by the game. It must pass CI and be visually reviewed before the M4 quality gate is marked. |
| `Assets/Editor/ShouterM4CarbineSetup.cs` | Imports the user FBX into a Resources prefab, maps materials, validates nodes, and checks scale. | **Keep, remove prohibited reticle application** | The original M4 is mandatory and must not be rebuilt. Preserve geometry and helpers; only permitted small upgrades and PBR work may be applied. |
| `Assets/Scripts/Gameplay/BodycamCameraEffects.cs` | Applies camera sway/bob/roll/noise and FOV smoothing. | **Keep, rewrite internals** | Keep the bodycam-specific camera driver but replace simple sine-only motion with the prescribed springs, foot-contact impulses, camera mount and comfort scaling. |
| `Assets/Scripts/Gameplay/BodycamHUD.cs` | Draws a basic OnGUI REC/objective/health/control HUD. | **Replace** | OnGUI is not the required professional uGUI/TMP/SDF screen and layout system. The reticle and ammunition readouts have already been removed; keep that prohibition in the replacement. |
| `Assets/Scripts/Gameplay/BodycamLensDriver.cs` | Loads lens material/settings, drives 30 Hz noise and yaw-derived rolling shutter. | **Keep, integrate** | This is the v7 single-pass lens controller; migrate under the Camera module and add saved live comfort/quality settings. |
| `Assets/Scripts/Gameplay/CombatTarget.cs` | Applies scalar damage, hit flash and a simple defeat pose to the enemy. | **Replace** | The v7 system requires IDamageable, seven body zones, WoundEvent, reactions, ragdoll and shared enemy/player health behaviour. |
| `Assets/Scripts/Gameplay/FieldOperatorPatrol.cs` | Waypoint patrol, range-based player detection, direct chase and hitscan attacks. | **Replace** | Replace with NavMesh and the specified Patrol/Suspicious/Investigate/Combat/TakeCover/Treat/Flank/Search state machine, hearing, cover and squad logic. |
| `Assets/Scripts/Gameplay/FirstPersonExplorer.cs` | CharacterController movement, look input, crouch/sprint, target discovery and desktop input. | **Replace/refactor** | Keep CharacterController only if it passes the v7 movement tests. Split player state, locomotion, camera and Input System into dedicated modules. |
| `Assets/Scripts/Gameplay/M4CarbinePartAnimator.cs` | Drives the supplied M4's trigger/bolt/magazine and ejects generated casings during firing. | **Keep, expand** | Existing source part separation is useful; add proper state-machine events, casing physics, chamber/magazine state and tested hand interactions. |
| `Assets/Scripts/Gameplay/OutdoorWorldBuilder.cs` | Creates the current outdoor street/buildings/forest and runtime materials/fog. | **Keep, refactor** | Retain current layout as the only available map baseline; improve actual existing surfaces, materials and baking without moving paths/cover. The provided original map is currently unavailable. |
| `Assets/Scripts/Gameplay/PlayerVitals.cs` | Scalar 100 HP with a short damage lockout. | **Replace** | Inadequate for the v7 body-part, bleed, fracture, pain and medical inventory model. |
| `Assets/Scripts/Gameplay/RuntimeWorldBuilder.cs` | Creates camera, player, gun, HUD, target and runtime outdoor world. | **Keep only as a migration bridge** | Its scene composition should be replaced by prefabs and Boot/Map scene loading; the gun must no longer be parented directly to the camera. |
| `Assets/Scripts/Gameplay/ScanTarget.cs` | Prototype scan marker and scan count/interaction. | **Replace/remove** | The v7 mode list does not specify a scanning mission. Convert required target behaviour to Range/Mode target interfaces; do not keep an unrelated scan mechanic. |
| `Assets/Scripts/Gameplay/ShouterTestBridge.cs` | Development-only TCP bridge for move/look/fire/reload/state commands. | **Keep, expand** | It is a useful host-side TestDriver connection. It must inject through the same Input System action path as human input and expose deterministic scenario state; current direct calls are insufficient. |
| `Assets/Scripts/Gameplay/TouchInputBridge.cs` | Legacy touch movement/look ownership and HUD hit testing. | **Replace** | v7 requires the Input System and at least five independent finger owners, scaled look sensitivity, fire-drag aim, optional gyro and input buffering. |
| `Assets/Scripts/Gameplay/WeaponController.cs` | M4 viewmodel, ammo counters/state, camera-origin hitscan, fire, reload and pooled impacts. | **Replace/refactor** | Keep weapon-specific visual linkage but create the Ready/Firing/Reloading/Checking/Sprinting/Switching state machine, WeaponData/AmmoData, chamber + magazine state, Muzzle-origin projectile physics and penetration. The SphereCollider-dependent hit effect was removed. |
| `Assets/Shaders/BodycamLens.shader` | Single full-screen pass for distortion, CA, sharpen, grain, vignette and lens blood. | **Keep, verify/polish** | It implements the v7 custom lens look; validate compilation, Render Graph path, Android visual result and GPU budget. |
| `Assets/_Game/Scripts/Core/BodycamSettings.cs` | Low/Medium/High lens presets. | **Keep, expand** | Extend with the complete BodycamSettings and user comfort controls after validating the current lens profile. |

## Blender and host-side scripts

| Script | Current responsibility | Decision | Rationale / target |
|---|---|---|---|
| `tools/blender/inspect_human_asset.py` | Inspects generated humanoid meshes, armature, actions and creates diagnostic renders. | **Keep** | Use to verify the single shared character source and its rig/clip structure. |
| `tools/blender/inspect_m4_carbine.py` | Attempts to import and render the user M4 in Blender. | **Retire from CI / replace** | Blender 5.2.5 reports the input FBX is ASCII and unsupported. The Unity-native audit now inspects the exact imported model instead; this Blender script must not be used by the build. |
| `tools/blender/process_field_operator.py` | Processes the generated MakeHuman/GLB character, adds face privacy mask and tactical accessories, exports FBX. | **Keep, improve** | Reuse the one CC0 human source; improve real clothing, rig topology, LODs, first-person arms and the v7 deformation/animation gate. |
| `tools/blender/process_m4a1.py` | Exports a CC0 fallback M4A1 if the user model is missing. | **Keep only as a conditional fallback until policy review** | Current user M4 is present, so this fallback is not used. Ensure it can never replace or redesign the user's M4. |
| `tools/blender/smoke_test.py` | Basic Blender scene/render availability check. | **Keep as CI toolchain smoke test only** | It validates the Blender runner, not game quality or the final asset gate. |
| `tools/mobile-agent/run_combat_bridge_test.py` | Moves, turns vertically, fires five shots, and reloads through the TCP bridge. | **Keep, expand** | Add horizontal yaw, ADS, crouch/sprint, reload interruption and scenario/state assertions; current test does not cover the v7 range of actions or five-touch Input System path. |

## Configuration inventory

- `Packages/manifest.json`: Keep current Unity/URP dependencies pinned; add Input System/TMP only as explicit v7 requirements are implemented and tested. Current Input System package is absent.
- `tools/character/package.json`: Keep pinned CC0 human generation dependencies; verify changes against the lockfile.
- `ProjectSettings/ProjectVersion.txt`: Keep unchanged at Unity 6000.3.31f1.
- `.mcp.json`: Keep as development integration configuration; it is not shipped game runtime code.
- No committed `.asmdef` files or complete v7 scene hierarchy currently exist.

This list deliberately distinguishes temporary prototype code from code that is suitable for the final architecture.
