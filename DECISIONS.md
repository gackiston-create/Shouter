# Decisions — Bodycam Master Prompt v7

This file records implementation choices made under the autonomous rule in the sole specification, `bodycam_master_prompt_v7.md`. Earlier design prompts and previous project notes are not authoritative.

## Project and repository

- The accepted Unity editor remains **6000.3.31f1** and URP remains **17.3.0**. No editor upgrade or render-pipeline migration is permitted.
- Development continues on the existing `main` branch. Each independently working source change is committed so it can be reverted.
- The current CI-generated scene remains the build entry point until a dedicated Boot/Menu/Map scene flow can be introduced and verified.
- The existing outdoor 1 km² layout is retained as the current world baseline. No path or cover positions are intentionally moved.
- The v7 document says the supplied map must be kept. The supplied source map is not present in the accessible repository, so the existing generated world is retained rather than inventing a replacement layout.

## Models and licensing

- The user-provided M4 Carbine remains the source model. It is not replaced, redesigned, or rebuilt. Diagnostic work uses an instantiated copy and leaves the FBX source unchanged.
- The supplied FBX is ASCII. The installed Blender 5.2.5 importer rejects ASCII FBX, so M4 mesh inspection and diagnostic rendering were moved to Unity's native FBX importer. No paid converter is used.
- The model's caliber will not be assumed from its filename or earlier prototype settings. It remains unverified until bore diameter and magazine width can be measured.
- One CC0 MakeHuman/3d-gen-TU generated tactical human is retained as the single shared character source. It is not duplicated as separate player/enemy designs. Its current runtime use is enemy-only; first-person full-body/arm use remains incomplete.
- No new third-party art or audio is imported without a verified CC0/permissive licence. The user-supplied weapon is identified as user-provided; no new licence claim is made for it.

## Rendering and camera

- Android baseline target is 30 FPS; higher-quality devices may be set to 60 only after measurement.
- Mobile build configuration uses Linear color space, IL2CPP, ARM64 release, Vulkan first and OpenGL ES 3 fallback. Development automation includes x86_64 to support the CI emulator.
- URP is configured for HDR, 2× MSAA, 0.85 render scale, SRP Batcher, 2048 main-light shadow map, two cascades, 30 m shadow distance, and up to four additional pixel lights per object. The Android GLES profile currently uses standard Forward (not Forward+) after the Forward+ Lit shader exceeded the emulator's fragment-uniform limit; Forward passed the next Android smoke.
- Depth and opaque textures stay disabled unless a tested feature needs them.
- Bodycam colour grading lives in the global Volume; lens distortion, chromatic aberration, vignette and grain are implemented in a single custom Full Screen Pass after post-processing. This prevents duplicating the same effects in URP post-processing.
- The custom lens pass uses a deterministic generated 256×256 repeating noise texture, with a 30 Hz offset and a yaw-derived rolling-shutter term. Low/Medium/High lens values are held in a BodycamSettings ScriptableObject.
- The M4 sight point is used for a basic ADS alignment; mobile ADS is presented as an explicit button and is excluded from look-touch ownership.

## Gameplay and HUD

- All prohibited centre reticles, crosshairs, hit markers and ammunition HUD readouts have been removed from the current HUD implementation.
- Ammunition remains represented by weapon state/animation and controls, not on-screen numeric HUD.
- The former per-shot SphereCollider-dependent impact primitive was replaced with a collider-free, pooled mesh effect after the Android runtime logged a missing SphereCollider class under stripping.
- The existing touch implementation remains a legacy-input fallback. The Input System package is not currently installed; a migration will not be claimed as complete until its package, actions and device tests are present.
- The existing CharacterController remains the movement primitive. Walk, sprint, crouch and basic acceleration values were moved toward v7 values, but measured 30/60 FPS parity is still required.

## Visual review findings and next corrective choices

- The field-operator preview (artifact `17843910771`) failed its visual gate. The source script selects every armature bone whose name contains `hand`; this includes each finger joint, not just the two palm bones. The next character pass must attach one glove to each exact palm/hand bone in bone-local space, never generate a sphere/accessory for each finger joint.
- The current face treatment is a high-contrast checkerboard panel. Replace it with a fitted matte fabric balaclava and a restrained eye opening; no pixelated privacy mosaic will remain in the game asset.
- The M4 diagnostic images are created during the Unity Editor build, but the existing character-review upload step runs before Unity. A separate post-Unity upload step is required before M4 diagnostic renders can be reviewed and accepted.

