using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shouter.Editor
{
    /// <summary>
    /// Imports the user's authored M4 Carbine without flattening its material slots
    /// or hierarchy. Copy the complete M4_Carbine source folder under Assets/Art/Gun.
    /// </summary>
    public static class UserM4CarbineImporter
    {
        private const string SourceFolder = "Assets/Art/Gun/M4_Carbine";
        private const string ResourceFolder = "Assets/Resources";
        private const string PrefabPath = ResourceFolder + "/M4_Carbine.prefab";

        [MenuItem("Shouter/Weapons/Build User M4 Carbine Prefab")]
        public static void BuildPrefab()
        {
            string fbx = SourceFolder + "/M4_Carbine.fbx";
            if (!File.Exists(fbx))
            {
                Debug.LogError("User M4 Carbine FBX not found. Copy the complete M4_Carbine folder from the supplied archive to " + SourceFolder);
                return;
            }

            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null && !pipeline.GetType().Name.Contains("Universal"))
            {
                Debug.LogError("The user M4 Carbine importer currently supports URP only.");
                return;
            }

            Directory.CreateDirectory(ResourceFolder);
            AssetDatabase.Refresh();

            Material body = BuildPbrMaterial("M_Body", "M4_Carbine_Body");
            Material parts = BuildPbrMaterial("M_Parts", "M4_Carbine_Parts");
            Material attachments = BuildPbrMaterial("M_Attachments", "M4_Carbine_Attachments");
            Material glass = BuildGlassMaterial();
            Material reticle = BuildReticleMaterial();

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (source == null)
            {
                Debug.LogError("Unity could not import M4_Carbine.fbx. Check the Unity Console before retrying.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = "M4_Carbine";
            int assigned = 0;
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string materialName = slots[i] != null ? slots[i].name : string.Empty;
                    if (materialName.StartsWith("M_Body")) slots[i] = body;
                    else if (materialName.StartsWith("M_Parts")) slots[i] = parts;
                    else if (materialName.StartsWith("M_Attachments")) slots[i] = attachments;
                    else if (materialName.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) >= 0) slots[i] = glass;
                    else if (materialName.IndexOf("Reticle", System.StringComparison.OrdinalIgnoreCase) >= 0) slots[i] = reticle;
                    assigned++;
                }
                renderer.sharedMaterials = slots;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (prefab == null)
            {
                Debug.LogError("M4 Carbine prefab save failed.");
                return;
            }

            string[] sockets = { "Muzzle_Point", "SuppressorMuzzle_Point", "Eject_Point", "Aim_Point",
                "RightHand_IK", "LeftHand_IK", "Magazine_Socket" };
            foreach (string socket in sockets)
            {
                bool found = prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name == socket);
                if (!found) Debug.LogWarning("M4 Carbine socket missing: " + socket);
            }

            Debug.Log("SHOUTER_USER_M4_CARBINE_PREFAB_READY path=" + PrefabPath +
                " rendererMaterialSlots=" + assigned +
                " scale=source-preserved axis=+Z hierarchy=preserved");
        }

        private static Material BuildPbrMaterial(string materialName, string texturePrefix)
        {
            string path = SourceFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", LoadTexture(texturePrefix + "_BaseColor", false, true));
            material.SetTexture("_BumpMap", LoadTexture(texturePrefix + "_Normal", true, false));
            material.SetTexture("_MetallicGlossMap", LoadTexture(texturePrefix + "_MetallicSmoothness", false, false));
            material.SetTexture("_OcclusionMap", LoadTexture(texturePrefix + "_AO", false, false));
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_OcclusionStrength", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BuildGlassMaterial()
        {
            const string path = SourceFolder + "/M_Glass.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Smoothness", 0.92f);
            material.SetColor("_BaseColor", new Color(0.18f, 0.28f, 0.36f, 0.24f));
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BuildReticleMaterial()
        {
            const string path = SourceFolder + "/M_Reticle.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Universal Render Pipeline/Unlit");
            material.SetTexture("_BaseMap", LoadTexture("M4_Carbine_Reticle", false, true));
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D LoadTexture(string name, bool normal, bool srgb)
        {
            string path = SourceFolder + "/Textures/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Required M4 Carbine texture is missing: " + path);
                return null;
            }

            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.maxTextureSize = name == "M4_Carbine_Reticle" ? 1024 : 4096;
            importer.anisoLevel = 8;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (name == "M4_Carbine_Reticle") importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
