namespace DevTunnels.Client.Account;

/// <summary>Who keeps the account.</summary>
public enum DevTunnelAccountProvider
{
    /// <summary>One this version of the client does not know.</summary>
    Unknown,

    /// <summary>A personal, work or school account of Microsoft.</summary>
    Microsoft,

    /// <summary>GitHub.</summary>
    GitHub,
}
