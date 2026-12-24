using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Shouter.Editor
{
    public static class UserM4CarbineQualityGate
    {
        private const string PrefabPath = "Assets/Resources/M4_Carbine.prefab";

        [MenuItem("Shouter/Weapons/Run M4 Carbine Quality Gate")]
        public static void Run()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("M4 Carbine prefab missing. Run Build User M4 Carbine Prefab first.");
                return;
            }

            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            var skinned = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            var meshSet = new HashSet<Mesh>();
            int triangles = 0;
            int vertices = 0;
            int missingUv = 0;
            int missingMaterials = 0;

            foreach (var filter in filters)
                if (filter.sharedMesh != null) meshSet.Add(filter.sharedMesh);
            foreach (var renderer in skinned)
                if (renderer.sharedMesh != null) meshSet.Add(renderer.sharedMesh);

            foreach (var mesh in meshSet)
            {
                vertices += mesh.vertexCount;
                for (int i = 0; i < mesh.subMeshCount; i++)
                    if (mesh.GetTopology(i) == MeshTopology.Triangles)
                        triangles += (int)mesh.GetIndexCount(i) / 3;
                if (mesh.vertexCount > 0 && (mesh.uv == null || mesh.uv.Length != mesh.vertexCount))
                    missingUv++;
            }

            foreach (var renderer in renderers)
                foreach (var material in renderer.sharedMaterials)
                    if (material == null) missingMaterials++;

            string[] sockets = { "Muzzle_Point", "SuppressorMuzzle_Point", "Eject_Point", "Aim_Point",
                "RightHand_IK", "LeftHand_IK", "Magazine_Socket" };
            var socketResults = new List<string>();
            int missingSockets = 0;
            foreach (string socket in sockets)
            {
                bool found = false;
                foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
                    if (child.name == socket) { found = true; break; }
                socketResults.Add(socket + "=" + (found ? "OK" : "MISSING"));
                if (!found) missingSockets++;
            }

            Bounds bounds = new Bounds(prefab.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (var renderer in renderers)
            {
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }

            Debug.Log("SHOUTER_M4_CARBINE_QUALITY_GATE triangles=" + triangles +
                " vertices=" + vertices + " uniqueMeshes=" + meshSet.Count +
                " renderers=" + renderers.Length + " missingUVMeshes=" + missingUv +
                " missingMaterialSlots=" + missingMaterials +
                " bounds=" + bounds.size.ToString("F3") + "m " +
                string.Join(", ", socketResults));

            if (triangles < 1000 || meshSet.Count == 0 || missingUv > 0 ||
                missingMaterials > 0 || missingSockets > 0 || !hasBounds)
                Debug.LogError("M4 Carbine quality gate FAILED. Resolve all reported issues before scene integration.");
            else
                Debug.Log("M4 Carbine structural import gate passed. This does not replace turntable, wireframe, texture, animation, or in-game visual review.");
        }
    }
}
