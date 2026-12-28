namespace DevTunnels.Client.Internal.Hosting;

/// <summary>The host forwards a port. Its addresses follow.</summary>
/// <param name="Number">The port.</param>
internal sealed record PortHosted(int Number) : RelaySignal;
