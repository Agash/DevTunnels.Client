using System.Text.Json;
using System.Text.Json.Serialization;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Json;

internal sealed class DevTunnelIdConverter : JsonConverter<DevTunnelId>
{
    public override DevTunnelId Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        DevTunnelId.TryParse(reader.GetString(), out DevTunnelId? id)
            ? id
            : throw new JsonException(
                "The CLI named a tunnel by something that is not a tunnel ID."
            );

    public override void Write(
        Utf8JsonWriter writer,
        DevTunnelId value,
        JsonSerializerOptions options
    ) => writer.WriteStringValue(value.ToString());
}