## Character review — successful render budget, failed glove fit

- Run `51776797197` completed all eight 384×512 turntable images plus the full-resolution 768×1024 front preview; the artifact contains all nine images and both diagnostic reports. This verifies the render-budget correction in B33.
- Visual inspection of artifact `17844253707` shows the new eye-slit face covering has replaced the checkerboard, but both glove props remain detached. The report's `LeftHand`/`RightHand` anchor positions are ±0.7391 m on the horizontal axis, which does not match the visible palm locations.
- Do not adjust those anchors by an arbitrary guessed offset. The next correction will derive each palm centre and extents from source mesh vertices weighted to the exact hand vertex group, transformed through the mesh object's world matrix. If the source mesh does not expose usable hand weights, the diagnostic report will state that explicitly rather than adding another floating prop.
- The balaclava still needs a more convincing fabric surface; add low-amplitude textile normal/roughness variation only after the fit is stable.
- This remains a source-art quality defect, not a Unity build or rendering defect.
 
## Audit and verification policy

- Unity's imported M4 prefab is the audit source because that is the asset actually consumed by the game. Audit copies and preview scenes are transient; the original FBX is never modified.
- Mesh boundary-edge counts from Unity index buffers are diagnostic indicators only: split UV/seam vertices can inflate open-edge counts and do not replace a Blender manifold review.
- A build success is not a playable-performance pass. SwiftShader emulator timing is not treated as physical Android performance.
- Requirements with no implementation or insufficient evidence are recorded as blocked in `BLOCKERS.md`; they are not labelled complete because code was written.
- The final AAB and APK are separate deliverables. The existing CI workflow currently builds a development APK only; release ARM64 APK and AAB still need explicit build targets and verification.

## 2026-12-25 — Character and weapon visual corrections

- The character preview in artifact 17843910771 failed the visual gate: glove props were visibly detached and the face used a checkerboard privacy panel.
- Blender's previous `contains("hand")` selection was too broad and could also select finger joints. The replacement filters the exact left/right palm bones, places one small glove on each palm and takes the glove rotation from that bone's rest transform. The generated CC0 source remains a single shared character.
- The checkerboard panel is removed. A curved, matte cloth balaclava with an open eye slit is generated on the head bone. Eight 45-degree turntable views are rendered for review.
- The M4 remains the user-provided model. Reticle-named objects and material submeshes are suppressed, matching the specification's no-reticle requirement.
- Unity-generated M4 diagnostic images are uploaded after Unity finishes, not in the earlier pre-Unity character upload step.
- These source-level corrections remain in progress until a fresh CI build and artifact review pass.

## 2026-12-25 — Blender review render timeout

- Run `51775159850` exceeded the 10-minute CI limit during the eight-angle full-resolution character turntable. The log recorded the seventh image at 09:08 into the step; no artifact was uploaded, and no FBX/Unity/emulator output was produced.
- The 768×1024 front beauty preview remains full resolution. The eight review angles are reduced to 50% resolution (384×512), which is sufficient for checking silhouette, accessory placement and overall fit without changing the model geometry or materials.
- Character-review artifact upload now runs even after a failed Blender step and warns about missing files, so partial review evidence is not discarded. M4 diagnostics remain in their separate post-Unity artifact.
- This decision does not close B32 or verify the character. The next successful CI run and visual review are required.
- The first half-resolution pass alone is still too slow on the available headless runner: run `51775159850` consumed over nine minutes for seven turntable images. Blender 5.2's documented `SceneEEVEE.taa_render_samples` property is now set to 24 for the hero preview and 8 for half-resolution turntable images, reducing temporal samples without changing source geometry. The balaclava surface winding was also reversed so its front-facing normals point outward along the character's forward axis.


## 2026-12-25 — Second character visual review

