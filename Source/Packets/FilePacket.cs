using System;
using System.Text;

namespace H1CS.Source.Packets;

public struct FilePacket
{
    public FilePacket(int sequenceNumber, byte[] data, string sha256)
    {
        SequenceNumber = sequenceNumber;
        Data = data;
        Sha256 = sha256;
    }

    public int SequenceNumber { get; set; }
    public byte[] Data { get; set; }
    public string Sha256 { get; set; }

    public byte[] ToBytes()
    {
        if (Data is null)
        {
            throw new ArgumentNullException(nameof(Data));
        }

        var shaBytes = Encoding.UTF8.GetBytes(Sha256 ?? string.Empty);

        int payloadLength = 4
                          + 4
                          + Data.Length
                          + 4
                          + shaBytes.Length;

        var bytes = new byte[1 + payloadLength];
        int offset = 0;

        bytes[offset++] = (byte)PacketType.File;

        BitConverter.GetBytes(SequenceNumber).CopyTo(bytes, offset);
        offset += 4;

        BitConverter.GetBytes(Data.Length).CopyTo(bytes, offset);
        offset += 4;

        Buffer.BlockCopy(Data, 0, bytes, offset, Data.Length);
        offset += Data.Length;

        BitConverter.GetBytes(shaBytes.Length).CopyTo(bytes, offset);
        offset += 4;

        Buffer.BlockCopy(shaBytes, 0, bytes, offset, shaBytes.Length);

        return bytes;
    }

    public static FilePacket? FromBytes(byte[] bytes)
    {
        if (bytes is null || bytes.Length < 1 + 4 + 4 + 4)
            return null;

        int offset = 0;

        if ((PacketType)bytes[offset++] != PacketType.File)
            return null;

        int sequenceNumber = BitConverter.ToInt32(bytes, offset);
        offset += 4;

        int dataLen = BitConverter.ToInt32(bytes, offset);
        offset += 4;

        if (dataLen < 0 || bytes.Length < offset + dataLen + 4)
            return null;

        var data = new byte[dataLen];
        Buffer.BlockCopy(bytes, offset, data, 0, dataLen);
        offset += dataLen;

        int shaLen = BitConverter.ToInt32(bytes, offset);
        offset += 4;

        if (shaLen < 0 || bytes.Length < offset + shaLen)
            return null;

        var shaBytes = new byte[shaLen];
        Buffer.BlockCopy(bytes, offset, shaBytes, 0, shaLen);
        string sha256 = Encoding.UTF8.GetString(shaBytes);

        return new FilePacket(sequenceNumber, data, sha256);
    }
}