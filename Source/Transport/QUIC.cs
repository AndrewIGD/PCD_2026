using System;
using System.Collections.Concurrent;
using System.Net;
using System.Threading;
using QuicNet;
using QuicNet.Connections;
using QuicNet.Streams;
using QuicNet.Infrastructure.Settings;
using QuickNet.Utilities;

namespace H1CS.Source.Transport;

public class QUIC : AbstractTransport
{
    private QuicClient? _client;
    private QuicListener? _listener;
    private QuicConnection? _connection;
    private QuicStream? _stream;
    private IPEndPoint? _remoteEndpoint;
    private int _streamsUsed;
    private const int StreamLimitMargin = 8;

    private readonly ConcurrentQueue<byte[]> _receiveQueue = new();
    private readonly AutoResetEvent _dataAvailable = new(false);
    private readonly object _serverTimeoutLock = new();
    private Timer? _serverTimeoutTimer;
    private DateTime _lastServerPacketTime;

    protected override void ConnectInternal(IPEndPoint endpoint)
    {
        _remoteEndpoint = endpoint;
        _streamsUsed = 0;

        _client = new QuicClient();
        _connection = _client.Connect(endpoint.Address.ToString(), endpoint.Port);

        _connection.OnStreamOpened += OnStreamOpened;

        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                while (_isActive && _connection is not null)
                {
                    _connection.ReceivePacket();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"QUIC client receive loop error: {ex.Message}");
                InvokeDisconnect();
            }
        });
    }

    protected override void ListenInternal(IPEndPoint endpoint)
    {
        _listener = new QuicListener(endpoint.Port);
        _listener.OnClientConnected += OnClientConnected;

        // Initialize server inactivity timer but don't start it yet.
        _lastServerPacketTime = DateTime.UtcNow;
        _serverTimeoutTimer = new Timer(ServerTimeoutCallback, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        ThreadPool.QueueUserWorkItem(_ => _listener.Start());
    }

    public override void Close()
    {
        _listener?.Close();
        _listener = null;

        _client = null;
        _connection = null;
        _stream = null;

        lock (_serverTimeoutLock)
        {
            _serverTimeoutTimer?.Dispose();
            _serverTimeoutTimer = null;
        }

        while (_receiveQueue.TryDequeue(out _))
        {
        }
    }

    public override byte[] Receive(int bytesToRead)
    {
        if (!_isActive)
        {
            Console.WriteLine("QUIC transport is not active.");
            InvokeDisconnect();
            throw new InvalidOperationException("QUIC transport is not active.");
        }

        while (_receiveQueue.IsEmpty)
        {
            _dataAvailable.WaitOne();

            if (!_isActive)
            {
                Console.WriteLine("QUIC transport is not active.");
                InvokeDisconnect();
                throw new InvalidOperationException("QUIC transport is not active.");
            }
        }

        if (!_receiveQueue.TryDequeue(out var datagram) || datagram is null)
        {
            Console.WriteLine("QUIC transport dequeued null data.");
            InvokeDisconnect();
            return Array.Empty<byte>();
        }

        if (datagram.Length == 0)
        {
            Console.WriteLine("QUIC transport dequeued empty data.");
            InvokeDisconnect();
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

        if (!_isActive || _connection is null)
        {
            Console.WriteLine("QUIC transport is not active.");
            InvokeDisconnect();
            throw new InvalidOperationException("QUIC transport is not active.");
        }

        int maxStreamsPerConnection = QuicSettings.MaximumStreamId - StreamLimitMargin;
        if (!_isServer && _remoteEndpoint is not null && _streamsUsed >= maxStreamsPerConnection)
        {
            Console.WriteLine("QUIC stream limit approaching; reconnecting client QUIC connection.");

            try
            {
                _connection.TerminateConnection();
            }
            catch
            {
            }

            _client = new QuicClient();
            _connection = _client.Connect(_remoteEndpoint.Address.ToString(), _remoteEndpoint.Port);
            _connection.OnStreamOpened += OnStreamOpened;
            _streamsUsed = 0;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    while (_isActive && _connection is not null)
                    {
                        _connection.ReceivePacket();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"QUIC client receive loop error: {ex.Message}");
                    InvokeDisconnect();
                }
            });
        }

        var streamType = _isServer ? StreamType.ServerBidirectional : StreamType.ClientBidirectional;
        var stream = _connection.CreateStream(streamType)
                     ?? throw new InvalidOperationException("Failed to create QUIC stream.");

        _streamsUsed++;

        if (!stream.Send(data))
        {
            Console.WriteLine("QUIC transport failed to send data.");
            InvokeDisconnect();
            throw new InvalidOperationException("Failed to send data over QUIC.");
        }
    }

    private void OnClientConnected(QuicConnection connection)
    {
        _connection = connection;
        _connection.OnStreamOpened += OnStreamOpened;
    }

    private void OnStreamOpened(QuicStream stream)
    {
        _stream = stream;
        _stream.OnStreamDataReceived += OnStreamDataReceived;
    }

    private void OnStreamDataReceived(QuicStream stream, byte[] data)
    {
        if (data is { Length: > 0 })
        {
            _receiveQueue.Enqueue(data);
            _dataAvailable.Set();

            // Update server-side inactivity timer whenever a packet arrives.
            if (_isServer)
            {
                lock (_serverTimeoutLock)
                {
                    _lastServerPacketTime = DateTime.UtcNow;
                    _serverTimeoutTimer?.Change(TimeSpan.FromSeconds(3), Timeout.InfiniteTimeSpan);
                }
            }
        }
    }

    private void ServerTimeoutCallback(object? state)
    {
        if (!_isServer || !_isActive)
        {
            return;
        }

        lock (_serverTimeoutLock)
        {
            var elapsed = DateTime.UtcNow - _lastServerPacketTime;
            if (elapsed < TimeSpan.FromSeconds(3))
            {
                // A more recent packet arrived after this timer was scheduled.
                return;
            }

            Console.WriteLine("QUIC server inactivity timeout reached (3s since last packet).");
            InvokeDisconnect();
        }
    }
}
