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

        public bool IsDefeated => defeated;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                originalColors[i] = renderers[i].material.color;
        }

        public void ApplyDamage(float amount, Vector3 point, Vector3 normal)
        {
            if (defeated) return;
            health -= Mathf.Max(0f, amount);
            hitFlashUntil = Time.time + 0.09f;
            if (health <= 0f)
            {
                defeated = true;
                var controller = GetComponent<CharacterController>();
                if (controller) controller.enabled = false;
                var patrol = GetComponent<FieldOperatorPatrol>();
                if (patrol) patrol.enabled = false;
                var animator = GetComponentInChildren<Animator>();
                if (animator) animator.speed = 0f;
                foreach (var body in GetComponentsInChildren<Rigidbody>())
                    body.isKinematic = false;
                transform.localScale = new Vector3(1f, 0.12f, 1f);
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
