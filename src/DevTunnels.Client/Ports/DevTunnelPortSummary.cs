using System.Text.Json.Serialization;

namespace DevTunnels.Client.Ports;

/// <summary>A port in the details of its tunnel.</summary>
/// <param name="Number">The port number.</param>
/// <param name="Protocol">What it speaks.</param>
/// <param name="Uri">Its public address, once the tunnel has been hosted.</param>
public sealed record DevTunnelPortSummary(
    [property: JsonPropertyName("portNumber")] int Number,
    DevTunnelPortProtocol Protocol,
    [property: JsonPropertyName("portUri")] Uri? Uri = null
);
