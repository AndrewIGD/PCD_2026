using System;
using System.IO;
using System.IO.Pipes;
using System.Net;
using H1CS.Source.Parameters;
using H1CS.Source.Mechanisms;
using H1CS.Source.Transport;
using H1CS.Source.Utils;
using System.Runtime.Versioning;

namespace H1CS.Source.Client;

[RequiresPreviewFeatures("System.Net.Quic is a preview API in .NET 8.")]
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public static class ClientLoop
{
    public static void Run(
        Protocol protocol,
        Mechanism mechanism,
        IPEndPoint serverEndpoint,
        AnonymousPipeClientStream? commandPipe = null,
        AnonymousPipeClientStream? confirmationPipe = null)
    {
        StreamReader? commandReader = commandPipe is null ? null : new StreamReader(commandPipe);
        StreamWriter? confirmationWriter = confirmationPipe is null ? null : new StreamWriter(confirmationPipe) { AutoFlush = true };

        var transport = protocol.CreateTransport();
        var mech = mechanism.CreateMechanism();

        transport.Connect(serverEndpoint);
        transport.RegisterDisconnectHandler(() =>
        {
            Console.WriteLine("Client Transport disconnected.");
            OnExit(protocol, mech);
            Environment.Exit(0);
        });

        while (true)
        {
            string path;

            if (commandReader is not null)
            {
                path = commandReader.ReadLine() ?? string.Empty;

                if (path == "exit")
                {
                    OnExit(protocol, mech);
                    Environment.Exit(0);
                }
            }
            else
            {
                Console.WriteLine("");
                Console.WriteLine("---------------");
                Console.Write("Enter file path: ");
                path = Console.ReadLine() ?? string.Empty;

                if (path == "exit")
                {
                    OnExit(protocol, mech);
                    Environment.Exit(0);
                }
            }

            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Invalid path.");

            if (!File.Exists(path))
                throw new FileNotFoundException("File not found.");

            using (var stream = File.OpenRead(path))
            {
                byte[] buffer = new byte[stream.Length];
                stream.Read(buffer, 0, buffer.Length);

                try
                {
                    mech.Send(transport, buffer);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error sending file: {0}", ex.Message);
                    OnExit(protocol, mech);
                    Environment.Exit(1);
                }
            }

            if (confirmationWriter is not null)
            {
                confirmationWriter.WriteLine($"OK");
            }
        }
    }

    private static void OnExit(Protocol protocol, IMechanism mech)
    {
        Console.WriteLine("--------------------------------");
        Console.WriteLine("Client exited.");
        Console.WriteLine("Protocol: {0}", protocol.ToFriendlyString());
        Console.WriteLine("Messages Sent: {0}", mech.GetMessageCount());
        Console.WriteLine("Bytes Sent: {0}", mech.GetByteCount());
    }
}