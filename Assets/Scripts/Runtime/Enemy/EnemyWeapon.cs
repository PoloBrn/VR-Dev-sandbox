using Sandbox.Runtime.Core;
using Sandbox.Runtime.Gun;
using UnityEngine;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Handles the gun GameObject and the shooting. Reuses the Projectile script.
    /// StartFiring shows the gun, StopFiring hides it.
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

        [Header("Stats")]
        [SerializeField] private float _damage = 10f;
        [SerializeField] private float _range = 60f;
        [SerializeField] private float _fireRate = 1f;
        [Tooltip("Delay before the first shot, to let the shoot animation start.")]
        [SerializeField] private float _firstShotDelay = 0.4f;
        [Tooltip("Random spread in degrees. 0 = perfect aim.")]
        [SerializeField] private float _spreadAngle = 2f;
        [Tooltip("Offset added to the target position (the VR head is above the chest).")]
        [SerializeField] private Vector3 _aimOffset = new Vector3(0f, -0.2f, 0f);
        [Tooltip("Include the Player layer and exclude the Enemy layer.")]
        [SerializeField] private LayerMask _hitMask = ~0;

        [Header("Accuracy")]
        [Range(0f, 1f)]
        [Tooltip("Probability of intentionally missing a shot. 0 = never misses, 1 = always misses.")]
        [SerializeField] private float _missChance = 0.25f;
        [Tooltip("Minimum lateral deviation when a shot misses.")]
        [SerializeField] private float _minMissOffset = 1.5f;
        [Tooltip("Maximum lateral deviation when a shot misses.")]
        [SerializeField] private float _maxMissOffset = 4f;

        private Transform _target;
        private bool _isFiring;
        private float _nextFireTime;

        public bool IsFiring => _isFiring;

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

            _nextFireTime = Time.time + _fireRate;
            Fire();
        }

        #region Shooting Control
        public void StartFiring(Transform target)
        {
            _target = target;
            _isFiring = true;
            _nextFireTime = Time.time + _firstShotDelay;

            LoggerManager.Info(LogCategory.Weapon, $"Start firing at {(target != null ? target.name : "NULL")}. Gun activated.", this);

            SetGunActive(true);
        }

        public void StopFiring()
        {
            if (_isFiring) LoggerManager.Info(LogCategory.Weapon, "Stop firing. Gun deactivated.", this);

            _isFiring = false;
            _target = null;
            SetGunActive(false);
        }

        private void SetGunActive(bool active) { if (_gun != null) _gun.SetActive(active); }
        #endregion

        #region Fire
        private void Fire()
        {
            if (_bulletPrefab == null || _muzzle == null || _target == null) return;

            Vector3 aimPoint = _target.position;
            Collider targetCollider = _target.GetComponent<Collider>();

            if (targetCollider == null) targetCollider = _target.GetComponentInChildren<Collider>();

            if (targetCollider != null) aimPoint = targetCollider.bounds.center;

            aimPoint += _aimOffset;

            // Apply an intentional miss before calculating the shooting direction.
            bool willMiss = Random.value < _missChance;

            if (willMiss)
            {
                aimPoint = GetMissPosition(aimPoint);
                LoggerManager.Info(LogCategory.Weapon, "Enemy missed the target intentionally.", this);
            }

            Vector3 direction = (aimPoint - _muzzle.position).normalized;

            Quaternion spread = Quaternion.Euler(
                Random.Range(-_spreadAngle, _spreadAngle),
                Random.Range(-_spreadAngle, _spreadAngle),
                0f
            );
            Quaternion rotation = Quaternion.LookRotation(direction) * spread;

            Projectile bullet = Instantiate(_bulletPrefab, _muzzle.position, rotation);
            bullet.Initialize(_damage, _bulletSpeed, _range, _hitMask);

            LoggerManager.Info(LogCategory.Weapon, $"Shot fired towards {aimPoint}.", this);

            if (_audioSource != null && _shotClip != null) _audioSource.PlayOneShot(_shotClip);
        }

        /// <summary>
        /// Returns a randomly offset position around the target.
        /// The offset is perpendicular to the shooting direction.
        /// </summary>
        private Vector3 GetMissPosition(Vector3 aimPoint)
        {
            Vector3 forward = (aimPoint - _muzzle.position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            if (right.sqrMagnitude < 0.001f) right = Vector3.right;

            Vector3 up = Vector3.Cross(forward, right).normalized;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float distance = Random.Range(_minMissOffset, _maxMissOffset);
            Vector3 offset = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * distance;
            return aimPoint + offset;
        }
        #endregion
    }
}
