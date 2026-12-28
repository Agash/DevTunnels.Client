namespace DevTunnels.Client.Account;

/// <summary>A token of another identity provider, such as the one GitHub Actions gives a workflow.</summary>
/// <param name="token">The token.</param>
public sealed class FederatedToken(string token) : ServicePrincipalCredential
{
    /// <summary>Gets the token.</summary>
    public string Token { get; } = token;
}
