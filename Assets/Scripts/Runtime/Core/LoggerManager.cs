using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Sandbox.Runtime.Core
{
    public enum LogCategory
    {
        Core,
        Enemy,
        Player,
        Weapon,
        UI
    }

    /// <summary>
    /// Thin central logger (pure logic, no scene dependency).
    /// - Info logs are removed from release builds (arguments are not even evaluated).
    /// - Warnings and errors are ALWAYS kept, they signal real problems.
    /// - Each category can be switched on or off at runtime (see LoggerSettings for an inspector UI).
    /// - Pass "this" as the context: the console message pings the object and shows its class name.
    /// </summary>
    public static class LoggerManager
    {
        private static readonly bool[] CategoryEnabled = CreateDefaults();

        public static void SetEnabled(LogCategory category, bool enabled) { CategoryEnabled[(int)category] = enabled; }

        public static bool IsEnabled(LogCategory category) { return CategoryEnabled[(int)category]; }

        [Conditional("UNITY_EDITOR")]
        [HideInCallstack]
        public static void Info(LogCategory category, string message, Object context = null)
        {
            if (!CategoryEnabled[(int)category]) return;
            Debug.Log(Format(category, message, context), context);
        }

        [HideInCallstack]
        public static void Warning(LogCategory category, string message, Object context = null) { Debug.LogWarning(Format(category, message, context), context); }

        [HideInCallstack]
        public static void Error(LogCategory category, string message, Object context = null) { Debug.LogError(Format(category, message, context), context); }

        private static string Format(LogCategory category, string message, Object context)
        {
            string source = context != null ? context.GetType().Name : "-";
            return $"[{category}/{source}] {message}";
        }

        private static bool[] CreateDefaults()
        {
            bool[] defaults = new bool[System.Enum.GetValues(typeof(LogCategory)).Length];
            for (int i = 0; i < defaults.Length; i++) defaults[i] = true;
            return defaults;
        }

        /// <summary>
        /// Static fields survive between Play sessions when "Reload Domain" is disabled
        /// (Enter Play Mode Options). This puts every category back to enabled on each Play.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { for (int i = 0; i < CategoryEnabled.Length; i++) CategoryEnabled[i] = true; }
    }
}
