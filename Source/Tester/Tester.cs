using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Threading;
using H1CS.Source.Parameters;
using H1CS.Source.Mechanisms;
using H1CS.Source.Transport;
using H1CS.Source.Utils;
using H1CS.Source.Server;

namespace H1CS.Source.Tester;

public static class Tester
{
    public static void Run(string path, Protocol protocol, Mechanism mechanism, IPEndPoint? serverEndpoint)
    {
        var stopwatch = Stopwatch.StartNew();

        List<string> files = new List<string>();

        var serverReader = StreamReader.Null;
        
        if (File.Exists(path))
        {
            files.Add(path);
        }
        else if (Directory.Exists(path))
        {
            files.AddRange(Directory.GetFiles(path));
        }
        else
        {
            throw new ArgumentException("Invalid path.");
        }

        if (serverEndpoint is null)
        {
            serverReader = SpawnServer(protocol, mechanism, new IPEndPoint(IPAddress.Loopback, Config.DefaultServerPort));
            serverEndpoint = new IPEndPoint(IPAddress.Loopback, Config.DefaultServerPort);
            Console.WriteLine("Server spawned.");
            Thread.Sleep(2000);
        }

        Console.WriteLine("Client spawning...");

        var (commandWriter, confirmationReader) = SpawnClient(protocol, mechanism, serverEndpoint);

        Thread.Sleep(2000);

        Console.WriteLine("Client spawned.");

        foreach (var file in files)
        {
            Console.WriteLine($"Sending file: {file}");
            commandWriter.WriteLine(file);
            commandWriter.Flush();

            var confirmation = confirmationReader.ReadLine();
            if (string.IsNullOrEmpty(confirmation))
            {
                throw new InvalidOperationException("Client disconnected before sending confirmation.");
            }

            if (confirmation != "OK")
            {
                throw new InvalidOperationException($"Client sent invalid confirmation: {confirmation}");
            }
        }

        commandWriter.WriteLine("exit");
        commandWriter.Flush();

        stopwatch.Stop();
        Console.WriteLine($"Total test execution time: {stopwatch.Elapsed}");
    }

    private static StreamReader SpawnServer(Protocol protocol, Mechanism mechanism, IPEndPoint serverEndpoint)
    {
        var fileName = Platform.IsWindows ? "ServerApp.exe" : "server";
        var arguments = $"--protocol {protocol} --mechanism {mechanism.ToFriendlyString()} --server {serverEndpoint.Address}:{serverEndpoint.Port}";

        Console.WriteLine($"Spawning server with arguments: {arguments}");

        var (_, outputPipe) = SpawnProcess(fileName, arguments, true);
        if (outputPipe is null)
        {
            throw new InvalidOperationException("Failed to create pipes for server process.");
        }

        outputPipe.DisposeLocalCopyOfClientHandle();

        return new StreamReader(outputPipe);
    }

    private static (StreamWriter commandWriter, StreamReader confirmationReader) SpawnClient(
        Protocol protocol,
        Mechanism mechanism,
        IPEndPoint serverEndpoint)
    {
        var fileName = Platform.IsWindows ? "ClientApp.exe" : "client";
        var arguments =
            $"--protocol {protocol} --mechanism {mechanism.ToFriendlyString()} --server {serverEndpoint.Address}:{serverEndpoint.Port}";

        var (commandPipe, confirmationPipe) = SpawnProcess(fileName, arguments, spawnPipe: true);
        if (commandPipe is null || confirmationPipe is null)
        {
            throw new InvalidOperationException("Failed to create pipes for client process.");
        }

        commandPipe.DisposeLocalCopyOfClientHandle();
        confirmationPipe.DisposeLocalCopyOfClientHandle();

        return (new StreamWriter(commandPipe) { AutoFlush = true }, new StreamReader(confirmationPipe));
    }

    private static (AnonymousPipeServerStream? commandPipe, AnonymousPipeServerStream? confirmationPipe) SpawnProcess(
        string fileName,
        string arguments,
        bool spawnPipe = false)
    {
        AnonymousPipeServerStream? commandPipe = null;
        AnonymousPipeServerStream? confirmationPipe = null;

        if (spawnPipe)
        {
            commandPipe = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.Inheritable);
            var commandHandle = commandPipe.GetClientHandleAsString();

            confirmationPipe = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
            var confirmationHandle = confirmationPipe.GetClientHandleAsString();

            arguments =
                $"{arguments} --pipe-in {commandHandle} --pipe-out {confirmationHandle}";
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false
        };

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = false
        };

        process.Start();

        return (commandPipe, confirmationPipe);
    }
}