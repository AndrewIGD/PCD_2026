using System;
using H1CS.Source.Packets;
using H1CS.Source.Transport;

namespace H1CS.Source.Mechanisms;

public class StopAndWaitMechanism : StreamingMechanism
{
    protected override void SendInitPacket(AbstractTransport transport, InitPacket initPacket)
    {
        base.SendInitPacket(transport, initPacket);
        WaitForAck(transport, initPacket.SequenceNumber);
    }

    protected override void SendFilePacket(AbstractTransport transport, FilePacket filePacket)
    {
        base.SendFilePacket(transport, filePacket);
        WaitForAck(transport, filePacket.SequenceNumber);
    }

    protected override InitPacket? ReceiveInitPacket(AbstractTransport transport)
    {
        var initPacket = base.ReceiveInitPacket(transport);
        SendAck(transport, initPacket?.SequenceNumber ?? 0);
        return initPacket;
    }

    protected override FilePacket? ReceiveFilePacket(AbstractTransport transport, InitPacket? initPacket)
    {
        var filePacket = base.ReceiveFilePacket(transport, initPacket);
        SendAck(transport, filePacket?.SequenceNumber ?? 0);
        return filePacket;
    }

    private void WaitForAck(AbstractTransport transport, int expectedSequenceNumber)
    {
        var ackBytes = transport.Receive(5); // 1 + 4
        var ack = AckPacket.FromBytes(ackBytes);

        if (ack is null)
            return;

        if (ack.Value.SequenceNumber != expectedSequenceNumber)
            return;

        _messageCount++;
        _byteCount += ackBytes.Length;
    }

    private void SendAck(AbstractTransport transport, int sequenceNumber)
    {
        var ack = new AckPacket(sequenceNumber);
        var bytes = ack.ToBytes();
        transport.Send(bytes);

        _messageCount++;
        _byteCount += bytes.Length;
    }
}