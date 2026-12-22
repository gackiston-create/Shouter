#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Shouter.Gameplay;

namespace Shouter.Editor
{
    public static class ShouterBuild
    {
        public static void CreateFirstPlayableScene()
        {
            const string scenePath = "Assets/Scenes/FirstPlayable.unity";
            Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CleanupGeneratedAssets();
            RuntimeWorldBuilder.Build();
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

        public static void BuildAndroid()
        {
            try
            {
                Debug.Log("SHOUTER_BUILD_STAGE=START");
                const string scenePath = "Assets/Scenes/FirstPlayable.unity";
                CreateFirstPlayableScene();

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
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
                PlayerSettings.stripEngineCode = true;
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Medium);

                Directory.CreateDirectory("build");
                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = "build/Shouter.apk",
                    target = BuildTarget.Android,
                    options = BuildOptions.None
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

            AssetDatabase.SaveAssets();
            Debug.Log($"SHOUTER_GENERATED_ASSETS_PERSISTED materials={savedMaterials.Count}");
        }

        private static void ValidateGeneratedScene()
        {
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonExplorer>();
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var hud = UnityEngine.Object.FindFirstObjectByType<BodycamHUD>();
            var cameraEffects = UnityEngine.Object.FindFirstObjectByType<BodycamCameraEffects>();
            var volume = UnityEngine.Object.FindFirstObjectByType<Volume>();
            var markers = UnityEngine.Object.FindObjectsByType<ScanTarget>(FindObjectsSortMode.None);

            if (!player) throw new InvalidOperationException("Generated scene has no FirstPersonExplorer.");
            if (!camera) throw new InvalidOperationException("Generated scene has no camera.");
            if (!hud) throw new InvalidOperationException("Generated scene has no bodycam HUD.");
            if (!cameraEffects) throw new InvalidOperationException("Generated scene has no bodycam camera effects.");
            if (!volume || !volume.sharedProfile) throw new InvalidOperationException("Generated scene has no persistent URP volume profile.");
            if (markers.Length < 6) throw new InvalidOperationException("Generated scene has fewer than six scan markers.");

            Debug.Log($"SHOUTER_SCENE_VALIDATED markers={markers.Length} camera={camera.name}");
        }
    }
}
#endif
