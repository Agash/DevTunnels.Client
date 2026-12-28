namespace DevTunnels.Client.Account;

/// <summary>The ways to name a managed identity.</summary>
public enum ManagedIdentityIdKind
{
    /// <summary>By its client ID.</summary>
    ClientId,

    /// <summary>By its object ID.</summary>
    ObjectId,

    /// <summary>By its resource ID.</summary>
    ResourceId,
}
