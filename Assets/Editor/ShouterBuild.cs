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
        public static void CreateFirstPlayableScene(bool enableAutomation = false, bool runM4Audit = true)
        {
            const string scenePath = "Assets/Scenes/FirstPlayable.unity";
            Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureInputSystemBackends();
            EnsureUniversalRenderPipeline();
            CleanupGeneratedAssets();
            ShouterM4CarbineSetup.BuildPrefab();
            if (runM4Audit)
                ShouterM4Audit.Run();
            RuntimeWorldBuilder.Build();
            const string operatorModel = "Assets/Characters/FieldOperator.fbx";
            if (File.Exists(operatorModel))
            {
                var operatorController = CreateFieldOperatorAnimatorController();
                var playerObject = GameObject.Find("Player");
                if (!playerObject) throw new InvalidOperationException("The generated Player root is missing.");
                AddPlayerFieldOperator(playerObject, operatorController);
                var opponent = AddFieldOperator(operatorController);
                opponent.AddComponent<CombatTarget>();
                Debug.Log("SHOUTER_COMBATANT_READY humanoid=FieldOperator playerAndHostile=sharedSource");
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

            // Keep the installed Unity/URP versions unchanged and configure the v7 mobile baseline.
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 0.85f;
            pipeline.mainLightShadowmapResolution = 2048;
            pipeline.shadowCascadeCount = 2;
            pipeline.shadowDistance = 30f;
            pipeline.maxAdditionalLightsCount = 4;

            var pipelineSettings = new SerializedObject(pipeline);
            SetBoolIfPresent(pipelineSettings, "m_RequireDepthTexture", false);
            SetBoolIfPresent(pipelineSettings, "m_RequireOpaqueTexture", false);
            SetBoolIfPresent(pipelineSettings, "m_UseSRPBatcher", true);
            SetBoolIfPresent(pipelineSettings, "m_MainLightShadowsSupported", true);
            SetBoolIfPresent(pipelineSettings, "m_SoftShadowsSupported", true);
            SetIntIfPresent(pipelineSettings, "m_AdditionalLightsRenderingMode", 1);
            SetIntIfPresent(pipelineSettings, "m_AdditionalLightsPerObjectLimit", 4);
            pipelineSettings.ApplyModifiedPropertiesWithoutUndo();

            // The project intentionally uses URP. Assign both the default pipeline
            // and the active quality override so Android cannot silently fall back.
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();

            if (GraphicsSettings.currentRenderPipeline != pipeline)
                throw new InvalidOperationException("The Shouter URP asset was not selected as the active render pipeline.");

            EnsureRuntimeShadersIncluded();
            var activeRendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (!activeRendererData)
                throw new InvalidOperationException("The generated URP renderer data asset could not be reloaded.");
            // The first Android GLES3 smoke run showed URP/Lit fragment variants
            // exceeding the emulator's fragment-uniform limit in Forward+ mode.
            // Use the documented Forward fallback for the mobile renderer profile;
            // this preserves per-pixel PBR lighting while avoiding the clustered
            // Forward+ light-list variant on low-limit GLES implementations.
            activeRendererData.renderingMode = RenderingMode.Forward;
            EditorUtility.SetDirty(activeRendererData);
            EnsureBodycamLens(activeRendererData);
            Debug.Log("SHOUTER_URP_MOBILE_RENDERING_MODE=Forward");
            Debug.Log("SHOUTER_URP_ADDITIONAL_LIGHTS=maxPerObject:" +
                pipeline.maxAdditionalLightsCount + " mode=PerPixel");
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


        private static void SetBoolIfPresent(SerializedObject serialized, string propertyName, bool value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("SHOUTER_URP_SETTING_UNAVAILABLE=" + propertyName);
                return;
            }
            property.boolValue = value;
        }

        private static void SetIntIfPresent(SerializedObject serialized, string propertyName, int value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("SHOUTER_URP_SETTING_UNAVAILABLE=" + propertyName);
                return;
            }
            property.intValue = value;
        }

        private static void EnsureBodycamLens(UniversalRendererData renderer)
        {
            const string resourceFolder = "Assets/Resources";
            const string noisePath = resourceFolder + "/BodycamBlueNoise.asset";
            const string bloodPath = resourceFolder + "/BodycamLensNeutral.asset";
            const string materialPath = resourceFolder + "/BodycamLensMaterial.mat";
            const string settingsPath = resourceFolder + "/BodycamSettings.asset";
            Directory.CreateDirectory(resourceFolder);

            var noise = AssetDatabase.LoadAssetAtPath<Texture2D>(noisePath);
            if (!noise)
            {
                noise = CreateBlueNoiseTexture(256, 1.8f, 0xB10E);
                noise.name = "Bodycam Blue Noise 256";
                AssetDatabase.CreateAsset(noise, noisePath);
            }

            var neutralBlood = AssetDatabase.LoadAssetAtPath<Texture2D>(bloodPath);
            if (!neutralBlood)
            {
                neutralBlood = new Texture2D(1, 1, TextureFormat.RGBA32, false, true)
                {
                    name = "Bodycam Lens Blood Neutral",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                neutralBlood.SetPixel(0, 0, Color.clear);
                neutralBlood.Apply(false, true);
                AssetDatabase.CreateAsset(neutralBlood, bloodPath);
            }

            var settings = AssetDatabase.LoadAssetAtPath<BodycamSettings>(settingsPath);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<BodycamSettings>();
                AssetDatabase.CreateAsset(settings, settingsPath);
            }

            var shader = Shader.Find("Hidden/Bodycam/Lens");
            if (!shader || !shader.isSupported)
                throw new InvalidOperationException("The custom Bodycam Lens shader is unavailable or unsupported.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(shader) { name = "Bodycam Lens Material" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = shader;
            material.SetTexture("_NoiseTex", noise);
            material.SetTexture("_LensBloodTex", neutralBlood);
            material.SetFloat("_K1", settings.medium.distortionK1);
            material.SetFloat("_K2", settings.medium.distortionK2);
            material.SetFloat("_CA", settings.medium.chromaticAberration);
            material.SetFloat("_Vignette", settings.medium.vignette);
            material.SetFloat("_Grain", settings.medium.grain);
            material.SetFloat("_Sharpen", settings.medium.sharpen);
            material.SetFloat("_Roll", 0f);
            material.SetFloat("_LensBlood", 0f);

            FullScreenPassRendererFeature feature = renderer.rendererFeatures
                .OfType<FullScreenPassRendererFeature>()
                .FirstOrDefault(existing => existing.name == "Shouter Bodycam Lens");
            if (!feature)
            {
                feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name = "Shouter Bodycam Lens";
                renderer.rendererFeatures.Add(feature);
                AssetDatabase.AddObjectToAsset(feature, renderer);
            }

            feature.passMaterial = material;
            feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
            feature.fetchColorBuffer = true;
            feature.requirements = ScriptableRenderPassInput.Color;
            feature.Create();

            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
            Debug.Log("SHOUTER_BODYCAM_LENS_FEATURE_READY injection=AfterRenderingPostProcessing fetchColor=true noise=256");
        }

        private static Texture2D CreateBlueNoiseTexture(int size, float minimumDistance, int seed)
        {
            // Periodic Poisson-disk samples create a blue-noise distribution without a runtime dependency.
            float cellSize = minimumDistance / Mathf.Sqrt(2f);
            int gridSize = Mathf.CeilToInt(size / cellSize);
            int[,] grid = new int[gridSize, gridSize];
            for (int x = 0; x < gridSize; x++)
            for (int y = 0; y < gridSize; y++)
                grid[x, y] = -1;

            var random = new System.Random(seed);
            var samples = new List<Vector2>();
            var active = new List<int>();
            Vector2 first = new Vector2((float)random.NextDouble() * size,
                (float)random.NextDouble() * size);
            samples.Add(first);
            active.Add(0);
            grid[Mathf.Clamp(Mathf.FloorToInt(first.x / cellSize), 0, gridSize - 1),
                 Mathf.Clamp(Mathf.FloorToInt(first.y / cellSize), 0, gridSize - 1)] = 0;

            float minimumDistanceSquared = minimumDistance * minimumDistance;
            int attempts = 30;
            while (active.Count > 0)
            {
                int activeSlot = random.Next(active.Count);
                Vector2 origin = samples[active[activeSlot]];
                bool accepted = false;

                for (int attempt = 0; attempt < attempts; attempt++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float radius = minimumDistance * (1f + (float)random.NextDouble());
                    Vector2 candidate = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    candidate.x = (candidate.x % size + size) % size;
                    candidate.y = (candidate.y % size + size) % size;

                    int cellX = Mathf.FloorToInt(candidate.x / cellSize);
                    int cellY = Mathf.FloorToInt(candidate.y / cellSize);
                    bool valid = true;
                    for (int dx = -2; dx <= 2 && valid; dx++)
                    for (int dy = -2; dy <= 2 && valid; dy++)
                    {
                        int gx = (cellX + dx + gridSize) % gridSize;
                        int gy = (cellY + dy + gridSize) % gridSize;
                        int sampleIndex = grid[gx, gy];
                        if (sampleIndex < 0) continue;

                        Vector2 delta = candidate - samples[sampleIndex];
                        delta.x = Mathf.Min(Mathf.Abs(delta.x), size - Mathf.Abs(delta.x));
                        delta.y = Mathf.Min(Mathf.Abs(delta.y), size - Mathf.Abs(delta.y));
                        if (delta.sqrMagnitude < minimumDistanceSquared)
                            valid = false;
                    }

                    if (!valid) continue;
                    int index = samples.Count;
                    samples.Add(candidate);
                    active.Add(index);
                    grid[cellX, cellY] = index;
                    accepted = true;
                    break;
                }

                if (!accepted) active.RemoveAt(activeSlot);
            }

            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, 255);
            foreach (Vector2 sample in samples)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(sample.x), 0, size - 1);
                int y = Mathf.Clamp(Mathf.RoundToInt(sample.y), 0, size - 1);
                pixels[y * size + x] = new Color32(255, 255, 255, 255);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 0
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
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

        public static void BuildAndroid() => BuildAndroidInternal(false, "Shouter.apk", true);

        public static void BuildAndroidAutomation() => BuildAndroidInternal(true, "Shouter.apk", false);

        public static void BuildAndroidRelease() => BuildAndroidInternal(false, "Shouter-Release.apk", false);

        private static void BuildAndroidInternal(bool enableAutomation, string apkFileName, bool runM4Audit)
        {
            try
            {
                Debug.Log("SHOUTER_BUILD_STAGE=START");
                const string scenePath = "Assets/Scenes/FirstPlayable.unity";
                CreateFirstPlayableScene(enableAutomation, runM4Audit);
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
                PlayerSettings.colorSpace = ColorSpace.Linear;
                // Unity 6 supports Mono on Android ARMv7 only; x86_64 emulator tests require IL2CPP.
                // Keep the test APK single-ABI x86_64 and the distributable APK single-ABI ARM64.
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = enableAutomation
                    ? AndroidArchitecture.X86_64
                    : AndroidArchitecture.ARM64;
                Debug.Log("SHOUTER_ANDROID_BACKEND=" + (enableAutomation ? "IL2CPP_X86_64_TEST" : "IL2CPP_ARM64_RELEASE"));
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
                {
                    GraphicsDeviceType.Vulkan,
                    GraphicsDeviceType.OpenGLES3
                });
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
                    locationPathName = Path.Combine("build", apkFileName),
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
                    var savedTextures = new HashSet<Texture>();
                    string[] textureProperties =
                    {
                        "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap"
                    };
                    foreach (string propertyName in textureProperties)
                    {
                        Texture texture = material.GetTexture(propertyName);
                        if (!texture || AssetDatabase.Contains(texture) || !savedTextures.Add(texture))
                            continue;
                        AssetDatabase.AddObjectToAsset(texture, material);
                    }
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

            // FBX import exposes hidden "__preview__" clips as well as the real
            // named animation clips. Preview clips can be incomplete/near-static;
            // selecting the first substring match also accidentally picks
            // "Crouch idle" for the neutral Idle state. Use only authored clips
            // and prefer exact clip names before any fallback substring match.
            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath)
                .OfType<AnimationClip>()
                .Where(clip => clip && clip.length > 0.05f)
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            AnimationClip FindClip(string token, bool excludeCrouch = false) =>
                clips.FirstOrDefault(clip =>
                    (!excludeCrouch || clip.name.IndexOf("crouch", StringComparison.OrdinalIgnoreCase) < 0) &&
                    clip.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);

            AnimationClip FindExactClip(string name) =>
                clips.FirstOrDefault(clip =>
                    clip.name.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                    clip.name.EndsWith("|" + name, StringComparison.OrdinalIgnoreCase));

            var idle = FindExactClip("Idle") ?? FindClip("idle", true);
            var walk = FindExactClip("Walk") ?? FindClip("walk");
            var run = FindExactClip("Run") ?? FindClip("run");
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
            var baseLayer = controller.layers[0];
            baseLayer.iKPass = true;
            controller.layers = new[] { baseLayer };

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
            Debug.Log("SHOUTER_FIELD_OPERATOR_CLIPS_SELECTED idle=" + idle.name + ":" + idle.length.ToString("F2") +
                " walk=" + walk.name + ":" + walk.length.ToString("F2") +
                " run=" + run.name + ":" + run.length.ToString("F2") +
                " crouch=" + (crouch ? crouch.name : "NONE"));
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

        public static void ConfigureInputSystem()
        {
            try
            {
                var playerSettings = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
                if (!playerSettings) throw new InvalidOperationException("Unity PlayerSettings could not be resolved for Input System setup.");
                var serialized = new SerializedObject(playerSettings);
                var activeInputHandler = serialized.FindProperty("activeInputHandler");
                if (activeInputHandler == null) throw new InvalidOperationException("PlayerSettings.activeInputHandler is unavailable.");
                if (activeInputHandler.intValue != 2)
                {
                    activeInputHandler.intValue = 2;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                    Debug.Log("SHOUTER_INPUT_BACKENDS_CONFIGURED=Both; restarting Unity process before build.");
                }
                else
                {
                    Debug.Log("SHOUTER_INPUT_BACKENDS_ALREADY=Both");
                }
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void EnsureInputSystemBackends()
        {
            var playerSettings = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            if (!playerSettings) throw new InvalidOperationException("Unity PlayerSettings could not be resolved for Input System validation.");
            var serialized = new SerializedObject(playerSettings);
            var activeInputHandler = serialized.FindProperty("activeInputHandler");
            if (activeInputHandler == null || activeInputHandler.intValue != 2)
                throw new InvalidOperationException("Active Input Handling must be Both before scene creation. Run ConfigureInputSystem in a separate Unity process first.");
            Debug.Log("SHOUTER_INPUT_BACKENDS=Both");
        }

        private static Bounds GetRendererBounds(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0 || !renderers[0])
                throw new InvalidOperationException("Humanoid model has no measurable renderers.");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                if (renderers[i]) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static float NormalizeCharacterVisualHeight(GameObject model, float targetHeight, string role)
        {
            if (!model) throw new ArgumentNullException(nameof(model));
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds original = GetRendererBounds(renderers);
            if (original.size.y < 0.5f || original.size.y > 2.8f)
                throw new InvalidOperationException(role + " imported visual height is implausible: " +
                    original.size.y.ToString("F3") + "m.");
            float scaleFactor = targetHeight / original.size.y;
            if (scaleFactor < 0.5f || scaleFactor > 2.5f)
                throw new InvalidOperationException(role + " model normalization scale is unsafe: " +
                    scaleFactor.ToString("F3") + ".");
            model.transform.localScale *= scaleFactor;
            Physics.SyncTransforms();
            Bounds scaled = GetRendererBounds(renderers);
            float groundAnchorY = model.transform.parent ? model.transform.parent.position.y : 0f;
            model.transform.position += Vector3.up * (groundAnchorY - scaled.min.y);
            Physics.SyncTransforms();
            Bounds finalBounds = GetRendererBounds(renderers);
            if (Mathf.Abs(finalBounds.size.y - targetHeight) > 0.04f ||
                Mathf.Abs(finalBounds.min.y - groundAnchorY) > 0.025f)
                throw new InvalidOperationException(role + " model failed real-world height/ground normalization. Final=" +
                    finalBounds.size.y.ToString("F3") + "m footY=" + finalBounds.min.y.ToString("F3") +
                    "m anchorY=" + groundAnchorY.ToString("F3") + "m.");
            Debug.Log("SHOUTER_CHARACTER_HEIGHT_NORMALIZED role=" + role +
                " source=" + original.size.y.ToString("F3") +
                " target=" + targetHeight.ToString("F3") +
                " factor=" + scaleFactor.ToString("F3") +
                " final=" + finalBounds.size.y.ToString("F3") +
                " footY=" + finalBounds.min.y.ToString("F3") +
                " modelScale=" + model.transform.localScale);
            return finalBounds.size.y;
        }

        private static void ValidateCharacterVisualHeight(Transform model, string role)
        {
            if (!model) throw new InvalidOperationException(role + " humanoid model root is missing.");
            Bounds bounds = GetRendererBounds(model.GetComponentsInChildren<Renderer>(true));
            if (bounds.size.y < 1.75f || bounds.size.y > 1.85f ||
                Mathf.Abs(bounds.min.y - (model.parent ? model.parent.position.y : 0f)) > 0.025f)
                throw new InvalidOperationException(role + " humanoid visual bounds do not match a grounded 1.80 m human. Bounds=" +
                    bounds.size + " feet=" + bounds.min.y.ToString("F3") + "m.");
            Debug.Log("SHOUTER_CHARACTER_HEIGHT_VALIDATED role=" + role + " height=" +
                bounds.size.y.ToString("F3") + "m feet=" + bounds.min.y.ToString("F3") + "m");
        }

        private static Animator AddPlayerFieldOperator(GameObject playerRoot, AnimatorController controller)
        {
            const string modelPath = "Assets/Characters/FieldOperator.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (!prefab) throw new InvalidOperationException("Field operator model did not import as a prefab.");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "Player Field Operator Model";
            model.transform.SetParent(playerRoot.transform, false);
            var animator = model.GetComponent<Animator>() ?? model.GetComponentInChildren<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isHuman)
                throw new InvalidOperationException("Player field operator did not import with a Humanoid Avatar.");
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            // The first-person camera is attached to the chest, so most of the
            // player's skinned renderers are outside its view. BasedOnRenderers
            // can cull the Animator and freeze the foot bones used by bodycam steps.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Debug.Log("SHOUTER_PLAYER_ANIMATOR_ALWAYS_ANIMATE enabled=true");
            var identity = playerRoot.AddComponent<TeamVisualIdentity>();
            identity.Configure(animator, CombatFaction.Friendly);
            NormalizeCharacterVisualHeight(model, 1.8f, "PLAYER");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("Player field operator has no renderers.");
            foreach (var renderer in renderers)
            {
                renderer.enabled = true;
                renderer.forceRenderingOff = false;
                renderer.gameObject.layer = 0;
            }
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest) ??
                              animator.GetBoneTransform(HumanBodyBones.UpperChest) ??
                              animator.GetBoneTransform(HumanBodyBones.Spine);
            if (!chest) throw new InvalidOperationException("Player Humanoid Avatar has no chest/spine bone.");
            var effects = playerRoot.GetComponentInChildren<BodycamCameraEffects>();
            if (!effects) throw new InvalidOperationException("BodycamCameraEffects is missing from the player camera rig.");
            effects.BindChest(chest, playerRoot.transform);
            var handIk = animator.gameObject.GetComponent<WeaponHandIK>();
            if (!handIk) handIk = animator.gameObject.AddComponent<WeaponHandIK>();
            Debug.Log("SHOUTER_PLAYER_WEAPON_HAND_IK_COMPONENT_READY animator=" + animator.name);
            Debug.Log("SHOUTER_PLAYER_CHEST_CAMERA_READY bone=" + chest.name + " rendererCount=" + renderers.Length);
            return animator;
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

            // Normalize the generated humanoid after applying the smaller tactical head and armbands.
            var teamIdentity = root.AddComponent<TeamVisualIdentity>();
            teamIdentity.Configure(animator, CombatFaction.Hostile);
            NormalizeCharacterVisualHeight(model, 1.8f, "HOSTILE");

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
            if (combinedBounds.size.y < 1.75f || combinedBounds.size.y > 1.85f ||
                combinedBounds.size.x > 1.6f || combinedBounds.size.z > 1.6f)
                throw new InvalidOperationException("Hostile humanoid visual bounds do not match a 1.80 m upright human. Bounds=" +
                    combinedBounds.size);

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
            if (!cameraEffects || !cameraEffects.HasChestMount)
                throw new InvalidOperationException("Camera rig is not bound to the player Humanoid chest bone.");
            float chestMountError = cameraEffects.MeasureChestFollowError();
            if (chestMountError < 0f || chestMountError > 0.10f)
                throw new InvalidOperationException("Player chest camera mount is invalid. Follow error=" +
                    chestMountError.ToString("F3") + "m; expected 0.100m or less.");
            Debug.Log("SHOUTER_CAMERA_CHEST_MOUNT_VALIDATED error=" + chestMountError.ToString("F3") + "m");
            float cameraMountHeight = cameraEffects.CameraMountHeight;
            if (cameraMountHeight < 1.35f || cameraMountHeight > 1.45f)
                throw new InvalidOperationException("Standing BodyMount height must be 1.40m. Actual=" +
                    cameraMountHeight.ToString("F3") + "m.");
            Debug.Log("SHOUTER_CAMERA_MOUNT_HEIGHT_VALIDATED height=" + cameraMountHeight.ToString("F3") + "m");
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
            Transform playerModel = player.transform.Find("Player Field Operator Model");
            if (!playerModel) throw new InvalidOperationException("Generated player has no full-body humanoid model.");
            ValidateCharacterVisualHeight(playerModel, "PLAYER");
            if (!camera) throw new InvalidOperationException("Generated scene has no camera.");
            if (!camera.transform.parent || camera.transform.parent.name != "CameraMotion" ||
                !camera.transform.parent.parent || camera.transform.parent.parent.name != "BodyMount" ||
                camera.transform.parent.parent.parent != player.transform)
                throw new InvalidOperationException("Bodycam camera hierarchy must be Player/BodyMount/CameraMotion/Camera.");
            Debug.Log("SHOUTER_CAMERA_RIG_HIERARCHY_VALIDATED mount=BodyMount motion=CameraMotion camera=BodycamCamera");
            if (!hud) throw new InvalidOperationException("Generated scene has no bodycam HUD.");
            if (!cameraEffects) throw new InvalidOperationException("Generated scene has no bodycam camera effects.");
            if (!weapon) throw new InvalidOperationException("Generated scene has no weighted weapon controller.");
            if (!vitals) throw new InvalidOperationException("Generated scene has no player health component.");
            var opponent = UnityEngine.Object.FindFirstObjectByType<CombatTarget>();
            if (File.Exists("Assets/Characters/FieldOperator.fbx") && opponent == null)
                throw new InvalidOperationException("Generated humanoid opponent has no combat target component.");
            if (opponent)
            {
                Transform hostileModel = opponent.transform.Find("Field Operator Model");
                ValidateCharacterVisualHeight(hostileModel, "HOSTILE");
                var teamIdentity = opponent.GetComponent<TeamVisualIdentity>();
                if (!teamIdentity || teamIdentity.Faction != CombatFaction.Hostile)
                    throw new InvalidOperationException("Generated humanoid opponent has no hostile team identity.");
                var teamMarkers = opponent.GetComponentsInChildren<MeshRenderer>(true);
                if (teamMarkers.Count(renderer => renderer && renderer.name.Contains("Team ID Armband")) != 2)
                    throw new InvalidOperationException("Generated hostile must have two visible faction armbands.");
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
