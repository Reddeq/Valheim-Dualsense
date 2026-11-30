using System;
using System.Collections.Generic;
using System.Reflection;
using ReddeqsDualsense.Core;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.HID;

namespace ReddeqsDualsense.Rumble
{
    // Detects whether a DualSense is attached over Bluetooth or USB.
    // Primary signal: the HID input report size — USB report 0x01 is 64 bytes,
    // Bluetooth report 0x31 is 78 bytes. The actual descriptor values are logged once
    // per device so the threshold can be confirmed on real hardware before relying on it.
    internal static class DualSenseTransport
    {
        private const int BluetoothInputReportSize = 78;

        private struct Info
        {
            public bool Bluetooth;
            public int OutputReportSize;
        }

        private static readonly Dictionary<int, Info> Cache = new Dictionary<int, Info>();

        // DualShockGamepad.hidDescriptor is internal in InputSystem 1.20, while the
        // HIDDeviceDescriptor type itself is public. Resolve the accessors once and read
        // the descriptor only once per device (the result is cached by deviceId), so there
        // is no per-frame reflection cost.
        private static readonly PropertyInfo DescriptorProperty = typeof(DualShockGamepad).GetProperty(
            "hidDescriptor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo InputReportSizeField = typeof(HID.HIDDeviceDescriptor).GetField("inputReportSize");
        private static readonly FieldInfo OutputReportSizeField = typeof(HID.HIDDeviceDescriptor).GetField("outputReportSize");
        private static readonly FieldInfo VendorIdField = typeof(HID.HIDDeviceDescriptor).GetField("vendorId");
        private static readonly FieldInfo ProductIdField = typeof(HID.HIDDeviceDescriptor).GetField("productId");

        internal static bool IsBluetooth(DualSenseGamepadHID pad) => GetInfo(pad).Bluetooth;

        internal static int GetOutputReportSize(DualSenseGamepadHID pad) => GetInfo(pad).OutputReportSize;

        private static Info GetInfo(DualSenseGamepadHID pad)
        {
            int id = pad.deviceId;
            if (Cache.TryGetValue(id, out Info info))
                return info;

            info = new Info { Bluetooth = false, OutputReportSize = -1 };
            int inputSize = -1, vendor = -1, product = -1;
            try
            {
                object descriptor = DescriptorProperty?.GetValue(pad);
                if (descriptor != null)
                {
                    inputSize = (int)InputReportSizeField.GetValue(descriptor);
                    info.OutputReportSize = (int)OutputReportSizeField.GetValue(descriptor);
                    vendor = (int)VendorIdField.GetValue(descriptor);
                    product = (int)ProductIdField.GetValue(descriptor);
                    info.Bluetooth = inputSize >= BluetoothInputReportSize;
                }
            }
            catch (Exception e)
            {
                Runtime.Log?.LogWarning($"Dualsense: could not read HID descriptor for device {id}: {e.Message}");
            }

            Cache[id] = info;
            Runtime.Log?.LogInfo(
                $"Dualsense: device {id} '{pad.displayName}' VID=0x{vendor:X4} PID=0x{product:X4} " +
                $"inputReportSize={inputSize} outputReportSize={info.OutputReportSize} " +
                $"transport={(info.Bluetooth ? "Bluetooth" : "USB")}.");

            return info;
        }
    }
}