- Inspected all eight turntable outputs and the full-resolution front preview in artifact `17844253707`. All 8 angles and both reports exist; FBX export completed with 8,319,116 bytes. The sample-count reduction to 24 for the hero image and 8 for half-resolution review angles, plus the 50% turntable scale, resolved the previous Blender 10-minute timeout. Close B33 as verified for this Blender render/export gate only; Unity and device build gates remain separate.
- The balaclava replaced the checkerboard and the preview shows a visible eye slit, but the result is still too bulky/round to read as cloth. Refit it closer to the lower face and add subtle textile roughness/structure rather than treating this as accepted.
- The hand-bone filter correctly generates exactly two props, but their measured anchors are at x=±0.7391 m, z=1.4283 m, visibly near the shoulders; the model's actual hands remain bare in the image. The next iteration will place accessories from evaluated skinned mesh vertices weighted to each palm vertex group, then convert the result into the corresponding pose-bone local space. This is preferred over guessing bone endpoints or applying another arbitrary offset.


## 2026-12-25 — URP M4 audit and Android startup validation

- Unity 6000.3 / URP 17.3 documents `RenderPipeline.StandardRequest` as the supported off-loop render path for a complete URP camera stack, and requires a Base Camera. The M4 audit therefore uses a UniversalAdditionalCameraData Base Camera, checks `SupportsRenderRequest`, and invokes `SubmitRenderRequest` instead of `Camera.Render()`. The official package-version manual also shows the same API and a sequential request workflow.
- Black, duplicate turntable images are never acceptable evidence. Each rendered image must exceed a minimum luminance variance and foreground coverage; all eight turntable PNG SHA-256 values must be unique. The wireframe output is produced by projecting the imported FBX triangle edges into a CPU raster image, avoiding the unsupported assumption that GL.wireframe will affect SRP renders.
- The existing M4 FBX remains the only source weapon. Six standardized aliases are added in the saved prefab only, linked to the existing Muzzle_Point, Eject_Point, Aim_Point, RightHand_IK, LeftHand_IK and Magazine_Socket nodes.
- The Android smoke screenshot from run 51776797197 was covered by a Pixel Launcher ANR dialog even though Shouter remained the top resumed activity. The old bright-pixel threshold did not identify this system dialog and incorrectly described it as an Immersive Mode prompt. The smoke script now uses uiautomator XML to find the exact dialog and taps its actual Wait button only when Shouter remains foreground. General unresolved overlay checks remain enabled.
- All changes in this record remain source-level and await a fresh successful Unity build, M4 image review and Android combat bridge run.


## 2026-12-25 — Wireframe helper preflight

- Static review found and fixed an omitted `edgePixels` argument in the third projected triangle-edge call. The original source change is kept as a separate reversible commit; the next CI run will validate compilation and the rendering path.


## 2026-12-25 — PreviewScene is isolated, not active

- Run `51788714946` verified the M4 FBX import, prefab creation, reticle suppression (one reticle submesh removed), six aliases and scale checks, then failed exactly at `SceneManager.SetActiveScene(previewScene)`. Unity's PreviewScene API rejects activation through SceneManager.
- The audit must not activate or restore a PreviewScene. It keeps the Shouter build scene active, instantiates all audit objects into the isolated preview scene and asks URP to render from the Base Camera with StandardRequest. This preserves the user's generated game scene and keeps audit content isolated.
- The Unity log showed `RightHand_IK` at model origin while `LeftHand_IK` has a nonzero transform. The alias is not accepted as a correct hand grip based only on node existence. The report now records positions/rotations for all found socket nodes and warns when a hand-grip alias is at root origin. The next visual audit must guide any prefab-only placement correction.
- No Unity build or M4 render is marked successful from run 51788714946; it failed before the render step.


## 2026-12-25 — Camera.scene must target PreviewScene explicitly

- Run `51789891761` proved the PreviewScene activation issue was removed, but the camera rendered only its dark clear colour. The first capture failed the mandatory variance/coverage check: mean 0.0176, stddev 0.0051, foreground coverage 0.0000.
- Unity's `Camera.scene` property is specifically supported for scenes created by `EditorSceneManager.NewPreviewScene` and makes the camera render only that scene's contents. Therefore the audit camera now assigns `camera.scene = previewScene` explicitly after moving its GameObject.
- The PreviewScene itself is the isolation boundary; the audit camera culling mask is set to all layers so renderers on nested prefab child layers are not inadvertently excluded. Before rendering, the audit asserts the camera scene and logs enabled renderer count/layer IDs. Blank-capture validation remains strict.
- B36 (invalid PreviewScene activation) is resolved; B38 (PreviewScene camera did not target scene contents) remains open until the new artifact passes image inspection.


