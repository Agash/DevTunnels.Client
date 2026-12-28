using System.Diagnostics.CodeAnalysis;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Hosting;

/// <summary>What is known about a host at one moment.</summary>
public sealed record DevTunnelHostStatus : DevTunnelRelayStatus
{
    /// <summary>Gets the tunnel, with its region once it is hosted.</summary>
    public DevTunnelId? Tunnel { get; init; }

    /// <summary>Gets the ports it forwards.</summary>
    public IReadOnlyList<DevTunnelHostedPort> Ports { get; init; } = [];

    /// <summary>Gets how many hosts the service counts, once it was asked.</summary>
    public int? HostConnections { get; init; }

    /// <summary>Gets how many clients the service counts, once it was asked.</summary>
    public int? ClientConnections { get; init; }

    /// <summary>Gets the public address of a port.</summary>
    /// <param name="portNumber">The port of the local server.</param>
    /// <returns>The address, or null when the port is not forwarded.</returns>
    public Uri? GetUri(int portNumber) =>
        Ports.FirstOrDefault(port => port.Number == portNumber)?.Uri;

    /// <summary>Compares two statuses, the ports one by one.</summary>
    /// <param name="other">The other status.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals([NotNullWhen(true)] DevTunnelHostStatus? other) =>
        base.Equals(other)
        && Tunnel == other.Tunnel
        && HostConnections == other.HostConnections
        && ClientConnections == other.ClientConnections
        && Ports.SequenceEqual(other.Ports);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(
            base.GetHashCode(),
            Tunnel,
            HostConnections,
            ClientConnections,
            Ports.Count
        );
}
