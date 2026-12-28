namespace DevTunnels.Client.Internal.Hosting;

/// <summary>The public addresses of the port named last.</summary>
/// <param name="Uris">The addresses, all of them the same port.</param>
/// <param name="IsInspection">Whether they show the traffic instead of the server.</param>
internal sealed record PortAddressed(IReadOnlyList<Uri> Uris, bool IsInspection) : RelaySignal;
