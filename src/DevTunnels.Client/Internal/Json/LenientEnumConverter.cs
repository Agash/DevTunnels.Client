using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTunnels.Client.Internal.Json;

/// <summary>Reads a name in any case. What this version does not know becomes the first value, <c>Unknown</c>.</summary>
internal sealed class LenientEnumConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => Enum.TryParse(reader.GetString(), ignoreCase: true, out TEnum value) ? value : default;

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
