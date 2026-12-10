using System;
using Sandbox.Runtime.Gun;
using Sandbox.Runtime.Health;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Core
{
    /// <summary>
    /// Debug panel shared by every component that implements IHealth and IDamageable
    /// (EnemyHealth, PlayerHealth...). Each editor only has to call Draw.
    /// </summary>
    public static class HealthDebugPanel
    {
        private static float _amount = 25f;

        public static void Draw(Component owner, IHealth health, IDamageable damageable, Action<float> heal)
        {
            if (!DebugPanelGUI.BeginPanel("Debug (Play mode)", owner)) return;

            DebugPanelGUI.ProgressBar("Health", health.Normalized, $"{health.CurrentHealth:F0} / {health.MaxHealth:F0}");
            DebugPanelGUI.Flag("Is Dead", health.IsDead);

            _amount = EditorGUILayout.FloatField("Amount", _amount);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Damage")) damageable.TakeDamage(_amount);
                if (GUILayout.Button("Heal")) heal(_amount);
                if (GUILayout.Button("Kill")) damageable.TakeDamage(health.MaxHealth);
            }
        }
    }
}
