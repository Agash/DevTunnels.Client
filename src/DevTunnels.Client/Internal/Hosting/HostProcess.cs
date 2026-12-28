using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using DevTunnels.Client.Hosting;
using DevTunnels.Client.Internal.Commands;
using DevTunnels.Client.Tunnels;
using Microsoft.Extensions.Logging;

namespace DevTunnels.Client.Internal.Hosting;

/// <summary>
/// A running <c>devtunnel host</c>. Its output says at once what happens to the connection; the service is asked for
/// the rest: how many clients there are, ports added later, and a tunnel that was deleted, which the CLI does not notice.
/// </summary>
internal sealed partial class HostProcess(
    Process process,
    DevTunnelId? tunnel,
    DevTunnelHostOptions options,
    TunnelCommands tunnels,
    ILogger logger,
    TimeProvider time
)
    : RelayProcess<DevTunnelHostStatus>(
        process,
        new DevTunnelHostStatus { Tunnel = tunnel },
        options,
        logger,
        time
    ),
        IDevTunnelHost
{
    private readonly bool _isTemporary = tunnel is null;
    private readonly bool _canAsk =
        options.AccessToken is null && options.RefreshInterval != Timeout.InfiniteTimeSpan;
    private readonly CancellationTokenSource _refreshing = new();

    // Counts what the CLI said about the connection, so an answer of the service that is older does not undo it.
    private int _signals;

    // The service said there was no host, though the CLI has not noticed.
    private bool _isLostToService;
    private Task _refresh = Task.CompletedTask;

    protected override string Command => "host";

    /// <summary>Starts to ask the service now and then.</summary>
    public void KeepRefreshing()
    {
        if (_canAsk)
        {
            _refresh = RefreshRegularlyAsync(_refreshing.Token);
        }
    }

    public async Task<DevTunnelHostStatus> RefreshAsync(
        CancellationToken cancellationToken = default
    )
    {
        DevTunnelHostStatus status = Status;
        if (status is { State: DevTunnelRelayState.Stopped } or { Tunnel: null })
        {
            return status;
        }

        int signals = Volatile.Read(ref _signals);
        DevTunnel? answer = await tunnels
            .FindAsync(status.Tunnel, cancellationToken)
            .ConfigureAwait(false);
        if (answer is null)
        {
            await StopAsync($"The tunnel '{status.Tunnel}' no longer exists.", cancellationToken)
                .ConfigureAwait(false);
            return Status;
        }

        return Update(current => Apply(current, answer, isCurrent: signals == _signals));
    }

    public override async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        if (_isTemporary && !HasCleanedUp && Status.Tunnel is { } id)
        {
            try
            {
                _ = await tunnels.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
            }
            catch (DevTunnelsCliException exception)
            {
                LogLeftBehind(Logger, exception, id);
            }
        }
    }

    protected override async ValueTask DisposeCoreAsync()
    {
        await _refreshing.CancelAsync().ConfigureAwait(false);
        await base.DisposeCoreAsync().ConfigureAwait(false);
        await _refresh.ConfigureAwait(false);
        _refreshing.Dispose();
    }

    protected override DevTunnelHostStatus With(
        DevTunnelHostStatus status,
        DevTunnelRelayState state,
        string? reason
    ) => status with { State = state, Reason = reason };

    protected override DevTunnelHostStatus Apply(DevTunnelHostStatus status, RelaySignal signal)
    {
        _signals++;
        _isLostToService = false;
        return signal switch
        {
            // The first connection counts once the ports are known, which HostReady says.
            RelayOpened when status.State is not DevTunnelRelayState.Starting => status with
            {
                State = DevTunnelRelayState.Connected,
                Reason = null,
            },
            RelayClosed closed => status with
            {
                State = closed.IsTakenOver
                    ? DevTunnelRelayState.TakenOver
                    : DevTunnelRelayState.Reconnecting,
                Reason = closed.Reason,
            },
            HostReady ready => status with
            {
                State = DevTunnelRelayState.Connected,
                Reason = null,
                Tunnel = ready.Tunnel,
            },
            PortHosted hosted when status.Ports.All(port => port.Number != hosted.Number) =>
                status with
                {
                    Ports = [.. status.Ports, new DevTunnelHostedPort(hosted.Number)],
                },
            PortAddressed addressed when status.Ports is [.., var last] => status with
            {
                Ports = [.. status.Ports.SkipLast(1), WithAddress(last, addressed)],
            },
            RelayOpened or PortHosted or PortAddressed or PortForwarded or PortListening => status,
        };
    }

    // An older CLI prints the port both ways, "host:3000" and "host-3000". The second goes through every firewall.
    private static DevTunnelHostedPort WithAddress(
        DevTunnelHostedPort port,
        PortAddressed addressed
    )
    {
        Uri uri = addressed.Uris.FirstOrDefault(static uri => uri.IsDefaultPort)
            ?? addressed.Uris[0];
        return addressed.IsInspection ? port with { InspectUri = uri } : port with { Uri = uri };
    }

    [LoggerMessage(
        30,
        LogLevel.Warning,
        "The service did not answer about the hosted tunnel '{Tunnel}'. The host itself keeps running."
    )]
    private static partial void LogRefreshFailed(
        ILogger logger,
        Exception exception,
        DevTunnelId? tunnel
    );

    [LoggerMessage(
        31,
        LogLevel.Warning,
        "The temporary tunnel '{Tunnel}' could not be deleted. The service removes it when it expires."
    )]
    private static partial void LogLeftBehind(
        ILogger logger,
        Exception exception,
        DevTunnelId tunnel
    );

    private DevTunnelHostStatus Apply(DevTunnelHostStatus status, DevTunnel tunnel, bool isCurrent)
    {
        if (status.State is DevTunnelRelayState.Stopped)
        {
            return status;
        }

        DevTunnelHostStatus next = status with
        {
            HostConnections = tunnel.HostConnections,
            ClientConnections = tunnel.ClientConnections,
            Ports =
            [
                .. tunnel.Ports.Select(port =>
                {
                    DevTunnelHostedPort known = status.Ports.FirstOrDefault(known =>
                        known.Number == port.Number
                    ) ?? new DevTunnelHostedPort(port.Number);
                    return known with { Uri = known.Uri ?? port.Uri };
                }),
            ],
        };
        if (!isCurrent)
        {
            return next;
        }

        // The service counts a new host with a delay, so only a count that fell says something.
        if (
            status is { State: DevTunnelRelayState.Connected, HostConnections: > 0 }
            && tunnel.HostConnections is 0
        )
        {
            _isLostToService = true;
            return With(
                next,
                DevTunnelRelayState.Reconnecting,
                "The service no longer counts this host."
            );
        }

        if (_isLostToService && tunnel.HostConnections > 0)
        {
            _isLostToService = false;
            return With(next, DevTunnelRelayState.Connected, reason: null);
        }

        return next;
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Nobody awaits the loop until the host is disposed; the next round tries again."
    )]
    private async Task RefreshRegularlyAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(options.RefreshInterval, Time);
        try
        {
            do
            {
                try
                {
                    _ = await RefreshAsync(ct).ConfigureAwait(false);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogRefreshFailed(Logger, exception, Status.Tunnel);
                }
            } while (
                !Completion.IsCompleted
                && await timer.WaitForNextTickAsync(ct).ConfigureAwait(false)
            );
        }
        catch (OperationCanceledException)
        {
            // Deliberately not logged: the host is being disposed.
        }
    }
}
