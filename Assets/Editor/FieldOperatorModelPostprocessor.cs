#if UNITY_EDITOR
using System;
using UnityEditor;

namespace Shouter.Editor
{
    public sealed class FieldOperatorModelPostprocessor : AssetPostprocessor
    {
        private bool IsFieldOperator =>
            assetPath.EndsWith("/FieldOperator.fbx", StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!IsFieldOperator) return;

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.importCameras = false;
            importer.importLights = false;
        }

        private void OnPostprocessMaterial(UnityEngine.Material material)
        {
            if (!IsFieldOperator || !material) return;
            var shader = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) return;

            var baseTexture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
            var baseColor = material.HasProperty("_Color") ? material.GetColor("_Color") : UnityEngine.Color.white;
            material.shader = shader;
            if (baseTexture) material.SetTexture("_BaseMap", baseTexture);
            material.SetColor("_BaseColor", baseColor);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.42f);
        }

        private void OnPreprocessAnimation()
        {
            if (!IsFieldOperator) return;

            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                string name = clip.name.ToLowerInvariant();
                bool loop = name.Contains("idle") || name.Contains("walk") ||
                            name.Contains("run") || name.Contains("strafe") ||
                            name.Contains("crouch");
                clip.loopTime = loop;
                clip.loopPose = loop;
            }
            importer.clipAnimations = clips;
        }
    }
}
#endif
