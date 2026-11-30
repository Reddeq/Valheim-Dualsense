using ReddeqsDualsense.Core;
using UnityEngine.InputSystem.DualShock;

namespace ReddeqsDualsense.Rumble
{
    // Input System 1.20 only emits the USB rumble report (0x02); over Bluetooth the
    // motors stay silent. Every motor / haptics call funnels into
    // SetMotorSpeedsAndLightBarColor, so this prefix is the single choke point: for a
    // Bluetooth DualSense it sends a correct 0x31 report, while USB falls through to the
    // original implementation unchanged.
    internal static class BluetoothRumblePatch
    {
        internal static bool Prefix(
            DualSenseGamepadHID __instance,
            float? lowFrequency,
            float? highFrequency,
            ref bool __result)
        {
            ModConfig config = Runtime.Config;
            if (config == null || !config.EnableBluetoothRumble.Value)
                return true;

            if (!DualSenseTransport.IsBluetooth(__instance))
                return true;

            int outputReportSize = DualSenseTransport.GetOutputReportSize(__instance);
            __result = DualSenseBtReport.Send(__instance, lowFrequency ?? 0f, highFrequency ?? 0f, outputReportSize);
            return false;
        }
    }
}
