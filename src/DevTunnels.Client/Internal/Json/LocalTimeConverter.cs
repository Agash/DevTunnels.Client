using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTunnels.Client.Internal.Json;

/// <summary>Reads <c>2027-01-28 8:02 PM</c>, which is in the time zone of this computer. Other text is null.</summary>
internal sealed class LocalTimeConverter : JsonConverter<DateTimeOffset?>
{
    private const string Format = "yyyy-MM-dd h:mm tt";

    public override DateTimeOffset? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        DateTimeOffset.TryParseExact(
            reader.GetString(),
            Format,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out DateTimeOffset time
        )
            ? time
            : null;

    public override void Write(
        Utf8JsonWriter writer,
        DateTimeOffset? value,
        JsonSerializerOptions options
    ) =>
        writer.WriteStringValue(
            value?.ToLocalTime().ToString(Format, CultureInfo.InvariantCulture)
        );
}
