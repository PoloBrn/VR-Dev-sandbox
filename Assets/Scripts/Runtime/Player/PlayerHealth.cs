using Sandbox.Runtime.Gun;
using Sandbox.Runtime.Health;
using System;
using UnityEngine;


namespace Sandbox.Runtime.Player
{
    /// <summary>
    /// Holds the player health.
    /// Implements IDamageable and IHealth.
    /// Handles player death and triggers the VR death camera.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable, IHealth
    {
        [Header("Health")]
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private bool _debugLogs = true;

        [Header("Death")]
        [SerializeField] private PlayerDeathCamera _deathCamera;

        public event Action<float, float> HealthChanged;
        public event Action Died;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => _maxHealth;
        public float Normalized => _maxHealth > 0f ? CurrentHealth / _maxHealth : 0f;
        public bool IsDead => CurrentHealth <= 0f;

        private void Awake() { CurrentHealth = _maxHealth; }

        /// <summary>
        /// Applies damage to the player.
        /// </summary>
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
                return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

            if (_debugLogs) Debug.Log($"[PlayerHealth] Took {amount} damage. Health: {CurrentHealth}/{_maxHealth}", this);

            HealthChanged?.Invoke(CurrentHealth, _maxHealth);

            if (IsDead) HandleDeath();
        }

        /// <summary>
        /// Restores player health.
        /// </summary>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Min(_maxHealth, CurrentHealth + amount);

            HealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }

        /// <summary>
        /// Handles player death.
        /// </summary>
        private void HandleDeath()
        {
            if (_debugLogs)
                Debug.Log("[PlayerHealth] Player died.", this);

            Died?.Invoke();

            if (_deathCamera != null) _deathCamera.PlayDeathCamera();
            else Debug.LogWarning("[PlayerHealth] No PlayerDeathCamera assigned.", this);
        }
    }
}
