using System.Globalization;

namespace DevTunnels.Client.Installer;

/// <summary>The CLI could not be installed or removed.</summary>
public sealed class DevTunnelCliInstallException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="DevTunnelCliInstallException"/> class.</summary>
    public DevTunnelCliInstallException()
        : this("The devtunnel CLI could not be installed.") { }

    /// <summary>Initializes a new instance of the <see cref="DevTunnelCliInstallException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    public DevTunnelCliInstallException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="DevTunnelCliInstallException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">What caused it.</param>
    public DevTunnelCliInstallException(string message, Exception innerException)
        : base(message, innerException) { }

    /// <summary>Initializes a new instance of the <see cref="DevTunnelCliInstallException"/> class for an installer that failed.</summary>
    /// <param name="source">The installer.</param>
    /// <param name="exitCode">The code it exited with.</param>
    /// <param name="output">What it printed.</param>
    public DevTunnelCliInstallException(DevTunnelCliSource source, int exitCode, string output)
        : base(
            string.Create(
                    CultureInfo.InvariantCulture,
                    $"{source} ended with exit code {exitCode}. {output}"
                )
                .TrimEnd()
        )
    {
        Source = source;
        ExitCode = exitCode;
        Output = output;
    }

    /// <summary>Gets the installer, or null when there was none to use.</summary>
    public new DevTunnelCliSource? Source { get; }

    /// <summary>Gets the code the installer exited with.</summary>
    public int? ExitCode { get; }

    /// <summary>Gets what the installer printed.</summary>
    public string? Output { get; }
}
