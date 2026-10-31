using System;
using Protocol;
using Xunit;

namespace Tests;

public class ProtocolTests
{
    [Fact]
    public void Ping_Serialization_ShouldPreserveData()
    {
        ushort sequence = 42;
        ulong timestamp = 123456789;

        byte[] data = PacketSerializer.SerializePing(
            sequence,
            timestamp
        );

        bool success =
            PacketSerializer.TryDeserializePing(
                data,
                out PingPacket? packet
            );

        Assert.True(success);
        Assert.NotNull(packet);

        Assert.Equal(sequence, packet.SequenceNumber);
        Assert.Equal(timestamp, packet.ClientSendTimeUs);
        Assert.Equal(15, data.Length);
    }

    [Fact]
    public void Pong_Serialization_ShouldPreserveData()
    {
        ushort sequence = 15;
        ulong clientTime = 1000000;
        ulong receiveTime = 1000500;
        ulong sendTime = 1000600;

        byte[] data = PacketSerializer.SerializePong(
            sequence,
            clientTime,
            receiveTime,
            sendTime
        );

        bool success =
            PacketSerializer.TryDeserializePong(
                data,
                out PongPacket? packet
            );

        Assert.True(success);
        Assert.NotNull(packet);

        Assert.Equal(sequence, packet.SequenceNumber);
        Assert.Equal(clientTime, packet.ClientSendTimeUs);
        Assert.Equal(receiveTime, packet.ServerReceiveTimeUs);
        Assert.Equal(sendTime, packet.ServerSendTimeUs);
        Assert.Equal(31, data.Length);
    }

    [Fact]
    public void Ping_ShouldRejectIncorrectLength()
    {
        byte[] invalidPacket = new byte[10];

        bool success =
            PacketSerializer.TryDeserializePing(
                invalidPacket,
                out _
            );

        Assert.False(success);
    }

    [Fact]
    public void Pong_ShouldRejectIncorrectVersion()
    {
        byte[] data = PacketSerializer.SerializePong(
            1, 1000, 1100, 1200
        );

        // Версия протокола расположена
        // в байтах 5 и 6 заголовка.
        data[5] = 0;
        data[6] = 99;

        bool success =
            PacketSerializer.TryDeserializePong(
                data,
                out _
            );

        Assert.False(success);
    }

    [Fact]
    public void Ping_ShouldUseBigEndian()
    {
        byte[] data = PacketSerializer.SerializePing(
            0x1234,
            0x0102030405060708UL
        );

        // SequenceNumber занимает байты 1-2.
        Assert.Equal((byte)0x12, data[1]);
        Assert.Equal((byte)0x34, data[2]);

        // Временная метка начинается с байта 7.
        Assert.Equal((byte)0x01, data[7]);
        Assert.Equal((byte)0x02, data[8]);
        Assert.Equal((byte)0x08, data[14]);
    }
}
