namespace DevTunnels.Client;

/// <summary>How the client finds and runs the <c>devtunnel</c> CLI.</summary>
public sealed class DevTunnelsClientOptions
{
    /// <summary>
    /// Gets or sets the path of the CLI. When it is not set, the client takes the <c>DEVTUNNEL_CLI_PATH</c>
    /// environment variable, then the places the installers use, then the <c>PATH</c>.
    /// </summary>
    public string? CliPath { get; set; }

    /// <summary>Gets or sets the oldest version <see cref="DevTunnelCliInfo.IsSupported"/> accepts.</summary>
    public Version MinimumVersion { get; set; } = new(1, 0, 1435);

    /// <summary>
    /// Gets or sets how long one attempt of a command may take. Logins wait for the user and are not limited.
    /// </summary>
    public TimeSpan CommandTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Gets or sets how often a command is tried when the service cannot be reached.</summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>Gets or sets the wait between two attempts.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Gets environment variables set for the CLI on top of this process's own, such as <c>HTTPS_PROXY</c>. A null
    /// value removes a variable.
    /// </summary>
    public IDictionary<string, string?> Environment { get; } =
        new Dictionary<string, string?>(StringComparer.Ordinal);
}
