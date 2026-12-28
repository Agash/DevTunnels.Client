using System.Net;
using DevTunnels.Client.Internal.Hosting;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests.Hosting;

[TestClass]
public sealed class RelayOutputTests
{
    [TestMethod]
    [DataRow(
        "Connection to host tunnel relay closed. Another host for the tunnel has connected.",
        true
    )]
    [DataRow("Connection to host tunnel relay closed. Connection lost.. Reconnecting.", false)]
    [DataRow("Connection to client tunnel relay closed. Connection lost.", false)]
    public void Read_LostConnection_SaysWhoHasTheTunnel(string line, bool isTakenOver) =>
        Assert.AreEqual(new RelayClosed(line, isTakenOver), RelayOutput.Read(line));

    [TestMethod]
    public void Read_OtherLines_GiveWhatTheySay()
    {
        Assert.AreEqual(
            new RelayOpened(),
            RelayOutput.Read("Connection to host tunnel relay restored.")
        );
        Assert.AreEqual(new PortHosted(5999), RelayOutput.Read("Hosting port: 5999"));
        Assert.AreEqual(
            new HostReady(new DevTunnelId("my-tunnel", "euw")),
            RelayOutput.Read("Ready to accept connections for tunnel: my-tunnel.euw")
        );
        Assert.AreEqual(
            new PortForwarded(new IPEndPoint(IPAddress.IPv6Loopback, 6000), 5999),
            RelayOutput.Read("SSH: Forwarding from [::1]:6000 to host port 5999.")
        );
        Assert.AreEqual(
            new PortListening(6000),
            RelayOutput.Read("SSH: PortForwardingService listening on 127.0.0.1:6000.")
        );
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Hosting port: 70000")]
    [DataRow("Connect via browser: http://abc-5999.euw.devtunnels.ms")]
    [DataRow("ClientSSH: SshServerSession:57733168 Disconnected.")]
    [DataRow("SSH: PortForwardingService also listening on ::1:5999.")]
    [DataRow("Warning: Tunnel does not have any ports!")]
    public void Read_LineWithoutMeaning_IsNull(string line) =>
        Assert.IsNull(RelayOutput.Read(line));
}
