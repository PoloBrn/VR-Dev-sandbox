using Sandbox.Runtime.Core;
using Sandbox.Runtime.Gun;
using UnityEngine;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Handles enemy shooting, accuracy, intentional misses and shot statistics.
    /// Uses the shared Projectile component without modifying it.
    /// </summary>
    public class EnemyWeapon : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject _gun;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _shotClip;

        [Header("Bullet")]
        [SerializeField] private Projectile _bulletPrefab;
        [SerializeField] private float _bulletSpeed = 30f;
        [SerializeField] private float _damage = 10f;
        [Tooltip("Maximum projectile travel distance. Projectile lifetime also limits travel.")]
        [SerializeField] private float _range = 150f;
        [SerializeField] private LayerMask _hitMask = ~0;
        [Header("Fire Rate")]
        [SerializeField] private float _fireRate = 1f;
        [SerializeField] private float _firstShotDelay = 0.4f;

        [Header("Accuracy")]
        [Range(0f, 1f)]
        [Tooltip("Probability of intentionally missing at close range.")]
        [SerializeField] private float _missChance = 0.25f;
        [Range(0f, 1f)]
        [Tooltip("Probability of intentionally missing at long range.")]
        [SerializeField] private float _longRangeMissChance = 0.65f;
        [Tooltip("Distance at which maximum inaccuracy is reached.")]
        [SerializeField] private float _distanceForMaxInaccuracy = 30f;
        [Tooltip("Additional deviation when intentionally missing.")]
        [SerializeField] private float _minMissOffset = 1.5f;
        [Tooltip("Maximum lateral deviation when a shot misses.")]
        [SerializeField] private float _maxMissOffset = 4f;
        [Tooltip("Minimum additional clearance around the player's colliders.")]
        [SerializeField] private float _missClearance = 0.5f;
        [Range(0f, 10f)]
        [Tooltip("Random angular spread in degrees.")]
        [SerializeField] private float _spreadAngle = 2f;
        [Tooltip("Offset added to the target position.")]
        [SerializeField] private Vector3 _aimOffset = new Vector3(0f, -0.2f, 0f);

        [Header("Debug")]
        [SerializeField] private bool _logEveryShot = true;

        private Transform _target;
        private Collider[] _targetColliders;
        private bool _isFiring;
        private float _nextFireTime;
        private int _totalShots;
        private int _intentionalMisses;
        private int _aimedShots;

        public bool IsFiring => _isFiring;
        public int TotalShots => _totalShots;
        public int IntentionalMisses => _intentionalMisses;
        public int AimedShots => _aimedShots;
        public float IntentionalMissPercentage => _totalShots > 0 ? (float)_intentionalMisses / _totalShots * 100f : 0f;

        private void Awake() { SetGunActive(false); }

        private void Start()
        {
            if (_gun == null) LoggerManager.Warning(LogCategory.Weapon, "No Gun GameObject assigned.", this);
            if (_muzzle == null) LoggerManager.Warning(LogCategory.Weapon, "No Muzzle assigned. The enemy cannot shoot.", this);
            if (_bulletPrefab == null) LoggerManager.Warning(LogCategory.Weapon, "No Bullet Prefab assigned. The enemy cannot shoot.", this);
        }

        private void Update()
        {
            if (!_isFiring || _target == null) return;
            if (Time.time < _nextFireTime) return;

            _nextFireTime = Time.time + Mathf.Max(0.01f, _fireRate);
            Fire();
        }

        #region Shooting Control
        public void StartFiring(Transform target)
        {
            if (target == null) return;

            // Resolve the actual Player root when possible.
            _target = FindPlayerRoot(target);

            // Include the complete player collider hierarchy.
            _targetColliders = _target.GetComponentsInChildren<Collider>(true);

            _isFiring = true;
            _nextFireTime = Time.time + _firstShotDelay;

            LoggerManager.Info(LogCategory.Weapon, $"Start firing at {_target.name}. Player colliders: {_targetColliders.Length}.", this);

            SetGunActive(true);
        }

        public void StopFiring()
        {
            if (_isFiring) LoggerManager.Info(LogCategory.Weapon, "Stop firing. Gun deactivated.", this);

            _isFiring = false;
            _target = null;
            _targetColliders = null;
            SetGunActive(false);
        }

        private Transform FindPlayerRoot(Transform target)
        {
            Transform current = target;

            while (current != null)
            {
                if (current.CompareTag("Player")) return current;

                current = current.parent;
            }

            return target;
        }

        public void SetGunActive(bool active) { if (_gun != null) _gun.SetActive(active); }
        #endregion

        private void Fire()
        {
            if (_bulletPrefab == null || _muzzle == null || _target == null) return;

            Vector3 aimPoint = GetTargetPosition() + _aimOffset;

            float distance = Vector3.Distance(_muzzle.position, aimPoint);

            float missChance = GetMissChance(distance);

            bool willMiss = Random.value < missChance;

            Vector3 direction;

            if (willMiss)
            {
                direction = GetGuaranteedMissDirection(aimPoint);
                _intentionalMisses++;
            }
            else
            {
                direction = (aimPoint - _muzzle.position).normalized;
                _aimedShots++;
            }

            // Apply weapon spread.
            direction = ApplySpread(direction, willMiss);

            // A final collision check protects intentional misses
            // against the complete player collider hierarchy.
            if (willMiss) direction = EnsureMiss(direction, aimPoint);

            Quaternion rotation = Quaternion.LookRotation(direction);

            Projectile bullet = Instantiate(_bulletPrefab, _muzzle.position, rotation);
            bullet.Initialize(_damage, _bulletSpeed, _range, _hitMask);

            _totalShots++;

            if (_logEveryShot)
            {
                LoggerManager.Info(
                    LogCategory.Weapon,
                    $"Shot #{_totalShots} | " +
                    $"Type: {(willMiss ? "INTENTIONAL MISS" : "AIMED")} | " +
                    $"Distance: {distance:F1} m | " +
                    $"Miss probability: {missChance * 100f:F0}% | " +
                    $"Intentional misses: {_intentionalMisses} | " +
                    $"Aimed shots: {_aimedShots}.",
                    this);
            }

            if (_audioSource != null && _shotClip != null) _audioSource.PlayOneShot(_shotClip);
        }

        #region Accuracy
        private float GetMissChance(float distance)
        {
            float t = Mathf.Clamp01(distance / Mathf.Max(0.01f, _distanceForMaxInaccuracy));

            return Mathf.Lerp(_missChance, _longRangeMissChance, t);
        }

        private Vector3 ApplySpread(Vector3 direction, bool intentionalMiss)
        {
            float spread = _spreadAngle;
            Quaternion rotation = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f);

            return (rotation * direction).normalized;
        }

        /// <summary>
        /// Creates a lateral direction that avoids the player's colliders.
        /// </summary>
        private Vector3 GetGuaranteedMissDirection(Vector3 aimPoint)
        {
            Vector3 forward = (aimPoint - _muzzle.position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            if (right.sqrMagnitude < 0.001f) right = Vector3.right;

            Vector3 up = Vector3.Cross(forward, right).normalized;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;

            Vector3 lateral = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)).normalized;

            float colliderRadius = GetProjectedColliderRadius(aimPoint, lateral);

            float additionalOffset = Random.Range(_minMissOffset, Mathf.Max(_minMissOffset, _maxMissOffset));

            float offset = colliderRadius + _missClearance + additionalOffset;

            Vector3 missPoint = aimPoint + lateral * offset;

            return (missPoint - _muzzle.position).normalized;
        }

        /// <summary>
        /// Calculates the player's projected collider size
        /// in the selected lateral direction.
        /// </summary>
        private float GetProjectedColliderRadius(Vector3 reference, Vector3 direction)
        {
            float maximumRadius = 0f;

            if (_targetColliders == null) return 0f;

            foreach (Collider col in _targetColliders)
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;

                Bounds bounds = col.bounds;

                Vector3 extents = bounds.extents;
                Vector3 offset = bounds.center - reference;

                float radius = Mathf.Abs(direction.x) * extents.x + Mathf.Abs(direction.y) * extents.y + Mathf.Abs(direction.z) * extents.z;

                radius += Mathf.Abs(Vector3.Dot(offset, direction));

                maximumRadius = Mathf.Max(maximumRadius, radius);
            }

            return maximumRadius;
        }

        /// <summary>
        /// Checks the actual projectile trajectory against every
        /// player collider. If it intersects, moves the trajectory
        /// further away until it clears the player.
        /// </summary>
        private Vector3 EnsureMiss(Vector3 direction, Vector3 aimPoint)
        {
            if (_targetColliders == null) return direction;

            Vector3 forward = (aimPoint - _muzzle.position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            if (right.sqrMagnitude < 0.001f) right = Vector3.right;

            Vector3 up =  Vector3.Cross(forward, right).normalized;

            Vector3 lateral = direction - forward * Vector3.Dot(direction, forward);

            lateral = lateral.normalized;

            if (lateral.sqrMagnitude < 0.001f) lateral = right;

            float colliderRadius = GetProjectedColliderRadius(aimPoint, lateral);
            float offset = colliderRadius + _missClearance;

            for (int attempt = 0; attempt < 20; attempt++)
            {
                Vector3 candidatePoint = aimPoint + lateral * offset;
                Vector3 candidateDirection = (candidatePoint - _muzzle.position).normalized;

                // Preserve spread while checking the actual trajectory.
                Quaternion spread = Quaternion.FromToRotation(forward, direction);

                candidateDirection =
                    (spread * candidateDirection).normalized;

                if (!IntersectsPlayer(candidateDirection))
                    return candidateDirection;

                offset += 1f;
            }

            // Conservative fallback if all checks fail.
            Vector3 fallbackPoint = aimPoint + lateral * (offset + 10f);

            return (fallbackPoint - _muzzle.position).normalized;
        }

        private bool IntersectsPlayer(Vector3 direction)
        {
            if (_targetColliders == null) return false;

            Ray ray = new Ray(_muzzle.position, direction);

            foreach (Collider col in _targetColliders)
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;

                if (col.Raycast(ray, out RaycastHit hit, _range)) return true;
            }

            return false;
        }
        #endregion

        #region Target Position
        private Vector3 GetTargetPosition()
        {
            if (_targetColliders != null)
            {
                foreach (Collider col in _targetColliders)
                {
                    if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;

                    return col.bounds.center;
                }
            }

            return _target.position + Vector3.up;
        }
        #endregion

        #region Statistics
        [ContextMenu("Log Shooting Statistics")]
        private void LogStatistics()
        {
            LoggerManager.Info(
                LogCategory.Weapon,
                "ENEMY SHOOTING STATISTICS\n" +
                $"Total shots: {_totalShots}\n" +
                $"Aimed shots: {_aimedShots}\n" +
                $"Intentional misses: {_intentionalMisses}\n" +
                $"Intentional miss percentage: " +
                $"{IntentionalMissPercentage:F1}%",
                this);
        }

        [ContextMenu("Reset Shooting Statistics")]
        private void ResetStatistics()
        {
            _totalShots = 0;
            _intentionalMisses = 0;
            _aimedShots = 0;

            LoggerManager.Info(LogCategory.Weapon, "Shooting statistics reset.", this);
        }
        #endregion
    }
}
