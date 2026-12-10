using System;
using UnityEngine;

namespace Sandbox.Runtime.Core
{
    /// <summary>
    /// Central event hub. Any object can listen to HostilityChanged
    /// to switch between a passive and an aggressive behaviour.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private bool _startHostile;
        [SerializeField] private bool _debugLogs = true;

        /// <summary>Raised when the hostility state changes. The parameter is the new state.</summary>
        public event Action<bool> HostilityChanged;

        public bool IsHostile { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameManager] A second GameManager was found and destroyed. Keep only one in the scene.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            IsHostile = _startHostile;
            Log($"Ready. IsHostile = {IsHostile}");
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Can also be called from a UnityEvent in the inspector.</summary>
        public void SetHostile(bool value)
        {
            if (IsHostile == value)
            {
                Log($"SetHostile({value}) ignored: the state is already {IsHostile}. If you call this from a UnityEvent, make sure the bool checkbox is TICKED to send true.");
                return;
            }

            IsHostile = value;

            int listenerCount = HostilityChanged != null ? HostilityChanged.GetInvocationList().Length : 0;
            Log($"Hostility changed to {IsHostile}. Number of listeners: {listenerCount}");

            if (listenerCount == 0)
                Debug.LogWarning("[GameManager] Nobody is listening to HostilityChanged. Is an enemy active in the scene?", this);

            HostilityChanged?.Invoke(IsHostile);
        }

        [ContextMenu("Toggle Hostility")]
        private void ToggleHostility() { SetHostile(!IsHostile); }

        private void Log(string message) { if (_debugLogs) Debug.Log($"[GameManager] {message}", this); }
    }
}
