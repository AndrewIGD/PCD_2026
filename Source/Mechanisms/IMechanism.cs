using H1CS.Source.Transport;

namespace H1CS.Source.Mechanisms;

public interface IMechanism
{
    void Send(AbstractTransport transport, byte[] buffer);
    byte[] Receive(AbstractTransport transport);

    int GetMessageCount();
    int GetByteCount();
    int GetValidFilePackets();
}