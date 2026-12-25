#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Shouter.Gameplay;

namespace Shouter.Editor
{
    public static class ShouterBuild
    {
        public static void CreateFirstPlayableScene(bool enableAutomation = false)
        {
            const string scenePath = "Assets/Scenes/FirstPlayable.unity";
            Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureUniversalRenderPipeline();
            CleanupGeneratedAssets();
            ShouterM4CarbineSetup.BuildPrefab();
            RuntimeWorldBuilder.Build();
            const string operatorModel = "Assets/Characters/FieldOperator.fbx";
            if (File.Exists(operatorModel))
            {
                var operatorController = CreateFieldOperatorAnimatorController();
                var opponent = AddFieldOperator(operatorController);
                opponent.AddComponent<CombatTarget>();
                Debug.Log("SHOUTER_COMBATANT_READY humanoid=FieldOperator");
            }
            else
            {
                Debug.LogWarning("SHOUTER_COMBATANT_ASSET_MISSING; character generation artifact is required for the human opponent.");
            }
            if (enableAutomation)
            {
                var automationPlayer = GameObject.Find("Player");
                if (!automationPlayer)
                    throw new InvalidOperationException("Automation build requested but the Player object is missing.");
                if (!automationPlayer.GetComponent<ShouterTestBridge>())
                    automationPlayer.AddComponent<ShouterTestBridge>();
                Debug.Log("SHOUTER_AUTOMATION_BRIDGE_INCLUDED");
            }

            PersistGeneratedAssets();
            ValidateGeneratedScene();
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            Debug.Log("Shouter first playable scene generated and validated.");
        }


        private static void EnsureUniversalRenderPipeline()
        {
            const string settingsFolder = "Assets/Settings";
            const string rendererPath = settingsFolder + "/ShouterUniversalRenderer.asset";
            const string pipelinePath = settingsFolder + "/ShouterUniversalPipeline.asset";
            Directory.CreateDirectory(settingsFolder);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (!pipeline)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (!renderer)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    renderer.name = "Shouter Universal Renderer";
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                if (!pipeline)
                    throw new InvalidOperationException("Unity could not create the Shouter Universal Render Pipeline asset.");
                pipeline.name = "Shouter Universal Pipeline";
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            // The project intentionally uses URP. Assign both the default pipeline
            // and the active quality override so Android cannot silently fall back
            // to Built-in while runtime materials select URP shaders (or vice versa).
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();

            if (GraphicsSettings.currentRenderPipeline != pipeline)
                throw new InvalidOperationException("The Shouter URP asset was not selected as the active render pipeline.");

            EnsureRuntimeShadersIncluded();
            Debug.Log("SHOUTER_RENDER_PIPELINE=URP asset=" + pipeline.name +
                " renderer=" + pipeline.scriptableRenderer.GetType().Name);
        }

        private static void EnsureRuntimeShadersIncluded()
        {
            // RuntimeWorldBuilder creates materials with Shader.Find. Unity can strip
            // shaders that are only looked up by name, leaving Android builds magenta.
            // Keep only the small URP shaders this scene actually creates at runtime.
            string[] requiredShaders =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Unlit"
            };

            var graphicsSettings = AssetDatabase.LoadAssetAtPath<GraphicsSettings>(
                "ProjectSettings/GraphicsSettings.asset");
            if (!graphicsSettings)
                throw new InvalidOperationException("Unity GraphicsSettings asset is unavailable.");

            var serialized = new SerializedObject(graphicsSettings);
            var included = serialized.FindProperty("m_AlwaysIncludedShaders");
            if (included == null || !included.isArray)
                throw new InvalidOperationException("Always Included Shaders setting is unavailable.");

            foreach (string shaderName in requiredShaders)
            {
                var shader = Shader.Find(shaderName);
                if (!shader)
                {
                    if (shaderName == "Universal Render Pipeline/Lit")
                        throw new InvalidOperationException("Required URP Lit shader was not found: " + shaderName);
                    Debug.LogWarning("Optional runtime shader not found: " + shaderName);
                    continue;
                }

                bool alreadyIncluded = false;
                for (int i = 0; i < included.arraySize; i++)
                {
                    if (included.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        alreadyIncluded = true;
                        break;
                    }
                }

                if (!alreadyIncluded)
                {
                    int index = included.arraySize;
                    included.InsertArrayElementAtIndex(index);
                    included.GetArrayElementAtIndex(index).objectReferenceValue = shader;
                    Debug.Log("SHOUTER_SHADER_ALWAYS_INCLUDED=" + shaderName);
                }
            }

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(graphicsSettings);
            AssetDatabase.SaveAssets();
        }

