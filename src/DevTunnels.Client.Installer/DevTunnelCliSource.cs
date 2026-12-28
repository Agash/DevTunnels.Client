namespace DevTunnels.Client.Installer;

/// <summary>Where the CLI comes from.</summary>
public enum DevTunnelCliSource
{
    /// <summary>WinGet, on Windows.</summary>
    WinGet,

    /// <summary>Homebrew, on macOS.</summary>
    Homebrew,

    /// <summary>Microsoft's install script, on Linux and on a Mac without Homebrew.</summary>
    InstallScript,
}
