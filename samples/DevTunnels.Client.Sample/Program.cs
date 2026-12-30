// Shows what the client can do from a terminal. Run it without arguments for the list of commands.
#pragma warning disable CA1506 // One file shows every feature, so it uses most types of the library.
using System.Globalization;
using DevTunnels.Client;
using DevTunnels.Client.Access;
using DevTunnels.Client.Account;
using DevTunnels.Client.Hosting;
using DevTunnels.Client.Installer;
using DevTunnels.Client.Ports;
using DevTunnels.Client.Tunnels;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, pressed) =>
{
    pressed.Cancel = true;
    stop.Cancel();
};
var client = new DevTunnelsClient();
try
{
    await (
        args switch
        {
            ["install"] => InstallAsync(),
            ["login", "github"] => LoginAsync(DevTunnelAccountProvider.GitHub),
            ["login", "microsoft"] => LoginAsync(DevTunnelAccountProvider.Microsoft),
            ["list"] => ListAsync(),
            ["regions"] => ShowRegionsAsync(),
            ["host", var tunnel, var port] => HostAsync(
                DevTunnelId.Parse(tunnel),
                int.Parse(port, CultureInfo.InvariantCulture)
            ),
            ["share", var port] => ShareAsync(int.Parse(port, CultureInfo.InvariantCulture)),
            ["connect", var tunnel] => ConnectAsync(DevTunnelId.Parse(tunnel)),
            ["delete", var tunnel] => DeleteAsync(DevTunnelId.Parse(tunnel)),
            _ => ShowHelpAsync(),
        }
    );
    return 0;
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    return 0;
}
catch (Exception exception)
    when (exception is DevTunnelsCliException or DevTunnelCliInstallException)
{
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}

static void Print(FormattableString text) => Console.WriteLine(FormattableString.Invariant(text));

static Task ShowHelpAsync() =>
    Console.Out.WriteLineAsync(
        """
        install                    installs or updates the devtunnel CLI
        login github|microsoft     signs in with a code you enter in any browser
        list                       lists your tunnels
        regions                    lists the regions, the fastest first
        host <tunnel> <port>       creates or reuses a tunnel for everyone and hosts it until Ctrl+C
        share <port>               the same with a tunnel that is gone afterwards
        connect <tunnel>           makes the ports of a tunnel reachable on this computer until Ctrl+C
        delete <tunnel>            deletes a tunnel
        """
    );

async Task InstallAsync()
{
    DevTunnelCliInstallation installation = await new DevTunnelCliInstaller().InstallAsync(
        stop.Token
    );
    Console.WriteLine($"Installed with {installation.Source}: {installation.Path}");
}

async Task LoginAsync(DevTunnelAccountProvider provider)
{
    DevTunnelLogin login = await client.LoginAsync(
        new DeviceCodeLogin(provider, static code =>
            Console.WriteLine($"Open {code.Page} and enter {code.Code}")
        ),
        stop.Token
    );
    Console.WriteLine($"Signed in as {login.UserName}.");
}

async Task ListAsync()
{
    foreach (
        DevTunnelSummary tunnel in await client.ListTunnelsAsync(cancellationToken: stop.Token)
    )
    {
        Print(
            $"{tunnel.Id}  ports: {tunnel.PortCount}  hosts: {tunnel.HostConnections}  {tunnel.Description}"
        );
    }
}

async Task ShowRegionsAsync()
{
    IReadOnlyList<DevTunnelRegion> regions = await client.GetRegionsAsync(
        measureLatency: true,
        stop.Token
    );
    foreach (DevTunnelRegion region in regions.OrderBy(static region => region.Latency))
    {
        Print(
            $"{region.Code, -5} {region.AzureLocation, -20} {region.Latency?.TotalMilliseconds} ms"
        );
    }
}

async Task HostAsync(DevTunnelId id, int port)
{
    DevTunnel tunnel = await client.EnsureTunnelAsync(
        id,
        new DevTunnelSettings { Access = [new AnonymousAccess()] },
        stop.Token
    );
    _ = await client.EnsurePortAsync(
        tunnel.Id,
        port,
        new DevTunnelPortSettings { Protocol = DevTunnelPortProtocol.Http },
        stop.Token
    );
    await using IDevTunnelHost host = await client.HostAsync(
        tunnel.Id,
        cancellationToken: stop.Token
    );
    await FollowAsync(host);
}

async Task ShareAsync(int port)
{
    await using IDevTunnelHost host = await client.HostTemporaryAsync(
        [port],
        new DevTunnelTemporarySettings { AllowAnonymous = true },
        cancellationToken: stop.Token
    );
    await FollowAsync(host);
}

async Task FollowAsync(IDevTunnelHost host)
{
    host.StatusChanged += static (_, change) =>
        Print(
            $"{change.Current.State}, {change.Current.ClientConnections ?? 0} connected {change.Current.Reason}"
        );
    foreach (DevTunnelHostedPort port in host.Status.Ports)
    {
        Print($"{port.Number}: {port.Uri}");
    }

    await host.Completion.WaitAsync(stop.Token);
}

async Task ConnectAsync(DevTunnelId id)
{
    await using IDevTunnelConnection connection = await client.ConnectAsync(
        id,
        cancellationToken: stop.Token
    );
    foreach (DevTunnelForwardedPort port in connection.Status.Ports)
    {
        Print($"{port.HostPort}: http://{port.LocalEndPoint}");
    }

    await connection.Completion.WaitAsync(stop.Token);
}

async Task DeleteAsync(DevTunnelId id) =>
    Console.WriteLine(await client.DeleteTunnelAsync(id, stop.Token) ? "Deleted." : "Not found.");
