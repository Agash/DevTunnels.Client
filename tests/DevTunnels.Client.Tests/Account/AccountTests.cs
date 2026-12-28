using System.Globalization;
using DevTunnels.Client.Account;
using DevTunnels.Client.Tests.Fakes;

namespace DevTunnels.Client.Tests.Account;

[TestClass]
public sealed class AccountTests(TestContext testContext)
{
    private const string LoggedIn =
        """{ "status": "Logged in", "provider": "github", "username": "someone", "objectId": "1" }""";

    private const string LoggedOut = """{ "status": "Not logged in" }""";

    [TestMethod]
    [DataRow("1.0.2214+1f0bfebb14", true)]
    [DataRow("1.0.1000+abc", false)]
    public async Task FindCli_InstalledCli_GivesItsVersion(string version, bool isSupported)
    {
        await using FakeCli cli = Answering(
            $"Tunnel CLI version: {version}\n\nTunnel service URI : x"
        );

        DevTunnelCliInfo? info = await cli.CreateClient()
            .FindCliAsync(cancellationToken: testContext.CancellationToken);

        Assert.IsNotNull(info);
        Assert.AreEqual(FakeCli.Path, info.Path);
        Assert.AreEqual(Version.Parse(version.Split('+')[0]), info.Version);
        Assert.AreEqual(isSupported, info.IsSupported);
    }

    [TestMethod]
    public async Task FindCli_NoCli_IsNull()
    {
        var client = new DevTunnelsClient(new() { CliPath = "/nowhere/devtunnel" });

        Assert.IsNull(await client.FindCliAsync(cancellationToken: testContext.CancellationToken));
        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                client.GetLoginAsync(cancellationToken: testContext.CancellationToken).AsTask()
        );
        Assert.AreEqual(DevTunnelError.CliMissing, exception.Error);
    }

    [TestMethod]
    [DataRow(LoggedIn, DevTunnelLoginState.LoggedIn, DevTunnelAccountProvider.GitHub)]
    [DataRow(LoggedOut, DevTunnelLoginState.NotLoggedIn, DevTunnelAccountProvider.Unknown)]
    [DataRow(
        """{ "status": "Login token expired", "provider": "microsoft" }""",
        DevTunnelLoginState.Expired,
        DevTunnelAccountProvider.Microsoft
    )]
    public async Task GetLogin_EveryState_IsRead(
        string answer,
        DevTunnelLoginState state,
        DevTunnelAccountProvider provider
    )
    {
        await using FakeCli cli = Answering(answer);

        DevTunnelLogin login = await cli.CreateClient()
            .GetLoginAsync(cancellationToken: testContext.CancellationToken);

        Assert.AreEqual(state, login.State);
        Assert.AreEqual(state is DevTunnelLoginState.LoggedIn, login.IsLoggedIn);
        Assert.AreEqual(provider, login.Provider);
    }

    [TestMethod]
    [DataRow(
        "Browse to https://github.com/login/device and enter the code: ABCD-1234",
        "ABCD-1234"
    )]
    [DataRow(
        "To sign in, use a web browser to open the page https://login.microsoft.com/device and enter the code ABCDEFGHI to authenticate.",
        "ABCDEFGHI"
    )]
    public async Task Login_DeviceCode_ShowsTheCode(string line, string code)
    {
        await using var cli = new FakeCli(async call =>
        {
            await call.PrintAsync(call.Arguments[1] is "login" ? line : LoggedIn);
            await call.ExitAsync();
        });
        var codes = new List<DevTunnelDeviceCode>();

        DevTunnelLogin login = await cli.CreateClient()
            .LoginAsync(
                new DeviceCodeLogin(DevTunnelAccountProvider.GitHub, codes.Add),
                cancellationToken: testContext.CancellationToken
            );

        Assert.IsTrue(login.IsLoggedIn);
        Assert.AreEqual(code, codes.Single().Code);
        Assert.AreEqual("/device", codes.Single().Page.AbsolutePath[^7..]);
        Assert.Contains("user login --github --use-device-code-auth", cli.Commands);
    }

    [TestMethod]
    public async Task Login_ServicePrincipalRefused_SaysWhyWithoutTheSecret()
    {
        await using var cli = new FakeCli(static async call =>
        {
            if (call.Arguments[1] is "login")
            {
                await call.PrintErrorAsync("The tenant is unknown.");
                await call.ExitAsync(1);
                return;
            }

            await call.PrintAsync(LoggedOut);
            await call.ExitAsync();
        });

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .LoginAsync(
                        new ServicePrincipalLogin("tenant", "app", new ClientSecret("made-up")),
                        cancellationToken: testContext.CancellationToken
                    )
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.LoginRequired, exception.Error);
        Assert.AreEqual("The login was not completed: The tenant is unknown.", exception.Message);
        Assert.Contains(
            "user login --sp-tenant-id tenant --sp-client-id app --sp-secret made-up",
            cli.Commands
        );
    }

    [TestMethod]
    public async Task EnsureLoggedIn_SomeoneSignedIn_DoesNotAsk()
    {
        await using FakeCli cli = Answering(LoggedIn);

        _ = await cli.CreateClient()
            .EnsureLoggedInAsync(
                new ManagedIdentityLogin(ManagedIdentityIdKind.ClientId, "made-up"),
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreSequenceEqual(["user show"], cli.Commands);
    }

    [TestMethod]
    [DataRow("30.00:00:00", null)]
    [DataRow("2027-01-28 8:02 PM", "2027-01-28T20:02")]
    public async Task GetLimit_Answer_IsRead(string resetsAfter, string? localTime)
    {
        await using FakeCli cli = Answering(
            $$"""
            {
              "userName": "someone", "provider": "GitHub", "name": "BandwidthPerUser", "current": "1.5 MB (0%)",
              "limit": "5.0 GB", "resetsAfter": "{{resetsAfter}}", "description": "User Bandwidth Consumption"
            }
            """
        );

        DevTunnelLimit limit = await cli.CreateClient()
            .GetLimitAsync(cancellationToken: testContext.CancellationToken);

        Assert.AreEqual(3L << 19, limit.Used);
        Assert.AreEqual(5L << 30, limit.Limit);
        DateTimeOffset? expected = localTime is null
            ? null
            : DateTimeOffset.Parse(localTime, CultureInfo.InvariantCulture);
        Assert.AreEqual(expected, limit.ResetsAt);
    }

    [TestMethod]
    public async Task GetRegions_WithLatency_AsksForIt()
    {
        await using FakeCli cli = Answering(
            """
            {
              "clusters": [
                { "clusterId": "euw", "azureLocation": "WestEurope", "uri": "https://euw.example/", "ping": 21 },
                { "clusterId": "asse", "azureLocation": "SouthEastAsia", "uri": "https://asse.example/", "ping": 0 }
              ]
            }
            """
        );

        IReadOnlyList<DevTunnelRegion> regions = await cli.CreateClient()
            .GetRegionsAsync(
                measureLatency: true,
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreSequenceEqual(["clusters --ping"], cli.Commands);
        Assert.AreEqual(TimeSpan.FromMilliseconds(21), regions[0].Latency);
        Assert.IsNull(regions[1].Latency);
    }

    private static FakeCli Answering(string text) =>
        new(async call =>
        {
            await call.PrintAsync(text);
            await call.ExitAsync();
        });
}
