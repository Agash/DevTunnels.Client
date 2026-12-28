using System.Text.Json.Serialization;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Tunnels;

/// <summary>A tunnel in a list. <see cref="IDevTunnelsClient.FindTunnelAsync"/> has the rest.</summary>
public sealed record DevTunnelSummary
{
    /// <summary>Gets the ID, with its region.</summary>
    [JsonPropertyName("tunnelId")]
    public required DevTunnelId Id { get; init; }

    /// <summary>Gets the description.</summary>
    public string Description
    {
        get => field ?? "";
        init;
    }

    /// <summary>Gets the labels.</summary>
    public IReadOnlyList<string> Labels
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets how long the service keeps the tunnel after its last host connection.</summary>
    [JsonPropertyName("tunnelExpiration")]
    [JsonConverter(typeof(DurationConverter))]
    public TimeSpan? Expiration { get; init; }

    /// <summary>Gets how many hosts are connected.</summary>
    public int HostConnections { get; init; }

    /// <summary>Gets how many ports the tunnel has.</summary>
    public int PortCount { get; init; }
}
