namespace DevTunnels.Client.Installer;

/// <summary>How the CLI is installed.</summary>
public sealed class DevTunnelCliInstallerOptions
{
    /// <summary>Gets or sets how long an installation or removal may take.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);
}
