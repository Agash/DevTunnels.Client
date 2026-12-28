namespace DevTunnels.Client.Installer;

/// <summary>The CLI after its installation.</summary>
/// <param name="Source">Where it came from.</param>
/// <param name="Path">
/// Where it is, or null when it is not in the usual place. A program that was already running does not find it through
/// its <c>PATH</c>.
/// </param>
public sealed record DevTunnelCliInstallation(DevTunnelCliSource Source, string? Path);
