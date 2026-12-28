using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Tests.Tunnels;

[TestClass]
public sealed class DevTunnelIdTests
{
    [TestMethod]
    [DataRow("abc", "abc", null)]
    [DataRow("my-tunnel.euw", "my-tunnel", "euw")]
    [DataRow("a1-b2-c3.uks1", "a1-b2-c3", "uks1")]
    public void Parse_TunnelId_GivesNameAndRegion(string text, string name, string? region)
    {
        var id = DevTunnelId.Parse(text);

        Assert.AreEqual(new DevTunnelId(name, region), id);
        Assert.AreEqual(text, id.ToString());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("ab")]
    [DataRow("My-Tunnel")]
    [DataRow("-tunnel")]
    [DataRow("tunnel-")]
    [DataRow("tunnel.")]
    [DataRow("tunnel.euw.x")]
    [DataRow("tunnel\n")]
    [DataRow("a2345678901234567890123456789012345678901234567890")]
    public void TryParse_OtherText_IsRefused(string text)
    {
        Assert.IsFalse(DevTunnelId.TryParse(text, out _));
        Assert.ThrowsExactly<FormatException>(() => DevTunnelId.Parse(text));
    }

    [TestMethod]
    public void Constructor_NameOfFiftyCharacters_IsRefused() =>
        Assert.ThrowsExactly<ArgumentException>(() => new DevTunnelId(new string('a', 50)));
}
