namespace DevTunnels.Client.Account;

/// <summary>Whether the CLI can act for a user.</summary>
public enum DevTunnelLoginState
{
    /// <summary>Nobody is signed in.</summary>
    NotLoggedIn,

    /// <summary>Someone was signed in and has to sign in again.</summary>
    Expired,

    /// <summary>Someone is signed in.</summary>
    LoggedIn,
}
