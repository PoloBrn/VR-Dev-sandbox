using UnityEngine;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// The only script that talks to the Animator.
    /// Rule enforced here: an enemy that is shooting can never be moving.
    /// </summary>
    public class EnemyAnimationDriver : MonoBehaviour
    {
        [Tooltip("Put the Animator on a child (the model). Found automatically in the children if empty.")]
        [SerializeField] private Animator _animator;
        [SerializeField] private string _isMovingParameter = "IsMoving";
        [SerializeField] private string _isShootingParameter = "IsShooting";
        [Tooltip("Optional trigger played on death. Leave empty if you have no death animation.")]
        [SerializeField] private string _dieTriggerParameter = "Die";

        [Header("Debug")]
        [SerializeField] private bool _debugLogs = true;

        private int _isMovingHash;
        private int _isShootingHash;
        private int _dieHash;

        public bool IsMoving { get; private set; }
        public bool IsShooting { get; private set; }

        private void Awake()
        {
            _isMovingHash = Animator.StringToHash(_isMovingParameter);
            _isShootingHash = Animator.StringToHash(_isShootingParameter);
            _dieHash = Animator.StringToHash(_dieTriggerParameter);

            if (_animator == null) _animator = GetComponentInChildren<Animator>();

            // The NavMeshAgent drives the position. Root motion would fight it.
            if (_animator != null) _animator.applyRootMotion = false;
        }

        private void Start() { ValidateAnimator(); }

        public void SetMoving(bool value)
        {
            if (IsShooting && value)
            {
                Log("SetMoving(true) ignored because the enemy is shooting.");
                value = false;
            }

            if (IsMoving != value) Log($"IsMoving = {value}");

            IsMoving = value;
            if (_animator != null) _animator.SetBool(_isMovingHash, value);
        }

        public void SetShooting(bool value)
        {
            if (IsShooting != value) Log($"IsShooting = {value}");

            IsShooting = value;
            if (_animator != null) _animator.SetBool(_isShootingHash, value);

            if (value) SetMoving(false);
        }

        public void PlayDeath(bool value)
        {
            SetShooting(false);
            SetMoving(false);

            if (_animator != null && !string.IsNullOrEmpty(_dieTriggerParameter))
            {
                Log("Death trigger sent.");
                _animator.SetBool(_dieHash, value);
            }
        }

        private void ValidateAnimator()
        {
            if (_animator == null)
            {
                Debug.LogWarning("[EnemyAnimationDriver] No Animator found. Animations will not play.", this);
                return;
            }

            if (_animator.runtimeAnimatorController == null)
            {
                Debug.LogWarning("[EnemyAnimationDriver] The Animator has no Controller assigned.", this);
                return;
            }

            WarnIfMissing(_isMovingParameter, AnimatorControllerParameterType.Bool);
            WarnIfMissing(_isShootingParameter, AnimatorControllerParameterType.Bool);

            if (!string.IsNullOrEmpty(_dieTriggerParameter)) WarnIfMissing(_dieTriggerParameter, AnimatorControllerParameterType.Trigger);
        }

        private void WarnIfMissing(string parameterName, AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter parameter in _animator.parameters)
                if (parameter.name == parameterName && parameter.type == type) return;

            Debug.LogWarning($"[EnemyAnimationDriver] The Animator has no {type} parameter named '{parameterName}'.", this);
        }

        private void Log(string message) { if (_debugLogs) Debug.Log($"[EnemyAnimationDriver] {message}", this); }
    }
}
