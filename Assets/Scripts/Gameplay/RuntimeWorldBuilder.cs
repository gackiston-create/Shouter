using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Shouter.Gameplay
{
    public static class RuntimeWorldBuilder
    {
        private static Material floorMaterial;
        private static Material wallMaterial;
        private static Material trimMaterial;
        private static Material metalMaterial;
        private static Material lightMaterial;
        private static Material markerMaterial;

        public static void Build()
        {
            ConfigureAtmosphere();
            OutdoorWorldBuilder.Build();
            CreateDust();
            CreateMarkers();
            CreatePlayer();
        }

        private static void ConfigureAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.2f, 0.25f);
            RenderSettings.ambientEquatorColor = new Color(0.065f, 0.08f, 0.095f);
            RenderSettings.ambientGroundColor = new Color(0.018f, 0.022f, 0.028f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.06f, 0.075f);
            RenderSettings.fogDensity = 0.012f;

            var volumeObject = new GameObject("Bodycam Post Processing");
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.35f);
            bloom.intensity.Override(0.12f);
            bloom.scatter.Override(0.42f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.39f);
            vignette.smoothness.Override(0.42f);
            vignette.rounded.Override(false);

            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.Override(0.19f);
            grain.response.Override(0.72f);

            var color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(8f);
            color.saturation.Override(-17f);
            color.postExposure.Override(-0.32f);

            var chromatic = profile.Add<ChromaticAberration>(true);
            chromatic.intensity.Override(0.065f);

            var lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(-0.12f);
            lens.xMultiplier.Override(0.82f);
            lens.yMultiplier.Override(0.82f);
            lens.scale.Override(1.02f);
        }

        private static void CreateMaterials()
        {
            floorMaterial = MakeMaterial("Wet concrete", new Color(0.07f, 0.085f, 0.095f), 0.22f, 0.62f);
            wallMaterial = MakeMaterial("Painted concrete", new Color(0.105f, 0.125f, 0.145f), 0.05f, 0.58f);
            trimMaterial = MakeMaterial("Dark architectural trim", new Color(0.025f, 0.034f, 0.042f), 0.48f, 0.62f);
            metalMaterial = MakeMaterial("Brushed steel", new Color(0.18f, 0.21f, 0.23f), 0.72f, 0.58f);
            lightMaterial = MakeMaterial("Cool LED diffuser", new Color(0.42f, 0.58f, 0.68f), 0f, 0.3f, true, 0.65f);
            markerMaterial = MakeMaterial("Resonance cyan", new Color(0.02f, 0.34f, 0.48f), 0.12f, 0.3f, true, 2.6f);

            AddSurfaceDetail(floorMaterial, 0.075f, 2.0f, 1.0f);
            AddSurfaceDetail(wallMaterial, 0.045f, 1.5f, 0.72f);
            AddSurfaceDetail(trimMaterial, 0.025f, 2.5f, 0.55f);
            AddSurfaceDetail(metalMaterial, 0.018f, 5.0f, 0.42f);
        }

        private static void CreateArchitecture()
        {
            CreateBox("Main floor", new Vector3(0f, -0.25f, 0f), new Vector3(28f, 0.5f, 28f), floorMaterial);
            CreateBox("Ceiling slab", new Vector3(0f, 4.25f, 0f), new Vector3(28f, 0.5f, 28f), trimMaterial);

            CreateWall(new Vector3(0f, 2f, 14f), new Vector3(28f, 4f, 0.5f));
            CreateWall(new Vector3(0f, 2f, -14f), new Vector3(28f, 4f, 0.5f));
            CreateWall(new Vector3(14f, 2f, 0f), new Vector3(0.5f, 4f, 28f));
            CreateWall(new Vector3(-14f, 2f, 0f), new Vector3(0.5f, 4f, 28f));

            // Keep the central sightline clear for the opening encounter. The old
            // center-row piers sat directly between the player and opponent, blocking
            // both player hitscan and hostile line-of-sight from the first frame.
            for (int i = 0; i < 6; i++)
            {
                float x = i % 2 == 0 ? -9f : 9f;
                float z = 2.8f + (i / 2) * 6.2f;
                CreateBox("Structural concrete pier", new Vector3(x, 1.95f, z),
                    new Vector3(0.76f, 3.9f, 0.76f), wallMaterial);
                CreateBox("Pier steel foot", new Vector3(x, 0.16f, z),
                    new Vector3(0.92f, 0.28f, 0.92f), metalMaterial);
                CreateBox("Pier capital", new Vector3(x, 3.78f, z),
                    new Vector3(1.02f, 0.22f, 1.02f), trimMaterial);
            }

            for (int i = -2; i <= 2; i++)
            {
                float x = i * 4.6f;
                CreateBox("Ceiling service beam", new Vector3(x, 3.95f, 0f),
                    new Vector3(0.12f, 0.16f, 27f), metalMaterial);
                CreateBox("Floor expansion joint", new Vector3(x, 0.006f, 0f),
                    new Vector3(0.025f, 0.012f, 27f), trimMaterial);
            }

            for (int i = 0; i < 6; i++)
            {
                float z = -10.5f + i * 4.2f;
                CreateBox("Wall reinforcement", new Vector3(0f, 0.38f, z),
                    new Vector3(27.5f, 0.12f, 0.14f), metalMaterial);
                CreateBox("Upper wall reveal", new Vector3(0f, 3.55f, z),
                    new Vector3(27.5f, 0.08f, 0.12f), trimMaterial);
            }

            CreateBox("Cable tray left", new Vector3(-11.9f, 3.52f, 0f),
                new Vector3(0.42f, 0.16f, 26f), metalMaterial);
            CreateBox("Cable tray right", new Vector3(11.9f, 3.52f, 0f),
                new Vector3(0.42f, 0.16f, 26f), metalMaterial);

            for (int i = 0; i < 9; i++)
            {
                float z = -11f + i * 2.75f;
                CreateBox("Floor drainage channel", new Vector3(-8.8f, 0.008f, z),
                    new Vector3(0.16f, 0.018f, 1.7f), metalMaterial);
                CreateBox("Floor drainage channel", new Vector3(8.8f, 0.008f, z),
                    new Vector3(0.16f, 0.018f, 1.7f), metalMaterial);
            }

            CreateBox("Inspection bay platform", new Vector3(0f, 0.12f, 10.2f),
                new Vector3(8f, 0.24f, 3.2f), trimMaterial);
            CreateBox("Inspection bay rear panel", new Vector3(0f, 2.2f, 13.55f),
                new Vector3(7.5f, 3.5f, 0.18f), metalMaterial);
            CreateBox("Rear panel illuminated strip", new Vector3(0f, 3.82f, 13.42f),
                new Vector3(6.8f, 0.045f, 0.05f), lightMaterial);

            // Restrained reflective patches create floor variation without expensive decals.
            for (int i = 0; i < 8; i++)
            {
                float x = ((i * 7) % 17) - 8f;
                float z = ((i * 11) % 21) - 10f;
                var patch = CreateBox("Subtle floor sheen", new Vector3(x, 0.004f, z),
                    new Vector3(1.4f + (i % 3) * 0.55f, 0.008f, 0.7f + (i % 2) * 0.35f), floorMaterial);
                patch.transform.rotation = Quaternion.Euler(0f, (i * 23) % 90, 0f);
            }
        }

        private static void CreatePracticalLights()
        {
            var key = new GameObject("Soft overhead key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 0.85f;
            key.color = new Color(0.72f, 0.82f, 0.94f);
            key.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            key.shadows = LightShadows.Soft;

            for (int i = 0; i < 5; i++)
            {
                float z = -9.5f + i * 4.7f;
                CreateBox("Ceiling LED housing", new Vector3(0f, 3.94f, z),
                    new Vector3(3.2f, 0.09f, 0.34f), trimMaterial);
                CreateBox("Ceiling LED diffuser", new Vector3(0f, 3.885f, z),
                    new Vector3(2.85f, 0.035f, 0.2f), lightMaterial);

                var lamp = new GameObject("Ceiling practical light").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = new Color(0.63f, 0.78f, 0.94f);
                lamp.intensity = 32f;
                lamp.range = 6.5f;
                lamp.shadows = LightShadows.None;
                lamp.transform.position = new Vector3(0f, 3.45f, z);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    var guide = new GameObject("Wall guide light").AddComponent<Light>();
                    guide.type = LightType.Point;
                    guide.color = new Color(0.12f, 0.48f, 0.68f);
                    guide.intensity = 4f;
                    guide.range = 3.4f;
                    guide.shadows = LightShadows.None;
                    guide.transform.position = new Vector3(side * 13.45f, 1.1f, -8f + i * 8f);
                }
            }
        }

        private static void CreateMarkers()
        {
            for (int i = 0; i < 6; i++)
            {
                var target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                target.name = $"Resonance Marker {i + 1}";
                // Keep every scan marker outside the opening player-to-opponent firing lane.
                // Trigger colliders are intentionally queryable for scanning, but combat
                // raycasts also include triggers so markers must not sit on the centerline.
                float markerX = i % 3 == 1
                    ? (i < 3 ? -4.5f : 4.5f)
                    : (i % 3 == 0 ? -7f : 7f);
                target.transform.position = new Vector3(markerX, 1.42f, -5f + (i / 3) * 5.4f);
                target.transform.localScale = Vector3.one * 0.48f;
                target.GetComponent<Renderer>().sharedMaterial = markerMaterial;
                target.AddComponent<ScanTarget>();
                var markerCollider = target.GetComponent<Collider>();
                if (markerCollider) markerCollider.isTrigger = true;

                var halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                halo.name = "Marker halo";
                halo.transform.SetParent(target.transform, false);
                halo.transform.localPosition = Vector3.zero;
                halo.transform.localRotation = Quaternion.identity;
                halo.transform.localScale = new Vector3(1.7f, 0.018f, 1.7f);
                halo.GetComponent<Renderer>().sharedMaterial = lightMaterial;
                var haloCollider = halo.GetComponent<Collider>();
                if (haloCollider) haloCollider.enabled = false;

                var light = target.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.05f, 0.62f, 0.92f);
                light.intensity = 2.5f;
                light.range = 3.6f;
                light.shadows = LightShadows.None;
            }
        }

        private static void CreateDust()
        {
            var dustObject = new GameObject("Atmospheric dust");
            var dust = dustObject.AddComponent<ParticleSystem>();
            var main = dust.main;
            main.loop = true;
            main.duration = 12f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.015f, 0.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            main.startColor = new Color(0.72f, 0.82f, 0.88f, 0.25f);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = dust.emission;
            emission.rateOverTime = 8f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 3f, 24f);

            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            bool urpActive = GraphicsSettings.currentRenderPipeline != null;
            var shader = urpActive
                ? (Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                   Shader.Find("Universal Render Pipeline/Unlit"))
                : (Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Unlit/Color"));
            if (!shader || !shader.isSupported) shader = Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported)
                throw new System.InvalidOperationException("No supported shader is available for atmospheric dust.");
            var dustMaterial = new Material(shader);
            dustMaterial.color = new Color(0.62f, 0.72f, 0.78f, 0.28f);
            renderer.sharedMaterial = dustMaterial;
        }

        private static void CreatePlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0f, -10.5f);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.74f;
            controller.radius = 0.31f;
            controller.center = new Vector3(0f, 0.87f, 0f);
            controller.slopeLimit = 48f;
            controller.stepOffset = 0.28f;
            controller.skinWidth = 0.035f;
            controller.minMoveDistance = 0f;

            var cameraObject = new GameObject("Bodycam Camera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.57f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 88f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.018f, 0.026f, 0.034f, 1f);
            camera.nearClipPlane = 0.055f;
            camera.farClipPlane = 550f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            var urpCamera = cameraObject.GetComponent<UniversalAdditionalCameraData>();
            if (!urpCamera) urpCamera = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            urpCamera.renderPostProcessing = true;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<WeaponController>();
            cameraObject.AddComponent<BodycamCameraEffects>();

            player.AddComponent<FirstPersonExplorer>();
            player.AddComponent<PlayerVitals>();
            player.AddComponent<TouchInputBridge>();
            player.AddComponent<BodycamHUD>();
        }

        private static void CreateWall(Vector3 position, Vector3 scale)
        {
            CreateBox("Facility wall", position, scale, wallMaterial);
        }

        private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static void AddSurfaceDetail(Material material, float amplitude, float frequency, float normalStrength)
        {
            const int size = 256;
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = material.name + " - procedural surface",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var heights = new float[size * size];
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float broad = Mathf.PerlinNoise(u * 7.0f * frequency + 13.7f, v * 7.0f * frequency + 4.1f);
                float medium = Mathf.PerlinNoise(u * 31.0f * frequency + 2.3f, v * 31.0f * frequency + 19.1f);
                float fine = Mathf.PerlinNoise(u * 117.0f * frequency + 8.9f, v * 117.0f * frequency + 31.7f);
                float grain = (broad - 0.5f) * 0.42f + (medium - 0.5f) * 0.38f + (fine - 0.5f) * 0.20f;
                heights[y * size + x] = grain;
                byte shade = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * (1f + grain * amplitude)), 0, 255);
                pixels[y * size + x] = new Color32(shade, shade, shade, 255);
            }
            albedo.SetPixels32(pixels);
            albedo.Apply(true, true);

            var normal = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = material.name + " - procedural normal",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var normalPixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int left = y * size + (x + size - 1) % size;
                int right = y * size + (x + 1) % size;
                int down = ((y + size - 1) % size) * size + x;
                int up = ((y + 1) % size) * size + x;
                float dx = (heights[right] - heights[left]) * normalStrength * 7f;
                float dy = (heights[up] - heights[down]) * normalStrength * 7f;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                normalPixels[y * size + x] = new Color32(
                    (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                    (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                    (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 255);
            }
            normal.SetPixels32(normalPixels);
            normal.Apply(true, true);

            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", Vector2.one * 3f);
            }
            if (material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", normalStrength);
                material.EnableKeyword("_NORMALMAP");
            }
        }

        private static Material MakeMaterial(string name, Color color, float metallic,
            float smoothness, bool emission = false, float emissionStrength = 1f)
        {
            bool urpActive = GraphicsSettings.currentRenderPipeline != null;
            var shader = urpActive
                ? (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit"))
                : (Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse"));
            if (!shader || !shader.isSupported) shader = Shader.Find("Unlit/Color");
            if (!shader || !shader.isSupported)
                throw new System.InvalidOperationException("No supported surface shader is available for " + name + ".");
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (emission && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emissionStrength);
            }
            return material;
        }
    }
}
