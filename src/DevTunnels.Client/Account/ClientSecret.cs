namespace DevTunnels.Client.Account;

/// <summary>A secret of the application.</summary>
/// <param name="secret">The secret.</param>
public sealed class ClientSecret(string secret) : ServicePrincipalCredential
{
    /// <summary>Gets the secret.</summary>
    public string Secret { get; } = secret;
}
