namespace H1CS.Source.Utils;

using System.Runtime.Versioning;
using H1CS.Source.Mechanisms;
using H1CS.Source.Parameters;
using H1CS.Source.Transport;

[RequiresPreviewFeatures("System.Net.Quic is a preview API in .NET 8.")]
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public static class ExtensionMethods
{
    public static string ToFriendlyString(this Protocol protocol)
    {
        return protocol switch
        {
            Protocol.TCP => "tcp",
            Protocol.UDP => "udp",
            Protocol.QUIC => "quic",
            _ => throw new InvalidOperationException("Unexpected protocol value.")
        };
    }

    public static string ToFriendlyString(this Mechanism mechanism)
    {
        return mechanism switch
        {
            Mechanism.Streaming => "streaming",
            Mechanism.StopAndWait => "stop-and-wait",
            _ => throw new InvalidOperationException("Unexpected mechanism value.")
        };
    }
    
    public static IMechanism CreateMechanism(this Mechanism mechanism)
    {
        return mechanism switch
        {
            Mechanism.Streaming => new StreamingMechanism(),
            Mechanism.StopAndWait => new StopAndWaitMechanism(),
            _ => throw new InvalidOperationException("Unexpected mechanism value.")
        };
    }

    public static AbstractTransport CreateTransport(this Protocol protocol)
    {
        return protocol switch
        {
            Protocol.TCP => new TCP(),
            Protocol.UDP => new UDP(),
            Protocol.QUIC => new QUIC(),
            _ => throw new InvalidOperationException("Unexpected protocol value.")
        };
    }
}