## 2026-12-25 — Mobile GLES fallback from Forward+ to Forward

- Run `51791218674` built the game with 0 errors and 1 warning and passed M4 image generation. Android smoke reached app launch but never reached the TCP gameplay bridge. Logcat showed repeated URP/Lit GLSL link errors stating `Fragment shader active uniforms exceed GL_MAX_FRAGMENT_UNIFORM_VECTORS (261)`; the screen was black. Shouter was not crashing: its PID existed and its Unity Activity remained resumed.
- Change the mobile renderer data to `RenderingMode.Forward` as a measured compatibility fallback. This keeps the same Unity 6000.3 / URP 17.3 versions and retains per-pixel PBR/Lit materials. Keep the four additional-light cap in the first experiment to isolate the renderer-mode effect. Record explicit mode and additional-light diagnostics at build time.
- Do not mark the Android runtime gate verified from the Editor build or M4 artifact. Require a fresh Android 15 smoke with no Lit shader link errors, a nonblack gameplay frame and successful combat bridge assertions. If Forward still exceeds the limit, reduce additional lights in a separate iteration.
- The Pixel Launcher ANR persisted after two targeted Wait-button taps and SwiftShader also reported invalid colour-buffer binding. Treat it as a separate B40 follow-up, but first remove the game's GLES shader compile failure because it also makes the screen black.


## 2026-12-25 — Forward renderer passes Android GLES and combat smoke

- Run `51795164915` verified the Forward fallback on Android 15 / SwiftShader: no URP/Lit fragment-uniform-overflow errors, no Pixel Launcher ANR, valid visible 1280×720 gameplay frames and successful ADB bridge connection.
- Basic gameplay TestDriver passed: movement 5.867 m; vertical pitch 2.94°; 5 rounds fired; target health 100→0; reload magazine 25→30 and reserve 120→115; player remained alive at 52/100. The current test does not yet verify horizontal yaw or ADS, which are added next.
- This is a smoke/logic pass only, not a performance pass. Video capture recorded 43 frames over 18.0225 s (~2.38 FPS), with bridge values around 1.76–2.14 FPS. The CI emulator uses SwiftShader software rendering, so physical phone FPS remains unknown, but B04 stays open against the 30 FPS requirement.
- Standard Forward retains per-pixel PBR and the four-light cap. Do not return to Forward+ for this GLES path without evidence that it can link successfully on the target device class.
- The M4 visual audit again passed eight unique/nonblank images and wireframe; the original user FBX remains unchanged. Its right grip helper is still at the origin. Correct only the generated prefab alias to the measured PistolGrip mesh-bounds centre; preserve original source nodes.


## 2026-12-26 — Evidence-led glove anchor correction

- Run `51836171124` passed the complete configured CI workflow, including a separate clean ARM64 release APK content audit and Android 15 emulator combat smoke. This verifies the current build pipeline and limited test scenario only; it does not satisfy the full v7 game acceptance.
- The release APK is 34,766,570 bytes and contains 462 entries. The audit found only `arm64-v8a`, required IL2CPP/Unity native libraries, and no x86 or TestBridge-named entry. The interactive smoke used the separate development APK, not this release package.
- The extended smoke verifies ADS FOV narrowing (70°→60.014°), horizontal yaw (3.675°), 5.867 m movement, 2.94° pitch, enemy defeat and reload. SwiftShader telemetry remains near 2 FPS and is not representative of physical Android performance.
- The latest character render showed both glove props still detached. Inspection of the script identified the flawed assumption: the armature rest-bone head coordinates do not match the evaluated skinned mesh space for this imported GLB. The replacement computes a weighted centroid from evaluated mesh vertices assigned to each exact palm vertex group and hard-fails if reliable vertices are unavailable. This is pending fresh CI and visual confirmation; no character visual pass is claimed.


## 2026-12-26 — Use skinned hand polygons for glove surface

