namespace DevTunnels.Client.Access;

/// <summary>What someone may do with a tunnel.</summary>
[Flags]
public enum DevTunnelScopes
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>Use its ports.</summary>
    Connect = 1,

    /// <summary>Watch its traffic on the inspection page.</summary>
    Inspect = 1 << 1,

    /// <summary>Host it.</summary>
    Host = 1 << 2,

    /// <summary>Add, change and remove its ports.</summary>
    ManagePorts = 1 << 3,

    /// <summary>Change and delete it.</summary>
    Manage = 1 << 4,

    /// <summary>Create it.</summary>
    Create = 1 << 5,
}
