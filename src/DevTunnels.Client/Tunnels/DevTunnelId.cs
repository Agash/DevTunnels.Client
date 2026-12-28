using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace DevTunnels.Client.Tunnels;

/// <summary>Names a tunnel: <c>my-tunnel</c>, or <c>my-tunnel.euw</c> with the region it is in.</summary>
/// <remarks>
/// An account can have a tunnel of the same name in several regions. Without a region the service picks one, so keep
/// using the ID a call returns, which always has its region.
/// </remarks>
public sealed partial record DevTunnelId : IParsable<DevTunnelId>
{
    /// <summary>Initializes a new instance of the <see cref="DevTunnelId"/> class.</summary>
    /// <param name="name">3 to 49 lowercase letters, digits and hyphens, with a letter or digit at both ends.</param>
    /// <param name="region">The region, such as <c>euw</c>. <see cref="IDevTunnelsClient.GetRegionsAsync"/> lists them.</param>
    /// <exception cref="ArgumentException">The service does not accept such a name or region.</exception>
    public DevTunnelId(string name, string? region = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (!NamePattern.IsMatch(name))
        {
            throw new ArgumentException(
                $"'{name}' is not a tunnel name: use 3 to 49 lowercase letters, digits and hyphens, with a letter or digit at both ends.",
                nameof(name)
            );
        }

        if (region is not null && !RegionPattern.IsMatch(region))
        {
            throw new ArgumentException(
                $"'{region}' is not a region: use its code, such as euw.",
                nameof(region)
            );
        }

        Name = name;
        Region = region;
    }

    /// <summary>Gets the name.</summary>
    public string Name { get; }

    /// <summary>Gets the code of the region, or null when the service may choose.</summary>
    public string? Region { get; }

    [GeneratedRegex(
        "^[a-z0-9][a-z0-9-]{1,47}[a-z0-9]\\z",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex NamePattern { get; }

    [GeneratedRegex(
        "^[a-z0-9-]{1,30}\\z",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex RegionPattern { get; }

    /// <summary>Reads an ID such as <c>my-tunnel</c> or <c>my-tunnel.euw</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The ID.</returns>
    /// <exception cref="FormatException">The text is not a tunnel ID.</exception>
    public static DevTunnelId Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return TryParse(text, out DevTunnelId? id)
            ? id
            : throw new FormatException($"'{text}' is not a tunnel ID.");
    }

    /// <summary>Reads an ID such as <c>my-tunnel</c> or <c>my-tunnel.euw</c>.</summary>
    /// <param name="text">The text.</param>
    /// <param name="id">The ID.</param>
    /// <returns>Whether the text is a tunnel ID.</returns>
    public static bool TryParse(
        [NotNullWhen(true)] string? text,
        [MaybeNullWhen(false)] out DevTunnelId id
    )
    {
        string[] parts = text?.Split('.', 2) ?? [];
        bool isValid =
            parts is [string name, .. string[] rest]
            && NamePattern.IsMatch(name)
            && Array.TrueForAll(rest, RegionPattern.IsMatch);
        id = isValid ? new DevTunnelId(parts[0], parts.ElementAtOrDefault(1)) : null;
        return isValid;
    }

    /// <inheritdoc/>
    static DevTunnelId IParsable<DevTunnelId>.Parse(string s, IFormatProvider? provider) =>
        Parse(s);

    /// <inheritdoc/>
    static bool IParsable<DevTunnelId>.TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out DevTunnelId result
    ) => TryParse(s, out result);

    /// <summary>Writes the ID the way the CLI takes it.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => Region is null ? Name : $"{Name}.{Region}";
}
