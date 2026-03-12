using System;

namespace H1CS.Source.Packets;

public struct InitPacket
{
    public InitPacket(int sequenceNumber, int packetSize)
    {
        SequenceNumber = sequenceNumber;
        PacketSize = packetSize;
    }

    public int SequenceNumber { get; set; }
    public int PacketSize { get; set; }

    public byte[] ToBytes()
    {
        var bytes = new byte[1 + 8];
        bytes[0] = (byte)PacketType.Init;
        BitConverter.GetBytes(SequenceNumber).CopyTo(bytes, 1);
        BitConverter.GetBytes(PacketSize).CopyTo(bytes, 1 + 4);
        return bytes;
    }

    public static InitPacket? FromBytes(byte[] bytes)
    {
        if (bytes is null || bytes.Length != 1 + 8)
            return null;

        if ((PacketType)bytes[0] != PacketType.Init)
            return null;

        int sequenceNumber = BitConverter.ToInt32(bytes, 1);
        int packetSize = BitConverter.ToInt32(bytes, 1 + 4);

        return new InitPacket(sequenceNumber, packetSize);
    }
}