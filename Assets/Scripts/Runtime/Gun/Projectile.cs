using UnityEngine;

namespace Sandbox.Runtime.Gun
{
    /// <summary>
    /// Moves forward every frame and raycasts the distance it travels,
    /// so fast bullets never pass through colliders.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private GameObject _impactPrefab;
        [SerializeField] private float _impactForce = 5f;
        [SerializeField] private float _maxLifetime = 5f;

        private float _damage;
        private float _speed;
        private float _remainingRange;
        private LayerMask _hitMask;
        private bool _initialized;

        public void Initialize(float damage, float speed, float range, LayerMask hitMask)
        {
            _damage = damage;
            _speed = speed;
            _remainingRange = range;
            _hitMask = hitMask;
            _initialized = true;

            Destroy(gameObject, _maxLifetime);
        }

        private void Update()
        {
            if (!_initialized) return;

            float distance = _speed * Time.deltaTime;

            if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, distance, _hitMask, QueryTriggerInteraction.Ignore))
            {
                OnHit(hit);
                return;
            }

            transform.position += transform.forward * distance;
            _remainingRange -= distance;

            if (_remainingRange <= 0f) Destroy(gameObject);
        }

        private void OnHit(RaycastHit hit)
        {
            IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
            damageable?.TakeDamage(_damage);

            if (hit.rigidbody != null)
                hit.rigidbody.AddForceAtPosition(transform.forward * _impactForce, hit.point, ForceMode.Impulse);

            if (_impactPrefab != null)
            {
                GameObject impact = Instantiate(_impactPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(impact, 3f);
            }

            Destroy(gameObject);
        }
    }
}
