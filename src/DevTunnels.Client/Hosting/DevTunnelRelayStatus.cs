namespace DevTunnels.Client.Hosting;

/// <summary>What is known about a host or connection at one moment.</summary>
public closed record DevTunnelRelayStatus
{
    /// <summary>Gets where it stands.</summary>
    public DevTunnelRelayState State { get; init; }

    /// <summary>Gets why it is not connected, in the CLI's words.</summary>
    public string? Reason { get; init; }
}
