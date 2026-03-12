using System.Net;
using H1CS.Source.Parameters;
using H1CS.Source.Mechanisms;
using H1CS.Source.Transport;
using H1CS.Source.Utils;
using H1CS.Source.Tester;

namespace H1CS;

public static class App
{
    public static void Main(string[] args)
    {
        Protocol protocol = TerminalParameters.GetProtocol(args);
        Mechanism mechanism = TerminalParameters.GetMechanism(args);
        string path = TerminalParameters.GetPath(args);
        IPEndPoint? serverEndpoint = TerminalParameters.GetServerEndpoint(args);

        Tester.Run(path, protocol, mechanism, serverEndpoint);
    }
}