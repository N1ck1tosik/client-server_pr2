namespace Protocol
{
    public class PongPacket
    {
        public ushort SequenceNumber { get; set; }

        public ulong ClientSendTimeUs { get; set; }

        public ulong ServerReceiveTimeUs { get; set; }

        public ulong ServerSendTimeUs { get; set; }
    }
}