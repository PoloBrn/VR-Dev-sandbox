using UnityEngine;
using UnityEngine.Events;

namespace Sandbox.Runtime.Gun
{
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }

    public class Damageable : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _maxHealth = 100f;

        public UnityEvent OnDeath;

        private float _currentHealth;

        private void Awake() { _currentHealth = _maxHealth; }

        public void TakeDamage(float amount)
        {
            if (_currentHealth <= 0f) return;

            _currentHealth -= amount;

            if (_currentHealth <= 0f)
            {
                OnDeath?.Invoke();
            }
        }
    }
}
