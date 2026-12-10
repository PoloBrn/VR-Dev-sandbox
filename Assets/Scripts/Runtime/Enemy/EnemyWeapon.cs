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

        [Header("Debug")]
        [SerializeField] private bool _debugLogs = true;

        private Transform _target;
        private bool _isFiring;
        private float _nextFireTime;

        public bool IsFiring => _isFiring;

        private void Awake() { SetGunActive(false); }

        private void Start()
        {
            if (_gun == null) Debug.LogWarning("[EnemyWeapon] No Gun GameObject assigned.", this);
            if (_muzzle == null) Debug.LogWarning("[EnemyWeapon] No Muzzle assigned. The enemy cannot shoot.", this);
            if (_bulletPrefab == null) Debug.LogWarning("[EnemyWeapon] No Bullet Prefab assigned. The enemy cannot shoot.", this);
        }

        private void Update()
        {
            if (!_isFiring || _target == null) return;
            if (Time.time < _nextFireTime) return;

            _nextFireTime = Time.time + _fireRate;
            Fire();
        }

        public void StartFiring(Transform target)
        {
            _target = target;
            _isFiring = true;
            _nextFireTime = Time.time + _firstShotDelay;

            if (_debugLogs) Debug.Log($"[EnemyWeapon] Start firing at {(target != null ? target.name : "NULL")}. Gun activated.", this);

            SetGunActive(true);
        }

        public void StopFiring()
        {
            if (_isFiring && _debugLogs) Debug.Log("[EnemyWeapon] Stop firing. Gun deactivated.", this);

            _isFiring = false;
            SetGunActive(false);
        }

        private void SetGunActive(bool active) { if (_gun != null) _gun.SetActive(active); }

        private void Fire()
        {
            if (_bulletPrefab == null || _muzzle == null) return;

            Vector3 aimPoint = _target.position + _aimOffset;
            Vector3 direction = (aimPoint - _muzzle.position).normalized;

            Quaternion spread = Quaternion.Euler(
                Random.Range(-_spreadAngle, _spreadAngle),
                Random.Range(-_spreadAngle, _spreadAngle),
                0f
            );
            Quaternion rotation = Quaternion.LookRotation(direction) * spread;

            Projectile bullet = Instantiate(_bulletPrefab, _muzzle.position, rotation);
            bullet.Initialize(_damage, _bulletSpeed, _range, _hitMask);

            if (_debugLogs) Debug.Log($"[EnemyWeapon] Shot fired towards {aimPoint}.", this);

            if (_audioSource != null && _shotClip != null) _audioSource.PlayOneShot(_shotClip);
        }
    }
}
