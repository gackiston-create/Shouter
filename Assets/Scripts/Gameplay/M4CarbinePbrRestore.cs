using System.Collections;
using UnityEngine;

namespace Shouter.Gameplay
{
    /// <summary>
    /// Restores the source-authored material slots after the legacy weapon loader
    /// applies its generic single-material fallback to imported viewmodels.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M4CarbinePbrRestore : MonoBehaviour
    {
        private Renderer[] renderers;
        private Material[][] authoredMaterials;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            authoredMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
                authoredMaterials[i] = renderers[i].sharedMaterials;
        }

        private IEnumerator Start()
        {
            // The current WeaponController assigns its fallback material during Awake.
            // Restore the authored multi-slot PBR materials after that initialization.
            yield return null;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].sharedMaterials = authoredMaterials[i];
                    renderers[i].enabled = true;
                    renderers[i].forceRenderingOff = false;
                }
            }
            Debug.Log("SHOUTER_USER_M4_CARBINE_PBR_RESTORED renderers=" + renderers.Length);
            enabled = false;
        }
    }
}
