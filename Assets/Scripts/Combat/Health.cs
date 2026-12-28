using System;
using UnityEngine;

namespace IronlineClash.Combat
{
    /// <summary>
    /// Reusable health component (default 100 HP) implementing IDamageable.
    /// Keeps damage state separate from visuals so Phase 3 can make it server-authoritative.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 100f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0f;
        public float NormalizedHealth => maxHealth > 0f ? Mathf.Clamp01(CurrentHealth / maxHealth) : 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, GameObject> OnDamaged;
        public event Action<GameObject> OnDied;
        public event Action OnRespawned;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void TakeDamage(float amount, GameObject attacker)
        {
            if (!IsAlive || amount <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(amount, attacker);

            if (CurrentHealth <= 0f)
            {
                OnDied?.Invoke(attacker);
            }
        }

        /// <summary>
        /// Restores full health (called by RespawnController after the respawn timer).
        /// </summary>
        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnRespawned?.Invoke();
        }
    }
}
