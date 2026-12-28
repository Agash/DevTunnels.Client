using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Json;

/// <summary>A list, or a warning in its place when there is nothing to list.</summary>
internal sealed record TunnelListEnvelope(IReadOnlyList<DevTunnelSummary>? Tunnels = null);
