#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
            "Trigger", "MagRelease", "BoltRelease", "PistolGrip"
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
                    Renderer meshRenderer = filter.GetComponent<Renderer>();
                    if (meshRenderer && meshRenderer.enabled)
                        CollectMaterialArray(meshRenderer.sharedMaterials, materials, textures);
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
                int suppressedRenderers = instance.GetComponentsInChildren<Renderer>(true)
                    .Count(renderer => renderer && !renderer.enabled);
                report.AppendLine("RENDERERS=" + renderers.Length);
                report.AppendLine("SUPPRESSED_RENDERERS=" + suppressedRenderers);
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
                foreach (string socketName in foundSockets)
                {
                    Transform socket = allTransforms.First(transform => transform.name == socketName);
                    report.AppendLine("SOCKET_TRANSFORM " + socketName +
                        " local=" + socket.localPosition.ToString("F4") +
                        " world=" + socket.position.ToString("F4") +
                        " localRotation=" + socket.localRotation.eulerAngles.ToString("F2"));
                    if ((socketName == "RightHandGrip" || socketName == "LeftHandGrip") &&
                        socket.localPosition.sqrMagnitude < 0.0001f)
                        Debug.LogWarning("SHOUTER_M4_SOCKET_AT_ORIGIN name=" + socketName +
                            " — source hand-grip helper has no useful placement and requires geometry review.");
                }

                Transform pistolGrip = allTransforms.FirstOrDefault(transform => transform.name == "PistolGrip");
                Transform rightHandGrip = allTransforms.FirstOrDefault(transform => transform.name == "RightHandGrip");
                MeshFilter pistolGripFilter = pistolGrip
                    ? pistolGrip.GetComponent<MeshFilter>() ?? pistolGrip.GetComponentInChildren<MeshFilter>(true)
                    : null;
                if (!pistolGripFilter || !pistolGripFilter.sharedMesh || !rightHandGrip)
                    throw new InvalidOperationException("M4 PistolGrip mesh or RightHandGrip alias is missing.");
                Vector3 measuredGripCenter = pistolGripFilter.transform.TransformPoint(
                    pistolGripFilter.sharedMesh.bounds.center);
                float rightGripError = Vector3.Distance(rightHandGrip.position, measuredGripCenter);
                report.AppendLine("RIGHT_HAND_GRIP_SOURCE=PistolGrip.meshBounds.center");
                report.AppendLine("RIGHT_HAND_GRIP_MEASURED_CENTRE=" + measuredGripCenter.ToString("F4"));
                report.AppendLine("RIGHT_HAND_GRIP_ALIAS_POSITION=" + rightHandGrip.position.ToString("F4"));
                report.AppendLine("RIGHT_HAND_GRIP_CENTRE_ERROR_METRES=" + rightGripError.ToString("F6"));
                if (rightGripError > 0.001f)
                    throw new InvalidOperationException("RightHandGrip is not aligned to the PistolGrip mesh bounds centre: " +
                        rightGripError.ToString("F6") + "m");

                report.AppendLine("CALIBER=NOT_GEOMETRICALLY_VERIFIED; a bore and magazine width measurement is still required");
                report.AppendLine();
                report.AppendLine("PER_MESH");
                foreach (string line in meshStats) report.AppendLine(line);

                camera = new GameObject("M4 Audit Camera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(camera.gameObject, previewScene);
                camera.enabled = true;
                camera.cameraType = CameraType.Game;
                // PreviewScene objects render only when Camera.scene targets that scene explicitly.
                // Moving the Camera GameObject alone does not set Camera.scene.
                camera.scene = previewScene;
                var cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
                if (!cameraData) cameraData = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderType = CameraRenderType.Base;
                cameraData.renderPostProcessing = false;
                camera.useOcclusionCulling = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.018f, 0.024f, 0.03f, 1f);
                camera.orthographic = true;
                camera.orthographicSize = largest * 0.78f;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = largest * 10f;
                camera.allowHDR = true;
                camera.allowMSAA = false;
                // The PreviewScene property isolates this audit; include every child layer
                // so nested imported mesh renderers cannot be silently culled.
                camera.cullingMask = ~0;
                Renderer[] previewRenderers = instance.GetComponentsInChildren<Renderer>(true)
                    .Where(renderer => renderer && renderer.enabled && !renderer.forceRenderingOff)
                    .ToArray();
                if (previewRenderers.Length == 0)
                    throw new InvalidOperationException("The M4 prefab has no enabled renderers for the audit camera.");
                if (!camera.scene.IsValid() || camera.scene != previewScene)
                    throw new InvalidOperationException("M4 audit camera is not scoped to its isolated PreviewScene.");
                report.AppendLine("CAMERA_SCENE=" + camera.scene.name);
                report.AppendLine("CAMERA_CULLING_MASK=" + camera.cullingMask);
                report.AppendLine("ENABLED_PREVIEW_RENDERERS=" + previewRenderers.Length);
                report.AppendLine("RENDERER_LAYERS=" + string.Join(",",
                    previewRenderers.Select(renderer => renderer.gameObject.layer).Distinct().OrderBy(layer => layer)));
                Debug.Log("SHOUTER_M4_AUDIT_CAMERA scene=" + camera.scene.name +
                    " enabledRenderers=" + previewRenderers.Length + " cullingMask=" + camera.cullingMask);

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
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active URP does not support StandardRequest for the M4 audit Base Camera.");

                Vector3 center = bounds.center;
                var viewHashes = new HashSet<string>(StringComparer.Ordinal);
                var captureStats = new List<string>();
                for (int index = 0; index < 8; index++)
                {
                    float angle = index * Mathf.PI / 4f;
                    Vector3 direction = new Vector3(Mathf.Sin(angle), 0.28f, Mathf.Cos(angle)).normalized;
                    camera.transform.position = center + direction * largest * 3.2f;
                    camera.transform.LookAt(center);
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    string path = "artifacts/M4-Carbine-Turntable-" + (index + 1).ToString("00") + ".png";
                    string hash = SaveCapture(target, capture, path, out string stats);
                    if (!viewHashes.Add(hash))
                        throw new InvalidOperationException("M4 turntable view " + (index + 1) +
                            " is pixel-identical to another angle. URP camera movement did not produce unique evidence.");
                    captureStats.Add(path + " sha256=" + hash + " " + stats);
                }
                if (viewHashes.Count < 8)
                    throw new InvalidOperationException("M4 audit did not produce eight unique turntable views.");

                camera.transform.position = center + new Vector3(1f, 1f, -1f).normalized * largest * 3.2f;
                camera.transform.LookAt(center);
                int wireframePixels = WriteWireframe(instance, camera, "artifacts/M4-Carbine-Wireframe.png");
                if (wireframePixels < 1000)
                    throw new InvalidOperationException("M4 wireframe contains too few projected edge pixels: " + wireframePixels);

                report.AppendLine("RENDER_API=URP StandardRequest (Base Camera)");
                report.AppendLine("UNIQUE_TURNTABLE_VIEWS=" + viewHashes.Count);
                report.AppendLine("WIRE_FRAME_PIXELS=" + wireframePixels);
                report.AppendLine("CAPTURE_STATS");
                foreach (string line in captureStats) report.AppendLine(line);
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

        private static string SaveCapture(RenderTexture source, Texture2D destination, string path, out string statistics)
        {
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = source;
                destination.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                destination.Apply(false, false);

                Color32[] pixels = destination.GetPixels32();
                double sum = 0d;
                double sumSquares = 0d;
                int foreground = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 pixel = pixels[i];
                    double luminance = (pixel.r * 0.2126d + pixel.g * 0.7152d + pixel.b * 0.0722d) / 255d;
                    sum += luminance;
                    sumSquares += luminance * luminance;
                    if (pixel.r > 28 || pixel.g > 31 || pixel.b > 36) foreground++;
                }

                double mean = sum / pixels.Length;
                double variance = Math.Max(0d, sumSquares / pixels.Length - mean * mean);
                double deviation = Math.Sqrt(variance);
                double coverage = foreground / (double)pixels.Length;
                statistics = "mean=" + mean.ToString("F4") +
                    " stddev=" + deviation.ToString("F4") +
                    " foreground=" + coverage.ToString("F4");
                if (deviation < 0.012d || coverage < 0.003d)
                    throw new InvalidOperationException("M4 render is blank or nearly blank for " + path + ": " + statistics);

                byte[] png = destination.EncodeToPNG();
                if (png == null || png.Length < 4096)
                    throw new InvalidOperationException("M4 render PNG is unexpectedly small for " + path);
                File.WriteAllBytes(path, png);
                using (SHA256 sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(png)).Replace("-", "").ToLowerInvariant();
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private static int WriteWireframe(GameObject root, Camera camera, string path)
        {
            const int size = ImageSize;
            Color32 background = new Color32(10, 14, 18, 255);
            Color32 line = new Color32(188, 208, 222, 255);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = background;

            int edgeCount = 0;
            var edgePixels = new HashSet<int>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                Renderer renderer = filter.GetComponent<Renderer>();
                if (!mesh || !renderer || !renderer.enabled) continue;
                Vector3[] vertices = mesh.vertices;
                var uniqueEdges = new HashSet<ulong>();
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    if (mesh.GetTopology(submesh) != MeshTopology.Triangles) continue;
                    int[] indices = mesh.GetIndices(submesh);
                    for (int i = 0; i + 2 < indices.Length; i += 3)
                    {
                        AddProjectedEdge(indices[i], indices[i + 1], vertices, filter.transform, camera,
                            uniqueEdges, pixels, edgePixels, line, size, ref edgeCount);
                        AddProjectedEdge(indices[i + 1], indices[i + 2], vertices, filter.transform, camera,
                            uniqueEdges, pixels, edgePixels, line, size, ref edgeCount);
                        AddProjectedEdge(indices[i + 2], indices[i], vertices, filter.transform, camera,
                            uniqueEdges, pixels, edgePixels, line, size, ref edgeCount);
                    }
                }
            }

            var image = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "M4 Carbine CPU Wireframe",
                filterMode = FilterMode.Point
            };
            image.SetPixels32(pixels);
            image.Apply(false, false);
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("SHOUTER_M4_WIREFRAME edges=" + edgeCount + " litPixels=" + edgePixels.Count);
            return edgePixels.Count;
        }

        private static void AddProjectedEdge(int first, int second, Vector3[] vertices,
            Transform meshTransform, Camera camera, HashSet<ulong> uniqueEdges,
            Color32[] pixels, HashSet<int> edgePixels, Color32 colour, int size, ref int edgeCount)
        {
            if (first < 0 || second < 0 || first >= vertices.Length || second >= vertices.Length || first == second)
                return;
            uint a = (uint)Mathf.Min(first, second);
            uint b = (uint)Mathf.Max(first, second);
            ulong key = ((ulong)a << 32) | b;
            if (!uniqueEdges.Add(key)) return;

            Vector3 worldA = meshTransform.TransformPoint(vertices[first]);
            Vector3 worldB = meshTransform.TransformPoint(vertices[second]);
            Vector3 screenA = camera.WorldToScreenPoint(worldA);
            Vector3 screenB = camera.WorldToScreenPoint(worldB);
            if (screenA.z <= camera.nearClipPlane || screenB.z <= camera.nearClipPlane)
                return;
            if (screenA.x < -size || screenA.x > size * 2f || screenA.y < -size ||
                screenA.y > size * 2f || screenB.x < -size || screenB.x > size * 2f ||
                screenB.y < -size || screenB.y > size * 2f)
                return;

            int x0 = Mathf.RoundToInt(screenA.x);
            int y0 = Mathf.RoundToInt(screenA.y);
            int x1 = Mathf.RoundToInt(screenB.x);
            int y1 = Mathf.RoundToInt(screenB.y);
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int error = dx + dy;
            int safety = size * 3;
            edgeCount++;
            while (safety-- > 0)
            {
                if (x0 >= 0 && x0 < size && y0 >= 0 && y0 < size)
                {
                    int pixelIndex = y0 * size + x0;
                    pixels[pixelIndex] = colour;
                    edgePixels.Add(pixelIndex);
                }
                if (x0 == x1 && y0 == y1) break;
                int twice = 2 * error;
                if (twice >= dy) { error += dy; x0 += sx; }
                if (twice <= dx) { error += dx; y0 += sy; }
                if (x0 < -size || x0 > size * 2 || y0 < -size || y0 > size * 2) break;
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
