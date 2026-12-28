namespace DevTunnels.Client.Access;

/// <summary>
/// Lets someone use a tunnel or port, or keeps them out. The service allows <see cref="AnonymousAccess"/>,
/// <see cref="OrganizationAccess"/> and <see cref="TenantAccess"/>.
/// </summary>
public closed record DevTunnelAccessRule
{
    /// <summary>Gets what it allows or denies.</summary>
    public DevTunnelScopes Scopes { get; init; } = DevTunnelScopes.Connect;

    /// <summary>Gets a value indicating whether it denies instead of allowing.</summary>
    public bool Deny { get; init; }

    /// <summary>Gets how long it applies, in whole hours from one hour to 30 days, or null for always.</summary>
    public TimeSpan? Expiration { get; init; }
}
