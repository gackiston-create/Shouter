using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BodycamLensDriver : MonoBehaviour
    {
        private const float NoiseUpdateInterval = 1f / 30f;

        private Material lensMaterial;
        private BodycamSettings settings;
        private Transform playerRoot;
        private float nextNoiseUpdate;
        private float previousYaw;
        private float yawRate;
        public bool TracksPlayerRoot => playerRoot && playerRoot.GetComponent<FirstPersonExplorer>();

        private void Awake()
        {
            lensMaterial = Resources.Load<Material>("BodycamLensMaterial");
            settings = Resources.Load<BodycamSettings>("BodycamSettings");
            var explorer = GetComponentInParent<FirstPersonExplorer>();
            playerRoot = explorer ? explorer.transform : transform.root;
            if (playerRoot) previousYaw = playerRoot.eulerAngles.y;

            if (!lensMaterial)
            {
                Debug.LogError("SHOUTER_BODYCAM_LENS_MATERIAL_MISSING");
                enabled = false;
                return;
            }

            ApplyQualityPreset();
            lensMaterial.SetFloat("_LensBlood", 0f);
            Debug.Log("SHOUTER_BODYCAM_LENS_DRIVER_READY");
        }

        private void Update()
        {
            if (!lensMaterial) return;

            if (playerRoot)
            {
                float yaw = playerRoot.eulerAngles.y;
                float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
                yawRate = Mathf.DeltaAngle(previousYaw, yaw) / dt;
                previousYaw = yaw;
            }

            float roll = Mathf.Clamp(-yawRate * 0.00004f, -0.012f, 0.012f);
            lensMaterial.SetFloat("_Roll", roll);

            if (Time.unscaledTime >= nextNoiseUpdate)
            {
                nextNoiseUpdate = Time.unscaledTime + NoiseUpdateInterval;
                lensMaterial.SetVector("_NoiseOffset",
                    new Vector4(Random.value, Random.value, 0f, 0f));
            }
        }

        private void ApplyQualityPreset()
        {
            if (!settings) return;

            string qualityName = QualitySettings.names.Length > QualitySettings.GetQualityLevel()
                ? QualitySettings.names[QualitySettings.GetQualityLevel()].ToLowerInvariant()
                : string.Empty;
            BodycamSettings.LensPreset preset = qualityName.Contains("low")
                ? settings.low
                : qualityName.Contains("high") ? settings.high : settings.medium;
            if (preset == null) return;

            lensMaterial.SetFloat("_K1", preset.distortionK1);
            lensMaterial.SetFloat("_K2", preset.distortionK2);
            lensMaterial.SetFloat("_CA", preset.chromaticAberration);
            lensMaterial.SetFloat("_Vignette", preset.vignette);
            lensMaterial.SetFloat("_Grain", preset.grain);
            lensMaterial.SetFloat("_Sharpen", preset.sharpen);
        }
    }
}
