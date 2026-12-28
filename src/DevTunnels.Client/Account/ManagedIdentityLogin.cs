namespace DevTunnels.Client.Account;

/// <summary>An Azure resource signs in with its managed identity.</summary>
/// <param name="kind">What <paramref name="id"/> names.</param>
/// <param name="id">The ID of the identity.</param>
public sealed class ManagedIdentityLogin(ManagedIdentityIdKind kind, string id)
    : DevTunnelLoginMethod
{
    /// <summary>Gets what <see cref="Id"/> names.</summary>
    public ManagedIdentityIdKind Kind { get; } = kind;

    /// <summary>Gets the ID of the identity.</summary>
    public string Id { get; } = id;
}
