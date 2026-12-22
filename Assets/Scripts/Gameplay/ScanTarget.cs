using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class ScanTarget : MonoBehaviour
    {
        [SerializeField] private Renderer[] renderers;
        private bool scanned;
        private MaterialPropertyBlock block;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public bool IsScanned => scanned;

        private void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            SetGlow(new Color(0.05f, 0.8f, 1f) * 2.2f);
        }

        public void MarkScanned()
        {
            if (scanned) return;
            scanned = true;
            SetGlow(new Color(0.25f, 1f, 0.55f) * 2.8f);
            transform.localScale *= 1.16f;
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
