using DevTunnels.Client.Access;
using DevTunnels.Client.Tests.Fakes;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests.Access;

[TestClass]
public sealed class AccessTests(TestContext testContext)
{
    private static readonly DevTunnelId _id = new("my-tunnel");

    [TestMethod]
    public async Task AddAccess_DenyingOrganization_PassesEverything()
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        await using var cli = new FakeCli(service.AnswerAsync);

        IReadOnlyList<DevTunnelAccessEntry> entries = await cli.CreateClient()
            .AddAccessAsync(
                _id,
                new OrganizationAccess("contoso")
                {
                    Deny = true,
                    Scopes = DevTunnelScopes.Connect | DevTunnelScopes.Inspect,
                    Expiration = TimeSpan.FromHours(1.5),
                },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreSequenceEqual(
            [
                "access create my-tunnel --org contoso --deny --scopes connect --scopes inspect --expiration 2h",
            ],
            cli.Changes
        );
        DevTunnelAccessEntry entry = entries.Single();
        Assert.IsTrue(entry.IsDeny);
        Assert.AreEqual(DevTunnelScopes.Connect | DevTunnelScopes.Inspect, entry.Scopes);
        Assert.AreEqual("github", entry.Provider);
        Assert.IsNotNull(entry.Expiration);
        Assert.AreEqual(2099, entry.Expiration.Value.Year);
    }

    [TestMethod]
    public async Task SetAccess_RulesThatApply_ChangesNothing()
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        await using var cli = new FakeCli(service.AnswerAsync);
        DevTunnelsClient client = cli.CreateClient();
        DevTunnelAccessRule[] rules = [new AnonymousAccess(), new OrganizationAccess("Contoso")];

        _ = await client.SetAccessAsync(
            _id,
            rules,
            cancellationToken: testContext.CancellationToken
        );
        int changes = cli.Changes.Count;
        IReadOnlyList<DevTunnelAccessEntry> entries = await client.SetAccessAsync(
            _id,
            rules,
            cancellationToken: testContext.CancellationToken
        );

        Assert.HasCount(2, entries);
        Assert.HasCount(changes, cli.Changes);
    }

    [TestMethod]
    public async Task SetAccess_OtherRules_ClosesBeforeItOpens()
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        await using var cli = new FakeCli(service.AnswerAsync);
        DevTunnelsClient client = cli.CreateClient();
        _ = await client.SetAccessAsync(
            _id,
            [new OrganizationAccess("kept"), new AnonymousAccess()],
            cancellationToken: testContext.CancellationToken
        );
        int changes = cli.Changes.Count;

        IReadOnlyList<DevTunnelAccessEntry> entries = await client.SetAccessAsync(
            _id,
            [
                new OrganizationAccess("new"),
                new OrganizationAccess("kept"),
                new OrganizationAccess("out") { Deny = true },
            ],
            cancellationToken: testContext.CancellationToken
        );

        Assert.AreSequenceEqual(
            [
                "access delete my-tunnel --index 1",
                "access create my-tunnel --org out --deny --scopes connect",
                "access create my-tunnel --org new --scopes connect",
            ],
            cli.Changes.Skip(changes)
        );
        Assert.AreSequenceEqual(
            ["kept", "out", "new"],
            entries.Select(static entry => entry.Subjects.Single())
        );
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SetAccess_ExpiringRule_StartsAnew(bool deny)
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        await using var cli = new FakeCli(service.AnswerAsync);
        DevTunnelsClient client = cli.CreateClient();
        DevTunnelAccessRule[] rules =
        [
            new AnonymousAccess { Deny = deny, Expiration = TimeSpan.FromHours(1) },
        ];

        _ = await client.SetAccessAsync(
            _id,
            rules,
            cancellationToken: testContext.CancellationToken
        );
        int changes = cli.Changes.Count;
        IReadOnlyList<DevTunnelAccessEntry> entries = await client.SetAccessAsync(
            _id,
            rules,
            cancellationToken: testContext.CancellationToken
        );

        Assert.HasCount(1, entries);
        Assert.HasCount(changes + 2, cli.Changes);
    }

    [TestMethod]
    public async Task SetAccess_PortWithInheritedEntries_RemovesOnlyItsOwn()
    {
        var service = new FakeService();
        FakeTunnel tunnel = service.Add("my-tunnel");
        tunnel.Ports.Add(5000, new FakeTunnel { Id = "my-tunnel.euw", Port = 5000 });
        await using var cli = new FakeCli(service.AnswerAsync);
        DevTunnelsClient client = cli.CreateClient();
        _ = await client.AddAccessAsync(
            _id,
            new AnonymousAccess(),
            cancellationToken: testContext.CancellationToken
        );
        _ = await client.AddAccessAsync(
            _id,
            new OrganizationAccess("contoso"),
            5000,
            cancellationToken: testContext.CancellationToken
        );

        IReadOnlyList<DevTunnelAccessEntry> entries = await client.SetAccessAsync(
            _id,
            [],
            5000,
            cancellationToken: testContext.CancellationToken
        );

        Assert.IsTrue(entries.Single().IsInherited);
        Assert.HasCount(1, tunnel.Access);
    }
}
