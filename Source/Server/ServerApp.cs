using System.IO;
using System.IO.Pipes;
using System.Net;
using H1CS.Source.Parameters;
using H1CS.Source.Mechanisms;
using System.Runtime.Versioning;

namespace H1CS.Source.Server;

[RequiresPreviewFeatures("System.Net.Quic is a preview API in .NET 8.")]
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public static class ServerApp
{
    public static void Main(string[] args)
    {
        Protocol protocol = TerminalParameters.GetProtocol(args);
        Mechanism mechanism = TerminalParameters.GetMechanism(args);
        IPEndPoint? serverEndpoint = TerminalParameters.GetServerEndpoint(args);

        string? pipeOutHandle = null;

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--pipe-out")
            {
                pipeOutHandle = args[i + 1];
            }
        }

        if (pipeOutHandle is not null)
        {
            using var pipe = new AnonymousPipeClientStream(PipeDirection.Out, pipeOutHandle);
            using var writer = new StreamWriter(pipe) { AutoFlush = true };

            ServerLoop.Run(protocol, mechanism, serverEndpoint!, writer);
        }
        else
        {
            ServerLoop.Run(protocol, mechanism, serverEndpoint!, null);
        }
    }
}