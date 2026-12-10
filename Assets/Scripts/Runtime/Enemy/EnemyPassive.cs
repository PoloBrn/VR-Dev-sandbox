using Sandbox.Runtime.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Handles passive enemy behaviour, including random patrol and player observation.
    /// </summary>
    public class EnemyPassive : MonoBehaviour
    {
        [Header("Random Patrol")]
        [SerializeField] private float _patrolRadius = 8f;
        [SerializeField] private float _minPatrolWaitTime = 1f;
        [SerializeField] private float _maxPatrolWaitTime = 4f;
        [SerializeField] private float _navMeshSampleDistance = 2f;
        [SerializeField] private int _destinationAttempts = 10;

        [Header("Looking Around")]
        [Tooltip("Minimum time before looking at the player again.")]
        [SerializeField] private float _minLookInterval = 3f;
        [Tooltip("Maximum time before looking at the player again.")]
        [SerializeField] private float _maxLookInterval = 8f;
        [Tooltip("How long the enemy looks at the player.")]
        [SerializeField] private float _lookDuration = 2f;

        private EnemyMovement _movement;
        private EnemyAnimationDriver _animation;
        private Transform _target;
        private bool _isActive;
        private bool _isPatrolling;
        private bool _isLookingAtPlayer;
        private float _waitTimer;
        private float _lookTimer;
        private float _lookDurationTimer;

        private void Awake()
        {
            _movement = GetComponent<EnemyMovement>();
            _animation = GetComponent<EnemyAnimationDriver>();
        }

        private void Update()
        {
            if (!_isActive) return;

            UpdatePatrol();
        }

        #region Passive Control
        /// <summary>
        /// Enables or disables passive behaviour.
        /// </summary>
        public void SetPassiveActive(bool active, Transform target)
        {
            _isActive = active;
            _target = target;

            if (!active)
            {
                _isPatrolling = false;
                _isLookingAtPlayer = false;

                _movement.Stop();

                _animation.SetMoving(false);
                _animation.SetShooting(false);

                return;
            }

            _waitTimer = 0f;

            ResetLookTimer();

            LoggerManager.Info(LogCategory.Enemy, "Passive behaviour activated.", this);
        }

        /// <summary>
        /// Updates the player reference without restarting passive behaviour.
        /// </summary>
        public void SetTarget(Transform target) { _target = target; }
        #endregion

        #region Patrol Behaviour
        /// <summary>
        /// Handles random wandering and waiting between destinations.
        /// </summary>
        private void UpdatePatrol()
        {
            // Check whether the enemy has reached its current destination.
            if (_isPatrolling)
            {
                if (_movement.HasReachedDestination)
                {
                    _movement.Stop();
                    _isPatrolling = false;
                    _animation.SetMoving(false);
                    _waitTimer = Random.Range(_minPatrolWaitTime, _maxPatrolWaitTime);
                    ResetLookTimer();
                }
                return;
            }

            // Handle occasional player observation while standing still.
            UpdateLooking();

            // Wait before selecting another destination.
            if (_waitTimer > 0f)
            {
                _waitTimer -= Time.deltaTime;
                return;
            }

            // Try to find a valid random destination.
            if (TryGetRandomPatrolPosition(out Vector3 destination))
            {
                _movement.MoveTo(destination);

                _isPatrolling = true;
                _animation.SetMoving(true);

                _isLookingAtPlayer = false;
            }
            else _waitTimer = 1f;
        }

        /// <summary>
        /// Finds a random reachable position on the NavMesh.
        /// </summary>
        private bool TryGetRandomPatrolPosition(out Vector3 destination)
        {
            destination = transform.position;

            for (int i = 0; i < _destinationAttempts; i++)
            {
                // Generate a random position around the enemy.
                Vector2 randomCircle = Random.insideUnitCircle * _patrolRadius;
                Vector3 randomPosition = transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);

                // Find the closest valid NavMesh position.
                if (NavMesh.SamplePosition(randomPosition, out NavMeshHit hit, _navMeshSampleDistance, NavMesh.AllAreas))
                {
                    // Avoid selecting a destination too close to the enemy.
                    if (Vector3.Distance(transform.position, hit.position) < 1f) continue;

                    destination = hit.position;

                    return true;
                }
            }
            return false;
        }

        #endregion

        #region Looking Behaviour
        /// <summary>
        /// Occasionally turns the enemy towards the player while passive.
        /// </summary>
        private void UpdateLooking()
        {
            if (_target == null) return;

            if (_isLookingAtPlayer)
            {
                _lookDurationTimer -= Time.deltaTime;
                _movement.FaceTowards(_target.position, Time.deltaTime);

                if (_lookDurationTimer <= 0f)
                {
                    _isLookingAtPlayer = false;
                    ResetLookTimer();
                }

                return;
            }

            _lookTimer -= Time.deltaTime;

            if (_lookTimer <= 0f)
            {
                _isLookingAtPlayer = true;
                _lookDurationTimer = _lookDuration;
                LoggerManager.Info(LogCategory.Enemy, "Passive enemy is looking at the player.", this);
            }
        }

        /// <summary>
        /// Resets the random interval before the next player observation.
        /// </summary>
        private void ResetLookTimer()
        {
            _isLookingAtPlayer = false;
            _lookTimer = Random.Range(_minLookInterval, _maxLookInterval);
        }
        #endregion
    }
}
