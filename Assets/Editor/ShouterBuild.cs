#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Shouter.Gameplay;

namespace Shouter.Editor
{
    public static class ShouterBuild
    {
        public static void BuildAndroid()
        {
            try
            {
                const string scenePath = "Assets/Scenes/FirstPlayable.unity";
                System.IO.Directory.CreateDirectory("Assets/Scenes");
                if (!System.IO.File.Exists(scenePath))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    RuntimeWorldBuilder.Build();
                    EditorSceneManager.SaveScene(scene, scenePath);
                }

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

                System.IO.Directory.CreateDirectory("build");
                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = "build/Shouter.apk",
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                };
                var report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new System.Exception($"Android build failed: {report.summary.result} — {report.summary.totalErrors} errors.");
                Debug.Log($"Shouter APK built: {report.summary.totalSize} bytes");
                EditorApplication.Exit(0);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