- The preview from run `51894298366` confirmed that two iterations of separately parented glove spheres remained visibly detached. The accessory-transform approach is abandoned.
- New commit `db265af8bee614ff9c6ff429d5a28857741a44bd` creates gloves by assigning the charcoal material directly to hand polygons whose vertices are weighted at least 0.20 to the corresponding palm vertex group. This keeps the gloves on the original skinned/deforming hand surface. Strict assertions require both left and right groups and at least four assigned faces per hand.
- Run `51895780194` must pass Blender processing, Unity build and fresh visual review before B32 can be closed. No success is assumed in advance.


## 2026-12-26 — Fitted skinned gloves visually confirmed in Blender

- Commit `56a0fdf9237885b4a5d5a0e57c24e204b302c3a7` includes palm plus all descendant finger/thumb vertex groups when assigning the glove material.
- Run `51897056676` produced report artifact `17892103106`: 3,244 faces assigned for each hand. The close-up render shows full dark coverage across both palms and fingers without separate accessory props.
- Accept only the Blender-side appearance for now. Unity import, animation deformation, Android smoke and release APK still require fresh verification.


## Decision — realistic head proportions and faction readability (2026-12-26)

- Do not shrink the entire humanoid: preserve the generated 1.80 m body scale and adjust only the Humanoid head bone conservatively (0.90 X/Z, 0.92 Y) so helmet and face covering follow the corrected silhouette.
- Do not tint the full uniform with team colours. Use physically fitted upper-arm bands, muted blue for Friendly and muted red for Hostile, so faction recognition is immediate without making the tactical character look arcade-like.
- Keep the identity reusable for future friendly AI; the current encounter remains Hostile.


## Decision — second character readability refinement (2026-12-26)

- The first Android build and combat smoke test passed, but visual review suggested the helmet silhouette still read too large. Tighten only the Humanoid head bone to 0.82 X/Z and 0.84 Y; keep the rest of the model scale unchanged.
- Increase armband torus radius and tube thickness modestly, and move it slightly down the upper arm to improve recognition without tinting the uniform.
- Do not scale the whole model to compensate for the imported renderer bounds: retain the existing character controller and model scale until a focused close-up proves an import-scale defect.


## Camera rig and HUD layout decisions — 2026-12-26

- Build a stable hierarchy Player → BodyMount → CameraMotion → Camera; put WeaponPivot beside the Camera under CameraMotion. This keeps the gun independent of the Camera transform while preserving shared body/camera motion and camera-forward ballistics.
- The current project has no player Humanoid mesh or chest bone. Use the root-mounted BodyMount as a clearly temporary fallback; never claim it is chest-mounted. Close the chest-mount gate only after the actual player body and Animator expose a valid chest bone.
- Use spring-damped impulses for foot contacts rather than a continuous sine bob. Keep the movement-triggered foot contact as an approximation until real foot animation events exist.
- Store camera tuning in the existing BodycamSettings asset. Keep touch layout in normalized JSON so it survives resolution/aspect-ratio changes; clamp rendered controls to the device safe area.
- Do not expose nonfunctional Heal/Interact/FireMode/Pause actions as live default buttons. They remain hidden but selectable in the layout editor until their gameplay systems exist.
- The touch layout editor is an interim IMGUI implementation within the existing HUD, not the final v7 uGUI/TMP/SVG UI architecture. Preserve the existing HUD until a full screen-flow replacement can be tested.


## Camera fall, wall proximity and emulator editor test — 2026-12-26

- On player death, detach the complete CameraMotion rig (including its WeaponPivot), apply a 1 kg Rigidbody and small spherical collision body, hold the fallen view for two seconds, then freeze it and show REC STOPPED. The detached rig reference is retained by the HUD so the recording state remains visible after detachment.
- Use SphereCastNonAlloc from the camera along its forward axis for wall proximity; ignore the player hierarchy and blend the weapon down/back over 0.15 seconds. Avoid per-frame allocations.
- Validate the layout editor on Android itself: open via the top-right HUD control, capture a screenshot, drag the default fire control to a new position, and capture the changed layout. This validates the touch path rather than relying only on desktop mouse events.


## 2026-12-26 camera and touch continuation status

