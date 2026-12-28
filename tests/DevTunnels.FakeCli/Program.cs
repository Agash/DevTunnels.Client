// Stands in for the devtunnel CLI: it tells the test how it was called and does what the test answers.
using System.Globalization;
using System.Net.Sockets;
using System.Runtime.InteropServices;

int port = int.Parse(
    Environment.GetEnvironmentVariable("FAKE_DEVTUNNEL_PORT") ?? "0",
    CultureInfo.InvariantCulture
);
using var client = new TcpClient();
await client.ConnectAsync("127.0.0.1", port);
await using NetworkStream stream = client.GetStream();
using var reader = new StreamReader(stream);
await using var writer = new StreamWriter(stream) { AutoFlush = true };

await writer.WriteLineAsync(string.Join('\u001f', args));
await writer.WriteLineAsync(
    args.Contains("--access-token") ? await Console.In.ReadLineAsync() : ""
);
using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
{
    context.Cancel = true;
    _ = writer.WriteLineAsync("SIGINT");
});

while (await reader.ReadLineAsync() is { Length: > 0 } line)
{
    string text = line[1..];
    switch (line[0])
    {
        case 'O':
            await Console.Out.WriteLineAsync(text);
            break;
        case 'E':
            await Console.Error.WriteLineAsync(text);
            break;
        default:
            return int.Parse(text, CultureInfo.InvariantCulture);
    }
}

return 0;
