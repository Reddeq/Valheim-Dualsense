using System;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using ReddeqsDualsense.Core;
using ReddeqsDualsense.Rumble;
using UnityEngine;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.Rendering;

namespace ReddeqsDualsense
{
    [BepInPlugin(ModConstants.PluginGuid, ModConstants.PluginName, ModConstants.PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private Harmony _harmony;

        private void Awake()
        {
            Runtime.Log = Logger;
            Runtime.Config = new ModConfig(Config);

            // Client-only mod: a headless dedicated server has no gamepad and no rumble.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Logger.LogInfo("Dualsense: headless server detected; rumble patches not installed.");
                return;
            }

            _harmony = new Harmony(ModConstants.PluginGuid);
            int installed = 0;
            installed += InstallPatch(
                typeof(GamepadRumble), "PlatformControllerComboSupportsRumble",
                postfix: AccessTools.Method(typeof(RumbleGatePatch), nameof(RumbleGatePatch.Postfix)));
            installed += InstallPatch(
                typeof(DualSenseGamepadHID), "SetMotorSpeedsAndLightBarColor",
                prefix: AccessTools.Method(typeof(BluetoothRumblePatch), nameof(BluetoothRumblePatch.Prefix)));

            Logger.LogInfo(
                $"Dualsense {ModConstants.PluginVersion} ready ({installed}/2 patches; " +
                $"USB={Runtime.Config.EnableUsbDualSense.Value}, BT={Runtime.Config.EnableBluetoothRumble.Value}).");
        }

        private int InstallPatch(Type type, string methodName, MethodInfo prefix = null, MethodInfo postfix = null)
        {
            try
            {
                MethodInfo target = AccessTools.Method(type, methodName);
                if (target == null)
                {
                    Logger.LogError($"Dualsense: target {type.Name}.{methodName} not found; patch skipped.");
                    return 0;
                }

                _harmony.Patch(
                    target,
                    prefix: prefix != null ? new HarmonyMethod(prefix) : null,
                    postfix: postfix != null ? new HarmonyMethod(postfix) : null);
                return 1;
            }
            catch (Exception e)
            {
                Logger.LogError($"Dualsense: failed to patch {type.Name}.{methodName}: {e}");
                return 0;
            }
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            _harmony = null;
        }
    }
}
