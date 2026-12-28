using System.Net;

namespace DevTunnels.Client.Hosting;

/// <summary>A port of a tunnel that can be reached on this computer.</summary>
/// <param name="HostPort">The port at the host.</param>
/// <param name="LocalEndPoint">Where it can be reached here. The number differs when the port was taken.</param>
public sealed record DevTunnelForwardedPort(int HostPort, IPEndPoint LocalEndPoint);