- Feature branch: `feat/v7-camera-touch-finalization`; current implementation is not yet accepted or complete.
- Player and hostile now share the FieldOperator Humanoid source. The player's camera chest-bone reference and player-root calibration are serialized into the generated scene; BodyMount is calibrated to 1.40 m above the root with a 0.10 m forward offset and follows at 12 Hz.
- Footstep camera impulses now use left/right Humanoid foot-bone ground-contact transitions rather than distance-driven periodic bob. WeaponPivot is a sibling of CameraMotion under BodyMount; it follows camera motion through transform synchronization, while WeaponMotion retains independent spring offsets. Hitscan starts at the muzzle.
- Input System 1.20.2 and EnhancedTouch are added. The project enables both input backends; the touch bridge assigns independent ownership per finger, supports five simultaneous contacts, fire-drag aim, DPI-scaled look, floating joystick, sprint lock and optional gyro.
- Layout editing retains normalized JSON profiles, size/opacity/position controls, safe-area dragging, undo/reset/copy/snap/overlap handling and the new shooting-range round-trip (8 static + 4 moving targets).
- TestDriver now includes a virtual Input System touchscreen scenario for five simultaneous contacts and telemetry for chest-follow error, touch owners, range targets, wall blend and death-camera recording stop.
- The first main CI run `51917360140` completed Blender asset preparation but failed at C# compilation because `Gyroscope` was ambiguous between UnityEngine and Input System. The feature branch fixes this with an explicit `InputGyroscope` alias. No APK, Unity scene build, emulator install or gameplay test was produced by that failed run.
- Full Screen Space Overlay uGUI/SDF migration remains open; the current layout editor still uses OnGUI. Emulator and physical-device verification are still required before any feature is marked complete.


### Follow-up CI result — 2026-12-26

- Main workflow run `51918343447` reached Unity compilation and failed only in `ShouterTestBridge.cs`: eight newly added command responses had one extra level of backslash escaping, producing CS1002/CS1056. No scene build, APK or emulator session was produced.
- Corrected all eight response literals in feature branch commit `b168e74bdcfbffce28ea94327bb48f337ebc4f95`. The follow-up PR also corrects the virtual touch coordinate origin, exposes actual size/opacity/position state for acceptance, removes the extra fake preset, ignores the player's own hierarchy for muzzle raycasts, and adds foot-contact/weapon-sibling telemetry.
- This fix is source-reviewed only; it must pass the next Unity compile and emulator run before any acceptance claim.


### Third Unity compile attempt — 2026-12-26

- Main run `51919150809` passed the Blender character-processing stage and reached Unity C# compilation. It failed only on two null checks in `ShouterTestBridge.cs`: `Touchscreen` is a reference type but not a UnityEngine.Object, so Unity's overloaded `!` and `&&` truthiness operators are not available. The exact compiler errors were CS0023 and CS0019 at lines 219 and 290.
- Corrected both checks to explicit `virtualTouchscreen == null` / `!= null` tests in branch commit `87924c8211ff941f6ad866065169ea8a302de782`.
- The same follow-up PR also reduces the emulator-only automation APK to Mono x86_64 (the CI emulator ABI) and skips the duplicate M4 audit during that test build. The distributable build remains IL2CPP ARM64.
- No APK or emulator result was produced by run `51919150809`; the next main CI run must verify compilation and the complete acceptance script.


### Fourth Unity attempt — input preflight passed; backend corrected

- Run `51921310455` verified the separate Input System preflight: Unity logged `SHOUTER_INPUT_BACKENDS_CONFIGURED=Both`, exited, and the fresh build process logged `SHOUTER_INPUT_BACKENDS=Both`. The chest mount was bound to `Spine1`, the player model/animator loaded, the camera rig hierarchy validated, and the Android scene was generated.
- The automation build then failed with `UnityException: Target architecture not specified` after selecting Mono + x86_64. Unity's scripting-backend documentation lists Android Mono support for ARMv7 only; x86_64 requires IL2CPP. The test build is therefore changed to IL2CPP x86_64, while the distributable remains IL2CPP ARM64. M4 audit is skipped in the automation build because the workflow already performs it earlier.
- No APK or emulator test was produced by this run. Next CI must verify the IL2CPP x86_64 test APK, run the emulator acceptance script, then build/audit the ARM64 release.


## 2026-12-27 — Virtual touchscreen phase encoding

