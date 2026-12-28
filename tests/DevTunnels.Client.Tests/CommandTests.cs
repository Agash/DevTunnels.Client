using DevTunnels.Client.DependencyInjection;
using DevTunnels.Client.Tests.Fakes;
using DevTunnels.Client.Tunnels;
using Microsoft.Extensions.DependencyInjection;

namespace DevTunnels.Client.Tests;

[TestClass]
public sealed class CommandTests(TestContext testContext)
{
    private static readonly DevTunnelId _id = new("my-tunnel");

    [TestMethod]
    [DataRow(1, "Verbindung verweigert (global.rel.tunnels.api.visualstudio.com:443)")]
    [DataRow(1, "Tunnel service error: Service Unavailable")]
    public async Task Query_ServiceNotReached_IsTriedAgain(int exitCode, string error)
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        service.Fail("show", exitCode, error);
        service.Fail("show", exitCode, error);
        await using var cli = new FakeCli(service.AnswerAsync);

        Assert.IsNotNull(
            await cli.CreateClient()
                .FindTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
        );
        Assert.HasCount(3, cli.Commands);
    }

    [TestMethod]
    public async Task Query_LoginExpired_IsNotTriedAgain()
    {
        var service = new FakeService();
        service.Fail("show", 3, "Login required.");
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .FindTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.LoginRequired, exception.Error);
        Assert.AreEqual(3, exception.ExitCode);
        Assert.HasCount(1, cli.Commands);
    }

    [TestMethod]
    public async Task CreateTunnel_ServiceNotReached_IsNotTriedAgain()
    {
        await using var cli = new FakeCli(static async call =>
        {
            await call.PrintErrorAsync("Connection reset (host:443)");
            await call.ExitAsync(1);
        });

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .CreateTunnelAsync(cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.Unreachable, exception.Error);
        Assert.HasCount(1, cli.Commands);
    }

    [TestMethod]
    public async Task Query_CliHangs_IsEndedAfterTheTimeout()
    {
        await using var cli = new FakeCli(static call => call.WaitForInterruptAsync());
        DevTunnelsClient client = cli.CreateClient(static options =>
        {
            options.CommandTimeout = TimeSpan.FromSeconds(1);
            options.MaxAttempts = 1;
        });

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                client.GetLimitAsync(cancellationToken: testContext.CancellationToken).AsTask()
        );

        Assert.AreEqual(DevTunnelError.TimedOut, exception.Error);
    }

    [TestMethod]
    public async Task Query_CallerCancels_Throws()
    {
        using var cancellation = new CancellationTokenSource();
        await using var cli = new FakeCli(async call =>
        {
            await cancellation.CancelAsync();
            _ = await call.WaitForInterruptAsync();
        });

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            cli.CreateClient().GetLimitAsync(cancellation.Token).AsTask()
        );
    }

    [TestMethod]
    public async Task Query_AnswerThatIsNoJson_IsUnexpected()
    {
        await using var cli = new FakeCli(static async call =>
        {
            await call.PrintAsync("Tunnel ID : my-tunnel.euw");
            await call.ExitAsync();
        });

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .FindTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.UnexpectedOutput, exception.Error);
    }

    [TestMethod]
    public async Task Execute_FailedCommand_ReturnsWhatItPrinted()
    {
        await using var cli = new FakeCli(static async call =>
        {
            await call.PrintAsync("größer");
            await call.PrintErrorAsync("no");
            await call.ExitAsync(1);
        });

        DevTunnelCommandResult result = await cli.CreateClient()
            .ExecuteAsync(["set", "x y"], cancellationToken: testContext.CancellationToken);

        Assert.AreSequenceEqual(["set x y"], cli.Commands);
        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual("größer", result.StandardOutput.Trim());
        Assert.AreEqual("no", result.StandardError.Trim());
    }

    [TestMethod]
    public async Task AddDevTunnelsClient_Options_ReachTheClient()
    {
        await using ServiceProvider services = new ServiceCollection()
            .AddDevTunnelsClient(static options => options.CliPath = "/nowhere/devtunnel")
            .BuildServiceProvider();

        IDevTunnelsClient client = services.GetRequiredService<IDevTunnelsClient>();

        Assert.AreSame(client, services.GetRequiredService<IDevTunnelsClient>());
        Assert.IsNull(await client.FindCliAsync(testContext.CancellationToken));
    }
}
