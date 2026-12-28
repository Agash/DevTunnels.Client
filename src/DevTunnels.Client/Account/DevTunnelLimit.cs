using System.Text.Json.Serialization;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Account;

/// <summary>What the account may use, and has used, until the count starts again.</summary>
public sealed record DevTunnelLimit
{
    /// <summary>Gets the name of the limit, such as <c>BandwidthPerUser</c>.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what is limited.</summary>
    public string? Description { get; init; }

    /// <summary>Gets about how many bytes were used.</summary>
    [JsonPropertyName("current")]
    [JsonConverter(typeof(ByteSizeConverter))]
    public long? Used { get; init; }

    /// <summary>Gets about how many bytes may be used.</summary>
    [JsonConverter(typeof(ByteSizeConverter))]
    public long? Limit { get; init; }

    /// <summary>Gets when the count starts again, or null while nothing was used.</summary>
    [JsonPropertyName("resetsAfter")]
    [JsonConverter(typeof(LocalTimeConverter))]
    public DateTimeOffset? ResetsAt { get; init; }
}
