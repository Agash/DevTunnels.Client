using System.Text.Json.Serialization;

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
    public long? Used { get; init; }

    /// <summary>Gets about how many bytes may be used.</summary>
    public long? Limit { get; init; }

    /// <summary>Gets when the count starts again, or null while nothing was used.</summary>
    [JsonPropertyName("resetsAfter")]
    public DateTimeOffset? ResetsAt { get; init; }
}
