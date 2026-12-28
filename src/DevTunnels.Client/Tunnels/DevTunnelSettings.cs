using DevTunnels.Client.Access;

namespace DevTunnels.Client.Tunnels;

/// <summary>The settings of a tunnel. What is null stays as it is, or as the service has it by default.</summary>
public sealed record DevTunnelSettings
{
    /// <summary>The value for <see cref="HostHeader"/> and <see cref="OriginHeader"/> that keeps the visitor's header.</summary>
    public const string UnchangedHeader = "unchanged";

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the labels. Labels the tunnel has besides these are removed.</summary>
    public IReadOnlyList<string>? Labels { get; init; }

    /// <summary>Gets who may use the tunnel besides its owner. Entries the tunnel has besides these are removed.</summary>
    public IReadOnlyList<DevTunnelAccessRule>? Access { get; init; }

    /// <summary>
    /// Gets how long the service keeps the tunnel after its last host connection, in whole hours from one hour to
    /// 30 days.
    /// </summary>
    public TimeSpan? Expiration { get; init; }

    /// <summary>Gets the <c>Host</c> header sent to the local server. The service sends <c>localhost</c> by default.</summary>
    public string? HostHeader { get; init; }

    /// <summary>Gets the <c>Origin</c> header sent to the local server. The service sends <c>localhost</c> by default.</summary>
    public string? OriginHeader { get; init; }

    /// <summary>Gets how long a web request may take, in whole seconds. Zero lets it take as long as it needs.</summary>
    public TimeSpan? RequestTimeout { get; init; }
}
