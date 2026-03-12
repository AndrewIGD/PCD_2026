namespace H1CS.Source.Packets;

public abstract class Packet
{
    public Packet(PacketType type)
    {
        Type = type;
    }

    public PacketType Type { get; set; }
}