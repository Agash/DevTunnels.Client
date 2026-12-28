namespace DevTunnels.Client.Hosting;

/// <summary>Where a host or connection stands.</summary>
public enum DevTunnelRelayState
{
    /// <summary>It is connecting for the first time.</summary>
    Starting,

    /// <summary>It is connected.</summary>
    Connected,

    /// <summary>The connection was lost and the CLI is trying to get it back.</summary>
    Reconnecting,

    /// <summary>Another host has taken the tunnel. This one does not get it back by itself.</summary>
    TakenOver,

    /// <summary>The CLI has ended.</summary>
    Stopped,
}
