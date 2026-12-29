using DevTunnels.Client.Account;

namespace DevTunnels.Client.Internal.Json;

/// <summary>A region as the CLI writes it.</summary>
/// <param name="ClusterId">Its code.</param>
/// <param name="AzureLocation">Where it is.</param>
/// <param name="Uri">The address of the service there.</param>
/// <param name="Ping">The milliseconds a ping took; 0 when none was sent.</param>
internal sealed record RegionAnswer(
    string ClusterId,
    string? AzureLocation = null,
    Uri? Uri = null,
    double Ping = 0
)
{
    public DevTunnelRegion ToRegion() =>
        new()
        {
            Code = ClusterId,
            AzureLocation = AzureLocation,
            Uri = Uri,
            Latency = Ping > 0 ? TimeSpan.FromMilliseconds(Ping) : null,
        };
}
