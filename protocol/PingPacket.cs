namespace Protocol
{
    public class PingPacket
    {
        public unshort SequenceNumber
        {
            get; set;
        }
        public unlong ClientSendTimeUs
        {
            get; set;
        }
    }
}