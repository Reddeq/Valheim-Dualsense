using BepInEx.Configuration;

namespace ReddeqsDualsense.Core
{
    internal sealed class ModConfig
    {
        internal readonly ConfigEntry<bool> EnableUsbDualSense;
        internal readonly ConfigEntry<bool> EnableBluetoothRumble;
        internal readonly ConfigEntry<bool> LogDiagnostics;

        internal ModConfig(ConfigFile config)
        {
            EnableUsbDualSense = config.Bind(
                "Rumble", "EnableUsbDualSense", true,
                "Allow native DualSense rumble over USB without the -gamepad launch option.");

            EnableBluetoothRumble = config.Bind(
                "Rumble", "EnableBluetoothRumble", true,
                "Send DualSense rumble over Bluetooth using the 0x31 output report.");

            LogDiagnostics = config.Bind(
                "Diagnostics", "LogDiagnostics", false,
                "Log each Bluetooth rumble command and its result.");
        }
    }
}
