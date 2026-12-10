using Sandbox.Runtime.Core;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Core
{
    /// <summary>
    /// Inspector for LoggerSettings: one toggle per category, plus "Enable all", "Disable all" and "Solo".
    /// The base class is written UnityEditor.Editor on purpose: the namespace Sandbox.Editor
    /// would otherwise hide the simple name "Editor".
    /// </summary>
    [CustomEditor(typeof(LoggerSettings))]
    public class LoggerSettingsEditor : UnityEditor.Editor
    {
        private SerializedProperty _categories;

        private void OnEnable() { _categories = serializedObject.FindProperty("_categories"); }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.HelpBox(
                "Tick the categories whose Info logs you want to see in the console.\n" +
                "Warnings and errors are always shown. Info logs only exist in the Editor.",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Enable all")) SetAll(true);
                if (GUILayout.Button("Disable all")) SetAll(false);
            }

            EditorGUILayout.Space();

            for (int i = 0; i < _categories.arraySize; i++)
            {
                SerializedProperty entry = _categories.GetArrayElementAtIndex(i);
                SerializedProperty category = entry.FindPropertyRelative("_category");
                SerializedProperty enabled = entry.FindPropertyRelative("_enabled");

                using (new EditorGUILayout.HorizontalScope())
                {
                    string label = ((LogCategory)category.intValue).ToString();
                    enabled.boolValue = EditorGUILayout.ToggleLeft(label, enabled.boolValue);

                    if (GUILayout.Button("Solo", GUILayout.Width(50))) Solo(i);
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void SetAll(bool value)
        { for (int i = 0; i < _categories.arraySize; i++) _categories.GetArrayElementAtIndex(i).FindPropertyRelative("_enabled").boolValue = value; }

        /// <summary>Enables only the category at the given index.</summary>
        private void Solo(int soloIndex)
        { for (int i = 0; i < _categories.arraySize; i++) _categories.GetArrayElementAtIndex(i).FindPropertyRelative("_enabled").boolValue = (i == soloIndex); }
    }
}
