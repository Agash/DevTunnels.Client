namespace DevTunnels.Client.Installer;

/// <summary>Installs, updates and removes the <c>devtunnel</c> CLI for the current user.</summary>
public interface IDevTunnelCliInstaller
{
    /// <summary>Finds out what this computer can install the CLI with.</summary>
    /// <returns>The source, or null when neither WinGet nor Homebrew nor <c>curl</c> nor <c>wget</c> is there.</returns>
    DevTunnelCliSource? FindSource();

    /// <summary>
    /// Installs the latest version, or updates to it. The CLI comes with Microsoft's licence terms and privacy
    /// statement, which the user accepts by using it.
    /// </summary>
    /// <param name="cancellationToken">Ends the installer.</param>
    /// <returns>The installed CLI.</returns>
    /// <exception cref="DevTunnelCliInstallException">There is no installer, or it failed.</exception>
    Task<DevTunnelCliInstallation> InstallAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes the CLI. One that is not there counts as removed.</summary>
    /// <param name="cancellationToken">Ends the removal.</param>
    /// <returns>A task that completes when it is gone.</returns>
    /// <exception cref="DevTunnelCliInstallException">There is no installer, or it failed.</exception>
    Task UninstallAsync(CancellationToken cancellationToken = default);
}
