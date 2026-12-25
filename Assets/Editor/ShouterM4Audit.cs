#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shouter.Editor
{
    public static class ShouterM4Audit
    {
        private const string SourceModelPath = "Assets/M4_Carbine/M4_Carbine.fbx";
        private const string PrefabPath = "Assets/Resources/M4_Carbine.prefab";
        private const int ImageSize = 720;
        private static readonly string[] SocketNames =
        {
            "Muzzle", "Muzzle_Point", "SuppressorMuzzle_Point", "EjectionPort",
            "Eject_Point", "SightAlign", "Aim_Point", "RightHandGrip",
            "RightHand_IK", "LeftHandGrip", "LeftHand_IK", "MagWell",
            "Magazine_Socket", "Magazine", "BoltCarrier", "ChargingHandle",
            "Trigger", "MagRelease", "BoltRelease"
        };

        public static void Run()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!model)
                model = AssetDatabase.LoadAssetAtPath<GameObject>(SourceModelPath);
            if (!model)
            {
                Debug.LogWarning("SHOUTER_M4_AUDIT_BLOCKED=model asset not imported");
                return;
            }

            Directory.CreateDirectory("artifacts");
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            Camera camera = null;
            RenderTexture target = null;
            Texture2D capture = null;
            var report = new StringBuilder(8192);

            try
            {
                instance = PrefabUtility.InstantiatePrefab(model, previewScene) as GameObject;
                if (!instance)
                {
                    instance = UnityEngine.Object.Instantiate(model);
                    SceneManager.MoveGameObjectToScene(instance, previewScene);
                }
                instance.name = "M4 Audit Source Copy";
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;

                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true)
                    .Where(renderer => renderer && renderer.enabled).ToArray();
                if (renderers.Length == 0)
                    throw new InvalidOperationException("The imported M4 has no enabled renderers.");

                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers.Skip(1))
                    bounds.Encapsulate(renderer.bounds);
                Vector3 dimensions = bounds.size;
                float largest = Mathf.Max(dimensions.x, Mathf.Max(dimensions.y, dimensions.z));
                if (largest < 0.2f || largest > 3.0f)
                    throw new InvalidOperationException("M4 bounds are outside a plausible real-world rifle scale: " + dimensions);

                var materials = new HashSet<Material>();
                var textures = new HashSet<Texture>();
                var meshStats = new List<string>();
                int meshCount = 0, vertices = 0, triangles = 0;
                int boundaryEdges = 0, nonManifoldEdges = 0, missingUvMeshes = 0;
                var allUvMeshes = new List<Mesh>();

                foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh mesh = filter.sharedMesh;
                    if (!mesh) continue;
                    meshCount++;
                    vertices += mesh.vertexCount;
                    int meshTriangles = CountTriangles(mesh);
                    triangles += meshTriangles;
                    CountEdges(mesh, out int boundary, out int nonManifold);
                    boundaryEdges += boundary;
                    nonManifoldEdges += nonManifold;
                    if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount)
                        missingUvMeshes++;
                    else
                        allUvMeshes.Add(mesh);
                    meshStats.Add(MeshLine(filter.name, mesh, meshTriangles, boundary, nonManifold));
                    foreach (Material material in filter.GetComponent<Renderer>()?.sharedMaterials ?? Array.Empty<Material>())
                        CollectMaterial(material, materials, textures);
                }

                foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Mesh mesh = skin.sharedMesh;
                    if (!mesh) continue;
                    meshCount++;
                    vertices += mesh.vertexCount;
                    int meshTriangles = CountTriangles(mesh);
                    triangles += meshTriangles;
                    CountEdges(mesh, out int boundary, out int nonManifold);
                    boundaryEdges += boundary;
                    nonManifoldEdges += nonManifold;
                    if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount)
                        missingUvMeshes++;
                    else
                        allUvMeshes.Add(mesh);
                    meshStats.Add(MeshLine(skin.name, mesh, meshTriangles, boundary, nonManifold));
                    CollectMaterialArray(skin.sharedMaterials, materials, textures);
                }

                Transform[] allTransforms = instance.GetComponentsInChildren<Transform>(true);
                var foundSockets = allTransforms.Select(transform => transform.name)
                    .Distinct(StringComparer.Ordinal).Where(name => SocketNames.Contains(name))
                    .OrderBy(name => name).ToArray();
                var missingSockets = SocketNames.Where(name => !foundSockets.Contains(name)).ToArray();

                report.AppendLine("SOURCE=User-provided M4 Carbine FBX imported by Unity; model source not modified");
                report.AppendLine("UNITY_VERSION=" + Application.unityVersion);
                report.AppendLine("ROOT_PREFAB=" + model.name);
                report.AppendLine("RENDERERS=" + renderers.Length);
                report.AppendLine("MESH_OBJECTS=" + meshCount);
                report.AppendLine("VERTICES=" + vertices);
                report.AppendLine("TRIANGLES=" + triangles);
                report.AppendLine("BOUNDS_METRES=" + dimensions.ToString("F4"));
                report.AppendLine("BOUNDARY_EDGE_COUNT=" + boundaryEdges);
                report.AppendLine("NON_MANIFOLD_EDGE_COUNT=" + nonManifoldEdges);
                report.AppendLine("MESHES_WITHOUT_UV=" + missingUvMeshes);
                report.AppendLine("MATERIALS=" + string.Join(" | ", materials.Select(material => material.name).OrderBy(name => name)));
                report.AppendLine("TEXTURES=" + string.Join(" | ", textures.Select(texture => texture.name + ":" +
                    texture.width + "x" + texture.height).OrderBy(name => name)));
                report.AppendLine("FOUND_MECHANISM_AND_SOCKET_NODES=" + string.Join(", ", foundSockets));
                report.AppendLine("MISSING_MECHANISM_AND_SOCKET_NODES=" + string.Join(", ", missingSockets));
                report.AppendLine("CALIBER=NOT_GEOMETRICALLY_VERIFIED; a bore and magazine width measurement is still required");
                report.AppendLine();
                report.AppendLine("PER_MESH");
                foreach (string line in meshStats) report.AppendLine(line);

                camera = new GameObject("M4 Audit Camera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(camera.gameObject, previewScene);
                camera.enabled = false;
                camera.cameraType = CameraType.Preview;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.018f, 0.024f, 0.03f, 1f);
                camera.orthographic = true;
                camera.orthographicSize = largest * 0.78f;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = largest * 10f;
                camera.allowHDR = true;
                camera.allowMSAA = false;
                camera.cullingMask = 1 << instance.layer;

                CreateLight(previewScene, "M4 Audit Key", new Vector3(1f, 2f, -2f), 1.15f, 1f);
                CreateLight(previewScene, "M4 Audit Fill", new Vector3(-2f, 0.5f, -0.5f), 0.55f, 1f);
                CreateLight(previewScene, "M4 Audit Rim", new Vector3(0f, 1.4f, 2f), 0.9f, 1f);

                target = new RenderTexture(ImageSize, ImageSize, 24, RenderTextureFormat.ARGB32)
                {
                    name = "M4 Audit Render Target",
                    antiAliasing = 1
                };
                target.Create();
                camera.targetTexture = target;
                capture = new Texture2D(ImageSize, ImageSize, TextureFormat.RGBA32, false, false);

                Vector3 center = bounds.center;
                for (int index = 0; index < 8; index++)
                {
                    float angle = index * Mathf.PI / 4f;
                    Vector3 direction = new Vector3(Mathf.Sin(angle), 0.28f, Mathf.Cos(angle)).normalized;
                    camera.transform.position = center + direction * largest * 3.2f;
                    camera.transform.LookAt(center);
                    camera.Render();
                    SaveCapture(target, capture, "artifacts/M4-Carbine-Turntable-" + (index + 1).ToString("00") + ".png");
                }

                // Save a wireframe view by rendering the intact source copy through GL.wireframe.
                camera.transform.position = center + new Vector3(1f, 1f, -1f).normalized * largest * 3.2f;
                camera.transform.LookAt(center);
                bool priorWireframe = GL.wireframe;
                try
                {
                    GL.wireframe = true;
                    camera.Render();
                }
                finally
                {
                    GL.wireframe = priorWireframe;
                }
                SaveCapture(target, capture, "artifacts/M4-Carbine-Wireframe.png");

                WriteUvLayout(allUvMeshes, "artifacts/M4-Carbine-UV-Layout.png");
                File.WriteAllText("artifacts/M4-Carbine-Inspection-Report.txt", report.ToString(), Encoding.UTF8);
                Debug.Log("SHOUTER_M4_AUDIT_OK meshes=" + meshCount + " vertices=" + vertices +
                    " triangles=" + triangles + " boundaryEdges=" + boundaryEdges +
                    " nonManifoldEdges=" + nonManifoldEdges + " missingUv=" + missingUvMeshes);
            }
            finally
            {
                if (camera) camera.targetTexture = null;
                if (target)
                {
                    target.Release();
                    UnityEngine.Object.DestroyImmediate(target);
                }
                if (capture) UnityEngine.Object.DestroyImmediate(capture);
                if (camera) UnityEngine.Object.DestroyImmediate(camera.gameObject);
                if (instance) UnityEngine.Object.DestroyImmediate(instance);
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void CreateLight(Scene scene, string name, Vector3 direction, float intensity, float colourTemperature)
        {
            var lightObject = new GameObject(name);
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = Color.white * colourTemperature;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);
        }

        private static void SaveCapture(RenderTexture source, Texture2D destination, string path)
        {
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = source;
                destination.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                destination.Apply(false, false);
                File.WriteAllBytes(path, destination.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private static int CountTriangles(Mesh mesh)
        {
            int count = 0;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                if (mesh.GetTopology(submesh) == MeshTopology.Triangles)
                    count += (int)mesh.GetIndexCount(submesh) / 3;
            return count;
        }

        private static void CountEdges(Mesh mesh, out int boundary, out int nonManifold)
        {
            var edgeUse = new Dictionary<ulong, int>();
            int[] indices = mesh.triangles;
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                AddEdge(indices[i], indices[i + 1], edgeUse);
                AddEdge(indices[i + 1], indices[i + 2], edgeUse);
                AddEdge(indices[i + 2], indices[i], edgeUse);
            }
            boundary = edgeUse.Values.Count(count => count == 1);
            nonManifold = edgeUse.Values.Count(count => count > 2);
        }

        private static void AddEdge(int first, int second, Dictionary<ulong, int> edgeUse)
        {
            uint a = (uint)Mathf.Min(first, second);
            uint b = (uint)Mathf.Max(first, second);
            ulong key = ((ulong)a << 32) | b;
            edgeUse.TryGetValue(key, out int count);
            edgeUse[key] = count + 1;
        }

        private static string MeshLine(string objectName, Mesh mesh, int triangles, int boundary, int nonManifold)
        {
            return objectName + " vertices=" + mesh.vertexCount + " triangles=" + triangles +
                " submeshes=" + mesh.subMeshCount + " uv0=" +
                (mesh.uv != null ? mesh.uv.Length : 0) +
                " boundaryEdges=" + boundary + " nonManifoldEdges=" + nonManifold +
                " bounds=" + mesh.bounds.size.ToString("F4");
        }

        private static void CollectMaterialArray(Material[] source, HashSet<Material> materials, HashSet<Texture> textures)
        {
            foreach (Material material in source) CollectMaterial(material, materials, textures);
        }

        private static void CollectMaterial(Material material, HashSet<Material> materials, HashSet<Texture> textures)
        {
            if (!material) return;
            materials.Add(material);
            string[] properties =
            {
                "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap",
                "_OcclusionMap", "_EmissionMap"
            };
            foreach (string property in properties)
            {
                if (!material.HasProperty(property)) continue;
                Texture texture = material.GetTexture(property);
                if (texture) textures.Add(texture);
            }
        }

        private static void WriteUvLayout(List<Mesh> meshes, string path)
        {
            const int size = 2048;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(246, 246, 242, 255);

            Color32 line = new Color32(25, 30, 34, 255);
            int triangles = 0;
            foreach (Mesh mesh in meshes)
            {
                Vector2[] uv = mesh.uv;
                int[] indices = mesh.triangles;
                for (int i = 0; i + 2 < indices.Length; i += 3)
                {
                    Vector2 a = uv[indices[i]];
                    Vector2 b = uv[indices[i + 1]];
                    Vector2 c = uv[indices[i + 2]];
                    DrawUvLine(pixels, size, a, b, line);
                    DrawUvLine(pixels, size, b, c, line);
                    DrawUvLine(pixels, size, c, a, line);
                    triangles++;
                }
            }

            var image = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "M4 UV Layout",
                filterMode = FilterMode.Point
            };
            image.SetPixels32(pixels);
            image.Apply(false, false);
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            if (triangles == 0)
                throw new InvalidOperationException("No UV triangles could be exported for the M4.");
        }

        private static void DrawUvLine(Color32[] pixels, int size, Vector2 a, Vector2 b, Color32 colour)
        {
            int x0 = Mathf.RoundToInt(Mathf.Clamp01(a.x) * (size - 1));
            int y0 = Mathf.RoundToInt((1f - Mathf.Clamp01(a.y)) * (size - 1));
            int x1 = Mathf.RoundToInt(Mathf.Clamp01(b.x) * (size - 1));
            int y1 = Mathf.RoundToInt((1f - Mathf.Clamp01(b.y)) * (size - 1));
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int error = dx + dy;
            while (true)
            {
                pixels[y0 * size + x0] = colour;
                if (x0 == x1 && y0 == y1) break;
                int twice = 2 * error;
                if (twice >= dy) { error += dy; x0 += sx; }
                if (twice <= dx) { error += dx; y0 += sy; }
            }
        }
    }
}
#endif
