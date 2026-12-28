using System.Text.Json.Serialization;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Access;

/// <summary>Someone who may, or may not, use a tunnel or port.</summary>
public sealed record DevTunnelAccessEntry
{
    /// <summary>Gets whom it is about.</summary>
    [JsonConverter(typeof(LenientEnumConverter<DevTunnelAccessSubjectType>))]
    public DevTunnelAccessSubjectType Type { get; init; }

    /// <summary>Gets who knows the subjects, such as <c>github</c> or <c>microsoft</c>.</summary>
    public string? Provider { get; init; }

    /// <summary>Gets the names or IDs, such as those of organizations.</summary>
    public IReadOnlyList<string> Subjects
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets what it allows or denies.</summary>
    [JsonConverter(typeof(ScopesConverter))]
    public DevTunnelScopes Scopes { get; init; }

    /// <summary>Gets a value indicating whether it denies instead of allowing.</summary>
    public bool IsDeny { get; init; }

    /// <summary>Gets a value indicating whether a port takes it over from its tunnel.</summary>
    public bool IsInherited { get; init; }

    /// <summary>Gets when it ends, or null when it does not.</summary>
    public DateTimeOffset? Expiration { get; init; }
}
