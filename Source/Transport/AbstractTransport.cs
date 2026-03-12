using System;
using System.Net;

namespace H1CS.Source.Transport;

public abstract class AbstractTransport
{
    protected bool _isServer;
    protected bool _isActive;
    protected Action? _onDisconnect;

    public void Connect(IPEndPoint endpoint)
    {
        if (_isActive)
        {
            throw new InvalidOperationException("Transport is already active.");
        }

        _isActive = true;
        _isServer = false;

        ConnectInternal(endpoint);
    }

    public void Listen(IPEndPoint endpoint)
    {
        if (_isActive)
        {
            throw new InvalidOperationException("Transport is already active.");
        }

        _isActive = true;
        _isServer = true;

        ListenInternal(endpoint);
    }

    protected abstract void ConnectInternal(IPEndPoint endpoint);
    protected abstract void ListenInternal(IPEndPoint endpoint);
    public abstract void Close();
    public abstract void Send(byte[] data);
    public abstract byte[] Receive(int bytesToRead);

    protected void InvokeDisconnect()
    {
        _onDisconnect?.Invoke();
        Close();
        _isActive = false;
    }

    public virtual void RegisterDisconnectHandler(Action? callback = null)
    {
        _onDisconnect = callback;
    }
}