namespace DevTunnels.Client.Ports;

/// <summary>What a port speaks.</summary>
public enum DevTunnelPortProtocol
{
    /// <summary>A protocol this version of the client does not know.</summary>
    Unknown,

    /// <summary>The service finds out by itself whether it is HTTP or HTTPS.</summary>
    Auto,

    /// <summary>HTTP.</summary>
    Http,

    /// <summary>HTTPS.</summary>
    Https,

    /// <summary>TCP, on ports other tools have created.</summary>
    Tcp,

    /// <summary>UDP, on ports other tools have created.</summary>
    Udp,

    /// <summary>SSH, on ports other tools have created.</summary>
    Ssh,

    /// <summary>Remote desktop, on ports other tools have created.</summary>
    Rdp,
}
