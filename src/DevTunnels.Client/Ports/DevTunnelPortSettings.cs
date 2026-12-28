using DevTunnels.Client.Access;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Ports;

/// <summary>The settings of a port. What is null stays as it is, or as the service has it by default.</summary>
public sealed record DevTunnelPortSettings
{
    /// <summary>
    /// Gets what the local server speaks: <see cref="DevTunnelPortProtocol.Auto"/>,
    /// <see cref="DevTunnelPortProtocol.Http"/> or <see cref="DevTunnelPortProtocol.Https"/>.
    /// </summary>
    public DevTunnelPortProtocol? Protocol { get; init; }

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the labels. Labels the port has besides these are removed.</summary>
    public IReadOnlyList<string>? Labels { get; init; }

    /// <summary>
    /// Gets who may use the port, besides the owner and those the tunnel lets in. Other entries of the port itself
    /// are removed.
    /// </summary>
    public IReadOnlyList<DevTunnelAccessRule>? Access { get; init; }

    /// <summary>
    /// Gets the <c>Host</c> header sent to the local server. <see cref="DevTunnelSettings.UnchangedHeader"/> keeps
    /// the visitor's.
    /// </summary>
    public string? HostHeader { get; init; }

    /// <summary>
    /// Gets the <c>Origin</c> header sent to the local server. <see cref="DevTunnelSettings.UnchangedHeader"/> keeps
    /// the visitor's.
    /// </summary>
    public string? OriginHeader { get; init; }

    /// <summary>Gets how long a web request may take, in whole seconds. Zero lets it take as long as it needs.</summary>
    public TimeSpan? RequestTimeout { get; init; }
}
