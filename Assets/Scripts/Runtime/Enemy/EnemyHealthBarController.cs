using Sandbox.Runtime.Health;
using UnityEngine;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Connects an enemy health component to its health bar.
    /// </summary>
    public class EnemyHealthBarController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyHealth _enemyHealth;
        [SerializeField] private HealthBar _healthBar;

        private void Start()
        {
            if (_enemyHealth == null || _healthBar == null)
            {
                Debug.LogError("[EnemyHealthBarController] Missing references.", this);
                return;
            }
            _healthBar.Initialize(_enemyHealth);
        }
    }
}
