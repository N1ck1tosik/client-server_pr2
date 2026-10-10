namespace Protocol;

public class PacketHeader
{
    public PacketType PacketType
    {
        get; set;
    }
    public ushort SequenceNumber
    {
        get; set;
    }
    public ushort PayloadSize
    {
        get; set;
    }
    public ushort Protocolversion
    {
        get; set;
    }
    public const ushort
CurrentProtocolVersion = 1;
}