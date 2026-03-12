using System;
using System.Net;
using System.Net.Sockets;

namespace H1CS.Source.Transport;

public class TCP : AbstractTransport
{
    private TcpClient? _client;
    private TcpListener? _listener;
    private NetworkStream? _stream;

    protected override void ConnectInternal(IPEndPoint endpoint)
    {
        _client = new TcpClient();
        _client.Connect(endpoint);
        _stream = _client.GetStream();
    }

    protected override void ListenInternal(IPEndPoint endpoint)
    {
        _listener = new TcpListener(endpoint);
        _listener.Start();

        _client = _listener.AcceptTcpClient();
        _stream = _client.GetStream();
    }

    public override void Close()
    {
        _stream?.Close();
        _stream = null;

        _client?.Close();
        _client = null;

        _listener?.Stop();
        _listener = null;
        _isActive = false;
    }

    public override byte[] Receive(int bytesToRead)
    {
        if (_stream is null)
        {
            InvokeDisconnect();
            throw new InvalidOperationException("TCP transport is not connected.");
        }

        if (bytesToRead <= 0)
        {
            return Array.Empty<byte>();
        }

        var buffer = new byte[bytesToRead];
        int totalBytesRead = 0;

        while (totalBytesRead < bytesToRead)
        {
            int bytesRead = _stream.Read(buffer, totalBytesRead, bytesToRead - totalBytesRead);

            if (bytesRead == 0)
            {
                if (totalBytesRead == 0)
                {
                    InvokeDisconnect();
                    return Array.Empty<byte>();
                }

                throw new IOException("Unexpected end of TCP stream while reading data.");
            }

            totalBytesRead += bytesRead;
        }

        return buffer;
    }

    public override void Send(byte[] data)
    {
        if (data is null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        if (_stream is null)
        {
            InvokeDisconnect();
            throw new InvalidOperationException("TCP transport is not connected.");
        }

        _stream.Write(data, 0, data.Length);
        _stream.Flush();
    }
}