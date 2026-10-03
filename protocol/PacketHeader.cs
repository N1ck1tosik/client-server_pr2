namespace Protocol;

public class PacketHeader
{
    public PacketType PacketType
    {
        get; set;
    }
    public unshort SequenceNumber
    {
        get; set;
    }
    public unshort PayloadSize
    {
        get; set;
    }
    public unshort Protocolversion
    {
        get; set;
    }
    public const unshort
CurrentProtocolVersion = 1;
}