using Sandbox.Runtime.Core;
using Sandbox.Runtime.Gun;
using Sandbox.Runtime.Health;
using System;
using UnityEngine;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Holds the enemy health. Implements IDamageable so the pistol and projectiles can hurt it.
    /// A health bar only needs to listen to HealthChanged or read Normalized.
    /// </summary>
    public class EnemyHealth : MonoBehaviour, IDamageable, IHealth
    {
        [SerializeField] private float _maxHealth = 100f;

        /// <summary>Parameters: current health, max health.</summary>
        public event Action<float, float> HealthChanged;
        public event Action Died;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => _maxHealth;
        public float Normalized => _maxHealth > 0f ? CurrentHealth / _maxHealth : 0f;
        public bool IsDead => CurrentHealth <= 0f;

        private void Awake() { CurrentHealth = _maxHealth; }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            LoggerManager.Info(LogCategory.Enemy, $"Took {amount} damage. Health: {CurrentHealth}/{_maxHealth}", this);

            HealthChanged?.Invoke(CurrentHealth, _maxHealth);

            if (IsDead)
            {
                LoggerManager.Info(LogCategory.Enemy, "Died.", this);
                Died?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Min(_maxHealth, CurrentHealth + amount);
            HealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }
    }
}
