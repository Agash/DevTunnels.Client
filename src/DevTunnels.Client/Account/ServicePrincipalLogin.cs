namespace DevTunnels.Client.Account;

/// <summary>
/// An Entra application signs in without a user. The CLI takes a secret or password only as an argument, which other
/// programs of the same user can see while it runs.
/// </summary>
/// <param name="tenantId">The tenant.</param>
/// <param name="clientId">The application.</param>
/// <param name="credential">How the application proves who it is.</param>
public sealed class ServicePrincipalLogin(
    string tenantId,
    string clientId,
    ServicePrincipalCredential credential
) : DevTunnelLoginMethod
{
    /// <summary>Gets the tenant.</summary>
    public string TenantId { get; } = tenantId;

    /// <summary>Gets the application.</summary>
    public string ClientId { get; } = clientId;

    /// <summary>Gets how the application proves who it is.</summary>
    public ServicePrincipalCredential Credential { get; } = credential;
}
