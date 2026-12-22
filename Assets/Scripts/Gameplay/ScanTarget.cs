using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class ScanTarget : MonoBehaviour
    {
        [SerializeField] private Renderer[] renderers;
        private bool scanned;
        private MaterialPropertyBlock block;
        private Vector3 baseScale;
        private Light glowLight;
        private float scanBlend;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public bool IsScanned => scanned;

        private void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            baseScale = transform.localScale;
            glowLight = GetComponent<Light>();
            SetGlow(new Color(0.05f, 0.8f, 1f) * 2.2f);
        }

        private void Update()
        {
            float pulse = scanned
                ? 1f + Mathf.Sin(Time.time * 2.2f) * 0.012f
                : 1f + Mathf.Sin(Time.time * 2.0f) * 0.035f;

            if (scanned)
            {
                scanBlend = Mathf.MoveTowards(scanBlend, 1f, Time.deltaTime * 2.4f);
                if (glowLight)
                {
                    glowLight.color = Color.Lerp(new Color(0.05f, 0.62f, 0.92f), new Color(0.18f, 1f, 0.48f), scanBlend);
                    glowLight.intensity = Mathf.Lerp(1.8f, 0.75f, scanBlend);
                }
            }
            else if (glowLight)
            {
                glowLight.intensity = 1.55f + Mathf.Sin(Time.time * 2.0f) * 0.22f;
            }

            float size = Mathf.Lerp(1f, 1.16f, scanBlend);
            transform.localScale = baseScale * size * pulse;
        }

        public void MarkScanned()
        {
            if (scanned) return;
            scanned = true;
            SetGlow(new Color(0.2f, 1f, 0.5f) * 2.8f);
        }

        private void SetGlow(Color color)
        {
            if (renderers == null) return;
            foreach (var item in renderers)
            {
                if (!item) continue;
                item.GetPropertyBlock(block);
                block.SetColor(EmissionColor, color);
                item.SetPropertyBlock(block);
            }
        }
    }
}
