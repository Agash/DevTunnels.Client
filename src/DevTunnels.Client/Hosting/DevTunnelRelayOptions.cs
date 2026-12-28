namespace DevTunnels.Client.Hosting;

/// <summary>How to run a host or connection.</summary>
public record DevTunnelRelayOptions
{
    /// <summary>
    /// Gets a token of <see cref="IDevTunnelsClient.IssueTokenAsync"/> to use instead of a login. It reaches the CLI
    /// through its standard input, where other programs cannot see it.
    /// </summary>
    public string? AccessToken { get; init; }

    /// <summary>Gets how long it may take to connect.</summary>
    public TimeSpan ReadyTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Gets what receives every line the CLI prints, from its first on.</summary>
    public Action<DevTunnelOutputLine>? Output { get; init; }

    /// <summary>Describes the options without showing the token.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => GetType().Name;
}
