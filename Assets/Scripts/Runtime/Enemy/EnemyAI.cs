using UnityEngine;
using UnityEngine.AI;
using Sandbox.Runtime.Core;

namespace Sandbox.Runtime.Enemy
{
    public enum EnemyState
    {
        Passive,
        Chasing,
        Attacking,
        Dead
    }

    /// <summary>
    /// The enemy "brain". It listens to the GameManager and health events,
    /// then tells the other components what to do. It contains the decisions only.
    /// </summary>
    [RequireComponent(typeof(EnemyMovement))]
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyWeapon))]
    [RequireComponent(typeof(EnemyAnimationDriver))]
    public class EnemyAI : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Defaults to the main camera (the VR head), then to the object tagged Player, if empty.")]
        [SerializeField] private Transform _target;

        [Header("Passive - Random Patrol")]
        [SerializeField] private float _patrolRadius = 8f;
        [SerializeField] private float _minPatrolWaitTime = 1f;
        [SerializeField] private float _maxPatrolWaitTime = 4f;
        [SerializeField] private float _navMeshSampleDistance = 2f;
        [SerializeField] private int _destinationAttempts = 10;

        [Header("Hostile")]
        [SerializeField] private float _attackRange = 12f;
        [Tooltip("Extra distance the player must reach before the enemy starts chasing again (avoids flickering).")]
        [SerializeField] private float _attackRangeBuffer = 2f;
        [SerializeField] private float _repathInterval = 0.2f;

        [Header("Death")]
        [SerializeField] private float _destroyDelay = 2f;

        [Header("Debug")]
        [Tooltip("Seconds between two status logs while chasing.")]
        [SerializeField] private float _debugInterval = 1f;

        private EnemyMovement _movement;
        private EnemyHealth _health;
        private EnemyWeapon _weapon;
        private EnemyAnimationDriver _animation;

        private EnemyState _state = EnemyState.Passive;
        private bool _subscribedToGameManager;
        private bool _warnedNoTarget;
        private int _patrolIndex;
        private float _waitTimer;
        private float _repathTimer;
        private float _targetSearchTimer;
        private float _debugTimer;

        public EnemyState State => _state;

        private void Awake()
        {
            _movement = GetComponent<EnemyMovement>();
            _health = GetComponent<EnemyHealth>();
            _weapon = GetComponent<EnemyWeapon>();
            _animation = GetComponent<EnemyAnimationDriver>();
        }

        private void OnEnable()
        {
            _health.Died += OnDied;
            SubscribeToGameManager();
        }

        private void OnDisable()
        {
            _health.Died -= OnDied;

            if (_subscribedToGameManager && GameManager.Instance != null) GameManager.Instance.HostilityChanged -= OnHostilityChanged;
            _subscribedToGameManager = false;
        }

        private void Start()
        {
            TryResolveTarget();

            // Safety net in case the GameManager was not ready during OnEnable.
            SubscribeToGameManager();

            if (GameManager.Instance == null)
                LoggerManager.Error(LogCategory.Enemy, "No GameManager found in the scene! The enemy will never become hostile. Add an empty GameObject with the GameManager script.", this);

            bool isHostile = GameManager.Instance != null && GameManager.Instance.IsHostile;
            LoggerManager.Info(LogCategory.Enemy, $"Start. Hostile = {isHostile}, target = {(_target != null ? _target.name : "NULL")}, " +
                $"subscribed to GameManager = {_subscribedToGameManager}", this);

            EnterState(isHostile ? EnemyState.Chasing : EnemyState.Passive);
        }

        private void Update()
        {
            if (_target == null)
            {
                _targetSearchTimer -= Time.deltaTime;
                if (_targetSearchTimer <= 0f)
                {
                    _targetSearchTimer = 1f;
                    TryResolveTarget();
                }
            }

            switch (_state)
            {
                case EnemyState.Passive:
                    UpdatePassive();
                    break;
                case EnemyState.Chasing:
                    UpdateChasing();
                    break;
                case EnemyState.Attacking:
                    UpdateAttacking();
                    break;
            }
        }

        private bool TryResolveTarget()
        {
            if (_target != null) return true;

            if (Camera.main != null) _target = Camera.main.transform;
            else
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _target = player.transform;
            }

            if (_target != null)
            {
                _warnedNoTarget = false;
                LoggerManager.Info(LogCategory.Enemy, $"Target found: {_target.name}", this);
                return true;
            }

            if (!_warnedNoTarget)
            {
                _warnedNoTarget = true;
                LoggerManager.Error(LogCategory.Enemy, "No target! Assign one in the inspector, tag your XR camera 'MainCamera', " +
                    "or tag your player 'Player'. The enemy cannot chase or shoot without a target.", this);
            }

            return false;
        }

        private void SubscribeToGameManager()
        {
            if (_subscribedToGameManager || GameManager.Instance == null) return;

            GameManager.Instance.HostilityChanged += OnHostilityChanged;
            _subscribedToGameManager = true;
            LoggerManager.Info(LogCategory.Enemy, "Subscribed to GameManager.HostilityChanged.", this);
        }

        private void OnHostilityChanged(bool isHostile)
        {
            LoggerManager.Info(LogCategory.Enemy, $"Received HostilityChanged({isHostile}). Current state: {_state}", this);

            if (_state == EnemyState.Dead) return;

            EnterState(isHostile ? EnemyState.Chasing : EnemyState.Passive);
        }

        private void OnDied() { EnterState(EnemyState.Dead); }

        private void EnterState(EnemyState newState)
        {
            LoggerManager.Info(LogCategory.Enemy, $"State: {_state} -> {newState}", this);
            _state = newState;

            switch (newState)
            {
                case EnemyState.Passive:
                    _weapon.StopFiring();
                    _animation.SetShooting(false);
                    _movement.Stop();
                    _animation.SetMoving(false);
                    _waitTimer = 0f;
                    break;

                case EnemyState.Chasing:
                    _weapon.StopFiring();
                    _animation.SetShooting(false);
                    _repathTimer = 0f;
                    _debugTimer = 0f;
                    break;

                case EnemyState.Attacking:
                    _movement.Stop();
                    _animation.SetShooting(true); // also forces IsMoving to false
                    _weapon.StartFiring(_target);
                    break;

                case EnemyState.Dead:
                    _weapon.StopFiring();
                    _movement.Disable();
                    _animation.PlayDeath(true);

                    foreach (Collider col in GetComponentsInChildren<Collider>())
                        col.enabled = false;

                    Destroy(gameObject, _destroyDelay);
                    break;
            }
        }


        /// <summary>
        /// Handles random wandering while the enemy is passive.
        /// </summary>
        private void UpdatePassive()
        {
            // Check whether the enemy has reached its current destination.
            if (_animation.IsMoving)
            {
                if (_movement.HasReachedDestination)
                {
                    _movement.Stop();
                    _animation.SetMoving(false);

                    // Choose a random waiting time before the next destination.
                    _waitTimer = Random.Range(
                        _minPatrolWaitTime,
                        _maxPatrolWaitTime
                    );
                }

                return;
            }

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
                _animation.SetMoving(true);
            }
            else
            {
                // Retry later if no valid destination was found.
                _waitTimer = 1f;

                LoggerManager.Info(LogCategory.Enemy, "Could not find a valid random patrol destination.", this);
            }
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
                    if (Vector3.Distance(transform.position, hit.position) < 1f)
                        continue;

                    destination = hit.position;
                    return true;
                }
            }

            return false;
        }

        private void UpdateChasing()
        {
            if (_target == null) return;

            float distance = GetFlatDistanceToTarget();

            if (distance <= _attackRange)
            {
                LoggerManager.Info(LogCategory.Enemy, $"Target in range: {distance:F1} m <= attack range {_attackRange} m. " +
                    "The enemy stops moving ON PURPOSE and starts shooting.", this);
                EnterState(EnemyState.Attacking);
                return;
            }

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = _repathInterval;
                _movement.MoveTo(_target.position);
            }

            _animation.SetMoving(true);

            _debugTimer -= Time.deltaTime;
            if (_debugTimer <= 0f)
            {
                _debugTimer = _debugInterval;
                LoggerManager.Info(LogCategory.Enemy, $"Chasing. Distance: {distance:F1} m (attack range {_attackRange} m). Agent: {_movement.GetDebugInfo()}", this);
            }
        }

        private void UpdateAttacking()
        {
            if (_target == null) return;

            _movement.FaceTowards(_target.position, Time.deltaTime);

            float distance = GetFlatDistanceToTarget();
            if (distance > _attackRange + _attackRangeBuffer)
            {
                LoggerManager.Info(LogCategory.Enemy, $"Target too far: {distance:F1} m. Back to chasing.", this);
                EnterState(EnemyState.Chasing);
            }
        }

        private float GetFlatDistanceToTarget()
        {
            Vector3 offset = _target.position - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        /// <summary>Right-click the component title in Play mode to print the full state.</summary>
        [ContextMenu("Log Debug Info")]
        private void LogDebugInfo()
        {
            LoggerManager.Info(LogCategory.Enemy, $"STATE: {_state}\n" +
                      $"Target: {(_target != null ? _target.name : "NULL")}\n" +
                      $"GameManager: {(GameManager.Instance != null ? "found, IsHostile = " + GameManager.Instance.IsHostile : "NOT FOUND")}\n" +
                      $"Subscribed: {_subscribedToGameManager}\n" +
                      $"Distance to target: {(_target != null ? GetFlatDistanceToTarget().ToString("F1") + " m" : "n/a")}\n" +
                      $"Agent: {_movement.GetDebugInfo()}\n" +
                      $"IsMoving: {_animation.IsMoving}, IsShooting: {_animation.IsShooting}", this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _attackRange);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _attackRange + _attackRangeBuffer);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _patrolRadius);

        }
    }
}
