using DevTunnels.Client.Ports;

namespace DevTunnels.Client.Hosting;

/// <summary>What a temporary tunnel allows and forwards.</summary>
public sealed record DevTunnelTemporarySettings
{
    /// <summary>Gets a value indicating whether everyone who knows the address may use it, without a login.</summary>
    public bool AllowAnonymous { get; init; }

    /// <summary>Gets what the local servers speak.</summary>
    public DevTunnelPortProtocol Protocol { get; init; } = DevTunnelPortProtocol.Auto;

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the labels.</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>
    /// Gets how long the service keeps the tunnel should the computer go away without stopping the host, in whole
    /// hours from one hour to 30 days.
    /// </summary>
    public TimeSpan? Expiration { get; init; }

    /// <summary>Gets the <c>Host</c> header sent to the local servers.</summary>
    public string? HostHeader { get; init; }

    /// <summary>Gets the <c>Origin</c> header sent to the local servers.</summary>
    public string? OriginHeader { get; init; }
}
