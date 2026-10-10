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
        public static byte[] SerializePing(
            ushort sequenceNumber,
            ulong clientSendTimeUs)
        {
            List<byte> buffer = new List<byte>();

            // Header
            buffer.Add((byte)PacketType.Ping);

            WriteU16(buffer, sequenceNumber);

            // PING payload = один UInt64 = 8 байт
            WriteU16(buffer, 8);

            WriteU16(
                buffer,
                PacketHeader.CurrentProtocolVersion
            );

            // Payload
            WriteU64(buffer, clientSendTimeUs);

            return buffer.ToArray();
        }

        public static bool TryDeserializePing(
            byte[] data,
            out PingPacket? ping)
        {
            ping = null;

            // PING должен занимать ровно 15 байт
            if (data == null || data.Length != 15)
                return false;

            int offset = 0;

            // packetType
            PacketType type = (PacketType)data[offset++];

            if (type != PacketType.Ping)
                return false;

            // Header
            if (!ReadU16(data, ref offset, out ushort sequence))
                return false;

            if (!ReadU16(data, ref offset, out ushort payloadSize))
                return false;

            if (!ReadU16(data, ref offset, out ushort version))
                return false;

            // Проверяем размер payload
            if (payloadSize != 8)
                return false;

            // Проверяем версию протокола
            if (version != PacketHeader.CurrentProtocolVersion)
                return false;

            // Payload
            if (!ReadU64(data, ref offset, out ulong clientSendTimeUs))
                return false;

            // После чтения не должно остаться лишних данных
            if (offset != data.Length)
                return false;

            ping = new PingPacket
            {
                SequenceNumber = sequence,
                ClientSendTimeUs = clientSendTimeUs
            };

            return true;
        }

        public static byte[] SerializePong(
            ushort sequenceNumber,
            ulong clientSendTimeUs,
            ulong serverReceiveTimeUs,
            ulong serverSendTimeUs)
        {
            List<byte> buffer = new List<byte>();

            buffer.Add((byte)PacketType.Pong);

            WriteU16(buffer, sequenceNumber);

            // 3 × UInt64
            WriteU16(buffer, 24);

            WriteU16(
                buffer,
                PacketHeader.CurrentProtocolVersion
            );

            WriteU64(buffer, clientSendTimeUs);
            WriteU64(buffer, serverReceiveTimeUs);
            WriteU64(buffer, serverSendTimeUs);

            return buffer.ToArray();
        }

        public static bool TryDeserializePong(
            byte[] data,
            out PongPacket? pong)
        {
            pong = null;

            if (data == null || data.Length != 31)
                return false;

            int offset = 0;

            PacketType type = (PacketType)data[offset++];

            if (type != PacketType.Pong)
                return false;

            if (!ReadU16(data, ref offset, out ushort sequence))
                return false;

            if (!ReadU16(data, ref offset, out ushort payloadSize))
                return false;

            if (!ReadU16(data, ref offset, out ushort version))
                return false;

            if (payloadSize != 24)
                return false;

            if (version != PacketHeader.CurrentProtocolVersion)
                return false;

            if (!ReadU64(data, ref offset, out ulong clientSendTimeUs))
                return false;

            if (!ReadU64(data, ref offset, out ulong serverReceiveTimeUs))
                return false;

            if (!ReadU64(data, ref offset, out ulong serverSendTimeUs))
                return false;

            if (offset != data.Length)
                return false;

            pong = new PongPacket
            {
                SequenceNumber = sequence,
                ClientSendTimeUs = clientSendTimeUs,
                ServerReceiveTimeUs = serverReceiveTimeUs,
                ServerSendTimeUs = serverSendTimeUs
            };

            return true;
        }



    }
    
}