        public static void ValidateProject()
        {
            try
            {
                Debug.Log("SHOUTER_VALIDATION_STAGE=START");
                CreateFirstPlayableScene();
                Debug.Log("SHOUTER_VALIDATION_RESULT=SUCCESS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildAndroid() => BuildAndroidInternal(false);

        public static void BuildAndroidAutomation() => BuildAndroidInternal(true);

        private static void BuildAndroidInternal(bool enableAutomation)
        {
            try
            {
                Debug.Log("SHOUTER_BUILD_STAGE=START");
                const string scenePath = "Assets/Scenes/FirstPlayable.unity";
                CreateFirstPlayableScene(enableAutomation);
                Debug.Log("SHOUTER_AUTOMATION_BUILD=" + enableAutomation);

                Debug.Log("SHOUTER_BUILD_STAGE=CONFIGURE_ANDROID");
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Android Build Support is not installed in this Unity Editor image.");

                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(scenePath, true)
                };
                PlayerSettings.productName = "Shouter";
                PlayerSettings.companyName = "Shouter Studio";
                PlayerSettings.applicationIdentifier = "com.shouter.exploration";
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
                PlayerSettings.stripEngineCode = true;
                // Medium stripping is retained for runtime safety. High stripping saved about
                // 0.6 MB in the previous comparison, but needs runtime validation before use.
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

                Directory.CreateDirectory("build");
                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = "build/Shouter.apk",
                    target = BuildTarget.Android,
                    options = enableAutomation ? BuildOptions.Development : BuildOptions.None
                };

                Debug.Log("SHOUTER_BUILD_STAGE=BUILD_PLAYER");
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log($"SHOUTER_BUILD_STAGE=BUILD_FINISHED result={report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings}");

                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException(
                        $"Android build failed: {report.summary.result} — {report.summary.totalErrors} errors.");

                var apk = new FileInfo(options.locationPathName);
                if (!apk.Exists || apk.Length < 1024 * 1024)
                    throw new InvalidOperationException("APK output is missing or unexpectedly small.");

                Debug.Log($"SHOUTER_APK_VERIFIED path={apk.FullName} bytes={apk.Length}");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void CleanupGeneratedAssets()
        {
            if (AssetDatabase.IsValidFolder("Assets/Generated/Materials"))
                AssetDatabase.DeleteAsset("Assets/Generated/Materials");
            if (AssetDatabase.IsValidFolder("Assets/Generated/Profiles"))
                AssetDatabase.DeleteAsset("Assets/Generated/Profiles");
        }

        private static void PersistGeneratedAssets()
        {
            Directory.CreateDirectory("Assets/Generated/Materials");
            Directory.CreateDirectory("Assets/Generated/Profiles");

            var savedMaterials = new HashSet<Material>();
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material || AssetDatabase.Contains(material) || !savedMaterials.Add(material))
                        continue;
                    string safeName = string.Join("_", material.name.Split(Path.GetInvalidFileNameChars()));
                    string path = AssetDatabase.GenerateUniqueAssetPath(
                        $"Assets/Generated/Materials/{safeName}.mat");
                    AssetDatabase.CreateAsset(material, path);
                }
            }

            var volume = UnityEngine.Object.FindFirstObjectByType<Volume>();
            if (volume && volume.sharedProfile && !AssetDatabase.Contains(volume.sharedProfile))
                AssetDatabase.CreateAsset(volume.sharedProfile,
                    AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/Profiles/BodycamVolumeProfile.asset"));

            if (RenderSettings.skybox && !AssetDatabase.Contains(RenderSettings.skybox))
                AssetDatabase.CreateAsset(RenderSettings.skybox,
                    AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/Materials/OutdoorSkybox.mat"));

            AssetDatabase.SaveAssets();
            Debug.Log($"SHOUTER_GENERATED_ASSETS_PERSISTED materials={savedMaterials.Count}");
        }

        private static AnimatorController CreateFieldOperatorAnimatorController()
        {
            const string modelPath = "Assets/Characters/FieldOperator.fbx";
            const string controllerPath = "Assets/Generated/FieldOperator.controller";
            if (!File.Exists(modelPath))
                throw new InvalidOperationException("The reviewed FieldOperator.fbx asset is missing.");

            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath)
                .OfType<AnimationClip>()
                .Where(clip => clip && clip.length > 0.05f)
                .ToArray();

            AnimationClip FindClip(string token) =>
                clips.FirstOrDefault(clip => clip.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);

            var idle = FindClip("idle");
            var walk = FindClip("walk");
            var run = FindClip("run");
            var crouch = FindClip("crouch");
            if (!idle || !walk || !run)
                throw new InvalidOperationException(
                    "Field operator must import Idle, Walk, and Run clips. Imported: " +
                    string.Join(", ", clips.Select(clip => clip.name)));

            Directory.CreateDirectory("Assets/Generated");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath))
                AssetDatabase.DeleteAsset(controllerPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);

