using System;
using System.Net;
using System.Net.Sockets;

namespace H1CS.Source.Transport;

public class UDP : AbstractTransport
{
    private UdpClient? _client;
    private IPEndPoint? _remoteEndpoint;

    protected override void ConnectInternal(IPEndPoint endpoint)
    {
        _client = new UdpClient();
        _client.Connect(endpoint);

        _remoteEndpoint = endpoint;
    }

    protected override void ListenInternal(IPEndPoint endpoint)
    {
        _client = new UdpClient(endpoint);
        _client.Client.ReceiveTimeout = 5000;
    }

    public override void Close()
    {
        _client?.Close();
        _client = null;
    }

    public override byte[] Receive(int bytesToRead)
    {
        if (_client is null)
        {
            throw new InvalidOperationException("UDP transport is not active.");
        }

        byte[] datagram;
        try
        {
            datagram = _client.Receive(ref _remoteEndpoint);
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
        {
            InvokeDisconnect();
            throw;
        }

        if (datagram.Length == 0)
        {
            return Array.Empty<byte>();
        }

        if (bytesToRead <= 0 || bytesToRead >= datagram.Length)
        {
            return datagram;
        }

        var result = new byte[bytesToRead];
        Array.Copy(datagram, result, bytesToRead);
        return result;
    }

    public override void Send(byte[] data)
    {
        if (data is null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        if (_client is null)
        {
            InvokeDisconnect();
            throw new InvalidOperationException("UDP transport is not active.");
        }

        if (_isServer)
        {
            if (_remoteEndpoint is null)
            {
                throw new InvalidOperationException("No remote endpoint available to send to.");
            }

            _client.Send(data, data.Length, _remoteEndpoint);
        }
        else
        {
            _client.Send(data, data.Length);
        }
    }
}
