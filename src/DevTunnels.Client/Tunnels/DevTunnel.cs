using System.Text.Json.Serialization;
using DevTunnels.Client.Access;
using DevTunnels.Client.Internal.Json;
using DevTunnels.Client.Ports;

namespace DevTunnels.Client.Tunnels;

/// <summary>A tunnel as the service reports it.</summary>
public sealed record DevTunnel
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

    /// <summary>Gets how many hosts are connected. More than one means a host was taken over.</summary>
    public int HostConnections { get; init; }

    /// <summary>Gets how many clients are connected.</summary>
    public int ClientConnections { get; init; }

    /// <summary>Gets how fast the host sends, and its limit.</summary>
    [JsonPropertyName("currentUploadRate")]
    [JsonConverter(typeof(RateConverter))]
    public DevTunnelRate? UploadRate { get; init; }

    /// <summary>Gets how fast the host receives, and its limit.</summary>
    [JsonPropertyName("currentDownloadRate")]
    [JsonConverter(typeof(RateConverter))]
    public DevTunnelRate? DownloadRate { get; init; }

    /// <summary>Gets about how many bytes were sent, once there was traffic.</summary>
    [JsonConverter(typeof(ByteSizeConverter))]
    public long? UploadTotal { get; init; }

    /// <summary>Gets about how many bytes were received, once there was traffic.</summary>
    [JsonConverter(typeof(ByteSizeConverter))]
    public long? DownloadTotal { get; init; }

    /// <summary>Gets the <c>Host</c> header sent to the local server, when it was changed.</summary>
    [JsonPropertyName("hostRequestHeader")]
    public string? HostHeader { get; init; }

    /// <summary>Gets the <c>Origin</c> header sent to the local server, when it was changed.</summary>
    [JsonPropertyName("originRequestHeader")]
    public string? OriginHeader { get; init; }

    /// <summary>Gets how long a web request may take, when it was changed. Zero means as long as it needs.</summary>
    [JsonPropertyName("requestTimeoutSeconds")]
    [JsonConverter(typeof(SecondsConverter))]
    public TimeSpan? RequestTimeout { get; init; }

    /// <summary>Gets the ports. <see cref="IDevTunnelsClient.FindPortAsync"/> has the settings of each.</summary>
    public IReadOnlyList<DevTunnelPortSummary> Ports
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets who may use the tunnel besides its owner.</summary>
    [JsonPropertyName("accessControl")]
    public IReadOnlyList<DevTunnelAccessEntry> Access
    {
        get => field ?? [];
        init;
    }
}
