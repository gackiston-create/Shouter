#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Shouter.Gameplay;

namespace Shouter.Editor
{
    public static class FirstPlayableSceneMenu
    {
        [MenuItem("Shouter/Create First Playable Scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RuntimeWorldBuilder.Build();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/FirstPlayable.unity");
            AssetDatabase.SaveAssets();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/FirstPlayable.unity", true)
            };
            Debug.Log("Shouter first playable scene created. Press Play to explore and scan all markers.");
        }
    }
}
#endif
