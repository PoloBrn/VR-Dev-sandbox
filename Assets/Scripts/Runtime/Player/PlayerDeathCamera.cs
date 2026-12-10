using System.Collections.Generic;
using UnityEngine;
using System.Collections;

namespace Sandbox.Runtime.Player
{
    /// <summary>
    /// Controls the VR camera rig during the player's death.
    /// Raises and moves the camera backwards to create an overhead view.
    /// Also triggers the character death animation.
    /// </summary>
    public class PlayerDeathCamera : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _cameraRig;
        [SerializeField] private Transform _cameraPivot;
        [SerializeField] private Animator _playerAnimator;

        [Header("Objects to Disable or Enable")]
        [SerializeField] private List<GameObject> _objectsToDisable;
        [SerializeField] private List<MonoBehaviour> _scriptsToDisable;
        [SerializeField] private List<GameObject> _objectsToEnable;

        [Header("Death Camera")]
        [SerializeField] private float _heightOffset = 2f;
        [SerializeField] private float _backwardOffset = 2f;
        [SerializeField] private float _downwardAngle = 35f;
        [SerializeField] private float _transitionDuration = 2f;

        [Header("Animation")]
        [SerializeField] private string _deathParameter = "Die";

        private bool _isPlaying;
        private Quaternion _startRotation;

        /// <summary>
        /// Starts the death sequence.
        /// </summary>
        public void PlayDeathCamera()
        {
            if (_isPlaying || _cameraRig == null)
                return;

            _isPlaying = true;

            // Disable selected GameObjects.
            if (_objectsToDisable != null)
                foreach (var item in _objectsToDisable) if (item != null) item.SetActive(false);

            // Disable selected scripts.
            if (_scriptsToDisable != null)
                foreach (var item in _scriptsToDisable) if (item != null) item.enabled = false;

            if (_objectsToEnable != null)
                foreach (var item in _objectsToEnable) if (item != null) item.SetActive(true);

            // Trigger the player death animation.
            if (_playerAnimator != null) _playerAnimator.SetBool(_deathParameter, true);

            StartCoroutine(DeathCameraRoutine());
        }

        /// <summary>
        /// Smoothly raises and moves the VR camera rig backwards.
        /// </summary>
        private IEnumerator DeathCameraRoutine()
        {
            Vector3 startPosition = _cameraRig.position;

            // Calculate the backward direction based on the camera rig orientation.
            Vector3 backwardDirection = -_cameraRig.forward;
            backwardDirection.y = 0f;
            backwardDirection.Normalize();

            Vector3 targetPosition =
                startPosition
                + Vector3.up * _heightOffset
                + backwardDirection * _backwardOffset;

            Quaternion targetRotation = _startRotation == Quaternion.identity ? Quaternion.Euler(_downwardAngle, 0f, 0f)
                : _startRotation * Quaternion.Euler(_downwardAngle, 0f, 0f);

            float elapsedTime = 0f;

            while (elapsedTime < _transitionDuration)
            {
                elapsedTime += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsedTime / _transitionDuration);
                float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

                _cameraRig.position = Vector3.Lerp(startPosition, targetPosition, smoothProgress);

                if (_cameraPivot != null)
                    _cameraPivot.rotation = Quaternion.Slerp(_startRotation, targetRotation, smoothProgress);

                yield return null;
            }

            _cameraRig.position = targetPosition;

            if (_cameraPivot != null) _cameraPivot.rotation = targetRotation;
        }
    }
}
