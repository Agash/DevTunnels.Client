namespace DevTunnels.Client;

/// <summary>Why a <c>devtunnel</c> command did not do what it was asked.</summary>
public enum DevTunnelError
{
    /// <summary>A failure the CLI describes only in its text.</summary>
    Failed,

    /// <summary>The CLI is not installed, or could not be started.</summary>
    CliMissing,

    /// <summary>Nobody is signed in, the sign-in has expired, or the account may not do this.</summary>
    LoginRequired,

    /// <summary>The tunnel or port does not exist.</summary>
    NotFound,

    /// <summary>The service says the tunnel or port exists already.</summary>
    Conflict,

    /// <summary>The CLI or the service refused the values it was given.</summary>
    Rejected,

    /// <summary>The service could not be reached or failed on its side. The client has already tried again.</summary>
    Unreachable,

    /// <summary>The CLI did not finish in time.</summary>
    TimedOut,

    /// <summary>The CLI answered with something this version of the client cannot read.</summary>
    UnexpectedOutput,

    /// <summary>Another host has taken over the tunnel.</summary>
    TakenOver,
}