- Unity Input System's virtual `TouchControl.phase` is a one-byte control. The test bridge must queue `(byte)TouchPhase`, not the four-byte C# enum representation. Keep the virtual touchscreen state injection aligned to the control's declared byte width; do not change production touch ownership code to compensate for a test-driver serialization error.


## Decision — six-finger mobile control acceptance (2026-12-27)

- The user's explicit requirement supersedes the v7 five-finger count: Shouter must support and be tested with six simultaneous independent touches.
- The acceptance combination is movement joystick + fire-drag aiming + ADS + sprint + left lean + right lean. The test checks all six owners concurrently and verifies all are released cleanly.
- Add a dedicated 6-FINGER HUD preset; keep existing 2-, 3- and 4-finger presets available. Do not count a preset or source-code capability as completion without Android runtime verification.
- Work order is strict: HUD/six-finger first, bodycam camera second; no art tasks before both pass.

## Decision — six-touch hitbox separation (2026-12-27)

- The 6-FINGER Sprint control must not overlap the Joystick hitbox. The joystick hit-test has priority, so overlap can steal Sprint touches.
- Place Sprint at normalized x=0.26 for the 6-FINGER preset and keep the automation touch at the center of that button. Validate on the Android emulator before acceptance.


## 2026-12-27 — Select one camera integration line and correct aim ownership

- Use `fix/camera-touch-acceptance-closure` as the integration branch; do not merge the six-finger HUD branch into this pass. The selected line already contains camera chest-mount, foot self-collision, Animator AlwaysAnimate, IL2CPP x86_64 emulator, Input System preflight, and Pixel Launcher ANR fixes from older specialized branches.
- v7 dead-zone rule: the weapon leads. Hip yaw stays inside ±5° and pitch inside ±3°; ADS uses ±1°. The old code incorrectly applied residual hip yaw to CameraMotion. Keep residual aim on WeaponMotion and smooth the body/chest turn toward the camera goal at 0.12 s, respecting 360°/s walk and 180°/s sprint caps.
- Hitscan origin and direction both come from the Muzzle transform; camera-forward is only a fallback if a muzzle socket is absent.
- Imported visual bounds were 1.07 m despite 1.80 m gameplay capsules. Normalize both rendered humanoids uniformly to 1.80 m and align soles with parent ground anchors.
- Keep HUD layout and six-finger changes out of this pass. Camera-shake comfort is persisted and scales procedural shake; its user-facing slider remains part of the later settings/HUD pass.


## 2026-12-28 — Owner-directed Phase 1 requirements take precedence

The owner's latest eight-item defect report is the controlling design specification for the next playable-core milestone. The v7 document is supplemental technical guidance only; any conflicting HUD or gameplay requirement is superseded by the owner's explicit instruction.

- Priority: camera placement/behavior; coherent arms and weapon rig; walk vs sprint weapon poses; movement/peek/lean and weapon physics/recoil; enemy death ragdoll; redesigned, fully functional HUD settings.
- HUD requirements: square gear icon; black settings panel; white controls with centered black text; Save and Cancel; selected-control size percentage slider; opacity slider below size; camera sensitivity slider; live preview; durable persistence without an app restart; Cancel restores prior saved state.
- Keep camera aim independent from weapon aim where required, but use natural damped coupling, body response and physical weapon inertia. Diagnose the reported dry feel rather than assuming a single parameter is responsible.
- Map/environment redesign is explicitly deferred. Preserve current map assets/layout throughout this phase.
- Never merge a PR solely because it is marked mergeable; require successful build, Android runtime acceptance and visual review.


## 2026-12-28 — HUD settings interaction and persistence

- The former layout panel used GUILayout controls but its mobile touch router only supported dragging HUD controls; panel buttons/sliders had no explicit touch hit-testing. Replace that interaction path rather than relying on incidental OnGUI mouse emulation on Android.
- Treat layout editing as a transaction. Preview changes immediately in memory; Save persists the complete layout and sensitivity; Cancel restores the pre-edit snapshot. Never persist each drag/slider change before the user chooses Save.
- The gear entry point is a 44×44 scaled square with a centered gear glyph. The panel is black; button surfaces are white with centered black labels. The required three sliders are per-selected-control size, per-selected-control opacity and camera look sensitivity.
- Verify Save and Cancel using actual Android virtual touchscreen events, not only direct method calls.
