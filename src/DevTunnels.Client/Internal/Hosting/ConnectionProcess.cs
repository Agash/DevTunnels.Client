using System.Diagnostics;
using DevTunnels.Client.Hosting;
using Microsoft.Extensions.Logging;

namespace DevTunnels.Client.Internal.Hosting;

/// <summary>A running <c>devtunnel connect</c>.</summary>
internal sealed class ConnectionProcess(
    Process process,
    DevTunnelRelayOptions options,
    ILogger logger,
    TimeProvider time
)
    : RelayProcess<DevTunnelConnectionStatus>(
        process,
        new DevTunnelConnectionStatus(),
        options,
        logger,
        time
    ),
        IDevTunnelConnection
{
    // The CLI names both addresses of a port, then opens them, then says that it listens. A visitor before that ends
    // the port for good.
    private readonly List<PortForwarded> _announced = [];

    protected override string Command => "connect";

    protected override DevTunnelConnectionStatus With(
        DevTunnelConnectionStatus status,
        DevTunnelRelayState state,
        string? reason
    ) => status with { State = state, Reason = reason };

    protected override DevTunnelConnectionStatus Apply(
        DevTunnelConnectionStatus status,
        RelaySignal signal
    ) =>
        signal switch
        {
            RelayOpened when status.State is not DevTunnelRelayState.Starting => With(
                status,
                DevTunnelRelayState.Connected,
                reason: null
            ),
            RelayClosed closed => With(status, DevTunnelRelayState.Reconnecting, closed.Reason),

            PortForwarded forwarded => Announce(status, forwarded),
            PortListening listening => Open(status, listening.LocalPort),
            RelayOpened or HostReady or PortHosted or PortAddressed => status,
        };

    private DevTunnelConnectionStatus Announce(
        DevTunnelConnectionStatus status,
        PortForwarded forwarded
    )
    {
        _announced.Add(forwarded);
        return status;
    }

    /// <summary>Adds the addresses of a port. The first one is what makes the connection useful.</summary>
    private DevTunnelConnectionStatus Open(DevTunnelConnectionStatus status, int localPort)
    {
        DevTunnelForwardedPort[] opened =
        [
            .. _announced
                .Where(port => port.LocalEndPoint.Port == localPort)
                .Select(static port => new DevTunnelForwardedPort(
                    port.HostPort,
                    port.LocalEndPoint
                )),
        ];
        _ = _announced.RemoveAll(port => port.LocalEndPoint.Port == localPort);
        return opened.Length is 0
            ? status
            : status with
            {
                State = DevTunnelRelayState.Connected,
                Reason = null,
                Ports =
                [
                    .. status.Ports.Where(port =>
                        !Array.Exists(opened, other => other.HostPort == port.HostPort)
                    ),
                    .. opened,
                ],
            };
    }
}
