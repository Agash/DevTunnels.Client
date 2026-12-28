using System.Text.Json.Serialization;
using DevTunnels.Client.Account;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Json;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    AllowDuplicateProperties = false,
    Converters = [typeof(DevTunnelIdConverter)]
)]
[JsonSerializable(typeof(TunnelEnvelope))]
[JsonSerializable(typeof(PortEnvelope))]
[JsonSerializable(typeof(TunnelListEnvelope))]
[JsonSerializable(typeof(RegionListEnvelope))]
[JsonSerializable(typeof(AccessEnvelope))]
[JsonSerializable(typeof(DeletedEnvelope))]
[JsonSerializable(typeof(DevTunnelLogin))]
[JsonSerializable(typeof(DevTunnelLimit))]
[JsonSerializable(typeof(DevTunnelToken))]
internal sealed partial class DevTunnelsJsonContext : JsonSerializerContext;
