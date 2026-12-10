using Sandbox.Editor.Core;
using Sandbox.Runtime.Player;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Player
{
    [CustomEditor(typeof(PlayerHealth))]
    public class PlayerHealthEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() { return Application.isPlaying; }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            PlayerHealth health = (PlayerHealth)target;
            HealthDebugPanel.Draw(health, health, health, health.Heal);
        }
    }
}
