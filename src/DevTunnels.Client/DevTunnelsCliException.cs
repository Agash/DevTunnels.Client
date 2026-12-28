namespace DevTunnels.Client;

/// <summary>A <c>devtunnel</c> command failed. <see cref="Error"/> says why, the message carries the CLI's own text.</summary>
/// <param name="error">Why the command failed.</param>
/// <param name="message">What went wrong.</param>
/// <param name="exitCode">The code the CLI exited with.</param>
/// <param name="innerException">What caused it.</param>
public sealed class DevTunnelsCliException(
    DevTunnelError error,
    string message,
    int? exitCode = null,
    Exception? innerException = null
) : Exception(message, innerException)
{
    /// <summary>Initializes a new instance of the <see cref="DevTunnelsCliException"/> class.</summary>
    public DevTunnelsCliException()
        : this("The devtunnel command failed.") { }

    /// <summary>Initializes a new instance of the <see cref="DevTunnelsCliException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    public DevTunnelsCliException(string message)
        : this(DevTunnelError.Failed, message) { }

    /// <summary>Initializes a new instance of the <see cref="DevTunnelsCliException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">What caused it.</param>
    public DevTunnelsCliException(string message, Exception innerException)
        : this(DevTunnelError.Failed, message, innerException: innerException) { }

    /// <summary>Gets why the command failed.</summary>
    public DevTunnelError Error { get; } = error;

    /// <summary>Gets the code the CLI exited with, if it ran to its end.</summary>
    public int? ExitCode { get; } = exitCode;
}
