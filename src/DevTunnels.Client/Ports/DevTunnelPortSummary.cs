using System.Text.Json.Serialization;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Ports;

/// <summary>A port in the details of its tunnel.</summary>
/// <param name="Number">The port number.</param>
/// <param name="Protocol">What it speaks.</param>
/// <param name="Uri">Its public address, once the tunnel has been hosted.</param>
public sealed record DevTunnelPortSummary(
    [property: JsonPropertyName("portNumber")] int Number,
    [property: JsonConverter(typeof(LenientEnumConverter<DevTunnelPortProtocol>))]
        DevTunnelPortProtocol Protocol,
    [property: JsonPropertyName("portUri")] Uri? Uri = null
);
