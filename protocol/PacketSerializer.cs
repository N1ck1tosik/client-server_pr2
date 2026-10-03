using System;
using System.Collections.Generic;

namespace Protocol
{
    public static class PacketSerializer
    {
        // Запись UInt16 в Network Byte Order (Big Endian)
        public static void WriteU16(List<byte> buffer, ushort value)
        {
            buffer.Add((byte)(value >> 8));
            buffer.Add((byte)value);
        }

        // Запись UInt64 в Network Byte Order (Big Endian)
        public static void WriteU64(List<byte> buffer, ulong value)
        {
            for (int shift = 56; shift >= 0; shift -= 8)
            {
                buffer.Add((byte)(value >> shift));
            }
        }

        // Чтение UInt16 с проверкой границ
        public static bool ReadU16(
            byte[] data,
            ref int offset,
            out ushort value)
        {
            value = 0;

            if (offset + 2 > data.Length)
                return false;

            value = (ushort)(
                (data[offset] << 8) |
                data[offset + 1]
            );

            offset += 2;
            return true;
        }

        // Чтение UInt64 с проверкой границ
        public static bool ReadU64(
            byte[] data,
            ref int offset,
            out ulong value)
        {
            value = 0;

            if (offset + 8 > data.Length)
                return false;

            for (int i = 0; i < 8; i++)
            {
                value = (value << 8) | data[offset++];
            }

            return true;
        }
    }
}

