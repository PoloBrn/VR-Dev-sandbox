using Sandbox.Runtime.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sandbox.Runtime.Health
{
    /// <summary>
    /// Generic health bar controller.
    /// Updates the UI whenever the health value changes.
    /// Can be used for enemies and players.
    /// </summary>
    public class HealthBar : MonoBehaviour
    {

        [Header("Health Colors")]
        [SerializeField] private bool _useHealthColors = true;
        [SerializeField] private Color _highHealthColor = Color.green;
        [SerializeField] private Color _mediumHealthColor = Color.yellow;
        [SerializeField] private Color _lowHealthColor = Color.red;

        [SerializeField, Range(0f, 1f)]
        private float _mediumHealthThreshold = 0.5f;

        [SerializeField, Range(0f, 1f)]
        private float _lowHealthThreshold = 0.25f;


        [Header("References")]
        [SerializeField] private Image _fillImage;

        [Header("Settings")]
        [SerializeField] private bool _hideWhenFull = false;
        [SerializeField] private bool _hideWhenDead = true;

        private IHealth _health;
        private MonoBehaviour _healthBehaviour;

        /// <summary>
        /// Initializes the health bar with a health provider.
        /// </summary>
        public void Initialize(MonoBehaviour healthBehaviour)
        {
            if (_health != null) _health.HealthChanged -= OnHealthChanged;

            _healthBehaviour = healthBehaviour;
            _health = healthBehaviour as IHealth;

            if (_health == null)
            {
                LoggerManager.Error(LogCategory.UI, "The assigned object does not implement IHealth.", this);
                return;
            }

            _health.HealthChanged += OnHealthChanged;

            UpdateHealthBar(_health.CurrentHealth, _health.MaxHealth);
        }

        /// <summary>
        /// Updates the visual fill amount.
        /// </summary>
        private void OnHealthChanged(float currentHealth, float maxHealth) { UpdateHealthBar(currentHealth, maxHealth); }

        /// <summary>
        /// Applies the health percentage to the UI image.
        /// </summary>
        private void UpdateHealthBar(float currentHealth, float maxHealth)
        {
            if (_fillImage == null) return;

            float normalizedHealth = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            _fillImage.fillAmount = normalizedHealth;

            // Update the health bar color based on the remaining health.
            if (_useHealthColors)
            {
                if (normalizedHealth <= _lowHealthThreshold) _fillImage.color = _lowHealthColor;
                else if (normalizedHealth <= _mediumHealthThreshold) _fillImage.color = _mediumHealthColor;
                else _fillImage.color = _highHealthColor;
            }

            if (_hideWhenFull && normalizedHealth >= 1f)
            {
                gameObject.SetActive(false);
                return;
            }

            if (_hideWhenDead && normalizedHealth <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
        }

        private void OnDestroy() { if (_health != null) _health.HealthChanged -= OnHealthChanged; }
    }
}
