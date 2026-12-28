using DevTunnels.Client.Access;
using DevTunnels.Client.Tests.Fakes;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests.Tunnels;

[TestClass]
public sealed class TunnelManagementTests(TestContext testContext)
{
    private static readonly DevTunnelId _id = new("my-tunnel");

    [TestMethod]
    public async Task EnsureTunnel_MissingTunnel_IsCreatedWithItsSettings()
    {
        var service = new FakeService();
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnel tunnel = await cli.CreateClient()
            .EnsureTunnelAsync(
                _id,
                new DevTunnelSettings
                {
                    Description = "with \"quotes\" and spaces",
                    Labels = ["a", "b"],
                    Expiration = TimeSpan.FromHours(2),
                    Access = [new AnonymousAccess()],
                },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreEqual(new DevTunnelId("my-tunnel", "euw"), tunnel.Id);
        Assert.AreEqual("with \"quotes\" and spaces", tunnel.Description);
        Assert.AreSequenceEqual(["a", "b"], tunnel.Labels);
        Assert.AreEqual(TimeSpan.FromHours(2), tunnel.Expiration);
        Assert.AreEqual(new DevTunnelRate(0, 20 << 20), tunnel.UploadRate);
        Assert.AreEqual(DevTunnelAccessSubjectType.Anonymous, tunnel.Access.Single().Type);
    }

    [TestMethod]
    public async Task EnsureTunnel_TunnelWithTheseSettings_ChangesNothing()
    {
        var service = new FakeService();
        FakeTunnel existing = service.Add("my-tunnel");
        existing.Description = "mine";
        existing.Labels.AddRange(["b", "a"]);
        await using var cli = new FakeCli(service.AnswerAsync);

        _ = await cli.CreateClient()
            .EnsureTunnelAsync(
                _id,
                new DevTunnelSettings
                {
                    Description = "mine",
                    Labels = ["a", "b"],
                    Expiration = TimeSpan.FromDays(30),
                },
                cancellationToken: testContext.CancellationToken
            );

        Assert.IsEmpty(cli.Changes);
    }

    [TestMethod]
    public async Task EnsureTunnel_OtherSettings_ChangesOnlyWhatDiffers()
    {
        var service = new FakeService();
        FakeTunnel existing = service.Add("my-tunnel");
        existing.Description = "mine";
        existing.Labels.AddRange(["old", "kept"]);
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnel tunnel = await cli.CreateClient()
            .EnsureTunnelAsync(
                _id,
                new DevTunnelSettings { Labels = ["kept", "new"] },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreSequenceEqual(["kept", "new"], tunnel.Labels);
        Assert.AreEqual("mine", tunnel.Description);
        Assert.AreEqual(TimeSpan.FromDays(30), tunnel.Expiration);
        Assert.AreSequenceEqual(
            ["update my-tunnel.euw --add-labels new --remove-labels old"],
            cli.Changes
        );
    }

    [TestMethod]
    public async Task EnsureTunnel_CreatedMeanwhile_IsUpdated()
    {
        var service = new FakeService();
        service.Add("my-tunnel").Description = "theirs";
        service.Fail("show", 2, "Tunnel not found: my-tunnel");
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnel tunnel = await cli.CreateClient()
            .EnsureTunnelAsync(
                _id,
                new DevTunnelSettings { Description = "mine" },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreEqual("mine", tunnel.Description);
    }

    [TestMethod]
    public async Task EnsureTunnel_ExistsAndDoesNot_SaysToUseAnotherName()
    {
        var service = new FakeService();
        service.Fail(
            "create",
            1,
            "Tunnel service error: Conflict with existing entity. Retry tunnel operation."
        );
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .EnsureTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.Conflict, exception.Error);
        Assert.Contains("another name", exception.Message);
        Assert.HasCount(1, cli.Changes);
    }

    [TestMethod]
    public async Task EnsureTunnel_RefusedByTheService_IsNotTriedAsAnUpdate()
    {
        var service = new FakeService();
        service.Fail(
            "create",
            1,
            "Tunnel service error: One or more validation errors occurred. \nlabels: too long\nRequest ID: 1"
        );
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .EnsureTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.Rejected, exception.Error);
        Assert.AreEqual(
            "devtunnel create: Tunnel service error: One or more validation errors occurred. labels: too long",
            exception.Message
        );
        Assert.HasCount(1, cli.Changes);
    }

    [TestMethod]
    public async Task FindAndDeleteTunnel_MissingTunnel_SayItIsMissing()
    {
        await using var cli = new FakeCli(new FakeService().AnswerAsync);
        DevTunnelsClient client = cli.CreateClient();

        Assert.IsNull(
            await client.FindTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
        );
        Assert.IsFalse(
            await client.DeleteTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
        );
    }

    [TestMethod]
    public async Task DeleteTunnel_ExistingTunnel_IsGone()
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        await using var cli = new FakeCli(service.AnswerAsync);

        Assert.IsTrue(
            await cli.CreateClient()
                .DeleteTunnelAsync(_id, cancellationToken: testContext.CancellationToken)
        );
        Assert.IsEmpty(service.Tunnels);
    }

    [TestMethod]
    public async Task ListTunnels_Filter_RepeatsItsLabels()
    {
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(
                """
                You are using an older version of the devtunnel CLI.
                {
                  "tunnels": [
                    {
                      "tunnelId": "my-tunnel.euw",
                      "name": "",
                      "hostConnections": 1,
                      "labels": ["a"],
                      "portCount": 2,
                      "tunnelExpiration": "26.3 days",
                      "description": "mine"
                    }
                  ]
                }
                """
            );
            await call.ExitAsync();
        });

        IReadOnlyList<DevTunnelSummary> tunnels = await cli.CreateClient()
            .ListTunnelsAsync(
                new DevTunnelFilter { AnyLabel = ["a", "b"], Limit = 5 },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreSequenceEqual(["list --labels a --labels b --limit 5"], cli.Commands);
        DevTunnelSummary tunnel = tunnels.Single();
        Assert.AreEqual(2, tunnel.PortCount);
        Assert.AreEqual(TimeSpan.FromDays(26.3), tunnel.Expiration);
    }

    [TestMethod]
    public async Task ListTunnels_NoTunnels_IsEmpty()
    {
        await using var cli = new FakeCli(static async call =>
        {
            await call.PrintAsync("""{ "warning": "No tunnels found." }""");
            await call.ExitAsync();
        });

        Assert.IsEmpty(
            await cli.CreateClient()
                .ListTunnelsAsync(cancellationToken: testContext.CancellationToken)
        );
    }

    [TestMethod]
    public async Task IssueToken_SeveralScopes_RepeatsThemAndHidesTheToken()
    {
        await using var cli = new FakeCli(static async call =>
        {
            await call.PrintAsync(
                """
                {
                  "tunneldId": "my-tunnel.euw", "ports": [], "scope": "sconnect host", "lifeTime": "1.00:00:00",
                  "expiration": "2026-12-29 19:01:09 UTC", "token": "made-up"
                }
                """
            );
            await call.ExitAsync();
        });

        DevTunnelToken token = await cli.CreateClient()
            .IssueTokenAsync(
                _id,
                DevTunnelScopes.Connect | DevTunnelScopes.ManagePorts,
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreSequenceEqual(
            ["token my-tunnel --scopes connect --scopes manage:ports"],
            cli.Commands
        );
        Assert.AreEqual("made-up", token.Value);
        Assert.AreEqual(
            new DateTimeOffset(2026, 12, 29, 19, 1, 9, TimeSpan.Zero),
            token.Expiration
        );
        Assert.DoesNotContain("made-up", token.ToString());
    }
}
