using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Reflection;

namespace DevTunnels.Client.Tests.Fakes;

/// <summary>Answers the calls of the fake CLI, which runs as a real process.</summary>
internal sealed class FakeCli : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly ConcurrentQueue<string> _commands = new();
    private readonly ConcurrentDictionary<Task, bool> _calls = new();
    private readonly Func<FakeCall, Task> _answer;
    private readonly Task _accepting;

    public FakeCli(Func<FakeCall, Task> answer)
    {
        _answer = answer;
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public static string Path { get; } =
        typeof(FakeCli)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(static attribute => attribute.Key is "FakeCliPath")
            .Value
        ?? throw new InvalidOperationException("The fake CLI was not built.");

    /// <summary>Gets every command so far, in one line each.</summary>
    public IReadOnlyList<string> Commands => [.. _commands];

    /// <summary>Gets the commands that change something.</summary>
    public IReadOnlyList<string> Changes =>
        [
            .. _commands.Where(static command =>
                !command.StartsWith("show ", StringComparison.Ordinal)
                && !command.StartsWith("port show ", StringComparison.Ordinal)
                && !command.StartsWith("access list ", StringComparison.Ordinal)
            ),
        ];

    public DevTunnelsClient CreateClient(Action<DevTunnelsClientOptions>? configure = null)
    {
        var options = new DevTunnelsClientOptions
        {
            CliPath = Path,
            RetryDelay = TimeSpan.FromMilliseconds(1),
            Environment =
            {
                ["FAKE_DEVTUNNEL_PORT"] = ((IPEndPoint)_listener.LocalEndpoint).Port.ToString(
                    CultureInfo.InvariantCulture
                ),
            },
        };
        configure?.Invoke(options);
        return new DevTunnelsClient(options);
    }

    public async ValueTask DisposeAsync()
    {
        _listener.Stop();
        await _accepting;
        await Task.WhenAll(_calls.Keys);
        _listener.Dispose();
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync();
                _ = _calls.TryAdd(AnswerAsync(client), value: true);
            }
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            // The test is over.
        }
    }

    private async Task AnswerAsync(TcpClient client)
    {
        using (client)
        {
            await using NetworkStream stream = client.GetStream();
            using var reader = new StreamReader(stream);
            await using var writer = new StreamWriter(stream) { AutoFlush = true };
            string[] arguments = (await reader.ReadLineAsync() ?? "").Split('\u001f');
            string input = await reader.ReadLineAsync() ?? "";
            var call = new FakeCall(arguments, input, reader, writer);
            _commands.Enqueue(call.Command);
            try
            {
                await _answer(call);
            }
            catch (IOException)
            {
                // The client ended the process.
            }
        }
    }
}
