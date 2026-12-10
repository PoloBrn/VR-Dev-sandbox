using Sandbox.Editor.Core;
using Sandbox.Runtime.Core;
using Sandbox.Runtime.Enemy;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Enemy
{
    /// <summary>
    /// Play-mode debug panel for the enemy brain: state, distance to the target,
    /// animation flags, NavMeshAgent info and a few shortcuts.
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

            DebugPanelGUI.Value("State", ai.State.ToString());
            DrawTargetInfo(ai);
            DebugPanelGUI.Flag("Is Moving", animationDriver.IsMoving);
            DebugPanelGUI.Flag("Is Shooting", animationDriver.IsShooting);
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
            // Refresh the serialized copy: the target is resolved at runtime by the AI.
            serializedObject.Update();

            Transform target = serializedObject.FindProperty("_target").objectReferenceValue as Transform;
            float attackRange = serializedObject.FindProperty("_attackRange").floatValue;

            if (target == null)
            {
                DebugPanelGUI.Value("Target", "NONE (see console)");
                return;
            }

            Vector3 offset = target.position - ai.transform.position;
            offset.y = 0f;

            DebugPanelGUI.Value("Target", target.name);
            DebugPanelGUI.Value("Distance", $"{offset.magnitude:F1} m (attack range {attackRange:F1} m)");
        }
    }
}
