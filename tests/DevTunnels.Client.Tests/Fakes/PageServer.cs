using System.Net;
using System.Net.Sockets;
using System.Text;

namespace DevTunnels.Client.Tests.Fakes;

/// <summary>A local web server that answers every request with one text.</summary>
internal sealed class PageServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly byte[] _answer;
    private readonly Task _serving;

    public PageServer(string page)
    {
        _answer = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nConnection: close\r\n\r\n{page}"
        );
        _listener.Start();
        _serving = ServeAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public async ValueTask DisposeAsync()
    {
        _listener.Stop();
        await _serving;
        _listener.Dispose();
    }

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                // Some visitors connect ahead and send nothing for a while.
                _ = AnswerAsync(await _listener.AcceptTcpClientAsync());
            }
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            // The test is over.
        }
    }

    private async Task AnswerAsync(TcpClient visitor)
    {
        using TcpClient open = visitor;
        try
        {
            await using NetworkStream stream = visitor.GetStream();
            _ = await stream.ReadAsync(new byte[8192]);
            await stream.WriteAsync(_answer);
        }
        catch (IOException)
        {
            // The visitor left early.
        }
    }
}
