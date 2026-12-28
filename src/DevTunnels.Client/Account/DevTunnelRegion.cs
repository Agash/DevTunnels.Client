using System.Text.Json.Serialization;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Account;

/// <summary>A region the service runs in.</summary>
public sealed record DevTunnelRegion
{
    /// <summary>Gets its code, which is the region of a <see cref="Tunnels.DevTunnelId"/>.</summary>
    [JsonPropertyName("clusterId")]
    public required string Code { get; init; }

    /// <summary>Gets where it is, by its Azure name.</summary>
    public string? AzureLocation { get; init; }

    /// <summary>Gets the address of the service there.</summary>
    public Uri? Uri { get; init; }

    /// <summary>Gets the time a ping took, when it was measured.</summary>
    [JsonPropertyName("ping")]
    [JsonConverter(typeof(LatencyConverter))]
    public TimeSpan? Latency { get; init; }
}
