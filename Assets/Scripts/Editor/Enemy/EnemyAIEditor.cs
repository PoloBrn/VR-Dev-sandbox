using Sandbox.Editor.Core;
using Sandbox.Runtime.Core;
using Sandbox.Runtime.Enemy;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Enemy
{
    /// <summary>
    /// Play-mode debug panel for the enemy brain.
    /// Displays state, target, detection, animations and NavMesh information.
    /// </summary>
    [CustomEditor(typeof(EnemyAI))]
    public class EnemyAIEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() { return Application.isPlaying; }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EnemyAI ai = (EnemyAI)target;
            if (!DebugPanelGUI.BeginPanel("Debug (Play mode)", ai)) return;

            EnemyAnimationDriver animationDriver = ai.GetComponent<EnemyAnimationDriver>();
            EnemyMovement movement = ai.GetComponent<EnemyMovement>();
            EnemyHealth health = ai.GetComponent<EnemyHealth>();
            EnemyDetection detection = ai.GetComponent<EnemyDetection>();
            EnemyCombat combat = ai.GetComponent<EnemyCombat>();

            DebugPanelGUI.Value("State", ai.State.ToString());
            DrawTargetInfo(ai);
            DebugPanelGUI.Flag("Is Moving", animationDriver.IsMoving);
            DebugPanelGUI.Flag("Actual Agent Movement", movement.IsMoving);
            DebugPanelGUI.Flag("Is Shooting", animationDriver.IsShooting);
            DebugPanelGUI.Flag("Can See Player", detection.HasLineOfSight);
            DebugPanelGUI.Flag("Combat Active", combat.IsChasing || combat.IsShooting);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Agent", movement.GetDebugInfo(), EditorStyles.wordWrappedMiniLabel);

            EditorGUILayout.Space();

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(GameManager.Instance == null))
                    if (GUILayout.Button("Toggle hostility (all enemies)")) GameManager.Instance.SetHostile(!GameManager.Instance.IsHostile);

                using (new EditorGUI.DisabledScope(health.IsDead)) if (GUILayout.Button("Kill")) health.TakeDamage(health.MaxHealth);
            }
        }

        private void DrawTargetInfo(EnemyAI ai)
        {
            Transform target = ai.Target;

            if (target == null)
            {
                DebugPanelGUI.Value("Target", "NONE (see console)");
                return;
            }

            Vector3 offset = target.position - ai.transform.position;
            offset.y = 0f;

            DebugPanelGUI.Value("Target", target.name);
            DebugPanelGUI.Value("Distance", $"{offset.magnitude:F1} m");
        }
    }
}
