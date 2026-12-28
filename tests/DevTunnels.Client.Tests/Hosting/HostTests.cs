using DevTunnels.Client.Hosting;
using DevTunnels.Client.Tests.Fakes;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests.Hosting;

[TestClass]
public sealed class HostTests(TestContext testContext)
{
    private const string Restored = "Connection to host tunnel relay restored.";
    private const string Lost =
        "Connection to host tunnel relay closed. Connection lost.. Reconnecting.";

    private const string Ready = """
        Connection to host tunnel relay restored.
        Hosting port: 5000
        Connect via browser: https://abc.euw.devtunnels.ms:5000, https://abc-5000.euw.devtunnels.ms
        Inspect network activity: https://abc-5000-inspect.euw.devtunnels.ms

        Ready to accept connections for tunnel: my-tunnel.euw
        """;

    private static readonly DevTunnelId _id = new("my-tunnel");
    private static readonly DevTunnelHostOptions _quiet = new()
    {
        RefreshInterval = Timeout.InfiniteTimeSpan,
    };

    [TestMethod]
    public async Task Host_Tunnel_IsReadyWithItsAddresses()
    {
        await using var cli = new FakeCli(HostUntilStoppedAsync);
        var lines = new List<DevTunnelOutputLine>();

        await using IDevTunnelHost host = await cli.CreateClient()
            .HostAsync(
                _id,
                _quiet with
                {
                    Output = lines.Add,
                },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreEqual(DevTunnelRelayState.Connected, host.Status.State);
        Assert.AreEqual(new DevTunnelId("my-tunnel", "euw"), host.Status.Tunnel);
        Assert.AreEqual(
            new DevTunnelHostedPort(
                5000,
                new Uri("https://abc-5000.euw.devtunnels.ms"),
                new Uri("https://abc-5000-inspect.euw.devtunnels.ms")
            ),
            host.Status.Ports.Single()
        );
        Assert.IsNull(host.Status.GetUri(1));
        Assert.AreEqual(Restored, lines[0].Text);
        Assert.AreSequenceEqual(["host my-tunnel"], cli.Commands);
    }

    [TestMethod]
    public async Task Host_Token_TravelsThroughStandardInput()
    {
        var input = new TaskCompletionSource<string>();
        await using var cli = new FakeCli(call =>
        {
            input.SetResult(call.Input);
            return HostUntilStoppedAsync(call);
        });

        await using IDevTunnelHost host = await cli.CreateClient()
            .HostAsync(
                _id,
                new DevTunnelHostOptions { AccessToken = "made-up" },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreEqual("made-up", await input.Task);
        Assert.AreSequenceEqual(["host my-tunnel --access-token -"], cli.Commands);
    }

    [TestMethod]
    public async Task Host_MissingTunnel_Throws()
    {
        await using var cli = new FakeCli(static async call =>
        {
            await call.PrintAsync("Welcome to dev tunnels!");
            await call.PrintErrorAsync("Tunnel not found: my-tunnel");
            await call.ExitAsync(2);
        });

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .HostAsync(_id, cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.NotFound, exception.Error);
        Assert.AreEqual("devtunnel host: Tunnel not found: my-tunnel", exception.Message);
    }

    [TestMethod]
    public async Task Host_NeverReady_IsEndedAfterTheTimeout()
    {
        var ended = new TaskCompletionSource();
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(Restored);
            bool wasAsked = await call.WaitForInterruptAsync();
            ended.SetResult();
            if (wasAsked)
            {
                await call.ExitAsync();
            }
        });

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .HostAsync(
                        _id,
                        _quiet with
                        {
                            ReadyTimeout = TimeSpan.FromSeconds(2),
                        },
                        cancellationToken: testContext.CancellationToken
                    )
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.TimedOut, exception.Error);
        await ended.Task;
    }

    [TestMethod]
    public async Task Host_LosesAndRegainsTheRelay_ReportsBothInOrder()
    {
        var lose = new TaskCompletionSource();
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(Ready);
            await lose.Task;
            await call.PrintAsync(Lost);
            await call.PrintAsync(Restored);
            await EndWhenAskedAsync(call);
        });
        await using IDevTunnelHost host = await cli.CreateClient()
            .HostAsync(_id, _quiet, cancellationToken: testContext.CancellationToken);
        var states = new StateRecorder<DevTunnelHostStatus>(host);

        lose.SetResult();

        await states.WaitForAsync(DevTunnelRelayState.Reconnecting);
        await states.WaitForAsync(DevTunnelRelayState.Connected);
        Assert.IsNull(host.Status.Reason);
    }

    [TestMethod]
    public async Task Host_AnotherHostConnects_IsTakenOver()
    {
        var take = new TaskCompletionSource();
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(Ready);
            await take.Task;
            await call.PrintAsync(
                "Connection to host tunnel relay closed. Another host for the tunnel has connected."
            );
            await EndWhenAskedAsync(call);
        });
        await using IDevTunnelHost host = await cli.CreateClient()
            .HostAsync(_id, _quiet, cancellationToken: testContext.CancellationToken);
        var states = new StateRecorder<DevTunnelHostStatus>(host);

        take.SetResult();
        await states.WaitForAsync(DevTunnelRelayState.TakenOver);

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                host.WaitForConnectedAsync(cancellationToken: testContext.CancellationToken)
        );
        Assert.AreEqual(DevTunnelError.TakenOver, exception.Error);
    }

    [TestMethod]
    public async Task Host_CliEnds_IsStoppedWithItsReason()
    {
        var end = new TaskCompletionSource();
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(Ready);
            await end.Task;
            await call.PrintErrorAsync("Something broke.");
            await call.ExitAsync(1);
        });
        await using IDevTunnelHost host = await cli.CreateClient()
            .HostAsync(_id, _quiet, cancellationToken: testContext.CancellationToken);

        end.SetResult();
        await host.Completion;

        Assert.AreEqual(DevTunnelRelayState.Stopped, host.Status.State);
        Assert.AreEqual("Something broke.", host.Status.Reason);
    }

    [TestMethod]
    public async Task Refresh_ServiceAnswers_FollowsPortsClientsAndTheHostItself()
    {
        var service = new FakeService();
        FakeTunnel tunnel = service.Add("my-tunnel");
        tunnel.HostConnections = 1;
        tunnel.Ports.Add(6000, new FakeTunnel { Id = "my-tunnel.euw", Port = 6000 });
        await using var cli = new FakeCli(call =>
            call.Arguments[0] is "host" ? HostUntilStoppedAsync(call) : service.AnswerAsync(call)
        );
        await using IDevTunnelHost host = await cli.CreateClient()
            .HostAsync(_id, _quiet, cancellationToken: testContext.CancellationToken);

        DevTunnelHostStatus found = await host.RefreshAsync(
            cancellationToken: testContext.CancellationToken
        );
        tunnel.HostConnections = 0;
        DevTunnelHostStatus lost = await host.RefreshAsync(
            cancellationToken: testContext.CancellationToken
        );
        tunnel.HostConnections = 1;
        DevTunnelHostStatus back = await host.RefreshAsync(
            cancellationToken: testContext.CancellationToken
        );

        Assert.AreEqual(1, found.HostConnections);
        Assert.AreEqual(new Uri("https://abc-6000.euw.devtunnels.ms"), found.GetUri(6000));
        Assert.AreEqual(DevTunnelRelayState.Reconnecting, lost.State);
        Assert.AreEqual(DevTunnelRelayState.Connected, back.State);
    }

    [TestMethod]
    public async Task Host_TunnelDeleted_StopsByItself()
    {
        var service = new FakeService();
        service.Add("my-tunnel").HostConnections = 1;
        await using var cli = new FakeCli(call =>
            call.Arguments[0] is "host" ? HostUntilStoppedAsync(call) : service.AnswerAsync(call)
        );
        DevTunnelsClient client = cli.CreateClient();
        await using IDevTunnelHost host = await client.HostAsync(
            _id,
            new DevTunnelHostOptions { RefreshInterval = TimeSpan.FromMilliseconds(100) },
            cancellationToken: testContext.CancellationToken
        );

        _ = await client.DeleteTunnelAsync(_id, cancellationToken: testContext.CancellationToken);
        await host.Completion;

        Assert.AreEqual("The tunnel 'my-tunnel.euw' no longer exists.", host.Status.Reason);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
    public async Task Stop_OnUnix_AsksTheCliToStop()
    {
        var asked = new TaskCompletionSource<bool>();
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(Ready);
            asked.SetResult(await call.WaitForInterruptAsync());
            await call.ExitAsync();
        });
        await using IDevTunnelHost host = await cli.CreateClient()
            .HostAsync(_id, _quiet, cancellationToken: testContext.CancellationToken);

        await host.StopAsync(testContext.CancellationToken);

        Assert.IsTrue(await asked.Task);
        Assert.AreEqual(DevTunnelRelayState.Stopped, host.Status.State);
        Assert.IsNull(host.Status.Reason);
    }

    [TestMethod]
    public async Task HostTemporary_CliCannotCleanUp_TunnelIsDeleted()
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        await using var cli = new FakeCli(async call =>
        {
            if (call.Arguments[0] is not "host")
            {
                await service.AnswerAsync(call);
                return;
            }

            await call.PrintAsync(Ready);
            _ = await call.WaitForInterruptAsync();
            await call.ExitAsync(1);
        });
        IDevTunnelHost host = await cli.CreateClient()
            .HostTemporaryAsync(
                [5000, 5001],
                new DevTunnelTemporarySettings { AllowAnonymous = true },
                _quiet,
                cancellationToken: testContext.CancellationToken
            );

        await host.DisposeAsync();

        Assert.IsEmpty(service.Tunnels);
        Assert.AreSequenceEqual(
            [
                "host --port-numbers 5000 --port-numbers 5001 --protocol auto --allow-anonymous",
                "delete my-tunnel.euw --force",
            ],
            cli.Commands
        );
    }

    private static async Task HostUntilStoppedAsync(FakeCall call)
    {
        await call.PrintAsync(Ready);
        await EndWhenAskedAsync(call);
    }

    private static async Task EndWhenAskedAsync(FakeCall call)
    {
        if (await call.WaitForInterruptAsync())
        {
            await call.ExitAsync();
        }
    }
}
