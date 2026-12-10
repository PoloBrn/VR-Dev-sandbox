using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Core
{
    /// <summary>
    /// Small drawing helpers shared by every Play-mode debug panel.
    /// </summary>
    public static class DebugPanelGUI
    {
        /// <summary>
        /// Draws the panel title. Returns false (and explains why) when the panel cannot be used.
        /// </summary>
        public static bool BeginPanel(string title, Component component)
        {
            EditorGUILayout.Space();

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Debug panel: available in Play mode.", MessageType.None);
                return false;
            }

            if (!component.gameObject.scene.IsValid())
            {
                EditorGUILayout.HelpBox("Select the instance in the scene to use the debug panel.", MessageType.None);
                return false;
            }

            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            return true;
        }

        public static void ProgressBar(string label, float value, string text)
        {
            Rect rect = EditorGUILayout.GetControlRect(false, 18f);
            rect = EditorGUI.PrefixLabel(rect, new GUIContent(label));
            EditorGUI.ProgressBar(rect, Mathf.Clamp01(value), text);
        }

        public static void Flag(string label, bool value) { EditorGUILayout.LabelField(label, value ? "Yes" : "No"); }

        public static void Value(string label, string value) { EditorGUILayout.LabelField(label, value); }
    }
}
