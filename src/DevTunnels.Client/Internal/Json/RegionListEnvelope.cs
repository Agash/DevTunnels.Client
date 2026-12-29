namespace DevTunnels.Client.Internal.Json;

internal sealed record RegionListEnvelope(IReadOnlyList<RegionAnswer> Clusters);
