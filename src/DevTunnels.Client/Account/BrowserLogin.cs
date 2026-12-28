namespace DevTunnels.Client.Account;

/// <summary>The user signs in with their browser.</summary>
/// <param name="provider">Who keeps the account.</param>
public sealed class BrowserLogin(DevTunnelAccountProvider provider) : DevTunnelLoginMethod
{
    /// <summary>Gets who keeps the account.</summary>
    public DevTunnelAccountProvider Provider { get; } = provider;
}
