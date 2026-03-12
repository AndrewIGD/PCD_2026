using System;
using System.IO;
using System.Net;
using H1CS.Source.Parameters;
using H1CS.Source.Mechanisms;
using H1CS.Source.Transport;
using H1CS.Source.Utils;
using System.Runtime.Versioning;

namespace H1CS.Source.Server;

[RequiresPreviewFeatures("System.Net.Quic is a preview API in .NET 8.")]
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public static class ServerLoop
{
    public static void Run(Protocol protocol, Mechanism mechanism, IPEndPoint listenEndpoint, StreamWriter? pipeWriter = null)
    {
        var transport = protocol.CreateTransport();
        var mech = mechanism.CreateMechanism();

        Console.WriteLine("Server started and listening on {0}", listenEndpoint);

        transport.Listen(listenEndpoint);
        transport.RegisterDisconnectHandler(() =>
        {
            Console.WriteLine("Server Transport disconnected.");

            OnExit(protocol, mech);

            Environment.Exit(0);
        });

        Console.WriteLine("Client connected.");

        while (true)
        {
            try
            {
                byte[] data = mech.Receive(transport);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error receiving file: {0}", ex.Message);
                Console.WriteLine(ex);

                OnExit(protocol, mech);

                Environment.Exit(1);
            }
        }
    }

    private static void OnExit(Protocol protocol, IMechanism mech)
    {
        Console.WriteLine("--------------------------------");
        Console.WriteLine("Server exited.");
        Console.WriteLine("Protocol: {0}", protocol.ToFriendlyString());
        Console.WriteLine("Messages Received: {0}", mech.GetMessageCount());
        Console.WriteLine("Bytes Received: {0}", mech.GetByteCount());
        Console.WriteLine("Valid Messages: {0}", mech.GetValidFilePackets());
    }
}