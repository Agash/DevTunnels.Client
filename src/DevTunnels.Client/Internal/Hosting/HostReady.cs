using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Hosting;

/// <summary>The host accepts connections.</summary>
/// <param name="Tunnel">The tunnel with its region.</param>
internal sealed record HostReady(DevTunnelId Tunnel) : RelaySignal;
