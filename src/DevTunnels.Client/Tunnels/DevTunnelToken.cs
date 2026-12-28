using System.Text.Json.Serialization;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Tunnels;

/// <summary>
/// A token for one tunnel. Web requests send it in the <c>X-Tunnel-Authorization</c> header as
/// <c>tunnel {token}</c>; <see cref="Hosting.DevTunnelRelayOptions.AccessToken"/> takes it for hosting and connecting.
/// </summary>
public sealed record DevTunnelToken
{
    /// <summary>Gets the token. Treat it like a password.</summary>
    [JsonPropertyName("token")]
    public required string Value { get; init; }

    /// <summary>Gets when it stops working.</summary>
    [JsonConverter(typeof(UtcTimeConverter))]
    public DateTimeOffset? Expiration { get; init; }

    /// <summary>Describes the token without showing it.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => $"DevTunnelToken {{ Expiration = {Expiration:u} }}";
}
