using DevTunnels.Client.Access;

namespace DevTunnels.Client.Internal.Json;

internal sealed record AccessEnvelope(IReadOnlyList<DevTunnelAccessEntry> AccessControlEntries);
