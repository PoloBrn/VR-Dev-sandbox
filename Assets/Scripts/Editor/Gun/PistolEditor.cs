using Sandbox.Editor.Core;
using Sandbox.Runtime.Gun;
using UnityEditor;
using UnityEngine;

namespace Sandbox.Editor.Gun
{
    /// <summary>
    /// Play-mode debug panel for the pistol: ammo, reload progress, and buttons
    /// to shoot and refill without a VR headset.
    /// </summary>
    [CustomEditor(typeof(Pistol))]
    public class PistolEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() { return Application.isPlaying; }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            Pistol pistol = (Pistol)target;
            if (!DebugPanelGUI.BeginPanel("Debug (Play mode)", pistol)) return;

            float ammoRatio = pistol.MagazineSize > 0 ? (float)pistol.CurrentAmmo / pistol.MagazineSize : 0f;

            DebugPanelGUI.ProgressBar("Ammo", ammoRatio, $"{pistol.CurrentAmmo} / {pistol.MagazineSize}");
            DebugPanelGUI.ProgressBar("Reload", pistol.ReloadProgress, pistol.IsReloading ? "Reloading..." : "Idle");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Shoot")) pistol.TryShoot();
                if (GUILayout.Button("Refill")) pistol.Reload();
            }
        }
    }
}
