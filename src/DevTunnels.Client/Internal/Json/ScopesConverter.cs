using System.Text.Json;
using System.Text.Json.Serialization;
using DevTunnels.Client.Access;

namespace DevTunnels.Client.Internal.Json;

internal sealed class ScopesConverter : JsonConverter<DevTunnelScopes>
{
    public override DevTunnelScopes Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        if (reader.TokenType is not JsonTokenType.StartArray)
        {
            throw new JsonException("The scopes are not a list.");
        }

        DevTunnelScopes scopes = DevTunnelScopes.None;
        while (reader.Read() && reader.TokenType is not JsonTokenType.EndArray)
        {
            scopes |= ScopeNames.Parse(reader.GetString());
        }

        return scopes;
    }

    public override void Write(
        Utf8JsonWriter writer,
        DevTunnelScopes value,
        JsonSerializerOptions options
    )
    {
        writer.WriteStartArray();
        foreach (string name in ScopeNames.Of(value))
        {
            writer.WriteStringValue(name);
        }

        writer.WriteEndArray();
    }
}
