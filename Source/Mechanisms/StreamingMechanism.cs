using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using H1CS.Source.Packets;
using H1CS.Source.Transport;

namespace H1CS.Source.Mechanisms;

public class StreamingMechanism : IMechanism
{
    private static int _nextSequenceNumber = 0;

    protected int _messageCount = 0;
    protected int _byteCount = 0;
    protected int _validFilePackets = 0;

    public void Send(AbstractTransport transport, byte[] buffer)
    {
        if (transport is null)
        {
            throw new ArgumentNullException(nameof(transport));
        }

        if (buffer is null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        int sequenceNumber = _nextSequenceNumber++;

        string sha256;
        using (var sha = SHA256.Create())
        {
            var hash = sha.ComputeHash(buffer);
            sha256 = Convert.ToHexString(hash);
        }

        var filePacket = new FilePacket(sequenceNumber, buffer, sha256);
        var initPacket = new InitPacket(sequenceNumber, filePacket.ToBytes().Length);

        SendInitPacket(transport, initPacket);
        SendFilePacket(transport, filePacket);
    }

    protected virtual void SendInitPacket(AbstractTransport transport, InitPacket initPacket)
    {
        var initBytes = initPacket.ToBytes();
        transport.Send(initBytes);

        _messageCount++;
        _byteCount += initBytes.Length;
    }

    protected virtual void SendFilePacket(AbstractTransport transport, FilePacket filePacket)
    {
        var fileBytes = filePacket.ToBytes();
        transport.Send(fileBytes);

        _messageCount++;
        _byteCount += fileBytes.Length;
    }

    public byte[] Receive(AbstractTransport transport)
    {
        if (transport is null)
        {
            throw new ArgumentNullException(nameof(transport));
        }

        var initPacket = ReceiveInitPacket(transport);
        var filePacket = ReceiveFilePacket(transport, initPacket);

        if (filePacket is null)
            return Array.Empty<byte>();

        return filePacket.Value.Data;
    }

    protected virtual InitPacket? ReceiveInitPacket(AbstractTransport transport)
    {
        byte[] initRaw = transport.Receive(9); // 1 + 4 + 4

        _messageCount++;
        _byteCount += initRaw.Length;

        return InitPacket.FromBytes(initRaw);
    }

    protected virtual FilePacket? ReceiveFilePacket(AbstractTransport transport, InitPacket? initPacket)
    {
        if (initPacket is null)
            return null;

        var fileBytes = transport.Receive(initPacket.Value.PacketSize);

        _messageCount++;
        _byteCount += fileBytes.Length;

        var filePacket = FilePacket.FromBytes(fileBytes);

        if (filePacket is null)
            return null;

        if (initPacket.Value.SequenceNumber != filePacket.Value.SequenceNumber)
            return null;

        if (initPacket.Value.PacketSize != fileBytes.Length)
            return null;

        string sha256;
        using (var sha = SHA256.Create())
        {
            var hash = sha.ComputeHash(filePacket.Value.Data);
            sha256 = Convert.ToHexString(hash);
        }

        if (sha256 != filePacket.Value.Sha256)
            return null;

        _validFilePackets++;

        return filePacket;
    }

    public int GetMessageCount() => _messageCount;
    public int GetByteCount() => _byteCount;
    public int GetValidFilePackets() => _validFilePackets;
}