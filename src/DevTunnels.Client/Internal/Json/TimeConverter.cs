using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTunnels.Client.Internal.Json;

/// <summary>
/// Reads the times of the CLI: <c>2026-12-29 19:01:09 UTC</c>, <c>2027-01-28 8:02 PM</c>, which is in the time zone of
/// this computer, and ISO 8601. Other text is null.
/// </summary>
internal sealed class TimeConverter : JsonConverter<DateTimeOffset?>
{
    private const string Utc = "yyyy-MM-dd HH:mm:ss 'UTC'";
    private const string Local = "yyyy-MM-dd h:mm tt";

    public override DateTimeOffset? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        if (reader.TryGetDateTimeOffset(out DateTimeOffset time))
        {
            return time;
        }

        string? text = reader.GetString();
        CultureInfo culture = CultureInfo.InvariantCulture;
        return
            DateTimeOffset.TryParseExact(
                text,
                Utc,
                culture,
                DateTimeStyles.AssumeUniversal,
                out time
            )
            || DateTimeOffset.TryParseExact(
                text,
                Local,
                culture,
                DateTimeStyles.AssumeLocal,
                out time
            )
            ? time
            : null;
    }

    public override void Write(
        Utf8JsonWriter writer,
        DateTimeOffset? value,
        JsonSerializerOptions options
    )
    {
        if (value is { } time)
        {
            writer.WriteStringValue(time);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
