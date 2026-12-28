namespace DevTunnels.Client.Internal.Json;

/// <summary>What was deleted, or a warning in its place when there was nothing to delete.</summary>
internal sealed record DeletedEnvelope(string? DeletedTunnel = null, string? DeletedPort = null);
