using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerVitals : MonoBehaviour
    {
        [SerializeField] private float maximumHealth = 100f;
        [SerializeField] private float damageLockout = 0.28f;

        private float health;
        private float nextDamageTime;

        public float Health => health;
        public float MaximumHealth => maximumHealth;
        public bool IsDown => health <= 0f;

        private void Awake()
        {
            health = maximumHealth;
        }

        public bool ApplyDamage(float amount)
        {
            if (IsDown || Time.time < nextDamageTime || amount <= 0f)
                return false;

            health = Mathf.Max(0f, health - amount);
            nextDamageTime = Time.time + damageLockout;
            Debug.Log("SHOUTER_PLAYER_DAMAGED health=" + health.ToString("F0"));
            return true;
        }
    }
}
