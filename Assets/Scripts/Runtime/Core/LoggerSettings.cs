using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sandbox.Runtime.Core
{
    /// <summary>
    /// Scene component that exposes the LoggerManager categories in the inspector.
    /// Add it once in the scene (for example next to the GameManager).
    /// It only pushes its settings to LoggerManager: if it is absent, every category stays enabled.
    /// Changes made in the inspector are applied immediately, even in Play mode.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)]
    public class LoggerSettings : MonoBehaviour
    {
        [Serializable]
        public class CategoryToggle
        {
            [SerializeField] private LogCategory _category;
            [SerializeField] private bool _enabled = true;

            public LogCategory Category => _category;
            public bool Enabled => _enabled;

            public CategoryToggle() { }

            public CategoryToggle(LogCategory category)
            {
                _category = category;
                _enabled = true;
            }
        }

        [SerializeField] private List<CategoryToggle> _categories = new List<CategoryToggle>();

        private void OnEnable() { Apply(); }

        private void Reset() { SyncWithEnum(); }

        private void OnValidate()
        {
            if (SyncWithEnum())
            {
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(this);
#endif
            }

            if (isActiveAndEnabled) Apply();
        }

        /// <summary>Pushes the inspector values to the static LoggerManager.</summary>
        private void Apply()
        {
            foreach (CategoryToggle toggle in _categories)
                if (toggle != null) LoggerManager.SetEnabled(toggle.Category, toggle.Enabled);
        }

        /// <summary>
        /// Makes sure the list contains exactly one entry per LogCategory value
        /// (adds new categories, removes duplicates and unknown values).
        /// Returns true if the list was modified.
        /// </summary>
        private bool SyncWithEnum()
        {
            bool changed = false;
            HashSet<LogCategory> seen = new HashSet<LogCategory>();

            for (int i = _categories.Count - 1; i >= 0; i--)
            {
                CategoryToggle toggle = _categories[i];

                if (toggle == null || !Enum.IsDefined(typeof(LogCategory), toggle.Category) || !seen.Add(toggle.Category))
                {
                    _categories.RemoveAt(i);
                    changed = true;
                }
            }

            foreach (LogCategory category in Enum.GetValues(typeof(LogCategory)))
            {
                if (seen.Add(category))
                {
                    _categories.Add(new CategoryToggle(category));
                    changed = true;
                }
            }

            return changed;
        }
    }
}
