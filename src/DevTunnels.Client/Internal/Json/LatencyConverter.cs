using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTunnels.Client.Internal.Json;

/// <summary>Reads milliseconds, where 0 stands for a ping that was not sent.</summary>
internal sealed class LatencyConverter : JsonConverter<TimeSpan?>
{
    public override TimeSpan? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        reader.GetDouble() is > 0 and double milliseconds
            ? TimeSpan.FromMilliseconds(milliseconds)
            : null;

    public override void Write(
        Utf8JsonWriter writer,
        TimeSpan? value,
        JsonSerializerOptions options
    ) => writer.WriteNumberValue(value?.TotalMilliseconds ?? 0);
}
