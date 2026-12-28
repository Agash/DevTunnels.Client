using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTunnels.Client.Internal.Json;

internal sealed class ByteSizeConverter : JsonConverter<long?>
{
    public override long? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => CliText.ReadByteSizes(reader.GetString()) is [long size, ..] ? size : null;

    public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options) =>
        writer.WriteStringValue(
            value is null ? null : string.Create(CultureInfo.InvariantCulture, $"{value} bytes")
        );
}
