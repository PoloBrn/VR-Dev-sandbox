using UnityEngine;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Handles player detection and line of sight checks using Raycasts.
    /// It ignores the enemy's own colliders and detects the Player hierarchy.
    /// </summary>
    public class EnemyDetection : MonoBehaviour
    {
        [Header("Line Of Sight")]
        [Tooltip("Offset from the enemy position used as the Raycast origin.")]
        [SerializeField] private Vector3 _raycastOriginOffset = new Vector3(0f, 1.2f, 0f);

        [Tooltip("Include the Player and obstacle layers.")]
        [SerializeField] private LayerMask _lineOfSightMask = ~0;

        private Transform _target;
        private Collider[] _targetColliders;

        public bool HasLineOfSight { get; private set; }

        #region Target Management
        public void SetTarget(Transform target)
        {
            _target = target;

            _targetColliders = _target != null
                ? _target.GetComponentsInChildren<Collider>()
                : null;

            HasLineOfSight = false;
        }
        #endregion

        #region Detection

        /// <summary>
        /// Checks whether the enemy has a clear line of sight to the player.
        /// The first relevant collider must belong to the Player hierarchy.
        /// </summary>
        public bool CanSeeTarget()
        {
            HasLineOfSight = false;

            if (_target == null) return false;

            Vector3 origin = transform.position + _raycastOriginOffset;
            Vector3 targetPosition = GetTargetPosition();

            Vector3 direction = targetPosition - origin;
            float distance = direction.magnitude;

            if (distance <= 0.01f) return false;

            direction /= distance;

            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                direction,
                distance + 0.2f,
                _lineOfSightMask,
                QueryTriggerInteraction.Ignore
            );

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                Collider hitCollider = hit.collider;

                if (hitCollider == null) continue;

                Transform hitTransform = hitCollider.transform;

                // Ignore the enemy's own colliders.
                if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;

                // Check the Player tag on the collider hierarchy.
                if (IsPlayerCollider(hitTransform))
                {
                    HasLineOfSight = true;
                    return true;
                }

                // Any other collider blocks visibility.
                HasLineOfSight = false;
                return false;
            }
            return false;
        }

        /// <summary>
        /// Checks whether a collider belongs to the player.
        /// </summary>
        private bool IsPlayerCollider(Transform hitTransform)
        {
            if (hitTransform.CompareTag("Player")) return true;

            if (hitTransform.root.CompareTag("Player")) return true;

            return hitTransform.IsChildOf(_target);
        }

        /// <summary>
        /// Gets the center of the player's capsule collider.
        /// </summary>
        private Vector3 GetTargetPosition()
        {
            if (_targetColliders == null || _targetColliders.Length == 0) _targetColliders = _target.GetComponentsInChildren<Collider>();

            foreach (Collider col in _targetColliders)
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;

                return col.bounds.center;
            }

            return _target.position + Vector3.up;
        }
        #endregion

        #region Debug
        private void OnDrawGizmosSelected()
        {
            if (_target == null) return;

            Vector3 origin = transform.position + _raycastOriginOffset;

            Vector3 targetPosition = GetTargetPosition();

            Gizmos.color = HasLineOfSight ? Color.green : Color.red;

            Gizmos.DrawLine(origin, targetPosition);
            Gizmos.DrawSphere(targetPosition, 0.08f);
        }
        #endregion
    }
}
