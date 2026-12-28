using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Json;

/// <summary>Reads <c>0 MB/s (limit: 20 MB/s)</c>.</summary>
internal sealed class RateConverter : JsonConverter<DevTunnelRate?>
{
    public override DevTunnelRate? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        CliText.ReadByteSizes(reader.GetString()) switch
        {
            [long rate, long limit, ..] => new DevTunnelRate(rate, limit),
            [long rate] => new DevTunnelRate(rate, Limit: null),
            _ => null,
        };

    public override void Write(
        Utf8JsonWriter writer,
        DevTunnelRate? value,
        JsonSerializerOptions options
    ) =>
        writer.WriteStringValue(
            value is { } rate
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"{rate.BytesPerSecond} B/s (limit: {rate.Limit ?? 0} B/s)"
                )
                : null
        );
}
