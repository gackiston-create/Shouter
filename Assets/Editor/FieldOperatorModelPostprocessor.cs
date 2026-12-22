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
