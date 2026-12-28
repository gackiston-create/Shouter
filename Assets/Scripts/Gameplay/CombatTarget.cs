using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class CombatTarget : MonoBehaviour
    {
        [SerializeField] private float health = 100f;
        private Renderer[] renderers;
        private Color[] originalColors;
        private float hitFlashUntil;
        private bool defeated;
        private HumanoidRagdoll ragdoll;

        public bool IsDefeated => defeated;
        public float Health => Mathf.Max(0f, health);

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                originalColors[i] = renderers[i] ? renderers[i].material.color : Color.white;

            ragdoll = GetComponent<HumanoidRagdoll>();
            if (!ragdoll) ragdoll = gameObject.AddComponent<HumanoidRagdoll>();
        }

        public void ApplyDamage(float amount, Vector3 point, Vector3 normal)
        {
            if (defeated) return;
            health -= Mathf.Max(0f, amount);
            Debug.Log("SHOUTER_TARGET_HIT health=" + Mathf.Max(0f, health).ToString("F0"));
            hitFlashUntil = Time.time + 0.09f;
            if (health > 0f) return;

            defeated = true;
            Debug.Log("SHOUTER_TARGET_NEUTRALIZED");

            CharacterController controller = GetComponent<CharacterController>();
            if (controller) controller.enabled = false;

            FieldOperatorPatrol patrol = GetComponent<FieldOperatorPatrol>();
            if (patrol) patrol.enabled = false;

            // Disable only trigger hitboxes. The non-trigger colliders on the
            // humanoid bones are the ragdoll's physical collision shapes.
            Collider[] allColliders = GetComponentsInChildren<Collider>(true);
            foreach (Collider collider in allColliders)
                if (collider && collider.isTrigger) collider.enabled = false;

            Vector3 impulseDirection = normal.sqrMagnitude > 0.001f ? -normal.normalized : -transform.forward;
            Vector3 impulse = impulseDirection * Mathf.Clamp(amount * 0.08f, 1.5f, 6f);
            if (ragdoll) ragdoll.Activate(point, impulse);
            else
            {
                Animator animator = GetComponentInChildren<Animator>();
                if (animator) animator.enabled = false;
                Debug.LogError("SHOUTER_RAGDOLL_MISSING: target was defeated without a configured ragdoll.");
            }
        }

        private void Update()
        {
            if (renderers == null) return;
            bool flash = Time.time < hitFlashUntil;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] && renderers[i].material)
                    renderers[i].material.color = flash ? Color.white : originalColors[i];
        }
    }
}
