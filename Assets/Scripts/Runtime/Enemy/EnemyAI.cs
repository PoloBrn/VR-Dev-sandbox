using UnityEngine;
using Sandbox.Runtime.Core;

namespace Sandbox.Runtime.Enemy
{
    public enum EnemyState
    {
        Passive,
        Chasing,
        Shooting,
        Dead
    }

    /// <summary>
    /// The main enemy coordinator.
    /// It listens to global events and activates the appropriate behaviours.
    /// </summary>
    [RequireComponent(typeof(EnemyMovement))]
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyWeapon))]
    [RequireComponent(typeof(EnemyAnimationDriver))]
    [RequireComponent(typeof(EnemyDetection))]
    [RequireComponent(typeof(EnemyCombat))]
    [RequireComponent(typeof(EnemyPassive))]
    public class EnemyAI : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Defaults to the object tagged Player, then to the main camera.")]
        [SerializeField] private Transform _target;

        [Header("Death")]
        [SerializeField] private float _destroyDelay = 2f;

        private EnemyMovement _movement;
        private EnemyHealth _health;
        private EnemyWeapon _weapon;
        private EnemyAnimationDriver _animation;
        private EnemyCombat _combat;
        private EnemyPassive _passive;
        private bool _subscribedToGameManager;
        private bool _warnedNoTarget;
        private bool _isHostile;
        private float _targetSearchTimer;
        private EnemyState _state = EnemyState.Passive;

        public Transform Target => _target;
        public EnemyCombat Combat => _combat;
        public EnemyState State
        {
            get
            {
                if (_state == EnemyState.Dead)
                    return EnemyState.Dead;

                if (_isHostile && _combat != null)
                    return _combat.IsShooting ? EnemyState.Shooting : EnemyState.Chasing;

                return EnemyState.Passive;
            }
        }

        private void Awake()
        {
            _movement = GetComponent<EnemyMovement>();
            _health = GetComponent<EnemyHealth>();
            _weapon = GetComponent<EnemyWeapon>();
            _animation = GetComponent<EnemyAnimationDriver>();
            _combat = GetComponent<EnemyCombat>();
            _passive = GetComponent<EnemyPassive>();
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

            _isHostile = GameManager.Instance != null && GameManager.Instance.IsHostile;

            LoggerManager.Info(LogCategory.Enemy,
                $"Start. Hostile = {_isHostile}, " +
                $"Target = {(_target != null ? _target.name : "NULL")}, " +
                $"Subscribed = {_subscribedToGameManager}", this);

            ApplyBehaviour();
        }

        private void Update()
        {
            if (_state == EnemyState.Dead || _target != null) return;

            _targetSearchTimer -= Time.deltaTime;

            if (_targetSearchTimer <= 0f)
            {
                _targetSearchTimer = 1f;

                if (TryResolveTarget())
                    ApplyBehaviour();
            }
        }

        #region Target Management
        private bool TryResolveTarget()
        {
            if (_target != null) return true;

            GameObject player = GameObject.FindWithTag("Player");

            if (player != null)  _target = player.transform;
            else if (Camera.main != null) _target = Camera.main.transform;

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
        #endregion

        #region GameManager Events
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

            _isHostile = isHostile;

            ApplyBehaviour();
        }
        #endregion

        #region Behaviour Management
        /// <summary>
        /// Activates the appropriate behaviour according to the global hostility state.
        /// </summary>
        private void ApplyBehaviour()
        {
            if (_state == EnemyState.Dead) return;

            if (_isHostile)
            {
                _passive.SetPassiveActive(false, _target);
                _combat.SetCombatActive(true, _target);
                _weapon.SetGunActive(true);

                _state = EnemyState.Chasing;

                LoggerManager.Info(LogCategory.Enemy, "Hostile behaviour enabled.", this);
            }
            else
            {
                _combat.SetCombatActive(false, _target);
                _passive.SetPassiveActive(true, _target);

                _state = EnemyState.Passive;

                LoggerManager.Info(LogCategory.Enemy, "Passive behaviour enabled.", this);
            }
        }
        #endregion

        #region Death
        private void OnDied()
        {
            if (_state == EnemyState.Dead) return;

            _state = EnemyState.Dead;

            LoggerManager.Info(LogCategory.Enemy, "Enemy died.", this);

            _passive.SetPassiveActive(false, _target);
            _combat.StopCombat();

            _weapon.StopFiring();
            _movement.Disable();

            _animation.SetMoving(false);
            _animation.SetShooting(false);
            _animation.PlayDeath(true);

            foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;

            Destroy(gameObject, _destroyDelay);
        }
        #endregion

        #region Debug
        /// <summary>
        /// Right-click the component title in Play mode to print the full state.
        /// </summary>
        [ContextMenu("Log Debug Info")]
        private void LogDebugInfo()
        {
            LoggerManager.Info(LogCategory.Enemy,
                $"STATE: {State}\n" +
                $"Target: {(_target != null ? _target.name : "NULL")}\n" +
                $"GameManager: {(GameManager.Instance != null ? "found, IsHostile = " + GameManager.Instance.IsHostile : "NOT FOUND")}\n" +
                $"Subscribed: {_subscribedToGameManager}\n" +
                $"Combat Active: {_combat != null && _combat.IsChasing || _combat != null && _combat.IsShooting}\n" +
                $"Line Of Sight: {_combat != null && GetComponent<EnemyDetection>().HasLineOfSight}\n" +
                $"Shooting: {_combat != null && _combat.IsShooting}\n" +
                $"Agent: {_movement.GetDebugInfo()}\n" +
                $"IsMoving: {_animation.IsMoving}, IsShooting: {_animation.IsShooting}", this);
        }
        #endregion
    }
}
