using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTunnels.Client.Internal.Json;

/// <summary>Reads the durations of the CLI: a number of seconds, or a text such as <c>26.3 days</c>.</summary>
internal sealed class DurationConverter : JsonConverter<TimeSpan?>
{
    public override TimeSpan? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        reader.TokenType is JsonTokenType.Number
            ? TimeSpan.FromSeconds(reader.GetDouble())
            : CliText.ReadDuration(reader.GetString());

    public override void Write(
        Utf8JsonWriter writer,
        TimeSpan? value,
        JsonSerializerOptions options
    )
    {
        if (value is { } duration)
        {
            writer.WriteNumberValue(duration.TotalSeconds);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
