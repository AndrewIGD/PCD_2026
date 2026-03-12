using System.Net;
using System.IO.Pipes;
using H1CS.Source.Parameters;
using H1CS.Source.Mechanisms;
using System.Runtime.Versioning;

namespace H1CS.Source.Client;

[RequiresPreviewFeatures("System.Net.Quic is a preview API in .NET 8.")]
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public static class ClientApp
{
    public static void Main(string[] args)
    {
        Protocol protocol = TerminalParameters.GetProtocol(args);
        Mechanism mechanism = TerminalParameters.GetMechanism(args);
        IPEndPoint? serverEndpoint = TerminalParameters.GetServerEndpoint(args);

        string? pipeInHandle = null;
        string? pipeOutHandle = null;

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--pipe-in")
            {
                pipeInHandle = args[i + 1];
            }
            else if (args[i] == "--pipe-out")
            {
                pipeOutHandle = args[i + 1];
            }
        }

        if (pipeInHandle is not null && pipeOutHandle is not null)
        {
            using var commandPipe = new AnonymousPipeClientStream(PipeDirection.In, pipeInHandle);
            using var confirmationPipe = new AnonymousPipeClientStream(PipeDirection.Out, pipeOutHandle);

            ClientLoop.Run(protocol, mechanism, serverEndpoint!, commandPipe, confirmationPipe);
        }
        else
        {
            ClientLoop.Run(protocol, mechanism, serverEndpoint!);
        }
    }
}