using System.Collections.Generic;
using System.Runtime.InteropServices;
using ReddeqsDualsense.Core;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace ReddeqsDualsense.Rumble
{
    // Builds and sends the DualSense Bluetooth rumble report (0x31) through Unity's own
    // HID output command channel (FourCC "HIDO"), reusing the device handle Input System
    // already opened. No second HID handle and no setupapi enumeration.
    //
    // The native HIDO handler reads (sizeInBytes - 8) report bytes, and Unity sizes both
    // its USB and Bluetooth output commands to the device's HID outputReportSize. For a
    // Bluetooth DualSense that is 547, not 78: a 78-byte command is rejected. So the buffer
    // is outputReportSize bytes long, holding the 78-byte SDL state report at the start
    // (report id + tag + magic, effects block with enableBits1 = rumble emulation, the two
    // motor bytes, CRC-32 at [74..77]) and zeros for the remaining audio-haptics space.
    // This mirrors Unity's own DualSenseHIDBluetoothOutputReport layout (crc32 at offset 82
    // == report[74]) and SDL_hidapi_ps5.c's state content / CRC seed.
    internal static class DualSenseBtReport
    {
        private const int HeaderSize = 8;        // InputDeviceCommand base header (FourCC + int size)
        private const int StateReportSize = 78;  // SDL Bluetooth state report length
        private const int CrcOffset = 74;        // CRC-32 covers report[0..73] plus the 0xA2 seed
        private const int MaxReportSize = 1024;  // buffer capacity; DualSense BT outputReportSize is 547
        private const byte ReportId = 0x31;
        private const byte CrcSeed = 0xA2;
        private const byte RumbleEnableBits = 0x03; // rumble emulation + disable audio haptics

        // Buffer is sized to the largest report we accept; the command's sizeInBytes is set
        // to the device's actual outputReportSize so the native side reads exactly that many.
        [StructLayout(LayoutKind.Explicit, Size = HeaderSize + MaxReportSize)]
        private struct BluetoothOutputCommand : IInputDeviceCommandInfo
        {
            [FieldOffset(0)] internal InputDeviceCommand baseCommand;
            [FieldOffset(HeaderSize)] internal unsafe fixed byte report[MaxReportSize];

            public FourCC typeStatic => new FourCC('H', 'I', 'D', 'O');
        }

        // Log the first HIDO result per device at Info so the delivery outcome is visible on
        // real hardware without enabling diagnostics; later calls stay behind the verbose flag.
        private static readonly HashSet<int> FirstResultLogged = new HashSet<int>();

        internal static unsafe bool Send(DualSenseGamepadHID pad, float lowFrequency, float highFrequency, int outputReportSize)
        {
            if (outputReportSize < StateReportSize || outputReportSize > MaxReportSize)
            {
                Runtime.Log?.LogWarning(
                    $"Dualsense: unexpected BT outputReportSize={outputReportSize}; rumble not sent.");
                return false;
            }

            // Same quantization the USB path uses, so Bluetooth strength matches USB.
            byte low = MotorByte(lowFrequency);
            byte high = MotorByte(highFrequency);

            var command = new BluetoothOutputCommand(); // zero-initialized; audio space stays 0
            command.baseCommand = new InputDeviceCommand(command.typeStatic, HeaderSize + outputReportSize);

            byte* report = command.report;
            report[0] = ReportId;
            report[1] = 0x00; // tag / sequence
            report[2] = 0x10; // magic
            report[3] = RumbleEnableBits; // effects enableBits1
            report[5] = high; // RumbleRight (high-frequency / weak motor)
            report[6] = low;  // RumbleLeft  (low-frequency / strong motor)

            byte seed = CrcSeed;
            uint crc = Crc32.Compute(0, &seed, 1);
            crc = Crc32.Compute(crc, report, CrcOffset);
            report[CrcOffset] = (byte)crc;
            report[CrcOffset + 1] = (byte)(crc >> 8);
            report[CrcOffset + 2] = (byte)(crc >> 16);
            report[CrcOffset + 3] = (byte)(crc >> 24);

            long result = pad.ExecuteCommand(ref command);
            bool ok = result >= 0;
            if (FirstResultLogged.Add(pad.deviceId))
                Runtime.Log?.LogInfo(
                    $"Dualsense BT rumble first result={result} ok={ok} reportSize={outputReportSize} low={low} high={high}.");
            else
                Runtime.Verbose($"Dualsense BT rumble low={low} high={high} result={result} ok={ok}.");
            return ok;
        }

        // Mirrors InputSystem NumberHelpers.NormalizedFloatToUInt(value, 0, 255):
        // clamp to [0,1] then truncate value*255. The helper class is internal, so the
        // conversion is reproduced here to keep Bluetooth motor strength identical to USB.
        private static byte MotorByte(float value)
        {
            if (value <= 0f)
                return 0;
            if (value >= 1f)
                return 255;
            return (byte)(value * 255f);
        }
    }
}
