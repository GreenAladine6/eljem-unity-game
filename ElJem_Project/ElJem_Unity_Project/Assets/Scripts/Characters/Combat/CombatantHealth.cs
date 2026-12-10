using System;
using UnityEngine;

namespace ElJem.Characters.Combat
{
    public sealed class CombatantHealth : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maximumHealth = 100f;
        [SerializeField, Range(0f, 1f)] private float blockDamageMultiplier = 0.22f;

        private float currentHealth;
        private float dodgeUntil;
        private bool defeated;

        public float MaximumHealth => maximumHealth;
        public float CurrentHealth => currentHealth;
        public bool IsDefeated => defeated;
        public bool IsBlocking { get; private set; }
        public bool IsDodging => Time.time < dodgeUntil;

        public event Action<float, float> HealthChanged;
        public event Action<float> Damaged;
        public event Action Defeated;

        private void Awake()
        {
            currentHealth = maximumHealth;
        }

        public void Initialize(float health)
        {
            maximumHealth = Mathf.Max(1f, health);
            Restore();
        }

        public void SetBlocking(bool blocking)
        {
            IsBlocking = blocking;
        }

        public void BeginDodgeWindow(float duration)
        {
            dodgeUntil = Mathf.Max(dodgeUntil, Time.time + Mathf.Max(0f, duration));
        }

        public float ApplyDamage(float amount)
        {
            if (defeated || amount <= 0f || IsDodging)
                return 0f;

            float applied = IsBlocking ? amount * blockDamageMultiplier : amount;
            currentHealth = Mathf.Max(0f, currentHealth - applied);
            HealthChanged?.Invoke(currentHealth, maximumHealth);
            Damaged?.Invoke(applied);

            if (currentHealth <= 0f)
            {
                defeated = true;
                IsBlocking = false;
                Defeated?.Invoke();
            }

            return applied;
        }

        public void Restore()
        {
            currentHealth = maximumHealth;
            dodgeUntil = 0f;
            defeated = false;
            IsBlocking = false;
            HealthChanged?.Invoke(currentHealth, maximumHealth);
        }
    }
}
