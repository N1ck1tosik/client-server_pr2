namespace Protocol
{
    public class PingPacket
    {
        public ushort SequenceNumber
        {
            get; set;
        }
        public ulong ClientSendTimeUs
        {
            get; set;
        }
    }
}