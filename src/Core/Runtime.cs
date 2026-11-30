using BepInEx.Logging;

namespace ReddeqsDualsense.Core
{
    // Shared access to the plugin log and configuration for the static Harmony patches.
    internal static class Runtime
    {
        internal static ManualLogSource Log;
        internal static ModConfig Config;

        internal static bool DiagnosticsEnabled => Config != null && Config.LogDiagnostics.Value;

        internal static void Verbose(string message)
        {
            if (DiagnosticsEnabled)
                Log?.LogInfo(message);
        }
    }
}
