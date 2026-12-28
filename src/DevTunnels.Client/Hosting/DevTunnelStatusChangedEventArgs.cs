namespace DevTunnels.Client.Hosting;

/// <summary>A host or connection changed.</summary>
/// <typeparam name="TStatus">The kind of status.</typeparam>
/// <param name="previous">The status before.</param>
/// <param name="current">The status now.</param>
public sealed class DevTunnelStatusChangedEventArgs<TStatus>(TStatus previous, TStatus current)
    : EventArgs
    where TStatus : DevTunnelRelayStatus
{
    /// <summary>Gets the status before.</summary>
    public TStatus Previous { get; } = previous;

    /// <summary>Gets the status now.</summary>
    public TStatus Current { get; } = current;
}
