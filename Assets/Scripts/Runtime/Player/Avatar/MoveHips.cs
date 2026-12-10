using UnityEngine;

namespace Sandbox.Runtime.Player.Avatar
{
    public class MoveHips : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _headTarget;
        [Tooltip("Optional. Assign the XR Origin to follow its floor height after teleportation.")]
        [SerializeField] private Transform _groundReference;

        [Header("Settings")]
        [SerializeField] private float _turnSmoothSpeed = 10f;
        [SerializeField] private bool _followYaw = true;
        [SerializeField] private Vector3 _positionOffset = Vector3.zero;

        private Transform _selfTransform;

        private void Awake() { _selfTransform = transform; }

        private void OnEnable() { Application.onBeforeRender += OnBeforeRender; }

        private void OnDisable() { Application.onBeforeRender -= OnBeforeRender; }

        private void LateUpdate()
        {
            if (_headTarget == null) return;

            UpdatePosition();

            if (_followYaw) UpdateYaw();
        }

        private void OnBeforeRender()
        {
            if (_headTarget == null) return;
            UpdatePosition();
        }

        private void UpdatePosition()
        {
            Vector3 headPos = _headTarget.position;
            float groundY = _groundReference != null ? _groundReference.position.y : _selfTransform.position.y;

            _selfTransform.position = new Vector3(headPos.x + _positionOffset.x, groundY + _positionOffset.y, headPos.z + _positionOffset.z);
        }

        private void UpdateYaw()
        {
            Vector3 flatForward = _headTarget.forward;
            flatForward.y = 0f;

            if (flatForward.sqrMagnitude <= 0.0001f) return;

            Quaternion targetYaw = Quaternion.LookRotation(flatForward, Vector3.up);
            _selfTransform.rotation = Quaternion.Slerp(
                _selfTransform.rotation,
                targetYaw,
                1f - Mathf.Exp(-_turnSmoothSpeed * Time.deltaTime)
            );
        }
    }
}
