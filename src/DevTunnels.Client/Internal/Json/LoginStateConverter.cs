using System.Text.Json;
using System.Text.Json.Serialization;
using DevTunnels.Client.Account;

namespace DevTunnels.Client.Internal.Json;

internal sealed class LoginStateConverter : JsonConverter<DevTunnelLoginState>
{
    private const string LoggedIn = "Logged in";
    private const string Expired = "Login token expired";

    public override DevTunnelLoginState Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        reader.GetString() switch
        {
            LoggedIn => DevTunnelLoginState.LoggedIn,
            Expired => DevTunnelLoginState.Expired,
            _ => DevTunnelLoginState.NotLoggedIn,
        };

    public override void Write(
        Utf8JsonWriter writer,
        DevTunnelLoginState value,
        JsonSerializerOptions options
    ) =>
        writer.WriteStringValue(
            value switch
            {
                DevTunnelLoginState.LoggedIn => LoggedIn,
                DevTunnelLoginState.Expired => Expired,
                _ => "Not logged in",
            }
        );
}
