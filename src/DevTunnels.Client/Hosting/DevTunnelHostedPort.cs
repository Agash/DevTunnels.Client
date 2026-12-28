namespace DevTunnels.Client.Hosting;

/// <summary>A port a host forwards.</summary>
/// <param name="Number">The port of the local server.</param>
/// <param name="Uri">Its public address.</param>
/// <param name="InspectUri">The page that shows its traffic.</param>
public sealed record DevTunnelHostedPort(int Number, Uri? Uri = null, Uri? InspectUri = null);
