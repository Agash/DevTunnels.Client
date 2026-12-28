using System.Diagnostics.CodeAnalysis;

namespace DevTunnels.Client.Hosting;

/// <summary>What is known about a connection at one moment.</summary>
public sealed record DevTunnelConnectionStatus : DevTunnelRelayStatus
{
    /// <summary>Gets the ports that can be reached on this computer.</summary>
    public IReadOnlyList<DevTunnelForwardedPort> Ports { get; init; } = [];

    /// <summary>Compares two statuses, the ports one by one.</summary>
    /// <param name="other">The other status.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals([NotNullWhen(true)] DevTunnelConnectionStatus? other) =>
        base.Equals(other) && Ports.SequenceEqual(other.Ports);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), Ports.Count);
}
