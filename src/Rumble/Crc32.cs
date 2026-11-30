namespace ReddeqsDualsense.Rumble
{
    // zlib / IEEE CRC-32 (reflected polynomial 0xEDB88320). The DualSense Bluetooth
    // output report ends with a CRC-32 over the seed byte 0xA2 followed by the first
    // 74 report bytes. Compute is chainable exactly like SDL_crc32 / zlib crc32().
    internal static class Crc32
    {
        private static readonly uint[] Table = BuildTable();

        private static uint[] BuildTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1u) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                table[i] = c;
            }
            return table;
        }

        internal static unsafe uint Compute(uint crc, byte* data, int count)
        {
            crc ^= 0xFFFFFFFFu;
            for (int i = 0; i < count; i++)
                crc = Table[(crc ^ data[i]) & 0xFFu] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }
    }
}
