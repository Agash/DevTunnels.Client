using DevTunnels.Client.Account;

namespace DevTunnels.Client.Internal.Json;

internal sealed record RegionListEnvelope(IReadOnlyList<DevTunnelRegion> Clusters);
