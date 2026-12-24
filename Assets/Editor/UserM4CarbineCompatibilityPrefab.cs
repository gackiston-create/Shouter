using UnityEditor;
using UnityEngine;
using Shouter.Gameplay;

namespace Shouter.Editor
{
    public static class UserM4CarbineCompatibilityPrefab
    {
        [MenuItem("Shouter/Weapons/Build Legacy M4A1 Runtime Alias")]
        public static void Build()
        {
            const string sourcePath = "Assets/Resources/M4_Carbine.prefab";
            const string outputPath = "Assets/Resources/M4A1.prefab";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null)
            {
                Debug.LogError("Build the User M4 Carbine prefab first: " + sourcePath);
                return;
            }

            var root = new GameObject("M4A1 - User Authored Carbine");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(root.transform, false);

            // The existing first-person loader applies -90 degrees and 0.72 scale.
            // Counter-transform the wrapper so the authored +Z / metre-scale asset
            // arrives in its original orientation and dimensions in the viewmodel.
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            model.transform.localScale = Vector3.one * (1f / 0.72f);

            root.AddComponent<M4CarbinePbrRestore>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, outputPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (prefab == null)
            {
                Debug.LogError("Legacy M4A1 compatibility prefab could not be saved.");
                return;
            }

            Debug.Log("SHOUTER_USER_M4_CARBINE_RUNTIME_ALIAS_READY path=" + outputPath +
                " counterRotation=+90 counterScale=" + (1f / 0.72f).ToString("F4") +
                " pbrRestore=M4CarbinePbrRestore");
        }
    }
}
