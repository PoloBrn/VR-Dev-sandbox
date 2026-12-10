using Sandbox.Runtime.Core;
using UnityEngine;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Handles hostile enemy behaviour, including chasing and shooting.
    /// </summary>
    public class EnemyCombat : MonoBehaviour
    {
        [Header("Combat")]
        [Tooltip("Distance maintained from the player is no longer used. Enemies approach the player until they can see them.")]
        [SerializeField] private float _repathInterval = 0.2f;

        [Header("Debug")]
        [Tooltip("Seconds between two status logs while chasing.")]
        [SerializeField] private float _debugInterval = 1f;

        private EnemyDetection _detection;
        private EnemyMovement _movement;
        private EnemyWeapon _weapon;
        private EnemyAnimationDriver _animation;
        private Transform _target;
        private bool _isActive;
        private bool _isShooting;
        private float _repathTimer;
        private float _debugTimer;

        public bool IsShooting => _isShooting;
        public bool IsChasing => _isActive && !_isShooting;

        private void Awake()
        {
            _detection = GetComponent<EnemyDetection>();
            _movement = GetComponent<EnemyMovement>();
            _weapon = GetComponent<EnemyWeapon>();
            _animation = GetComponent<EnemyAnimationDriver>();
        }

        private void Update()
        {
            if (!_isActive || _target == null) return;

            bool canSeeTarget = _detection.CanSeeTarget();

            // Shoot whenever the player is visible, regardless of distance.
            if (canSeeTarget)
            {
                if (!_isShooting) StartShooting();

                UpdateShooting();
                return;
            }

            // Resume chasing if the player is no longer visible.
            if (_isShooting) StopShooting();

            UpdateChasing();
        }

        #region Combat Control

        /// <summary>
        /// Enables or disables the hostile behaviour.
        /// </summary>
        public void SetCombatActive(bool active, Transform target)
        {
            _isActive = active;
            _target = target;
            _detection.SetTarget(target);

            if (!active)
            {
                StopCombat();
                return;
            }

            _repathTimer = 0f;
            _debugTimer = 0f;
            _isShooting = false;
            _weapon.StopFiring();
            _animation.SetShooting(false);

            LoggerManager.Info(LogCategory.Enemy, "Combat behaviour activated.", this);
        }

        /// <summary>
        /// Stops all combat actions.
        /// </summary>
        public void StopCombat()
        {
            _isActive = false;
            _isShooting = false;
            _weapon.StopFiring();
            _animation.SetShooting(false);
            _movement.Stop();
            _animation.SetMoving(false);
        }
        #endregion

        #region Chasing Behaviour
        /// <summary>
        /// Moves towards the player using the NavMesh until line of sight is established.
        /// </summary>
        private void UpdateChasing()
        {
            _repathTimer -= Time.deltaTime;

            if (_repathTimer <= 0f)
            {
                _repathTimer = _repathInterval;

                // Move towards the actual player position.
                _movement.MoveTo(_target.position);
            }

            _movement.FaceTowards(_target.position, Time.deltaTime);

            // Avoid playing the walking animation when the agent has no movement.
            _animation.SetMoving(_movement.IsMoving);
            _debugTimer -= Time.deltaTime;

            if (_debugTimer <= 0f)
            {
                _debugTimer = _debugInterval;
                LoggerManager.Info(LogCategory.Enemy, $"Chasing. Line Of Sight: {_detection.HasLineOfSight}. Agent: {_movement.GetDebugInfo()}", this);
            }
        }
        #endregion

        #region Shooting Behaviour
        /// <summary>
        /// Starts shooting at the player.
        /// </summary>
        private void StartShooting()
        {
            _isShooting = true;
            _movement.Stop();
            _animation.SetMoving(false);
            _animation.SetShooting(true);
            _weapon.StartFiring(_target);
            LoggerManager.Info(LogCategory.Enemy, "Player visible. Started shooting.", this);
        }

        /// <summary>
        /// Handles the enemy while shooting.
        /// </summary>
        private void UpdateShooting()
        {
            _movement.Stop();
            _movement.FaceTowards(_target.position, Time.deltaTime);
            _animation.SetMoving(false);
        }

        /// <summary>
        /// Stops shooting and resumes chasing.
        /// </summary>
        private void StopShooting()
        {
            if (!_isShooting) return;

            _isShooting = false;
            _weapon.StopFiring();
            _animation.SetShooting(false);
            _repathTimer = 0f;
            _debugTimer = 0f;

            LoggerManager.Info(LogCategory.Enemy, "Player lost. Returning to chasing.", this);
        }
        #endregion
    }
}
