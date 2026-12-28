using System.Runtime.InteropServices;

namespace DevTunnels.Client.Tunnels;

/// <summary>How fast a tunnel moves data, as rounded by the CLI.</summary>
/// <param name="BytesPerSecond">The current rate.</param>
/// <param name="Limit">The highest rate the service allows, in bytes per second.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct DevTunnelRate(long BytesPerSecond, long? Limit);