            var stateMachine = controller.layers[0].stateMachine;
            var idleState = stateMachine.AddState("Idle");
            idleState.motion = idle;
            stateMachine.defaultState = idleState;

            var walkState = stateMachine.AddState("Walk");
            walkState.motion = walk;
            var runState = stateMachine.AddState("Run");
            runState.motion = run;

            AddTransition(idleState, walkState, AnimatorConditionMode.Greater, 0.1f, "Speed");
            AddTransition(walkState, idleState, AnimatorConditionMode.Less, 0.1f, "Speed");
            AddTransition(walkState, runState, AnimatorConditionMode.Greater, 0.75f, "Speed");
            AddTransition(runState, walkState, AnimatorConditionMode.Less, 0.75f, "Speed");
            AddTransition(runState, idleState, AnimatorConditionMode.Less, 0.1f, "Speed");

            if (crouch)
            {
                var crouchState = stateMachine.AddState("Crouch");
                crouchState.motion = crouch;
                AddTransition(idleState, crouchState, AnimatorConditionMode.If, 0f, "Crouch");
                AddTransition(crouchState, idleState, AnimatorConditionMode.IfNot, 0f, "Crouch");
                AddTransition(walkState, crouchState, AnimatorConditionMode.If, 0f, "Crouch");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("SHOUTER_FIELD_OPERATOR_CLIPS=" + string.Join(", ", clips.Select(clip => clip.name)));
            return controller;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to,
            AnimatorConditionMode mode, float threshold, string parameter)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0.16f;
            transition.AddCondition(mode, threshold, parameter);
        }

        private static GameObject AddFieldOperator(AnimatorController controller)
        {
            const string modelPath = "Assets/Characters/FieldOperator.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (!prefab) throw new InvalidOperationException("Field operator model did not import as a prefab.");

            var root = new GameObject("Field Operator");
            root.transform.position = new Vector3(0f, 0.24f, 9f);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "Field Operator Model";
            model.transform.SetParent(root.transform, false);

            var animator = model.GetComponent<Animator>() ?? model.GetComponentInChildren<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isHuman)
                throw new InvalidOperationException("Field operator FBX did not produce a valid Unity Humanoid Avatar.");
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var modelRenderers = model.GetComponentsInChildren<Renderer>(true);
            if (modelRenderers.Length == 0)
                throw new InvalidOperationException("Field operator FBX imported without any renderers.");
            var combinedBounds = new Bounds(modelRenderers[0].bounds.center, Vector3.zero);
            foreach (var modelRenderer in modelRenderers)
            {
                modelRenderer.enabled = true;
                modelRenderer.forceRenderingOff = false;
                modelRenderer.gameObject.layer = 0;
                combinedBounds.Encapsulate(modelRenderer.bounds);
                Debug.Log(
                    "SHOUTER_OPERATOR_RENDERER path=" + AnimationUtility.CalculateTransformPath(modelRenderer.transform, model.transform) +
                    " enabled=" + modelRenderer.enabled +
                    " layer=" + modelRenderer.gameObject.layer +
                    " localPosition=" + modelRenderer.transform.localPosition +
                    " localScale=" + modelRenderer.transform.lossyScale +
                    " boundsCenter=" + modelRenderer.bounds.center +
                    " boundsSize=" + modelRenderer.bounds.size +
                    " materials=" + string.Join(",", modelRenderer.sharedMaterials.Select(m => m ? m.shader.name + ":" + m.name : "NULL")));
            }
            Debug.Log(
                "SHOUTER_OPERATOR_VISIBILITY root=" + root.transform.position +
                " modelLocalPosition=" + model.transform.localPosition +
                " modelLocalRotation=" + model.transform.localRotation.eulerAngles +
                " modelLocalScale=" + model.transform.localScale +
                " animatorHuman=" + animator.avatar.isHuman +
                " rendererCount=" + modelRenderers.Length +
                " combinedBoundsCenter=" + combinedBounds.center +
                " combinedBoundsSize=" + combinedBounds.size);
            if (combinedBounds.size.y < 0.8f || combinedBounds.size.y > 3.2f ||
                combinedBounds.size.x > 3.2f || combinedBounds.size.z > 3.2f)
                Debug.LogError("SHOUTER_OPERATOR_BOUNDS_SUSPICIOUS: imported humanoid bounds do not resemble an upright human.");

            var characterController = root.AddComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.28f;
            characterController.center = new Vector3(0f, 0.9f, 0f);
            characterController.stepOffset = 0.24f;
            characterController.skinWidth = 0.035f;

            // Imported humanoid meshes do not provide gameplay colliders. A child trigger
            // capsule is the explicit hitbox for player bullets and enemy line-of-sight.
            var hitbox = new GameObject("Field Operator Combat Hitbox");
            hitbox.transform.SetParent(root.transform, false);
            hitbox.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var hitboxCollider = hitbox.AddComponent<CapsuleCollider>();
            hitboxCollider.direction = 1;
            hitboxCollider.height = 1.72f;
            hitboxCollider.radius = 0.27f;
            hitboxCollider.isTrigger = true;

            var patrol = root.AddComponent<FieldOperatorPatrol>();
            patrol.Configure(animator, new[]
            {
                new Vector3(-2.2f, 0.24f, 9f),
                new Vector3(2.2f, 0.24f, 9f),
                new Vector3(2.2f, 0.24f, 11.1f),
                new Vector3(-2.2f, 0.24f, 11.1f)
            });

            return root;
        }

        private static void ValidateGeneratedScene()
        {
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonExplorer>();
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var hud = UnityEngine.Object.FindFirstObjectByType<BodycamHUD>();
            var cameraEffects = UnityEngine.Object.FindFirstObjectByType<BodycamCameraEffects>();
            var weapon = UnityEngine.Object.FindFirstObjectByType<WeaponController>();
            var vitals = UnityEngine.Object.FindFirstObjectByType<PlayerVitals>();
            if (File.Exists("Assets/M4_Carbine/M4_Carbine.fbx"))
            {
                var userWeaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/M4_Carbine.prefab");
                if (!userWeaponPrefab)
                    throw new InvalidOperationException("User M4 Carbine FBX exists but the Resources prefab was not built.");
                Debug.Log("SHOUTER_USER_M4_CARBINE_RESOURCE_VALIDATED");
            }
            var volume = UnityEngine.Object.FindFirstObjectByType<Volume>();
            var markers = UnityEngine.Object.FindObjectsByType<ScanTarget>(FindObjectsSortMode.None);

            if (!player) throw new InvalidOperationException("Generated scene has no FirstPersonExplorer.");
            if (!camera) throw new InvalidOperationException("Generated scene has no camera.");
            if (!hud) throw new InvalidOperationException("Generated scene has no bodycam HUD.");
            if (!cameraEffects) throw new InvalidOperationException("Generated scene has no bodycam camera effects.");
            if (!weapon) throw new InvalidOperationException("Generated scene has no weighted weapon controller.");
            if (!vitals) throw new InvalidOperationException("Generated scene has no player health component.");
            var opponent = UnityEngine.Object.FindFirstObjectByType<CombatTarget>();
            if (File.Exists("Assets/Characters/FieldOperator.fbx") && opponent == null)
                throw new InvalidOperationException("Generated humanoid opponent has no combat target component.");
            if (opponent)
            {
                if (!opponent.GetComponent<FieldOperatorPatrol>())
                    throw new InvalidOperationException("Generated humanoid opponent has no combat AI.");
                var hitbox = opponent.transform.Find("Field Operator Combat Hitbox");
                if (!hitbox || !hitbox.GetComponent<CapsuleCollider>())
                    throw new InvalidOperationException("Generated humanoid opponent has no dedicated combat hitbox.");
                Physics.SyncTransforms();
                Vector3 origin = camera.transform.position;
                Vector3 target = opponent.transform.position + Vector3.up * 1.2f;
                Vector3 toOpponent = target - origin;
                bool hasSightHit = Physics.Raycast(origin, toOpponent.normalized, out RaycastHit sightHit,
                    toOpponent.magnitude + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                var sightTarget = hasSightHit ? sightHit.collider.GetComponentInParent<CombatTarget>() : null;
                if (!hasSightHit || sightTarget != opponent)
                {
                    string blocker = hasSightHit ? sightHit.collider.name : "NONE";
                    string blockerType = hasSightHit ? sightHit.collider.GetType().Name : "NONE";
                    float blockerDistance = hasSightHit ? sightHit.distance : -1f;
                    throw new InvalidOperationException(
                        "Opening combat lane is obstructed. First hit=" + blocker +
                        " collider=" + blockerType + " distance=" + blockerDistance.ToString("F2") +
                        " expected=" + opponent.name);
                }
                Debug.Log("SHOUTER_COMBAT_LINE_OF_SIGHT_VALIDATED opponent=" + opponent.name);
            }
            if (!volume || !volume.sharedProfile) throw new InvalidOperationException("Generated scene has no persistent URP volume profile.");
            if (markers.Length < 6) throw new InvalidOperationException("Generated scene has fewer than six scan markers.");

            Debug.Log($"SHOUTER_SCENE_VALIDATED markers={markers.Length} camera={camera.name}");
        }
    }
}
#endif
