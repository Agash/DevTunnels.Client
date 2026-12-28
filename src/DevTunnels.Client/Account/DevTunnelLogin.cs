using System.Text.Json.Serialization;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Account;

/// <summary>Who is signed in.</summary>
public sealed record DevTunnelLogin
{
    /// <summary>Gets whether someone is signed in.</summary>
    [JsonPropertyName("status")]
    [JsonConverter(typeof(LoginStateConverter))]
    public DevTunnelLoginState State { get; init; }

    /// <summary>Gets a value indicating whether someone is signed in.</summary>
    [JsonIgnore]
    public bool IsLoggedIn => State is DevTunnelLoginState.LoggedIn;

    /// <summary>Gets who keeps the account.</summary>
    [JsonConverter(typeof(LenientEnumConverter<DevTunnelAccountProvider>))]
    public DevTunnelAccountProvider Provider { get; init; }

    /// <summary>Gets the user's name.</summary>
    [JsonPropertyName("username")]
    public string? UserName { get; init; }

    /// <summary>Gets the user's ID at the provider.</summary>
    public string? ObjectId { get; init; }
}
