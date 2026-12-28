using System.Net;

namespace DevTunnels.Client.Internal.Hosting;

/// <summary>A port of the host gets an address on this computer. <see cref="PortListening"/> follows.</summary>
/// <param name="LocalEndPoint">Where.</param>
/// <param name="HostPort">The port at the host.</param>
internal sealed record PortForwarded(IPEndPoint LocalEndPoint, int HostPort) : RelaySignal;
