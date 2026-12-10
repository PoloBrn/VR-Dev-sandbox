using Sandbox.Editor.Core;
using Sandbox.Runtime.Enemy;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Enemy
{
    [CustomEditor(typeof(EnemyHealth))]
    public class EnemyHealthEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() { return Application.isPlaying; }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EnemyHealth health = (EnemyHealth)target;
            HealthDebugPanel.Draw(health, health, health, health.Heal);
        }
    }
}
