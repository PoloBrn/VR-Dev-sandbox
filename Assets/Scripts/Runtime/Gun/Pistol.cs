using Sandbox.Runtime.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Sandbox.Runtime.Gun
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Pistol : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _muzzle;
        [SerializeField] private AudioSource _audioSource;
        [Tooltip("Optional. Dedicated source for the reload sound (so it can be stopped). Created automatically if empty.")]
        [SerializeField] private AudioSource _reloadAudioSource;
        [SerializeField] private ParticleSystem _muzzleFlash;
        [SerializeField] private GameObject _impactPrefab;

        [Header("Animation")]
        [Tooltip("Put the Animator on a CHILD (the model), not on the root, so it does not fight the XR grab movement.")]
        [SerializeField] private Animator _animator;
        [Tooltip("Bool parameter set to true while reloading, false when finished or interrupted.")]
        [SerializeField] private string _reloadBoolParameter = "IsReloading";

        [Header("Bullet")]
        [Tooltip("If assigned, a physical bullet is spawned. If empty, an instant raycast (hitscan) is used.")]
        [SerializeField] private Projectile _bulletPrefab;
        [SerializeField] private float _bulletSpeed = 60f;

        [Header("Audio")]
        [SerializeField] private AudioClip _shotClip;
        [SerializeField] private AudioClip _emptyClip;
        [SerializeField] private AudioClip _reloadClip;

        [Header("Stats")]
        [SerializeField] private float _damage = 25f;
        [SerializeField] private float _range = 100f;
        [SerializeField] private float _fireRate = 0.15f; // seconds between two shots
        [SerializeField] private int _magazineSize = 12;
        [Tooltip("Exclude the Player and the Pistol layers so you never shoot yourself.")]
        [SerializeField] private LayerMask _hitMask = ~0;

        [Header("Reload")]
        [Tooltip("Time (seconds) the pistol must stay pointed upward to reload. Match it to your animation/sound length.")]
        [SerializeField] private float _reloadDuration = 2.5f;
        [Tooltip("Max angle (degrees) between the muzzle direction and straight up to start reloading.")]
        [SerializeField] private float _reloadAngle = 40f;

        [Header("Noise")]
        [Tooltip("If enabled, the first shot fired makes all enemies hostile.")]
        [SerializeField] private bool _alertEnemiesOnShot = true;

        [Header("Events")]
        public UnityEvent OnFired;
        public UnityEvent OnEmpty;
        public UnityEvent OnReloadStarted;
        public UnityEvent OnReloadCompleted;
        public UnityEvent OnReloadCancelled;

        private XRGrabInteractable _grabInteractable;
        private int _reloadBoolHash;
        private int _currentAmmo;
        private float _nextFireTime;
        private bool _isReloading;
        private float _reloadTimer;

        public int CurrentAmmo => _currentAmmo;
        public int MagazineSize => _magazineSize;
        public bool IsReloading => _isReloading;

        /// <summary>Reload progress from 0 to 1 (useful for a UI or a haptic feedback).</summary>
        public float ReloadProgress => _isReloading ? Mathf.Clamp01(_reloadTimer / _reloadDuration) : 0f;

        private void Awake()
        {
            _grabInteractable = GetComponent<XRGrabInteractable>();
            _currentAmmo = _magazineSize;
            _reloadBoolHash = Animator.StringToHash(_reloadBoolParameter);

            SetupReloadAudioSource();
        }

        private void OnEnable() { _grabInteractable.activated.AddListener(OnActivated); }

        private void OnDisable()
        {
            _grabInteractable.activated.RemoveListener(OnActivated);
            CancelReload(false);
        }

        private void Update() { UpdateReload(); }

        private void OnActivated(ActivateEventArgs args) { TryShoot(); }

        private void SetupReloadAudioSource()
        {
            if (_reloadAudioSource == null)
            {
                _reloadAudioSource = gameObject.AddComponent<AudioSource>();
                _reloadAudioSource.playOnAwake = false;
                _reloadAudioSource.spatialBlend = _audioSource != null ? _audioSource.spatialBlend : 1f;
            }

            _reloadAudioSource.loop = false;
        }

        private void UpdateReload()
        {
            // The pistol must be held to reload. Dropping it silently cancels the reload.
            if (!_grabInteractable.isSelected)
            {
                CancelReload(false);
                return;
            }

            bool isPointingUp = Vector3.Angle(_muzzle.forward, Vector3.up) <= _reloadAngle;
            bool needsReload = _currentAmmo < _magazineSize;

            if (!isPointingUp || !needsReload)
            {
                // Interrupted while still holding the pistol: stop everything and play the "empty" click.
                CancelReload(true);
                return;
            }

            if (!_isReloading) StartReload();

            _reloadTimer += Time.deltaTime;

            if (_reloadTimer >= _reloadDuration) CompleteReload();
        }

        private void StartReload()
        {
            _isReloading = true;
            _reloadTimer = 0f;

            SetReloadAnimation(true);
            PlayReloadSound();
            OnReloadStarted?.Invoke();
        }

        private void CompleteReload()
        {
            _isReloading = false;
            _reloadTimer = 0f;
            _currentAmmo = _magazineSize;

            // The reload sound is left to finish naturally.
            SetReloadAnimation(false);
            OnReloadCompleted?.Invoke();
        }

        private void CancelReload(bool playEmptySound)
        {
            if (!_isReloading) return;

            _isReloading = false;
            _reloadTimer = 0f;

            StopReloadSound();
            SetReloadAnimation(false);

            if (playEmptySound) PlayClip(_emptyClip);

            OnReloadCancelled?.Invoke();
        }

        private void SetReloadAnimation(bool isReloading) { if (_animator != null) _animator.SetBool(_reloadBoolHash, isReloading); }

        private void PlayReloadSound()
        {
            if (_reloadClip == null) return;

            _reloadAudioSource.clip = _reloadClip;
            _reloadAudioSource.Play();
        }

        private void StopReloadSound()
        {
            if (_reloadAudioSource != null && _reloadAudioSource.isPlaying)
                _reloadAudioSource.Stop();
        }

        public void TryShoot()
        {
            // No shooting while the pistol is reloading.
            if (_isReloading) return;
            if (Time.time < _nextFireTime) return;
            _nextFireTime = Time.time + _fireRate;

            if (_currentAmmo <= 0)
            {
                PlayClip(_emptyClip);
                OnEmpty?.Invoke();
                return;
            }

            _currentAmmo--;
            Shoot();
        }

        private void Shoot()
        {
            PlayClip(_shotClip);
            AlertEnemies();

            if (_muzzleFlash != null) _muzzleFlash.Play();

            if (_bulletPrefab != null)
            {
                Projectile bullet = Instantiate(_bulletPrefab, _muzzle.position, _muzzle.rotation);
                bullet.Initialize(_damage, _bulletSpeed, _range, _hitMask);
            }
            else ShootHitscan();

            OnFired?.Invoke();
        }

        /// <summary>
        /// The first real shot makes every enemy hostile. SetHostile is only called once:
        /// the following shots just read the IsHostile flag and return.
        /// </summary>
        private void AlertEnemies()
        {
            if (!_alertEnemiesOnShot) return;

            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.IsHostile) return;

            gameManager.SetHostile(true);
        }

        private void ShootHitscan()
        {
            if (!Physics.Raycast(_muzzle.position, _muzzle.forward, out RaycastHit hit, _range, _hitMask, QueryTriggerInteraction.Ignore))
                return;

            IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
            damageable?.TakeDamage(_damage);

            if (hit.rigidbody != null)
                hit.rigidbody.AddForceAtPosition(_muzzle.forward * 5f, hit.point, ForceMode.Impulse);

            if (_impactPrefab != null)
            {
                GameObject impact = Instantiate(_impactPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(impact, 3f);
            }
        }

        /// <summary>
        /// Instantly refills the magazine and plays the reload sound.
        /// Callable from a magazine socket event or a button.
        /// </summary>
        public void Reload()
        {
            _currentAmmo = _magazineSize;
            PlayReloadSound();
        }

        private void PlayClip(AudioClip clip) { if (_audioSource != null && clip != null) _audioSource.PlayOneShot(clip); }
    }
}
