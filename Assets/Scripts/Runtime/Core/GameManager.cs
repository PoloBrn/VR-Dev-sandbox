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

        /// <summary>Raised when the hostility state changes. The parameter is the new state.</summary>
        public event Action<bool> HostilityChanged;

        public bool IsHostile { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                LoggerManager.Warning(LogCategory.Core, "A second GameManager was found and destroyed. Keep only one in the scene.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            IsHostile = _startHostile;
            LoggerManager.Info(LogCategory.Core, $"Ready. IsHostile = {IsHostile}", this);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Can also be called from a UnityEvent in the inspector.</summary>
        public void SetHostile(bool value)
        {
            if (IsHostile == value)
            {
                LoggerManager.Info(LogCategory.Core, $"SetHostile({value}) ignored: the state is already {IsHostile}. If you call this from a UnityEvent, make sure the bool checkbox is TICKED to send true.", this);
                return;
            }

            IsHostile = value;

            int listenerCount = HostilityChanged != null ? HostilityChanged.GetInvocationList().Length : 0;
            LoggerManager.Info(LogCategory.Core, $"Hostility changed to {IsHostile}. Number of listeners: {listenerCount}", this);

            if (listenerCount == 0)
                LoggerManager.Warning(LogCategory.Core, "Nobody is listening to HostilityChanged. Is an enemy active in the scene?", this);

            HostilityChanged?.Invoke(IsHostile);
        }

        [ContextMenu("Toggle Hostility")]
        private void ToggleHostility() { SetHostile(!IsHostile); }
    }
}
