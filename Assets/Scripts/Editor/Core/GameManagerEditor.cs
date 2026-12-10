using Sandbox.Runtime.Core;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Core
{
    /// <summary>
    /// Play-mode debug panel for the GameManager: shows the hostility state and lets you change it.
    /// </summary>
    [CustomEditor(typeof(GameManager))]
    public class GameManagerEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() { return Application.isPlaying; }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            GameManager manager = (GameManager)target;
            if (!DebugPanelGUI.BeginPanel("Debug (Play mode)", manager)) return;

            DebugPanelGUI.Flag("Is Hostile", manager.IsHostile);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Make hostile")) manager.SetHostile(true);
                if (GUILayout.Button("Make passive")) manager.SetHostile(false);
            }
        }
    }
}
