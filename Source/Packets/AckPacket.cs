using System;

namespace H1CS.Source.Packets;

public struct AckPacket
{
    public AckPacket(int sequenceNumber)
    {
        SequenceNumber = sequenceNumber;
    }

    public int SequenceNumber { get; set; }

    public byte[] ToBytes()
    {
        var bytes = new byte[1 + 4];
        bytes[0] = (byte)PacketType.Ack;
        BitConverter.GetBytes(SequenceNumber).CopyTo(bytes, 1);
        return bytes;
    }

    public static AckPacket? FromBytes(byte[] bytes)
    {
        if (bytes is null || bytes.Length != 1 + 4)
            return null;

        if ((PacketType)bytes[0] != PacketType.Ack)
            return null;

        int sequenceNumber = BitConverter.ToInt32(bytes, 1);
        return new AckPacket(sequenceNumber);
    }
}