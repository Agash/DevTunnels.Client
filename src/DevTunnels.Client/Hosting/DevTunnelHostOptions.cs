namespace DevTunnels.Client.Hosting;

/// <summary>How to host a tunnel.</summary>
public sealed record DevTunnelHostOptions : DevTunnelRelayOptions
{
    /// <summary>
    /// Gets how often the service is asked for the connected clients and changed ports, or
    /// <see cref="Timeout.InfiniteTimeSpan"/> for never. A host that uses an access token does not ask.
    /// </summary>
    public TimeSpan RefreshInterval { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Describes the options without showing the token.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => base.ToString();
}
