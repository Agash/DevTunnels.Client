namespace DevTunnels.Client;

/// <summary>What a command run through <see cref="IDevTunnelsClient.ExecuteAsync"/> answered.</summary>
/// <param name="ExitCode">0 for success, 1 for an error, 2 when something was not found, 3 when a login is needed.</param>
/// <param name="StandardOutput">What it printed.</param>
/// <param name="StandardError">The errors it printed.</param>
public sealed record DevTunnelCommandResult(
    int ExitCode,
    string StandardOutput,
    string StandardError
);
