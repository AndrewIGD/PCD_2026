using System;
using System.Net;

namespace H1CS.Source.Parameters;

public static class TerminalParameters
{
    public static Protocol GetProtocol(string[] args)
    {
        string? value = GetNamedArgument(args, "--protocol");

        while (true)
        {
            var normalized = value?.Trim().ToLowerInvariant();

            if (normalized is "tcp" or "udp" or "quic")
            {
                return normalized switch
                {
                    "tcp" => Protocol.TCP,
                    "udp" => Protocol.UDP,
                    "quic" => Protocol.QUIC,
                    _ => throw new InvalidOperationException("Unexpected protocol value.")
                };
            }

            Console.Write("Enter protocol (tcp/udp/quic): ");
            value = Console.ReadLine() ?? string.Empty;
        }
    }

    public static string GetPath(string[] args)
    {
        string? value = GetNamedArgument(args, "--path");

        while (true)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }

            Console.Write("Enter path to file or folder: ");
            value = Console.ReadLine() ?? string.Empty;
        }
    }

    public static Mechanism GetMechanism(string[] args)
    {
        string? value = GetNamedArgument(args, "--mechanism");

        while (true)
        {
            var normalized = value?.Trim().ToLowerInvariant();

            if (normalized is "streaming" or "stop-and-wait")
            {
                return normalized switch
                {
                    "streaming" => Mechanism.Streaming,
                    "stop-and-wait" => Mechanism.StopAndWait,
                    _ => throw new InvalidOperationException("Unexpected mechanism value.")
                };
            }

            Console.Write("Enter mechanism (streaming/stop-and-wait): ");
            value = Console.ReadLine() ?? string.Empty;
        }
    }

    public static IPEndPoint? GetServerEndpoint(string[] args)
    {
        string? value = GetNamedArgument(args, "--server");

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var parts = value.Split(':');
        if (parts.Length != 2)
        {
            return null;
        }

        if (!IPAddress.TryParse(parts[0], out var ip))
        {
            return null;
        }

        if (!int.TryParse(parts[1], out var port) || port is <= 0 or > 65535)
        {
            return null;
        }

        return new IPEndPoint(ip, port);
    }

    private static string? GetNamedArgument(string[] args, string name)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }
}

