namespace Protocol;

public enum PacketType : byte
{
    Ping = 1,
    Pong = 2,
    Movement = 3,
    Shoot = 4
}