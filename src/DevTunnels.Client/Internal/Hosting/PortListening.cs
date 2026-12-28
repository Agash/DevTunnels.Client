namespace DevTunnels.Client.Internal.Hosting;

/// <summary>The local addresses of a forwarded port take connections.</summary>
/// <param name="LocalPort">Their port on this computer.</param>
internal sealed record PortListening(int LocalPort) : RelaySignal;
