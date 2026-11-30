using ReddeqsDualsense.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace ReddeqsDualsense.Rumble
{
    // Valheim's GamepadRumble.Update gates rumble on a controller-type whitelist that
    // excludes DualSense (GamepadType 4). This postfix lets a natively-detected DualSense
    // through on Windows desktop. The patched method is only called from
    // GamepadRumble.Update, so the input profile and button mappings stay untouched.
    internal static class RumbleGatePatch
    {
        internal static void Postfix(ref bool __result)
        {
            if (__result)
                return;

            ModConfig config = Runtime.Config;
            if (config == null || !config.EnableUsbDualSense.Value)
                return;

            RuntimePlatform platform = Application.platform;
            if (platform != RuntimePlatform.WindowsPlayer && platform != RuntimePlatform.WindowsEditor)
                return;

            if (Gamepad.current is DualSenseGamepadHID)
                __result = true;
        }
    }
}
