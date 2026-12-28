namespace DevTunnels.Client.Access;

/// <summary>Whom an access entry is about.</summary>
public enum DevTunnelAccessSubjectType
{
    /// <summary>A kind this version of the client does not know.</summary>
    Unknown,

    /// <summary>Everyone, without a login.</summary>
    Anonymous,

    /// <summary>Single users.</summary>
    Users,

    /// <summary>Groups or teams.</summary>
    Groups,

    /// <summary>Members of GitHub organizations or Entra tenants.</summary>
    Organizations,

    /// <summary>People with access to a repository.</summary>
    Repositories,

    /// <summary>Holders of SSH keys.</summary>
    PublicKeys,

    /// <summary>Ranges of IP addresses.</summary>
    IPAddressRanges,
}
