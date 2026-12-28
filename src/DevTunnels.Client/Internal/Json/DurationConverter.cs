using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTunnels.Client.Internal.Json;

internal sealed class DurationConverter : JsonConverter<TimeSpan?>
{
    public override TimeSpan? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => CliText.ReadDuration(reader.GetString());

    public override void Write(
        Utf8JsonWriter writer,
        TimeSpan? value,
        JsonSerializerOptions options
    ) =>
        writer.WriteStringValue(
            value is { } duration
                ? string.Create(CultureInfo.InvariantCulture, $"{duration.TotalHours} hours")
                : null
        );
}
