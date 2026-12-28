namespace DevTunnels.Client.Hosting;

/// <summary>A hosted tunnel.</summary>
public interface IDevTunnelHost : IDevTunnelRelay<DevTunnelHostStatus>
{
    /// <summary>Asks the service about the tunnel now instead of at the next interval, after a port was added for instance.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The status afterwards.</returns>
    Task<DevTunnelHostStatus> RefreshAsync(CancellationToken cancellationToken = default);
}
