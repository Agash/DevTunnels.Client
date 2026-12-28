namespace DevTunnels.Client.Hosting;

/// <summary>A running CLI that keeps a tunnel open. Disposing it stops it.</summary>
/// <typeparam name="TStatus">The kind of status.</typeparam>
public interface IDevTunnelRelay<TStatus> : IAsyncDisposable
    where TStatus : DevTunnelRelayStatus
{
    /// <summary>Raised after every change of <see cref="Status"/>, one at a time and in order.</summary>
    event EventHandler<DevTunnelStatusChangedEventArgs<TStatus>>? StatusChanged;

    /// <summary>Gets the latest status.</summary>
    TStatus Status { get; }

    /// <summary>Gets the ID of the CLI's process.</summary>
    int ProcessId { get; }

    /// <summary>Gets a task that completes when the CLI has ended, for whatever reason.</summary>
    Task Completion { get; }

    /// <summary>Waits until it is connected, at once if it is.</summary>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <returns>The status with the connection.</returns>
    /// <exception cref="DevTunnelsCliException">It has stopped or was taken over, so it will not connect again.</exception>
    Task<TStatus> WaitForConnectedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops the CLI. It gets a few seconds to say goodbye where the system can ask it to; cancelling ends it at
    /// once.
    /// </summary>
    /// <param name="cancellationToken">Ends the CLI at once.</param>
    /// <returns>A task that completes when it has ended.</returns>
    Task StopAsync(CancellationToken cancellationToken = default);
}
