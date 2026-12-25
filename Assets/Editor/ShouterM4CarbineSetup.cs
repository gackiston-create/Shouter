#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Shouter.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shouter.Editor
{
    /// <summary>Imports the user-authored, modular M4 Carbine asset into Shouter URP.</summary>
    public static class ShouterM4CarbineSetup
    {
        private const string ModelPath = "Assets/M4_Carbine/M4_Carbine.fbx";
        private const string MaterialsPath = "Assets/M4_Carbine/GeneratedMaterials";
        private const string PrefabPath = "Assets/Resources/M4_Carbine.prefab";

        public static void BuildPrefab()
        {
            if (!File.Exists(ModelPath))
            {
                Debug.LogWarning("SHOUTER_M4_CARBINE_ASSET_MISSING path=" + ModelPath);
                return;
            }

            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && !rp.GetType().Name.Contains("Universal"))
                throw new InvalidOperationException("The user M4 Carbine asset requires URP or Built-in rendering.");

            var modelImporter = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (modelImporter == null)
                throw new InvalidOperationException("Unity could not create an FBX ModelImporter for the user rifle.");
            bool importerChanged = false;
            if (!modelImporter.useFileScale)
            {
                modelImporter.useFileScale = true;
                importerChanged = true;
            }
            if (!modelImporter.preserveHierarchy)
            {
                modelImporter.preserveHierarchy = true;
                importerChanged = true;
            }
            if (modelImporter.importAnimation)
            {
                modelImporter.importAnimation = false;
                importerChanged = true;
            }
            if (importerChanged)
            {
                modelImporter.SaveAndReimport();
                modelImporter = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            }
            if (modelImporter == null)
                throw new InvalidOperationException("Unity lost the M4 Carbine importer after applying FBX scale settings.");
            Debug.Log("SHOUTER_M4_FBX_SCALE fileScale=" + modelImporter.fileScale.ToString("F4") +
                      " useFileScale=" + modelImporter.useFileScale);

            Directory.CreateDirectory(MaterialsPath);
            Directory.CreateDirectory("Assets/Resources");

            bool urp = rp != null && rp.GetType().Name.Contains("Universal");
            Material body = BuildLitMaterial("M_Body", "M4_Carbine_Body", urp);
            Material parts = BuildLitMaterial("M_Parts", "M4_Carbine_Parts", urp);
            Material attachments = BuildLitMaterial("M_Attachments", "M4_Carbine_Attachments", urp);
            Material glass = BuildGlassMaterial(urp);
            Material noReticle = BuildInvisibleReticleMaterial(urp);
            Material[] materials = { body, parts, attachments, glass, noReticle };

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!model)
                throw new InvalidOperationException("Unity did not import M4_Carbine.fbx as a model asset.");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                int suppressedReticleSubmeshes = 0;
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.gameObject.name.IndexOf("reticle", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        renderer.enabled = false;
                        suppressedReticleSubmeshes += renderer.sharedMaterials.Length;
                        continue;
                    }
                    renderer.enabled = true;
                    renderer.forceRenderingOff = false;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    var sourceMaterials = renderer.sharedMaterials;
                    var mapped = new Material[sourceMaterials.Length];
                    for (int i = 0; i < sourceMaterials.Length; i++)
                    {
                        string sourceName = sourceMaterials[i] ? sourceMaterials[i].name : string.Empty;
                        if (!string.IsNullOrEmpty(sourceName) &&
                            sourceName.IndexOf("reticle", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            mapped[i] = noReticle;
                            suppressedReticleSubmeshes++;
                        }
                        else
                        {
                            mapped[i] = materials.FirstOrDefault(m =>
                                !string.IsNullOrEmpty(sourceName) &&
                                sourceName.StartsWith(m.name, StringComparison.OrdinalIgnoreCase))
                                ?? sourceMaterials[i];
                        }
                    }
                    renderer.sharedMaterials = mapped;
                }

                ValidateNode(instance.transform, "Magazine");
                ValidateNode(instance.transform, "Magazine_Socket");
                ValidateNode(instance.transform, "MagRelease");
                ValidateNode(instance.transform, "BoltCarrier");
                ValidateNode(instance.transform, "BoltRelease");
                ValidateNode(instance.transform, "ChargingHandle");
                ValidateNode(instance.transform, "DustCover");
                ValidateNode(instance.transform, "Trigger");
                ValidateNode(instance.transform, "Muzzle_Point");
                ValidateNode(instance.transform, "SuppressorMuzzle_Point");
                ValidateNode(instance.transform, "Eject_Point");
                ValidateNode(instance.transform, "Aim_Point");
                ValidateNode(instance.transform, "RightHand_IK");
                ValidateNode(instance.transform, "LeftHand_IK");
                ValidateNode(instance.transform, "PistolGrip");

                EnsureSocketAlias(instance.transform, "Muzzle", "Muzzle_Point");
                EnsureSocketAlias(instance.transform, "EjectionPort", "Eject_Point");
                EnsureSocketAlias(instance.transform, "SightAlign", "Aim_Point");
                EnsureSocketAliasAtMeshBoundsCenter(instance.transform, "RightHandGrip", "PistolGrip");
                EnsureSocketAlias(instance.transform, "LeftHandGrip", "LeftHand_IK");
                EnsureSocketAlias(instance.transform, "MagWell", "Magazine_Socket");
                foreach (string socketName in new[] {
                    "Muzzle", "EjectionPort", "SightAlign",
                    "RightHandGrip", "LeftHandGrip", "MagWell"
                })
                    ValidateNode(instance.transform, socketName);

                Debug.Log("SHOUTER_RETICLE_SUPPRESSED submeshes=" + suppressedReticleSubmeshes);
                var renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length < 15)
                    throw new InvalidOperationException("M4 Carbine imported fewer than 15 visible mesh parts: " + renderers.Length);
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                float rifleLength = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (rifleLength < 0.25f || rifleLength > 1.5f)
                    throw new InvalidOperationException("M4 Carbine has an implausible imported scale. Bounds=" +
                                                        bounds.size + " longestDimension=" + rifleLength.ToString("F3") + "m");

                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
                if (!prefab)
                    throw new InvalidOperationException("Unity failed to save the M4 Carbine Resources prefab.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("SHOUTER_M4_CARBINE_IMPORTED source=" + ModelPath +
                          " prefab=" + PrefabPath + " meshRenderers=" + renderers.Length +
                          " bounds=" + bounds.size + " length=" + rifleLength.ToString("F3") +
                          "m independentMagazine=true helperNodes=7");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void EnsureSocketAlias(Transform root, string aliasName, string sourceName)
        {
            if (FindNode(root, aliasName)) return;
            Transform source = FindNode(root, sourceName);
            if (!source)
                throw new InvalidOperationException("Cannot create M4 socket alias " + aliasName +
                    ": source node " + sourceName + " is missing.");

            var alias = new GameObject(aliasName).transform;
            alias.SetParent(root, false);
            alias.SetPositionAndRotation(source.position, source.rotation);
            alias.localScale = Vector3.one;
            Debug.Log("SHOUTER_M4_SOCKET_ALIAS " + aliasName + " source=" + sourceName +
                " worldPosition=" + alias.position.ToString("F4"));
        }

        private static void EnsureSocketAliasAtMeshBoundsCenter(Transform root, string aliasName, string meshNodeName)
        {
            Transform meshNode = FindNode(root, meshNodeName);
            if (!meshNode)
                throw new InvalidOperationException("Cannot create M4 socket alias " + aliasName +
                    ": grip mesh node " + meshNodeName + " is missing.");

            MeshFilter filter = meshNode.GetComponent<MeshFilter>() ??
                                meshNode.GetComponentInChildren<MeshFilter>(true);
            if (!filter || !filter.sharedMesh)
                throw new InvalidOperationException("Cannot create M4 socket alias " + aliasName +
                    ": grip mesh " + meshNodeName + " has no readable MeshFilter.");

            Vector3 boundsCenter = filter.transform.TransformPoint(filter.sharedMesh.bounds.center);
            Quaternion boundsRotation = filter.transform.rotation;
            Transform alias = FindNode(root, aliasName);
            if (!alias)
            {
                alias = new GameObject(aliasName).transform;
                alias.SetParent(root, false);
            }

            alias.SetPositionAndRotation(boundsCenter, boundsRotation);
            alias.localScale = Vector3.one;
            float placementError = Vector3.Distance(alias.position, boundsCenter);
            if (placementError > 0.0005f)
                throw new InvalidOperationException("M4 socket " + aliasName +
                    " is not at the PistolGrip bounds centre. Error=" + placementError.ToString("F6") + "m");

            Debug.Log("SHOUTER_M4_SOCKET_BOUNDS_ALIAS name=" + aliasName +
                " mesh=" + meshNodeName +
                " boundsCenterLocal=" + filter.sharedMesh.bounds.center.ToString("F4") +
                " worldPosition=" + alias.position.ToString("F4") +
                " errorMetres=" + placementError.ToString("F6"));
        }

        private static void ValidateNode(Transform root, string name)
        {
            if (!FindNode(root, name))
                throw new InvalidOperationException("M4 Carbine FBX is missing required node: " + name);
        }

        private static Transform FindNode(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        private static Texture2D LoadTexture(string name, bool normal, bool srgb, bool clamp = false)
        {
            string path = "Assets/M4_Carbine/Textures/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
                throw new FileNotFoundException("M4 Carbine texture is missing or not importable.", path);

            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
            }
            importer.SaveAndReimport();

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture) throw new InvalidOperationException("Unity failed to import texture: " + path);
            return texture;
        }

        private static Material CreateMaterial(string name, string shaderName)
        {
            string path = MaterialsPath + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(shaderName);
            if (!shader) throw new InvalidOperationException("Required shader is unavailable: " + shaderName);

            if (!material)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            return material;
        }

        private static Material BuildLitMaterial(string name, string prefix, bool urp)
        {
            var material = CreateMaterial(name,
                urp ? "Universal Render Pipeline/Lit" : "Standard");
            string baseProperty = urp ? "_BaseMap" : "_MainTex";
            material.SetTexture(baseProperty, LoadTexture(prefix + "_BaseColor", false, true));
            material.SetTexture("_BumpMap", LoadTexture(prefix + "_Normal", true, false));
            material.SetTexture("_MetallicGlossMap", LoadTexture(prefix + "_MetallicSmoothness", false, false));
            material.SetTexture("_OcclusionMap", LoadTexture(prefix + "_AO", false, false));
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BuildGlassMaterial(bool urp)
        {
            var material = CreateMaterial("M_Glass",
                urp ? "Universal Render Pipeline/Lit" : "Standard");
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor(urp ? "_BaseColor" : "_Color", new Color(0.12f, 0.22f, 0.4f, 0.18f));
            if (urp)
            {
                material.SetFloat("_Surface", 1f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetFloat("_Blend", 0f);
            }
            else
            {
                material.SetFloat("_Mode", 2f);
                material.EnableKeyword("_ALPHABLEND_ON");
            }
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.95f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material BuildInvisibleReticleMaterial(bool urp)
        {
            var material = CreateMaterial("M_InvisibleReticle",
                urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            material.SetColor(urp ? "_BaseColor" : "_Color", new Color(0f, 0f, 0f, 0f));
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = (int)RenderQueue.Transparent;
            if (urp)
            {
                material.SetFloat("_Surface", 1f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetFloat("_Blend", 0f);
            }
            else
            {
                material.SetFloat("_Mode", 2f);
                material.EnableKeyword("_ALPHABLEND_ON");
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
#endif