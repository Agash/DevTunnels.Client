using DevTunnels.Client.Hosting;
using DevTunnels.Client.Tests.Fakes;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests.Hosting;

[TestClass]
public sealed class ConnectionTests(TestContext testContext)
{
    private static readonly DevTunnelId _id = new("my-tunnel");

    [TestMethod]
    public async Task Connect_HostedTunnel_ForwardsItsPorts()
    {
        var lose = new TaskCompletionSource();
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(
                """
                Connection to client tunnel relay restored.
                Connected to tunnel: my-tunnel
                SSH: Forwarding from 127.0.0.1:5001 to host port 5000.
                SSH: Forwarding from [::1]:5001 to host port 5000.
                SSH: PortForwardingService listening on 127.0.0.1:5001.
                SSH: Forwarding from 127.0.0.1:6001 to host port 6000.
                """
            );
            await lose.Task;
            await call.PrintAsync(
                """
                Connection to client tunnel relay closed. Connection lost.
                Reason: ConnectionLost. Reconnecting.
                Connection to client tunnel relay restored.
                """
            );
            if (await call.WaitForInterruptAsync())
            {
                await call.ExitAsync();
            }
        });
        await using IDevTunnelConnection connection = await cli.CreateClient()
            .ConnectAsync(_id, cancellationToken: testContext.CancellationToken);
        var states = new StateRecorder<DevTunnelConnectionStatus>(connection);

        DevTunnelForwardedPort port = connection.Status.Ports[0];
        Assert.HasCount(2, connection.Status.Ports);
        lose.SetResult();

        Assert.AreEqual(5000, port.HostPort);
        Assert.AreEqual(5001, port.LocalEndPoint.Port);
        await states.WaitForAsync(DevTunnelRelayState.Reconnecting);
        await states.WaitForAsync(DevTunnelRelayState.Connected);
    }

    [TestMethod]
    public async Task Connect_NobodyHosts_Throws()
    {
        await using var cli = new FakeCli(static async call =>
        {
            await call.PrintErrorAsync("No host is currently accepting connections to the tunnel.");
            await call.ExitAsync(1);
        });

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .ConnectAsync(_id, cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.Contains("No host is currently accepting", exception.Message);
    }
}
