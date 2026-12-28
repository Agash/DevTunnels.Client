using DevTunnels.Client.Access;
using DevTunnels.Client.Ports;
using DevTunnels.Client.Tests.Fakes;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests.Ports;

[TestClass]
public sealed class PortManagementTests(TestContext testContext)
{
    private static readonly DevTunnelId _id = new("my-tunnel");

    [TestMethod]
    public async Task EnsurePort_MissingPort_IsAdded()
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnelPort port = await cli.CreateClient()
            .EnsurePortAsync(
                _id,
                5000,
                new DevTunnelPortSettings
                {
                    Protocol = DevTunnelPortProtocol.Http,
                    Description = "web",
                    Labels = ["a"],
                },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreEqual(5000, port.Number);
        Assert.AreEqual(DevTunnelPortProtocol.Http, port.Protocol);
        Assert.AreEqual("web", port.Description);
        Assert.AreSequenceEqual(["a"], port.Labels);
    }

    [TestMethod]
    public async Task EnsurePort_SameSettings_ChangesNothing()
    {
        FakeService service = ServiceWithPort();
        await using var cli = new FakeCli(service.AnswerAsync);

        _ = await cli.CreateClient()
            .EnsurePortAsync(
                _id,
                5000,
                new DevTunnelPortSettings { Protocol = DevTunnelPortProtocol.Http },
                cancellationToken: testContext.CancellationToken
            );

        Assert.IsEmpty(cli.Changes);
    }

    [TestMethod]
    public async Task EnsurePort_OtherDescription_UpdatesInPlace()
    {
        FakeService service = ServiceWithPort();
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnelPort port = await cli.CreateClient()
            .EnsurePortAsync(
                _id,
                5000,
                new DevTunnelPortSettings { Description = "" },
                cancellationToken: testContext.CancellationToken
            );

        Assert.AreEqual("", port.Description);
        Assert.AreSequenceEqual(
            ["port update my-tunnel.euw --port-number 5000 --description "],
            cli.Changes
        );
    }

    [TestMethod]
    public async Task EnsurePort_OtherProtocol_ReplacesThePortAndKeepsTheRest()
    {
        FakeService service = ServiceWithPort();
        await using var cli = new FakeCli(service.AnswerAsync);
        DevTunnelsClient client = cli.CreateClient();
        _ = await client.AddAccessAsync(
            _id,
            new OrganizationAccess("contoso"),
            5000,
            cancellationToken: testContext.CancellationToken
        );

        DevTunnelPort port = await client.EnsurePortAsync(
            _id,
            5000,
            new DevTunnelPortSettings { Protocol = DevTunnelPortProtocol.Https },
            cancellationToken: testContext.CancellationToken
        );

        Assert.AreEqual(DevTunnelPortProtocol.Https, port.Protocol);
        Assert.AreEqual("web", port.Description);
        Assert.AreSequenceEqual(["contoso"], port.Access.Single().Subjects);
    }

    [TestMethod]
    public async Task EnsurePort_FailedCreation_DoesNotDeleteAnything()
    {
        var service = new FakeService();
        _ = service.Add("my-tunnel");
        service.Fail("port create", 1, "Something else.");
        await using var cli = new FakeCli(service.AnswerAsync);

        DevTunnelsCliException exception = await Assert.ThrowsExactlyAsync<DevTunnelsCliException>(
            () =>
                cli.CreateClient()
                    .EnsurePortAsync(_id, 5000, cancellationToken: testContext.CancellationToken)
                    .AsTask()
        );

        Assert.AreEqual(DevTunnelError.Failed, exception.Error);
        Assert.AreSequenceEqual(["port create my-tunnel --port-number 5000"], cli.Changes);
    }

    [TestMethod]
    public async Task EnsurePort_ProtocolTheCliCannotForward_IsRefusedBeforeTheOldPortGoes()
    {
        FakeService service = ServiceWithPort();
        await using var cli = new FakeCli(service.AnswerAsync);

        _ = await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            cli.CreateClient()
                .EnsurePortAsync(
                    _id,
                    5000,
                    new DevTunnelPortSettings { Protocol = DevTunnelPortProtocol.Ssh },
                    cancellationToken: testContext.CancellationToken
                )
                .AsTask()
        );

        Assert.IsEmpty(cli.Changes);
    }

    [TestMethod]
    public async Task DeletePort_TwoTimes_SaysWhetherItWasThere()
    {
        FakeService service = ServiceWithPort();
        await using var cli = new FakeCli(service.AnswerAsync);
        DevTunnelsClient client = cli.CreateClient();

        Assert.IsTrue(
            await client.DeletePortAsync(
                _id,
                5000,
                cancellationToken: testContext.CancellationToken
            )
        );
        Assert.IsFalse(
            await client.DeletePortAsync(
                _id,
                5000,
                cancellationToken: testContext.CancellationToken
            )
        );
        Assert.IsNull(
            await client.FindPortAsync(_id, 5000, cancellationToken: testContext.CancellationToken)
        );
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(65536)]
    public async Task FindPort_NumberOutOfRange_IsRefused(int number)
    {
        await using var cli = new FakeCli(new FakeService().AnswerAsync);

        _ = await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            cli.CreateClient()
                .FindPortAsync(_id, number, cancellationToken: testContext.CancellationToken)
                .AsTask()
        );
    }

    private static FakeService ServiceWithPort()
    {
        var service = new FakeService();
        service
            .Add("my-tunnel")
            .Ports.Add(
                5000,
                new FakeTunnel
                {
                    Id = "my-tunnel.euw",
                    Port = 5000,
                    Protocol = "http",
                    Description = "web",
                }
            );
        return service;
    }
}
