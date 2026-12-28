using System.Net.Http.Headers;
using DevTunnels.Client.Access;
using DevTunnels.Client.Account;
using DevTunnels.Client.Hosting;
using DevTunnels.Client.Ports;
using DevTunnels.Client.Tests.Fakes;
using DevTunnels.Client.Tests.Hosting;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests;

/// <summary>
/// Run against the real service with the login of the installed CLI, on tunnels of their own that they delete.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed class LiveTests(TestContext testContext)
{
    private const string Page = "Hello from the tunnel.";

    private static readonly DevTunnelsClient _client = new();

    private readonly DevTunnelId _name = new(
        $"live-test-{Random.Shared.GetHexString(8, lowercase: true)}"
    );

    private CancellationToken Ct => testContext.CancellationToken;

    [ClassInitialize]
    public static async Task CheckLoginAsync(TestContext context)
    {
        if (Environment.GetEnvironmentVariable("DEVTUNNELS_LIVE_TESTS") is not "1")
        {
            Assert.Inconclusive("Set DEVTUNNELS_LIVE_TESTS to 1 on a computer that is signed in.");
        }

        DevTunnelLogin login = await _client.GetLoginAsync(context.CancellationToken);
        Assert.IsTrue(login.IsLoggedIn);
    }

    [TestCleanup]
    public async Task DeleteTunnelAsync() =>
        _ = await _client.DeleteTunnelAsync(_name, CancellationToken.None);

    [TestMethod]
    public async Task Account_IsRead()
    {
        DevTunnelCliInfo? cli = await _client.FindCliAsync(Ct);
        DevTunnelLimit limit = await _client.GetLimitAsync(Ct);
        IReadOnlyList<DevTunnelRegion> regions = await _client.GetRegionsAsync(
            measureLatency: true,
            Ct
        );

        Assert.IsNotNull(cli);
        Assert.IsTrue(cli.IsSupported);
        Assert.IsNotNull(limit.Limit);
        Assert.Contains(static region => region.Latency is not null, regions);
    }

    [TestMethod]
    public async Task Tunnel_IsCreatedChangedAndDeleted()
    {
        DevTunnel created = await _client.EnsureTunnelAsync(
            _name,
            new DevTunnelSettings
            {
                Description = "größer \"quoted\"",
                Labels = ["live", "test"],
                Expiration = TimeSpan.FromHours(3),
                Access = [new AnonymousAccess()],
            },
            Ct
        );
        DevTunnel changed = await _client.EnsureTunnelAsync(
            created.Id,
            new DevTunnelSettings
            {
                Description = "",
                Labels = ["test"],
                Expiration = TimeSpan.FromDays(2),
                Access = [],
            },
            Ct
        );
        IReadOnlyList<DevTunnelSummary> listed = await _client.ListTunnelsAsync(
            new DevTunnelFilter { AllLabels = ["test"] },
            Ct
        );

        Assert.IsNotNull(created.Id.Region);
        Assert.AreEqual("größer \"quoted\"", created.Description);
        Assert.AreEquivalent(["live", "test"], created.Labels);
        Assert.AreEqual(DevTunnelScopes.Connect, created.Access.Single().Scopes);
        Assert.AreEqual(created.Id, changed.Id);
        Assert.IsTrue(string.IsNullOrEmpty(changed.Description));
        Assert.AreSequenceEqual(["test"], changed.Labels);
        Assert.IsNotNull(changed.Expiration);
        Assert.IsGreaterThan(TimeSpan.FromHours(40), changed.Expiration.Value);
        Assert.IsEmpty(changed.Access);
        Assert.Contains(tunnel => tunnel.Id == created.Id, listed);
        Assert.IsTrue(await _client.DeleteTunnelAsync(created.Id, Ct));
        Assert.IsNull(await _client.FindTunnelAsync(created.Id, Ct));
    }

    [TestMethod]
    public async Task Port_IsAddedChangedReplacedAndRemoved()
    {
        DevTunnel tunnel = await _client.EnsureTunnelAsync(_name, cancellationToken: Ct);
        DevTunnelPort added = await _client.EnsurePortAsync(
            tunnel.Id,
            5999,
            new DevTunnelPortSettings
            {
                Protocol = DevTunnelPortProtocol.Http,
                Description = "web",
                Labels = ["a"],
                Access = [new AnonymousAccess()],
            },
            Ct
        );
        DevTunnelPort changed = await _client.EnsurePortAsync(
            tunnel.Id,
            5999,
            new DevTunnelPortSettings { Description = "api", Labels = ["b"] },
            Ct
        );
        DevTunnelPort replaced = await _client.EnsurePortAsync(
            tunnel.Id,
            5999,
            new DevTunnelPortSettings { Protocol = DevTunnelPortProtocol.Https },
            Ct
        );

        Assert.AreEqual(DevTunnelPortProtocol.Http, added.Protocol);
        Assert.HasCount(1, added.Access);
        Assert.AreEqual("api", changed.Description);
        Assert.AreSequenceEqual(["b"], changed.Labels);
        Assert.AreEqual(DevTunnelPortProtocol.Https, replaced.Protocol);
        Assert.AreEqual("api", replaced.Description);
        Assert.HasCount(1, replaced.Access);
        Assert.IsTrue(await _client.DeletePortAsync(tunnel.Id, 5999, Ct));
        Assert.IsFalse(await _client.DeletePortAsync(tunnel.Id, 5999, Ct));
    }

    [TestMethod]
    public async Task Access_IsReconciled()
    {
        DevTunnel tunnel = await _client.EnsureTunnelAsync(_name, cancellationToken: Ct);
        _ = await _client.EnsurePortAsync(tunnel.Id, 5999, cancellationToken: Ct);
        _ = await _client.AddAccessAsync(
            tunnel.Id,
            new OrganizationAccess("github"),
            cancellationToken: Ct
        );
        DevTunnelAccessRule[] rules =
        [
            new AnonymousAccess
            {
                Scopes = DevTunnelScopes.Connect | DevTunnelScopes.Inspect,
                Expiration = TimeSpan.FromHours(2),
            },
            new OrganizationAccess("microsoft") { Deny = true },
        ];

        IReadOnlyList<DevTunnelAccessEntry> entries = await _client.SetAccessAsync(
            tunnel.Id,
            rules,
            cancellationToken: Ct
        );
        _ = await _client.AddAccessAsync(tunnel.Id, new AnonymousAccess { Deny = true }, 5999, Ct);
        IReadOnlyList<DevTunnelAccessEntry> port = await _client.SetAccessAsync(
            tunnel.Id,
            [],
            5999,
            Ct
        );

        Assert.HasCount(2, entries);
        DevTunnelAccessEntry anonymous = entries.Single(static entry =>
            entry.Type is DevTunnelAccessSubjectType.Anonymous
        );
        Assert.IsNotNull(anonymous.Expiration);
        Assert.AreEqual(DevTunnelScopes.Connect | DevTunnelScopes.Inspect, anonymous.Scopes);
        Assert.IsTrue(entries.Single(entry => entry != anonymous).IsDeny);
        Assert.HasCount(2, port);
        Assert.IsTrue(port.All(static entry => entry.IsInherited));
    }

    [TestMethod]
    public async Task HostedTunnel_IsReachedByAddressAndByConnection()
    {
        await using var server = new PageServer(Page);
        int number = server.Port;
        DevTunnel tunnel = await _client.EnsureTunnelAsync(
            _name,
            new DevTunnelSettings { Access = [new AnonymousAccess()] },
            Ct
        );
        _ = await _client.EnsurePortAsync(
            tunnel.Id,
            number,
            new DevTunnelPortSettings { Protocol = DevTunnelPortProtocol.Http },
            Ct
        );
        DevTunnelToken token = await _client.IssueTokenAsync(tunnel.Id, DevTunnelScopes.Host, Ct);
        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("LiveTests", "1.0"));

        await using IDevTunnelHost host = await _client.HostAsync(
            tunnel.Id,
            new DevTunnelHostOptions { AccessToken = token.Value },
            Ct
        );
        Assert.AreEqual(tunnel.Id, host.Status.Tunnel);
        Assert.AreEqual(Page, await http.GetStringAsync(host.Status.GetUri(number), Ct));

        await using IDevTunnelConnection connection = await _client.ConnectAsync(
            tunnel.Id,
            cancellationToken: Ct
        );
        string local = connection.Status.Ports[0].LocalEndPoint.ToString();
        Assert.AreEqual(Page, await http.GetStringAsync(new Uri($"http://{local}/"), Ct));
        DevTunnelHostStatus status = await host.RefreshAsync(Ct);
        Assert.AreEqual(DevTunnelRelayState.Connected, status.State);
        Assert.IsNotNull(status.HostConnections);
    }

    [TestMethod]
    public async Task DeletedTunnel_StopsItsHost()
    {
        DevTunnel tunnel = await _client.EnsureTunnelAsync(_name, cancellationToken: Ct);
        _ = await _client.EnsurePortAsync(tunnel.Id, 5999, cancellationToken: Ct);
        await using IDevTunnelHost host = await _client.HostAsync(
            tunnel.Id,
            new DevTunnelHostOptions { RefreshInterval = TimeSpan.FromSeconds(3) },
            Ct
        );

        _ = await _client.DeleteTunnelAsync(tunnel.Id, Ct);
        await host.Completion.WaitAsync(Ct);

        Assert.AreEqual(DevTunnelRelayState.Stopped, host.Status.State);
        testContext.WriteLine(host.Status.Reason ?? "");
    }

    [TestMethod]
    public async Task SecondHost_TakesTheTunnelOver()
    {
        DevTunnel tunnel = await _client.EnsureTunnelAsync(_name, cancellationToken: Ct);
        _ = await _client.EnsurePortAsync(tunnel.Id, 5999, cancellationToken: Ct);
        await using IDevTunnelHost first = await _client.HostAsync(
            tunnel.Id,
            cancellationToken: Ct
        );
        var states = new StateRecorder<DevTunnelHostStatus>(first);

        await using IDevTunnelHost second = await _client.HostAsync(
            tunnel.Id,
            cancellationToken: Ct
        );

        await states.WaitForAsync(DevTunnelRelayState.TakenOver);
        Assert.AreEqual(DevTunnelRelayState.Connected, second.Status.State);
    }

    [TestMethod]
    public async Task TemporaryTunnel_IsGoneAfterwards()
    {
        IDevTunnelHost host = await _client.HostTemporaryAsync([5998, 5999], cancellationToken: Ct);
        DevTunnelId? id = host.Status.Tunnel;
        Assert.IsNotNull(id);
        Assert.HasCount(2, host.Status.Ports);

        await host.DisposeAsync();

        Assert.IsNull(await _client.FindTunnelAsync(id, Ct));
    }
}
