using System.Text.Json.Serialization;
using DevTunnels.Client.Access;
using DevTunnels.Client.Internal.Json;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Ports;

/// <summary>A port of a tunnel as the service reports it.</summary>
public sealed record DevTunnelPort
{
    /// <summary>Gets the tunnel, with its region.</summary>
    [JsonPropertyName("tunnelId")]
    public required DevTunnelId Tunnel { get; init; }

    /// <summary>Gets the port number.</summary>
    [JsonPropertyName("portNumber")]
    public required int Number { get; init; }

    /// <summary>Gets what it speaks.</summary>
    [JsonConverter(typeof(LenientEnumConverter<DevTunnelPortProtocol>))]
    public DevTunnelPortProtocol Protocol { get; init; }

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

    /// <summary>Gets who may use the port besides the owner, entries of the tunnel included.</summary>
    [JsonPropertyName("accessControl")]
    public IReadOnlyList<DevTunnelAccessEntry> Access
    {
        get => field ?? [];
        init;
    }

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

    /// <summary>Gets how many clients are connected.</summary>
    public int ClientConnections { get; init; }
}
