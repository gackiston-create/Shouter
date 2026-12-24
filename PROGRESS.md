# Shouter progress

Last updated: 2026-12-24

## Current source of truth
- Follow the user's complete `bodycam_master_prompt_v3.md` requirements: preserve the existing map layout, use exactly one authored gun and one character, keep Unity 6.3.31f1 + URP, and prioritize the first-person vertical slice.
- Detailed historical milestones and validation notes remain in `PLAN.md`.

## Completed in this pass
- Read the complete master prompt from the attached Markdown file.
- Verified the repository's pinned editor and URP package: Unity 6000.3.31f1, URP 17.3.0. No editor or render-pipeline upgrade was made.
- Inspected the user's `M4_Carbine_Unity_v4.zip`: FBX, 13 PNG textures, a reticle, and a supplied Editor setup script are present. The texture atlases are 4096×4096; reticle is 1024×1024.
- Read the supplied Persian model notes: metre units, muzzle along +Z, root at the right-hand grip, separate magazine/bolt/charging handle/dust cover/trigger/selector/stock/attachments, and named muzzle/ejection/ADS/hand/magazine sockets.
- Added a Unity Editor importer that creates separate URP PBR materials for body, parts, and attachments, configures normal/metallic-smoothness/AO maps, preserves mesh hierarchy and source scale, and creates `Assets/Resources/M4_Carbine.prefab`.
- Added a compatibility prefab builder for the existing runtime loader's `Resources.Load("M4A1")` path. It creates a wrapper with a compensating transform so the source +Z axis and metre scale survive the existing loader transform.
- Added a runtime restoration component so the legacy controller's temporary generic material assignment does not permanently flatten the authored multi-material PBR finish.

## Blockers / not yet verified
- The 55.5 MB source ZIP is available in this conversation but has not been uploaded into the Git repository. The importer expects the complete source folder at `Assets/Art/Gun/M4_Carbine/`.
- The archive does not establish creator/license provenance. Do not redistribute or publish the model until its permission is confirmed and recorded in `CREDITS.md`.
- Unity Editor and Blender are not installed in this execution environment. No Unity import, compile, scene render, Android runtime, animation, or device-performance test has been performed for these commits.
- The existing first-person controller still lacks the final visible arms/hands, and the character/weapon animation gate is not passed.
- The repository's last recorded Android build/capture is not proof of the current visual state or a genuine 60 FPS experience.

## Next implementation order
1. Add the complete user-supplied source folder to `Assets/Art/Gun/M4_Carbine/` (FBX + all textures + attribution/license details).
2. Run `Shouter > Weapons > Build User M4 Carbine Prefab`, then `Shouter > Weapons > Build Legacy M4A1 Runtime Alias`.
3. Build the Android development APK and inspect a real gameplay capture for weapon orientation, scale, PBR materials, muzzle socket, and missing geometry. Fix the worst visible defect before proceeding.
4. Build and rig the single shared tactical character and derive the first-person arms from that same source; verify hand-to-grip alignment and animation deformation.
5. Continue the vertical slice: camera/aim decoupling, visible weapon handling, ballistics/casings, audio, combat AI, and the existing map's visual pass.
6. Measure actual Android frame timing and memory. Never label an encoded video as 60 FPS without checking unique frame timestamps.

- [x] Added a structural quality-gate menu command to report triangle/vertex counts, unique meshes, renderer/material slot health, UV presence, model bounds, and all documented sockets. This is a structural check only; it cannot substitute for visual, animation, or runtime review.
