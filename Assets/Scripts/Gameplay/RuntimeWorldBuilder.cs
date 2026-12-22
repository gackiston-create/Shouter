using UnityEngine;

namespace Shouter.Gameplay
{
    public static class RuntimeWorldBuilder
    {
        public static void Build()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.23f, 0.3f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.09f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.025f, 0.03f, 0.04f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Facility Floor";
            floor.transform.position = new Vector3(0, -0.25f, 0);
            floor.transform.localScale = new Vector3(28, 0.5f, 28);
            ApplyMaterial(floor, new Color(0.075f, 0.09f, 0.11f), 0.72f);

            CreateWall(new Vector3(0, 2, 14), new Vector3(28, 4, 0.5f));
            CreateWall(new Vector3(0, 2, -14), new Vector3(28, 4, 0.5f));
            CreateWall(new Vector3(14, 2, 0), new Vector3(0.5f, 4, 28));
            CreateWall(new Vector3(-14, 2, 0), new Vector3(0.5f, 4, 28));

            for (int i = 0; i < 7; i++)
            {
                float x = (i % 3 - 1) * 7f;
                float z = 3f + (i / 3) * 4.2f;
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = "Architectural Column";
                pillar.transform.position = new Vector3(x, 1.6f, z);
                pillar.transform.localScale = new Vector3(0.7f, 3.2f, 0.7f);
                ApplyMaterial(pillar, new Color(0.12f, 0.15f, 0.18f), 0.82f);
            }

            for (int i = 0; i < 6; i++)
            {
                var target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                target.name = $"Resonance Marker {i + 1}";
                target.transform.position = new Vector3((i % 3 - 1) * 7f, 1.45f, -5f + (i / 3) * 5f);
                target.transform.localScale = Vector3.one * 0.62f;
                ApplyMaterial(target, new Color(0.02f, 0.35f, 0.55f), 0.25f, true);
                target.AddComponent<ScanTarget>();
                var light = target.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.05f, 0.65f, 1f);
                light.intensity = 2.2f;
                light.range = 4.5f;
            }

            var key = new GameObject("Soft Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 0.75f;
            key.transform.rotation = Quaternion.Euler(48f, -28f, 0f);

            var player = new GameObject("Player");
            player.transform.position = new Vector3(0, 0.1f, -10f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.75f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0, 0.88f, 0);
            var cameraObject = new GameObject("Player Camera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.58f, 0);
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            player.AddComponent<FirstPersonExplorer>();
            player.AddComponent<TouchInputBridge>();
        }

        private static void CreateWall(Vector3 position, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Facility Wall";
            wall.transform.position = position;
            wall.transform.localScale = scale;
            ApplyMaterial(wall, new Color(0.09f, 0.11f, 0.14f), 0.78f);
        }

        private static void ApplyMaterial(GameObject obj, Color color, float smoothness, bool emissive = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (emissive && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 2.5f);
            }
            obj.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
