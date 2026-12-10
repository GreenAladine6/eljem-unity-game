using System;
using UnityEngine;

namespace ElJem
{
    public enum CombatTeam
    {
        Player,
        Enemy,
        Neutral
    }

    public sealed class ElJemCombatant : MonoBehaviour
    {
        [SerializeField] private CombatTeam team = CombatTeam.Neutral;
        [SerializeField] private float maxHealth = 100f;

        private float health;
        private bool isDead;
        private bool isBlocking;
        private bool isInvulnerable;

        public CombatTeam Team => team;
        public float Health => health;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDead;
        public bool IsBlocking => isBlocking;
        public bool IsInvulnerable => isInvulnerable;

        public event Action<ElJemCombatant> OnDied;
        public event Action<ElJemCombatant, float, float> OnHealthChanged;
        public event Action<ElJemCombatant, float> OnDamaged;
        public event Action<ElJemCombatant, float> OnBlocked;

        private void Awake()
        {
            health = Mathf.Max(1f, maxHealth);
        }

        public void Configure(CombatTeam combatTeam, float maxHealthValue)
        {
            team = combatTeam;
            maxHealth = Mathf.Max(1f, maxHealthValue);
            health = maxHealth;
            isDead = false;
            isBlocking = false;
            isInvulnerable = false;
            OnHealthChanged?.Invoke(this, health, maxHealth);
        }

        public void SetBlocking(bool blocking) => isBlocking = blocking;
        public void SetInvulnerable(bool invulnerable) => isInvulnerable = invulnerable;

        public void Heal(float amount)
        {
            if (isDead || amount <= 0f)
                return;
            health = Mathf.Min(maxHealth, health + amount);
            OnHealthChanged?.Invoke(this, health, maxHealth);
        }

        public void ApplyDamage(float damage)
        {
            if (isDead || isInvulnerable || damage <= 0f)
                return;

            if (isBlocking)
            {
                float chip = Mathf.Max(1f, damage * 0.2f);
                health = Mathf.Max(0f, health - chip);
                OnBlocked?.Invoke(this, chip);
                OnHealthChanged?.Invoke(this, health, maxHealth);
                if (health <= 0f)
                {
                    isDead = true;
                    OnDied?.Invoke(this);
                }
                return;
            }

            health = Mathf.Max(0f, health - damage);
            OnDamaged?.Invoke(this, damage);
            OnHealthChanged?.Invoke(this, health, maxHealth);

            if (health <= 0f)
            {
                isDead = true;
                OnDied?.Invoke(this);
            }
        }
    }
}
