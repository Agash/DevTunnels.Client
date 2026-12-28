namespace DevTunnels.Client.Internal.Hosting;

/// <summary>The CLI lost the service.</summary>
/// <param name="Reason">Its explanation.</param>
/// <param name="IsTakenOver">Whether another host has the tunnel now, which ends the attempts to get it back.</param>
internal sealed record RelayClosed(string Reason, bool IsTakenOver) : RelaySignal;
